"""Hwan's bakery, modelled and painted in Maya in the detailed level.

Run headless:  mayapy build_bakery.py
Writes, in PrescriptGame/Assets/_Prescript/Models/Buildings/, Bakery.fbx (the house, the shop inside it and the
fittings that never move) and, as models of their own for what the story moves or opens: BakeryCupboard,
BakeryCupboardDoor, BakeryCurtain, FlourSack and BakeryMailbox. They all share Bakery_Paint.png.

The origin is the middle of the footprint on the ground and the street front faces the game's -Z, as for the other
buildings. Each separate piece is built round its own pivot: the cupboard and the sack on the floor under their
middle, the door on its hinge, the curtain on its rod, the mailbox at the foot of its post.

The sign's words are not painted: the game sets them on the cream board, so they can be translated.
"""
import math
import os
import random

import maya.cmds as mc

import prescript_kit as kit
import paint_static

OUT = os.path.join(kit.MODELS, "Buildings")
NAME = "Bakery"
W, D = 12.0, 18.0                 # street front, depth
F = -D / 2                        # the street wall
SHOP_D = 8.0
SHOP_BACK = F + SHOP_D            # the shop's back wall, with the bakehouse behind it
GH, H = 4.0, 8.6                  # the shop's height, the eaves
WIN_X = (-3.6, 0.0, 3.6)          # the three windows upstairs
WIN_Y, WIN_W, WIN_H = 5.7, 1.2, 1.6
rng = random.Random(7)

atlas = kit.Atlas(2048)
paint = kit.material("M_BakeryPaint")
kit.material("M_WindowWarm", (0.1, 0.1, 0.12))


# ---------------------------------------------------------------- the painted tiles
def stripes(w, h, width=0.5):
    """Canvas in deep green and warm cream stripes, running out from the wall."""
    bands, x, k = [], 0.0, 0
    while x < w:
        if k % 2 == 0:
            bands.append((x, 0.0, min(w, x + width), h, "awning_cream"))
        x += width
        k += 1
    return bands


upper_open = [(x + W / 2 - WIN_W / 2, WIN_Y - GH - WIN_H / 2, x + W / 2 + WIN_W / 2, WIN_Y - GH + WIN_H / 2) for x in WIN_X]
atlas.add("UpperFront", W * 100, (H - GH) * 100, "brick", size_m=[W, H - GH], brick_patches=0, cracks=3,
          features={"openings": upper_open, "ledges": [0.15], "overhangs": [(W / 2 - 1.2, W / 2 + 1.2, WIN_Y - GH - WIN_H / 2 - 0.1)],
                    "posters": [], "bands": [], "painted_signs": []})
atlas.add("UpperSide", SHOP_D * 50, (H - GH) * 50, "brick", size_m=[SHOP_D, H - GH], brick_patches=0, cracks=2,
          features={"openings": [(3.4, 1.0, 4.6, 2.6)], "ledges": [0.15]})
atlas.add("BackSide", 10 * 50, H * 50, "brick", size_m=[10, H], brick_patches=0, cracks=3,
          features={"ledges": [0.6, GH - 0.09], "painted_signs": [(1.0, 5.0, 8.5, 7.6, "ochre")], "openings": [(2.0, 0.1, 3.1, 2.3)]})
atlas.add("BackBack", W * 30, H * 30, "brick", size_m=[W, H], brick_patches=0, cracks=1, features={"ledges": [0.6]})
atlas.add("ShopBack", W * 60, GH * 60, "plaster", size_m=[W, GH], brick_patches=1, cracks=2,
          features={"openings": [(10.6, 0.15, 11.7, 2.3)], "bands": [(0.0, 0.0, W, 1.15, "teal_paint")], "ledges": [1.15]})
atlas.add("ShopSideIn", SHOP_D * 60, GH * 60, "plaster", size_m=[SHOP_D, GH], brick_patches=1, cracks=2,
          features={"bands": [(0.0, 0.0, SHOP_D, 1.15, "teal_paint")], "ledges": [1.15]})
atlas.add("ShopSideOut", SHOP_D * 50, GH * 50, "brick", size_m=[SHOP_D, GH], brick_patches=0, cracks=2,
          features={"ledges": [0.6], "posters": [(1.2, 0.9, 1.8, 1.6), (5.6, 1.0, 6.1, 1.7)]})
