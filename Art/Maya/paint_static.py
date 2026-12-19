"""Paints the atlas of a static model (a building or a prop) from the JSON its Maya script writes.

Like paint_character.py, the light, shadow and ink are painted into the texture; the game only adds the outline, highlights
and lamps. Buildings can be turned any way in the game, so the painted light comes from above (tops lighter, the
lower wall and the undersides darker, shadows under every ledge) rather than from one side.

detail "npc" is the plain level: flat colour, light from above, shadows under ledges, recessed frames.
detail "hero" adds weather: blotches, rain streaks, cracks, plaster broken back to brick, posters, rust and scratches.
"""
import json
import math
import struct
import zlib

import numpy as np

PALETTE = {                                   # the game's material colours (sRGB), plus a few painted-only ones
    "concrete": "#4a505a", "concrete_dark": "#353a43", "trim": "#2b2f36", "metal": "#3a3f47",
    "shutter": "#3a3f47", "rust": "#5a4636", "crimson": "#5c1f22", "wood": "#5e4632", "paper": "#efe6cf",
    "shawl": "#5d5148", "coat": "#3b3e44", "formal": "#16171b", "glass": "#15191f",
    "brick": "#6b4136", "plaster": "#6b6155", "teal_paint": "#33494a", "corrugated": "#474c51", "ochre": "#7a6440",
    "leaf": "#3f5a3a", "canvas": "#6d6a5a", "sand": "#7a6e55", "bread": "#9a6332",
    "awning_green": "#2c6b3f", "awning_cream": "#f6dca6",
    "gold": "#e8a93a",
}
BRICK = "#6b4136"
MORTAR = "#3a3330"
INK = "#0b0c10"


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255.0


def noise(h, w, cells, seed):
    """Smooth value noise, 0-1, with about `cells` blobs across the width."""
    rng = np.random.default_rng(seed)
    cx = max(2, int(cells))
    cy = max(2, int(cells * h / max(w, 1)))
    g = rng.random((cy + 1, cx + 1))
    y = np.linspace(0, cy, h, endpoint=False)[:, None]
    x = np.linspace(0, cx, w, endpoint=False)[None, :]
    x0, y0 = x.astype(int), y.astype(int)
    fx, fy = x - x0, y - y0
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = g[y0, x0] * (1 - fx) + g[y0, x0 + 1] * fx
    b = g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x0 + 1] * fx
    return a * (1 - fy) + b * fy


def fbm(h, w, cells, seed, octaves=3):
    total, amp, norm = np.zeros((h, w)), 1.0, 0.0
    for o in range(octaves):
        total += noise(h, w, cells * 2 ** o, seed + o * 17) * amp
        norm += amp
        amp *= 0.5
    return total / norm


