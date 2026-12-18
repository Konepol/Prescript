"""Builds the Backstreets street props in Maya, each painted in the detailed level.

Run headless:  mayapy build_props.py [name ...]      (no names builds them all)
For each prop writes Art/Maya/<Name>.ma and, in PrescriptGame/Assets/_Prescript/Models/Props/, <Name>.fbx and
<Name>_Paint.png. Same kit and painter as the lamp: parts in the game's metres around the origin on the ground, the
front facing the game's -Z, every part painted with one material's three tones. Glowing parts keep the game's own
glowing materials.
"""
import math
import os
import random
import sys

import maya.cmds as mc

import prescript_kit as kit
import paint_static

OUT = os.path.join(kit.MODELS, "Props")
GLOW = ("M_WindowWarm", "M_NeonRose", "M_NeonTeal")
KINDS = ("concrete", "concrete_dark", "trim", "metal", "shutter", "rust", "crimson", "wood", "paper", "coat", "formal",
         "glass", "teal_paint", "ochre", "corrugated", "leaf", "canvas", "sand", "shawl")


class Prop:
    def __init__(self, name, seed):
        mc.file(new=True, force=True)
        self.name = name
        self.rng = random.Random(seed)
        self.paint = kit.material("M_{}Paint".format(name))
        for g in GLOW:
            kit.material(g, (0.1, 0.1, 0.12))
        self.atlas = kit.Atlas(1024)
        for k in KINDS:
            self.atlas.swatch(k, k, px=56)
        self.parts = []

    def part(self, node, kind):
        if kind in GLOW:
            kit.assign(node, kind)
        else:
            kit.paint_faces(node, self.atlas, kit.swatch_part(kind), self.paint)
        self.parts.append(node)
        return node

    def cube(self, name, kind, c, size, rot=(0, 0, 0)):
        return self.part(kit.box(name, c, size, rot), kind)

    def col(self, name, kind, sides, r0, r1, h, base, rot=(0, 0, 0)):
        return self.part(kit.prism(name, sides, r0, r1, h, base, rot), kind)

    def r(self, a, b):
        return self.rng.uniform(a, b)

    def done(self):
        os.makedirs(OUT, exist_ok=True)
        js = os.path.join(kit.HERE, self.name + "_atlas.json")
        self.atlas.save(js)
        paint_static.paint(js, os.path.join(OUT, self.name + "_Paint.png"), detail="hero")
        kit.export_static(self.parts, self.name, os.path.join(OUT, self.name + ".fbx"), os.path.join(kit.HERE, self.name + ".ma"))


def dumpster(p):
    p.cube("Body", "teal_paint", (0, 0.62, 0), (1.8, 0.95, 1.0))
    p.cube("Rim", "trim", (0, 1.1, 0), (1.9, 0.08, 1.1))
    p.cube("LidBack", "teal_paint", (0, 1.16, 0.25), (1.85, 0.05, 0.55), (-6, 0, 0))
    p.cube("LidOpen", "teal_paint", (0, 1.38, 0.62), (1.85, 0.05, 0.55), (-75, 0, 0))
    for x in (-0.7, 0.7):
        p.cube("SideBar", "metal", (x, 0.75, -0.53), (0.06, 0.6, 0.06))
        for z in (-0.38, 0.38):
            p.col("Wheel", "formal", 8, 0.08, 0.08, 0.06, (x, 0.08, z), (0, 0, 90))
            p.cube("Caster", "metal", (x, 0.13, z), (0.06, 0.1, 0.06))
    p.cube("Bar", "metal", (0, 0.92, -0.53), (1.5, 0.05, 0.05))
    p.part(kit.ball("Bag", 0.3, (-0.35, 1.18, -0.05)), "formal")
    p.part(kit.ball("Bag", 0.24, (0.3, 1.14, 0.1)), "coat")
    p.cube("Cardboard", "ochre", (0.55, 1.25, -0.2), (0.5, 0.35, 0.03), (-20, 10, 15))
    p.cube("Stencil", "paper", (0, 0.72, -0.505), (0.7, 0.18, 0.01))


