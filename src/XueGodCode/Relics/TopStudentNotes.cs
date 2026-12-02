using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using XueGod.Character;
using XueGod.Extensions;
using XueGod.Powers;

namespace XueGod.Relics;

[Pool(typeof(XueGodRelicPool))]
public abstract class XueGodRelicModel : CustomRelicModel
{
    public override string PackedIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();

    protected override string PackedIconOutlinePath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();

    protected override string BigIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}

/// <summary>
/// 学霸笔记（初始遗物）：每场战斗首次获得「压力」时，获得 5 点格挡并抽 1 张牌。
/// </summary>
public sealed class TopStudentNotes : XueGodRelicModel
{
    private const decimal FirstGainBlock = 5m;
    private const decimal FirstGainDraw = 1m;

    private bool _triggeredThisCombat;

    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
        HoverTipFactory.FromPower<PressurePower>()
    ];

    public override Task BeforeCombatStart()
    {
        _triggeredThisCombat = false;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _triggeredThisCombat = false;
        return Task.CompletedTask;
    }

    public async Task OnPressureGained(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _triggeredThisCombat) return;

        _triggeredThisCombat = true;
        Flash();
        await CreatureCmd.GainBlock(player.Creature, FirstGainBlock, ValueProp.Unpowered, null);
        await CardPileCmd.Draw(choiceContext, FirstGainDraw, player, fromHandDraw: false);
    }
}
