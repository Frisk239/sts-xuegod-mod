# Ship Approved Character/Card Art in `.pck` with Optional Runtime Portrait Override

Status: accepted (updated 2026-12-02)

With friend consent secured for the selected portraits and most upcoming card art being derived from the stylized **XueGod** character persona rather than raw personal memes, we will bundle the approved character art and card portraits directly inside the standard Godot `.pck` (`src/XueGod/images/`), while still exposing an optional runtime **Custom Portrait Override** folder (`<ModDir>/custom_portraits/`) for local swaps or community customization.

## Considered Options

- **Placeholders only in `.pck`**: Safe before consent, but leaves the default install visually bare and requires extra manual copying for every friend.
- **Bundled approved art in `.pck` + optional `custom_portraits/` runtime override**: Out-of-the-box visual polish via native Godot `res://` loading, while preserving zero-rebuild local portrait swapping and keeping unapproved raw source folders gitignored.

## Consequences

- Approved character visuals (`select_bg`, `select_icon`, `icon`, `combat`) and cleaned card portraits live under `src/XueGod/images/` and pack into `XueGod.pck`.
- Cards without finished artwork gracefully fall back to a clean bundled placeholder art (`card.png`) until replaced.
- `<ModDir>/custom_portraits/` remains gitignored and optionally overrides any card or character texture at runtime with cached smart aspect-ratio cropping.
