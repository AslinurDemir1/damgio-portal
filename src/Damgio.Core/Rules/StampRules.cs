using Damgio.Core.Entities;
using Damgio.Core.Enums;

namespace Damgio.Core.Rules;

/// <summary>Outcome of <see cref="StampRules.ApplyStamp"/>.</summary>
public enum StampOutcome
{
    /// <summary>One stamp was added; the cycle continues.</summary>
    Stamped = 0,

    /// <summary>The stamp completed the cycle: a reward was earned and <c>CurrentStamps</c> was reset (D08).</summary>
    RewardEarned = 1,

    /// <summary>Nothing changed: the cooldown (D07) is still running.</summary>
    Cooldown = 2,
}

/// <summary>Result of applying one stamp to a card.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="EventType">History row to write, or <c>null</c> when nothing changed.</param>
/// <param name="RemainingCooldownSeconds">Seconds left until the next stamp is allowed (only for <see cref="StampOutcome.Cooldown"/>).</param>
public sealed record StampResult(StampOutcome Outcome, StampEventType? EventType, int RemainingCooldownSeconds)
{
    public bool Changed => Outcome != StampOutcome.Cooldown;
}

/// <summary>
/// Pure domain rules for stamp cards: cooldown (D07), reward cycle (D08) and reward balance.
/// No database access, so every rule is unit-testable and the web, desk and API flows share one implementation.
/// </summary>
public static class StampRules
{
    /// <summary>Seconds until the card may receive another stamp (0 = allowed now).</summary>
    public static int GetRemainingCooldownSeconds(DateTime? lastStampAt, int cooldownSeconds, DateTime nowUtc)
    {
        if (!lastStampAt.HasValue || cooldownSeconds <= 0)
        {
            return 0;
        }

        var elapsed = (nowUtc - lastStampAt.Value).TotalSeconds;
        if (elapsed >= cooldownSeconds)
        {
            return 0;
        }

        return (int)Math.Ceiling(cooldownSeconds - elapsed);
    }

    /// <summary>
    /// Adds one stamp to <paramref name="card"/> unless the cooldown is active.
    /// Reaching <c>RequiredStamps</c> resets <c>CurrentStamps</c> to 0 and reports <see cref="StampOutcome.RewardEarned"/> (D08).
    /// The caller writes the returned <see cref="StampResult.EventType"/> as a <see cref="StampEvent"/> in the same transaction (D07).
    /// </summary>
    public static StampResult ApplyStamp(StampCard card, LoyaltyProgram program, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(program);

        var remaining = GetRemainingCooldownSeconds(card.LastStampAt, program.StampCooldownSeconds, nowUtc);
        if (remaining > 0)
        {
            return new StampResult(StampOutcome.Cooldown, null, remaining);
        }

        var required = Math.Max(1, program.RequiredStamps);
        var next = card.CurrentStamps + 1;

        card.LifetimeStamps += 1;
        card.LastStampAt = nowUtc;
        card.UpdatedAt = nowUtc;

        if (next >= required)
        {
            card.CurrentStamps = 0;
            return new StampResult(StampOutcome.RewardEarned, StampEventType.RewardEarned, 0);
        }

        card.CurrentStamps = next;
        return new StampResult(StampOutcome.Stamped, StampEventType.Stamp, 0);
    }

    /// <summary>Rewards earned but not yet used. Never negative.</summary>
    public static int GetAvailableRewards(IEnumerable<StampEventType> eventTypes)
    {
        ArgumentNullException.ThrowIfNull(eventTypes);

        var earned = 0;
        var used = 0;
        foreach (var type in eventTypes)
        {
            if (type == StampEventType.RewardEarned) earned++;
            else if (type == StampEventType.RewardUsed) used++;
        }

        return Math.Max(0, earned - used);
    }

    /// <summary>Rewards earned but not yet used, from pre-aggregated counts. Never negative.</summary>
    public static int GetAvailableRewards(int earnedCount, int usedCount) => Math.Max(0, earnedCount - usedCount);
}