atlas.add("Awning", W * 70, 2.4 * 70, "awning_green", size_m=[W, 2.4], brick_patches=0, cracks=0, fabric=True,
          features={"bands": stripes(W, 2.4)})
for kind in ("concrete_dark", "trim", "metal", "glass", "wood", "teal_paint", "paper", "ochre", "brick", "plaster",
             "canvas", "bread", "leaf", "rust", "sand"):
    atlas.swatch(kind, kind)

parts = []


def part(node, kind):
    """A small part painted in one material's three tones, or glowing."""
    if kind == "M_WindowWarm":
        kit.assign(node, kind)
    else:
        kit.paint_faces(node, atlas, kit.swatch_part(kind), paint)
    parts.append(node)
    return node


def cube(name, kind, c, size, rot=(0, 0, 0)):
    return part(kit.box(name, c, size, rot), kind)


def walled(name, c, size, faces):
    """A box whose faces take tiles by the way they face; anything not named is plain dark concrete."""
    node = kit.box(name, c, size)
    kit.paint_faces(node, atlas, lambda where: faces.get(where, ("concrete_dark", "side" if where not in ("top", "bottom") else where)), paint)
    parts.append(node)
    return node


def loaf(name, c, length, r, yaw=0.0, kind="bread"):
    """A loaf: a squashed ball, long and a little flat."""
    node = kit.ball(name, 1.0, (0, 0, 0), sides=8, rows=5)
    mc.xform(node, scale=(r * 1.0, r * 0.75, length / 2), worldSpace=True)
    mc.xform(node, rotation=(0, -yaw, 0), translation=kit.to_maya(c), worldSpace=True)
    mc.makeIdentity(node, apply=True, translate=True, rotate=True, scale=True)
    return part(node, kind)


def export(name, nodes):
    kit.export_static(nodes, name, os.path.join(OUT, name + ".fbx"), os.path.join(kit.HERE, name + ".ma"))
    mc.delete(name)


# ---------------------------------------------------------------- the pieces the story moves, each round its pivot
def piece(build):
    global parts
    keep, parts = parts, []
    build()
    built, parts = parts, keep
    return built


def cupboard():
    # A tall dresser behind the counter: carcass on the floor, open in front for the two doors.
    cube("CupBack", "wood", (0, 1.0, 0.27), (1.3, 2.0, 0.06))
    for x in (-0.62, 0.62):
        cube("CupSide", "wood", (x, 1.0, 0), (0.06, 2.0, 0.6))
    cube("CupTop", "wood", (0, 2.03, -0.02), (1.42, 0.08, 0.68))
    cube("CupCornice", "trim", (0, 2.1, -0.04), (1.5, 0.06, 0.72))
    cube("CupPlinth", "trim", (0, 0.06, -0.02), (1.3, 0.12, 0.62))
    for y in (0.7, 1.35):
        cube("CupShelf", "wood", (0, y, 0), (1.2, 0.04, 0.54))
    for k in range(3):                                   # flour tins and a stack of tins inside
        part(kit.prism("Tin", 8, 0.1, 0.1, 0.24, (-0.35 + k * 0.33, 0.72, 0.05)), "metal")


def cupboard_door():
    # One door, 0.62 wide, hinged at its own origin and reaching along +X; the game mirrors it for the other.
    cube("DoorPanel", "teal_paint", (0.31, 1.0, 0), (0.6, 1.9, 0.04))
    cube("DoorInset", "wood", (0.31, 1.15, -0.025), (0.44, 1.1, 0.02))
    cube("DoorKnob", "metal", (0.54, 1.0, -0.05), (0.04, 0.08, 0.04))


def curtain():
    # The storeroom curtain: a rod and the cloth hanging from it, gathered in folds.
    cube("Rod", "metal", (0, 0, 0), (1.4, 0.04, 0.04))
    for k in range(7):
        x = -0.6 + k * 0.2
        cube("Fold", "ochre" if k % 2 == 0 else "canvas", (x, -1.05, 0.02 * (k % 2)), (0.21, 2.1, 0.03))


