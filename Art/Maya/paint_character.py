"""
Paints a character's texture atlas (<Name>_Paint.png) in the manner of Library of Ruina's character art: a flat base
colour, one painted shadow shape with a slightly wobbly edge, a soft airbrush toward the bottom, and dark ink lines for
folds, creases, seams and hems. The light is painted in, from the character's left, in front and above; Unity only adds
the outline and highlights. Called by build_character.py with the atlas layout it writes (<Name>_atlas.json), whose
"style" says which costume to paint.

UVs of a tube part: u runs around it with the front at 0.5 and the seam at the back (u = 0.25 is the character's right
side, 0.75 the left); v runs along it from its first ring (0) to its last (1). Image rows run from the top down.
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
    # The Thumb: crimson wool, gunmetal buttons and buckle (gold belongs to the Index), dark cropped hair.
    "coat":    {"base": "#7c2a2d", "shade": "#4b181b", "ink": "#1c0708"},   # crimson unless the spec says otherwise
    "metal":   {"base": "#8a8884", "shade": "#55534f", "ink": "#211f1d"},
    "hair":    {"base": "#2b2420", "shade": "#18130f", "ink": "#060403"},
}
# The Proxy's three-piece suit: a true black jacket and trousers, a charcoal waistcoat, a white shirt and black tie.
PROXY = {
    "cloth":   {"base": "#2a2a31", "shade": "#15151a", "ink": "#040406"},
    "vest":    {"base": "#4a4a55", "shade": "#2b2b33", "ink": "#08080b"},
}
CIVIL_SUITS = ("thumb", "civilian", "baker")   # outside the Index: no gold anywhere
LIGHT = np.array([0.62, 0.5, 0.6])          # x (Pip's left), y (up), z (front)
LIGHT = LIGHT / np.linalg.norm(LIGHT)
INK = 2.4                                   # line weight, so the ink still reads at play distance


def rgb(hexstr):
    return np.array([int(hexstr[i:i + 2], 16) for i in (1, 3, 5)], dtype=np.float32) / 255.0


class Tile:
    """One part's rectangle of the atlas, painted in its own u, v."""

    def __init__(self, img, rect, pad, kind, rings, palette=PALETTE):
        x, y, w, h = rect
        self.img, self.x, self.y, self.w, self.h, self.pad = img, x, y, w, h, pad
        self.palette = palette
        self.pal = {k: rgb(v) for k, v in palette[kind].items()}
        self.pal["light"] = self.pal["base"] + (1.0 - self.pal["base"]) * 0.16
        self.pal["core"] = self.pal["shade"] * 0.72
        self.rings = rings
        # the u, v of each pixel, with the padding mapped just outside 0-1 so edges bleed cleanly
        px = (np.arange(w) + 0.5 - pad) / (w - 2 * pad)
        py = 1.0 - (np.arange(h) + 0.5 - pad) / (h - 2 * pad)
        self.U, self.V = np.meshgrid(px, py)
        self.col = np.ones((h, w, 3), np.float32) * self.pal["base"]

    def y_of(self, v):
        """The world height of each v on this part: the inverse of v_at."""
        r = sorted(self.rings, key=lambda yv: yv[1])
        return np.interp(v, [b for _, b in r], [a for a, _ in r])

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


def paint_body(t, H, hero=False, gold_trim=True):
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
    if hero and gold_trim:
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


def paint_open_front(t, H, shirt=None):
    """A coat that stands open above the belt on the shirt (the Thumb's black mandarin collar), buttoned in gunmetal."""
    belt = t.v_at(H["belt"])
    Y = t.y_of(t.V)
    du = np.abs(t.U - 0.5)
    half = 0.025 + 0.045 * np.clip((t.V - belt) / max(1.0 - belt, 1e-3), 0, 1)   # wider toward the collar
    shirt_mask = np.clip((half - du) / 0.004, 0, 1) * np.clip((t.V - belt - 0.02) / 0.004, 0, 1)
    t.fill(shirt_mask, rgb(shirt) if shirt else rgb(PALETTE["cloth"]["shade"]))
    for side in (-1, 1):                                             # the coat's edges, folded back a little
        t.stroke([(0.5 + side * (0.025 + 0.045 * k), belt + 0.02 + (1.0 - belt) * k) for k in np.linspace(0, 1, 12)], 1.8, 2.4)
    metal = rgb(PALETTE["metal"]["base"])
    for y in H["buttons"]:
        v = t.v_at(y)
        t.stroke([(0.497, v), (0.503, v)], 3.0, 3.0, metal, 1.0)


