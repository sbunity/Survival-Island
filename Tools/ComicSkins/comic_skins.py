import argparse
import json
import os
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

TOOL_ROOT = Path(__file__).resolve().parent
PROJECT_ROOT = TOOL_ROOT.parents[1]
REFS_ROOT = TOOL_ROOT / "Refs"
TEMPLATE_PATH = TOOL_ROOT / "brief_template.md"

CODEX_CANVASES = ((1536, 1024), (1024, 1536), (1254, 1254))
REFERENCE_FILES = ("turnaround.png", "closeup.png")
DESCRIPTION_FILE = "description.md"
PATCH_GRID = 24
PATCH_BORDER = 8


class Job:
    def __init__(self, folder):
        self.folder = Path(folder).resolve()
        self.data = json.loads((self.folder / "job.json").read_text(encoding="utf-8"))
        self.skin_refs = REFS_ROOT / self.data["skinName"]
        self.base_refs = REFS_ROOT / self.data["baseSkinName"]

    @property
    def panels(self):
        return self.data["panels"]

    def select(self, only):
        if not only:
            return self.panels
        wanted = set(only)
        return [p for p in self.panels if self.stem(p) in wanted or self.stem(p).split("_")[0] in wanted]

    @staticmethod
    def stem(panel):
        return Path(panel["sprite"]).stem

    def source(self, panel):
        return PROJECT_ROOT / panel["sprite"]

    def path(self, kind, panel, suffix=".png"):
        return self.folder / kind / f"{self.stem(panel)}{suffix}"

    def layout(self):
        return json.loads((self.folder / "layout.json").read_text(encoding="utf-8"))

    def rois(self):
        path = self.folder / "rois.json"
        return json.loads(path.read_text(encoding="utf-8")) if path.exists() else {}


def choose_canvas(width, height):
    fitting = [c for c in CODEX_CANVASES if c[0] >= width and c[1] >= height]
    if not fitting:
        raise SystemExit(f"Panel {width}x{height} does not fit any Codex canvas {CODEX_CANVASES}.")
    aspect = width / height
    return min(fitting, key=lambda c: abs(c[0] / c[1] - aspect))


def read_description(folder):
    path = folder / DESCRIPTION_FILE
    if not path.exists():
        raise SystemExit(f"Missing {path}. Describe the skin for Codex there.")
    return path.read_text(encoding="utf-8").strip()


def prepare(job, args):
    for name in REFERENCE_FILES:
        if not (job.skin_refs / name).exists():
            raise SystemExit(f"Missing {job.skin_refs / name}. Render it from the Comic Skins window first.")

    template = TEMPLATE_PATH.read_text(encoding="utf-8")
    base_description = read_description(job.base_refs)
    skin_description = read_description(job.skin_refs)
    layout = {}

    for kind in ("in", "out", "prompts", "logs"):
        (job.folder / kind).mkdir(parents=True, exist_ok=True)

    for panel in job.panels:
        image = Image.open(job.source(panel)).convert("RGB")
        width, height = image.size
        canvas_width, canvas_height = choose_canvas(width, height)
        x, y = (canvas_width - width) // 2, (canvas_height - height) // 2

        pixels = np.asarray(image)
        padded = np.pad(pixels, ((y, canvas_height - height - y), (x, canvas_width - width - x), (0, 0)), mode="edge")
        Image.fromarray(padded).save(job.path("in", panel))

        layout[job.stem(panel)] = {"canvas": [canvas_width, canvas_height], "offset": [x, y], "size": [width, height]}

        output = f"out/{job.stem(panel)}.png"
        prompt = (template
                  .replace("{BASE_DESCRIPTION}", base_description)
                  .replace("{SKIN_DESCRIPTION}", skin_description)
                  .replace("{WIDTH}", str(canvas_width))
                  .replace("{HEIGHT}", str(canvas_height))
                  .replace("{OUTPUT}", output))
        job.path("prompts", panel, ".md").write_text(prompt, encoding="utf-8")

    (job.folder / "layout.json").write_text(json.dumps(layout, indent=2), encoding="utf-8")
    print(f"Prepared {len(job.panels)} panel(s) in {job.folder}")


def find_codex(explicit):
    if explicit:
        return explicit
    if os.environ.get("CODEX_EXE"):
        return os.environ["CODEX_EXE"]
    root = Path(os.environ.get("LOCALAPPDATA", "")) / "OpenAI" / "Codex" / "bin"
    candidates = sorted(root.glob("*/codex.exe"), key=lambda p: p.stat().st_mtime, reverse=True)
    if not candidates:
        raise SystemExit("codex.exe was not found. Pass --codex or set CODEX_EXE.")
    return str(candidates[0])