def flour_sack():
    # A tied sack slumped on the floor.
    sack = kit.ball("Sack", 1.0, (0, 0, 0), sides=8, rows=6)
    mc.xform(sack, scale=(0.4, 0.33, 0.3), worldSpace=True)
    mc.xform(sack, translation=kit.to_maya((0, 0.3, 0)), worldSpace=True)
    mc.makeIdentity(sack, apply=True, translate=True, rotate=True, scale=True)
    part(sack, "canvas")
    part(kit.prism("Neck", 6, 0.12, 0.06, 0.16, (0, 0.58, 0)), "canvas")
    part(kit.prism("Tie", 6, 0.08, 0.08, 0.04, (0, 0.6, 0)), "trim")
    cube("Stencil", "paper", (0, 0.32, -0.3), (0.34, 0.2, 0.02))


def mailbox():
    # The bakery's mailbox on an iron post, its slot to the street.
    part(kit.prism("Post", 6, 0.05, 0.05, 1.0, (0, 0, 0)), "metal")
    cube("Box", "teal_paint", (0, 1.22, 0), (0.46, 0.44, 0.32))
    cube("Lid", "trim", (0, 1.46, 0), (0.5, 0.05, 0.36))
    cube("Slot", "glass", (0, 1.3, -0.165), (0.3, 0.04, 0.01))
    cube("NamePlate", "paper", (0, 1.12, -0.165), (0.22, 0.08, 0.01))


# ---------------------------------------------------------------- the house
def house():
    # The upper storey over the shop, the bakehouse behind it, the shop's side walls and floor.
    walled("Upper", (0, (GH + H) / 2, (F + SHOP_BACK) / 2), (W, H - GH, SHOP_D),
           {"front": "UpperFront", "left": "UpperSide", "right": "UpperSide", "top": ("concrete_dark", "top"),
            "bottom": ("plaster", "bottom"), "back": ("brick", "side")})
    walled("Bakehouse", (0, H / 2, (SHOP_BACK + D / 2) / 2), (W, H, D / 2 - SHOP_BACK),
           {"front": "ShopBack", "left": "BackSide", "right": "BackSide", "back": "BackBack", "top": ("concrete_dark", "top")})
    for side in (-1, 1):
        walled("ShopWall", (side * (W / 2 - 0.15), GH / 2, (F + SHOP_BACK) / 2), (0.3, GH, SHOP_D),
               {("left" if side < 0 else "right"): "ShopSideOut", ("right" if side < 0 else "left"): "ShopSideIn",
                "front": ("teal_paint", "side")})
    cube("Floor", "wood", (0, 0.075, (F + SHOP_BACK) / 2), (W - 0.6, 0.15, SHOP_D))
    for z in range(8):                                   # boards
        cube("Board", "trim", (0, 0.151, F + 0.5 + z), (W - 0.6, 0.004, 0.03))
    # Roof: parapet, coping, the oven's chimney and a vent.
    cube("Parapet", "concrete_dark", (0, H + 0.25, 0), (W + 0.2, 0.5, D + 0.2))
    cube("Coping", "trim", (0, H + 0.52, 0), (W + 0.32, 0.08, D + 0.32))
    cube("Cornice", "trim", (0, H - 0.2, F - 0.08), (W + 0.3, 0.22, 0.2))
    cube("Chimney", "brick", (3.4, H + 1.6, 5.0), (1.1, 3.2, 1.1))
    cube("ChimneyCap", "concrete_dark", (3.4, H + 3.25, 5.0), (1.3, 0.12, 1.3))
    for x in (3.15, 3.65):
        part(kit.prism("Pot", 8, 0.13, 0.11, 0.5, (x, H + 3.3, 5.0)), "rust")
    part(kit.prism("Vent", 8, 0.18, 0.18, 0.8, (-3.0, H, 2.0)), "metal")
    cube("VentCap", "metal", (-3.0, H + 0.85, 2.0), (0.5, 0.06, 0.5))
    # A drainpipe down the corner.
    part(kit.prism("Drain", 6, 0.07, 0.07, H, (-W / 2 + 0.12, 0, F - 0.1)), "metal")