def paint_proxy_body(t, H, hero=False):
    """The Proxy's three-piece suit: the jacket opens in a deep V over the waistcoat, which opens on the shirt and tie.
    The long cape hangs over the sides and back, so only the front is in the light."""
    h = H["h"]
    hem = t.v_at(H["jacket_hem"])
    Y = t.y_of(t.V)
    du = np.abs(t.U - 0.5)

    def vee(top_y, bottom_y, half):                     # a V opening, from half-width `half` at the top to a point
        return np.clip((Y - bottom_y) / (top_y - bottom_y), 0, 1) * half

    t.shade_tube()
    if hero:
        t.core_tube()
        t.light_tube()
        t.grain(seed=21)
    t.airbrush(0.12)
    lit = 1.0 - 0.4 * np.clip((-0.12 - t._lam_tube()) / 0.025, 0, 1)   # the same painted shadow, on what shows in the V
    vest, white, black = rgb(PROXY["vest"]["base"]), rgb(PALETTE["white"]["base"]), rgb(PROXY["cloth"]["shade"]) * 0.8
    jacket_v = vee(1.45 * h, 1.10 * h, 0.105)
    vest_v = vee(1.45 * h, 1.33 * h, 0.06)
    open_jacket = (du < jacket_v) & (Y < 1.46 * h)
    t.fill(open_jacket, vest * lit[..., None])
    shirt = (du < vest_v) & (Y < 1.46 * h)
    t.fill(shirt, white * (0.75 + 0.25 * lit)[..., None])
    tie = (du < 0.011 + 0.006 * np.clip((Y - 1.4 * h) / (0.04 * h), 0, 1)) & (Y > 1.33 * h) & (Y < 1.46 * h)
    t.fill(tie, black)
    lapel = (du >= jacket_v) & (du < jacket_v + 0.032) & (Y > 1.2 * h) & (Y < 1.46 * h)
    t.fill(lapel, t.pal["base"] * 1.35, 0.85)         # the silk facing of the lapels, a touch lighter
    # the cape's shadow over the sides and back; only the front stays in the light
    edge = 0.115 + 0.01 * np.sin(t.V * 23.0)
    t.fill(np.clip((du - edge) / 0.02, 0, 1), t.pal["shade"], 0.9)
    # ink: the lapel edges and notches, the waistcoat's and shirt's V, the jacket's hem and closing below the V
    for side in (-1, 1):
        top, mid, bot = t.v_at(1.45 * h), t.v_at(1.2 * h), t.v_at(1.10 * h)
        t.stroke([(0.5 + side * 0.105, top), (0.5, bot)], 1.6, 1.2)
        t.stroke([(0.5 + side * 0.137, top), (0.5 + side * 0.137 - side * 0.032 * 0.9, t.v_at(1.25 * h)), (0.5 + side * 0.03, mid)], 1.2, 0.8)
        t.stroke([(0.5 + side * 0.06, top), (0.5, t.v_at(1.33 * h))], 1.2, 1.0)
        t.stroke([(0.5 + side * 0.13, t.v_at(1.37 * h)), (0.5 + side * 0.105 * 0.78, t.v_at(1.37 * h) - 0.01)], 1.2, 0.8)   # the notch
    t.stroke([(0.5, t.v_at(1.10 * h)), (0.5, hem)], 1.6, 1.6)
    t.ring_line(hem, 2.0, wobble=0.004)
    t.stroke([(0.489, t.v_at(1.4 * h)), (0.511, t.v_at(1.4 * h))], 1.0, 1.0)  # the tie's knot
    if hero:
        for side in (-1, 1):                                          # straight pocket flaps at the hips
            u0 = 0.5 + side * 0.09
            y = t.v_at(0.93 * h)
            t.stroke([(u0, y), (u0 + side * 0.085, y)], 1.6, 1.6)
            t.stroke([(u0, y), (u0 + side * 0.004, y - 0.035), (u0 + side * 0.081, y - 0.035), (u0 + side * 0.085, y)], 0.6, 0.6, alpha=0.6)
        y = t.v_at(1.31 * h)                                          # the breast pocket on the left
        t.stroke([(0.64, y), (0.7, y + 0.006)], 1.4, 1.4)
        t.dashes([(0.5 + 0.12, t.v_at(1.45 * h)), (0.5 + 0.03, t.v_at(1.2 * h))], alpha=0.35)   # lapel stitching
        t.dashes([(0.5 - 0.12, t.v_at(1.45 * h)), (0.5 - 0.03, t.v_at(1.2 * h))], alpha=0.35)
        t.dashes([(0.0, hem + 0.025), (1.0, hem + 0.025)], alpha=0.4)