def draw(job, args):
    codex = find_codex(args.codex)
    references = [job.skin_refs / name for name in REFERENCE_FILES] + [Path(a).resolve() for a in args.anchor]
    panels = [p for p in job.select(args.only) if args.force or not job.path("out", p).exists()]

    if not panels:
        print("Nothing to draw.")
        return

    def run(panel):
        command = [codex, "exec", "--skip-git-repo-check", "-C", str(job.folder), "-s", "workspace-write",
                   "-m", args.model, "-c", f'model_reasoning_effort="{args.effort}"',
                   "-o", str(job.path("logs", panel, ".reply.txt")),
                   "-i", str(job.path("in", panel))]
        for reference in references:
            command += ["-i", str(reference)]
        command.append("-")

        with open(job.path("prompts", panel, ".md"), "r", encoding="utf-8") as prompt, \
                open(job.path("logs", panel, ".log"), "w", encoding="utf-8") as log:
            try:
                subprocess.run(command, stdin=prompt, stdout=log, stderr=subprocess.STDOUT, timeout=args.timeout)
            except subprocess.TimeoutExpired:
                log.write("\nTIMEOUT\n")

        return panel, job.path("out", panel).exists()

    print(f"Drawing {len(panels)} panel(s) with {args.parallel} parallel Codex session(s)...", flush=True)
    failed = []

    with ThreadPoolExecutor(max_workers=args.parallel) as pool:
        for future in as_completed(pool.submit(run, p) for p in panels):
            panel, ok = future.result()
            print(f"  {'done' if ok else 'FAILED'}: {job.stem(panel)}", flush=True)
            if not ok:
                failed.append(job.stem(panel))

    if failed:
        print(f"Failed: {', '.join(failed)}. See logs/.")


def to_gray(pixels):
    return pixels @ np.array([0.299, 0.587, 0.114], dtype=np.float32)


def shift_cost(base_gray, canvas_gray, x, y):
    height, width = base_gray.shape
    window = canvas_gray[y:y + height, x:x + width]
    return np.minimum(np.abs(window - base_gray), 40.0).mean()


def align(base, canvas, offset, radius):
    height, width = base.shape[:2]
    padded = np.pad(canvas, ((radius, radius), (radius, radius), (0, 0)), mode="edge")
    base_gray = to_gray(base)
    canvas_gray = to_gray(padded)
    ox, oy = offset[0] + radius, offset[1] + radius

    step = 4
    small_base = base_gray[::step, ::step]
    best = (0, 0)
    best_cost = None
    for dy in range(-radius, radius + 1, step):
        for dx in range(-radius, radius + 1, step):
            window = canvas_gray[oy + dy:oy + dy + height:step, ox + dx:ox + dx + width:step]
            cost = np.minimum(np.abs(window[:small_base.shape[0], :small_base.shape[1]] - small_base), 40.0).mean()
            if best_cost is None or cost < best_cost:
                best, best_cost = (dx, dy), cost

    refined = best
    for dy in range(best[1] - step + 1, best[1] + step):
        for dx in range(best[0] - step + 1, best[0] + step):
            if abs(dx) > radius or abs(dy) > radius:
                continue
            cost = shift_cost(base_gray, canvas_gray, ox + dx, oy + dy)
            if cost < best_cost:
                refined, best_cost = (dx, dy), cost

    dx, dy = refined
    edit = padded[oy + dy:oy + dy + height, ox + dx:ox + dx + width]
    return edit, refined


def dilate(mask, radius):
    if radius <= 0:
        return mask
    result = mask.copy()
    for s in range(1, radius + 1):
        result[:, s:] |= mask[:, :-s]
        result[:, :-s] |= mask[:, s:]
    rows = result.copy()
    for s in range(1, radius + 1):
        result[s:, :] |= rows[:-s, :]
        result[:-s, :] |= rows[s:, :]
    return result


def erode(mask, radius):
    return ~dilate(~mask, radius)


def fill_holes(mask):
    step = 2
    small = mask[::step, ::step]
    image = Image.fromarray(np.pad(small, 1).astype(np.uint8) * 255).copy()
    ImageDraw.floodfill(image, (0, 0), 128)
    holes = np.array(image)[1:-1, 1:-1] == 0
    holes = np.repeat(np.repeat(holes, step, axis=0), step, axis=1)[:mask.shape[0], :mask.shape[1]]
    return mask | holes


