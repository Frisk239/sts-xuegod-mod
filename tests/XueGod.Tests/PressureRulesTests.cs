using XueGod.Core;
using Xunit;

namespace XueGod.Tests;

public class PressureRulesTests
{
    [Fact]
    public void ComputeCap_DefaultsToSixAndAddsBonus()
    {
        Assert.Equal(6, PressureRules.ComputeCap(0));
        Assert.Equal(8, PressureRules.ComputeCap(2));
        Assert.Equal(9, PressureRules.ComputeCap(3));
        Assert.Equal(6, PressureRules.ComputeCap(-5));
    }

    [Fact]
    public void CalculateGain_TriggersMeltdownExactlyAtCap()
    {
        var under = PressureRules.CalculateGain(currentPressure: 3, delta: 2, cap: 6, alreadyInMeltdown: false);
        Assert.Equal(2, under.ActualGain);
        Assert.Equal(5, under.NewPressure);
        Assert.False(under.TriggeredMeltdown);

        var hit = PressureRules.CalculateGain(currentPressure: 5, delta: 2, cap: 6, alreadyInMeltdown: false);
        Assert.Equal(1, hit.ActualGain);
        Assert.Equal(6, hit.NewPressure);
        Assert.True(hit.TriggeredMeltdown);
    }

    [Fact]
    public void CalculateGain_DoesNotRetriggerMeltdownIfAlreadyInMeltdown()
    {
        var again = PressureRules.CalculateGain(currentPressure: 6, delta: 2, cap: 6, alreadyInMeltdown: true);
        Assert.Equal(0, again.ActualGain);
        Assert.Equal(6, again.NewPressure);
        Assert.False(again.TriggeredMeltdown);
    }

    [Fact]
    public void CalculateGain_XueGodFormStopsAtCapMinusOneWithoutMeltdown()
    {
        var r1 = PressureRules.CalculateGain(currentPressure: 4, delta: 2, cap: 6, alreadyInMeltdown: false, allowTriggerMeltdown: false);
        Assert.Equal(1, r1.ActualGain);
        Assert.Equal(5, r1.NewPressure);
        Assert.False(r1.TriggeredMeltdown);

        var r2 = PressureRules.CalculateGain(currentPressure: 5, delta: 2, cap: 6, alreadyInMeltdown: false, allowTriggerMeltdown: false);
        Assert.Equal(0, r2.ActualGain);
        Assert.Equal(5, r2.NewPressure);
        Assert.False(r2.TriggeredMeltdown);
    }

    [Fact]
    public void CalculateNextTurnDrain_DrainsUpToAvailableEnergyAndCarriesRemainder()
    {
        var fullPaid = PressureRules.CalculateNextTurnDrain(currentPressure: 2, availableEnergy: 3, exemptStacks: 0, hasXueGodForm: false);
        Assert.Equal(2, fullPaid.EnergyLost);
        Assert.Equal(0, fullPaid.RemainingPressure);

        var carryOver = PressureRules.CalculateNextTurnDrain(currentPressure: 5, availableEnergy: 3, exemptStacks: 0, hasXueGodForm: false);
        Assert.Equal(3, carryOver.EnergyLost);
        Assert.Equal(2, carryOver.RemainingPressure);
    }

    [Fact]
    public void CalculateNextTurnDrain_RespectsExemptStacksAndXueGodForm()
    {
        var exempted = PressureRules.CalculateNextTurnDrain(currentPressure: 4, availableEnergy: 3, exemptStacks: 2, hasXueGodForm: false);
        Assert.Equal(2, exempted.ExemptConsumed);
        Assert.Equal(2, exempted.EnergyLost);
        Assert.Equal(0, exempted.RemainingPressure);

        var form = PressureRules.CalculateNextTurnDrain(currentPressure: 5, availableEnergy: 3, exemptStacks: 2, hasXueGodForm: true);
        Assert.Equal(0, form.EnergyLost);
        Assert.Equal(0, form.ExemptConsumed);
        Assert.Equal(5, form.RemainingPressure);
    }
}
