using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Character;
using XueGod.Core;
using XueGod.Extensions;

namespace XueGod.Cards;

/// <summary>
/// Base class for all draftable/starter XueGod cards.
/// Automatically binds to XueGodCardPool and maps snake_case big/small portraits from res://XueGod/images/card_portraits/.
/// </summary>
[Pool(typeof(XueGodCardPool))]
public abstract class XueGodCardModel(
    int baseCost,
    CardType type,
    CardRarity rarity,
    TargetType target,
    bool showInCardLibrary = true)
    : ConstructedCardModel(baseCost, type, rarity, target, showInCardLibrary)
{
    public override string CustomPortraitPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();

    public override string PortraitPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
}

/// <summary>
/// 走神（状态牌）：1 费，保留，消耗。回合结束时若仍在手中，失去 3 点生命。
/// 由触及压力上限触发「破防」时生成，不进入角色可抽卡池。
/// </summary>
[Pool(typeof(StatusCardPool))]
public sealed class Daydream : ConstructedCardModel
{
    public Daydream() : base(1, CardType.Status, CardRarity.Status, TargetType.Self, showInCardLibrary: false)
    {
        WithKeywords(CardKeyword.Retain, CardKeyword.Exhaust);
        WithVar("HpLoss", PressureRules.DaydreamTurnEndHpLoss);
    }

    public override string CustomPortraitPath => "daydream.png".BigCardImagePath();
    public override string PortraitPath => "daydream.png".CardImagePath();

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Paying 1 energy simply exhausts Daydream and clears hand clutter.
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        if (Pile?.Type != PileType.Hand) return;
        if (Owner?.Creature is not { IsAlive: true } creature) return;

        await CreatureCmd.Damage(
            choiceContext,
            creature,
            DynamicVars["HpLoss"].BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);
    }
}