def paint_apron_bib(t, H, hero=False):
    """Hwan's apron above the waistband: a bib up the chest, its straps over the shoulders and crossed down the back,
    in the apron's off-white with the same painted shadow, and a dusting of flour."""
    ap = {k: rgb(v) for k, v in t.palette["coat"].items()}
    belt = t.v_at(H["belt"])
    top = t.v_at(1.3 * H["h"])
    lam = t._lam_tube()
    lit = 1.0 - 0.32 * np.clip((-0.12 - lam) / 0.025, 0, 1)
    k = np.clip((t.V - belt) / max(top - belt, 1e-3), 0, 1)
    half = 0.105 - 0.025 * k                                         # narrower toward the top
    du = np.abs(t.U - 0.5)
    bib = np.clip((half - du) / 0.003, 0, 1) * np.clip((t.V - belt + 0.01) / 0.003, 0, 1) * np.clip((top - t.V) / 0.003, 0, 1)
    straps = np.zeros_like(t.U)
    for side in (-1, 1):
        u_front = 0.5 + side * 0.07                                  # from the bib's top corners up over the shoulder
        straps = np.maximum(straps, np.clip((0.016 - np.abs(t.U - u_front)) / 0.003, 0, 1) * np.clip((t.V - top + 0.01) / 0.003, 0, 1))
        # down the back, crossing to the other side at the waist
        u_back = (0.0 + side * 0.08) % 1.0
        path = u_back - side * 0.16 * (1.0 - np.clip((t.V - belt) / max(1.0 - belt, 1e-3), 0, 1))
        d = np.abs(((t.U - path + 0.5) % 1.0) - 0.5)
        straps = np.maximum(straps, np.clip((0.016 - d) / 0.003, 0, 1) * np.clip((t.V - belt) / 0.003, 0, 1))
    cover = np.maximum(bib, straps)
    t.fill(cover, ap["base"] * lit[..., None] + ap["shade"] * (1 - lit[..., None]))
    ink = ap["ink"]
    for side in (-1, 1):                                             # the bib's edges and the straps' stitching
        t.stroke([(0.5 + side * (0.105 - 0.025 * q), belt + (top - belt) * q) for q in np.linspace(0, 1, 10)], 1.6, 1.6, ink, 0.9)
    t.stroke([(0.5 - 0.08, top), (0.5 + 0.08, top)], 1.6, 1.6, ink, 0.9)
    t.stroke([(0.45, belt + 0.05), (0.55, belt + 0.05)], 1.0, 1.0, ink, 0.5)    # a pocket across the bib
    t.stroke([(0.45, belt + 0.05), (0.45, belt + 0.12)], 1.0, 1.0, ink, 0.5)
    t.stroke([(0.55, belt + 0.05), (0.55, belt + 0.12)], 1.0, 1.0, ink, 0.5)
    if hero:                                                         # flour, wiped across the bib
        rng = np.random.default_rng(5)
        for _ in range(5):
            cu, cv = 0.5 + (rng.random() - 0.5) * 0.15, belt + (top - belt) * rng.random()
            dab = np.clip(1 - ((t.U - cu) / 0.03) ** 2 - ((t.V - cv) / 0.02) ** 2, 0, 1) * bib
            t.fill(dab, np.array([1.0, 0.99, 0.96]), 0.55)


