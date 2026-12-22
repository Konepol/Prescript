"""Builds the Backstreets building variants in Maya, each painted in the detailed level.

Run headless:  mayapy build_backstreet.py [name ...]      (no names builds them all)
For each variant writes Art/Maya/<Name>.ma and, in PrescriptGame/Assets/_Prescript/Models/Buildings/, <Name>.fbx and
<Name>_Paint.png. Same kit and painter as build_building.py: the origin is the middle of the footprint on the ground,
the street front faces the game's -Z, and parts are placed in the game's metres.

A variant is a small spec: footprint, storeys, wall, what the ground floor is, which windows are lit, boarded or
barred, and what clutters the front and the roof. The builder turns that into parts and tells the painter where
every opening, ledge and overhang is, so the painted shadows and grime sit under the real geometry.
"""
import os
import random
import sys

import maya.cmds as mc

import prescript_kit as kit
import paint_static

OUT = os.path.join(kit.MODELS, "Buildings")
GLOW = ("M_WindowWarm", "M_WindowTeal", "M_NeonTeal", "M_NeonRose")

VARIANTS = {
    # Narrow and tall: a shop with its shutter half up, a vertical sign, barred windows, a shack on the roof.
    "Shophouse": dict(w=5.2, d=6.0, floors=4, wall="plaster", ground="shop", cols=2, seed=11,
                      lit={(1, 0): "M_WindowWarm", (3, 1): "M_WindowTeal"}, bars=[(1, 1), (2, 0), (2, 1)],
                      vsign=("crimson", "M_NeonRose", -1.9), awning=("crimson", 0.0, 4.4), ac=[(1, 1), (3, 0)],
                      shape=("setback", 1.8), roof=["antenna"], posters=2),
    # Wide and five storeys: rows of small windows, cage balconies, laundry strung between them, AC everywhere.
    "Tenement": dict(w=10.0, d=7.0, floors=5, wall="concrete", ground="doors", cols=4, seed=23,
                     lit={(1, 2): "M_WindowWarm", (2, 0): "M_WindowWarm", (3, 3): "M_WindowTeal", (4, 1): "M_WindowWarm"},
                     boards=[(4, 3)], balconies=[(1, 1), (2, 2), (3, 1), (3, 2)], laundry=[2, 3],
                     ac=[(1, 0), (2, 3), (3, 0), (4, 2), (4, 0)], pipes=[-4.8, 1.2], roof=["pipes"], shape=("tower",),
                     painted_sign=("side", "teal_paint"), posters=3),
    # Two storeys of workshop: a roll-up garage, a sheet-metal upper floor, a sign band, pipes and a tank on top.
    "Workshop": dict(w=9.0, d=8.0, floors=2, floor_h=3.6, wall="concrete_dark", upper="corrugated", ground="garage",
                     cols=3, seed=37, lit={(1, 1): "M_WindowWarm"}, boards=[(1, 0)], band_sign="ochre",
                     roof=["vent"], pipes=[4.3], shape=("sawtooth", 3), posters=1),
    # Brick walk-up: three storeys, a fire escape zigzagging down the front, boarded windows, a stoop.
    "BrickWalkup": dict(w=7.0, d=6.5, floors=3, floor_h=3.3, wall="brick", ground="stoop", cols=3, seed=41,
                        lit={(1, 2): "M_WindowWarm", (2, 0): "M_WindowTeal"}, boards=[(1, 0), (2, 2)],
                        fire_escape=(0.6, 3.3), ac=[(2, 1)], roof=[], shape=("gable", 2.6), painted_sign=("side", "crimson"),
                        posters=2),
    # A plain block with a room built out over the street on struts, sheet-metal walls, and a lean-to on the roof.
    "Stacked": dict(w=6.0, d=6.0, floors=3, wall="concrete_dark", ground="shop", cols=2, seed=53,
                    lit={(1, 0): "M_WindowWarm"}, bars=[(1, 1)], annex=(2, 4.6, 1.6), roof=["tank"], shape=("skew", 8),
                    pipes=[2.7], vsign=("teal_paint", "M_NeonTeal", 2.4), posters=2),
    # A corner bar: ground floor painted teal with a lit glass front and a neon strip; louvred shutters above.
    "CornerBar": dict(w=8.0, d=8.0, floors=3, wall="plaster", ground="bar", cols=3, seed=67,
                      lit={(1, 1): "M_WindowWarm", (2, 2): "M_WindowWarm"}, shutters=[(1, 0), (2, 0), (2, 1), (1, 2)],
                      band="teal_paint", awning=("crimson", -0.8, 5.4), ac=[(2, 2)], roof=["tank"], shape=("turret", 1.25),
                      side_windows=True, posters=3),
    # A one-storey kiosk under a big billboard on stilts, paper lanterns along the front.
    "Kiosk": dict(w=4.5, d=4.5, floors=1, floor_h=3.4, wall="concrete", ground="shop", cols=1, seed=71,
                  shape=("billboard", "crimson"), pipes=[-2.05], posters=2, lanterns=True),
    # An old bathhouse: two storeys and a tall round smokestack, a ticket window, a painted advert on the side.
    "Bathhouse": dict(w=8.0, d=8.0, floors=2, floor_h=3.5, wall="concrete_dark", ground="doors", cols=3, seed=79,
                      lit={(1, 1): "M_WindowTeal"}, bars=[(1, 0), (1, 2)], shape=("smokestack", 11.0),
                      painted_sign=("side", "ochre"), band_sign="teal_paint", pipes=[3.8], posters=2),
    # A narrow clinic painted teal, three storeys under a mansard roof with two dormers.
    "Clinic": dict(w=6.5, d=7.0, floors=3, wall="teal_paint", ground="stoop", cols=2, seed=83,
                   lit={(1, 0): "M_WindowWarm", (2, 1): "M_WindowWarm"}, shutters=[(2, 0)], bars=[(1, 1)],
                   shape=("mansard", 2.4), ac=[(1, 0)], posters=1),
    # Stepped blocks: a two-storey base, four storeys on the left, three on the right, a concrete stair up the front.
    "Stepped": dict(w=9.0, d=7.0, floors=2, wall="concrete", ground="doors", cols=4, seed=89,
                    lit={(1, 0): "M_WindowWarm", (1, 3): "M_WindowTeal"}, boards=[(1, 2)], shape=("stepped",),
                    ac=[(1, 1)], laundry=[1], roof=["antenna"], posters=2),
}


