using Damgio.Core.Common;
using Damgio.Core.Constants;
using Damgio.Core.Entities;
using Damgio.Infrastructure.Data;
using Damgio.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Controllers;

/// <summary>
/// Admin NFC sayaç cihazları ("tokmak") yönetim denetleyicisi.
/// Karar D09: Cihaz gizli anahtarları (k) veritabanında asla açık metin olarak tutulmaz,
/// yalnızca SHA-256 özeti saklanır ve oluşturma/yenileme anında tek seferlik gösterilir.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public class DevicesController : Controller
{
    private readonly AppDbContext _context;

    public DevicesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Devices
    public async Task<IActionResult> Index(int? shopId)
    {
        var query = _context.Devices
            .Include(d => d.Shop)
            .Include(d => d.Program)
            .AsNoTracking()
            .AsQueryable();

        string? filterShopName = null;
        if (shopId.HasValue)
        {
            query = query.Where(d => d.ShopId == shopId.Value);
            var shop = await _context.Shops.AsNoTracking().FirstOrDefaultAsync(s => s.Id == shopId.Value);
            filterShopName = shop?.Name;
        }

        var devices = await query
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        var deviceIds = devices.Select(d => d.Id).ToList();
        var tapCounts = await _context.StampEvents
            .AsNoTracking()
            .Where(e => e.DeviceId.HasValue && deviceIds.Contains(e.DeviceId.Value))
            .GroupBy(e => e.DeviceId!.Value)
            .Select(g => new { DeviceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DeviceId, x => x.Count);

        var items = devices.Select(d => new DeviceListItemViewModel
        {
            Id = d.Id,
            ShopId = d.ShopId,
            ShopName = d.Shop?.Name ?? "-",
            ShopSlug = d.Shop?.Slug ?? string.Empty,
            ProgramId = d.ProgramId,
            ProgramName = d.Program?.Name ?? "-",
            Name = d.Name,
            KeyHashPrefix = d.KeyHash.Length >= 12 ? d.KeyHash[..12] + "…" : d.KeyHash,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            RotatedAt = d.RotatedAt,
            TapCount = tapCounts.GetValueOrDefault(d.Id, 0)
        }).ToList();

        var vm = new DeviceListViewModel
        {
            FilterShopId = shopId,
            FilterShopName = filterShopName,
            Devices = items,
            RevealedDeviceName = TempData["RevealedDeviceName"] as string,
            RevealedKey = TempData["RevealedKey"] as string,
            RevealedTapUrl = TempData["RevealedTapUrl"] as string,
            RevealedIsRotation = TempData["RevealedIsRotation"] as bool? ?? false
        };

        return View(vm);
    }

    // GET: /Devices/Create
    public async Task<IActionResult> Create(int? shopId)
    {
        await PopulateCreateViewDataAsync(shopId);
        return View(new DeviceCreateInputModel
        {
            ShopId = shopId ?? 0,
            IsActive = true
        });
    }

    // POST: /Devices/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceCreateInputModel model)
    {
        var shop = await _context.Shops
            .Include(s => s.Programs)
            .FirstOrDefaultAsync(s => s.Id == model.ShopId);

        if (shop is null)
        {
            ModelState.AddModelError(nameof(model.ShopId), "Seçilen işletme bulunamadı.");
        }
        else if (!shop.Programs.Any(p => p.Id == model.ProgramId))
        {
            ModelState.AddModelError(nameof(model.ProgramId), "Seçilen sadakat programı bu işletmeye ait değil.");
        }

        var rawKey = string.IsNullOrWhiteSpace(model.CustomKey)
            ? DeviceKeyHelper.GenerateRandomKey()
            : model.CustomKey.Trim();

        var keyHash = DeviceKeyHelper.ComputeHash(rawKey);
        if (await _context.Devices.AnyAsync(d => d.KeyHash == keyHash))
        {
            ModelState.AddModelError(nameof(model.CustomKey), "Bu cihaz anahtarı sistemde başka bir cihaz tarafından kullanılıyor.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateViewDataAsync(model.ShopId);
            return View(model);
        }

        var device = new Device
        {
            ShopId = model.ShopId,
            ProgramId = model.ProgramId,
            Name = model.Name.Trim(),
            KeyHash = keyHash,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Devices.Add(device);
        await _context.SaveChangesAsync();

        var relativeTapUrl = $"/s/{shop!.Slug}/tap?k={Uri.EscapeDataString(rawKey)}";
        var fullTapUrl = $"{Request.Scheme}://{Request.Host}{relativeTapUrl}";

        TempData["SuccessMessage"] = $"'{device.Name}' NFC cihazı oluşturuldu.";
        TempData["RevealedDeviceName"] = device.Name;
        TempData["RevealedKey"] = rawKey;
        TempData["RevealedTapUrl"] = fullTapUrl;
        TempData["RevealedIsRotation"] = false;

        return RedirectToAction(nameof(Index), new { shopId = device.ShopId });
    }

    // POST: /Devices/RotateKey/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RotateKey(int id, int? returnShopId)
    {
        var device = await _context.Devices
            .Include(d => d.Shop)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (device is null)
        {
            TempData["ErrorMessage"] = "Cihaz bulunamadı.";
            return RedirectToAction(nameof(Index), new { shopId = returnShopId });
        }

        var newKey = DeviceKeyHelper.GenerateRandomKey();
        device.KeyHash = DeviceKeyHelper.ComputeHash(newKey);
        device.RotatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var slug = device.Shop?.Slug ?? string.Empty;
        var relativeTapUrl = $"/s/{slug}/tap?k={Uri.EscapeDataString(newKey)}";
        var fullTapUrl = $"{Request.Scheme}://{Request.Host}{relativeTapUrl}";

        TempData["SuccessMessage"] = $"'{device.Name}' cihazının gizli anahtarı yenilendi. Eski NFC etiketi artık geçersizdir.";
        TempData["RevealedDeviceName"] = device.Name;
        TempData["RevealedKey"] = newKey;
        TempData["RevealedTapUrl"] = fullTapUrl;
        TempData["RevealedIsRotation"] = true;

        return RedirectToAction(nameof(Index), new { shopId = returnShopId });
    }

    // POST: /Devices/ToggleStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id, int? returnShopId)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device is null)
        {
            TempData["ErrorMessage"] = "Cihaz bulunamadı.";
            return RedirectToAction(nameof(Index), new { shopId = returnShopId });
        }

        device.IsActive = !device.IsActive;
        await _context.SaveChangesAsync();

        var stateText = device.IsActive ? "aktif" : "pasif";
        TempData["SuccessMessage"] = $"'{device.Name}' cihazı {stateText} duruma getirildi.";

        return RedirectToAction(nameof(Index), new { shopId = returnShopId });
    }

    // POST: /Devices/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? returnShopId)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device is null)
        {
            TempData["ErrorMessage"] = "Cihaz bulunamadı.";
            return RedirectToAction(nameof(Index), new { shopId = returnShopId });
        }

        var name = device.Name;
        _context.Devices.Remove(device);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{name}' cihazı silindi. Geçmiş damga kayıtları korundu.";
        return RedirectToAction(nameof(Index), new { shopId = returnShopId });
    }

    private async Task PopulateCreateViewDataAsync(int? selectedShopId)
    {
        var shops = await _context.Shops
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name })
            .ToListAsync();

        var programs = await _context.Programs
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new DeviceProgramOption
            {
                Id = p.Id,
                ShopId = p.ShopId,
                Name = p.Name
            })
            .ToListAsync();

        ViewData["Shops"] = new SelectList(shops, "Id", "Name", selectedShopId);
        ViewData["ProgramOptions"] = programs;
    }
}
