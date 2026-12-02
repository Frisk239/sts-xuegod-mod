using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Core;
using XueGod.Powers;

namespace XueGod.Cards;

/// <summary>内卷（方案 B）：1 费，造成 10(14) 伤害；若目标本回合意图攻击，获得 1 层压力并抽 1 牌。</summary>
public sealed class XueGodInnerRoll : XueGodCardModel
{
    public XueGodInnerRoll() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithDamage(10, 4);
        WithCards(1);
        WithVar("PressureGain", 1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var intendsToAttack = cardPlay.Target?.Monster?.IntendsToAttack ?? false;

        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (intendsToAttack)
        {
            await PressureCmd.GainPressure(choiceContext, Owner, DynamicVars["PressureGain"].IntValue, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner, fromHandDraw: false);
        }
    }
}

/// <summary>都怪钿哥：1 费，甩锅：全敌造成 7(10) 伤害，移除至多 1(2) 层压力，每移除 1 层给予所有敌人 1 层虚弱。</summary>
public sealed class XueGodBlame : XueGodCardModel
{
    public XueGodBlame() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
    {
        WithDamage(7, 3);
        WithVar("ClearMax", 1, 1);
        WithTip(typeof(PressurePower));
        WithTip(typeof(WeakPower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        var removed = await PressureCmd.RemovePressure(choiceContext, Owner, DynamicVars["ClearMax"].IntValue, this);
        if (removed <= 0) return;

        var combat = Owner.Creature.CombatState;
        if (combat == null) return;
        var opponents = combat.GetOpponentsOf(Owner.Creature);
        if (opponents.Count == 0) return;

        await PowerCmd.Apply<WeakPower>(choiceContext, opponents, removed, Owner.Creature, this);
    }
}

/// <summary>刷题：1 费，造成 8(11) 伤害；若当前拥有压力，抽 1 张牌。</summary>
public sealed class XueGodDrill : XueGodCardModel
{
    public XueGodDrill() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithDamage(8, 3);
        WithCards(1);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hasPressure = PressureCmd.GetPressure(Owner.Creature) > 0;

        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (hasPressure)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner, fromHandDraw: false);
        }
    }
}

/// <summary>通宵补作业：1 费，造成 6(8) 伤害；透支：额外造成 5(7) 伤害并获得 1 层压力。</summary>
public sealed class XueGodCramHomework : XueGodCardModel
{
    public XueGodCramHomework() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithCalculatedDamage(
            baseVal: 6,
            multVal: 5,
            mult: (card, _) => PressureCmd.IsInMeltdown(card.Owner?.Creature) ? 0m : 1m,
            upgrade: 2,
            bonusUpgrade: 2);
        WithVar("PressureGain", 1);
        WithTip(typeof(PressurePower));
        WithTip(typeof(MeltdownPower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var inMeltdown = PressureCmd.IsInMeltdown(Owner.Creature);

        await CommonActions.CardAttack(this, cardPlay)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .Execute(choiceContext);

        if (!inMeltdown)
        {
            await PressureCmd.GainPressure(choiceContext, Owner, DynamicVars["PressureGain"].IntValue, this);
        }
    }
}

/// <summary>那咋啦：1 费，甩锅：获得 6(9) 格挡，给予目标 1(2) 易伤；若有压力，移除 1 层压力并额外获得 3 点格挡。</summary>
public sealed class XueGodWhatever : XueGodCardModel
{
    public XueGodWhatever() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithBlock(6, 3);
        WithPower<VulnerablePower>(1, 1);
        WithVar("ExtraBlock", 3);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);

        if (cardPlay.Target is { } target)
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, target, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
        }

        var removed = await PressureCmd.RemovePressure(choiceContext, Owner, 1, this);
        if (removed > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars["ExtraBlock"].BaseValue, ValueProp.Move, cardPlay);
        }
    }
}

/// <summary>无人在意：1 费，获得 7(10) 格挡，抽 1 张牌。</summary>
public sealed class XueGodUnnoticed : XueGodCardModel
{
    public XueGodUnnoticed() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
        WithBlock(7, 3);
        WithCards(1);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner, fromHandDraw: false);
    }
}

/// <summary>摸鱼：1 费，甩锅：获得 5(7) 格挡，移除至多 2(3) 层压力，每移除 1 层额外获得 3 点格挡。</summary>
public sealed class XueGodSlackOff : XueGodCardModel
{
    public XueGodSlackOff() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
        WithBlock(5, 2);
        WithVar("ClearMax", 2, 1);
        WithVar("BonusBlock", 3);
        WithTip(typeof(PressurePower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);

        var removed = await PressureCmd.RemovePressure(choiceContext, Owner, DynamicVars["ClearMax"].IntValue, this);
        if (removed > 0)
        {
            var bonus = removed * DynamicVars["BonusBlock"].BaseValue;
            await CreatureCmd.GainBlock(Owner.Creature, bonus, ValueProp.Move, cardPlay);
        }
    }
}

/// <summary>咖啡续命：0 费，透支：抽 1(2) 张牌，获得 1 层压力。消耗。</summary>
public sealed class XueGodCoffeeBoost : XueGodCardModel
{
    public XueGodCoffeeBoost() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
        WithCards(1, 1);
        WithVar("PressureGain", 1);
        WithKeywords(CardKeyword.Exhaust);
        WithTip(typeof(PressurePower));
        WithTip(typeof(MeltdownPower));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PressureCmd.IsInMeltdown(Owner.Creature)) return;

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner, fromHandDraw: false);
        await PressureCmd.GainPressure(choiceContext, Owner, DynamicVars["PressureGain"].IntValue, this);
    }
}
