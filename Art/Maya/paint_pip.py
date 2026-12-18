"""
Paints Pip's texture atlas (Pip_Paint.png) in the manner of Library of Ruina's character art: a flat base colour, one
painted shadow shape with a slightly wobbly edge, a soft airbrush toward the bottom, and dark ink lines for folds,
creases, seams and hems. The light is painted in, from Pip's left, in front and above; Unity only adds the outline and
highlights. Called by build_pip.py with the atlas layout it writes (Pip_atlas.json).

UVs of a tube part: u runs around it with the front at 0.5 and the seam at the back (u = 0.25 is Pip's right side,
0.75 Pip's left); v runs along it from its first ring (0) to its last (1). Image rows run from the top down.
"""
import json
import math
import struct
import zlib

import numpy as np

# Library of Ruina leans muted: near-black is a dark slate, white is warm, shadows go cool.
PALETTE = {
    "cloth":   {"base": "#3a3946", "shade": "#201f28", "ink": "#060609"},
    "leather": {"base": "#34333c", "shade": "#18171d", "ink": "#060608"},
    "white":   {"base": "#efece3", "shade": "#bcb8c9", "ink": "#3d3946"},
    "gold":    {"base": "#d9b25b", "shade": "#a47934", "ink": "#5a3b14"},
    "skin":    {"base": "#f2d3b8", "shade": "#d9a68d", "ink": "#8b5a48"},
}
LIGHT = np.array([0.62, 0.5, 0.6])          # x (Pip's left), y (up), z (front)
LIGHT = LIGHT / np.linalg.norm(LIGHT)
INK = 2.4                                   # line weight, so the ink still reads at play distance


def rgb(hexstr):
    return np.array([int(hexstr[i:i + 2], 16) for i in (1, 3, 5)], dtype=np.float32) / 255.0


