using Damgio.Core.Constants;
using Damgio.Core.Enums;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Admin;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public AdminController(AppDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        var totalShops = await _context.Shops.CountAsync();
        var activeShops = await _context.Shops.CountAsync(s => s.IsActive);
        var totalPrograms = await _context.Programs.CountAsync();
        var activePrograms = await _context.Programs.CountAsync(p => p.IsActive);
        var totalDevices = await _context.Devices.CountAsync();
        var activeDevices = await _context.Devices.CountAsync(d => d.IsActive);
        var totalCards = await _context.StampCards.CountAsync();
        var totalCustomers = await _context.StampCards
            .Select(c => c.UserId)
            .Distinct()
            .CountAsync();

        var totalStampsGiven = await _context.StampEvents
            .CountAsync(e => e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned);

        var totalTapStamps = await _context.StampEvents
            .CountAsync(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned)
                             && e.Source == StampSource.Tap);

        var totalManualStamps = await _context.StampEvents
            .CountAsync(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned)
                             && e.Source == StampSource.Manual);

        var totalRewardsEarned = await _context.StampEvents
            .CountAsync(e => e.Type == StampEventType.RewardEarned);

        var totalRewardsUsed = await _context.StampEvents
            .CountAsync(e => e.Type == StampEventType.RewardUsed);

        var recentEvents = await LoadRecentEventsAsync(shopId: null, cutoffUtc: null, take: 8);

        var vm = new AdminDashboardViewModel
        {
            TotalShops = totalShops,
            ActiveShops = activeShops,
            TotalPrograms = totalPrograms,
            ActivePrograms = activePrograms,
            TotalDevices = totalDevices,
            ActiveDevices = activeDevices,
            TotalCards = totalCards,
            TotalCustomers = totalCustomers,
            TotalStampsGiven = totalStampsGiven,
            TotalTapStamps = totalTapStamps,
            TotalManualStamps = totalManualStamps,
            TotalRewardsEarned = totalRewardsEarned,
            TotalRewardsUsed = totalRewardsUsed,
            RecentEvents = recentEvents
        };

        return View(vm);
    }

    // GET: /Admin/Reports
    public async Task<IActionResult> Reports(int? shopId, int days = 30)
    {
        var vm = await BuildReportsViewModelAsync(shopId, days);
        return View(vm);
    }

    // GET: /Admin/ExportReportsCsv
    public async Task<IActionResult> ExportReportsCsv(int? shopId, int days = 30)
    {
        var vm = await BuildReportsViewModelAsync(shopId, days);
        var csvBytes = AdminMetricsCalculator.BuildShopMetricsCsv(vm.ShopMetrics);
        var fileName = $"damgio-rapor-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }

    // GET: /Admin/Summary — Hafta 7: dönem karşılaştırmalı özet rapor
    public async Task<IActionResult> Summary(int? shopId, int days = 30)
    {
        var vm = await BuildSummaryViewModelAsync(shopId, days);
        return View(vm);
    }

    // GET: /Admin/ExportSummaryCsv
    public async Task<IActionResult> ExportSummaryCsv(int? shopId, int days = 30)
    {
        var vm = await BuildSummaryViewModelAsync(shopId, days);
        var csvBytes = AdminSummaryCalculator.BuildProgramSummaryCsv(vm.Programs);
        var fileName = $"damgio-program-ozet-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }

    private async Task<AdminSummaryViewModel> BuildSummaryViewModelAsync(int? shopId, int days)
    {
        var normalizedDays = AdminSummaryCalculator.NormalizeDays(days);
        var (currentStart, previousStart) = AdminSummaryCalculator.GetPeriodWindows(DateTime.UtcNow, normalizedDays);

        var shopOptions = await _context.Shops
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new AdminShopOptionViewModel { Id = s.Id, Name = s.Name })
            .ToListAsync();

        if (shopId.HasValue && shopOptions.All(s => s.Id != shopId.Value))
        {
            shopId = null;
        }

        var programs = await _context.Programs
            .AsNoTracking()
            .Where(p => !shopId.HasValue || p.ShopId == shopId.Value)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.IsActive,
                p.RequiredStamps,
                p.RewardName,
                ShopName = p.Shop != null ? p.Shop.Name : "-"
            })
            .ToListAsync();

        var programIds = programs.Select(p => p.Id).ToList();

        var cards = await _context.StampCards
            .AsNoTracking()
            .Where(c => programIds.Contains(c.ProgramId))
            .Select(c => new { c.Id, c.UserId, c.ProgramId, c.CurrentStamps, c.LifetimeStamps, c.CreatedAt })
            .ToListAsync();

        var events = await _context.StampEvents
            .AsNoTracking()
            .Where(e => e.CreatedAt >= previousStart
                        && e.StampCard != null
                        && programIds.Contains(e.StampCard.ProgramId))
            .Select(e => new
            {
                e.StampCardId,
                UserId = e.StampCard!.UserId,
                ProgramId = e.StampCard.ProgramId,
                e.Type,
                e.CreatedAt
            })
            .ToListAsync();

        static bool IsStamp(StampEventType t) => t is StampEventType.Stamp or StampEventType.RewardEarned;

        var current = events.Where(e => e.CreatedAt >= currentStart).ToList();
        var previous = events.Where(e => e.CreatedAt < currentStart).ToList();

        static SummaryKpiViewModel Kpi(string label, int cur, int prev) => new()
        {
            Label = label,
            Current = cur,
            Previous = prev,
            ChangePercent = AdminSummaryCalculator.ChangePercent(cur, prev)
        };

        var requiredByProgram = programs.ToDictionary(p => p.Id, p => p.RequiredStamps);

        var programRows = programs.Select(p =>
        {
            var programCards = cards.Where(c => c.ProgramId == p.Id).ToList();
            var programEvents = current.Where(e => e.ProgramId == p.Id).ToList();

            return new ProgramSummaryRowViewModel
            {
                ProgramId = p.Id,
                ProgramName = p.Name,
                ShopName = p.ShopName,
                IsActive = p.IsActive,
                RequiredStamps = p.RequiredStamps,
                RewardName = p.RewardName,
                CardCount = programCards.Count,
                ActiveCardsInPeriod = programEvents.Select(e => e.StampCardId).Distinct().Count(),
                StampsInPeriod = programEvents.Count(e => IsStamp(e.Type)),
                RewardsEarnedInPeriod = programEvents.Count(e => e.Type == StampEventType.RewardEarned),
                RewardsUsedInPeriod = programEvents.Count(e => e.Type == StampEventType.RewardUsed),
                AverageLifetimeStamps = AdminSummaryCalculator.Average(programCards.Sum(c => c.LifetimeStamps), programCards.Count),
                NearRewardCards = programCards.Count(c => AdminSummaryCalculator.IsNearReward(c.CurrentStamps, p.RequiredStamps))
            };
        })
        .OrderByDescending(r => r.StampsInPeriod)
        .ThenBy(r => r.ShopName)
        .ThenBy(r => r.ProgramName)
        .ToList();

        var topRaw = current
            .GroupBy(e => e.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Stamps = g.Count(e => IsStamp(e.Type)),
                Rewards = g.Count(e => e.Type == StampEventType.RewardEarned)
            })
            .Where(x => x.Stamps > 0)
            .OrderByDescending(x => x.Stamps)
            .ThenByDescending(x => x.Rewards)
            .Take(10)
            .ToList();

        var topIds = topRaw.Select(x => x.UserId).ToList();
        var topUsers = await _userManager.Users
            .AsNoTracking()
            .Where(u => topIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { u.FullName, u.Email });

        var weekday = new int[7];
        foreach (var e in current.Where(e => IsStamp(e.Type)))
        {
            weekday[AdminSummaryCalculator.WeekdayIndex(e.CreatedAt.ToLocalTime())]++;
        }

        var buckets = new int[4];
        foreach (var c in cards)
        {
            buckets[AdminSummaryCalculator.ProgressBucketIndex(c.CurrentStamps, requiredByProgram.GetValueOrDefault(c.ProgramId))]++;
        }

        return new AdminSummaryViewModel
        {
            SelectedShopId = shopId,
            Days = normalizedDays,
            CurrentStart = currentStart,
            PreviousStart = previousStart,
            Shops = shopOptions,
            Stamps = Kpi("Basılan Damga", current.Count(e => IsStamp(e.Type)), previous.Count(e => IsStamp(e.Type))),
            RewardsEarned = Kpi("Kazanılan Ödül",
                current.Count(e => e.Type == StampEventType.RewardEarned),
                previous.Count(e => e.Type == StampEventType.RewardEarned)),
            RewardsUsed = Kpi("Kullanılan Ödül",
                current.Count(e => e.Type == StampEventType.RewardUsed),
                previous.Count(e => e.Type == StampEventType.RewardUsed)),
            ActiveCustomers = Kpi("Aktif Müşteri",
                current.Select(e => e.UserId).Distinct().Count(),
                previous.Select(e => e.UserId).Distinct().Count()),
            NewCards = Kpi("Yeni Kart",
                cards.Count(c => c.CreatedAt >= currentStart),
                cards.Count(c => c.CreatedAt >= previousStart && c.CreatedAt < currentStart)),
            Programs = programRows,
            TopCustomers = topRaw.Select(x =>
            {
                topUsers.TryGetValue(x.UserId, out var u);
                return new TopCustomerViewModel
                {
                    UserId = x.UserId,
                    FullName = u?.FullName ?? "Müşteri",
                    Email = u?.Email,
                    Stamps = x.Stamps,
                    RewardsEarned = x.Rewards,
                    CardCount = cards.Count(c => c.UserId == x.UserId)
                };
            }).ToList(),
            WeekdayStamps = weekday,
            ProgressBuckets = buckets
        };
    }

    private async Task<AdminReportsViewModel> BuildReportsViewModelAsync(int? shopId, int days)
    {
        var normalizedDays = days is 7 or 30 or 90 or 0 ? days : 30;
        DateTime? cutoffUtc = normalizedDays > 0
            ? DateTime.UtcNow.Date.AddDays(-normalizedDays + 1)
            : null;

        var shops = await _context.Shops
            .Include(s => s.Programs)
                .ThenInclude(p => p.StampCards)
            .Include(s => s.Devices)
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        var eventsQuery = _context.StampEvents
            .Include(e => e.StampCard)
                .ThenInclude(c => c!.Program)
            .AsNoTracking()
            .AsQueryable();

        if (cutoffUtc.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.CreatedAt >= cutoffUtc.Value);
        }

        if (shopId.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.StampCard != null
                                                 && e.StampCard.Program != null
                                                 && e.StampCard.Program.ShopId == shopId.Value);
        }

        var filteredEvents = await eventsQuery
            .Select(e => new
            {
                ShopId = e.StampCard != null && e.StampCard.Program != null ? e.StampCard.Program.ShopId : 0,
                e.Type,
                e.Source,
                e.CreatedAt
            })
            .ToListAsync();

        var eventsByShop = filteredEvents
            .GroupBy(e => e.ShopId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var targetShops = shopId.HasValue
            ? shops.Where(s => s.Id == shopId.Value).ToList()
            : shops;

        var shopRows = targetShops.Select(s =>
        {
            eventsByShop.TryGetValue(s.Id, out var shopEvents);
            shopEvents ??= [];

            var tapStamps = shopEvents.Count(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned) && e.Source == StampSource.Tap);
            var manualStamps = shopEvents.Count(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned) && e.Source == StampSource.Manual);
            var totalStamps = tapStamps + manualStamps;
            var earned = shopEvents.Count(e => e.Type == StampEventType.RewardEarned);
            var used = shopEvents.Count(e => e.Type == StampEventType.RewardUsed);

            return new ShopMetricsRowViewModel
            {
                ShopId = s.Id,
                ShopName = s.Name,
                ShopSlug = s.Slug,
                IsActive = s.IsActive,
                ProgramCount = s.Programs.Count,
                DeviceCount = s.Devices.Count,
                CardCount = s.Programs.Sum(p => p.StampCards.Count),
                TotalStamps = totalStamps,
                TapStamps = tapStamps,
                ManualStamps = manualStamps,
                RewardsEarned = earned,
                RewardsUsed = used,
                RedemptionRatePercent = AdminMetricsCalculator.CalculatePercentage(used, earned)
            };
        })
        .OrderByDescending(r => r.TotalStamps)
        .ThenBy(r => r.ShopName)
        .ToList();

        var dailyActivity = filteredEvents
            .GroupBy(e => e.CreatedAt.ToLocalTime().Date)
            .Select(g => new DailyActivityViewModel
            {
                Date = g.Key,
                TapStamps = g.Count(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned) && e.Source == StampSource.Tap),
                ManualStamps = g.Count(e => (e.Type == StampEventType.Stamp || e.Type == StampEventType.RewardEarned) && e.Source == StampSource.Manual),
                RewardsEarned = g.Count(e => e.Type == StampEventType.RewardEarned),
                RewardsUsed = g.Count(e => e.Type == StampEventType.RewardUsed)
            })
            .OrderByDescending(d => d.Date)
            .Take(14)
            .ToList();

        var totalTap = shopRows.Sum(r => r.TapStamps);
        var totalManual = shopRows.Sum(r => r.ManualStamps);
        var totalAllStamps = totalTap + totalManual;
        var totalEarned = shopRows.Sum(r => r.RewardsEarned);
        var totalUsed = shopRows.Sum(r => r.RewardsUsed);

        var recentEvents = await LoadRecentEventsAsync(shopId, cutoffUtc, take: 25);

        return new AdminReportsViewModel
        {
            SelectedShopId = shopId,
            Days = normalizedDays,
            Shops = shops.Select(s => new AdminShopOptionViewModel { Id = s.Id, Name = s.Name }).ToList(),
            FilteredStamps = totalAllStamps,
            FilteredTapStamps = totalTap,
            FilteredManualStamps = totalManual,
            FilteredRewardsEarned = totalEarned,
            FilteredRewardsUsed = totalUsed,
            TapSharePercent = AdminMetricsCalculator.CalculatePercentage(totalTap, totalAllStamps),
            ManualSharePercent = AdminMetricsCalculator.CalculatePercentage(totalManual, totalAllStamps),
            RedemptionRatePercent = AdminMetricsCalculator.CalculatePercentage(totalUsed, totalEarned),
            ShopMetrics = shopRows,
            DailyActivity = dailyActivity,
            RecentEvents = recentEvents
        };
    }

    private async Task<List<AdminRecentEventViewModel>> LoadRecentEventsAsync(int? shopId, DateTime? cutoffUtc, int take)
    {
        var query = _context.StampEvents
            .Include(e => e.Device)
            .Include(e => e.StampCard!)
                .ThenInclude(c => c.Program!)
                    .ThenInclude(p => p.Shop!)
            .AsNoTracking()
            .AsQueryable();

        if (cutoffUtc.HasValue)
        {
            query = query.Where(e => e.CreatedAt >= cutoffUtc.Value);
        }

        if (shopId.HasValue)
        {
            query = query.Where(e => e.StampCard != null
                                     && e.StampCard.Program != null
                                     && e.StampCard.Program.ShopId == shopId.Value);
        }

        var rawEvents = await query
            .OrderByDescending(e => e.CreatedAt)
            .Take(take)
            .Select(e => new
            {
                e.Id,
                e.CreatedAt,
                e.Type,
                e.Source,
                e.ActorUserId,
                DeviceName = e.Device != null ? e.Device.Name : null,
                CustomerUserId = e.StampCard != null ? e.StampCard.UserId : string.Empty,
                ProgramName = e.StampCard != null && e.StampCard.Program != null ? e.StampCard.Program.Name : "-",
                ShopName = e.StampCard != null && e.StampCard.Program != null && e.StampCard.Program.Shop != null
                    ? e.StampCard.Program.Shop.Name
                    : "-"
            })
            .ToListAsync();

        var userIds = rawEvents
            .SelectMany(e => new[] { e.CustomerUserId, e.ActorUserId })
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct()
            .ToList();

        var users = await _userManager.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { u.FullName, u.Email });

        return rawEvents.Select(e =>
        {
            users.TryGetValue(e.CustomerUserId, out var customer);
            string? actorLabel = null;
            if (!string.IsNullOrEmpty(e.ActorUserId) && users.TryGetValue(e.ActorUserId, out var actor))
            {
                actorLabel = actor.FullName ?? actor.Email;
            }

            var (typeLabel, badgeClass) = e.Type switch
            {
                StampEventType.Stamp => ("Damga", "bg-primary"),
                StampEventType.RewardEarned => ("Ödül Kazanıldı", "bg-success"),
                StampEventType.RewardUsed => ("Ödül Kullanıldı", "bg-warning text-dark"),
                _ => (e.Type.ToString(), "bg-secondary")
            };

            var sourceLabel = e.Source switch
            {
                StampSource.Tap => "NFC / QR",
                StampSource.Manual => "Kasa Manuel",
                _ => e.Source.ToString()
            };

            return new AdminRecentEventViewModel
            {
                EventId = e.Id,
                CreatedAt = e.CreatedAt,
                ShopName = e.ShopName,
                ProgramName = e.ProgramName,
                CustomerName = customer?.FullName ?? "Müşteri",
                CustomerEmail = customer?.Email,
                EventTypeLabel = typeLabel,
                EventBadgeClass = badgeClass,
                SourceLabel = sourceLabel,
                DetailLabel = e.DeviceName ?? actorLabel
            };
        }).ToList();
    }
}
