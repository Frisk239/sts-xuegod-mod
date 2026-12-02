using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using XueGod.Assets;

namespace XueGod;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "XueGod";
    public const string ResPath = $"res://{ModId}";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        var harmony = new Harmony(ModId);
        harmony.PatchAll(assembly);

        PortraitOverrideService.EnsureGuideFile();
        Logger.Info("XueGod mod initialized.");
    }
}
