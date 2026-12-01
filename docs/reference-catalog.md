# 本地参考仓库索引（`reference/`）

本目录用于存放从 GitHub 浅克隆（`--depth 1`）的 Slay the Spire 2 开源高 Star 代表性模组与官方工具，**已被 `.gitignore` 排除**，仅作本地架构研究与 API 参照使用。

---

## 仓库总览

| 本地目录 | 上游仓库 | 类型 | 推荐查阅场景 |
| :--- | :--- | :--- | :--- |
| `reference/BaseLib-StS2/` | [Alchyr/BaseLib-StS2](https://github.com/Alchyr/BaseLib-StS2) | 核心基础库（社区事实标准） | 查看 `CustomCardModel`、`CustomCharacterModel`、`CustomRelicModel`、`CustomPowerModel`、`Config`、`Hooks`、`Extensions`、`Patches` 源码 |
| `reference/BaseLib-Wiki/` | [Alchyr/BaseLib-Wiki](https://github.com/Alchyr/BaseLib-Wiki) | BaseLib 官方离线文档 | 查阅新模型注册、本地化、Godot 场景、工具类、配置界面写法（`docs/models/`、`docs/localization/`、`docs/scenes/`） |
| `reference/ModTemplate-StS2/` | [Alchyr/ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2) | 官方风格工程模板 | 新建空模组（`ModTemplate`）、内容模组（`ContentModTemplate`）、角色模组（`CharacterModTemplate`）时的 `.csproj` / `project.godot` / `export_presets.cfg` 范本 |
| `reference/WatcherMod/` | [lamali292/WatcherMod](https://github.com/lamali292/WatcherMod) | 完整自定义角色 + 内容 Mod（基于 BaseLib） | 参考自定义角色、完整卡池、姿态机制、遗物、FMOD 音效、动态变量 Tooltip、`local.props.example` 与 `release.ps1` |
| `reference/Minty-Spire-2/` | [erasels/Minty-Spire-2](https://github.com/erasels/Minty-Spire-2) | QoL / UI / Harmony 补丁合集 | 参考轻量 UI 提醒、战斗/遗物 Harmony 补丁、游戏内配置、`Sts2PathDiscovery.props` 自动发现游戏目录 |
| `reference/STS2-RitsuLib/` | [BAKAOLC/STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) | 通用共享框架库（含中文文档） | 参考 `README.zh.md`、`schemas/`、`Directory.Build.props`、补丁管理与多语言工具 |
| `reference/sts2-mod-uploader/` | [megacrit/sts2-mod-uploader](https://github.com/megacrit/sts2-mod-uploader) | Mega Crit 官方上传工具 | 参考 `template/` 中的 `workshop.json` 规范与 Steam Workshop 发布流程源码 |

---

## 按开发需求快速定位

- **怎么接入 BaseLib（NuGet + 清单依赖）**：看 `reference/BaseLib-StS2/README.md` 与 `reference/BaseLib-Wiki/docs/Features.md`（支持 `<PackageReference Include="Alchyr.Sts2.BaseLib" Version="*" />`）。
- **怎么搭 `.csproj` / 自动找游戏目录 / 打包 `.pck`**：对比 `reference/ModTemplate-StS2/content/`、`reference/Minty-Spire-2/Sts2PathDiscovery.props`、`reference/WatcherMod/Watcher.csproj`。
- **怎么写新角色、新卡牌、新能力、新遗物、新机制**：看 `reference/BaseLib-Wiki/docs/models/` + `reference/WatcherMod/WatcherCode/`（同时也可对照同级目录 `../xue_god/src/`）。
- **怎么写 UI 增强、Harmony Patch、游戏内设置项**：看 `reference/Minty-Spire-2/MintySpire2Code/` 与 `reference/BaseLib-StS2/Config/`。
- **怎么处理多语言本地化与自定义场景/贴图**：看 `reference/BaseLib-Wiki/docs/localization/`、`reference/BaseLib-Wiki/docs/scenes/`、`reference/WatcherMod/Watcher/`。
- **怎么发到 Steam 创意工坊**：看 `reference/sts2-mod-uploader/README.md` 与 `reference/sts2-mod-uploader/template/`。

---

## 更新本地参考库

如需同步上游最新提交（例如游戏发布新版本后），可在 `reference/` 下执行：

```powershell
Get-ChildItem .\reference -Directory | ForEach-Object {
    Write-Host "Updating $($_.Name)..."
    git -C $_.FullName pull --ff-only
}
```
