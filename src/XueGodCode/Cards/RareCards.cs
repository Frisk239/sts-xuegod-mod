using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using XueGod.Core;
using XueGod.Powers;

namespace XueGod.Cards;

/// <summary>高考终局：2 费，甩锅：移除所有压力，对所有敌人造成 12(16) + 每层 6(8) 点伤害；移除 >=3 层时获得 1(2) 点能量。</summary>
public sealed class XueGodGaokaoFinisher : XueGodCardModel
{
    public XueGodGaokaoFinisher() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
        WithCalculatedDamage(
            baseVal: 12,
            multVal: 6,
            mult: (card, _) => PressureCmd.GetPressure(card.Owner?.Creature),
            upgrade: 4,
            bonusUpgrade: 2);
        WithEnergy(1, 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Snapshot damage based on current pressure before clearing it
        var currentPressure = PressureCmd.GetPressure(Owner.Creature);
        var baseDmg = DynamicVars.CalculationBase.BaseValue;
        var extraPerStack = DynamicVars.ExtraDamage.BaseValue;
        var totalDmg = baseDmg + extraPerStack * currentPressure;

        var removed = await PressureCmd.ClearAllPressure(choiceContext, Owner, this);

        await CommonActions.CardAttack(this, cardPlay, null, totalDmg, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, vfx: "vfx/vfx_heavy_blunt")
            .Execute(choiceContext);

        if (removed >= 3)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }
}

/// <summary>小鸟，宝贝：1 费，给予所有敌人 2(3) 层虚弱；下回合因压力失去的能量减少 2(3) 点。</summary>
public sealed class XueGodBirdBaby : XueGodCardModel
{
    public XueGodBirdBaby() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
    {
        WithPower<WeakPower>(2, 1);
        WithPower<PressureExemptPower>(2, 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState;
        if (combat != null)
        {
            var opponents = combat.GetOpponentsOf(Owner.Creature);
            if (opponents.Count > 0)
            {
                await PowerCmd.Apply<WeakPower>(choiceContext, opponents, DynamicVars.Weak.BaseValue, Owner.Creature, this);
            }
        }

        await PowerCmd.Apply<PressureExemptPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[nameof(PressureExemptPower)].BaseValue,
            Owner.Creature,
            this);
    }
}

/// <summary>学神形态：3(2) 费稀有能力，压力不再扣除能量；每回合开始获得 2 层压力（至多增至上限 - 1）。</summary>
public sealed class XueGodForm : XueGodCardModel
{
    public XueGodForm() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        WithPower<XueGodFormPower>(1);
        WithCostUpgradeBy(-1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<XueGodFormPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>抗压之王：1 费稀有能力，压力上限提高 2(3) 层；回合结束时每有 1 层压力获得 2(3) 点格挡。</summary>
public sealed class XueGodPressureMaster : XueGodCardModel
{
    public XueGodPressureMaster() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
        WithPower<PressureMasterPower>(2, 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PressureMasterPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[nameof(PressureMasterPower)].BaseValue,
            Owner.Creature,
            this);
    }
}
