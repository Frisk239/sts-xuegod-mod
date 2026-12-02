# AGENTS.md

Slay the Spire 2 (`v0.114.0`, Godot 4.5.1 / .NET 9.0) custom character mod **学神 (XueGod)** (`Frisk239/sts-xuegod-mod`) — Chinese high-school themed deckbuilder built on pure `BaseLib` around a **Pressure Overdraft** core mechanic.

## Setup commands

- Full build & deploy (test + DLL + Godot `.pck`): `powershell -ExecutionPolicy Bypass -File scripts/build.ps1 -Configuration Release`
- Build DLL only: `dotnet build src/XueGod.csproj -c Release` (add `-p:SkipDeploy=true` to skip copying to `<GameRoot>/mods/XueGod/`)
- Unit tests: `dotnet test tests/XueGod.Tests/XueGod.Tests.csproj -c Release`
- Local art harness (ComfyUI Qwen-Image-2.1 on `127.0.0.1:8188`): `python scripts/qwen21_harness.py status` / `python scripts/generate_m1_art.py`
- Upload Workshop: `ModUploader.exe upload -w <workspace>` (via `megacrit/sts2-mod-uploader`)

## Project layout

- `GLOSSARY.md` — canonical domain language (`学神`, `压力`, `透支`, `破防`, `走神`, `甩锅`, `占位卡面`, `自定义覆写目录`)
- `docs/adr/` — accepted ADRs (`0001` pure BaseLib + `.pck`, `0002` Pressure Overdraft core mechanic, `0003` bundled approved art + optional runtime portrait override)
- `docs/` — design & reference specs (`sts2-modding-guide.md`, `reference-catalog.md`, `character-design-benchmark.md`, `m1-card-design.md`)
- `src/` — pure-BaseLib `.NET 9.0` project (`XueGod.csproj`, `XueGod.json`, `Sts2PathDiscovery.props`, `project.godot`, `export_presets.cfg`), Godot assets (`src/XueGod/{images,scenes,localization}`), and C# source (`src/XueGodCode/`)
- `tests/XueGod.Tests/` — xUnit tests covering `PressureRules` (cap, Meltdown, XueGod Form ceiling, energy drain & carry-over)
- `scripts/` — build/export pipeline (`build.ps1`) and local ComfyUI Qwen-Image-2.1 harnesses (`qwen21_harness.py`, `generate_m1_art.py`)
- `reference/` — *(gitignored)* shallow-cloned reference mods & official tools (`BaseLib-StS2`, `BaseLib-Wiki`, `ModTemplate-StS2`, `WatcherMod`, `Minty-Spire-2`, `STS2-RitsuLib`, `sts2-mod-uploader`)

## Code style & architecture rules

- **Single dependency**: pure `BaseLib` + standard Godot `.pck` (ADR-0001); never mix `STS2-RitsuLib` or patch internal framework classes.
- **Canonical domain terms**: follow `GLOSSARY.md`; use `XueGod` identifiers everywhere (never legacy `Whale` names or `Graft`).
- **Standard STS2 models**: inherit `ConstructedCardModel` / `PlaceholderCharacterModel` / `CustomPowerModel` / `CustomRelicModel`; use `WithDamage`/`WithBlock`/`WithCostUpgradeBy` and JSON localization (`XUEGOD-<SNAKE_UPPER>.<field>` in `zhs` + `eng`).
- **Multiplayer safety**: all Power/Relic hooks must check `Owner` / `player.Creature == Owner`; all randomness must use deterministic run/combat RNG streams (`player.RunState.Rng.*`, never `Random.Shared`).
- **Portrait override**: approved character/card art ships inside `XueGod.pck`; optional local overrides load at runtime from `<ModDir>/custom_portraits/` with portrait-aware smart cropping and single texture caching (ADR-0003).
- **No hardcoded paths**: `src/Sts2PathDiscovery.props` auto-discovers game/Workshop/Godot paths with untracked `src/local.props` overrides.

## Testing instructions

- Run `dotnet test tests/XueGod.Tests/XueGod.Tests.csproj` after any change to `PressureRules` or Pressure/Meltdown behavior.
- Compile verification: `dotnet build src/XueGod.csproj -c Release` must succeed with zero warnings and zero errors against `v0.114.0` `sts2.dll`.
- In-game smoke test: run `scripts/build.ps1`, launch `SlayTheSpire2.exe`, verify `Loaded` status, character select screen, 2A/2B combat animations, rest site & merchant visuals, reward pool generation, and clean `godot.log`.

## PR & commit conventions

- Default branch: `main`; use Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:`, `chore:`).
- Keep `AGENTS.md`, `GLOSSARY.md`, and `docs/adr/` in sync whenever mechanics, build commands, or target game version (`release_info.json`) change.

## Security & privacy

- Keep `custom_portraits/`, `local-portraits/`, `reference/`, game binaries (`sts2.dll`, `SlayTheSpire2.pck`), Steam credentials, saves, and local overrides (`.env`, `*.user`, `local.props`) out of Git.
- Keep `affects_gameplay: true` in `src/XueGod.json` so multiplayer clients validate mod compatibility properly.