def box_blur(values, radius):
    kernel = 2 * radius + 1
    padded = np.pad(np.asarray(values, dtype=np.float64), radius, mode="edge")
    integral = padded.cumsum(axis=0).cumsum(axis=1)
    integral = np.pad(integral, ((1, 0), (1, 0)))
    height, width = values.shape
    total = (integral[kernel:kernel + height, kernel:kernel + width] - integral[:height, kernel:kernel + width]
             - integral[kernel:kernel + height, :width] + integral[:height, :width])
    return (total / (kernel * kernel)).astype(np.float32)


def feather(mask, radius):
    alpha = mask.astype(np.float32)
    for _ in range(3):
        alpha = box_blur(alpha, max(1, radius // 2))
    alpha[alpha < 0.5 / 255.0] = 0.0
    return alpha


def parse_reply_bbox(job, panel):
    path = job.path("logs", panel, ".reply.txt")
    if not path.exists():
        return None
    for match in reversed(re.findall(r"\{[^{}]*\}", path.read_text(encoding="utf-8", errors="ignore"))):
        try:
            box = json.loads(match).get("hero_bbox")
        except json.JSONDecodeError:
            continue
        if isinstance(box, list) and len(box) == 4:
            return [float(v) for v in box]
    return None


def hero_roi(job, panel, layout_entry, generated_size, shift, shape, margin_ratio):
    height, width = shape
    manual = job.rois().get(job.stem(panel))
    if manual:
        x, y, w, h = manual
        return max(0, int(x)), max(0, int(y)), min(width, int(x + w)), min(height, int(y + h))

    box = parse_reply_bbox(job, panel)
    if box is None:
        return None

    canvas_width, canvas_height = layout_entry["canvas"]
    sx, sy = canvas_width / generated_size[0], canvas_height / generated_size[1]
    ox, oy = layout_entry["offset"]
    x0 = box[0] * sx - ox - shift[0]
    y0 = box[1] * sy - oy - shift[1]
    x1 = box[2] * sx - ox - shift[0]
    y1 = box[3] * sy - oy - shift[1]
    margin = margin_ratio * max(x1 - x0, y1 - y0) + 24
    return (max(0, int(x0 - margin)), max(0, int(y0 - margin)),
            min(width, int(x1 + margin)), min(height, int(y1 + margin)))


def build_mask(base, edit, roi, threshold):
    difference = np.abs(base - edit).max(axis=2)
    changed = box_blur(difference, 2) > threshold
    changed = dilate(erode(changed, 2), 2)

    if roi is not None:
        limited = np.zeros_like(changed)
        x0, y0, x1, y1 = roi
        limited[y0:y1, x0:x1] = changed[y0:y1, x0:x1]
        changed = limited

    changed = erode(dilate(changed, 10), 10)
    changed = fill_holes(changed)
    return dilate(changed, 6)


def snap_to_grid(low, high, size):
    start = (low - PATCH_BORDER) // PATCH_GRID * PATCH_GRID
    end = -(-(high + PATCH_BORDER) // PATCH_GRID) * PATCH_GRID
    return max(0, start), min(size, end)


def patch_rect(alpha, width, height):
    ys, xs = np.nonzero(alpha > 0)
    left, right = snap_to_grid(xs.min(), xs.max() + 1, width)
    bottom, top = snap_to_grid(height - ys.max() - 1, height - ys.min(), height)
    return int(left), int(height - top), int(right), int(height - bottom)


def thumbnail(pixels, width, rect=None, color=(255, 40, 40)):
    image = Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8))
    scale = width / image.width
    image = image.resize((width, max(1, round(image.height * scale))), Image.LANCZOS)
    if rect:
        draw = ImageDraw.Draw(image)
        draw.rectangle([v * scale for v in rect], outline=color, width=3)
    return image


def composite(job, args):
    layout = job.layout()
    result = {"skinId": job.data["skinId"], "patches": []}
    review = []

    for kind in ("patches", "composites"):
        (job.folder / kind).mkdir(parents=True, exist_ok=True)

    for panel in job.select(args.only):
        stem = job.stem(panel)
        generated_path = job.path("out", panel)
        if not generated_path.exists():
            print(f"  skipped {stem}: no Codex output")
            continue

        base = np.asarray(Image.open(job.source(panel)).convert("RGB"), dtype=np.float32)
        height, width = base.shape[:2]
        entry = layout[stem]

        generated = Image.open(generated_path).convert("RGB")
        generated_size = generated.size
        if generated.size != tuple(entry["canvas"]):
            generated = generated.resize(tuple(entry["canvas"]), Image.LANCZOS)

        edit, shift = align(base, np.asarray(generated, dtype=np.float32), entry["offset"], args.align_radius)
        roi = hero_roi(job, panel, entry, generated_size, shift, (height, width), args.roi_margin)
        mask = build_mask(base, edit, roi, args.threshold)

        if not mask.any():
            print(f"  skipped {stem}: Codex output does not differ from the panel")
            continue

        alpha = feather(mask, args.feather)
        blended = base * (1.0 - alpha[..., None]) + edit * alpha[..., None]
        x0, y0, x1, y1 = patch_rect(alpha, width, height)

        patch = np.clip(np.rint(blended[y0:y1, x0:x1]), 0, 255).astype(np.uint8)
        Image.fromarray(patch).save(job.path("patches", panel))
        Image.fromarray(np.clip(np.rint(blended), 0, 255).astype(np.uint8)).save(job.path("composites", panel))

        outside = alpha == 0
        fidelity = float(np.abs(base - edit).mean(axis=2)[outside].mean()) if outside.any() else 0.0
        coverage = (x1 - x0) * (y1 - y0) / (width * height)

        result["patches"].append({
            "panel": panel["panel"], "file": f"patches/{stem}.png",
            "x": x0, "y": y0, "width": x1 - x0, "height": y1 - y0,
            "panelWidth": width, "panelHeight": height,
        })
        review.append((stem, base, blended, edit, (x0, y0, x1, y1), roi))
        print(f"  {stem}: patch {x1 - x0}x{y1 - y0} ({coverage:.0%} of panel), shift {shift}, "
              f"roi {'manual/codex' if roi else 'none'}, diff outside {fidelity:.1f}")

    (job.folder / "patches.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    save_review(job, review)
    print(f"Wrote {len(result['patches'])} patch(es) to {job.folder / 'patches.json'}")


def save_review(job, rows):
    if not rows:
        return
    column = 420
    images = []
    for stem, base, blended, edit, rect, roi in rows:
        tiles = [thumbnail(base, column), thumbnail(blended, column, rect), thumbnail(edit, column, roi, (40, 160, 255))]
        row = Image.new("RGB", (column * 3, tiles[0].height + 18), (32, 32, 32))
        ImageDraw.Draw(row).text((4, 2), f"{stem}   base | composite + patch | codex + roi", fill=(255, 230, 0))
        for i, tile in enumerate(tiles):
            row.paste(tile, (i * column, 18))
        images.append(row)
    sheet = Image.new("RGB", (column * 3, sum(i.height for i in images)), (32, 32, 32))
    y = 0
    for image in images:
        sheet.paste(image, (0, y))
        y += image.height
    sheet.save(job.folder / "review.png")


def status(job, args):
    for panel in job.panels:
        flags = [kind for kind in ("in", "out", "patches") if job.path(kind, panel).exists()]
        print(f"  {job.stem(panel):32} {' '.join(flags)}")


def main():
    parser = argparse.ArgumentParser(description="Comic hero skin pipeline: prepare -> draw (Codex) -> composite.")
    sub = parser.add_subparsers(dest="command", required=True)

    def add(name, handler, help_text):
        command = sub.add_parser(name, help=help_text)
        command.add_argument("job", help="Job folder exported from Tools/Comics/Comic Skins (contains job.json)")
        command.add_argument("--only", nargs="*", default=[], help="Panel ids or sprite names to process, e.g. i01 d03")
        command.set_defaults(handler=handler)
        return command

    add("prepare", prepare, "Pad panels to Codex canvases and write per-panel prompts")

    draw_command = add("draw", draw, "Run Codex for every panel that has no output yet")
    draw_command.add_argument("--parallel", type=int, default=3)
    draw_command.add_argument("--model", default="gpt-6.2-sol")
    draw_command.add_argument("--effort", default="medium")
    draw_command.add_argument("--timeout", type=int, default=900)
    draw_command.add_argument("--anchor", nargs="*", default=[], help="Approved outputs passed as style anchors")
    draw_command.add_argument("--codex", default=None)
    draw_command.add_argument("--force", action="store_true")

    composite_command = add("composite", composite, "Blend Codex output into the panel and cut grid-aligned patches")
    composite_command.add_argument("--threshold", type=float, default=18.0)
    composite_command.add_argument("--feather", type=int, default=6)
    composite_command.add_argument("--roi-margin", type=float, default=0.12)
    composite_command.add_argument("--align-radius", type=int, default=16)

    add("status", status, "Show which panels are prepared, drawn and patched")

    args = parser.parse_args()
    args.handler(Job(args.job), args)


if __name__ == "__main__":
    sys.exit(main())