def paint_bare_fore(t, H, left, hero=False):
    """A bare forearm under a shirt sleeve rolled to the elbow, flour dusted at the wrist."""
    inner = 0.25 if left else 0.75
    t.shade_tube(offset=0.05)
    if hero:
        t.core_tube(offset=0.05)
        t.light_tube()
        t.grain(0.03, seed=33 + left)
    t.airbrush(0.1)
    shirt = {k: rgb(v) for k, v in t.palette["shirt"].items()}
    t.band(0.84, 1.3, shirt["base"], 0.006)                         # the rolled cuff
    t.band(0.84, 0.88, shirt["shade"], 0.004)
    t.ring_line(0.84, 1.8, wobble=0.004)
    t.ring_line(0.92, 1.0, alpha=0.6, wobble=0.004)
    t.stroke([(inner - 0.05, 0.5), (inner + 0.02, 0.62)], 1.2, 0.4, alpha=0.5)   # a tendon line along the inside
    if hero:
        t.band(-0.2, 0.12, np.array([1.0, 0.99, 0.96]), 0.02, amount=0.35)   # flour at the wrist


def paint_arm(t, H, left, fore, hero=False, style=None):
    inner = 0.25 if left else 0.75                 # the side facing the body
    outer = 0.75 if left else 0.25
    t.shade_tube(offset=0.05)
    if hero:
        t.core_tube(offset=0.05)
        t.light_tube()
        t.grain(seed=31 + 2 * left + fore)
    t.airbrush(0.14)
    style = style or {}
    proxy = style.get("suit") == "proxy"
    if style.get("cape") == "long":
        t.band(-0.2, 1.3, t.pal["shade"], 0.0, amount=0.45)          # the long cape hangs over the whole arm
    if fore:
        e = 0.95
        t.ring_line(0.07, 1.8)                                     # the cuff
        t.band(-0.2, 0.07, t.pal["shade"], 0.0, amount=0.6)
        for dv in (0.0, 0.05):
            t.stroke([(inner - 0.08, e - dv), (inner, e - dv - 0.04), (inner + 0.08, e - dv - 0.01)], 0.8, 2.0)
        t.stroke([(inner + 0.12, 0.45), (inner + 0.05, 0.3)], 1.8, 0.5)
        if proxy:
            t.band(0.0, 0.045, rgb(PALETTE["white"]["base"]) * 0.85, 0.0)   # the shirt cuff showing past the sleeve
            t.ring_line(0.045, 1.0, alpha=0.7)
        if hero and not proxy and style.get("suit") not in CIVIL_SUITS:
            gold = rgb(PALETTE["gold"]["base"])
            t.stroke([(0.0, 0.11), (1.0, 0.11)], 0.9, 0.9, gold, 0.9)          # gold piping above the cuff
            for dv in (0.035, 0.075):                                            # two cuff buttons on the outside
                t.stroke([(outer - 0.004, dv), (outer + 0.004, dv)], 3.2, 3.2, gold, 1.0)
            t.dashes([(inner, 0.13), (inner + 0.01, 0.9)], alpha=0.35)          # the inner seam
    else:
        cape = t.v_at(H["cape_hem"])
        if style.get("cape") != "long":
            t.band(cape - 0.05, 1.3, t.pal["shade"], 0.015)        # under the cape
        for dv in (0.03, 0.08):
            t.stroke([(inner - 0.07, dv + 0.03), (inner, dv), (inner + 0.07, dv + 0.025)], 0.8, 2.0)
        t.stroke([(inner + 0.02, 0.35), (inner - 0.04, 0.18)], 1.6, 0.5)
        if hero:
            t.dashes([(inner, 0.05), (inner + 0.01, min(cape, 1.0) - 0.05)], alpha=0.35)


