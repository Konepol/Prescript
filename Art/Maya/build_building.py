"""Builds the sample Backstreets building in Maya with a painted texture, in both detail levels.

Run headless:  mayapy build_building.py
Writes Art/Maya/Building.ma, PrescriptGame/Assets/_Prescript/Models/Buildings/Building.fbx, and two textures beside it:
Building_Paint.png (the detailed level) and Building_Paint_Npc.png (the plain level).

Same parts and sizes as the samples scene's code-built building: a three-storey block with a shuttered shop, a lit
door, framed windows, a balcony with laundry, AC units, a drainpipe, cables, a neon sign and a water tank. The origin
is the middle of its footprint on the ground; the street front faces the game's -Z.
"""
import os

import prescript_kit as kit
import paint_static

W, D, H = 7.0, 5.0, 9.6
FRONT = -D * 0.5
OUT = os.path.join(kit.MODELS, "Buildings")
FBX = os.path.join(OUT, "Building.fbx")
MA = os.path.join(kit.HERE, "Building.ma")
ATLAS_JSON = os.path.join(kit.HERE, "Building_atlas.json")

PAINT = kit.material("M_BuildingPaint")
GLOW = {m: kit.material(m, (0.1, 0.1, 0.12)) for m in ("M_WindowWarm", "M_WindowTeal", "M_NeonTeal")}


def fl(x):
    """A front-wall x (the game's x) as metres from the wall's left edge, seen from the street."""
    return x + W * 0.5


# ---------------------------------------------------------------- what the front wall has on it, for the painter
windows = [(x, y) for y in (4.7, 7.9) for x in (-2.3, 0.0, 2.3)]
openings = [(fl(x - 0.55), y - 0.75, fl(x + 0.55), y + 0.75) for x, y in windows]
openings += [(fl(-1.2 - 1.7), 0.15, fl(-1.2 + 1.7), 2.55),       # the shop's shutter
             (fl(2.2 - 0.55), 0.1, fl(2.2 + 0.55), 2.3)]          # the door
front_features = {
    "ledges": [0.6, 3.2 - 0.09, 6.4 - 0.09],
    "openings": openings,
    "overhangs": [(fl(-1.2 - 1.95), fl(-1.2 + 1.95), 2.85),      # awning
                  (fl(2.3 - 1.1), fl(2.3 + 1.1), 3.67),            # balcony
                  (fl(-2.3 - 0.45), fl(-2.3 + 0.45), 6.58),        # AC units
                  (fl(-0.45), fl(0.45), 3.48)],
    "posters": [(fl(0.58), 1.0, fl(1.25), 1.75), (fl(2.85), 1.15, fl(3.3), 1.7)],
}

atlas = kit.Atlas(2048)
atlas.add("WallFront", W * 100, H * 100, "concrete", size_m=[W, H], features=front_features, brick_patches=2, cracks=5)
atlas.add("WallSide", D * 100, H * 100, "concrete", size_m=[D, H], features={"ledges": [0.6, 3.11, 6.31]}, brick_patches=1, cracks=3)
atlas.add("WallBack", W * 50, H * 50, "concrete", size_m=[W, H], features={"ledges": [0.6, 3.11, 6.31]}, brick_patches=1, cracks=2)
for kind in ("concrete_dark", "trim", "metal", "shutter", "rust", "crimson", "paper", "shawl", "coat", "formal", "glass"):
    atlas.swatch(kind, kind)

parts = []


def part(node, kind):
    """Paint a part with one material's three tones, or give it a glowing material of the game's."""
    if kind in GLOW:
        kit.assign(node, kind)
    else:
        kit.paint_faces(node, atlas, kit.swatch_part(kind), PAINT)
    parts.append(node)


def cube(name, kind, centre, size, rot=(0, 0, 0)):
    part(kit.box(name, centre, size, rot), kind)


# ---------------------------------------------------------------- the block
block = kit.box("Block", (0, H * 0.5, 0), (W, H, D))
walls = {"front": "WallFront", "back": "WallBack", "left": "WallSide", "right": "WallSide",
         "top": ("concrete_dark", "top"), "bottom": ("concrete_dark", "bottom")}
kit.paint_faces(block, atlas, lambda where: walls[where], PAINT)
parts.append(block)
cube("Plinth", "concrete_dark", (0, 0.3, 0), (W + 0.1, 0.6, D + 0.1))
for y in (3.2, 6.4):
    cube("Ledge", "trim", (0, y, 0), (W + 0.3, 0.18, D + 0.3))
cube("Parapet", "concrete_dark", (0, H + 0.25, 0), (W + 0.2, 0.5, D + 0.2))