class Tile:
    """One part's rectangle of the atlas, painted in its own u, v."""

    def __init__(self, img, rect, pad, kind, rings):
        x, y, w, h = rect
        self.img, self.x, self.y, self.w, self.h, self.pad = img, x, y, w, h, pad
        self.pal = {k: rgb(v) for k, v in PALETTE[kind].items()}
        self.pal["light"] = self.pal["base"] + (1.0 - self.pal["base"]) * 0.16
        self.pal["core"] = self.pal["shade"] * 0.72
        self.rings = rings
        # the u, v of each pixel, with the padding mapped just outside 0-1 so edges bleed cleanly
        px = (np.arange(w) + 0.5 - pad) / (w - 2 * pad)
        py = 1.0 - (np.arange(h) + 0.5 - pad) / (h - 2 * pad)
        self.U, self.V = np.meshgrid(px, py)
        self.col = np.ones((h, w, 3), np.float32) * self.pal["base"]

    def v_at(self, y):
        """The v of a world height on this part (its rings run bottom to top, or top to bottom for the cape)."""
        r = sorted(self.rings)
        ys, vs = [a for a, _ in r], [b for _, b in r]
        return float(np.interp(y, ys, vs))

    # ------------------------------------------------------------ paint
    def fill(self, mask, colour, amount=1.0):
        m = np.clip(mask, 0, 1)[..., None] * amount
        self.col = self.col * (1 - m) + colour * m

    def shade_tube(self, offset=0.0, wobble=0.035, soft=0.025):
        """The painted shadow on a round part lit from Pip's left: one shape, a hand-drawn edge."""
        a = 2 * math.pi * (self.U + 0.5)
        lam = np.sin(a) * LIGHT[0] + np.cos(a) * LIGHT[2]
        edge = -0.12 + offset + wobble * np.sin(self.V * 17.0 + self.U * 5.0) + 0.5 * wobble * np.sin(self.V * 41.0)
        self.fill(np.clip((edge - lam) / soft, 0, 1), self.pal["shade"])

    def shade_ball(self, offset=0.0):
        lat = (self.V - 0.5) * math.pi
        a = 2 * math.pi * (self.U + 0.5)
        lam = np.sin(a) * np.cos(lat) * LIGHT[0] + np.sin(lat) * LIGHT[1] + np.cos(a) * np.cos(lat) * LIGHT[2]
        edge = -0.05 + offset + 0.03 * np.sin(self.U * 23.0 + self.V * 7.0)
        self.fill(np.clip((edge - lam) / 0.03, 0, 1), self.pal["shade"])

    def _lam_tube(self):
        a = 2 * math.pi * (self.U + 0.5)
        return np.sin(a) * LIGHT[0] + np.cos(a) * LIGHT[2]

    def light_tube(self, offset=0.0, amount=0.7):
        """Hero detail: a second, lighter painted shape where the light hits square on."""
        edge = 0.62 + offset + 0.04 * np.sin(self.V * 13.0 + self.U * 4.0)
        self.fill(np.clip((self._lam_tube() - edge) / 0.025, 0, 1), self.pal["light"], amount)

    def core_tube(self, offset=0.0, amount=0.75):
        """Hero detail: the darkest core of the shadow, a narrower shape inside it."""
        edge = -0.5 + offset + 0.035 * np.sin(self.V * 19.0 + self.U * 6.0)
        self.fill(np.clip((edge - self._lam_tube()) / 0.025, 0, 1), self.pal["core"], amount)

    def grain(self, strength=0.045, fu=70, fv=7, seed=1):
        """Hero detail: faint long brush marks running down the cloth."""
        g = np.random.default_rng(seed).random((fv + 2, fu + 1))
        x = (self.U % 1.0) * fu
        y = np.clip(self.V, 0, 1) * fv
        x0, y0 = np.minimum(x.astype(int), fu - 1), np.minimum(y.astype(int), fv)
        fx, fy = x - x0, y - y0
        x1 = (x0 + 1) % fu
        n = (g[y0, x0] * (1 - fx) + g[y0, x1] * fx) * (1 - fy) + (g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x1] * fx) * fy
        self.col *= (1.0 + (n - 0.5) * 2.0 * strength)[..., None]

    def dashes(self, pts, w=0.7, dash=0.018, gap=0.012, colour=None, alpha=0.55):
        """Hero detail: a stitched seam, short dashes along a (u, v) line."""
        pts = np.asarray(pts, np.float64)
        seg = np.hypot(np.diff(pts[:, 0]) * self.w / self.h, np.diff(pts[:, 1]))
        d = np.concatenate([[0], np.cumsum(seg)])
        t = 0.0
        while t < d[-1]:
            t1 = min(t + dash, d[-1])
            a = (np.interp(t, d, pts[:, 0]), np.interp(t, d, pts[:, 1]))
            b = (np.interp(t1, d, pts[:, 0]), np.interp(t1, d, pts[:, 1]))
            self.stroke([a, b], w, w, colour, alpha)
            t = t1 + gap

    def airbrush(self, low=0.16, high=0.0):
        """Soft darkening toward the bottom of the part, the way a painter knocks back the lower half."""
        t = np.clip(1.0 - self.V, 0, 1)
        self.col *= (1.0 - low * t ** 1.6 - high * (1 - t))[..., None]

    def band(self, v0, v1, colour, edge_wobble=0.0, soft=0.004, amount=1.0):
        lo = v0 + edge_wobble * np.sin(self.U * 37.0)
        m = np.clip((self.V - lo) / soft, 0, 1) * np.clip((v1 - self.V) / soft, 0, 1)
        self.fill(m, colour, amount)

    def stroke(self, pts, w0, w1, colour=None, alpha=1.0):
        """An ink line through (u, v) points, tapering from w0 to w1 pixels; it wraps around the seam."""
        colour = self.pal["ink"] if colour is None else colour
        pts = np.asarray(pts, np.float64)
        # resample along the polyline, dense enough to stamp
        seg = np.hypot(np.diff(pts[:, 0]) * self.w, np.diff(pts[:, 1]) * self.h)
        n = max(2, int(seg.sum() / 0.7))
        d = np.concatenate([[0], np.cumsum(seg)]) / max(seg.sum(), 1e-6)
        t = np.linspace(0, 1, n)
        us, vs = np.interp(t, d, pts[:, 0]), np.interp(t, d, pts[:, 1])
        ws = (w0 + (w1 - w0) * t) / 2 * INK
        cover = np.zeros((self.h, self.w), np.float32)
        sx, sy = self.w - 2 * self.pad, self.h - 2 * self.pad
        for u, v, r in zip(us, vs, ws):
            for du in (-1.0, 0.0, 1.0):
                cx = (u + du) * sx + self.pad
                cy = (1.0 - v) * sy + self.pad
                x0, x1 = int(max(0, cx - r - 2)), int(min(self.w, cx + r + 2))
                y0, y1 = int(max(0, cy - r - 2)), int(min(self.h, cy + r + 2))
                if x0 >= x1 or y0 >= y1:
                    continue
                gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
                a = np.clip(r + 0.5 - np.hypot(gx - cx, gy - cy), 0, 1)
                cover[y0:y1, x0:x1] = np.maximum(cover[y0:y1, x0:x1], a)
        self.fill(cover * alpha, colour)

    def ring_line(self, v, w=1.6, alpha=1.0, wobble=0.0):
        us = np.linspace(0, 1, 64)
        self.stroke([(u, v + wobble * math.sin(u * 19)) for u in us], w, w, alpha=alpha)

    def commit(self):
        self.img[self.y:self.y + self.h, self.x:self.x + self.w] = self.col