class Build:
    def __init__(self, name, spec):
        self.name, self.s = name, spec
        self.rng = random.Random(spec["seed"])
        self.W, self.D = spec["w"], spec["d"]
        self.fh = spec.get("floor_h", 3.1)
        self.H = self.fh * spec["floors"] + 0.4
        self.F = -self.D * 0.5
        self.parts = []
        self.front = {"ledges": [0.6], "openings": [], "overhangs": [], "posters": [], "bands": [], "painted_signs": []}
        self.side = {"ledges": [0.6], "openings": [], "painted_signs": [], "overhangs": []}
        self.paint = kit.material("M_{}Paint".format(name))
        for g in GLOW:
            kit.material(g, (0.1, 0.1, 0.12))

    # ------------------------------------------------------------ helpers
    def fl(self, x):
        return x + self.W * 0.5

    def part(self, node, kind):
        if kind in GLOW:
            kit.assign(node, kind)
        else:
            kit.paint_faces(node, self.atlas, kit.swatch_part(kind), self.paint)
        self.parts.append(node)

    def cube(self, name, kind, c, size, rot=(0, 0, 0)):
        self.part(kit.box(name, c, size, rot), kind)

    def col_x(self, i):
        n = self.s["cols"]
        span = self.W - 1.6
        return -span * 0.5 + span * (i + 0.5) / n

    def floor_y(self, f):
        return f * self.fh

    # ------------------------------------------------------------ plan: decide everything first, so the painter knows it
    def plan(self):
        s, F = self.s, self.F
        self.windows = []                     # (x, y, w, h, floor, col)
        for f in range(1, s["floors"]):
            for c in range(s["cols"]):
                ww = 1.0 if s["cols"] > 2 else 1.2
                self.windows.append((self.col_x(c), self.floor_y(f) + self.fh * 0.52, ww, 1.4, f, c))
            self.front["ledges"].append(self.floor_y(f) - 0.09)
        for x, y, ww, wh, f, c in self.windows:
            self.front["openings"].append((self.fl(x - ww / 2), y - wh / 2, self.fl(x + ww / 2), y + wh / 2))
        g = s["ground"]
        if g == "shop":
            self.front["openings"].append((self.fl(-self.W * 0.5 + 0.5), 0.15, self.fl(self.W * 0.5 - 1.7), 2.6))
            self.front["openings"].append((self.fl(self.W * 0.5 - 1.45), 0.1, self.fl(self.W * 0.5 - 0.45), 2.3))
        elif g == "garage":
            self.front["openings"].append((self.fl(-3.4), 0.1, self.fl(1.4), 3.0))
            self.front["openings"].append((self.fl(2.4), 0.1, self.fl(3.4), 2.3))
        elif g == "bar":
            self.front["openings"].append((self.fl(-self.W * 0.5 + 0.6), 0.5, self.fl(self.W * 0.5 - 2.2), 2.5))
            self.front["openings"].append((self.fl(self.W * 0.5 - 1.8), 0.1, self.fl(self.W * 0.5 - 0.6), 2.4))
        elif g == "stoop":
            self.front["openings"].append((self.fl(-0.6), 0.55, self.fl(0.6), 2.8))
            self.front["openings"].append((self.fl(-2.6), 1.0, self.fl(-1.6), 2.3))
            self.front["openings"].append((self.fl(1.6), 1.0, self.fl(2.6), 2.3))
        else:  # doors: two narrow stair doors and a lit kiosk window
            for x in (-self.W * 0.25, self.W * 0.25):
                self.front["openings"].append((self.fl(x - 0.5), 0.1, self.fl(x + 0.5), 2.3))
            self.front["openings"].append((self.fl(-0.8), 0.9, self.fl(0.8), 2.2))
        if s.get("band"):
            self.front["bands"].append((0, 0, self.W, self.fh, s["band"]))
        if s.get("upper") == "corrugated":
            self.front["bands"].append((0, self.fh, self.W, self.H, "corrugated"))
        if s.get("painted_sign"):
            where, kind = s["painted_sign"]
            if where == "side":
                self.side["painted_signs"].append((0.6, self.H - 3.4, self.D - 0.6, self.H - 0.9, kind))
            else:
                self.front["painted_signs"].append((0.4, self.H - 1.9, self.W - 0.4, self.H - 0.7, kind))
        for _ in range(s.get("posters", 0)):
            x = self.rng.uniform(0.3, self.W - 0.9)
            y = self.rng.uniform(0.8, 1.4)
            if not any(x0 - 0.2 < x + 0.5 and x < x1 + 0.2 and y0 < y + 0.7 and y < y1 for (x0, y0, x1, y1) in self.front["openings"]):
                self.front["posters"].append((x, y, x + self.rng.uniform(0.4, 0.7), y + self.rng.uniform(0.5, 0.75)))
        if s.get("side_windows"):
            for f in range(1, s["floors"]):
                for z in (-self.D * 0.25, self.D * 0.25):
                    y = self.floor_y(f) + self.fh * 0.52
                    self.side["openings"].append((z + self.D * 0.5 - 0.5, y - 0.7, z + self.D * 0.5 + 0.5, y + 0.7))
        for f in range(1, s["floors"]):
            self.side["ledges"].append(self.floor_y(f) - 0.09)

    # ------------------------------------------------------------ atlas
    def make_atlas(self):
        a = self.atlas = kit.Atlas(2048)
        ppm = min(100.0, 1350.0 / self.H, 1000.0 / self.W)
        wall = self.s["wall"]
        bp = 0 if wall == "brick" else 2
        a.add("WallFront", self.W * ppm, self.H * ppm, wall, size_m=[self.W, self.H], features=self.front, brick_patches=bp, cracks=5)
        sp = min(ppm * 0.8, 600.0 / self.D)
        a.add("WallSide", self.D * sp, self.H * sp, wall, size_m=[self.D, self.H], features=self.side, brick_patches=bp // 2, cracks=3)
        a.add("WallBack", self.W * ppm * 0.4, self.H * ppm * 0.4, wall, size_m=[self.W, self.H], features={"ledges": [0.6]}, brick_patches=0, cracks=1)
        if self.s.get("annex"):
            f, aw, ad = self.s["annex"]
            a.add("AnnexFront", aw * 90, self.fh * 90, "corrugated", size_m=[aw, self.fh],
                  features={"openings": [(aw * 0.5 - 0.6, self.fh * 0.35, aw * 0.5 + 0.6, self.fh * 0.35 + 1.2)]})
            a.add("AnnexSide", ad * 90, self.fh * 90, "corrugated", size_m=[ad, self.fh], features={})
        shape = self.s.get("shape", ("flat",))
        if shape[0] == "stepped":
            a.add("TopWall", self.W * 0.5 * 70, self.fh * 70, self.s["wall"], size_m=[self.W * 0.5, self.fh],
                  features={"openings": [(self.W * 0.25 - 0.5, self.fh * 0.3, self.W * 0.25 + 0.5, self.fh * 0.3 + 1.3)], "ledges": []})
        if shape[0] == "billboard":
            a.add("Billboard", 600, 300, shape[1], size_m=[6.0, 3.0],
                  features={"painted_signs": [(0.3, 0.3, 5.7, 2.7, "paper")]}, brick_patches=0, cracks=2)
        if shape[0] in ("setback", "skew", "tower"):
            tw = 3.0 if shape[0] == "tower" else self.W
            kind = "corrugated" if shape[0] == "skew" else self.s["wall"]
            a.add("TopWall", tw * 70, self.fh * 70, kind, size_m=[tw, self.fh],
                  features={"openings": [(tw * 0.5 - 0.5, self.fh * 0.3, tw * 0.5 + 0.5, self.fh * 0.3 + 1.3)], "ledges": []})
        if self.s.get("roof") and "shack" in self.s["roof"]:
            a.add("ShackWall", 300, 220, "corrugated", size_m=[3.0, 2.2], features={"openings": [(1.0, 0.1, 1.8, 1.9)]})
        for kind in ("concrete_dark", "trim", "metal", "shutter", "rust", "crimson", "paper", "shawl", "coat",
                     "formal", "glass", "wood", "teal_paint", "ochre", "corrugated", "brick", "plaster", "concrete"):
            a.swatch(kind, kind)

    # ------------------------------------------------------------ geometry
    def block(self):
        W, D, H, F = self.W, self.D, self.H, self.F
        b = kit.box("Block", (0, H * 0.5, 0), (W, H, D))
        walls = {"front": "WallFront", "back": "WallBack", "left": "WallSide", "right": "WallSide",
                 "top": ("concrete_dark", "top"), "bottom": ("concrete_dark", "bottom")}
        kit.paint_faces(b, self.atlas, lambda where: walls[where], self.paint)
        self.parts.append(b)
        self.cube("Plinth", "concrete_dark", (0, 0.3, 0), (W + 0.1, 0.6, D + 0.1))
        for f in range(1, self.s["floors"]):
            self.cube("Ledge", "trim", (0, self.floor_y(f), 0), (W + 0.24, 0.16, D + 0.24))
        if self.s.get("shape", ("flat",))[0] not in ("gable", "sawtooth", "mansard"):
            self.cube("Parapet", "concrete_dark", (0, H + 0.25, 0), (W + 0.2, 0.5, D + 0.2))
            self.cube("Coping", "trim", (0, H + 0.52, 0), (W + 0.32, 0.08, D + 0.32))
        else:
            self.cube("Eave", "trim", (0, H + 0.05, 0), (W + 0.3, 0.12, D + 0.3))

    def windows_(self):
        s, F = self.s, self.F
        lit, boards, bars, shutters = s.get("lit", {}), s.get("boards", []), s.get("bars", []), s.get("shutters", [])
        for x, y, ww, wh, f, c in self.windows:
            key = (f, c)
            self.cube("Window", lit.get(key, "glass"), (x, y, F - 0.01), (ww, wh, 0.05))
            self.cube("Sill", "trim", (x, y - wh / 2 - 0.07, F - 0.1), (ww + 0.25, 0.1, 0.22))
            self.cube("Lintel", "trim", (x, y + wh / 2 + 0.07, F - 0.06), (ww + 0.2, 0.12, 0.14))
            self.cube("Mullion", "trim", (x, y, F - 0.04), (0.06, wh, 0.05))
            if key in boards:
                for k in range(4):
                    self.cube("Board", "wood", (x, y - wh * 0.36 + k * wh * 0.24, F - 0.08),
                              (ww + 0.2, 0.2, 0.04), (0, 0, self.rng.uniform(-9, 9)))
            if key in bars:
                for k in range(5):
                    self.cube("Bar", "metal", (x - ww * 0.4 + k * ww * 0.2, y, F - 0.14), (0.035, wh + 0.1, 0.035))
                for yy in (y - wh * 0.45, y + wh * 0.45):
                    self.cube("BarRail", "metal", (x, yy, F - 0.14), (ww + 0.1, 0.04, 0.04))
                self.cube("BarBox", "metal", (x, y - wh / 2 - 0.02, F - 0.32), (ww + 0.12, 0.04, 0.36))
            if key in shutters:
                for side in (-1, 1):
                    sx = x + side * (ww * 0.5 + 0.28)
                    self.cube("Shutter", "wood", (sx, y, F - 0.07), (0.52, wh, 0.05))
                    for k in range(7):
                        self.cube("Louvre", "trim", (sx, y - wh * 0.42 + k * wh * 0.14, F - 0.1), (0.46, 0.03, 0.02))

    def ground(self):
        s, F, W = self.s, self.F, self.W
        g = s["ground"]
        if g == "shop":
            x0, x1 = -W * 0.5 + 0.5, W * 0.5 - 1.7
            cx, sw = (x0 + x1) / 2, x1 - x0
            self.cube("ShopDark", "glass", (cx, 1.35, F - 0.01), (sw, 2.4, 0.04))
            self.cube("ShopLight", "M_WindowWarm", (cx, 0.75, F + 0.05), (sw - 0.3, 1.0, 0.03))
            self.cube("Shutter", "shutter", (cx, 2.05, F - 0.04), (sw, 1.1, 0.07))
            for i in range(4):
                self.cube("Rib", "metal", (cx, 1.6 + i * 0.28, F - 0.09), (sw, 0.04, 0.04))
            self.cube("ShutterBox", "metal", (cx, 2.72, F - 0.15), (sw + 0.2, 0.28, 0.3))
            self.cube("Door", "glass", (W * 0.5 - 0.95, 1.2, F - 0.01), (1.0, 2.2, 0.05))
            self.cube("DoorFrame", "trim", (W * 0.5 - 0.95, 2.37, F - 0.06), (1.2, 0.14, 0.12))
            for i in range(3):                                         # crates stacked by the shop
                self.cube("Crate", "wood", (x0 + 0.4 + i * 0.05, 0.22 + i * 0.42, F - 0.45), (0.6, 0.4, 0.5), (0, self.rng.uniform(-12, 12), 0))
        elif g == "garage":
            self.cube("Garage", "shutter", (-1.0, 1.55, F - 0.03), (4.8, 2.9, 0.07))
            for i in range(10):
                self.cube("Rib", "metal", (-1.0, 0.25 + i * 0.29, F - 0.08), (4.8, 0.04, 0.04))
            self.cube("GarageBox", "metal", (-1.0, 3.15, F - 0.18), (5.1, 0.32, 0.36))
            for x in (-3.45, 1.45):
                self.cube("Post", "concrete_dark", (x, 1.55, F - 0.12), (0.2, 3.1, 0.2))
            self.cube("Door", "glass", (2.9, 1.2, F - 0.01), (1.0, 2.2, 0.05))
            self.cube("DoorFrame", "trim", (2.9, 2.37, F - 0.06), (1.2, 0.14, 0.12))
            for i in range(3):
                part = kit.prism("Drum", 10, 0.3, 0.3, 0.9, (3.7 - i * 0.05, 0, F - 0.6 - i * 0.66))
                self.part(part, "rust" if i != 1 else "crimson")
            self.cube("Tyre", "formal", (-4.0, 0.12, F - 0.6), (0.7, 0.24, 0.7))
        elif g == "bar":
            x0, x1 = -W * 0.5 + 0.6, W * 0.5 - 2.2
            cx, sw = (x0 + x1) / 2, x1 - x0
            self.cube("BarGlass", "M_WindowWarm", (cx, 1.5, F - 0.01), (sw, 2.0, 0.04))
            for k in range(4):
                self.cube("BarMullion", "trim", (x0 + k * sw / 3, 1.5, F - 0.05), (0.08, 2.0, 0.06))
            self.cube("BarSill", "trim", (cx, 0.45, F - 0.12), (sw + 0.2, 0.1, 0.25))
            self.cube("Door", "glass", (W * 0.5 - 1.2, 1.25, F - 0.01), (1.2, 2.3, 0.05))
            self.cube("DoorFrame", "trim", (W * 0.5 - 1.2, 2.47, F - 0.06), (1.4, 0.14, 0.12))
            self.cube("NeonBack", "trim", (cx, 2.85, F - 0.1), (sw - 0.6, 0.4, 0.08))
            self.cube("Neon", "M_NeonRose", (cx, 2.85, F - 0.16), (sw - 1.0, 0.1, 0.05))
            self.cube("Neon", "M_NeonTeal", (cx, 2.74, F - 0.16), (sw - 1.6, 0.05, 0.05))
            for i in range(2):                                         # a stool and a crate left out
                self.cube("Crate", "wood", (x0 + 0.5 + i * 1.6, 0.2, F - 0.5), (0.5, 0.4, 0.5), (0, self.rng.uniform(-15, 15), 0))
        elif g == "stoop":
            for k in range(3):
                self.cube("Step", "concrete_dark", (0, 0.1 + k * 0.17, F - 0.75 + k * 0.25), (1.8, 0.2, 0.55))
            self.cube("Door", "glass", (0, 1.67, F - 0.01), (1.2, 2.25, 0.05))
            self.cube("DoorFrame", "trim", (0, 2.88, F - 0.08), (1.5, 0.16, 0.16))
            for x in (-2.1, 2.1):
                self.cube("Window", "glass", (x, 1.65, F - 0.01), (1.0, 1.3, 0.05))
                self.cube("Sill", "trim", (x, 0.93, F - 0.1), (1.25, 0.1, 0.22))
            for side in (-1, 1):
                self.cube("StoopRail", "metal", (side * 0.95, 0.9, F - 0.55), (0.04, 0.04, 0.9), (-30, 0, 0))
            self.cube("Bin", "metal", (-3.0, 0.45, F - 0.5), (0.6, 0.9, 0.5))
        else:
            for x in (-W * 0.25, W * 0.25):
                self.cube("Door", "glass", (x, 1.2, F - 0.01), (1.0, 2.2, 0.05))
                self.cube("DoorFrame", "trim", (x, 2.37, F - 0.06), (1.2, 0.14, 0.12))
            self.cube("Kiosk", "M_WindowWarm", (0, 1.55, F - 0.01), (1.6, 1.3, 0.04))
            self.cube("KioskSill", "trim", (0, 0.85, F - 0.2), (1.9, 0.08, 0.4))
            self.cube("Bin", "metal", (W * 0.25 + 1.0, 0.45, F - 0.4), (0.6, 0.9, 0.5))

    def clutter(self):
        s, F, W, H = self.s, self.F, self.W, self.H
        if s.get("awning"):
            kind, x, aw = s["awning"]
            self.cube("Awning", kind, (x, 2.95, F - 0.6), (aw, 0.08, 1.2), (-16, 0, 0))
            self.front["overhangs"].append((self.fl(x - aw / 2), self.fl(x + aw / 2), 2.85))
        if s.get("band_sign"):
            self.cube("SignBand", s["band_sign"], (0, 3.45, F - 0.1), (W - 0.6, 0.7, 0.12))
            self.cube("SignBandTrim", "trim", (0, 3.82, F - 0.12), (W - 0.5, 0.06, 0.16))
            self.front["overhangs"].append((self.fl(-W / 2 + 0.3), self.fl(W / 2 - 0.3), 3.1))
        for f, c in s.get("balconies", []):
            x = self.col_x(c)
            y = self.floor_y(f)
            self.cube("Balcony", "concrete_dark", (x, y + 0.05, F - 0.5), (1.9, 0.14, 1.0))
            for k in range(8):
                self.cube("Cage", "metal", (x - 0.9 + k * 0.257, y + 0.95, F - 0.98), (0.03, 1.8, 0.03))
            for yy in (y + 0.95, y + 1.85):
                self.cube("CageRail", "metal", (x, yy, F - 0.98), (1.9, 0.04, 0.04))
            self.cube("CageRoof", "rust", (x, y + 1.9, F - 0.5), (2.0, 0.05, 1.05), (-8, 0, 0))
            self.front["overhangs"].append((self.fl(x - 0.95), self.fl(x + 0.95), y))
        for f in s.get("laundry", []):
            y = self.floor_y(f) + 1.6
            self.cube("Line", "trim", (0, y + 0.2, F - 1.0), (W - 1.0, 0.02, 0.02))
            for i in range(int(W / 0.9)):
                if self.rng.random() < 0.6:
                    cloth = self.rng.choice(("shawl", "paper", "coat", "crimson"))
                    self.cube("Laundry", cloth, (-W / 2 + 0.8 + i * 0.9, y - 0.12, F - 1.0),
                              (0.5, 0.55 + self.rng.uniform(0, 0.3), 0.03), (0, 0, self.rng.uniform(-5, 5)))
        for f, c in s.get("ac", []):
            x = self.col_x(c) + (0.95 if s["cols"] > 2 else 1.0)
            y = self.floor_y(f) + 0.75 if f else 3.5
            if f == 0:
                x = self.col_x(c)
            self.cube("AC", "metal", (x, y, F - 0.3), (0.85, 0.52, 0.55))
            self.part(kit.prism("Fan", 8, 0.19, 0.19, 0.03, (x, y, F - 0.58), (90, 0, 0)), "concrete_dark")
            self.cube("Drip", "trim", (x + 0.3, y - 0.7, F - 0.08), (0.025, 1.0, 0.025))
            self.front["overhangs"].append((self.fl(x - 0.42), self.fl(x + 0.42), y - 0.26))
        for x in s.get("pipes", [-W * 0.5 + 0.2]):
            self.part(kit.prism("Drainpipe", 6, 0.07, 0.07, H + 0.3, (x, 0, F - 0.1)), "metal")
            for y in (1.5, H * 0.5, H - 1.0):
                self.cube("PipeClip", "trim", (x, y, F - 0.06), (0.2, 0.06, 0.1))
        for i in range(self.rng.randint(2, 4)):
            x = self.rng.uniform(-W * 0.4, W * 0.4)
            self.cube("Cable", "formal", (x, H - 0.8 - i * 0.3, F - 0.08), (0.025, 1.4 + i * 0.6, 0.025), (0, 0, self.rng.uniform(-12, 12)))
        if s.get("lanterns"):                                          # paper lanterns strung along the front
            self.cube("LanternLine", "formal", (0, 3.3, F - 1.0), (W + 0.6, 0.02, 0.02))
            for k in range(4):
                x = -W / 2 + 0.6 + k * (W - 1.2) / 3
                self.part(kit.prism("Lantern", 8, 0.16, 0.16, 0.38, (x, 2.85, F - 1.0)), "crimson")
                self.cube("LanternGlow", "M_NeonRose", (x, 3.04, F - 1.0), (0.2, 0.2, 0.2))
        if s.get("vsign"):
            kind, neon, x = s["vsign"]
            top = min(H - 0.6, self.fh * 2 + 1.2)
            self.cube("SignArm", "metal", (x, top + 0.1, F - 0.45), (0.06, 0.06, 0.9))
            self.cube("SignArm", "metal", (x, top - 2.4, F - 0.45), (0.06, 0.06, 0.9))
            self.cube("VSign", kind, (x, top - 1.15, F - 0.9), (0.14, 2.6, 0.7))
            for k in range(4):
                self.cube("VSignMark", "paper", (x, top - 0.25 - k * 0.6, F - 0.9), (0.16, 0.34, 0.42))
            self.cube("Neon", neon, (x, top - 1.15, F - 1.27), (0.1, 2.5, 0.05))
        if s.get("fire_escape"):
            x0, x1 = s["fire_escape"]
            for f in range(1, s["floors"]):
                y = self.floor_y(f) + 0.02
                self.cube("Landing", "metal", ((x0 + x1) / 2, y, F - 0.65), (x1 - x0 + 0.4, 0.06, 1.2))
                for k in range(int((x1 - x0) / 0.3) + 1):
                    self.cube("Rail", "metal", (x0 - 0.2 + k * 0.3, y + 0.5, F - 1.24), (0.03, 1.0, 0.03))
                self.cube("RailTop", "metal", ((x0 + x1) / 2, y + 1.0, F - 1.24), (x1 - x0 + 0.4, 0.04, 0.04))
                if f > 1:                                              # the stair down to the landing below
                    run = x1 - x0 - 0.6
                    import math
                    ang = math.degrees(math.atan2(self.fh, run))
                    sx = (x0 + x1) / 2 + (0.2 if f % 2 else -0.2)
                    self.cube("Stair", "metal", (sx, y - self.fh / 2, F - 0.9), (math.hypot(run, self.fh), 0.06, 0.6),
                              (0, 0, ang if f % 2 else -ang))
                self.front["overhangs"].append((self.fl(x0 - 0.2), self.fl(x1 + 0.2), y))
            y1 = self.floor_y(1)
            self.cube("Ladder", "metal", (x1 + 0.1, y1 - 1.0, F - 1.2), (0.04, 2.0, 0.04))
            self.cube("Ladder", "metal", (x1 + 0.5, y1 - 1.0, F - 1.2), (0.04, 2.0, 0.04))
            for k in range(6):
                self.cube("Rung", "metal", (x1 + 0.3, y1 - 1.9 + k * 0.32, F - 1.2), (0.42, 0.03, 0.03))

    def annex(self):
        if not self.s.get("annex"):
            return
        f, aw, ad = self.s["annex"]
        y0 = self.floor_y(f)
        cx = -self.W * 0.5 + aw * 0.5 + 0.3
        node = kit.box("Annex", (cx, y0 + self.fh * 0.5, self.F - ad * 0.5), (aw, self.fh, ad), (0, -4, 0))
        walls = {"front": "AnnexFront", "back": "AnnexFront", "left": "AnnexSide", "right": "AnnexSide",
                 "top": ("rust", "top"), "bottom": ("concrete_dark", "bottom")}
        kit.paint_faces(node, self.atlas, lambda where: walls[where], self.paint)
        self.parts.append(node)
        self.cube("AnnexWindow", "M_WindowWarm", (cx + 0.05, y0 + self.fh * 0.35 + 0.6, self.F - ad - 0.03), (1.2, 1.2, 0.04), (0, -4, 0))
        self.cube("AnnexRoof", "rust", (cx, y0 + self.fh + 0.1, self.F - ad * 0.5 - 0.1), (aw + 0.4, 0.08, ad + 0.6), (-6, -4, 0))
        for x in (cx - aw * 0.45, cx + aw * 0.45):                     # struts back to the wall
            self.cube("Strut", "metal", (x, y0 - 0.7, self.F - ad * 0.5), (0.1, 0.1, ad * 1.25), (-38, 0, 0))
        self.front["overhangs"].append((self.fl(cx - aw / 2), self.fl(cx + aw / 2), y0))
        self.front["openings"] = [o for o in self.front["openings"]
                                  if not (o[1] > y0 and o[1] < y0 + self.fh and o[2] > self.fl(cx - aw / 2) and o[0] < self.fl(cx + aw / 2))]

    def roof(self):
        H, W, D = self.H, self.W, self.D
        for item in self.s.get("roof", []):
            if item in ("tank", "tank2"):
                tx = W * 0.25 if item == "tank" else -W * 0.25
                tz = D * 0.15 if item == "tank" else D * 0.2
                for i in range(4):
                    self.cube("TankLeg", "metal", (tx + (-0.45 if i % 2 == 0 else 0.45), H + 0.35, tz + (-0.45 if i < 2 else 0.45)), (0.08, 0.7, 0.08))
                self.part(kit.prism("Tank", 8, 0.75, 0.75, 1.2, (tx, H + 0.7, tz)), "rust")
                self.part(kit.prism("TankLid", 8, 0.75, 0.2, 0.3, (tx, H + 1.9, tz)), "rust")
            elif item == "shack":
                sx, sz = -W * 0.5 + 1.8, D * 0.1
                node = kit.box("Shack", (sx, H + 1.1, sz), (3.0, 2.2, 2.6))
                walls = {"front": "ShackWall", "back": "ShackWall", "left": "ShackWall", "right": "ShackWall",
                         "top": ("rust", "top"), "bottom": ("concrete_dark", "bottom")}
                kit.paint_faces(node, self.atlas, lambda where: walls[where], self.paint)
                self.parts.append(node)
                self.cube("ShackRoof", "rust", (sx, H + 2.35, sz), (3.4, 0.08, 3.0), (-9, 0, 0))
                self.cube("ShackDoor", "wood", (sx + 0.1, H + 0.95, sz - 1.31), (0.8, 1.8, 0.04))
                self.cube("Chimney", "metal", (sx + 1.0, H + 2.8, sz + 0.6), (0.18, 1.0, 0.18))
            elif item == "antenna":
                ax = W * 0.35
                self.cube("Mast", "metal", (ax, H + 1.8, -D * 0.25), (0.05, 3.2, 0.05))
                for k in range(3):
                    self.cube("Spar", "metal", (ax, H + 2.5 + k * 0.4, -D * 0.25), (1.1 - k * 0.3, 0.03, 0.03))
                self.part(kit.prism("Dish", 10, 0.05, 0.45, 0.18, (ax - 0.6, H + 0.6, D * 0.3), (-60, 30, 0)), "metal")
            elif item == "pipes":
                for k in range(2):
                    self.cube("RoofPipe", "metal", (0, H + 0.75 + k * 0.25, -D * 0.1 + k * 0.4), (W - 1.2, 0.14, 0.14))
                self.cube("PipeRiser", "metal", (W * 0.5 - 0.7, H + 0.4, -D * 0.1), (0.14, 0.8, 0.14))
            elif item == "vent":
                self.cube("Vent", "metal", (-W * 0.2, H + 0.85, -D * 0.2), (1.0, 0.7, 1.0))
                self.cube("VentCap", "trim", (-W * 0.2, H + 1.3, -D * 0.2), (1.2, 0.1, 1.2))

    def upper(self, name, centre, size, yaw):
        """An extra storey: its own box, walls from the TopWall tile, one window in front, a parapet."""
        x, y, z = centre
        w, h, d = size
        node = kit.box(name, (x, y + h / 2, z), size, (0, yaw, 0))
        walls = {"front": "TopWall", "back": "TopWall", "left": "TopWall", "right": "TopWall",
                 "top": ("concrete_dark", "top"), "bottom": ("concrete_dark", "bottom")}
        kit.paint_faces(node, self.atlas, lambda where: walls[where], self.paint)
        self.parts.append(node)
        import math
        fx, fz = math.sin(math.radians(yaw)), -math.cos(math.radians(yaw))
        wy = y + self.fh * 0.3 + 0.65
        self.cube(name + "Window", "M_WindowWarm" if self.rng.random() < 0.5 else "glass",
                  (x + fx * (d / 2 + 0.01), wy, z + fz * (d / 2 + 0.01)), (1.0, 1.3, 0.05), (0, yaw, 0))
        self.cube(name + "Parapet", "concrete_dark", (x, y + h + 0.2, z), (w + 0.15, 0.4, d + 0.15), (0, yaw, 0))
        return y + h

    def shape(self):
        import math
        sh = self.s.get("shape", ("flat",))
        W, D, H, F, fh = self.W, self.D, self.H, self.F, self.fh
        kind = sh[0]
        self.top = H
        if kind == "setback":                                          # a top floor stepped back, a terrace in front
            sb = sh[1]
            self.top = self.upper("Top", (0, H + 0.5, sb / 2), (W - 0.4, fh, D - sb), 0)
            for k in range(int(W / 0.4)):
                self.cube("TerraceRail", "metal", (-W / 2 + 0.2 + k * 0.4, H + 0.95, F + 0.1), (0.03, 0.9, 0.03))
            self.cube("TerraceTop", "metal", (0, H + 1.4, F + 0.1), (W, 0.05, 0.05))
            self.cube("Lean", "rust", (W * 0.25, H + 1.6, F + sb * 0.55), (W * 0.45, 0.06, sb * 0.9), (-12, 0, 0))
            for x in (W * 0.04, W * 0.46):
                self.cube("LeanPost", "metal", (x, H + 1.0, F + 0.25), (0.06, 1.1, 0.06))
        elif kind == "tower":                                          # a stair tower rising past the roof, a tank on it
            tx, tz = -W / 2 + 1.7, D * 0.15
            self.top = self.upper("StairTower", (tx, H + 0.5, tz), (3.0, fh, 3.0), 0)
            t = (tx, self.top + 0.4, tz)
            for i in range(4):
                self.cube("TankLeg", "metal", (t[0] + (-0.5 if i % 2 == 0 else 0.5), t[1] + 0.35, t[2] + (-0.5 if i < 2 else 0.5)), (0.08, 0.7, 0.08))
            self.part(kit.prism("Tank", 8, 0.85, 0.85, 1.4, (t[0], t[1] + 0.7, t[2])), "rust")
            self.part(kit.prism("TankLid", 8, 0.85, 0.2, 0.35, (t[0], t[1] + 2.1, t[2])), "rust")
            self.cube("Mast", "metal", (W / 2 - 1.0, H + 2.4, -D * 0.2), (0.05, 4.4, 0.05))
        elif kind == "sawtooth":                                       # a workshop's sawtooth roof, glazed to the north
            n = sh[1]
            dd = D / n
            for k in range(n):
                z = -D / 2 + dd * (k + 0.5)
                self.part(kit.wedge("Tooth", W + 0.2, dd, 1.6, (0, H, z)), "corrugated")
                self.cube("ToothGlass", "glass", (0, H + 0.8, z + dd / 2 - 0.03), (W - 0.4, 1.3, 0.04))
            self.top = H + 1.6
        elif kind == "gable":                                          # a pitched roof with its gable end to the street
            rise = sh[1]
            self.part(kit.gable("Roof", D + 0.5, W + 0.5, rise, (0, H + 0.1, 0), (0, 90, 0)), "rust")
            self.part(kit.gable("GableWall", D - 0.02, W - 0.02, rise - 0.25, (0, H + 0.1, 0), (0, 90, 0)), self.s["wall"])
            self.cube("AtticWindow", "M_WindowWarm", (0, H + 0.95, F - 0.02), (0.8, 0.9, 0.05))
            self.cube("AtticFrame", "trim", (0, H + 0.95, F - 0.05), (1.0, 1.1, 0.03))
            for x in (-W * 0.3, W * 0.32):
                self.cube("Chimney", "brick", (x, H + rise * 0.6 + 0.6, D * 0.18), (0.6, 2.2, 0.6))
                self.cube("ChimneyCap", "concrete_dark", (x, H + rise * 0.6 + 1.75, D * 0.18), (0.75, 0.12, 0.75))
            self.top = H + rise
        elif kind == "skew":                                           # a sheet-metal room on top, built crooked
            yaw = sh[1]
            self.top = self.upper("Top", (0.3, H + 0.5, 0.4), (W - 0.8, fh * 0.9, D - 1.2), yaw)
            self.part(kit.wedge("Lean", W - 0.2, D - 0.6, 0.9, (0.3, self.top + 0.1, 0.4), (0, yaw, 0)), "rust")
            self.top += 1.0
        elif kind == "billboard":                                      # a billboard on stilts, wider than the kiosk
            bw, bh, by = 6.0, 3.0, H + 2.2
            for x in (-2.0, 2.0):
                self.cube("BillboardPost", "metal", (x, H + 1.1, D * 0.25), (0.14, 2.6, 0.14))
                self.cube("BillboardBrace", "metal", (x, H + 1.0, D * 0.05), (0.08, 0.08, 1.4), (-40, 0, 0))
            node = kit.box("Billboard", (0, by + bh / 2, D * 0.25), (bw, bh, 0.18), (0, 0, -2))
            pick = {"front": "Billboard", "back": ("metal", "side"), "left": ("metal", "side"), "right": ("metal", "side"),
                    "top": ("metal", "top"), "bottom": ("metal", "bottom")}
            kit.paint_faces(node, self.atlas, lambda where: pick[where], self.paint)
            self.parts.append(node)
            self.cube("BillboardWalk", "metal", (0, by - 0.1, D * 0.25 - 0.45), (bw, 0.05, 0.6))
            for k in range(3):
                self.cube("BillboardLamp", "metal", (-2.0 + k * 2.0, by + bh + 0.25, D * 0.25 - 0.5), (0.08, 0.08, 0.8))
                self.cube("BillboardBulb", "M_WindowWarm", (-2.0 + k * 2.0, by + bh + 0.15, D * 0.25 - 0.88), (0.3, 0.12, 0.18))
            self.top = by + bh + 0.4
        elif kind == "smokestack":                                     # a tall round chimney at the back corner
            sh_h = sh[1]
            sx, sz = W * 0.28, D * 0.22
            self.part(kit.prism("Stack", 12, 0.75, 0.5, H + sh_h, (sx, 0, sz)), "brick")
            for k in range(3):
                y = H + 2.5 + k * 3.0
                rr = 0.75 - (0.25 * y / (H + sh_h)) + 0.06
                self.part(kit.prism("StackBand", 12, rr, rr, 0.18, (sx, y, sz)), "metal")
            self.part(kit.prism("StackLip", 12, 0.62, 0.62, 0.3, (sx, H + sh_h - 0.1, sz)), "concrete_dark")
            self.cube("Boiler", "rust", (-W * 0.15, H + 0.9, D * 0.1), (2.2, 1.4, 1.6))
            self.cube("BoilerPipe", "metal", ((sx - W * 0.15) / 2 + 0.3, H + 1.3, D * 0.15), (sx + W * 0.15 - 0.6, 0.16, 0.16))
            self.top = H + sh_h
        elif kind == "mansard":                                        # steep roof sides, a flat top, dormers in front
            rise = sh[1]
            inset = 1.0
            v = [(-W / 2 - 0.15, 0, -D / 2 - 0.15), (W / 2 + 0.15, 0, -D / 2 - 0.15), (W / 2 + 0.15, 0, D / 2 + 0.15), (-W / 2 - 0.15, 0, D / 2 + 0.15),
                 (-W / 2 + inset, rise, -D / 2 + inset), (W / 2 - inset, rise, -D / 2 + inset), (W / 2 - inset, rise, D / 2 - inset), (-W / 2 + inset, rise, D / 2 - inset)]
            f = [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]]
            self.part(kit.solid("Mansard", v, f, (0, H + 0.05, 0)), "rust")
            self.cube("MansardCornice", "trim", (0, H + 0.05, 0), (W + 0.45, 0.16, D + 0.45))
            for x in (-W * 0.22, W * 0.22):
                z = F + inset * 0.45
                self.cube("Dormer", self.s["wall"] if False else "concrete_dark", (x, H + rise * 0.5, z), (1.2, 1.4, 1.0))
                self.cube("DormerWindow", "M_WindowWarm" if x < 0 else "glass", (x, H + rise * 0.5, z - 0.51), (0.75, 0.9, 0.04))
                self.part(kit.gable("DormerRoof", 1.5, 1.2, 0.55, (x, H + rise * 0.5 + 0.7, z)), "rust")
            self.cube("Chimney", "brick", (W * 0.3, H + rise + 0.6, D * 0.2), (0.6, 1.4, 0.6))
            self.top = H + rise + 1.3
        elif kind == "stepped":                                        # higher on the left, a step lower on the right
            hw = W * 0.5
            y = self.upper("StepL1", (-hw / 2, H + 0.5, 0.3), (hw - 0.2, fh, D - 0.6), 0)
            self.upper("StepL2", (-hw / 2, y + 0.4, 0.3), (hw - 0.2, fh, D - 0.6), 0)
            self.upper("StepR1", (hw / 2, H + 0.5, 0.8), (hw - 0.2, fh, D - 1.6), 0)
            run = 3.4
            import math as _m
            ang = _m.degrees(_m.atan2(self.fh, run))
            self.cube("FrontStair", "concrete_dark", (W / 2 - 2.2, self.fh / 2, F - 0.75), (_m.hypot(run, self.fh), 0.3, 1.0), (0, 0, ang))
            # A railing up the open side: posts standing on the treads and a handrail along their tops, then round
            # the landing.
            x_lo, rz = W / 2 - 2.2 - run / 2, F - 1.2
            for k in range(7):
                t = (k + 0.5) / 7
                self.cube("StairPost", "metal", (x_lo + t * run, t * self.fh + 0.15 + 0.45, rz), (0.04, 0.9, 0.04))
            self.cube("StairRail", "metal", (W / 2 - 2.2, self.fh / 2 + 0.15 + 0.9, rz), (_m.hypot(run, self.fh), 0.05, 0.05), (0, 0, ang))
            self.cube("StairLanding", "concrete_dark", (W / 2 - 0.3, self.fh - 0.1, F - 0.75), (0.8, 0.2, 1.0))
            for (px, pz) in ((W / 2 - 0.7, rz), (W / 2 + 0.08, rz), (W / 2 + 0.08, F - 0.3)):
                self.cube("LandingPost", "metal", (px, self.fh + 0.45, pz), (0.04, 0.9, 0.04))
            self.cube("LandingRail", "metal", (W / 2 - 0.31, self.fh + 0.9, rz), (0.82, 0.05, 0.05))
            self.cube("LandingRail", "metal", (W / 2 + 0.08, self.fh + 0.9, F - 0.75), (0.05, 0.05, 0.95))
            self.top = y + fh
        elif kind == "turret":                                         # a round corner tower with a pointed cap
            r = sh[1]
            cx, cz = W / 2 - r * 0.6, F + r * 0.6
            base = fh
            top = H + 2.0
            self.part(kit.prism("Turret", 8, r, r, top - base, (cx, base, cz)), self.s["wall"])
            self.part(kit.prism("TurretCorbel", 8, r * 0.55, r, 0.6, (cx, base - 0.6, cz)), "concrete_dark")
            self.part(kit.prism("TurretCap", 8, r + 0.25, 0.05, 2.0, (cx, top, cz)), "rust")
            self.part(kit.prism("Finial", 4, 0.05, 0.05, 0.7, (cx, top + 1.9, cz)), "metal")
            for f in range(1, self.s["floors"]):
                y = self.floor_y(f) + fh * 0.52
                for a in (-35, 25):
                    rad = math.radians(a)
                    px, pz = cx + math.sin(rad) * (r * 0.93), cz - math.cos(rad) * (r * 0.93)
                    self.cube("TurretWindow", "M_WindowWarm" if (f + a) % 3 == 0 else "glass", (px, y, pz), (0.7, 1.2, 0.08), (0, -a, 0))
            self.cube("TurretBand", "trim", (cx, H + 0.3, cz), (2 * r + 0.1, 0.1, 2 * r + 0.1), (0, 22.5, 0))
            self.top = top + 2.6

    def build(self):
        mc.file(new=True, force=True)
        self.paint = kit.material("M_{}Paint".format(self.name))
        for g in GLOW:
            kit.material(g, (0.1, 0.1, 0.12))
        self.plan()
        # the annex and clutter add overhangs the painter needs, so lay them out on a dry run first
        self.make_atlas()
        self.block()
        self.windows_()
        self.ground()
        self.annex()
        self.clutter()
        self.shape()
        self.roof()
        self.make_atlas_tiles_final()
        os.makedirs(OUT, exist_ok=True)
        js = os.path.join(kit.HERE, self.name + "_atlas.json")
        self.atlas.save(js)
        paint_static.paint(js, os.path.join(OUT, self.name + "_Paint.png"), detail="hero", seed=self.s["seed"])
        kit.export_static(self.parts, self.name, os.path.join(OUT, self.name + ".fbx"), os.path.join(kit.HERE, self.name + ".ma"))

    def make_atlas_tiles_final(self):
        """The overhangs and openings only become final once every part is placed; the tiles hold the same dicts."""
        self.atlas.tiles["WallFront"]["features"] = self.front
        self.atlas.tiles["WallSide"]["features"] = self.side


if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if a in VARIANTS] or list(VARIANTS)
    for n in names:
        Build(n, VARIANTS[n]).build()
