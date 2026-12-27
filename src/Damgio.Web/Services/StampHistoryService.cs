using Damgio.Core.Enums;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Api.StampCards;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Services;

/// <summary>Paging and filter options for a card's stamp history.</summary>
public sealed record StampHistoryQuery(int Page = 1, int PageSize = StampHistoryQuery.DefaultPageSize, StampEventType? Type = null)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Clamps page to ≥ 1 and page size to 1..<see cref="MaxPageSize"/>.</summary>
    public StampHistoryQuery Normalize() => this with
    {
        Page = Math.Max(1, Page),
        PageSize = Math.Clamp(PageSize, 1, MaxPageSize),
    };
}

/// <summary>Reads the StampEvents history of one card (newest first). Access checks are the caller's job.</summary>
public interface IStampHistoryService
{
    /// <param name="cardId">Card whose history is read.</param>
    /// <param name="query">Paging / type filter.</param>
    /// <param name="includeActors">
    /// True for staff screens (cashier/admin see who stamped). False for the customer: actor ids and names are left out.
    /// </param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<StampEventPageDto> GetCardEventsAsync(
        int cardId,
        StampHistoryQuery query,
        bool includeActors,
        CancellationToken cancellationToken = default);
}

public sealed class StampHistoryService : IStampHistoryService
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public StampHistoryService(AppDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<StampEventPageDto> GetCardEventsAsync(
        int cardId,
        StampHistoryQuery query,
        bool includeActors,
        CancellationToken cancellationToken = default)
    {
        var q = query.Normalize();

        var events = _context.StampEvents
            .AsNoTracking()
            .Where(e => e.StampCardId == cardId);

        if (q.Type is { } type)
        {
            events = events.Where(e => e.Type == type);
        }

        var total = await events.CountAsync(cancellationToken);

        var rows = await events
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(e => new
            {
                e.Id,
                e.StampCardId,
                e.Type,
                e.Source,
                e.ActorUserId,
                e.DeviceId,
                DeviceName = e.Device != null ? e.Device.Name : null,
                e.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        var actorNames = new Dictionary<string, string>();
        if (includeActors)
        {
            var actorIds = rows
                .Where(r => r.ActorUserId != null)
                .Select(r => r.ActorUserId!)
                .Distinct()
                .ToList();

            if (actorIds.Count > 0)
            {
                actorNames = await _userManager.Users
                    .AsNoTracking()
                    .Where(u => actorIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
            }
        }

        var items = rows.Select(r => new StampEventDto
        {
            Id = r.Id,
            StampCardId = r.StampCardId,
            Type = r.Type.ToString(),
            Source = r.Source.ToString(),
            TypeLabel = StampEventLabels.TypeLabel(r.Type),
            SourceLabel = StampEventLabels.SourceLabel(r.Source),
            ActorUserId = includeActors ? r.ActorUserId : null,
            ActorUserName = includeActors && r.ActorUserId != null && actorNames.TryGetValue(r.ActorUserId, out var name)
                ? name
                : null,
            DeviceId = r.DeviceId,
            DeviceName = r.DeviceName,
            CreatedAt = r.CreatedAt,
        }).ToList();

        return new StampEventPageDto
        {
            StampCardId = cardId,
            Page = q.Page,
            PageSize = q.PageSize,
            TotalCount = total,
            Items = items,
        };
    }
}