# ---------------------------------------------------------------- the shop: shutter with ribs, awning, lit door
cube("Shutter", "shutter", (-1.2, 1.35, FRONT - 0.02), (3.4, 2.4, 0.08))
for i in range(8):
    cube("Rib", "metal", (-1.2, 0.35 + i * 0.3, FRONT - 0.07), (3.4, 0.05, 0.04))
cube("ShutterBox", "metal", (-1.2, 2.68, FRONT - 0.15), (3.6, 0.3, 0.3))
cube("Awning", "crimson", (-1.2, 2.95, FRONT - 0.6), (3.9, 0.08, 1.2), (-16, 0, 0))
cube("Door", "M_WindowWarm", (2.2, 1.2, FRONT - 0.01), (1.1, 2.2, 0.06))
cube("DoorFrame", "trim", (2.2, 2.38, FRONT - 0.06), (1.35, 0.16, 0.12))

# ---------------------------------------------------------------- upper floors: two lit windows, one TV glow, the rest dark
glass = ["M_WindowWarm", "glass", "glass", "M_WindowTeal", "glass", "M_WindowWarm"]
for (x, y), g in zip(windows, glass):
    cube("Window", g, (x, y, FRONT - 0.01), (1.1, 1.5, 0.05))
    cube("Sill", "trim", (x, y - 0.82, FRONT - 0.1), (1.35, 0.1, 0.22))
    cube("Lintel", "trim", (x, y + 0.82, FRONT - 0.06), (1.3, 0.12, 0.14))
    cube("Mullion", "trim", (x, y, FRONT - 0.04), (0.06, 1.5, 0.05))

# ---------------------------------------------------------------- balcony, laundry
cube("Balcony", "concrete_dark", (2.3, 3.75, FRONT - 0.55), (2.2, 0.16, 1.1))
for i in range(9):
    cube("Rail", "metal", (1.25 + i * 0.26, 4.15, FRONT - 1.07), (0.035, 0.8, 0.035))
cube("RailTop", "metal", (2.3, 4.56, FRONT - 1.07), (2.2, 0.06, 0.06))
cube("Line", "trim", (2.3, 5.5, FRONT - 1.0), (2.1, 0.02, 0.02))
for i, cloth in enumerate(("shawl", "paper", "coat")):
    cube("Laundry", cloth, (1.6 + i * 0.65, 5.18 - i * 0.05, FRONT - 1.0), (0.45, 0.62 + i * 0.08, 0.03), (0, 0, i * 3 - 3))

# ---------------------------------------------------------------- AC units, drainpipe, cables
for px, py in ((-2.3, 6.85), (0.0, 3.75)):
    cube("AC", "metal", (px, py, FRONT - 0.3), (0.9, 0.55, 0.55))
    part(kit.prism("Fan", 8, 0.2, 0.2, 0.03, (px, py, FRONT - 0.58), (90, 0, 0)), "concrete_dark")
part(kit.prism("Drainpipe", 6, 0.07, 0.07, H + 0.2, (-W * 0.5 + 0.2, 0, FRONT - 0.1)), "metal")
for i in range(3):
    cube("Cable", "formal", (1.0 + i * 0.4, H - 0.6 - i * 0.25, FRONT - 0.08), (0.025, 1.6 + i * 0.5, 0.025), (0, 0, 8 - i * 6))

# ---------------------------------------------------------------- hanging neon sign, roof water tank
cube("SignArm", "metal", (-3.0, 5.6, FRONT - 0.5), (0.06, 0.06, 1.0))
cube("Sign", "trim", (-3.0, 4.9, FRONT - 0.95), (0.12, 1.4, 0.6))
cube("Neon", "M_NeonTeal", (-3.0, 4.9, FRONT - 0.95), (0.14, 1.2, 0.12))
tank = (1.8, H + 0.5, 0.8)
for i in range(4):
    cube("TankLeg", "metal", (tank[0] + (-0.45 if i % 2 == 0 else 0.45), tank[1] + 0.35, tank[2] + (-0.45 if i < 2 else 0.45)), (0.08, 0.7, 0.08))
part(kit.prism("Tank", 8, 0.75, 0.75, 1.2, (tank[0], tank[1] + 0.7, tank[2])), "rust")
part(kit.prism("TankLid", 8, 0.75, 0.2, 0.3, (tank[0], tank[1] + 1.9, tank[2])), "rust")

# ---------------------------------------------------------------- paint both levels, then one model out to the game
os.makedirs(OUT, exist_ok=True)
atlas.save(ATLAS_JSON)
paint_static.paint(ATLAS_JSON, os.path.join(OUT, "Building_Paint.png"), detail="hero")
paint_static.paint(ATLAS_JSON, os.path.join(OUT, "Building_Paint_Npc.png"), detail="npc")
kit.export_static(parts, "Building", FBX, MA)