def shopfront():
    z = F
    # Pilasters and the header, painted shop-green.
    for x in (-W / 2 + 0.3, W / 2 - 0.3):
        cube("Pilaster", "teal_paint", (x, 1.5, z - 0.12), (0.55, 3.0, 0.26))
        cube("Capital", "trim", (x, 3.0, z - 0.16), (0.65, 0.14, 0.34))
        cube("PilasterFoot", "concrete_dark", (x, 0.15, z - 0.14), (0.62, 0.3, 0.3))
    cube("Header", "teal_paint", (0, 3.45, z + 0.15), (W, 1.1, 0.3))
    cube("Fascia", "paper", (0, 3.45, z - 0.07), (W - 1.4, 0.72, 0.08))      # the words go here in the game
    for y in (3.06, 3.84):
        cube("FasciaRail", "trim", (0, y, z - 0.1), (W - 1.3, 0.07, 0.14))
    # Two display windows, open so the bread and the warm room show through.
    for side in (-1, 1):
        x0, x1 = side * 1.35, side * (W / 2 - 0.58)
        cx, ww = (x0 + x1) / 2, abs(x1 - x0)
        cube("Riser", "teal_paint", (cx, 0.35, z + 0.12), (ww, 0.7, 0.24))
        cube("RiserPanel", "wood", (cx, 0.36, z - 0.005), (ww - 0.4, 0.46, 0.02))
        cube("Sill", "trim", (cx, 0.73, z - 0.02), (ww + 0.1, 0.07, 0.34))
        cube("Transom", "teal_paint", (cx, 2.32, z + 0.05), (ww, 0.08, 0.1))
        cube("WinHead", "teal_paint", (cx, 2.92, z + 0.05), (ww, 0.16, 0.12))
        for k in range(4):                               # glazing bars
            cube("Mullion", "teal_paint", (x0 + side * k * ww / 3, 1.82, z + 0.05), (0.07, 2.2, 0.09))
        for k in range(3):                               # small panes along the top light
            cube("TopPane", "glass", (cx - ww / 3 + k * ww / 3, 2.62, z + 0.07), (ww / 3 - 0.08, 0.5, 0.02))
        # Inside the window: two shelves of bread.
        for y, n in ((0.95, 6), (1.45, 5)):
            cube("DisplayShelf", "wood", (cx, y, z + 0.5), (ww - 0.2, 0.05, 0.55))
            for i in range(n):
                lx = cx - (ww - 0.6) / 2 + i * (ww - 0.6) / max(1, n - 1)
                loaf("DisplayLoaf", (lx + rng.uniform(-0.05, 0.05), y + 0.1, z + 0.5 + rng.uniform(-0.1, 0.1)),
                     rng.uniform(0.3, 0.42), rng.uniform(0.09, 0.12), rng.uniform(-30, 30))
    # The door: frame, transom, and two leaves standing open into the shop.
    for x in (-1.32, 1.32):
        cube("DoorPost", "teal_paint", (x, 1.4, z + 0.05), (0.12, 2.8, 0.14))
    cube("DoorHead", "teal_paint", (0, 2.66, z + 0.05), (2.7, 0.12, 0.14))
    cube("DoorLight", "M_WindowWarm", (0, 2.82, z + 0.08), (2.4, 0.2, 0.02))
    for side in (-1, 1):
        hx = side * 1.26
        cube("DoorLeaf", "teal_paint", (hx, 1.35, z + 0.75), (0.05, 2.45, 1.2), (0, side * 8, 0))
        cube("DoorGlass", "glass", (hx - side * 0.03, 1.75, z + 0.75), (0.02, 1.2, 0.8), (0, side * 8, 0))
    cube("Step", "concrete_dark", (0, 0.08, z - 0.3), (2.8, 0.16, 0.6))
    # The awning, striped, sloping out over the pavement for shade, on two iron arms.
    kit.paint_faces(kit.box("Awning", (0, 2.72, z - 1.1), (W - 0.2, 0.05, 2.3), (-15, 0, 0)), atlas, lambda where: "Awning", paint)
    parts.append("Awning")
    kit.paint_faces(kit.box("Valance", (0, 2.25, z - 2.21), (W - 0.2, 0.32, 0.03)), atlas, lambda where: "Awning", paint)
    parts.append("Valance")
    # Each arm braces the awning from below: from a plate on the wall, above head height, up to the underside of the
    # awning's front edge, so it holds the awning up instead of hanging in the air beneath it.
    foot_y, foot_z = 2.05, z - 0.04
    tip_z = z - 2.1
    tip_y = 2.72 + (tip_z - (z - 1.1)) * math.tan(math.radians(15)) - 0.03
    run, rise = foot_z - tip_z, tip_y - foot_y
    arm = math.hypot(run, rise)
    for x in (-W / 2 + 0.25, W / 2 - 0.25):
        cube("AwningArm", "metal", (x, (foot_y + tip_y) / 2, (foot_z + tip_z) / 2), (0.04, 0.04, arm), (math.degrees(math.atan2(rise, run)), 0, 0))
        cube("ArmPlate", "metal", (x, foot_y, z - 0.03), (0.1, 0.16, 0.04))
        cube("AwningRail", "metal", (x, 2.9, z - 0.05), (0.1, 0.1, 0.1))
    # A bracket sign at the corner: an iron arm, a board, and a loaf carved on top.
    cube("SignArm", "metal", (W / 2 - 0.3, 3.95, z - 0.75), (0.05, 0.05, 1.3))
    cube("SignStay", "metal", (W / 2 - 0.3, 3.7, z - 0.4), (0.03, 0.03, 0.8), (40, 0, 0))
    for dz in (-0.35, -1.15):
        cube("SignChain", "metal", (W / 2 - 0.3, 3.8, z + dz - 0.12), (0.015, 0.3, 0.015))
    cube("SignBoard", "ochre", (W / 2 - 0.3, 3.3, z - 0.87), (0.1, 0.62, 0.95))
    cube("SignBorder", "trim", (W / 2 - 0.3, 3.3, z - 0.87), (0.07, 0.68, 1.01))
    loaf("SignLoaf", (W / 2 - 0.3, 3.72, z - 0.87), 0.7, 0.16, 90.0)


