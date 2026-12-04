using Damgio.Core.Constants;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Desk;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Damgio.Web.Controllers;

/// <summary>
/// Kasiyer paneli (/Desk): müşteri kartı arama, manuel damga, ödül kullandırma ve kart geçmişi.
/// İş kuralları ve yetki kısıtları <see cref="IDeskService"/> içindedir (Web API ile ortak).
/// </summary>
[Authorize(Roles = Roles.Cashier + "," + Roles.Admin)]
public class DeskController : Controller
{
    private readonly IDeskService _desk;
    private readonly IStampHistoryService _history;
    private readonly UserManager<AppUser> _userManager;

    public DeskController(IDeskService desk, IStampHistoryService history, UserManager<AppUser> userManager)
    {
        _desk = desk;
        _history = history;
        _userManager = userManager;
    }

    // GET: /Desk
    public async Task<IActionResult> Index(int? shopId, string? query, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Challenge();

        var shops = await _desk.GetAccessibleShopsAsync(actor, cancellationToken);

        var model = new DeskIndexViewModel
        {
            SelectedShopId = shopId ?? (shops.Count == 1 ? shops[0].Id : null),
            SearchQuery = query?.Trim(),
            Shops = shops.ToList()
        };

        // İşletme seçilmediyse veya arama yapılmadıysa müşteri kartlarını listeleme.
        if (!model.SelectedShopId.HasValue || string.IsNullOrWhiteSpace(model.SearchQuery))
        {
            return View(model);
        }

        // Gönderilen işletme kullanıcının yetkisinde mi?
        if (!shops.Any(s => s.Id == model.SelectedShopId.Value))
            return Forbid();

        if (DeskService.NormalizeSearch(model.SearchQuery) is null)
        {
            model.SearchWarning =
                $"Arama metni en az {DeskService.MinSearchLength}, en fazla {DeskService.MaxSearchLength} karakter olmalıdır (kart numarası hariç).";
            return View(model);
        }

        model.Cards = await _desk.SearchCardsAsync(model.SelectedShopId.Value, model.SearchQuery, cancellationToken);
        return View(model);
    }

    // POST: /Desk/AddStamp
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStamp(int cardId, int shopId, string? query, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Challenge();

        var result = await _desk.AddStampAsync(actor, shopId, cardId, cancellationToken);
        return ToRedirect(result, shopId, query);
    }

    // POST: /Desk/RedeemReward
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RedeemReward(int cardId, int shopId, string? query, CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Challenge();

        var result = await _desk.RedeemRewardAsync(actor, shopId, cardId, cancellationToken);
        return ToRedirect(result, shopId, query);
    }

    // GET: /Desk/History/5?shopId=1&type=RewardEarned&page=2
    /// <summary>Kartın tüm damga / ödül geçmişi (StampEvents). Yalnızca kartın işletmesinde yetkili personel görebilir.</summary>
    [HttpGet]
    public async Task<IActionResult> History(int id, int shopId, string? query, string? type, int page = 1, CancellationToken cancellationToken = default)
    {
        var actor = GetActor();
        if (actor is null)
            return Challenge();

        if (!await _desk.CanAccessShopAsync(actor, shopId, cancellationToken))
            return Forbid();

        var card = await _desk.GetCardAsync(shopId, id, cancellationToken);
        if (card is null)
            return NotFound();

        var typeFilter = StampEventLabels.ParseType(type);
        var events = await _history.GetCardEventsAsync(
            id,
            new StampHistoryQuery(page, StampHistoryQuery.DefaultPageSize, typeFilter),
            includeActors: true,
            cancellationToken);

        return View(new DeskHistoryViewModel
        {
            Card = card,
            Query = query,
            TypeFilter = typeFilter?.ToString(),
            Events = events
        });
    }

    private DeskActor? GetActor()
    {
        var userId = _userManager.GetUserId(User);
        return userId is null ? null : new DeskActor(userId, User.IsInRole(Roles.Admin));
    }

    private IActionResult ToRedirect(DeskActionResult result, int shopId, string? query)
    {
        if (result.Status == DeskActionStatus.Forbidden)
            return Forbid();

        if (result.Succeeded)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Index), new { shopId, query });
    }
}