# ------------------------------------------------------------ parts
def paint_leg(t, H, left, hero=False):
    knee = t.v_at(H["knee"])
    t.shade_tube()
    if hero:
        t.core_tube()
        t.light_tube()
        t.grain(seed=11 if left else 12)
    t.airbrush(0.18)
    t.band(0.86, 1.2, t.pal["shade"], 0.01)                       # the crotch and the jacket's shadow at the top
    outer = 0.75 if left else 0.25
    t.stroke([(outer, 0.03), (outer + 0.01, 0.5), (outer, 0.97)], 1.0, 1.0, alpha=0.55)   # the side seam
    # creases at the front of the knee, and the bunching behind it
    for dv, du in ((0.02, 0.07), (-0.025, 0.05)):
        t.stroke([(0.5 - du, knee + dv + 0.012), (0.5, knee + dv - 0.004), (0.5 + du, knee + dv + 0.014)], 1.0, 2.2)
    for du in (-0.04, 0.0, 0.04):
        t.stroke([(0.0 + du, knee + 0.04), (0.01 + du, knee - 0.03)], 2.0, 0.6)
    # the break of the trouser over the shoe
    t.stroke([(0.38, 0.12), (0.45, 0.07), (0.5, 0.1)], 0.6, 2.0)
    t.stroke([(0.56, 0.06), (0.62, 0.11)], 1.8, 0.6)
    t.ring_line(0.015, 2.0)
    if hero:
        outer = 0.75 if left else 0.25
        t.dashes([(outer + 0.025, 0.05), (outer + 0.035, 0.5), (outer + 0.025, 0.95)])
        t.stroke([(0.5, 0.97), (0.5, 0.6)], 0.8, 0.3, alpha=0.5)             # the pressed crease down the front
        t.dashes([(0.0, 0.035), (1.0, 0.035)], alpha=0.4)                    # the hem stitching


