using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using XueGod.Core;
using XueGod.Extensions;

namespace XueGod.Powers;

public abstract class XueGodPowerModel : CustomPowerModel
{
    public override string CustomPackedIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();

    public override string CustomBigIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();

    internal void TriggerFlash() => Flash();
}

/// <summary>
/// 压力：核心可叠层负担/资源状态。下回合能量重置后按 min(能量, 压力) 扣能并结转余债。
/// </summary>
public sealed class PressurePower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterEnergyReset(Player player)
    {
        if (player.Creature != Owner) return;

        var hasForm = Owner.HasPower<XueGodFormPower>();
        var exemptPower = Owner.GetPower<PressureExemptPower>();
        var exemptAmount = exemptPower?.Amount ?? 0;
        var currentEnergy = player.PlayerCombatState?.Energy ?? 0;

        var result = PressureRules.CalculateNextTurnDrain(
            Amount,
            currentEnergy,
            exemptAmount,
            hasForm);

        if (exemptPower != null && result.ExemptConsumed > 0)
        {
            exemptPower.TriggerFlash();
            await PowerCmd.Remove(exemptPower);
        }

        if (result.EnergyLost > 0)
        {
            Flash();
            await PlayerCmd.LoseEnergy(result.EnergyLost, player);
        }

        var consumed = Amount - result.RemainingPressure;
        if (consumed > 0)
        {
            if (result.RemainingPressure <= 0)
            {
                await PowerCmd.Remove(this);
            }
            else
            {
                await PowerCmd.ModifyAmount(new BlockingPlayerChoiceContext(), this, -consumed, Owner, null);
            }
        }
    }
}

/// <summary>
/// 破防：触及压力上限时触发，持续至本回合结束；本回合禁止再获得透支收益。
/// </summary>
public sealed class MeltdownPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task BeforeSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner.Player?.Creature.Side != side) return;
        await PowerCmd.Remove(this);
    }
}

/// <summary>
/// 免压：下回合结算压力时免除至多 Amount 点能量扣除（由「小鸟，宝贝」施加）。
/// </summary>
public sealed class PressureExemptPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        // If player had 0 pressure at energy reset, clear leftover exemption once turn begins
        if (player.Creature != Owner) return;
        await PowerCmd.Remove(this);
    }
}