def trash_pile(p):
    for i, (x, z, r, k) in enumerate(((0, 0, 0.32, "formal"), (0.5, 0.15, 0.27, "coat"), (-0.45, 0.2, 0.28, "formal"),
                                      (0.15, 0.45, 0.25, "shawl"), (-0.1, -0.35, 0.2, "formal"))):
        p.part(kit.ball("Bag", r, (x, r * 0.85, z), sides=7, rows=5), k)
        p.part(kit.ball("BagTop", r * 0.55, (x + r * 0.1, r * 1.55, z), sides=6, rows=4), k)
        p.col("Tie", k, 5, r * 0.12, r * 0.22, r * 0.3, (x + r * 0.12, r * 1.95, z), (0, 0, p.r(-25, 25)))
    p.col("Bin", "metal", 10, 0.3, 0.33, 0.85, (-0.95, 0, -0.1))
    p.col("BinLid", "trim", 10, 0.36, 0.3, 0.08, (-0.95, 0.85, -0.1), (12, 0, 8))
    p.cube("Box", "ochre", (0.85, 0.2, -0.3), (0.5, 0.4, 0.45), (0, 25, 0))
    p.cube("Flat", "ochre", (0.4, 0.02, -0.55), (0.7, 0.03, 0.5), (0, -15, 0))
    p.cube("Bottle", "glass", (-0.5, 0.06, -0.45), (0.07, 0.07, 0.26), (0, 40, 0))
    p.cube("Paper", "paper", (0.1, 0.012, -0.7), (0.22, 0.01, 0.3), (0, 30, 0))


def crates(p):
    for i in range(6):
        p.cube("Slat", "wood", (0, 0.13, -0.5 + i * 0.2), (1.2, 0.03, 0.1))
    for x in (-0.55, 0, 0.55):
        p.cube("Block", "wood", (x, 0.06, 0), (0.1, 0.1, 1.1))
    for i, (x, y, z, s, yaw) in enumerate(((-0.3, 0.15, -0.1, 0.55, 3), (0.32, 0.15, 0.05, 0.55, -6), (-0.02, 0.7, 0, 0.52, 12))):
        p.cube("Crate", "wood", (x, y + s / 2, z), (s, s, s), (0, yaw, 0))
        for k in (-1, 1):
            p.cube("Band", "trim", (x, y + s / 2 + k * s * 0.3, z), (s + 0.02, 0.04, s + 0.02), (0, yaw, 0))
        p.cube("Label", "paper", (x, y + s / 2, z - s / 2 - 0.006), (0.2, 0.14, 0.01), (0, yaw, 0))
    p.cube("Tarp", "canvas", (0.75, 0.25, 0.25), (0.6, 0.5, 0.7), (0, 0, -8))


def drums(p):
    for i, (x, z, k) in enumerate(((0, 0, "teal_paint"), (0.62, 0.1, "crimson"), (0.3, 0.55, "metal"))):
        p.col("Drum", k, 12, 0.3, 0.3, 0.9, (x, 0, z))
        for y in (0.3, 0.6):
            p.col("Hoop", "trim", 12, 0.315, 0.315, 0.04, (x, y, z))
        p.col("Lid", "trim", 12, 0.29, 0.29, 0.02, (x, 0.9, z))
    p.col("Tipped", "metal", 12, 0.3, 0.3, 0.9, (-0.1, 0.3, -0.55), (0, 20, 90))
    for d in (0.3, 0.6):
        p.col("TippedHoop", "trim", 12, 0.315, 0.315, 0.04, (-0.1 - d * 0.94, 0.3, -0.55 - d * 0.34), (0, 20, 90))
    p.cube("Rust", "rust", (0.0, 0.62, -0.1), (0.3, 0.2, 0.02))
    p.cube("Spill", "formal", (-0.95, 0.005, -0.55), (0.6, 0.01, 0.45), (0, 20, 0))


