using Damgio.Core.Constants;

namespace Damgio.Web.Services;

/// <summary>
/// Hafta 7 — Kullanıcı yönetimi kuralları (rol değiştirme, hesap kilitleme, sayfalama).
/// Veritabanına dokunmaz; tüm kurallar birim testleriyle doğrulanır.
/// </summary>
public static class UserAdminRules
{
    public const int PageSize = 20;

    /// <summary>Formdan gelen rol listesini yalnızca bilinen rollere indirger (tekrarsız, sabit sırada).</summary>
    public static List<string> SanitizeRoles(IEnumerable<string?>? roles)
    {
        if (roles is null)
        {
            return [];
        }

        var requested = new HashSet<string>(
            roles.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r!.Trim()),
            StringComparer.OrdinalIgnoreCase);

        return Roles.All.Where(requested.Contains).ToList();
    }

    /// <summary>Mevcut ve istenen roller arasındaki farkı döner: eklenecek ve çıkarılacak roller.</summary>
    public static (List<string> ToAdd, List<string> ToRemove) DiffRoles(IEnumerable<string> current, IEnumerable<string> desired)
    {
        var currentSet = new HashSet<string>(current, StringComparer.OrdinalIgnoreCase);
        var desiredSet = new HashSet<string>(desired, StringComparer.OrdinalIgnoreCase);

        var toAdd = Roles.All.Where(r => desiredSet.Contains(r) && !currentSet.Contains(r)).ToList();
        var toRemove = Roles.All.Where(r => currentSet.Contains(r) && !desiredSet.Contains(r)).ToList();
        return (toAdd, toRemove);
    }

    /// <summary>
    /// Rol değişikliğinin yapılıp yapılamayacağını denetler. Hata yoksa <c>null</c> döner.
    /// Kurallar: en az bir rol kalmalı; admin kendi Admin rolünü kaldıramaz; son Admin'in rolü kaldırılamaz.
    /// </summary>
    public static string? ValidateRoleChange(
        string actorUserId,
        string targetUserId,
        bool targetIsAdmin,
        IReadOnlyCollection<string> desiredRoles,
        int adminCount)
    {
        if (desiredRoles.Count == 0)
        {
            return "Kullanıcının en az bir rolü olmalı.";
        }

        var keepsAdmin = desiredRoles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase);
        if (targetIsAdmin && !keepsAdmin)
        {
            if (string.Equals(actorUserId, targetUserId, StringComparison.Ordinal))
            {
                return "Kendi Admin rolünüzü kaldıramazsınız.";
            }

            if (adminCount <= 1)
            {
                return "Sistemdeki son Admin'in rolü kaldırılamaz.";
            }
        }

        return null;
    }

    /// <summary>Hesap kilitlemenin yapılıp yapılamayacağını denetler. Hata yoksa <c>null</c> döner.</summary>
    public static string? ValidateLock(string actorUserId, string targetUserId, bool targetIsAdmin, int activeAdminCount)
    {
        if (string.Equals(actorUserId, targetUserId, StringComparison.Ordinal))
        {
            return "Kendi hesabınızı kilitleyemezsiniz.";
        }

        if (targetIsAdmin && activeAdminCount <= 1)
        {
            return "Sistemdeki son aktif Admin kilitlenemez.";
        }

        return null;
    }

    /// <summary>Kilit bitiş tarihi gelecekteyse hesap kilitlidir.</summary>
    public static bool IsLocked(DateTimeOffset? lockoutEnd, DateTimeOffset nowUtc) =>
        lockoutEnd.HasValue && lockoutEnd.Value > nowUtc;

    public static int TotalPages(int totalCount, int pageSize = PageSize) =>
        totalCount <= 0 || pageSize <= 0 ? 1 : (totalCount + pageSize - 1) / pageSize;

    public static int ClampPage(int page, int totalPages) =>
        page < 1 ? 1 : page > Math.Max(1, totalPages) ? Math.Max(1, totalPages) : page;

    /// <summary>Arama metnini kırpar; 2–100 karakter dışındaysa aramayı yok sayar.</summary>
    public static string? NormalizeSearch(string? query)
    {
        var text = query?.Trim();
        return string.IsNullOrEmpty(text) || text.Length < 2 || text.Length > 100 ? null : text;
    }

    /// <summary>Rol adının Türkçe etiketi.</summary>
    public static string RoleLabel(string role) => role switch
    {
        Roles.Admin => "Admin",
        Roles.Cashier => "Kasiyer",
        Roles.Customer => "Müşteri",
        _ => role
    };
}
