using Damgio.Core.Common;
using Damgio.Core.Entities;
using Damgio.Core.Enums;
using Damgio.Core.Rules;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Auth;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Models.Api.Customer;
using Damgio.Web.Models.Api.StampCards;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Controllers.Api;

/// <summary>
/// Müşteri mobil işlemleri API'si.
/// iOS istemcisi (damgio-ios) ve mobil tarayıcı için kart sorgulama ve NFC dokunma işlemlerini sağlar.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
[ApiAuthorize]
public class CustomerController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly IStampHistoryService _history;
    private readonly TimeProvider _timeProvider;

    public CustomerController(AppDbContext context, UserManager<AppUser> userManager, IStampHistoryService history, TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _history = history;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Oturum açmış müşterinin sahip olduğu tüm damga kartlarını listeler.
    /// iOS istemcisinde 'Cüzdanım / Kartlarım' ekranını besler.
    /// </summary>
    /// <returns>Müşterinin damga kartları listesi</returns>
    /// <response code="200">Kartlar başarıyla getirildi</response>
    /// <response code="401">Kullanıcı kimliği doğrulanmamış</response>
    [HttpGet("me/cards")]
    [ProducesResponseType(typeof(IEnumerable<CustomerCardSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<CustomerCardSummaryDto>>> GetMyCards()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new ApiErrorResponse("UNAUTHENTICATED", "Geçerli bir müşteri oturumu bulunamadı."));
        }

        var cards = await _context.StampCards
            .AsNoTracking()
            .Include(c => c.Program!)
                .ThenInclude(p => p.Shop!)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var result = cards.Select(c =>
        {
            var cooldown = c.Program?.StampCooldownSeconds ?? 0;
            var canStamp = true;
            if (c.LastStampAt.HasValue && cooldown > 0)
            {
                canStamp = (now - c.LastStampAt.Value).TotalSeconds >= cooldown;
            }

            return new CustomerCardSummaryDto
            {
                CardId = c.Id,
                ShopId = c.Program?.ShopId ?? 0,
                ShopName = c.Program?.Shop?.Name ?? string.Empty,
                ShopSlug = c.Program?.Shop?.Slug ?? string.Empty,
                ProgramId = c.ProgramId,
                ProgramName = c.Program?.Name ?? string.Empty,
                RewardName = c.Program?.RewardName ?? string.Empty,
                CurrentStamps = c.CurrentStamps,
                RequiredStamps = c.Program?.RequiredStamps ?? 7,
                LifetimeStamps = c.LifetimeStamps,
                LastStampAt = c.LastStampAt,
                CanStampNow = canStamp,
                CooldownSeconds = cooldown
            };
        });

        return Ok(result);
    }

    /// <summary>
    /// Oturumdaki müşterinin kendi kartının damga / ödül geçmişini (StampEvents) sayfalı olarak döner.
    /// Başka bir müşterinin kartı istenirse 404 döner (kartın varlığı da sızdırılmaz).
    /// </summary>
    /// <param name="cardId">Damga kartı ID'si</param>
    /// <param name="page">Sayfa (1'den başlar)</param>
    /// <param name="pageSize">Sayfa boyutu (1–100, varsayılan 20)</param>
    /// <param name="type">Opsiyonel tür filtresi: Stamp, RewardEarned, RewardUsed</param>
    /// <response code="200">Geçmiş getirildi</response>
    /// <response code="401">Kullanıcı kimliği doğrulanmamış</response>
    /// <response code="404">Kart bulunamadı veya kullanıcıya ait değil</response>
    [HttpGet("me/cards/{cardId:int}/events")]
    [ProducesResponseType(typeof(StampEventPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StampEventPageDto>> GetMyCardEvents(
        int cardId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = StampHistoryQuery.DefaultPageSize,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new ApiErrorResponse("UNAUTHENTICATED", "Geçerli bir müşteri oturumu bulunamadı."));
        }

        var owns = await _context.StampCards
            .AsNoTracking()
            .AnyAsync(c => c.Id == cardId && c.UserId == userId, cancellationToken);

        if (!owns)
        {
            return NotFound(new ApiErrorResponse("NOT_FOUND", $"{cardId} numaralı damga kartı bulunamadı."));
        }

        var result = await _history.GetCardEventsAsync(
            cardId,
            new StampHistoryQuery(page, pageSize, StampEventLabels.ParseType(type)),
            includeActors: false,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// NFC sayaç tokmak dokunma uç noktası (iOS ve API istemcileri için).
    /// Karar D09: Tokmaktan okunan 'key' doğrulanır.
    /// Karar D07: Soğuma süresi kontrol edilir.
    /// Karar D08: Hedef damgaya ulaşıldığında ödül hak edilir ve döngü sıfırlanır.
    /// </summary>
    /// <param name="request">İşletme slug ve cihaz gizli anahtarı</param>
    /// <returns>İşlem sonucu ve güncel kart durumu</returns>
    /// <response code="200">Damga veya ödül başarıyla işlendi</response>
    /// <response code="400">Doğrulama veya cihaz hatası</response>
    /// <response code="401">Kullanıcı kimliği doğrulanmamış</response>
    /// <response code="429">Soğuma süresi aktif (Cooldown)</response>
    [HttpPost("tap")]
    [ProducesResponseType(typeof(TapResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TapResponseDto>> Tap([FromBody] TapRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ApiErrorResponse("VALIDATION", "İstek verileri doğrulamadan geçemedi."));
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new ApiErrorResponse("UNAUTHENTICATED", "Geçerli bir müşteri oturumu bulunamadı."));
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var shop = await _context.Shops
            .AsNoTracking()
            .Include(s => s.Programs)
            .FirstOrDefaultAsync(s => s.Slug == normalizedSlug);

        if (shop is null)
        {
            return NotFound(new ApiErrorResponse("NOT_FOUND", $"'{request.Slug}' slug değerine sahip işletme bulunamadı."));
        }

        if (!shop.IsActive)
        {
            return BadRequest(new ApiErrorResponse("SHOP_INACTIVE", "İşletme şu anda aktif değildir."));
        }

        // Cihaz anahtarı SHA-256 doğrulaması (D09)
        var keyHash = DeviceKeyHelper.ComputeHash(request.Key);
        var device = await _context.Devices
            .AsNoTracking()
            .Include(d => d.Program)
            .FirstOrDefaultAsync(d => d.ShopId == shop.Id && d.KeyHash == keyHash && d.IsActive);

        if (device is null)
        {
            return BadRequest(new ApiErrorResponse("INVALID_DEVICE", "Geçersiz veya yetkilendirilmemiş NFC sayaç tokmak anahtarı."));
        }

        var program = device.Program
                      ?? shop.Programs.FirstOrDefault(p => p.Id == device.ProgramId)
                      ?? shop.Programs.FirstOrDefault(p => p.IsActive);

        if (program is null || !program.IsActive)
        {
            return BadRequest(new ApiErrorResponse("VALIDATION", "Cihaza bağlı sadakat programı aktif değildir."));
        }

        // Tap ve kasa aynı D07/D08 kurallarını kullanır. Kilit, iki eşzamanlı dokunmanın
        // aynı karta iki kez damga yazmasını engeller.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var cardId = await _context.StampCards
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.ProgramId == program.Id)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync();

        StampCard card;
        if (cardId.HasValue)
        {
            await LockCardAsync(cardId.Value);
            card = await _context.StampCards.FirstAsync(c => c.Id == cardId.Value);
        }
        else
        {
            card = new StampCard
            {
                UserId = userId,
                ProgramId = program.Id,
                CurrentStamps = 0,
                LifetimeStamps = 0,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
                UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            _context.StampCards.Add(card);
            await _context.SaveChangesAsync();
            await LockCardAsync(card.Id);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var stampResult = StampRules.ApplyStamp(card, program, now);
        if (stampResult.Outcome == StampOutcome.Cooldown)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new ApiErrorResponse("COOLDOWN", $"Soğuma süresi aktif. Lütfen {stampResult.RemainingCooldownSeconds} saniye bekleyin."));
        }

        _context.StampEvents.Add(new StampEvent
        {
            StampCardId = card.Id,
            Type = stampResult.EventType!.Value,
            Source = StampSource.Tap,
            DeviceId = device.Id,
            CreatedAt = now
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        var rewardEarned = stampResult.Outcome == StampOutcome.RewardEarned;
        var message = rewardEarned
            ? $"Tebrikler! {program.RewardName} ödülünüzü kazandınız! Damgalarınız sıfırlandı ve yeni döngünüz başladı."
            : $"1 damga eklendi ({card.CurrentStamps}/{program.RequiredStamps}).";

        var response = new TapResponseDto
        {
            Success = true,
            Message = message,
            RewardEarned = rewardEarned,
            CurrentStamps = card.CurrentStamps,
            RequiredStamps = program.RequiredStamps,
            LifetimeStamps = card.LifetimeStamps,
            RewardName = program.RewardName,
            CardId = card.Id,
            ShopName = shop.Name,
            RemainingCooldownSeconds = 0
        };

        return Ok(response);
    }

    private Task LockCardAsync(int cardId) =>
        _context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM \"StampCards\" WHERE \"Id\" = {cardId} FOR UPDATE");
}
