# Use Pure BaseLib and Standard Godot `.pck` Packaging

Status: accepted

We will build `sts-xuegod-mod` with `BaseLib` as its sole framework dependency and package all portraits, scenes, and localization tables into a standard Godot 4.5.1 `.pck` file, instead of mixing `BaseLib` + `STS2-RitsuLib` and loading loose image files from disk via Harmony patches as in the `mods/xue_god` prototype.

## Considered Options

- **Mix BaseLib + STS2-RitsuLib with loose disk assets (`has_pck: false`)**: Allows compiling without Godot installed and reuses RitsuLib's character fallback template, but causes dual-framework localization conflicts and forces fragile reflection patches against RitsuLib's internal classes and `CardModel.Portrait`.
- **Pure BaseLib + Godot 4.5.1 `.pck` (`has_pck: true`)**: Single dependency, native `res://` asset and `localization/` loading, clean integration with BaseLib's `CustomCharacterModel` / `CustomCardModel`, and zero internal reflection hacks.

## Consequences

- Building the full mod package requires `Godot 4.5.1 Mono` (verified available locally with headless console export).
- All classmate photographs must pass through a normalized crop/resize asset pipeline before packing into `.pck`, ensuring consistent card art and character-select rendering.
- Players only need to subscribe to `BaseLib` on Steam Workshop (no secondary RitsuLib dependency).
