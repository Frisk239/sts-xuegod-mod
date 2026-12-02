using System.Collections.Concurrent;
using Godot;

namespace XueGod.Assets;

/// <summary>
/// Optional runtime override loader for <ModDir>/custom_portraits/ (ADR-0003).
/// Players can drop classmate portraits or memes (.png/.jpg/.jpeg/.webp) without rebuilding the .pck.
/// Loaded textures are smart-cropped (top-weighted for vertical portraits) and cached once.
/// </summary>
public static class PortraitOverrideService
{
    private static readonly string[] SupportedExts = [".png", ".jpg", ".jpeg", ".webp"];
    private static readonly ConcurrentDictionary<string, Texture2D?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static string OverrideRoot
    {
        get
        {
            var modDir = Path.GetDirectoryName(typeof(PortraitOverrideService).Assembly.Location)
                         ?? AppContext.BaseDirectory;
            return Path.Combine(modDir, "custom_portraits");
        }
    }

    public static Texture2D? TryGetCharacterTexture(string slotName, int targetW, int targetH, bool keepFullSprite = false)
    {
        return LoadCached($"character/{slotName}", targetW, targetH, keepFullSprite);
    }

    public static Texture2D? TryGetCardTexture(string cardClassName, bool big = false)
    {
        var w = big ? 1000 : 250;
        var h = big ? 760 : 190;
        return LoadCached($"cards/{cardClassName}", w, h, keepFullSprite: false);
    }

    private static Texture2D? LoadCached(string relativeBase, int targetW, int targetH, bool keepFullSprite)
    {
        var key = $"{relativeBase}|{targetW}x{targetH}|{keepFullSprite}";
        return Cache.GetOrAdd(key, _ => LoadFromDisk(relativeBase, targetW, targetH, keepFullSprite));
    }

    private static Texture2D? LoadFromDisk(string relativeBase, int targetW, int targetH, bool keepFullSprite)
    {
        try
        {
            var basePath = Path.Combine(OverrideRoot, relativeBase.Replace('/', Path.DirectorySeparatorChar));
            string? found = null;
            foreach (var ext in SupportedExts)
            {
                var candidate = basePath + ext;
                if (File.Exists(candidate))
                {
                    found = candidate;
                    break;
                }
            }
            if (found == null) return null;

            var img = Image.LoadFromFile(found);
            if (img == null || img.IsEmpty()) return null;

            img = keepFullSprite
                ? FitHeightPreserveAlpha(img, targetH)
                : SmartCoverCrop(img, targetW, targetH);

            return ImageTexture.CreateFromImage(img);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Failed to load custom portrait override '{relativeBase}': {ex.Message}");
            return null;
        }
    }

    private static Image FitHeightPreserveAlpha(Image src, int targetH)
    {
        var w = src.GetWidth();
        var h = src.GetHeight();
        if (h <= 0 || h == targetH) return src;
        var newW = Math.Max(1, (int)Math.Round(w * (targetH / (double)h)));
        src.Resize(newW, targetH, Image.Interpolation.Lanczos);
        return src;
    }

    /// <summary>
    /// Aspect-preserving cover crop with portrait-aware top bias (focusY=0.30) when cropping vertical photos into landscape frames.
    /// </summary>
    private static Image SmartCoverCrop(Image src, int targetW, int targetH)
    {
        var w = src.GetWidth();
        var h = src.GetHeight();
        if (w <= 0 || h <= 0) return src;

        var srcRatio = (double)w / h;
        var dstRatio = (double)targetW / targetH;

        int cropW, cropH;
        if (srcRatio > dstRatio)
        {
            cropH = h;
            cropW = Math.Clamp((int)Math.Round(h * dstRatio), 1, w);
        }
        else
        {
            cropW = w;
            cropH = Math.Clamp((int)Math.Round(w / dstRatio), 1, h);
        }

        var focusY = srcRatio < dstRatio ? 0.30 : 0.50;
        var x0 = Math.Clamp((w - cropW) / 2, 0, w - cropW);
        var y0 = Math.Clamp((int)Math.Round(h * focusY) - cropH / 2, 0, h - cropH);

        var region = src.GetRegion(new Rect2I(x0, y0, cropW, cropH));
        region.Resize(targetW, targetH, Image.Interpolation.Lanczos);
        return region;
    }

    public static void EnsureGuideFile()
    {
        try
        {
            var root = OverrideRoot;
            Directory.CreateDirectory(Path.Combine(root, "character"));
            Directory.CreateDirectory(Path.Combine(root, "cards"));
            var readme = Path.Combine(root, "README.txt");
            if (File.Exists(readme)) return;

            File.WriteAllText(readme,
"""
=== 学神 (XueGod) 自定义肖像 / 梗图覆写目录 ===

将任意 .png / .jpg / .jpeg / .webp 图片放到对应位置即可替换默认内置立绘与卡面（重启游戏生效，无需重新打包）：

[角色视觉 — 放入 custom_portraits/character/]
  select_bg.png           选人界面背景大图 (1920x1080)
  select_icon.png         选人按钮竖版小图 (132x195)
  icon.png                局内左上角顶栏方形头像 (128x128)
  combat.png              局内战斗人物立绘 (建议透明底 PNG，自动缩放至 320px 高)
  combat_hurt.png         可选：受击/破防瞬间切换的痛苦面具/崩溃表情立绘 (2B 动效)

[卡牌立绘 — 放入 custom_portraits/cards/<CardId>.png]
  XueGodStrike            鸟喷
  XueGodDefend            格挡
  XueGodFierce            凶恶
  XueGodPressure          压力着你
  XueGodInnerRoll         内卷
  XueGodBlame             都怪钿哥
  XueGodDrill             刷题
  XueGodCramHomework      通宵补作业
  XueGodWhatever          那咋啦
  XueGodUnnoticed         无人在意
  XueGodSlackOff          摸鱼
  XueGodCoffeeBoost       咖啡续命
  XueGodFeast             狂宴
  XueGodHighPressureStrike 高压反击
  XueGodBlameStorm        甩锅大会
  XueGodAllNighter        熬夜冲刺
  XueGodGrind             卷狗
  XueGodSteadyNerves      稳如老狗
  XueGodGaokaoFinisher    高考终局
  XueGodBirdBaby          小鸟，宝贝
  XueGodForm              学神形态
  XueGodPressureMaster    抗压之王
  Daydream                走神
""");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Could not create custom_portraits guide: {ex.Message}");
        }
    }
}
