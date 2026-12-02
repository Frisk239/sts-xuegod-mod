using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using XueGod.Assets;
using XueGod.Cards;
using XueGod.Extensions;
using XueGod.Relics;

namespace XueGod.Character;

public sealed class XueGodCharacter : PlaceholderCharacterModel
{
    public const string CharacterId = "XueGod";

    public static readonly Color ThemeColor = new(0.88f, 0.28f, 0.30f);

    public override Color NameColor => ThemeColor;
    public override Color MapDrawingColor => ThemeColor;
    public override CharacterGender Gender => CharacterGender.Masculine;

    public override int StartingHp => 72;
    public override int StartingGold => 99;
    public override float AttackAnimDelay => 0.16f;
    public override float CastAnimDelay => 0.22f;
    public override float DeathAnimTime => 0.75f;

    // BaseLib PlaceholderCharacterModel handles fallback rest site, merchant, multiplayer arms, and SFX
    public override string PlaceholderID => "ironclad";

    public override string CustomVisualPath => "xuegod_visuals.tscn".ScenePath();
    public override string CustomRestSiteAnimPath => "xuegod_rest_site.tscn".ScenePath();
    public override string CustomMerchantAnimPath => "xuegod_merchant.tscn".ScenePath();
    public override string CustomCharacterSelectBg => "char_select_bg_xuegod.tscn".ScenePath();
    public override string CustomCharacterSelectIconPath => "char_select_xuegod.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_xuegod_locked.png".CharacterUiPath();
    public override string CustomIconTexturePath => "character_icon_xuegod.png".CharacterUiPath();
    public override string CustomIconOutlineTexturePath => "character_icon_xuegod_outline.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_xuegod.png".CharacterUiPath();

    public override string CustomArmPointingTexturePath => "character/hands/multiplayer_hand_xuegod_point.png".ImagePath();
    public override string CustomArmRockTexturePath => "character/hands/multiplayer_hand_xuegod_rock.png".ImagePath();
    public override string CustomArmPaperTexturePath => "character/hands/multiplayer_hand_xuegod_paper.png".ImagePath();
    public override string CustomArmScissorsTexturePath => "character/hands/multiplayer_hand_xuegod_scissors.png".ImagePath();

    public override Control CustomIcon
    {
        get
        {
            var overrideTex = PortraitOverrideService.TryGetCharacterTexture("icon", 128, 128);
            var tex = overrideTex ?? GD.Load<Texture2D>(CustomIconTexturePath);
            var rect = new TextureRect
            {
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return rect;
        }
    }

    /// <summary>
    /// Creates the 2A/2B Godot animated combat visuals scene, wires auto-return to idle after one-shot animations,
    /// and applies optional custom_portraits/character/combat.png (+ optional combat_hurt.png expression swap).
    /// </summary>
    public override NCreatureVisuals CreateCustomVisuals()
    {
        var packed = GD.Load<PackedScene>(CustomVisualPath);
        var visuals = NodeFactory<NCreatureVisuals>.CreateFromScene(packed);

        var sprite = visuals.GetNodeOrNull<Sprite2D>("Visuals/Sprite")
                     ?? visuals.GetNodeOrNull<Sprite2D>("%Sprite");
        var animPlayer = visuals.GetNodeOrNull<AnimationPlayer>("AnimationPlayer")
                         ?? visuals.GetNodeOrNull<AnimationPlayer>("%AnimationPlayer");

        Texture2D? normalTex = null;
        Texture2D? hurtTex = null;

        if (sprite != null)
        {
            var customCombat = PortraitOverrideService.TryGetCharacterTexture("combat", 0, 320, keepFullSprite: true);
            if (customCombat != null)
            {
                sprite.Texture = customCombat;
            }
            normalTex = sprite.Texture;
            hurtTex = PortraitOverrideService.TryGetCharacterTexture("combat_hurt", 0, 320, keepFullSprite: true);
        }

        if (animPlayer != null)
        {
            animPlayer.AnimationStarted += animName =>
            {
                if (sprite == null || hurtTex == null || normalTex == null) return;
                var name = animName.ToString();
                sprite.Texture = name.Equals("hurt", StringComparison.OrdinalIgnoreCase)
                    ? hurtTex
                    : normalTex;
            };

            animPlayer.AnimationFinished += animName =>
            {
                var name = animName.ToString();
                if (sprite != null && normalTex != null && !name.Equals("die", StringComparison.OrdinalIgnoreCase))
                {
                    sprite.Texture = normalTex;
                }
                if (!name.Equals("die", StringComparison.OrdinalIgnoreCase)
                    && !name.Equals("idle", StringComparison.OrdinalIgnoreCase)
                    && animPlayer.HasAnimation("idle"))
                {
                    animPlayer.Play("idle");
                }
            };
        }

        return visuals;
    }

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<XueGodStrike>(),
        ModelDb.Card<XueGodStrike>(),
        ModelDb.Card<XueGodStrike>(),
        ModelDb.Card<XueGodStrike>(),
        ModelDb.Card<XueGodDefend>(),
        ModelDb.Card<XueGodDefend>(),
        ModelDb.Card<XueGodDefend>(),
        ModelDb.Card<XueGodDefend>(),
        ModelDb.Card<XueGodFierce>(),
        ModelDb.Card<XueGodPressure>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<TopStudentNotes>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<XueGodCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<XueGodRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<XueGodPotionPool>();
}
