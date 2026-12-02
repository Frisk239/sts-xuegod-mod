using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using XueGod.Assets;
using XueGod.Cards;
using XueGod.Character;

namespace XueGod.Patches;

/// <summary>
/// Lightweight optional override hooks for custom_portraits/.
/// Completely transparent (returns true untouched) when no external override image exists.
/// </summary>
[HarmonyPatch(typeof(CardModel), "Portrait", MethodType.Getter)]
internal static class CustomCardPortraitOverridePatch
{
    private static bool Prefix(CardModel __instance, ref Texture2D __result)
    {
        if (__instance is not XueGodCardModel) return true;
        var tex = PortraitOverrideService.TryGetCardTexture(__instance.GetType().Name, big: false);
        if (tex == null) return true;
        __result = tex;
        return false;
    }
}

[HarmonyPatch(typeof(NCharacterSelectButton), nameof(NCharacterSelectButton.Init))]
internal static class CustomSelectIconOverridePatch
{
    private static readonly System.Reflection.FieldInfo? IconField =
        AccessTools.Field(typeof(NCharacterSelectButton), "_icon");

    private static void Postfix(NCharacterSelectButton __instance, CharacterModel character)
    {
        if (character is not XueGodCharacter) return;
        var tex = PortraitOverrideService.TryGetCharacterTexture("select_icon", 132, 195);
        if (tex == null) return;
        if (IconField?.GetValue(__instance) is TextureRect rect)
        {
            rect.Texture = tex;
        }
    }
}
