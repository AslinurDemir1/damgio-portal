using Damgio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Damgio.Tests;

/// <summary>
/// EF Core silently ignores a migration class without <c>[DbContext]</c> / <c>[Migration]</c>:
/// the schema change is never applied and nothing fails. These tests catch that without a database.
/// </summary>
public class MigrationTests
{
    [Fact]
    public void EveryMigrationClass_IsDiscoveredByEfCore()
    {
        using var db = CreateContext();
        var classes = typeof(AppDbContext).Assembly.GetTypes()
            .Count(t => t.IsSubclassOf(typeof(Migration)) && !t.IsAbstract);

        Assert.Equal(classes, db.Database.GetMigrations().Count());
    }

    [Fact]
    public void Model_HasNoChangesMissingFromMigrations()
    {
        using var db = CreateContext();
        Assert.False(db.Database.HasPendingModelChanges());
    }

    private static AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options);
}
