#!/usr/bin/env python3
"""
Minimal ComfyUI Qwen-Image-2.1 API Harness (t2i & multi-image edit).

Usage examples:
  python scripts/qwen21_harness.py status
  python scripts/qwen21_harness.py edit \
      --ref src/XueGod/images/character/combat.png \
      --prompt "Slay the Spire 2 style 4:3 card art..." \
      --width 1024 --height 768 --steps 20 --out scratch_test.png
"""

from __future__ import annotations

import argparse
import json
import mimetypes
import random
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path
from typing import Any

DEFAULT_API = "http://127.0.0.1:8188"
DEFAULT_UNET = "qwen_image_2.1_int8_convrot.safetensors"
DEFAULT_CLIP = "qwen3vl_8b_w4a8.safetensors"
DEFAULT_VAE = "qwen_image_2.1_vae_bf16.safetensors"


def http_json(url: str, payload: dict[str, Any] | None = None, timeout: int = 30) -> Any:
    data = None
    headers = {}
    if payload is not None:
        data = json.dumps(payload).encode("utf-8")
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(url, data=data, headers=headers, method="POST" if data else "GET")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def upload_image(api_base: str, file_path: Path) -> str:
    boundary = f"----QwenHarness{uuid.uuid4().hex}"
    mime = mimetypes.guess_type(file_path.name)[0] or "application/octet-stream"
    file_bytes = file_path.read_bytes()

    parts = [
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="image"; filename="{file_path.name}"\r\n'
        f"Content-Type: {mime}\r\n\r\n".encode("utf-8"),
        file_bytes,
        b"\r\n",
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="overwrite"\r\n\r\ntrue\r\n'.encode("utf-8"),
        f"--{boundary}--\r\n".encode("utf-8"),
    ]
    body = b"".join(parts)
    req = urllib.request.Request(
        f"{api_base}/api/upload/image",
        data=body,
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=30) as resp:
        info = json.loads(resp.read().decode("utf-8"))
    subfolder = info.get("subfolder") or ""
    name = info["name"]
    return f"{subfolder}/{name}" if subfolder else name


def build_workflow(
    prompt_text: str,
    negative_prompt: str,
    ref_names: list[str],
    width: int | None,
    height: int | None,
    resolution: int,
    steps: int,
    cfg: float,
    seed: int,
    prefix: str,
) -> dict[str, Any]:
    graph: dict[str, Any] = {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": DEFAULT_UNET, "weight_dtype": "default"},
        },
        "2": {
            "class_type": "CLIPLoader",
            "inputs": {"clip_name": DEFAULT_CLIP, "type": "qwen_image", "device": "default"},
        },
        "3": {
            "class_type": "VAELoader",
            "inputs": {"vae_name": DEFAULT_VAE},
        },
        "6": {
            "class_type": "QwenImage21Cache",
            "inputs": {"model": ["1", 0], "device": "auto", "dtype": "default"},
        },
    }

    enc_inputs: dict[str, Any] = {
        "clip": ["2", 0],
        "prompt": prompt_text,
        "negative_prompt": negative_prompt,
        "resolution": resolution,
    }

    if ref_names:
        enc_inputs["vae"] = ["3", 0]
        for idx, img_name in enumerate(ref_names, start=1):
            node_id = str(20 + idx)
            graph[node_id] = {"class_type": "LoadImage", "inputs": {"image": img_name}}
            enc_inputs[f"images.image_{idx}"] = [node_id, 0]

    graph["4"] = {"class_type": "TextEncodeQwenImage21", "inputs": enc_inputs}

    if width and height:
        graph["5"] = {
            "class_type": "EmptyLatentImage",
            "inputs": {"width": width, "height": height, "batch_size": 1},
        }
        latent_ref = ["5", 0]
    elif ref_names:
        latent_ref = ["4", 2]
    else:
        graph["5"] = {
            "class_type": "EmptyLatentImage",
            "inputs": {"width": resolution, "height": resolution, "batch_size": 1},
        }
        latent_ref = ["5", 0]

    graph["7"] = {
        "class_type": "KSampler",
        "inputs": {
            "model": ["6", 0],
            "positive": ["4", 0],
            "negative": ["4", 1],
            "latent_image": latent_ref,
            "seed": seed,
            "steps": steps,
            "cfg": cfg,
            "sampler_name": "euler",
            "scheduler": "simple",
            "denoise": 1.0,
        },
    }
    graph["8"] = {"class_type": "VAEDecode", "inputs": {"samples": ["7", 0], "vae": ["3", 0]}}
    graph["9"] = {"class_type": "SaveImage", "inputs": {"filename_prefix": prefix, "images": ["8", 0]}}

    return {"client_id": f"xuegod-harness-{uuid.uuid4().hex[:8]}", "prompt": graph}


