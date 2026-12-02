using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Core;
using XueGod.Powers;

namespace XueGod.Cards;

/// <summary>狂宴：1 费，造成 10(14) 伤害；斩杀非爪牙敌人获得 3(4) 最大生命，否则回复 3(4) 生命。消耗。</summary>
public sealed class XueGodFeast : XueGodCardModel
{
    public XueGodFeast() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
        WithDamage(10, 4);
        WithVar("MaxHpGain", 3, 1);
        WithHeal(3, 1);
        WithKeywords(CardKeyword.Exhaust);
        WithTip(StaticHoverTip.Fatal);
    }

    public override bool CanBeGeneratedInCombat => false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target is not { } target) return;
        var canFatal = target.Powers.All(p => p.ShouldOwnerDeathTriggerFatal());

        var cmd = await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_bloody_impact")
            .Execute(choiceContext);

        var fatalKill = canFatal && cmd.Results.Any(r =>
            r.Any(g => g is { WasTargetKilled: true, Receiver.IsSecondaryEnemy: false }));

        if (fatalKill)
        {
            await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars["MaxHpGain"].BaseValue);
        }
        else
        {
            await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        }
    }
}

/// <summary>高压反击：2 费，造成 10(13) 点伤害，每有 1 层压力额外造成 4(5) 点伤害。</summary>
public sealed class XueGodHighPressureStrike : XueGodCardModel
{
    public XueGodHighPressureStrike() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
        WithCalculatedDamage(
            baseVal: 10,
            multVal: 4,
            mult: (card, _) => PressureCmd.GetPressure(card.Owner?.Creature),
            upgrade: 3,
            bonusUpgrade: 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .Execute(choiceContext);
    }
}

/// <summary>甩锅大会：1(0) 费，甩锅：移除所有压力；每移除 1 层抽 1 张牌并对随机敌人造成 4(6) 点伤害。</summary>
public sealed class XueGodBlameStorm : XueGodCardModel
{
    public XueGodBlameStorm() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
        WithVar("StormDamage", 4, 2);
        WithCostUpgradeBy(-1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var removed = await PressureCmd.ClearAllPressure(choiceContext, Owner, this);
        if (removed <= 0) return;

        await CardPileCmd.Draw(choiceContext, removed, Owner, fromHandDraw: false);

        var combat = Owner.Creature.CombatState;
        if (combat == null) return;

        var dmg = DynamicVars["StormDamage"].BaseValue;
        await DamageCmd.Attack(dmg)
            .WithHitCount(removed)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combat)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }
}

/// <summary>熬夜冲刺：0 费，透支：本回合下一张攻击牌伤害翻倍，获得 2(1) 层压力。消耗。</summary>
public sealed class XueGodAllNighter : XueGodCardModel
{
    public XueGodAllNighter() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
        WithVar("PressureGain", 2, -1);
        WithKeywords(CardKeyword.Exhaust);
        WithTip(typeof(DoubleNextAttackPower));
        WithTip(typeof(PressurePower));
        WithTip(typeof(MeltdownPower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PressureCmd.IsInMeltdown(Owner.Creature)) return;

        await PowerCmd.Apply<DoubleNextAttackPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        await PressureCmd.GainPressure(choiceContext, Owner, DynamicVars["PressureGain"].IntValue, this);
    }
}

/// <summary>卷狗：2(1) 费能力，每回合开始随机抽 1 张牌或获得 1 点能量。</summary>
public sealed class XueGodGrind : XueGodCardModel
{
    public XueGodGrind() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
        WithPower<GrindPower>(1);
        WithCostUpgradeBy(-1);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GrindPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }
}

/// <summary>稳如老狗：1 费能力，每当你获得或失去压力时，获得 3(4) 点格挡。</summary>
public sealed class XueGodSteadyNerves : XueGodCardModel
{
    public XueGodSteadyNerves() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
        WithPower<SteadyNervesPower>(3, 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SteadyNervesPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[nameof(SteadyNervesPower)].BaseValue,
            Owner.Creature,
            this);
    }
}