def vending(p):
    p.cube("Body", "crimson", (0, 0.95, 0), (0.95, 1.9, 0.75))
    p.cube("Window", "M_WindowWarm", (-0.1, 1.25, -0.38), (0.6, 0.95, 0.02))
    for k in range(4):
        p.cube("Shelf", "trim", (-0.1, 0.85 + k * 0.25, -0.39), (0.6, 0.03, 0.02))
    p.cube("Buttons", "trim", (0.33, 1.25, -0.385), (0.16, 0.7, 0.03))
    for k in range(6):
        p.cube("Button", "paper", (0.33, 0.98 + k * 0.1, -0.4), (0.08, 0.05, 0.02))
    p.cube("Slot", "formal", (0, 0.42, -0.38), (0.6, 0.18, 0.03))
    p.cube("Top", "trim", (0, 1.93, 0), (1.0, 0.08, 0.8))
    p.cube("Logo", "paper", (0, 1.8, -0.381), (0.7, 0.12, 0.01))
    p.cube("Plinth", "concrete_dark", (0, 0.04, 0), (1.05, 0.08, 0.85))
    p.cube("Sticker", "teal_paint", (-0.35, 0.6, -0.38), (0.16, 0.2, 0.01), (0, 0, 12))


def food_cart(p):
    p.cube("Body", "wood", (0, 0.75, 0), (1.6, 0.7, 0.8))
    p.cube("Counter", "metal", (0, 1.12, 0), (1.7, 0.05, 0.9))
    for x in (-0.6, 0.6):
        p.col("Wheel", "formal", 10, 0.28, 0.28, 0.06, (x, 0.28, -0.45), (0, 0, 90))
        p.col("Hub", "metal", 6, 0.06, 0.06, 0.08, (x, 0.28, -0.46), (0, 0, 90))
    p.cube("Leg", "metal", (0.75, 0.2, 0.3), (0.05, 0.4, 0.05))
    p.cube("Handle", "metal", (1.0, 0.95, 0), (0.6, 0.04, 0.04), (0, 0, 10))
    for x in (-0.75, 0.75):
        for z in (-0.4, 0.4):
            p.cube("Post", "metal", (x, 1.65, z), (0.04, 1.05, 0.04))
    p.part(kit.gable("Awning", 1.9, 1.15, 0.35, (0, 2.17, 0)), "crimson")
    p.cube("Valance", "paper", (0, 2.12, -0.58), (1.9, 0.12, 0.02))
    for i, x in enumerate((-0.45, 0.0, 0.45)):
        p.col("Pot", "metal" if i != 1 else "trim", 10, 0.17, 0.15, 0.22, (x, 1.14, 0.05))
        p.col("Steam", "paper", 6, 0.1, 0.02, 0.12, (x, 1.37, 0.05))
    p.col("Lantern", "crimson", 8, 0.13, 0.13, 0.3, (0.55, 1.7, -0.45))
    p.cube("LanternGlow", "M_NeonRose", (0.55, 1.85, -0.45), (0.16, 0.16, 0.16))
    p.cube("Menu", "paper", (-0.35, 0.8, -0.41), (0.5, 0.35, 0.01))
    p.cube("Stool", "wood", (-1.2, 0.45, -0.2), (0.35, 0.05, 0.35))
    p.col("StoolLeg", "metal", 4, 0.03, 0.03, 0.45, (-1.2, 0, -0.2))


def bench(p):
    for i in range(3):
        p.cube("Seat", "wood", (0, 0.45, -0.15 + i * 0.15), (1.7, 0.04, 0.12))
    for i in range(2):
        p.cube("Back", "wood", (0, 0.7 + i * 0.17, 0.27), (1.7, 0.12, 0.03), (-10, 0, 0))
    for x in (-0.7, 0.7):
        p.cube("Leg", "metal", (x, 0.22, -0.15), (0.05, 0.45, 0.05))
        p.cube("Leg", "metal", (x, 0.45, 0.22), (0.05, 0.9, 0.05), (-10, 0, 0))
        p.cube("Arm", "metal", (x, 0.6, 0.02), (0.05, 0.04, 0.5))
    p.cube("Missing", "trim", (0.35, 0.452, 0.0), (0.3, 0.045, 0.125))
    p.cube("Newspaper", "paper", (-0.4, 0.48, -0.05), (0.35, 0.02, 0.25), (0, 15, 0))


