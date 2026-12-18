namespace Damgio.Web.Models.Admin;

/// <summary>Hafta 7 — /Users listesi.</summary>
public class UserListViewModel
{
    public string? Query { get; set; }
    public string? Role { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    public int AdminCount { get; set; }
    public int CashierCount { get; set; }
    public int CustomerCount { get; set; }
    public int LockedCount { get; set; }

    public List<UserRowViewModel> Users { get; set; } = new();
}

public class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool IsLocked { get; set; }
    public int CardCount { get; set; }
    public int ShopCount { get; set; }
}

/// <summary>Hafta 7 — /Users/Details/{id}.</summary>
public class UserDetailsViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsLocked { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public int AccessFailedCount { get; set; }
    public bool IsSelf { get; set; }

    public List<string> Roles { get; set; } = new();
    public List<UserShopMembershipViewModel> Memberships { get; set; } = new();
    public List<UserCardViewModel> Cards { get; set; } = new();
    public List<AdminRecentEventViewModel> StaffActions { get; set; } = new();
}

public class UserShopMembershipViewModel
{
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string RoleLabel { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UserCardViewModel
{
    public int CardId { get; set; }
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string ShopSlug { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public int CurrentStamps { get; set; }
    public int RequiredStamps { get; set; }
    public int LifetimeStamps { get; set; }
    public int PendingRewards { get; set; }
    public DateTime? LastStampAt { get; set; }
}
