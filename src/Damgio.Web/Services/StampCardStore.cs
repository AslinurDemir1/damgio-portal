using Damgio.Core.Entities;
using Damgio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Services;

/// <summary>
/// Opening and locking stamp cards, shared by the card page and both NFC tap endpoints (web and API),
/// so concurrent first requests never hit the unique (UserId, ProgramId) index error.
/// </summary>
public static class StampCardStore
{
    /// <summary>Creates the customer's card for the program unless it already exists.</summary>
    public static Task EnsureStampCardAsync(this AppDbContext context, string userId, int programId, DateTime nowUtc) =>
        context.Database.ExecuteSqlAsync($"""
            INSERT INTO "StampCards" ("UserId", "ProgramId", "CurrentStamps", "LifetimeStamps", "CreatedAt", "UpdatedAt")
            VALUES ({userId}, {programId}, 0, 0, {nowUtc}, {nowUtc})
            ON CONFLICT ("UserId", "ProgramId") DO NOTHING
            """);

    /// <summary>
    /// Opens the card if needed and locks its row until the current transaction ends.
    /// Must be called inside a transaction. Read the clock again afterwards: the lock may have waited.
    /// </summary>
    public static async Task<StampCard> OpenAndLockStampCardAsync(
        this AppDbContext context, string userId, int programId, DateTime nowUtc)
    {
        await context.EnsureStampCardAsync(userId, programId, nowUtc);
        await context.Database.ExecuteSqlAsync($"""
            SELECT 1 FROM "StampCards" WHERE "UserId" = {userId} AND "ProgramId" = {programId} FOR UPDATE
            """);

        return await context.StampCards.FirstAsync(c => c.UserId == userId && c.ProgramId == programId);
    }
}