class Region:
    """One rectangle of the atlas, painted in its own u, v (0-1 inside the padding)."""

    def __init__(self, img, rect, pad, size_m=(1.0, 1.0)):
        x, y, w, h = rect
        self.img, self.x, self.y, self.w, self.h, self.pad = img, x, y, w, h, pad
        self.wm, self.hm = size_m
        px = (np.arange(w) + 0.5 - pad) / (w - 2 * pad)
        py = 1.0 - (np.arange(h) + 0.5 - pad) / (h - 2 * pad)
        self.U, self.V = np.meshgrid(px, py)
        self.X, self.Y = self.U * self.wm, self.V * self.hm          # metres from the bottom left
        self.col = np.zeros((h, w, 3), np.float32)

    def fill(self, mask, colour, amount=1.0):
        m = np.clip(mask, 0, 1)[..., None] * amount
        self.col = self.col * (1 - m) + np.asarray(colour, np.float32) * m

    def darken(self, mask, amount):
        self.col *= (1.0 - np.clip(mask, 0, 1) * amount)[..., None]

    def box_mask(self, x0, y0, x1, y1, soft=0.01):
        return np.clip((self.X - x0) / soft + 0.5, 0, 1) * np.clip((x1 - self.X) / soft + 0.5, 0, 1) * \
            np.clip((self.Y - y0) / soft + 0.5, 0, 1) * np.clip((y1 - self.Y) / soft + 0.5, 0, 1)

    def shadow_below(self, x0, x1, y, depth, amount=0.45):
        """The soft shadow a ledge, sill or awning throws on the wall under it."""
        t = np.clip((y - self.Y) / depth, 0, 1)
        m = (self.Y <= y) * (1 - t) ** 1.5 * np.clip((self.X - x0) / 0.05 + 0.5, 0, 1) * np.clip((x1 - self.X) / 0.05 + 0.5, 0, 1)
        self.darken(m, amount)

    def line(self, pts, width_px, colour=INK, alpha=1.0, metres=True):
        """An ink line through points (metres, or u, v when metres is False), tapering slightly at the ends."""
        pts = np.asarray(pts, np.float64)
        if metres:
            pts = pts / np.array([self.wm, self.hm])
        sx, sy = self.w - 2 * self.pad, self.h - 2 * self.pad
        seg = np.hypot(np.diff(pts[:, 0]) * sx, np.diff(pts[:, 1]) * sy)
        n = max(2, int(seg.sum() / 0.7))
        d = np.concatenate([[0], np.cumsum(seg)]) / max(seg.sum(), 1e-6)
        t = np.linspace(0, 1, n)
        us, vs = np.interp(t, d, pts[:, 0]), np.interp(t, d, pts[:, 1])
        rs = width_px / 2 * (0.55 + 0.45 * np.sin(np.pi * t))
        cover = np.zeros((self.h, self.w), np.float32)
        for u, v, r in zip(us, vs, rs):
            cx, cy = u * sx + self.pad, (1.0 - v) * sy + self.pad
            x0, x1 = int(max(0, cx - r - 2)), int(min(self.w, cx + r + 2))
            y0, y1 = int(max(0, cy - r - 2)), int(min(self.h, cy + r + 2))
            if x0 >= x1 or y0 >= y1:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
            a = np.clip(r + 0.5 - np.hypot(gx - cx, gy - cy), 0, 1)
            cover[y0:y1, x0:x1] = np.maximum(cover[y0:y1, x0:x1], a)
        self.fill(cover * alpha, rgb(colour) if isinstance(colour, str) else colour)

    def outline_box(self, x0, y0, x1, y1, width_px=2.0, alpha=0.9):
        self.line([(x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0)], width_px, alpha=alpha)

    def commit(self):
        self.img[self.y:self.y + self.h, self.x:self.x + self.w] = np.clip(self.col, 0, 1)