def paint_cape(t, H, hero=False, style=None):
    shoulder, slit = t.v_at(H["cape_shoulder"]), H.get("slit_edges", H["slit"])
    s0, s1 = ((slit[0] + 180) / 360) % 1.0, ((slit[1] + 180) / 360) % 1.0   # a parting across the back wraps round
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
    style = style or {}
    open_to = t.v_at(H["open_below"]) if "open_below" in H else shoulder
    if style.get("suit") == "proxy":                                 # gold trim down the open front
        gold = rgb(PALETTE["gold"]["base"])
        for u, d in ((s0, -1), (s1, 1)):
            t.stroke([(u + d * 0.012, 0.0), (u + d * 0.012, open_to)], 2.4, 2.4, gold, 1.0)
    for u in (s0, s1):                                               # the edges of the parting
        t.stroke([(u, 0.0), (u, open_to)], 2.2, 1.2)
    t.ring_line(shoulder + 0.02, 1.0, alpha=0.35, wobble=0.005)      # where the yoke turns over the shoulder
    t.ring_line(0.012, 2.4)
    if hero and style.get("suit") not in CIVIL_SUITS:
        gold = rgb(PALETTE["gold"]["base"])
        t.stroke([(u, 0.07 + 0.004 * math.sin(u * 40)) for u in np.linspace(0, 1, 96)], 1.0, 1.0, gold, 0.95)   # a gold line inside the hem
        t.dashes([(0.0, 0.1), (1.0, 0.1)], alpha=0.3)
        for u in (s0, s1):
            t.dashes([(u + (0.024 if u == s1 else -0.024), 0.02), (u + (0.024 if u == s1 else -0.024), open_to)], alpha=0.35)


def paint_lining(t, H, hero=False):
    """The inside of the cape: the same white, in its own shadow, with soft fold valleys."""
    t.fill(np.ones_like(t.U), t.pal["base"] * 0.55 + t.pal["shade"] * 0.45)
    shoulder = t.v_at(H["cape_shoulder"])
    fade = np.clip((shoulder - t.V) / max(shoulder, 1e-3), 0, 1) ** 0.8
    valley = np.zeros_like(t.U)
    for k in range(12):
        u = (k + 0.5) / 12
        d = np.abs(((t.U - u + 0.5) % 1.0) - 0.5)
        valley = np.maximum(valley, np.clip(1 - d / 0.03, 0, 1))
    t.fill(valley * fade, t.pal["shade"] * 0.85, 0.7)
    if hero:
        t.grain(0.03, seed=43)
    t.airbrush(0.08, high=0.12)                                      # darkest up under the shoulders
    t.ring_line(0.012, 1.6, alpha=0.6)


def paint_skull(t, H, hero=False, blindfold=True, cropped=False):
    t.shade_ball(offset=-0.18)
    if cropped:                                                      # short hair under the hat: the back and sides
        hair = t.palette.get("hair", PALETTE["hair"])
        back = np.abs(((t.U + 0.5) % 1.0) - 0.5)                     # 0 at the back of the head, 0.5 at the face
        line = t.v_at(H["head"] - 4.0 * H["head_k"]) + np.clip(back - 0.15, 0, 1) * 1.05   # the nape, up to the forehead
        cover = np.clip((t.V - line) / 0.01, 0, 1)
        t.fill(cover, rgb(hair["base"]))
        lat = (t.V - 0.5) * math.pi
        a = 2 * math.pi * (t.U + 0.5)
        lam = np.sin(a) * np.cos(lat) * LIGHT[0] + np.sin(lat) * LIGHT[1] + np.cos(a) * np.cos(lat) * LIGHT[2]
        t.fill(cover * np.clip((0.05 - lam) / 0.03, 0, 1), rgb(hair["shade"]))
        edge = t.v_at(H["head"] - 4.0 * H["head_k"])
        t.stroke([(u, edge + max(0.0, abs(((u + 0.5) % 1.0) - 0.5) - 0.15) * 1.05) for u in np.linspace(0, 1, 96)], 1.2, 1.2, rgb(hair["ink"]), 0.8)
    if hero:                                                         # a lit plane on the cheek toward the light
        lat = (t.V - 0.5) * math.pi
        a = 2 * math.pi * (t.U + 0.5)
        lam = np.sin(a) * np.cos(lat) * LIGHT[0] + np.sin(lat) * LIGHT[1] + np.cos(a) * np.cos(lat) * LIGHT[2]
        t.fill(np.clip((lam - 0.7) / 0.03, 0, 1), t.pal["light"], 0.6)
    if not blindfold:
        return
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