def utility_pole(p):
    p.col("Pole", "wood", 8, 0.16, 0.12, 8.5, (0, 0, 0))
    p.cube("Crossarm", "wood", (0, 7.7, 0), (2.4, 0.12, 0.12))
    p.cube("Crossarm2", "wood", (0, 7.1, 0), (1.6, 0.1, 0.1))
    for x in (-1.0, -0.35, 0.35, 1.0):
        p.col("Insulator", "paper", 6, 0.05, 0.035, 0.16, (x, 7.76, 0))
    for x in (-0.6, 0.6):
        p.col("Insulator", "paper", 6, 0.045, 0.03, 0.14, (x, 7.15, 0))
    p.col("Transformer", "metal", 10, 0.3, 0.3, 0.8, (0, 5.4, -0.42))
    p.col("TransformerLid", "trim", 10, 0.33, 0.25, 0.1, (0, 6.2, -0.42))
    p.cube("Bracket", "metal", (0, 5.8, -0.2), (0.12, 0.12, 0.35))
    for k in range(8):
        side = 1 if k % 2 else -1
        p.cube("Peg", "metal", (side * 0.18, 2.4 + k * 0.45, 0), (0.22, 0.03, 0.03), (0, k * 40, 0))
    for k in range(4):
        p.cube("Flyer", "paper", (p.r(-0.05, 0.05), 1.4 + k * 0.32, -0.15), (0.2, 0.26, 0.01), (0, p.r(-10, 10), p.r(-10, 10)))
    p.cube("Tag", "crimson", (0, 2.2, -0.13), (0.12, 0.08, 0.01))
    for x in (-1.0, 1.0):
        p.cube("Wire", "formal", (x, 7.6, 1.2), (0.02, 0.02, 2.4), (6, 0, 0))
        p.cube("Wire", "formal", (x, 7.6, -1.2), (0.02, 0.02, 2.4), (-6, 0, 0))
    p.cube("Drop", "formal", (0.1, 6.4, -0.5), (0.02, 2.4, 0.02), (12, 0, 0))


def notice_board(p):
    for x in (-0.75, 0.75):
        p.cube("Post", "wood", (x, 0.95, 0), (0.08, 1.9, 0.08))
    p.cube("Board", "wood", (0, 1.35, 0), (1.55, 0.95, 0.05))
    p.cube("Frame", "trim", (0, 1.84, 0), (1.65, 0.06, 0.1))
    p.part(kit.gable("Roof", 1.8, 0.45, 0.18, (0, 1.88, 0)), "rust")
    for k in range(9):
        w, h = p.r(0.16, 0.32), p.r(0.2, 0.34)
        x, y = p.r(-0.6, 0.6), p.r(1.0, 1.7)
        p.cube("Flyer", "paper" if k % 4 else "ochre", (x, y, -0.03 - k * 0.002), (w, h, 0.01), (0, 0, p.r(-12, 12)))
    p.cube("Torn", "paper", (0.5, 0.6, -0.04), (0.18, 0.22, 0.01), (0, 0, 25))


def barricade(p):
    for x in (-1.1, 1.1):
        p.cube("Beam", "wood", (x, 0.55, 0), (0.1, 1.1, 0.1), (25, 0, 0))
        p.cube("Beam", "wood", (x, 0.55, 0), (0.1, 1.1, 0.1), (-25, 0, 0))
    p.cube("Top", "wood", (0, 1.0, 0), (2.6, 0.12, 0.12))
    p.cube("Sheet", "corrugated", (0, 0.65, -0.12), (2.4, 0.9, 0.04), (-8, 0, 0))
    p.cube("Stripe", "crimson", (0, 1.0, -0.07), (2.62, 0.06, 0.13))
    p.cube("Cloth", "crimson", (0.6, 0.85, -0.2), (0.4, 0.5, 0.02), (-8, 0, 4))
    for i in range(5):
        x = -1.0 + i * 0.5
        p.col("Sandbag", "sand", 6, 0.22, 0.2, 0.18, (x, 0, -0.45), (0, p.r(0, 60), 90 if False else 0))
    for i in range(3):
        p.col("Sandbag", "sand", 6, 0.22, 0.2, 0.18, (-0.75 + i * 0.5, 0.18, -0.45), (0, p.r(0, 60), 0))
    p.col("Cone", "crimson", 8, 0.16, 0.02, 0.55, (1.55, 0, -0.3))
    p.cube("ConeBase", "formal", (1.55, 0.02, -0.3), (0.38, 0.04, 0.38))