def paint_body(t, H, hero=False):
    hem, belt, cape = t.v_at(H["jacket_hem"]), t.v_at(H["belt"]), t.v_at(H["cape_hem"])
    t.shade_tube()
    if hero:
        t.core_tube()
        t.light_tube()
        t.grain(seed=21)
    t.airbrush(0.12)
    t.band(-0.2, hem, t.pal["shade"], 0.006)                        # trousers sit in the jacket's shadow
    t.band(cape - 0.07, cape + 0.6, t.pal["shade"], 0.012)          # the cape casts a hard painted shadow
    t.ring_line(hem, 2.0, wobble=0.004)
    t.stroke([(0.5, hem), (0.5, belt - 0.02)], 1.6, 1.6)            # the front opening below the belt
    t.stroke([(0.5, belt + 0.03), (0.502, cape + 0.15)], 1.6, 1.2)  # and above it, to the collar
    for side in (-1, 1):                                            # the belt pulls the cloth into folds
        t.stroke([(0.5 + side * 0.09, belt + 0.03), (0.5 + side * 0.16, belt + 0.12)], 2.0, 0.6)
        t.stroke([(0.5 + side * 0.13, belt + 0.02), (0.5 + side * 0.21, belt + 0.09)], 1.6, 0.5)
        t.stroke([(0.5 + side * 0.06, hem + 0.01), (0.5 + side * 0.1, belt - 0.04)], 0.5, 1.6)
    for u in (0.25, 0.75):                                          # side seams and the folds under the arms
        t.stroke([(u, hem), (u, cape)], 1.0, 1.0, alpha=0.6)
        t.stroke([(u - 0.03, cape - 0.02), (u + 0.01, cape - 0.12)], 1.8, 0.5)
    if hero:
        gold = rgb(PALETTE["gold"]["base"])
        t.stroke([(0.512, hem), (0.512, belt - 0.02)], 0.9, 0.9, gold, 0.9)        # gold piping beside the opening
        t.stroke([(0.514, belt + 0.03), (0.514, cape + 0.15)], 0.9, 0.9, gold, 0.9)
        for side in (-1, 1):                                                    # slanted hip pockets with a flap
            u0 = 0.5 + side * 0.11
            t.stroke([(u0, belt - 0.05), (u0 + side * 0.08, belt - 0.11)], 1.6, 1.6)
            t.stroke([(u0, belt - 0.05), (u0 + side * 0.01, belt - 0.075), (u0 + side * 0.085, belt - 0.13)], 0.6, 0.6, alpha=0.6)
            t.dashes([(u0 + side * 0.005, belt - 0.035), (u0 + side * 0.085, belt - 0.095)], alpha=0.45)
        t.stroke([(0.0, hem), (0.0, hem + (belt - hem) * 0.7)], 1.4, 0.6)      # the back vent
        t.stroke([(1.0, hem), (1.0, hem + (belt - hem) * 0.7)], 1.4, 0.6)
        t.dashes([(0.0, hem + 0.025), (1.0, hem + 0.025)], alpha=0.4)           # hem stitching
        for u in (0.25, 0.75):
            t.dashes([(u + 0.02, hem + 0.04), (u + 0.02, cape - 0.02)], alpha=0.35)


def paint_arm(t, H, left, fore, hero=False):
    inner = 0.25 if left else 0.75                 # the side facing the body
    outer = 0.75 if left else 0.25
    t.shade_tube(offset=0.05)
    if hero:
        t.core_tube(offset=0.05)
        t.light_tube()
        t.grain(seed=31 + 2 * left + fore)
    t.airbrush(0.14)
    if fore:
        e = 0.95
        t.ring_line(0.07, 1.8)                                     # the cuff
        t.band(-0.2, 0.07, t.pal["shade"], 0.0, amount=0.6)
        for dv in (0.0, 0.05):
            t.stroke([(inner - 0.08, e - dv), (inner, e - dv - 0.04), (inner + 0.08, e - dv - 0.01)], 0.8, 2.0)
        t.stroke([(inner + 0.12, 0.45), (inner + 0.05, 0.3)], 1.8, 0.5)
        if hero:
            gold = rgb(PALETTE["gold"]["base"])
            t.stroke([(0.0, 0.11), (1.0, 0.11)], 0.9, 0.9, gold, 0.9)          # gold piping above the cuff
            for dv in (0.035, 0.075):                                            # two cuff buttons on the outside
                t.stroke([(outer - 0.004, dv), (outer + 0.004, dv)], 3.2, 3.2, gold, 1.0)
            t.dashes([(inner, 0.13), (inner + 0.01, 0.9)], alpha=0.35)          # the inner seam
    else:
        cape = t.v_at(H["cape_hem"])
        t.band(cape - 0.05, 1.3, t.pal["shade"], 0.015)            # under the cape
        for dv in (0.03, 0.08):
            t.stroke([(inner - 0.07, dv + 0.03), (inner, dv), (inner + 0.07, dv + 0.025)], 0.8, 2.0)
        t.stroke([(inner + 0.02, 0.35), (inner - 0.04, 0.18)], 1.6, 0.5)
        if hero:
            t.dashes([(inner, 0.05), (inner + 0.01, cape - 0.05)], alpha=0.35)


