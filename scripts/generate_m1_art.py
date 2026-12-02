#!/usr/bin/env python3
"""
Batch generator & post-processor for remaining M1 XueGod card art (14 cards)
and 4 multiplayer arm gestures using local ComfyUI Qwen-Image-2.1 harness.

Resumable: skips targets that already exist in raw_out/ unless --force is passed.
"""

from __future__ import annotations

import argparse
import subprocess
import sys
import time
from collections import deque
from pathlib import Path
from PIL import Image

REPO_ROOT = Path(r"d:\steam\steamapps\common\Slay the Spire 2\mods\sts-xuegod-mod")
HARNESS = REPO_ROOT / "scripts" / "qwen21_harness.py"
RES_IMG = REPO_ROOT / "src" / "XueGod" / "images"
STYLE_REF = RES_IMG / "card_portraits" / "big" / "xue_god_pressure.png"
CHAR_REF = RES_IMG / "character" / "combat.png"
WATCHER_HANDS = REPO_ROOT / "reference" / "WatcherMod" / "Watcher" / "images" / "watcher" / "hands"

BRAIN_SCRATCH = Path(r"C:\Users\a2691\.gemini\antigravity\brain\3d206960-f469-4c28-84be-5334519dd54f\scratch")
RAW_OUT = BRAIN_SCRATCH / "qwen21_batch_raw"
RAW_OUT.mkdir(parents=True, exist_ok=True)

COMMON_CARD_PREFIX = (
    "Match the dark painterly hand-drawn Slay the Spire 2 card art style and bold dark ink outlines of image 1, "
    "and keep the exact character appearance from image 2 (young Chinese high school boy with fluffy parted black hair, "
    "cool black sunglasses, red-and-white high school tracksuit jacket; DO NOT carry over the white chalk stick or workbook from image 2 unless requested). "
    "Clean, uncluttered, iconic 4:3 card illustration with ONE clear silhouette and high-contrast focal lighting, immediately readable at tiny 250x190 thumbnail size. "
    "Strictly NO text, NO letters, NO numbers, NO watermarks, NO speech bubbles, NO card borders. "
)

