# Slay the Spire 2 模组开发规范与生态调研

> **基线版本**：Slay the Spire 2 `v0.114.0`（commit `a7b9a9c0`，2026-11-25）  
> **核验方式**：结合 Mega Crit 官方公开资料、社区主流仓库，以及对本地 `data_sts2_windows_x86_64/sts2.dll` 的元数据反射核验整理而成。

---

## 1. 官方文档现状与权威来源

目前 Mega Crit **尚未提供独立的官方 Mod SDK / API 文档网站**，但游戏引擎层面已原生内置 Mod 加载器、基础注册 API 与 Steam 创意工坊支持。官方规范主要来自三处：

1. **官方上传工具仓库**：[megacrit/sts2-mod-uploader](https://github.com/megacrit/sts2-mod-uploader)  
   提供 Steam 创意工坊打包与上传工具 `ModUploader.exe`，及其 `README.md`、`workshop.json` 字段与工作区结构说明。
2. **Steam 官方更新日志（Patch Notes）**  
   如 `v0.99 / v0.99.1` 起规范了外置 `<mod_id>.json` 清单格式、`.pck` 变为可选、依赖自动拓扑排序与 Steam Workshop 分支版本校验。
3. **游戏核心程序集（本地权威事实）**  
   `data_sts2_windows_x86_64/sts2.dll` 下的 `MegaCrit.Sts2.Core.Modding` 命名空间，定义了当前版本 Mod 加载器真实解析的清单字段与公开 API。

---

## 2. 运行时与开发环境要求

| 组件 | 当前基线要求 | 说明 |
| :--- | :--- | :--- |
| **游戏引擎** | Godot `4.5.1`（MegaDot 修改版） | `GodotSharp.dll` 版本 `4.5.1.0` |
| **语言与框架** | C# / `.NET 9.0`（`net9.0`） | 必须与游戏本体运行时一致，不可随意降级或换框架 |
| **核心游戏引用** | `data_sts2_windows_x86_64/sts2.dll` | 游戏更新后需重新针对最新 `sts2.dll` 编译 |
| **运行时补丁库** | `data_sts2_windows_x86_64/0Harmony.dll` | 游戏本体已内置 Harmony，无需重复打包冲突版本 |
| **资源打包（可选）** | Godot 4.5.1 (.NET 版) | 仅当需要打包 `.pck`（场景、贴图、本地化等）时使用 |

---

## 3. Mod 目录结构与部署规范

### 3.1 目录布局
本地开发与测试时，将成品目录放入游戏根目录的 `mods/` 下：

```text
<Slay the Spire 2>/mods/<ModDir>/
├── <mod_id>.json   # Mod 清单（必须，v0.99.1+ 外置于 .pck 之外）
├── <mod_id>.dll    # 编译后的 C# 程序集（按 has_dll 控制）
└── <mod_id>.pck    # Godot 资源包：贴图/本地化/场景（可选，按 has_pck 控制）
```

> **部署路径注意**：游戏本体实际加载本地 Mod 时读取的是 **`<游戏目录>\mods\<ModDir>\`**，而非 `%APPDATA%\SlayTheSpire2\mods\`。首次加载 Mod 时游戏会弹出确认提示，并切换到独立的 Mod 存档上下文（必要时自动复制非 Mod 存档）。

### 3.2 `ModManifest`（`<mod_id>.json`）字段规范（`v0.114.0` 实测）

以下字段直接反射自 `v0.114.0` 的 `MegaCrit.Sts2.Core.Modding.ModManifest` 与 `ModDependency`：

| JSON 字段 | C# 类型 | 含义与说明 |
| :--- | :--- | :--- |
| `id` | `string` | Mod 唯一标识符（需与清单文件 `<mod_id>.json` 对应） |
| `name` | `string` | 游戏内 Mod 列表显示名称 |
| `author` | `string` | 作者名称 |
| `description` | `string` | 简介说明 |
| `version` | `string` | 语义化版本号（如 `"1.0.0"`） |
| `min_game_version` | `string` | 最低兼容的游戏版本（如 `"0.114.0"`） |
| `has_dll` | `bool` | 是否加载 C# 程序集 `.dll` |
| `has_pck` | `bool` | 是否加载 Godot 资源包 `.pck`（已非必需） |
| `affects_gameplay` | `bool` | 是否影响核心玩法；`false` 表示纯客户端 Mod（UI/翻译/QoL），联机时不强制校验与房主一致 |
| `dependencies` | `ModDependency[]` | 依赖列表，每项为对象 `{ "id": "<mod_id>", "min_version": "<semver>" }` |

**标准示例：**

```json
{
  "id": "sts_xuegod_mod",
  "name": "XueGod Mod",
  "author": "Frisk239",
  "description": "Custom mod for Slay the Spire 2.",
  "version": "0.1.0",
  "min_game_version": "0.114.0",
  "has_dll": true,
  "has_pck": false,
  "affects_gameplay": true,
  "dependencies": [
    {
      "id": "BaseLib",
      "min_version": "3.0.0"
    }
  ]
}
```

> **版本差异提醒**：早期社区教程（v0.99 之前）中常见 `mod_manifest.json` 内嵌在 `.pck` 里，或将 `dependencies` 写成字符串数组 `["BaseLib"]`；在 `v0.114.0` 中请统一使用外置 `<mod_id>.json` 与对象数组格式。

---

## 4. 官方内置 API（`MegaCrit.Sts2.Core.Modding`）

### 4.1 Mod 初始化入口
使用 `[ModInitializer("MethodName")]` 标记入口类及静态方法，游戏加载 Mod 时自动执行：

```csharp
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace StsXuegodMod;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public static void Initialize()
    {
        var harmony = new Harmony("sts_xuegod_mod");
        harmony.PatchAll();
        Log.Info("StsXuegodMod initialized.");
    }
}
```

### 4.2 原生助手类 `ModHelper`
`v0.114.0` 中游戏内置的 `MegaCrit.Sts2.Core.Modding.ModHelper` 提供以下公开能力：
- `AddModelToPool<TPool, TModel>()` / `AddModelToPool(Type poolType, Type modelType)`：向指定卡池/遗物池/药水池等注册自定义模型。
- `ConcatModelsFromMods(IPoolModel poolModel, IEnumerable<AbstractModel> pool)`：合并来自 Mod 的池内容。
- `SubscribeForRunStateHooks(string id, RunHookSubscriptionDelegate del)`：订阅单局（Run）生命周期状态钩子。
- `SubscribeForCombatStateHooks(string id, CombatHookSubscriptionDelegate del)`：订阅战斗（Combat）状态钩子。

### 4.3 `ModManager` 关键能力与状态
- **加载状态 (`ModLoadState`)**：`None` / `Loaded` / `Failed` / `Disabled` / `DisabledDuplicate` / `AddedAtRuntime`。
- **来源 (`ModSource`)**：`ModsDirectory`（本地 `mods/`）与 `SteamWorkshop`（创意工坊）。
- **本地化表合并**：`ModManager.GetModdedLocTables(language, file)` 支持按语言目录合并 Mod 的本地化 JSON。
- **游戏状态查询**：`ModManager.IsRunningModded()`、`GetLoadedMods()`、`GetGameplayRelevantModNameList()`、`GetNonGameplayRelevantModNameList()`、`HasHarmonyPatches()`。

---

## 5. Steam 创意工坊官方发布规范

使用官方仓库 [megacrit/sts2-mod-uploader](https://github.com/megacrit/sts2-mod-uploader) 的 `ModUploader.exe`：

1. 双击或运行 `ModUploader.exe` 生成工作区模板（默认 `NewModWorkspace`，可重命名），包含：
   - `workshop.json`：创意工坊元数据（标题、简介、可见性、标签、更新日志 `changeNote` 等，字段说明见工作区内置 `README.md`）。
   - `image.png`：创意工坊预览封面图（**必须小于 1 MB**）。
   - `content/`：实际发布内容目录，放入编译好的 `<mod_id>.json`、`.dll`、`.pck` 及所需资源。
2. 首次上传：
   ```bash
   ModUploader.exe upload -w <workspace-folder>
   ```
   上传成功后会自动生成 `mod_id.txt` 记录 Steam Workshop Item ID。
3. 后续更新：替换 `content/` 中的文件，按需填写 `workshop.json` 中的 `changeNote`，重新执行上述 `upload` 命令即可。

---

## 6. 社区事实标准工具链与文档索引

> 本地已克隆核心开源仓库至 `reference/`（已由 `.gitignore` 忽略），详见 [reference-catalog.md](./reference-catalog.md)。

| 类别 | 项目 / 链接 | 说明 |
| :--- | :--- | :--- |
| **总导航** | [slaythespire.dev](https://slaythespire.dev) | StS1 / StS2 开发者工具、文档与生态索引 |
| **内容/角色基础库** | [Alchyr/BaseLib-StS2](https://github.com/Alchyr/BaseLib-StS2) / [BaseLib Wiki](https://alchyr.github.io/BaseLib-Wiki/) | 封装 `CustomCardModel` / `CustomPowerModel` / `CustomRelicModel` / `Config` 等，支持 NuGet 引用 `Alchyr.Sts2.BaseLib`，内容与角色 Mod 事实标准前置 |
| **官方风格项目模板** | [Alchyr/ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2) / [Setup Wiki](https://github.com/Alchyr/ModTemplate-StS2/wiki/Setup) | 提供 `sts2mod`（空）、`sts2content`（内容）、`sts2character`（角色）三套 `dotnet new` 模板 |
| **通用框架库** | `STS2.RitsuLib`（NuGet / Steam Workshop） | 程序集发现、日志、补丁管理与扩展辅助库 |
| **配置面板库** | [xhyrzldf/ModConfig-STS2](https://github.com/xhyrzldf/ModConfig-STS2) | 游戏内设置页集成配置界面（支持零依赖反射接入） |
| **系统入门教程** | [fresh-milkshake/Modding-Tutorial](https://github.com/fresh-milkshake/Modding-Tutorial)、[Sts2-ModSmith 文档](https://cpimhoff.github.io/Sts2-ModSmith/docs/setup/guided) | 环境搭建、反编译 `sts2.dll`（ILSpy/dnSpy）、GDRE Tools 解包、Harmony Hook 与调试 |
| **最小示例 / 脚手架** | [jiegec/STS2FirstMod](https://github.com/jiegec/STS2FirstMod)、[L4ntern0/SlaytheSpire2-ModScaffold](https://github.com/L4ntern0/SlaytheSpire2-ModScaffold) | 极简 C# + Godot 工程与常用 Hook 参考 |

---

## 7. 实战已知坑位速查（`v0.114.0` + BaseLib）

结合本机同版本 `v0.114.0` 工程实践，以下坑点需特别注意：

1. **`CardModel.OnPlay` 可见性**：基类方法为 `protected`，子类必须写成 `protected override async Task OnPlay(...)`，写成 `public` 会触发 `CS0507` 编译错误。
2. **禁止在 Pool 类中手动单例实例化**：不要在自定义 `CardPool` / `RelicPool` / `PotionPool` 上写 `static readonly Instance = new()`，框架会自动创建实例，重复注册会抛 `DuplicateModelException`；应通过 `ModelDb.CardPool<T>()` 获取。
3. **初始牌组克隆方式**：不要直接 `new MyStrike()`，应使用 `ModelDb.Card<MyStrike>().CreateClone()`。
4. **自定义卡池稀有度完整性**：若自定义卡池在某个稀有度/类型下没有任何可抽取卡牌，进入商店或战斗奖励结算时会抛出 `Can't generate valid rarity` 并导致黑屏。
5. **`CanonicalVars` 禁止复用共享实例**：在卡牌的 `CanonicalVars` 中每次读取都应 `new DamageVar(...)` 等新实例，直接复用共享变量会导致多次读取后数值翻倍。
6. **本地构建校验与日志排查**：诊断日志可查看 Godot 运行输出（`godot.log`）或在 `ModEntry.Initialize` 中输出到 `MegaCrit.Sts2.Core.Logging.Log`。
