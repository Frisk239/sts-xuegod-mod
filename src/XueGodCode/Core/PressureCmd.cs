using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Cards;
using XueGod.Powers;
using XueGod.Relics;

namespace XueGod.Core;

/// <summary>
/// Single authoritative combat gateway for all Pressure gains, removals, Meltdown triggers,
/// and Pressure-change listeners (TopStudentNotes, SteadyNervesPower).
/// </summary>
public static class PressureCmd
{
    public static int GetPressure(Creature? creature) =>
        creature?.GetPowerAmount<PressurePower>() ?? 0;

    public static int GetPressureCap(Creature? creature)
    {
        var bonus = creature?.GetPowerAmount<PressureMasterPower>() ?? 0;
        return PressureRules.ComputeCap(bonus);
    }

    public static bool IsInMeltdown(Creature? creature) =>
        creature?.HasPower<MeltdownPower>() ?? false;

    /// <summary>
    /// Applies Pressure to a player creature, triggers TopStudentNotes & SteadyNerves on actual gain,
    /// and triggers Meltdown (1 Vulnerable + Daydream in hand) upon reaching the cap.
    /// </summary>
    public static async Task<int> GainPressure(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount,
        CardModel? cardSource,
        bool allowTriggerMeltdown = true)
    {
        if (amount <= 0) return 0;

        var creature = player.Creature;
        var current = GetPressure(creature);
        var cap = GetPressureCap(creature);
        var alreadyMeltdown = IsInMeltdown(creature);

        var result = PressureRules.CalculateGain(current, amount, cap, alreadyMeltdown, allowTriggerMeltdown);

        if (result.ActualGain > 0)
        {
            await PowerCmd.Apply<PressurePower>(choiceContext, creature, result.ActualGain, creature, cardSource);
            await NotifyPressureChanged(choiceContext, player, gained: true);
        }

        if (result.TriggeredMeltdown)
        {
            await TriggerMeltdown(choiceContext, player, cardSource);
        }

        return result.ActualGain;
    }

    /// <summary>
    /// Removes up to <paramref name="maxAmount"/> stacks of Pressure from the player and notifies listeners.
    /// Returns the exact number of stacks removed.
    /// </summary>
    public static async Task<int> RemovePressure(
        PlayerChoiceContext choiceContext,
        Player player,
        int maxAmount,
        CardModel? cardSource)
    {
        if (maxAmount <= 0) return 0;

        var creature = player.Creature;
        var power = creature.GetPower<PressurePower>();
        if (power == null || power.Amount <= 0) return 0;

        var toRemove = Math.Min(power.Amount, maxAmount);
        if (toRemove >= power.Amount)
        {
            await PowerCmd.Remove(power);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, power, -toRemove, creature, cardSource);
        }

        await NotifyPressureChanged(choiceContext, player, gained: false);
        return toRemove;
    }

    public static Task<int> ClearAllPressure(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? cardSource)
    {
        var current = GetPressure(player.Creature);
        return current <= 0
            ? Task.FromResult(0)
            : RemovePressure(choiceContext, player, current, cardSource);
    }

    private static async Task TriggerMeltdown(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? cardSource)
    {
        var creature = player.Creature;
        await PowerCmd.Apply<MeltdownPower>(choiceContext, creature, 1m, creature, cardSource);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, creature, PressureRules.MeltdownVulnerableStacks, creature, cardSource);

        var combatState = creature.CombatState;
        if (combatState != null)
        {
            var daydream = combatState.CreateCard<Daydream>(player);
            await CardPileCmd.AddGeneratedCardToCombat(daydream, PileType.Hand, player);
        }
    }

    private static async Task NotifyPressureChanged(
        PlayerChoiceContext choiceContext,
        Player player,
        bool gained)
    {
        var creature = player.Creature;

        if (gained)
        {
            var notes = player.Relics.OfType<TopStudentNotes>().FirstOrDefault();
            if (notes != null)
            {
                await notes.OnPressureGained(choiceContext, player);
            }
        }

        var steady = creature.GetPower<SteadyNervesPower>();
        if (steady != null && steady.Amount > 0)
        {
            steady.TriggerFlash();
            await CreatureCmd.GainBlock(creature, steady.Amount, ValueProp.Unpowered, null);
        }
    }
}