CARD_JOBS: list[tuple[str, str, int]] = [
    (
        "xue_god_coffee_boost.png",
        "Card 'Coffee Boost': close-up of XueGod late at night grinning excitedly with crackling electric golden-amber sparks around him as he holds up a single glowing steaming cup of dark coffee with both hands (empty hands otherwise, strictly no chalk or stick). Simple dark midnight-blue classroom background with a single warm dim desk lamp.",
        10101,
    ),
    (
        "xue_god_inner_roll.png",
        "Card 'Involution': tense fierce combat close-up of XueGod leaning forward with sharp glowing red eyes glinting behind his black sunglasses, aggressively sweeping a dynamic glowing crimson motion-slash arc with a sleek fountain pen toward an unseen rival on the right. High-contrast dark charcoal and crimson electric backdrop.",
        10102,
    ),
    (
        "xue_god_drill.png",
        "Card 'Problem Drill': crisp focused medium shot of XueGod leaning over a desk writing rapidly at blazing speed, his pen tip trailing a sharp golden slash line across crisp white paper while a single glowing golden card silhouette floats up cleanly. Dark slate classroom background, clean gold focal light.",
        10103,
    ),
    (
        "xue_god_cram_homework.png",
        "Card 'All-Night Homework': dramatic comedic shot of XueGod at 3 AM furiously scribbling on a desk under a harsh spotlight lamp, red steam rising from his head and frantic speed-line motion blur around his pen hand, towering dark silhouette of homework notebooks behind him. Moody deep navy-red palette.",
        10104,
    ),
    (
        "xue_god_whatever.png",
        "Card 'So What?': hilarious deadpan medium shot of XueGod shrugging effortlessly with both empty palms raised outward in an unbothered 'so what?' gesture, a crisp translucent cyan shield shimmering in front of him while wisps of dark red smoke drift harmlessly off his shoulders. Clean dark slate backdrop.",
        10105,
    ),
    (
        "xue_god_unnoticed.png",
        "Card 'Nobody Cares': quiet moody medium shot of XueGod sitting calmly in the shadowed back corner by a classroom window with his red tracksuit collar pulled up slightly, wrapped in a soft cool blue protective aura holding a glowing card silently. Minimalist cool midnight-blue palette.",
        10106,
    ),
    (
        "xue_god_high_pressure_strike.png",
        "Card 'High-Pressure Counter': powerful action shot of XueGod lunging forward throwing a devastating glowing crimson-and-orange shockwave punch charged with dense red lightning arcs coiling tightly around his arm. Explosive dark-red and molten-orange contrast against a clean black backdrop.",
        10107,
    ),
    (
        "xue_god_blame_storm.png",
        "Card 'Blame Storm': dynamic wide-angle comedic shot of XueGod standing calmly in the center pushing both empty hands outward to blast a massive swirling cyclone of dark-red pressure smoke and flying glowing exam cards violently outward in all directions. High-contrast dark amber and crimson vortex.",
        10108,
    ),
    (
        "xue_god_all_nighter.png",
        "Card 'All-Night Sprint': intense anime-style dramatic close-up of XueGod pushing up the bridge of his black sunglasses with one fingertip as twin blazing golden-red star flares ignite across his lenses, fiery orange speed-aura blazing behind him and a dim moonlit clock silhouette in the dark background.",
        10109,
    ),
    (
        "xue_god_grind.png",
        "Card 'Grindhound': witty Slay the Spire power card art showing XueGod wearing a tied crimson headband with determined aura beside a small fierce cartoon Shiba Inu dog wearing matching tiny black sunglasses and holding a glowing golden pen, surrounded by subtle golden energy sparks on a dark warm-brown backdrop.",
        10110,
    ),
    (
        "xue_god_steady_nerves.png",
        "Card 'Steady Nerves': iconic calm defensive power card showing XueGod sitting totally unfazed and relaxed with arms folded inside a solid glowing steel-blue hexagonal energy barrier while chaotic dark-red pressure lightning bolts and wind bounce harmlessly off the shield. Clean steel-blue vs dark crimson contrast.",
        10111,
    ),
    (
        "xue_god_gaokao_finisher.png",
        "Card 'Gaokao Finale': epic rare finisher illustration showing XueGod standing at the center of a swirling dark storm of fluttering white exam sheets, swinging a massive radiant golden-crimson beam of pure energy diagonally across the frame in a dramatic decisive strike. Epic dark indigo and brilliant gold-red climax lighting.",
        10112,
    ),
    (
        "xue_god_bird_baby.png",
        "Card 'Little Bird, Darling': charming comedic contrast showing cool sunglasses-wearing XueGod gently extending one index finger where a tiny plump glowing yellow-gold sparrow bird perches peacefully, radiating soft soothing pale-cyan calming rings into a dark twilight backdrop.",
        10113,
    ),
    (
        "xue_god_pressure_master.png",
        "Card 'Pressure Master': regal rare power card showing XueGod wearing a sleek minimalist golden-iron crown tilted slightly over his messy black hair and sunglasses, effortlessly balancing a crackling crimson orb of compressed pressure in one upturned palm while emerald-gold fortress runes glow softly around him.",
        10114,
    ),
]