def upstairs():
    z = F
    for i, x in enumerate(WIN_X):
        kind = "M_WindowWarm" if i == 0 else "glass"
        cube("Window", kind, (x, WIN_Y, z - 0.01), (WIN_W, WIN_H, 0.05))
        cube("Sill", "trim", (x, WIN_Y - WIN_H / 2 - 0.07, z - 0.1), (WIN_W + 0.25, 0.1, 0.22))
        cube("Lintel", "trim", (x, WIN_Y + WIN_H / 2 + 0.07, z - 0.06), (WIN_W + 0.2, 0.12, 0.14))
        cube("Mullion", "trim", (x, WIN_Y, z - 0.04), (0.06, WIN_H, 0.05))
        cube("Transom", "trim", (x, WIN_Y + 0.35, z - 0.04), (WIN_W, 0.05, 0.05))
    # The middle window opens onto a narrow balcony with a flower box; the right one has shutters.
    cube("Balcony", "concrete_dark", (0, WIN_Y - WIN_H / 2 - 0.12, z - 0.45), (2.4, 0.12, 0.8))
    for k in range(9):
        cube("Baluster", "metal", (-1.15 + k * 0.2875, WIN_Y - WIN_H / 2 + 0.38, z - 0.83), (0.03, 0.88, 0.03))
    cube("Railing", "metal", (0, WIN_Y - WIN_H / 2 + 0.84, z - 0.83), (2.4, 0.05, 0.05))
    for x in (-1.2, 1.2):
        cube("RailSide", "metal", (x, WIN_Y - WIN_H / 2 + 0.84, z - 0.45), (0.05, 0.05, 0.8))
    cube("FlowerBox", "wood", (0, WIN_Y - WIN_H / 2 + 0.05, z - 0.7), (1.2, 0.22, 0.22))
    for k in range(5):
        part(kit.ball("Leaves", 0.13, (-0.45 + k * 0.22, WIN_Y - WIN_H / 2 + 0.22, z - 0.7), sides=6, rows=4), "leaf")
    for side in (-1, 1):
        sx = WIN_X[2] + side * (WIN_W / 2 + 0.3)
        cube("Shutter", "teal_paint", (sx, WIN_Y, z - 0.07), (0.56, WIN_H, 0.05))
        for k in range(7):
            cube("Louvre", "trim", (sx, WIN_Y - WIN_H * 0.42 + k * WIN_H * 0.14, z - 0.1), (0.48, 0.03, 0.02))
    # A lamp bracket over the door, lit at night.
    cube("LampArm", "metal", (-2.0, 3.98, z - 0.2), (0.04, 0.04, 0.4))
    part(kit.prism("LampShade", 6, 0.16, 0.05, 0.18, (-2.0, 3.72, z - 0.38)), "teal_paint")
    part(kit.ball("LampBulb", 0.07, (-2.0, 3.7, z - 0.38), sides=6, rows=4), "M_WindowWarm")