def planters(p):
    for i, (x, z, r, h, k) in enumerate(((0, 0, 0.32, 0.45, "concrete"), (0.62, 0.15, 0.22, 0.35, "rust"), (-0.55, 0.12, 0.26, 0.3, "ochre"))):
        p.col("Pot", k, 8, r * 0.8, r, h, (x, 0, z))
        p.col("Soil", "formal", 8, r * 0.95, r * 0.95, 0.02, (x, h - 0.04, z))
        for j in range(7):                                          # blades fanning out of the pot
            ang = j * 360.0 / 7 + p.r(-15, 15)
            ln = r * p.r(1.4, 2.2)
            tilt = p.r(25, 50)
            rad = math.radians(ang)
            off = math.sin(math.radians(tilt)) * ln * 0.5
            p.cube("Blade", "leaf", (x + math.sin(rad) * off, h + math.cos(math.radians(tilt)) * ln * 0.5, z + math.cos(rad) * off),
                   (r * 0.35, ln, 0.02), (tilt, ang, 0))
    p.cube("Shard", "ochre", (-0.2, 0.02, -0.4), (0.2, 0.03, 0.12), (0, 40, 0))
    p.col("Broken", "ochre", 8, 0.18, 0.22, 0.14, (-0.35, 0.1, -0.5), (70, 0, 0))


def phone_booth(p):
    for x in (-0.45, 0.45):
        for z in (-0.45, 0.45):
            p.cube("Post", "crimson", (x, 1.1, z), (0.07, 2.2, 0.07))
    p.cube("Roof", "crimson", (0, 2.25, 0), (1.05, 0.1, 1.05))
    p.cube("Sign", "M_WindowWarm", (0, 2.4, -0.46), (0.6, 0.16, 0.04))
    p.cube("SignBox", "crimson", (0, 2.4, 0), (0.9, 0.2, 0.9))
    p.cube("Back", "crimson", (0, 1.1, 0.44), (0.85, 2.0, 0.04))
    for x in (-0.44, 0.44):
        p.cube("Glass", "glass", (x, 1.35, 0), (0.03, 1.3, 0.82))
        p.cube("Panel", "crimson", (x, 0.35, 0), (0.04, 0.6, 0.85))
    p.cube("Door", "glass", (0.1, 1.35, -0.47), (0.6, 1.3, 0.03), (0, -20, 0))
    p.cube("Phone", "formal", (0, 1.4, 0.38), (0.28, 0.4, 0.12))
    p.cube("Receiver", "trim", (-0.1, 1.45, 0.3), (0.05, 0.25, 0.06))
    p.cube("Book", "paper", (0, 0.95, 0.35), (0.3, 0.04, 0.2))
    p.cube("Floor", "concrete_dark", (0, 0.03, 0), (1.0, 0.06, 1.0))
    p.cube("Graffiti", "teal_paint", (0.45, 0.4, -0.2), (0.05, 0.3, 0.4))


PROPS = {"Dumpster": dumpster, "TrashPile": trash_pile, "Crates": crates, "Drums": drums, "VendingMachine": vending,
         "FoodCart": food_cart, "Bench": bench, "UtilityPole": utility_pole, "NoticeBoard": notice_board,
         "Barricade": barricade, "Planters": planters, "PhoneBooth": phone_booth}


if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if a in PROPS] or list(PROPS)
    for i, n in enumerate(names):
        p = Prop(n, 100 + list(PROPS).index(n))
        PROPS[n](p)
        p.done()
