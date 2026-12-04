using Damgio.Core.Entities;
using Damgio.Core.Enums;
using Damgio.Core.Rules;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Desk;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Services;

/// <summary>Result status of a cashier desk action.</summary>
public enum DeskActionStatus
{
    Success = 0,
    NotFound = 1,
    Forbidden = 2,
    Inactive = 3,
    Cooldown = 4,
    SelfAction = 5,
    NoReward = 6,
}

/// <summary>Outcome of a desk stamp / redeem, shared by the MVC desk and the desk API.</summary>
public sealed record DeskActionResult(
    DeskActionStatus Status,
    string Message,
    DeskCardViewModel? Card = null,
    bool RewardEarned = false,
    int RemainingCooldownSeconds = 0)
{
    public bool Succeeded => Status == DeskActionStatus.Success;
}

/// <summary>The staff member performing a desk action.</summary>
public sealed record DeskActor(string UserId, bool IsAdmin);

/// <summary>
/// Cashier desk rules (W6 — kasiyer yetki kısıtları):
/// <list type="bullet">
/// <item>Cashiers act only in shops where they are a <c>ShopMember</c>; Admin acts everywhere.</item>
/// <item>Nobody may stamp or redeem on their own card.</item>
/// <item>Manual stamps obey the program cooldown like NFC taps (D07).</item>
/// <item>Stamp and redeem lock the card row inside a transaction, so double clicks or two tills cannot double-stamp or double-redeem.</item>
/// </list>
/// </summary>
public interface IDeskService
{
    Task<IReadOnlyList<DeskShopViewModel>> GetAccessibleShopsAsync(DeskActor actor, CancellationToken cancellationToken = default);

    Task<bool> CanAccessShopAsync(DeskActor actor, int shopId, CancellationToken cancellationToken = default);

    /// <summary>Finds cards of one shop by card number, full name, e-mail or phone (max 50). Caller checks access first.</summary>
    Task<List<DeskCardViewModel>> SearchCardsAsync(int shopId, string query, CancellationToken cancellationToken = default);

    /// <summary>Loads one card of a shop with its reward balance, or null.</summary>
    Task<DeskCardViewModel?> GetCardAsync(int shopId, int cardId, CancellationToken cancellationToken = default);

    Task<DeskActionResult> AddStampAsync(DeskActor actor, int shopId, int cardId, CancellationToken cancellationToken = default);

    Task<DeskActionResult> RedeemRewardAsync(DeskActor actor, int shopId, int cardId, CancellationToken cancellationToken = default);
}

