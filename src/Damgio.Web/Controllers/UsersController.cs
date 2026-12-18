using Damgio.Core.Constants;
using Damgio.Core.Enums;
using Damgio.Core.Rules;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Admin;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Controllers;

/// <summary>
/// Hafta 7 — Admin kullanıcı yönetimi: listeleme, arama, rol atama, hesap kilitleme/açma.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly TimeProvider _time;

    public UsersController(AppDbContext context, UserManager<AppUser> userManager, TimeProvider time)
    {
        _context = context;
        _userManager = userManager;
        _time = time;
    }

    // GET: /Users?query=&role=&page=
    public async Task<IActionResult> Index(string? query, string? role, int page = 1)
    {
        var now = _time.GetUtcNow();
        var search = UserAdminRules.NormalizeSearch(query);
        var roleFilter = UserAdminRules.SanitizeRoles([role]).FirstOrDefault();

        var users = _context.Users.AsNoTracking().AsQueryable();

        if (search != null)
        {
            var pattern = DeskService.ToLikePattern(search);
            users = users.Where(u =>
                EF.Functions.ILike(u.FullName, pattern, "\\") ||
                (u.Email != null && EF.Functions.ILike(u.Email, pattern, "\\")) ||
                (u.PhoneNumber != null && EF.Functions.ILike(u.PhoneNumber, pattern, "\\")));
        }

        if (roleFilter != null)
        {
            var roleId = await _context.Roles.Where(r => r.Name == roleFilter).Select(r => r.Id).FirstOrDefaultAsync();
            users = users.Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var totalCount = await users.CountAsync();
        var totalPages = UserAdminRules.TotalPages(totalCount);
        var currentPage = UserAdminRules.ClampPage(page, totalPages);

        var pageUsers = await users
            .OrderByDescending(u => u.CreatedAt)
            .ThenBy(u => u.Email)
            .Skip((currentPage - 1) * UserAdminRules.PageSize)
            .Take(UserAdminRules.PageSize)
            .Select(u => new { u.Id, u.FullName, u.Email, u.PhoneNumber, u.CreatedAt, u.LockoutEnd })
            .ToListAsync();

        var ids = pageUsers.Select(u => u.Id).ToList();
        var rolesByUser = await LoadRolesAsync(ids);

        var cardCounts = await _context.StampCards
            .Where(c => ids.Contains(c.UserId))
            .GroupBy(c => c.UserId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var shopCounts = await _context.ShopMembers
            .Where(m => ids.Contains(m.UserId))
            .GroupBy(m => m.UserId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var vm = new UserListViewModel
        {
            Query = query,
            Role = roleFilter,
            Page = currentPage,
            TotalPages = totalPages,
            TotalCount = totalCount,
            AdminCount = await CountInRoleAsync(Roles.Admin),
            CashierCount = await CountInRoleAsync(Roles.Cashier),
            CustomerCount = await CountInRoleAsync(Roles.Customer),
            LockedCount = await _context.Users.CountAsync(u => u.LockoutEnd != null && u.LockoutEnd > now),
            Users = pageUsers.Select(u => new UserRowViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                CreatedAt = u.CreatedAt,
                Roles = rolesByUser.TryGetValue(u.Id, out var r) ? r : [],
                IsLocked = UserAdminRules.IsLocked(u.LockoutEnd, now),
                CardCount = cardCounts.GetValueOrDefault(u.Id),
                ShopCount = shopCounts.GetValueOrDefault(u.Id)
            }).ToList()
        };

        return View(vm);
    }

    // GET: /Users/Details/{id}
    public async Task<IActionResult> Details(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var now = _time.GetUtcNow();
        var roles = UserAdminRules.SanitizeRoles(await _userManager.GetRolesAsync(user));

        var memberships = await _context.ShopMembers
            .AsNoTracking()
            .Where(m => m.UserId == user.Id)
            .OrderBy(m => m.Shop!.Name)
            .Select(m => new UserShopMembershipViewModel
            {
                ShopId = m.ShopId,
                ShopName = m.Shop != null ? m.Shop.Name : "-",
                RoleLabel = m.Role == ShopRole.Owner ? "Sahip" : "Kasiyer",
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();

        var cards = await _context.StampCards
            .AsNoTracking()
            .Where(c => c.UserId == user.Id)
            .OrderByDescending(c => c.LastStampAt ?? c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.CurrentStamps,
                c.LifetimeStamps,
                c.LastStampAt,
                ProgramName = c.Program != null ? c.Program.Name : "-",
                RequiredStamps = c.Program != null ? c.Program.RequiredStamps : 0,
                ShopId = c.Program != null ? c.Program.ShopId : 0,
                ShopName = c.Program != null && c.Program.Shop != null ? c.Program.Shop.Name : "-",
                ShopSlug = c.Program != null && c.Program.Shop != null ? c.Program.Shop.Slug : "",
                Earned = c.Events.Count(e => e.Type == StampEventType.RewardEarned),
                Used = c.Events.Count(e => e.Type == StampEventType.RewardUsed)
            })
            .ToListAsync();

        var staffActions = await _context.StampEvents
            .AsNoTracking()
            .Where(e => e.ActorUserId == user.Id)
            .OrderByDescending(e => e.CreatedAt)
            .Take(10)
            .Select(e => new AdminRecentEventViewModel
            {
                EventId = e.Id,
                CreatedAt = e.CreatedAt,
                ShopName = e.StampCard != null && e.StampCard.Program != null && e.StampCard.Program.Shop != null
                    ? e.StampCard.Program.Shop.Name : "-",
                ProgramName = e.StampCard != null && e.StampCard.Program != null ? e.StampCard.Program.Name : "-",
                EventTypeLabel = e.Type == StampEventType.Stamp ? "Damga"
                    : e.Type == StampEventType.RewardEarned ? "Ödül Kazanıldı" : "Ödül Kullanıldı",
                EventBadgeClass = e.Type == StampEventType.Stamp ? "bg-primary"
                    : e.Type == StampEventType.RewardEarned ? "bg-success" : "bg-warning text-dark",
                SourceLabel = e.Source == StampSource.Tap ? "NFC / QR" : "Kasa Manuel"
            })
            .ToListAsync();

        var vm = new UserDetailsViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            CreatedAt = user.CreatedAt,
            IsLocked = UserAdminRules.IsLocked(user.LockoutEnd, now),
            LockoutEnd = user.LockoutEnd,
            AccessFailedCount = user.AccessFailedCount,
            IsSelf = user.Id == _userManager.GetUserId(User),
            Roles = roles,
            Memberships = memberships,
            Cards = cards.Select(c => new UserCardViewModel
            {
                CardId = c.Id,
                ShopId = c.ShopId,
                ShopName = c.ShopName,
                ShopSlug = c.ShopSlug,
                ProgramName = c.ProgramName,
                CurrentStamps = c.CurrentStamps,
                RequiredStamps = c.RequiredStamps,
                LifetimeStamps = c.LifetimeStamps,
                PendingRewards = StampRules.GetAvailableRewards(c.Earned, c.Used),
                LastStampAt = c.LastStampAt
            }).ToList(),
            StaffActions = staffActions
        };

        return View(vm);
    }

    // POST: /Users/UpdateRoles
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRoles(string id, List<string>? roles)
    {
        var user = await _userManager.FindByIdAsync(id ?? string.Empty);
        if (user == null)
        {
            return NotFound();
        }

        var desired = UserAdminRules.SanitizeRoles(roles);
        var current = UserAdminRules.SanitizeRoles(await _userManager.GetRolesAsync(user));
        var actorId = _userManager.GetUserId(User) ?? string.Empty;

        var error = UserAdminRules.ValidateRoleChange(
            actorId, user.Id, current.Contains(Roles.Admin), desired, await CountInRoleAsync(Roles.Admin));

        if (error != null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        var (toAdd, toRemove) = UserAdminRules.DiffRoles(current, desired);
        if (toAdd.Count == 0 && toRemove.Count == 0)
        {
            TempData["SuccessMessage"] = "Roller zaten bu şekilde; değişiklik yapılmadı.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (toAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, toAdd);
            if (!addResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Rol eklenemedi: " + string.Join(" ", addResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        if (toRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removeResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Rol kaldırılamadı: " + string.Join(" ", removeResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // Açık oturumlar yeni rolleri bir sonraki doğrulamada alsın.
        await _userManager.UpdateSecurityStampAsync(user);

        var note = toRemove.Contains(Roles.Cashier) && await _context.ShopMembers.AnyAsync(m => m.UserId == user.Id)
            ? " Not: Kullanıcı hâlâ işletme personeli listesinde; gerekirse işletme sayfasından çıkarın."
            : string.Empty;

        TempData["SuccessMessage"] = $"Roller güncellendi: {string.Join(", ", desired.Select(UserAdminRules.RoleLabel))}.{note}";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Users/Lock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(string id)
    {
        var user = await _userManager.FindByIdAsync(id ?? string.Empty);
        if (user == null)
        {
            return NotFound();
        }

        var actorId = _userManager.GetUserId(User) ?? string.Empty;
        var targetIsAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin);
        var error = UserAdminRules.ValidateLock(actorId, user.Id, targetIsAdmin, await CountActiveAdminsAsync());

        if (error != null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        await _userManager.SetLockoutEnabledAsync(user, true);
        // Süresiz kilit (100 yıl); Identity girişte LockoutEnd'i kontrol eder (web ve /api/v1/auth/token).
        await _userManager.SetLockoutEndDateAsync(user, _time.GetUtcNow().AddYears(100));
        // Mevcut çerez oturumu da düşsün.
        await _userManager.UpdateSecurityStampAsync(user);

        TempData["SuccessMessage"] = $"'{user.FullName}' hesabı kilitlendi. Kullanıcı web'e ve API'ye giriş yapamaz.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Users/Unlock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id)
    {
        var user = await _userManager.FindByIdAsync(id ?? string.Empty);
        if (user == null)
        {
            return NotFound();
        }

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        TempData["SuccessMessage"] = $"'{user.FullName}' hesabının kilidi açıldı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<Dictionary<string, List<string>>> LoadRolesAsync(List<string> userIds)
    {
        var pairs = await (from ur in _context.UserRoles
                           join r in _context.Roles on ur.RoleId equals r.Id
                           where userIds.Contains(ur.UserId)
                           select new { ur.UserId, r.Name })
                          .ToListAsync();

        return pairs
            .GroupBy(p => p.UserId)
            .ToDictionary(g => g.Key, g => UserAdminRules.SanitizeRoles(g.Select(p => p.Name)));
    }

    private async Task<int> CountInRoleAsync(string role) =>
        await (from ur in _context.UserRoles
               join r in _context.Roles on ur.RoleId equals r.Id
               where r.Name == role
               select ur.UserId).CountAsync();

    private async Task<int> CountActiveAdminsAsync()
    {
        var now = _time.GetUtcNow();
        return await (from ur in _context.UserRoles
                      join r in _context.Roles on ur.RoleId equals r.Id
                      join u in _context.Users on ur.UserId equals u.Id
                      where r.Name == Roles.Admin && (u.LockoutEnd == null || u.LockoutEnd <= now)
                      select u.Id).CountAsync();
    }
}