# ---------------------------------------------------------------- walls
def paint_wall(r, spec, hero, seed):
    base = rgb(PALETTE[spec["kind"]])
    shade = base * 0.62
    r.col[:] = base
    r.col *= (1.0 + 0.24 * np.clip(r.V, 0, 1))[..., None]                     # light from above
    fabric = spec.get("fabric", False)                                           # canvas: no damp, flaking or patching
    if not fabric:
        r.darken(np.clip(1 - r.Y / 1.3, 0, 1) ** 1.4, 0.3)                      # damp and dirt near the ground
    r.darken(np.clip(1 - r.X / 0.35, 0, 1) + np.clip(1 - (r.wm - r.X) / 0.35, 0, 1), 0.22)   # the corners
    rng = np.random.default_rng(seed)
    f = spec.get("features", {})
    if spec["kind"] == "brick":                                                  # courses of brick, both levels
        course = 0.075
        row = np.floor(r.Y / course)
        mortar = (np.abs(r.Y / course - np.round(r.Y / course)) < 0.12) | \
            (np.abs((r.X / 0.22 + 0.5 * (row % 2)) - np.round(r.X / 0.22 + 0.5 * (row % 2))) < 0.05)
        vary = (0.9 + 0.2 * noise(r.h, r.w, 70, seed + 4)) if hero else 1.0
        r.col = np.where(mortar[..., None], r.col * 0.55, r.col * (vary[..., None] if hero else 1.0))
    if spec["kind"] == "corrugated":                                             # ribs of sheet metal and its seams
        rib = 0.5 + 0.5 * np.sin(r.X / 0.12 * 2 * math.pi)
        r.col *= (0.82 + 0.3 * rib)[..., None]
        for y in np.arange(1.2, r.hm, 1.2):
            r.line([(0, y), (r.wm, y)], 1.6, alpha=0.6)
        if hero:
            for _ in range(int(r.wm * 2)):                                       # rust running down from the seams
                sx, sy = rng.uniform(0, r.wm), rng.choice(np.arange(1.2, r.hm + 0.01, 1.2))
                streak = np.clip(1 - np.abs(r.X - sx) / rng.uniform(0.04, 0.12), 0, 1) * (r.Y < sy) * \
                    np.clip(1 - (sy - r.Y) / rng.uniform(0.3, 1.0), 0, 1)
                r.fill(streak, rgb(PALETTE["rust"]), 0.7)
    for (x0, y0, x1, y1, kind) in f.get("bands", []):                           # a storey painted another colour
        band = rgb(PALETTE[kind]) * (1.0 + 0.2 * np.clip(r.V, 0, 1))[..., None]
        m = r.box_mask(x0, y0, x1, y1, 0.01)
        if hero and not fabric:
            m = m * np.clip((noise(r.h, r.w, 25, seed + 13) - 0.18) / 0.05, 0, 1)   # flaking at the edges
        r.col = r.col * (1 - m[..., None]) + band * m[..., None]
    if hero:
        r.col *= (1 + (fbm(r.h, r.w, 3, seed) - 0.5) * 0.34)[..., None]         # big blotches of damp and patching
        r.col *= (1 + (noise(r.h, r.w, 90, seed + 5) - 0.5) * 0.07)[..., None]  # fine grain of the plaster
        for _ in range(0 if fabric else 3):                                      # patched, repainted squares
            pw, ph = rng.uniform(0.6, 1.6), rng.uniform(0.5, 1.2)
            px, py = rng.uniform(0, r.wm - pw), rng.uniform(1.0, r.hm - ph)
            r.fill(r.box_mask(px, py, px + pw, py + ph, 0.02), base * rng.uniform(0.9, 1.12), 0.55)
    for y in f.get("ledges", []):                                                # shadows under the string courses
        r.shadow_below(0, r.wm, y, 0.45, 0.4)
        r.line([(0, y), (r.wm, y)], 2.2, alpha=0.8)
    for (x0, x1, y) in f.get("overhangs", []):                                   # awning, balcony, AC units
        r.shadow_below(x0 - 0.1, x1 + 0.1, y, 0.7, 0.5)
    for (x0, y0, x1, y1) in f.get("openings", []):                               # windows, door, shutter: a deep recess
        m = 0.09
        r.fill(r.box_mask(x0 - m, y0 - m, x1 + m, y1 + m, 0.015), shade, 0.9)
        r.shadow_below(x0 - m, x1 + m, y1 + m, 0.12, 0.35)
        r.outline_box(x0 - m, y0 - m, x1 + m, y1 + m, 2.0, 0.85)
        r.shadow_below(x0 - 0.15, x1 + 0.15, y0 - 0.08, 0.3, 0.3)               # the sill's shadow
        if hero:                                                                 # rain streaks from the sill
            for _ in range(rng.integers(2, 5)):
                sx = rng.uniform(x0, x1)
                ln = rng.uniform(0.4, 1.6)
                streak = np.clip(1 - np.abs(r.X - sx) / rng.uniform(0.02, 0.06), 0, 1) * \
                    np.clip((y0 - 0.12 - r.Y) / 0.05, 0, 1) * np.clip(1 - (y0 - 0.12 - r.Y) / ln, 0, 1)
                r.darken(streak, 0.35)
    if hero:
        for (x0, x1, y) in f.get("overhangs", []):                               # streaks under the overhangs too
            for _ in range(3):
                sx = rng.uniform(x0, x1)
                ln = rng.uniform(0.5, 1.4)
                streak = np.clip(1 - np.abs(r.X - sx) / 0.04, 0, 1) * (r.Y < y) * np.clip(1 - (y - r.Y) / ln, 0, 1)
                r.darken(streak, 0.3)
        for _ in range(spec.get("brick_patches", 2)):                           # plaster broken back to brick
            cx, cy = rng.uniform(0.6, r.wm - 0.6), rng.uniform(0.8, r.hm - 0.8)
            rx, ry = rng.uniform(0.35, 0.7), rng.uniform(0.25, 0.5)
            edge = np.hypot((r.X - cx) / rx, (r.Y - cy) / ry) + (noise(r.h, r.w, 40, seed + 9) - 0.5) * 0.7
            hole = np.clip((1 - edge) / 0.06, 0, 1)
            if any(x0 - rx - 0.2 < cx < x1 + rx + 0.2 and y0 - ry - 0.2 < cy < y1 + ry + 0.2 for (x0, y0, x1, y1) in f.get("openings", [])):
                continue
            course = 0.075
            row = np.floor(r.Y / course)
            mortar = (np.abs(r.Y / course - np.round(r.Y / course)) < 0.12) | \
                (np.abs((r.X / 0.22 + 0.5 * (row % 2)) - np.round(r.X / 0.22 + 0.5 * (row % 2))) < 0.05)
            brick = rgb(BRICK) * (0.85 + 0.3 * noise(r.h, r.w, 60, seed + 3))[..., None]
            brick = np.where(mortar[..., None], rgb(MORTAR), brick)
            r.col = r.col * (1 - hole[..., None]) + brick * hole[..., None]
            ring = np.clip(1 - np.abs(1 - edge) / 0.05, 0, 1)
            r.fill(ring, rgb(INK), 0.55)
        for _ in range(spec.get("cracks", 4)):                                   # cracks running from corners
            ops = f.get("openings", [])
            if ops:
                x0, y0, x1, y1 = ops[rng.integers(len(ops))]
                x, y = (x0, y1) if rng.random() < 0.5 else (x1, y0)
            else:
                x, y = rng.uniform(0, r.wm), rng.uniform(0.5, r.hm)
            pts = [(x, y)]
            ang = rng.uniform(0, 2 * math.pi)
            for _ in range(rng.integers(4, 8)):
                ang += rng.normal(0, 0.6)
                step = rng.uniform(0.08, 0.22)
                x, y = x + math.cos(ang) * step, y + math.sin(ang) * step
                pts.append((x, y))
            r.line(pts, 1.4, alpha=0.65)
        for (x0, y0, x1, y1) in f.get("posters", []):                            # torn posters near the door
            paper = rgb(PALETTE["paper"]) * rng.uniform(0.8, 0.95)
            torn = (noise(r.h, r.w, 30, seed + 11) - 0.5) * 0.08
            r.fill(r.box_mask(x0, y0 + torn, x1, y1, 0.01), paper, 0.95)
            r.outline_box(x0, y0, x1, y1, 1.4, 0.5)
            for k in range(4):                                                   # lines of print
                yy = y1 - 0.06 - k * (y1 - y0) / 5
                r.line([(x0 + 0.04, yy), (x1 - 0.04 - rng.uniform(0, 0.1), yy)], 1.6, alpha=0.6)
    for (x0, y0, x1, y1, kind) in f.get("painted_signs", []):                   # old painted adverts: a panel of blocky marks
        r.fill(r.box_mask(x0, y0, x1, y1, 0.01), rgb(PALETTE[kind]) * (0.85 if hero else 1.0), 0.95)
        r.outline_box(x0, y0, x1, y1, 1.8, 0.8)
        rows = max(1, int((y1 - y0) / 0.35))
        for k in range(rows):
            yy = y1 - (k + 0.5) * (y1 - y0) / rows
            xx = x0 + 0.12
            while xx < x1 - 0.3:
                gw = rng.uniform(0.12, 0.3)
                r.fill(r.box_mask(xx, yy - 0.09, xx + gw, yy + 0.09, 0.01), rgb(PALETTE["paper"]) * 0.85, 0.85)
                xx += gw + rng.uniform(0.06, 0.14)
        if hero:
            r.darken(np.clip(fbm(r.h, r.w, 6, seed + 17) - 0.45, 0, 1) * r.box_mask(x0, y0, x1, y1, 0.01), 0.8)
    r.line([(0.004 * r.wm, 0), (0.004 * r.wm, r.hm)], 2.4, alpha=0.7)          # the corners in ink
    r.line([(0.996 * r.wm, 0), (0.996 * r.wm, r.hm)], 2.4, alpha=0.7)