public sealed class DeskService : IDeskService
{
    public const int MaxSearchLength = 100;
    public const int MinSearchLength = 2;
    public const int MaxResults = 50;

    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public DeskService(AppDbContext context, UserManager<AppUser> userManager, TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<DeskShopViewModel>> GetAccessibleShopsAsync(DeskActor actor, CancellationToken cancellationToken = default)
    {
        var shops = _context.Shops.AsNoTracking().Where(s => s.IsActive);

        if (!actor.IsAdmin)
        {
            var memberShopIds = _context.ShopMembers
                .Where(m => m.UserId == actor.UserId)
                .Select(m => m.ShopId);

            shops = shops.Where(s => memberShopIds.Contains(s.Id));
        }

        return await shops
            .OrderBy(s => s.Name)
            .Select(s => new DeskShopViewModel { Id = s.Id, Name = s.Name })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CanAccessShopAsync(DeskActor actor, int shopId, CancellationToken cancellationToken = default)
    {
        if (shopId <= 0)
        {
            return false;
        }

        if (actor.IsAdmin)
        {
            return await _context.Shops.AsNoTracking().AnyAsync(s => s.Id == shopId, cancellationToken);
        }

        return await _context.ShopMembers
            .AsNoTracking()
            .AnyAsync(m => m.ShopId == shopId && m.UserId == actor.UserId, cancellationToken);
    }

    /// <summary>Trims the search text and rejects values that are too short or too long.</summary>
    public static string? NormalizeSearch(string? query)
    {
        var text = query?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > MaxSearchLength)
        {
            return null;
        }

        // A card number may be a single digit; free text needs at least two characters.
        if (text.Length < MinSearchLength && !text.All(char.IsDigit))
        {
            return null;
        }

        return text;
    }

    /// <summary>Escapes LIKE wildcards so "%" or "_" typed by the cashier are matched literally.</summary>
    public static string ToLikePattern(string text) =>
        "%" + text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    public async Task<List<DeskCardViewModel>> SearchCardsAsync(int shopId, string query, CancellationToken cancellationToken = default)
    {
        var text = NormalizeSearch(query);
        if (text is null)
        {
            return [];
        }

        var pattern = ToLikePattern(text);
        var isCardId = int.TryParse(text, out var cardId);

        var results = await CardsOfShop(shopId)
            .Where(x =>
                (isCardId && x.Card.Id == cardId) ||
                EF.Functions.ILike(x.User.FullName, pattern, "\\") ||
                (x.User.Email != null && EF.Functions.ILike(x.User.Email, pattern, "\\")) ||
                (x.User.PhoneNumber != null && EF.Functions.ILike(x.User.PhoneNumber, pattern, "\\")))
            .OrderBy(x => x.User.FullName)
            .Take(MaxResults)
            .Select(ToViewModel)
            .ToListAsync(cancellationToken);

        await FillRewardBalancesAsync(results, cancellationToken);
        return results;
    }

    public async Task<DeskCardViewModel?> GetCardAsync(int shopId, int cardId, CancellationToken cancellationToken = default)
    {
        var card = await CardsOfShop(shopId)
            .Where(x => x.Card.Id == cardId)
            .Select(ToViewModel)
            .FirstOrDefaultAsync(cancellationToken);

        if (card is not null)
        {
            await FillRewardBalancesAsync([card], cancellationToken);
        }

        return card;
    }

    public async Task<DeskActionResult> AddStampAsync(DeskActor actor, int shopId, int cardId, CancellationToken cancellationToken = default)
    {
        if (!await CanAccessShopAsync(actor, shopId, cancellationToken))
        {
            return new DeskActionResult(DeskActionStatus.Forbidden, "Bu işletmede işlem yapma yetkiniz yok.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await LockCardAsync(cardId, cancellationToken);

        var card = await _context.StampCards
            .Include(c => c.Program!)
                .ThenInclude(p => p.Shop!)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.Program != null && c.Program.ShopId == shopId, cancellationToken);

        if (card is null)
        {
            return new DeskActionResult(DeskActionStatus.NotFound, "Damga kartı bulunamadı.");
        }

        if (card.UserId == actor.UserId)
        {
            return new DeskActionResult(DeskActionStatus.SelfAction, "Kendi kartınıza damga basamazsınız. İşlemi başka bir personel yapmalıdır.");
        }

        var program = card.Program!;
        if (program.Shop is null || !program.Shop.IsActive || !program.IsActive)
        {
            return new DeskActionResult(DeskActionStatus.Inactive, "İşletme veya sadakat programı şu anda pasif olduğu için damga eklenemez.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var result = StampRules.ApplyStamp(card, program, now);

        if (result.Outcome == StampOutcome.Cooldown)
        {
            return new DeskActionResult(
                DeskActionStatus.Cooldown,
                $"Bu karta az önce damga basıldı. Yeni damga için {result.RemainingCooldownSeconds} saniye bekleyin.",
                RemainingCooldownSeconds: result.RemainingCooldownSeconds);
        }

        _context.StampEvents.Add(new StampEvent
        {
            StampCardId = card.Id,
            Type = result.EventType!.Value,
            Source = StampSource.Manual,
            ActorUserId = actor.UserId,
            CreatedAt = now,
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var rewardEarned = result.Outcome == StampOutcome.RewardEarned;
        var message = rewardEarned
            ? $"Tebrikler! Müşteri {program.RewardName} ödülünü kazandı. Damga döngüsü sıfırlandı."
            : $"Müşteriye 1 manuel damga başarıyla eklendi ({card.CurrentStamps} / {program.RequiredStamps}).";

        return new DeskActionResult(
            DeskActionStatus.Success,
            message,
            await GetCardAsync(shopId, cardId, cancellationToken),
            RewardEarned: rewardEarned);
    }

    public async Task<DeskActionResult> RedeemRewardAsync(DeskActor actor, int shopId, int cardId, CancellationToken cancellationToken = default)
    {
        if (!await CanAccessShopAsync(actor, shopId, cancellationToken))
        {
            return new DeskActionResult(DeskActionStatus.Forbidden, "Bu işletmede işlem yapma yetkiniz yok.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await LockCardAsync(cardId, cancellationToken);

        var card = await _context.StampCards
            .Include(c => c.Program!)
                .ThenInclude(p => p.Shop!)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.Program != null && c.Program.ShopId == shopId, cancellationToken);

        if (card is null)
        {
            return new DeskActionResult(DeskActionStatus.NotFound, "Damga kartı bulunamadı.");
        }

        if (card.UserId == actor.UserId)
        {
            return new DeskActionResult(DeskActionStatus.SelfAction, "Kendi kartınızdaki ödülü kullandıramazsınız. İşlemi başka bir personel yapmalıdır.");
        }

        if (card.Program?.Shop is null || !card.Program.Shop.IsActive)
        {
            return new DeskActionResult(DeskActionStatus.Inactive, "İşletme pasif durumda olduğu için ödül kullandırılamaz.");
        }

        var types = await _context.StampEvents
            .Where(e => e.StampCardId == card.Id &&
                        (e.Type == StampEventType.RewardEarned || e.Type == StampEventType.RewardUsed))
            .Select(e => e.Type)
            .ToListAsync(cancellationToken);

        if (StampRules.GetAvailableRewards(types) <= 0)
        {
            return new DeskActionResult(DeskActionStatus.NoReward, "Müşterinin kullanabileceği ödülü bulunmuyor.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        _context.StampEvents.Add(new StampEvent
        {
            StampCardId = card.Id,
            Type = StampEventType.RewardUsed,
            Source = StampSource.Manual,
            ActorUserId = actor.UserId,
            CreatedAt = now,
        });

        card.UpdatedAt = now;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new DeskActionResult(
            DeskActionStatus.Success,
            $"{card.Program.RewardName} ödülü başarıyla kullandırıldı!",
            await GetCardAsync(shopId, cardId, cancellationToken));
    }

    /// <summary>
    /// Row lock (PostgreSQL <c>SELECT … FOR UPDATE</c>) held until the transaction ends,
    /// so concurrent stamp/redeem requests on the same card run one after another.
    /// </summary>
    private Task LockCardAsync(int cardId, CancellationToken cancellationToken) =>
        _context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM \"StampCards\" WHERE \"Id\" = {cardId} FOR UPDATE",
            cancellationToken);

    private IQueryable<CardWithUser> CardsOfShop(int shopId) =>
        _context.StampCards
            .AsNoTracking()
            .Where(c => c.Program != null && c.Program.ShopId == shopId)
            .Join(
                _userManager.Users.AsNoTracking(),
                card => card.UserId,
                user => user.Id,
                (card, user) => new CardWithUser { Card = card, User = user });

    private static readonly System.Linq.Expressions.Expression<Func<CardWithUser, DeskCardViewModel>> ToViewModel =
        x => new DeskCardViewModel
        {
            CardId = x.Card.Id,
            ShopId = x.Card.Program!.ShopId,
            CustomerName = x.User.FullName,
            Email = x.User.Email,
            PhoneNumber = x.User.PhoneNumber,
            ShopName = x.Card.Program.Shop!.Name,
            ProgramName = x.Card.Program.Name,
            RewardName = x.Card.Program.RewardName,
            CurrentStamps = x.Card.CurrentStamps,
            RequiredStamps = x.Card.Program.RequiredStamps,
            LifetimeStamps = x.Card.LifetimeStamps,
            LastStampAt = x.Card.LastStampAt,
            CooldownSeconds = x.Card.Program.StampCooldownSeconds,
        };

    private async Task FillRewardBalancesAsync(IReadOnlyList<DeskCardViewModel> cards, CancellationToken cancellationToken)
    {
        if (cards.Count == 0)
        {
            return;
        }

        var cardIds = cards.Select(c => c.CardId).ToList();

        var stats = await _context.StampEvents
            .AsNoTracking()
            .Where(e => cardIds.Contains(e.StampCardId))
            .GroupBy(e => e.StampCardId)
            .Select(g => new
            {
                CardId = g.Key,
                Earned = g.Count(e => e.Type == StampEventType.RewardEarned),
                Used = g.Count(e => e.Type == StampEventType.RewardUsed),
            })
            .ToDictionaryAsync(x => x.CardId, cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var card in cards)
        {
            if (stats.TryGetValue(card.CardId, out var s))
            {
                card.AvailableRewards = StampRules.GetAvailableRewards(s.Earned, s.Used);
            }

            card.RemainingCooldownSeconds = StampRules.GetRemainingCooldownSeconds(card.LastStampAt, card.CooldownSeconds, now);
        }
    }

    /// <summary>Join row; a named type (not anonymous) so the projection expression can be reused.</summary>
    private sealed class CardWithUser
    {
        public required StampCard Card { get; init; }
        public required AppUser User { get; init; }
    }
}