ARM_JOBS: list[tuple[str, str, str, int]] = [
    (
        "multiplayer_hand_xuegod_point.png",
        "multiplayer_hand_watcher_point.png",
        "Strictly match the exact vertical bottom-up arm pose, position, proportions, and pointing right-hand anatomy of image 1 (back of hand facing viewer, thumb tucked on the left, index finger pointing straight up at top ~2%–30% height, sleeve occupying lower ~65% down to bottom edge). Replace the purple robe sleeve with the Chinese high school red tracksuit long sleeve with crisp white side stripes and white ribbed wrist cuff from image 2. Bold dark ink outlines, clean painterly Slay the Spire 2 UI sprite style, on a pure flat solid white (#FFFFFF) background with NO shadows, NO gradients, NO text, NO watermarks.",
        20201,
    ),
    (
        "multiplayer_hand_xuegod_rock.png",
        "multiplayer_hand_watcher_rock.png",
        "Strictly match the exact vertical bottom-up arm pose, position, proportions, and clenched right-fist (Rock) anatomy of image 1 (back of hand facing viewer, thumb side on the left, closed fist at top ~12%–30% height, sleeve occupying lower ~65% down to bottom edge). Replace the purple robe sleeve with the Chinese high school red tracksuit long sleeve with crisp white side stripes and white ribbed wrist cuff from image 2. Bold dark ink outlines, clean painterly Slay the Spire 2 UI sprite style, on a pure flat solid white (#FFFFFF) background with NO shadows, NO gradients, NO text, NO watermarks.",
        20202,
    ),
    (
        "multiplayer_hand_xuegod_paper.png",
        "multiplayer_hand_watcher_paper.png",
        "Strictly match the exact vertical bottom-up arm pose, position, proportions, and open five-finger palm (Paper) anatomy of image 1 (back of right hand facing viewer, thumb on the left, fingers spread neatly upward in top ~30% height, sleeve occupying lower ~65% down to bottom edge). Replace the purple robe sleeve with the Chinese high school red tracksuit long sleeve with crisp white side stripes and white ribbed wrist cuff from image 2. Bold dark ink outlines, clean painterly Slay the Spire 2 UI sprite style, on a pure flat solid white (#FFFFFF) background with NO shadows, NO gradients, NO text, NO watermarks.",
        20203,
    ),
    (
        "multiplayer_hand_xuegod_scissors.png",
        "multiplayer_hand_watcher_scissors.png",
        "Strictly match the exact vertical bottom-up arm pose, position, proportions, and two-finger V-sign (Scissors) anatomy of image 1 (back of right hand facing viewer, thumb on the left, index and middle fingers extended in a V in top ~30% height, sleeve occupying lower ~65% down to bottom edge). Replace the purple robe sleeve with the Chinese high school red tracksuit long sleeve with crisp white side stripes and white ribbed wrist cuff from image 2. Bold dark ink outlines, clean painterly Slay the Spire 2 UI sprite style, on a pure flat solid white (#FFFFFF) background with NO shadows, NO gradients, NO text, NO watermarks.",
        20204,
    ),
]


def cover_crop(img: Image.Image, tw: int, th: int) -> Image.Image:
    w, h = img.size
    tr = tw / th
    sr = w / h
    if sr > tr:
        ch = h
        cw = int(round(h * tr))
    else:
        cw = w
        ch = int(round(w / tr))
    x0 = (w - cw) // 2
    y0 = (h - ch) // 2
    return img.crop((x0, y0, x0 + cw, y0 + ch)).resize((tw, th), Image.Resampling.LANCZOS)


def cutout_arm_422x1200(src_path: Path, dst_path: Path) -> None:
    rgba = Image.open(src_path).convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    def is_bg(r: int, g: int, b: int) -> bool:
        return r >= 236 and g >= 236 and b >= 236 and (max(r, g, b) - min(r, g, b)) <= 22

    visited = bytearray(w * h)
    q: deque[tuple[int, int]] = deque()
    for x in range(w):
        for y in (0, h - 1):
            if is_bg(*px[x, y][:3]):
                visited[y * w + x] = 1
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if is_bg(*px[x, y][:3]) and not visited[y * w + x]:
                visited[y * w + x] = 1
                q.append((x, y))

    while q:
        x, y = q.popleft()
        px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not visited[ny * w + nx] and is_bg(*px[nx, ny][:3]):
                visited[ny * w + nx] = 1
                q.append((nx, ny))

    # Defringe 1px edge
    border = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            r, g, b, a = px[x, y]
            if a > 0 and (px[x - 1, y][3] == 0 or px[x + 1, y][3] == 0 or px[x, y - 1][3] == 0 or px[x, y + 1][3] == 0):
                lum = (r + g + b) / 3.0
                if lum >= 212 and (max(r, g, b) - min(r, g, b)) <= 35:
                    border.append((x, y, r, g, b, lum))
    for x, y, r, g, b, lum in border:
        t = max(0.0, min(1.0, (236.0 - lum) / 24.0))
        px[x, y] = (r, g, b, int(round(255 * t)))

    resized = rgba.resize((422, 1200), Image.Resampling.LANCZOS)
    # Soft bottom feather fade matching WatcherMod arms (~92% to 99% Y)
    rpx = resized.load()
    fade_start = int(1200 * 0.91)
    fade_end = int(1200 * 0.99)
    for y in range(fade_start, 1200):
        factor = max(0.0, 1.0 - (y - fade_start) / max(1, fade_end - fade_start))
        for x in range(422):
            r, g, b, a = rpx[x, y]
            if a > 0:
                rpx[x, y] = (r, g, b, int(round(a * factor)))

    dst_path.parent.mkdir(parents=True, exist_ok=True)
    resized.save(dst_path, "PNG")


