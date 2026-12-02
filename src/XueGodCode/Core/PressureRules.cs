namespace XueGod.Core;

/// <summary>
/// Pure, deterministic domain math for XueGod's Pressure Overdraft mechanic (ADR-0002).
/// Intentionally decoupled from Godot/STS2 runtime so every edge case is unit-testable.
/// </summary>
public static class PressureRules
{
    public const int DefaultPressureCap = 6;
    public const int MeltdownVulnerableStacks = 1;
    public const int DaydreamTurnEndHpLoss = 3;

    public readonly record struct GainResult(int ActualGain, int NewPressure, bool TriggeredMeltdown);
    public readonly record struct DrainResult(int EnergyLost, int ExemptConsumed, int RemainingPressure);

    public static int ComputeCap(int bonusCap) => Math.Max(1, DefaultPressureCap + Math.Max(0, bonusCap));

    /// <summary>
    /// Computes how much pressure is actually added and whether Meltdown triggers.
    /// When <paramref name="allowTriggerMeltdown"/> is false (e.g., XueGod Form start-of-turn fuel),
    /// pressure is capped at <c>cap - 1</c> so the form never self-triggers Meltdown.
    /// </summary>
    public static GainResult CalculateGain(
        int currentPressure,
        int delta,
        int cap,
        bool alreadyInMeltdown,
        bool allowTriggerMeltdown = true)
    {
        if (delta <= 0 || cap <= 0)
            return new GainResult(0, Math.Max(0, currentPressure), false);

        var safeCurrent = Math.Max(0, currentPressure);

        if (!allowTriggerMeltdown)
        {
            var safeCeiling = Math.Max(0, cap - 1);
            if (safeCurrent >= safeCeiling)
                return new GainResult(0, safeCurrent, false);

            var newSafe = Math.Min(safeCeiling, safeCurrent + delta);
            return new GainResult(newSafe - safeCurrent, newSafe, false);
        }

        var next = Math.Min(cap, safeCurrent + delta);
        var actual = Math.Max(0, next - safeCurrent);
        var triggersMeltdown = !alreadyInMeltdown && next >= cap;
        return new GainResult(actual, next, triggersMeltdown);
    }

    /// <summary>
    /// Computes next-turn energy drain after energy reset:
    /// - XueGod Form neutralizes drain and keeps all pressure intact.
    /// - PressureExempt absorbs up to its stack count before draining energy.
    /// - Otherwise drains min(availableEnergy, pressureAfterExempt) and carries over any unpaid remainder.
    /// </summary>
    public static DrainResult CalculateNextTurnDrain(
        int currentPressure,
        int availableEnergy,
        int exemptStacks,
        bool hasXueGodForm)
    {
        var pressure = Math.Max(0, currentPressure);
        if (pressure == 0 || hasXueGodForm)
            return new DrainResult(0, 0, pressure);

        var exempt = Math.Max(0, exemptStacks);
        var exemptUsed = Math.Min(exempt, pressure);
        var payable = pressure - exemptUsed;

        var energy = Math.Max(0, availableEnergy);
        var energyLost = Math.Min(energy, payable);
        var remaining = pressure - exemptUsed - energyLost;

        return new DrainResult(energyLost, exemptUsed, remaining);
    }
}
