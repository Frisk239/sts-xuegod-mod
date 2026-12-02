using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using XueGod.Core;
using XueGod.Powers;

namespace XueGod.Cards;

/// <summary>鸟喷：1 费，造成 6(9) 点伤害。</summary>
public sealed class XueGodStrike : XueGodCardModel
{
    public XueGodStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
        WithDamage(6, 3);
        WithTags(CardTag.Strike);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}

/// <summary>格挡：1 费，获得 5(8) 点格挡。</summary>
public sealed class XueGodDefend : XueGodCardModel
{
    public XueGodDefend() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
        WithBlock(5, 3);
        WithTags(CardTag.Defend);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
    }
}

/// <summary>凶恶：1(0) 费，给予目标 2 层易伤。</summary>
public sealed class XueGodFierce : XueGodCardModel
{
    public XueGodFierce() : base(1, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy)
    {
        WithPower<VulnerablePower>(2);
        WithCostUpgradeBy(-1);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target is not { } target) return;
        await PowerCmd.Apply<VulnerablePower>(choiceContext, target, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
    }
}

/// <summary>压力着你：1 费，透支：获得 2(3) 点能量，获得 2 层压力。</summary>
public sealed class XueGodPressure : XueGodCardModel
{
    public XueGodPressure() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
        WithEnergy(2, 1);
        WithVar("PressureGain", 2);
        WithTip(typeof(PressurePower));
        WithTip(typeof(MeltdownPower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PressureCmd.IsInMeltdown(Owner.Creature)) return;

        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await PressureCmd.GainPressure(choiceContext, Owner, DynamicVars["PressureGain"].IntValue, this);
    }
}
