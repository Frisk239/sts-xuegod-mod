using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Core;

namespace XueGod.Powers;

/// <summary>
/// 稳如老狗：每当你获得或失去压力时，获得 Amount 点格挡（由 PressureCmd 统一驱动）。
/// </summary>
public sealed class SteadyNervesPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.FromPower<PressurePower>()
    ];
}

/// <summary>
/// 卷狗：每回合开始循环 Amount 次，使用确定性 RNG 随机抽 1 张牌或获得 1 点能量。
/// </summary>
public sealed class GrindPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;

        var rng = player.RunState.Rng.CombatCardGeneration;
        Flash();

        for (var i = 0; i < Amount; i++)
        {
            if (rng.NextInt(2) == 0)
            {
                await CardPileCmd.Draw(choiceContext, 1m, player, fromHandDraw: false);
            }
            else
            {
                await PlayerCmd.GainEnergy(1m, player);
            }
        }
    }
}

/// <summary>
/// 学神形态：压力不再扣除能量；每回合开始获得 2 * Amount 层压力（至多增至上限 - 1，不会自爆破防）。
/// </summary>
public sealed class XueGodFormPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PressurePower>()
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;

        Flash();
        await PressureCmd.GainPressure(
            choiceContext,
            player,
            Amount * 2,
            cardSource: null,
            allowTriggerMeltdown: false);
    }
}

/// <summary>
/// 抗压之王：压力上限提高 Amount；回合结束时每有 1 层压力获得 Amount 点格挡。
/// </summary>
public sealed class PressureMasterPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.FromPower<PressurePower>()
    ];

    public override async Task BeforeSideTurnEndEarly(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner.Player?.Creature.Side != side) return;

        var pressure = PressureCmd.GetPressure(Owner);
        if (pressure <= 0) return;

        Flash();
        await CreatureCmd.GainBlock(Owner, pressure * Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>
/// 爆肝蓄力：本回合你打出的下 Amount 张攻击牌伤害翻倍，回合结束清除（由「熬夜冲刺」施加）。
/// </summary>
public sealed class DoubleNextAttackPower : XueGodPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (dealer != Owner) return 1m;
        if (props.HasFlag(ValueProp.Unpowered)) return 1m;
        if (cardSource?.Type != CardType.Attack) return 1m;
        return 2m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner) return;
        if (cardPlay.Card.Type != CardType.Attack) return;

        Flash();
        await PowerCmd.Decrement(this);
    }

    public override async Task BeforeSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner.Player?.Creature.Side != side) return;
        await PowerCmd.Remove(this);
    }
}