def paint_cape(t, H, hero=False):
    shoulder, slit = t.v_at(H["cape_shoulder"]), H["slit"]
    s0, s1 = (slit[0] + 180) / 360, (slit[1] + 180) / 360
    t.shade_tube(offset=0.08)
    if hero:
        t.core_tube(offset=0.08, amount=0.6)
        t.light_tube(offset=-0.05, amount=0.9)
    # painted folds: soft valleys between the swings of the skirt, fading out toward the shoulders
    folds = [0.06, 0.13, 0.21, 0.29, 0.36, 0.43, 0.56, 0.63, 0.7, 0.78, 0.86, 0.94]
    fade = np.clip((shoulder - t.V) / max(shoulder, 1e-3), 0, 1) ** 0.8
    valley = np.zeros_like(t.U)
    for k, u in enumerate(folds):
        d = np.abs(((t.U - u + 0.5) % 1.0) - 0.5)
        valley = np.maximum(valley, np.clip(1 - d / 0.022, 0, 1) * (0.6 + 0.4 * (k % 2)))
    t.fill(np.clip(valley * fade * 1.6, 0, 1), t.pal["shade"], 1.0)
    if hero:                                                         # light catches the ridges between the folds
        ridge = np.zeros_like(t.U)
        mids = [(a + b) / 2 for a, b in zip(folds, folds[1:])]
        for u in mids:
            d = np.abs(((t.U - u + 0.5) % 1.0) - 0.5)
            ridge = np.maximum(ridge, np.clip(1 - d / 0.012, 0, 1))
        t.fill(np.clip(ridge * fade * 1.3, 0, 1), t.pal["light"], 0.8)
        t.grain(0.03, seed=41)
    t.airbrush(0.1)
    rng = np.random.default_rng(7)
    for k, u in enumerate(folds):                                    # the fold lines, thick at the hem
        top = shoulder * (0.45 + 0.4 * rng.random())
        bend = (rng.random() - 0.5) * 0.02
        t.stroke([(u, 0.0), (u + bend, top * 0.5), (u + bend * 0.4, top)], 2.6, 0.4)
        if k % 3 == 1:
            t.stroke([(u + 0.025, 0.0), (u + 0.02, top * 0.35)], 1.6, 0.3)
    for u in (s0, s1):                                               # the edges of the parting under the brooch
        t.stroke([(u, 0.0), (u, shoulder)], 2.2, 1.2)
    t.ring_line(shoulder + 0.02, 1.0, alpha=0.35, wobble=0.005)      # where the yoke turns over the shoulder
    t.ring_line(0.012, 2.4)
    if hero:
        gold = rgb(PALETTE["gold"]["base"])
        t.stroke([(u, 0.07 + 0.004 * math.sin(u * 40)) for u in np.linspace(0, 1, 96)], 1.0, 1.0, gold, 0.95)   # a gold line inside the hem
        t.dashes([(0.0, 0.1), (1.0, 0.1)], alpha=0.3)
        for u in (s0, s1):
            t.dashes([(u + (0.012 if u == s1 else -0.012), 0.02), (u + (0.012 if u == s1 else -0.012), shoulder)], alpha=0.35)


def paint_skull(t, H, hero=False):
    t.shade_ball(offset=-0.18)
    if hero:                                                         # a lit plane on the cheek toward the light
        lat = (t.V - 0.5) * math.pi
        a = 2 * math.pi * (t.U + 0.5)
        lam = np.sin(a) * np.cos(lat) * LIGHT[0] + np.sin(lat) * LIGHT[1] + np.cos(a) * np.cos(lat) * LIGHT[2]
        t.fill(np.clip((lam - 0.7) / 0.03, 0, 1), t.pal["light"], 0.6)
    # a thin shadow the blindfold casts just below itself
    eye = t.v_at(H["head"] - 1.0 * H["head_k"])
    t.band(eye - 0.03, eye + 0.02, t.pal["shade"], 0.004, soft=0.005, amount=0.8)


def paint_neck(t):
    t.shade_tube(offset=0.1)
    t.band(0.35, 1.2, t.pal["shade"], 0.03)                         # under the chin


