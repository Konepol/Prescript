"""Builds the sample street lamp in Maya with a painted texture, in both detail levels.

Run headless:  mayapy build_lamp.py
Writes Art/Maya/StreetLamp.ma, PrescriptGame/Assets/_Prescript/Models/Props/StreetLamp.fbx, StreetLamp_Paint.png
(detailed) and StreetLamp_Paint_Npc.png (plain). Same parts as the samples scene's code-built lamp: a hexagonal pole on
a base, an arm with a shade and a sodium bulb, a junction box with flyers, and a cable. Its light is a Unity light.
"""
import os

import prescript_kit as kit
import paint_static

OUT = os.path.join(kit.MODELS, "Props")
FBX = os.path.join(OUT, "StreetLamp.fbx")
MA = os.path.join(kit.HERE, "StreetLamp.ma")
ATLAS_JSON = os.path.join(kit.HERE, "StreetLamp_atlas.json")

PAINT = kit.material("M_StreetLampPaint")
kit.material("M_Sodium", (1.0, 0.7, 0.37))

atlas = kit.Atlas(512)
for kind in ("trim", "metal", "paper", "formal"):
    atlas.swatch(kind, kind, px=64)

parts = []


def part(node, kind):
    if kind == "M_Sodium":
        kit.assign(node, kind)
    else:
        kit.paint_faces(node, atlas, kit.swatch_part(kind), PAINT)
    parts.append(node)


part(kit.prism("Base", 6, 0.16, 0.12, 0.35, (0, 0, 0)), "trim")
part(kit.prism("Pole", 6, 0.07, 0.055, 4.3, (0, 0.35, 0)), "metal")
part(kit.box("Arm", (0, 4.55, -0.45), (0.07, 0.07, 1.0), (-10, 0, 0)), "metal")
part(kit.prism("Shade", 6, 0.26, 0.09, 0.2, (0, 4.25, -0.95)), "trim")
part(kit.ball("Bulb", 0.11, (0, 4.24, -0.95)), "M_Sodium")
part(kit.box("JunctionBox", (0, 1.5, -0.1), (0.22, 0.34, 0.12)), "metal")
part(kit.box("Flyer", (0, 1.95, -0.075), (0.18, 0.24, 0.01), (0, 0, 4)), "paper")
part(kit.box("Flyer", (0.05, 2.2, -0.072), (0.14, 0.2, 0.01), (0, 0, -7)), "paper")
part(kit.box("Cable", (0, 4.4, 1.6), (0.025, 0.025, 3.4), (8, 0, 0)), "formal")

os.makedirs(OUT, exist_ok=True)
atlas.save(ATLAS_JSON)
paint_static.paint(ATLAS_JSON, os.path.join(OUT, "StreetLamp_Paint.png"), detail="hero")
paint_static.paint(ATLAS_JSON, os.path.join(OUT, "StreetLamp_Paint_Npc.png"), detail="npc")
kit.export_static(parts, "StreetLamp", FBX, MA)