def run_harness(refs: list[Path], prompt: str, width: int, height: int, resolution: int, seed: int, out_path: Path) -> None:
    cmd = [
        sys.executable,
        str(HARNESS),
        "generate",
        "--prompt",
        prompt,
        "--width",
        str(width),
        "--height",
        str(height),
        "--resolution",
        str(resolution),
        "--steps",
        "20",
        "--cfg",
        "1.0",
        "--seed",
        str(seed),
        "--out",
        str(out_path),
    ]
    for r in refs:
        cmd.extend(["--ref", str(r)])
    res = subprocess.run(cmd, check=False)
    if res.returncode != 0:
        raise RuntimeError(f"Harness failed ({res.returncode}) for {out_path.name}")


def build_qa_sheets() -> None:
    big_dir = RES_IMG / "card_portraits" / "big"
    # 14 cards in a 4x4 grid (each 360x274)
    cw, ch, pad = 360, 274, 10
    sheet = Image.new("RGB", (4 * cw + 5 * pad, 4 * ch + 5 * pad), (20, 22, 28))
    for i, (fname, _, _) in enumerate(CARD_JOBS):
        p = big_dir / fname
        if not p.exists():
            continue
        r, c = divmod(i, 4)
        im = Image.open(p).convert("RGB").resize((cw, ch), Image.Resampling.LANCZOS)
        sheet.paste(im, (pad + c * (cw + pad), pad + r * (ch + pad)))
    sheet.save(BRAIN_SCRATCH / "qwen21_all14_cards_qa.png", "PNG")

    # 4 arms on checkerboard (each 211x600)
    hands_dir = RES_IMG / "character" / "hands"
    aw, ah = 211, 600
    arm_sheet = Image.new("RGBA", (4 * aw + 5 * pad, ah + 2 * pad), (32, 36, 44, 255))
    apx = arm_sheet.load()
    for y in range(arm_sheet.height):
        for x in range(arm_sheet.width):
            v = 50 if ((x // 16 + y // 16) % 2 == 0) else 36
            apx[x, y] = (v, v, v + 4, 255)
    for i, (fname, _, _, _) in enumerate(ARM_JOBS):
        p = hands_dir / fname
        if not p.exists():
            continue
        im = Image.open(p).convert("RGBA").resize((aw, ah), Image.Resampling.LANCZOS)
        arm_sheet.alpha_composite(im, (pad + i * (aw + pad), pad))
    arm_sheet.save(BRAIN_SCRATCH / "qwen21_4arms_qa.png", "PNG")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--only", choices=["all", "cards", "arms"], default="all")
    args = ap.parse_args()

    t_start = time.time()
    big_dir = RES_IMG / "card_portraits" / "big"
    small_dir = RES_IMG / "card_portraits"
    hands_dir = RES_IMG / "character" / "hands"
    hands_dir.mkdir(parents=True, exist_ok=True)

    if args.only in ("all", "cards"):
        for idx, (fname, desc, seed) in enumerate(CARD_JOBS, start=1):
            raw_path = RAW_OUT / fname
            if args.force or not raw_path.exists():
                print(f"[CARD {idx}/{len(CARD_JOBS)}] Generating {fname}...", flush=True)
                run_harness([STYLE_REF, CHAR_REF], COMMON_CARD_PREFIX + desc, 1024, 768, 768, seed, raw_path)
            else:
                print(f"[CARD {idx}/{len(CARD_JOBS)}] Reusing cached {fname}", flush=True)

            im = Image.open(raw_path).convert("RGB")
            big = cover_crop(im, 1000, 760)
            big.save(big_dir / fname, "PNG")
            big.resize((250, 190), Image.Resampling.LANCZOS).save(small_dir / fname, "PNG")

    if args.only in ("all", "arms"):
        for idx, (fname, watcher_ref_name, desc, seed) in enumerate(ARM_JOBS, start=1):
            raw_path = RAW_OUT / fname
            w_ref = WATCHER_HANDS / watcher_ref_name
            if args.force or not raw_path.exists():
                print(f"[ARM {idx}/{len(ARM_JOBS)}] Generating {fname}...", flush=True)
                run_harness([w_ref, CHAR_REF], desc, 448, 1216, 768, seed, raw_path)
            else:
                print(f"[ARM {idx}/{len(ARM_JOBS)}] Reusing cached {fname}", flush=True)

            cutout_arm_422x1200(raw_path, hands_dir / fname)

    build_qa_sheets()
    print(f"ALL DONE in {time.time() - t_start:.1f}s! QA sheets written to {BRAIN_SCRATCH}", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