def inside():
    # The counter: a long wooden counter with a worn top, baskets of bread and the till.
    cz = -4.3
    cube("Counter", "wood", (0, 0.15 + 0.5, cz), (6.0, 1.0, 0.9))
    cube("CounterKick", "trim", (0, 0.22, cz - 0.42), (6.0, 0.14, 0.06))
    for k in range(5):
        cube("CounterPanel", "teal_paint", (-2.4 + k * 1.2, 0.68, cz - 0.455), (1.0, 0.7, 0.02))
    cube("CounterTop", "sand", (0, 1.18, cz), (6.1, 0.06, 1.0))
    for x in (-2.0, 1.2):
        part(kit.prism("Basket", 8, 0.32, 0.38, 0.18, (x, 1.21, cz - 0.05)), "wood")
        for i in range(4):
            loaf("BasketLoaf", (x + rng.uniform(-0.15, 0.15), 1.42, cz - 0.05 + rng.uniform(-0.12, 0.12)), 0.34, 0.1, rng.uniform(0, 180))
    cube("Till", "metal", (2.4, 1.36, cz + 0.1), (0.5, 0.3, 0.4))
    cube("TillTop", "trim", (2.4, 1.56, cz + 0.2), (0.44, 0.14, 0.2), (-20, 0, 0))
    cube("Scale", "metal", (-0.4, 1.26, cz), (0.3, 0.1, 0.3))
    cube("ScalePan", "metal", (-0.4, 1.36, cz), (0.36, 0.02, 0.36))
    # The racks along the back wall, three shelves of loaves; the storeroom door at the right end stays clear.
    rz = SHOP_BACK - 0.35
    for x in (-4.6, -1.5, 1.5, 4.4):
        cube("RackPost", "metal", (x, 1.25, rz), (0.05, 2.2, 0.5))
    for y in (0.75, 1.35, 1.95):
        cube("RackShelf", "metal", (-0.1, y, rz), (9.1, 0.04, 0.55))
        x = -4.4
        while x < 4.2:
            loaf("RackLoaf", (x, y + 0.1, rz + rng.uniform(-0.12, 0.12)), rng.uniform(0.3, 0.45), rng.uniform(0.09, 0.13), rng.uniform(-25, 25))
            x += rng.uniform(0.42, 0.6)
    cube("RackTop", "wood", (-0.1, 2.38, rz), (9.2, 0.05, 0.6))
    for i in range(3):                                   # bread boards and a sack leaning on top
        cube("Tray", "wood", (-3.5 + i * 2.8, 2.45, rz), (1.0, 0.04, 0.5))
    # A price board on the left wall, two pendant lamps over the counter.
    cube("PriceBoard", "trim", (-W / 2 + 0.33, 2.3, -5.0), (0.04, 0.9, 1.4))
    cube("PriceSheet", "paper", (-W / 2 + 0.36, 2.3, -5.0), (0.02, 0.76, 1.24))
    for x in (-2.0, 2.0):
        cube("LampCord", "metal", (x, 3.6, cz), (0.015, 0.8, 0.015))
        part(kit.prism("Shade", 8, 0.32, 0.08, 0.26, (x, 2.95, cz)), "teal_paint")
        part(kit.ball("Bulb", 0.09, (x, 2.98, cz), sides=6, rows=4), "M_WindowWarm")
    # By the storeroom door: a stool and a peel leaning on the wall.
    part(kit.prism("Stool", 8, 0.18, 0.2, 0.6, (3.6, 0.15, -2.4)), "wood")
    cube("Peel", "wood", (5.6, 1.1, SHOP_BACK - 0.1), (0.4, 2.0, 0.03), (0, 0, 8))


def build():
    mc.file(new=True, force=True)
    kit.material("M_BakeryPaint")
    kit.material("M_WindowWarm", (0.1, 0.1, 0.12))
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("BakeryCupboard", cupboard), ("BakeryCupboardDoor", cupboard_door), ("BakeryCurtain", curtain),
                     ("FlourSack", flour_sack), ("BakeryMailbox", mailbox)):
        export(name, piece(fn))
    house()
    shopfront()
    upstairs()
    inside()
    js = os.path.join(kit.HERE, NAME + "_atlas.json")
    atlas.save(js)
    paint_static.paint(js, os.path.join(OUT, NAME + "_Paint.png"), detail="hero", seed=17)
    kit.export_static(parts, NAME, os.path.join(OUT, NAME + ".fbx"), os.path.join(kit.HERE, NAME + ".ma"))


if __name__ == "__main__":
    build()
