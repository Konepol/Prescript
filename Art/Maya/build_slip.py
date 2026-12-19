"""Builds the Prescript slip tied to the dog's collar (P4) in Maya with a painted texture.

Run headless:  mayapy build_slip.py
Writes Art/Maya/CollarSlip.ma, PrescriptGame/Assets/_Prescript/Models/Props/CollarSlip.fbx and CollarSlip_Paint.png.
A small rolled slip tucked under the dog's chin, below the collar where the head hides it from standing height, its end hanging loose with a line of print, tied
round with twine that loops up to the collar, and the Index's gold seal on its front. The origin is where it hangs
from the collar; the dog faces +Z.
"""
import os

import prescript_kit as kit
import paint_static

OUT = os.path.join(kit.MODELS, "Props")
FBX = os.path.join(OUT, "CollarSlip.fbx")
MA = os.path.join(kit.HERE, "CollarSlip.ma")
ATLAS_JSON = os.path.join(kit.HERE, "CollarSlip_atlas.json")

PAINT = kit.material("M_CollarSlipPaint")

atlas = kit.Atlas(256)
for kind in ("paper", "sand", "gold"):
    atlas.swatch(kind, kind, px=32)

parts = []


def part(node, kind):
    kit.paint_faces(node, atlas, kit.swatch_part(kind), PAINT)
    parts.append(node)


ROLL_Y, ROLL_R, ROLL_L = -0.02, 0.012, 0.07
# A small roll, tucked under the chin against the chest, and its loose end hanging down in front.
part(kit.prism("Roll", 8, ROLL_R, ROLL_R, ROLL_L, (ROLL_L / 2, ROLL_Y, 0.0), (0, 0, 90)), "paper")
part(kit.box("End", (0.0, ROLL_Y - 0.022, ROLL_R - 0.001), (0.06, 0.03, 0.003), (-10, 0, 0)), "paper")
# Twine twice round the roll, and up in a loop to the collar.
for x in (-0.021, 0.021):
    part(kit.prism("Twine", 8, ROLL_R + 0.0025, ROLL_R + 0.0025, 0.006, (x + 0.003, ROLL_Y, 0.0), (0, 0, 90)), "sand")
for x in (-0.012, 0.012):
    part(kit.box("TwineLoop", (x * 0.7, (ROLL_Y + ROLL_R) / 2 + 0.008, -0.003), (0.003, abs(ROLL_Y) - ROLL_R + 0.02, 0.003), (-20, 0, -x * 500)), "sand")
# The gold seal on the front, over the twine's knot.
part(kit.prism("Seal", 10, 0.008, 0.0075, 0.003, (0.0, ROLL_Y + 0.002, ROLL_R + 0.003), (90, 0, 0)), "gold")

os.makedirs(OUT, exist_ok=True)
atlas.save(ATLAS_JSON)
paint_static.paint(ATLAS_JSON, os.path.join(OUT, "CollarSlip_Paint.png"), detail="hero")
for p in parts:
    print(p, [round(v / kit.M, 3) for v in kit.mc.exactWorldBoundingBox(p)])
kit.export_static(parts, "CollarSlip", FBX, MA)
print("CollarSlip ->", FBX)