def paint_small(t, name, hero, style=None):
    """Hands (gloves), thumbs, shoes, the belt and the blindfold band."""
    t.shade_tube(offset=0.05)
    if name.startswith("Shoe") and (style or {}).get("suit") == "proxy":   # the Proxies' gold toe caps
        gold = PALETTE["gold"]
        cap = np.clip((0.15 - np.abs(t.U - 0.5)) / 0.01, 0, 1) * np.clip((0.7 - t.V) / 0.01, 0, 1)
        t.fill(cap, rgb(gold["base"]))
        lam = t._lam_tube()
        t.fill(cap * np.clip((-0.1 - lam) / 0.03, 0, 1), rgb(gold["shade"]))
        t.stroke([(0.35, 0.0), (0.35, 0.7), (0.5, 0.72), (0.65, 0.7), (0.65, 0.0)], 1.2, 1.2, rgb(gold["ink"]))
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
        if (style or {}).get("suit") != "proxy":
            t.stroke([(0.38, 0.62), (0.5, 0.7), (0.62, 0.62)], 1.2, 1.2)  # the toe cap
        t.stroke([(0.5, 0.75), (0.5, 0.97)], 1.0, 1.0, alpha=0.7)     # the laces
        for dv in (0.8, 0.88):
            t.stroke([(0.47, dv), (0.53, dv + 0.02)], 0.9, 0.9, alpha=0.8)
        t.dashes([(0.0, 0.1), (1.0, 0.1)], alpha=0.45)
    elif name.startswith("Hand") and (style or {}).get("suit") == "baker":   # bare hands: the knuckles
        for du in (-0.05, 0.0, 0.05):
            t.stroke([(0.5 + du - 0.01, 0.2), (0.5 + du + 0.01, 0.23)], 0.6, 0.6, alpha=0.45)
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
    style = atlas.get("style", {})
    proxy = style.get("suit") == "proxy"
    palette = dict(PALETTE, **PROXY) if proxy else dict(PALETTE)
    if style.get("coat"):
        palette["coat"] = style["coat"]
    if style.get("shirt_pal"):
        palette["shirt"] = style["shirt_pal"]
    if style.get("hair"):
        palette["hair"] = style["hair"]
    baker = style.get("suit") == "baker"
    img = np.zeros((size, size, 3), np.float32)
    # A coat has no cape over the shoulders: the body and arms get no cape shadow.
    HB = dict(H, cape_hem=10.0 * H["h"]) if style.get("cape") == "coat" else H
    for name, spec in atlas["tiles"].items():
        t = Tile(img, spec["rect"], pad, spec["kind"], spec["rings"], palette)
        kind = spec["kind"]
        if name.startswith("Leg"):
            paint_leg(t, H, name.endswith("L"), hero)
        elif name == "Body":
            if proxy:
                paint_proxy_body(t, HB, hero)
            else:
                paint_body(t, HB, hero, gold_trim=style.get("suit") not in CIVIL_SUITS)
            if style.get("suit") in ("thumb", "civilian"):
                paint_open_front(t, HB, style.get("shirt"))
            if baker:
                paint_apron_bib(t, HB, hero)
        elif baker and name.startswith("Fore"):
            paint_bare_fore(t, HB, name.endswith("L"), hero)
        elif name.startswith(("Upper", "Fore")):
            paint_arm(t, HB, name.endswith("L"), name.startswith("Fore"), hero, style)
        elif name == "Cape":
            paint_cape(t, H, hero, style)
        elif name == "Lining":
            paint_lining(t, H, hero)
        elif name == "Skull":
            paint_skull(t, H, hero, style.get("blindfold", True), cropped=style.get("hat", False))
        elif name == "Neck":
            paint_neck(t)
        elif name == "Collar":
            paint_white_ring(t, hero)
        elif kind in ("gold", "metal"):
            paint_gold(t, edges=name in ("Collar", "CollarGold", "HemGold", "BlindGold", "BlindGold1", "SoleL", "SoleR"))
        else:
            paint_small(t, name, hero, style)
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