def run_generation(args: argparse.Namespace) -> int:
    api = args.api.rstrip("/")
    ref_paths = [Path(p) for p in (args.ref or [])]
    uploaded: list[str] = []
    for rp in ref_paths:
        if not rp.exists():
            print(f"ERROR: reference image not found: {rp}", file=sys.stderr)
            return 2
        up_name = upload_image(api, rp)
        print(f"Uploaded ref: {rp.name} -> {up_name}")
        uploaded.append(up_name)

    seed = args.seed if args.seed is not None else random.randint(1, 2**50)
    payload = build_workflow(
        prompt_text=args.prompt,
        negative_prompt=args.neg,
        ref_names=uploaded,
        width=args.width,
        height=args.height,
        resolution=args.resolution,
        steps=args.steps,
        cfg=args.cfg,
        seed=seed,
        prefix=args.prefix,
    )

    t0 = time.time()
    try:
        qresp = http_json(f"{api}/api/prompt", payload)
    except urllib.error.HTTPError as e:
        err_body = e.read().decode("utf-8", errors="replace")
        print(f"PROMPT REJECTED ({e.code}): {err_body}", file=sys.stderr)
        return 3

    prompt_id = qresp.get("prompt_id")
    if not prompt_id:
        print(f"ERROR: missing prompt_id: {qresp}", file=sys.stderr)
        return 3
    print(f"Queued prompt_id={prompt_id} seed={seed} steps={args.steps}")

    deadline = time.time() + args.timeout
    while time.time() < deadline:
        time.sleep(2.0)
        hist = http_json(f"{api}/api/history/{prompt_id}")
        entry = hist.get(prompt_id)
        if not entry:
            continue
        status = entry.get("status", {})
        if status.get("status_str") == "error":
            print(f"EXECUTION ERROR: {json.dumps(status, ensure_ascii=False)}", file=sys.stderr)
            return 4
        if status.get("completed"):
            images = entry.get("outputs", {}).get("9", {}).get("images", [])
            if not images:
                print(f"ERROR: completed without output images: {entry}", file=sys.stderr)
                return 5
            img_meta = images[0]
            qs = urllib.parse.urlencode(
                {
                    "filename": img_meta["filename"],
                    "subfolder": img_meta.get("subfolder", ""),
                    "type": img_meta.get("type", "output"),
                }
            )
            out_path = Path(args.out)
            out_path.parent.mkdir(parents=True, exist_ok=True)
            with urllib.request.urlopen(f"{api}/api/view?{qs}", timeout=30) as resp:
                out_path.write_bytes(resp.read())
            elapsed = time.time() - t0
            print(f"SUCCESS in {elapsed:.1f}s -> {out_path} ({out_path.stat().st_size // 1024} KB)")
            return 0

    print(f"TIMEOUT after {args.timeout}s waiting for {prompt_id}", file=sys.stderr)
    return 6


def main() -> int:
    p = argparse.ArgumentParser(description="Minimal ComfyUI Qwen-Image-2.1 harness")
    p.add_argument("--api", default=DEFAULT_API)
    sub = p.add_subparsers(dest="cmd", required=True)

    sub.add_parser("status", help="Check ComfyUI server status and VRAM")

    gen = sub.add_parser("generate", help="Run Qwen-Image-2.1 t2i or reference-guided edit")
    gen.add_argument("--prompt", required=True)
    gen.add_argument("--neg", default="")
    gen.add_argument("--ref", action="append", help="Reference image path (repeatable)")
    gen.add_argument("--width", type=int, default=None, help="Override output latent width")
    gen.add_argument("--height", type=int, default=None, help="Override output latent height")
    gen.add_argument("--resolution", type=int, default=1024)
    gen.add_argument("--steps", type=int, default=20)
    gen.add_argument("--cfg", type=float, default=1.0)
    gen.add_argument("--seed", type=int, default=None)
    gen.add_argument("--prefix", default="XueGod_Qwen21")
    gen.add_argument("--timeout", type=int, default=300)
    gen.add_argument("--out", required=True, help="Output PNG path")

    args = p.parse_args()
    if args.cmd == "status":
        stats = http_json(f"{args.api.rstrip('/')}/system_stats")
        print(json.dumps(stats, indent=2, ensure_ascii=False))
        return 0
    return run_generation(args)


if __name__ == "__main__":
    raise SystemExit(main())
