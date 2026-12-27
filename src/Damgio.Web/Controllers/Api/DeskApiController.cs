using Damgio.Core.Constants;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Auth;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Models.Api.Desk;
using Damgio.Web.Models.Api.StampCards;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Damgio.Web.Controllers.Api;

/// <summary>
/// Kasiyer API'si (iOS kasiyer ekranı için).
/// /Desk web ekranıyla aynı kuralları kullanır: yalnızca üyesi olunan şube, kendi kartına işlem yok,
/// manuel damgada da soğuma süresi (D07), satır kilidi ile çift işlem koruması.
/// </summary>
[ApiController]
[Route("api/v1/desk")]
[Produces("application/json")]
[ApiAuthorize(Roles = Roles.Cashier + "," + Roles.Admin)]
public class DeskApiController : ControllerBase
{
    private readonly IDeskService _desk;
    private readonly IStampHistoryService _history;
    private readonly UserManager<AppUser> _userManager;

    public DeskApiController(IDeskService desk, IStampHistoryService history, UserManager<AppUser> userManager)
    {
        _desk = desk;
        _history = history;
        _userManager = userManager;
    }

    /// <summary>
    /// Kasiyerin işlem yapabileceği aktif işletmeleri listeler (Admin tüm aktif işletmeleri görür).
    /// </summary>
    /// <response code="200">İşletmeler</response>
    /// <response code="401">Kimlik doğrulanmamış</response>
    /// <response code="403">Cashier veya Admin rolü yok</response>
    [HttpGet("shops")]
    [ProducesResponseType(typeof(IEnumerable<DeskShopDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<DeskShopDto>>> GetShops(CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthenticated();

        var shops = await _desk.GetAccessibleShopsAsync(actor, cancellationToken);
        return Ok(shops.Select(s => new DeskShopDto { Id = s.Id, Name = s.Name }));
    }

    /// <summary>
    /// Bir işletmedeki müşteri kartlarını kart numarası, ad soyad, e-posta veya telefon ile arar (en fazla 50 sonuç).
    /// </summary>
    /// <param name="shopId">İşletme ID'si</param>
    /// <param name="query">Arama metni (kart numarası ya da en az 2 karakter, en fazla 100)</param>
    /// <response code="200">Bulunan kartlar</response>
    /// <response code="400">Arama metni geçersiz</response>
    /// <response code="403">Bu işletmede yetki yok</response>
    /// <param name="cancellationToken">İstek iptal belirteci</param>
    [HttpGet("shops/{shopId:int}/cards")]
    [ProducesResponseType(typeof(IEnumerable<DeskCardDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<DeskCardDto>>> SearchCards(int shopId, [FromQuery] string? query, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthenticated();

        if (!await _desk.CanAccessShopAsync(actor, shopId, cancellationToken))
            return PermissionDenied();

        if (DeskService.NormalizeSearch(query) is null)
        {
            return BadRequest(new ApiErrorResponse("VALIDATION",
                $"Arama metni en az {DeskService.MinSearchLength}, en fazla {DeskService.MaxSearchLength} karakter olmalıdır (kart numarası hariç)."));
        }

        var cards = await _desk.SearchCardsAsync(shopId, query!, cancellationToken);
        return Ok(cards.Select(DeskCardDto.From));
    }

    /// <summary>
    /// Karta 1 manuel damga basar. Hedefe ulaşılırsa ödül kazanılır ve döngü sıfırlanır (D08).
    /// </summary>
    /// <response code="200">Damga basıldı</response>
    /// <response code="400">İşletme/program pasif veya kendi kartına işlem</response>
    /// <response code="403">Bu işletmede yetki yok</response>
    /// <response code="404">Kart bu işletmede yok</response>
    /// <response code="429">Soğuma süresi dolmadı (COOLDOWN)</response>
    [HttpPost("shops/{shopId:int}/cards/{cardId:int}/stamp")]
    [ProducesResponseType(typeof(DeskActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<DeskActionResponse>> AddStamp(int shopId, int cardId, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthenticated();

        return ToResponse(await _desk.AddStampAsync(actor, shopId, cardId, cancellationToken));
    }

    /// <summary>
    /// Karttaki kazanılmış bir ödülü kullandırır (RewardUsed olayı yazılır).
    /// </summary>
    /// <response code="200">Ödül kullandırıldı</response>
    /// <response code="400">Kullanılabilir ödül yok, işletme pasif veya kendi kartına işlem</response>
    /// <response code="403">Bu işletmede yetki yok</response>
    /// <response code="404">Kart bu işletmede yok</response>
    [HttpPost("shops/{shopId:int}/cards/{cardId:int}/redeem")]
    [ProducesResponseType(typeof(DeskActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeskActionResponse>> RedeemReward(int shopId, int cardId, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthenticated();

        return ToResponse(await _desk.RedeemRewardAsync(actor, shopId, cardId, cancellationToken));
    }

    /// <summary>
    /// Kartın damga / ödül geçmişi (personel adı ve cihaz bilgisiyle).
    /// </summary>
    /// <response code="200">Geçmiş</response>
    /// <response code="403">Bu işletmede yetki yok</response>
    /// <response code="404">Kart bu işletmede yok</response>
    [HttpGet("shops/{shopId:int}/cards/{cardId:int}/events")]
    [ProducesResponseType(typeof(StampEventPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StampEventPageDto>> GetCardEvents(
        int shopId,
        int cardId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = StampHistoryQuery.DefaultPageSize,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthenticated();

        if (!await _desk.CanAccessShopAsync(actor, shopId, cancellationToken))
            return PermissionDenied();

        if (await _desk.GetCardAsync(shopId, cardId, cancellationToken) is null)
            return NotFound(new ApiErrorResponse("NOT_FOUND", $"{cardId} numaralı kart bu işletmede bulunamadı."));

        var events = await _history.GetCardEventsAsync(
            cardId,
            new StampHistoryQuery(page, pageSize, StampEventLabels.ParseType(type)),
            includeActors: true,
            cancellationToken);

        return Ok(events);
    }

    private DeskActor? GetActor()
    {
        var userId = _userManager.GetUserId(User);
        return userId is null ? null : new DeskActor(userId, User.IsInRole(Roles.Admin));
    }

    private ObjectResult Unauthenticated() =>
        Unauthorized(new ApiErrorResponse("UNAUTHENTICATED", "Geçerli bir personel oturumu bulunamadı."));

    private ObjectResult PermissionDenied() =>
        StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse("PERMISSION_DENIED", "Bu işletmede işlem yapma yetkiniz yok."));

    private ActionResult<DeskActionResponse> ToResponse(DeskActionResult result) => result.Status switch
    {
        DeskActionStatus.Success => Ok(new DeskActionResponse
        {
            Message = result.Message,
            RewardEarned = result.RewardEarned,
            Card = result.Card is null ? null : DeskCardDto.From(result.Card),
        }),
        DeskActionStatus.Forbidden => PermissionDenied(),
        DeskActionStatus.NotFound => NotFound(new ApiErrorResponse("NOT_FOUND", result.Message)),
        DeskActionStatus.Cooldown => StatusCode(StatusCodes.Status429TooManyRequests, new ApiErrorResponse("COOLDOWN", result.Message)),
        DeskActionStatus.Inactive => BadRequest(new ApiErrorResponse("SHOP_INACTIVE", result.Message)),
        DeskActionStatus.SelfAction => BadRequest(new ApiErrorResponse("PERMISSION_DENIED", result.Message)),
        DeskActionStatus.NoReward => BadRequest(new ApiErrorResponse("VALIDATION", result.Message)),
        _ => StatusCode(StatusCodes.Status500InternalServerError, new ApiErrorResponse("INTERNAL", result.Message)),
    };
}