# ---------------------------------------------------------------- small parts: three tones of a material
def paint_swatch(img, spec, pad, hero, seed):
    x, y, w, h = spec["rect"]
    base = rgb(PALETTE[spec["kind"]])
    third = w // 3
    for k, (part, tone) in enumerate((("top", 1.15), ("side", 1.0), ("bottom", 0.55))):
        r = Region(img, (x + k * third, y, third, h), pad)
        r.col[:] = base * tone
        if part == "side":
            r.col *= (0.8 + 0.3 * np.clip(r.V, 0, 1))[..., None]
        if hero:
            kind = spec["kind"]
            r.col *= (1 + (fbm(r.h, r.w, 2, seed + k) - 0.5) * 0.25)[..., None]
            if kind in ("metal", "shutter", "trim"):
                spots = np.clip((fbm(r.h, r.w, 9, seed + 20 + k) - 0.66) / 0.05, 0, 1)
                r.fill(spots, rgb(PALETTE["rust"]), 0.6 if kind != "trim" else 0.25)
                rng = np.random.default_rng(seed + k)
                for _ in range(3):
                    a, b = rng.random(2), rng.random(2)
                    r.line([tuple(a), tuple(a + (b - 0.5) * 0.4)], 1.0, base * 1.4, 0.5, metres=False)
            if kind == "rust":
                r.col *= (1 + (noise(r.h, r.w, 12, seed + 7) - 0.5) * 0.4)[..., None]
            if kind == "wood":
                for k2 in range(5):
                    v = (k2 + 0.5) / 5
                    r.line([(0, v), (0.5, v + 0.02), (1, v - 0.01)], 1.0, alpha=0.4, metres=False)
            if kind == "paper" and part == "side":                  # a flyer's lines of print
                for k2 in range(5):
                    v = 0.82 - k2 * 0.15
                    r.line([(0.15, v), (0.85 - 0.1 * (k2 % 2), v)], 1.4, alpha=0.6, metres=False)
            if kind == "crimson" and part != "bottom":
                r.darken(np.clip(1 - r.V, 0, 1) ** 2, 0.35)
        r.commit()


def paint(atlas_json, out_png, detail="npc", seed=3):
    hero = detail == "hero"
    with open(atlas_json) as f:
        atlas = json.load(f)
    size, pad = atlas["size"], atlas["pad"]
    img = np.zeros((size, size, 3), np.float32)
    for i, (name, spec) in enumerate(atlas["tiles"].items()):
        if spec.get("swatch"):
            paint_swatch(img, spec, pad, hero, seed + 31 * i)
        else:
            r = Region(img, spec["rect"], pad, tuple(spec["size_m"]))
            paint_wall(r, spec, hero, seed + 31 * i)
            r.commit()
    write_png(out_png, img)


def write_png(path, rgb_f):
    h, w, _ = rgb_f.shape
    data = (np.clip(rgb_f, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(tag, body):
        return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 6)))
        f.write(chunk(b"IEND", b""))