def paint_gold(t, edges=True):
    t.airbrush(0.25)
    t.band(0.62, 1.2, t.pal["base"] * 1.12, 0.0, amount=0.6)
    t.col = np.clip(t.col, 0, 1)
    if edges:
        t.ring_line(0.04, 1.2, alpha=0.8)
        t.ring_line(0.96, 1.2, alpha=0.8)


def paint_white_ring(t, hero=False):
    t.shade_tube(offset=0.05)
    if hero:
        t.light_tube(amount=0.9)
    t.airbrush(0.12)
    t.ring_line(0.94, 1.6)
    if hero:
        t.dashes([(0.0, 0.2), (1.0, 0.2)], alpha=0.3)


def paint_small(t, name, hero):
    """Hands (gloves), thumbs, shoes, the belt and the blindfold band."""
    t.shade_tube(offset=0.05)
    if hero:
        t.core_tube(offset=0.05)
        t.light_tube(amount=0.9 if name.startswith("Shoe") else 0.6)
    t.airbrush(0.2)
    if name in ("Belt", "Blindfold"):
        t.ring_line(0.06, 1.0, alpha=0.7)
        t.ring_line(0.94, 1.0, alpha=0.7)
    if not hero:
        return
    if name == "Belt":
        t.dashes([(0.0, 0.22), (1.0, 0.22)], alpha=0.5)
        t.dashes([(0.0, 0.78), (1.0, 0.78)], alpha=0.5)
    elif name == "Blindfold":                                        # the cloth pulls into folds at the knot
        for u in (0.02, 0.06, 0.94, 0.98):
            t.stroke([(u, 0.2), (u + 0.02, 0.8)], 0.8, 0.4, alpha=0.6)
    elif name.startswith("Shoe"):
        t.stroke([(0.38, 0.62), (0.5, 0.7), (0.62, 0.62)], 1.2, 1.2)  # the toe cap
        t.stroke([(0.5, 0.75), (0.5, 0.97)], 1.0, 1.0, alpha=0.7)     # the laces
        for dv in (0.8, 0.88):
            t.stroke([(0.47, dv), (0.53, dv + 0.02)], 0.9, 0.9, alpha=0.8)
        t.dashes([(0.0, 0.1), (1.0, 0.1)], alpha=0.45)
    elif name.startswith("Hand"):                                    # glove seams on the back of the hand
        for du in (-0.06, 0.0, 0.06):
            t.stroke([(0.5 + du, 0.15), (0.5 + du * 0.6, 0.5)], 0.7, 0.3, alpha=0.6)


def paint(atlas_json, out_png, detail="npc"):
    """detail "npc" is the base painting; "hero" adds a lit tone, core shadows, brush grain, stitching, piping and
    pockets for the important characters."""
    hero = detail == "hero"
    with open(atlas_json) as f:
        atlas = json.load(f)
    size, pad, H = atlas["size"], atlas["pad"], atlas["heights"]
    img = np.zeros((size, size, 3), np.float32)
    for name, spec in atlas["tiles"].items():
        t = Tile(img, spec["rect"], pad, spec["kind"], spec["rings"])
        kind = spec["kind"]
        if name.startswith("Leg"):
            paint_leg(t, H, name.endswith("L"), hero)
        elif name == "Body":
            paint_body(t, H, hero)
        elif name.startswith(("Upper", "Fore")):
            paint_arm(t, H, name.endswith("L"), name.startswith("Fore"), hero)
        elif name == "Cape":
            paint_cape(t, H, hero)
        elif name == "Skull":
            paint_skull(t, H, hero)
        elif name == "Neck":
            paint_neck(t)
        elif name == "Collar":
            paint_white_ring(t, hero)
        elif kind == "gold":
            paint_gold(t, edges=name in ("CollarGold", "HemGold", "BlindGold", "BlindGold1", "SoleL", "SoleR"))
        else:
            paint_small(t, name, hero)
        t.commit()
    write_png(out_png, np.clip(img, 0, 1))


def write_png(path, rgb_f):
    h, w, _ = rgb_f.shape
    data = (rgb_f * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(tag, body):
        return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 6)))
        f.write(chunk(b"IEND", b""))
