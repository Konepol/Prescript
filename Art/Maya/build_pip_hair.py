"""Builds Pip's hair in Maya: one smooth hair mass plus a layered fringe, clean quads, and exports it for Unity.

Run headless:  mayapy build_pip_hair.py
Writes Art/Maya/HairPip.ma (open it in Maya to edit by hand) and
PrescriptGame/Assets/_Prescript/Models/Hair/HairPip.fbx (what the game uses).

Units are centimetres around the head's pivot: +Y up, +Z toward the face. The skull is a ball of radius 16
scaled (0.95, 1.05, 0.98); the blindfold sits across the brow, about y = 1 to 5.
"""
import math
import os

import maya.standalone

maya.standalone.initialize(name="python")
import maya.cmds as mc
import maya.api.OpenMaya as om

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
FBX = os.path.join(ROOT, "PrescriptGame", "Assets", "_Prescript", "Models", "Hair", "HairPip.fbx")
MA = os.path.join(HERE, "HairPip.ma")

CENTRE = om.MVector(0.0, 1.2, -1.0)
RADIUS = 18.4


def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def point(theta, phi, r):
    """theta: 0 at the crown, 90 at the head's equator. phi: 0 at the face, +90 at the head's left."""
    t, p = math.radians(theta), math.radians(phi)
    return CENTRE + om.MVector(math.sin(t) * math.sin(p), math.cos(t), math.sin(t) * math.cos(p)) * r


def shell(name, cols, rows, phi_from, phi_to, theta_at, radius_at, closed, crown_theta=0.0, lip=1.2):
    """A cap of quads: cols around, rows from crown_theta down to the hem. theta_at(j, phi) gives each column's
    hem; radius_at(t, j, phi) the radius at fraction t of the way down. A lip folds the hem inward so the edge
    has thickness. With crown_theta 0 the top closes on a pole (one triangle fan)."""
    verts, faces = [], []
    ring_cols = cols if closed else cols + 1
    pole = crown_theta <= 0.0
    if pole:
        verts.append(point(0.0, 0.0, radius_at(0.0, 0, 0.0)))
    grid = []
    for i in range(1, rows + 1) if pole else range(rows + 1):
        row = []
        for j in range(ring_cols):
            phi = phi_from + (phi_to - phi_from) * j / cols
            t = i / float(rows)
            hem = theta_at(j, phi)
            theta = crown_theta + (hem - crown_theta) * t
            row.append(len(verts))
            verts.append(point(theta, phi, radius_at(t, j, phi)))
        grid.append(row)
    # the lip: one more ring, pulled in toward the skull and a little up
    lip_row = []
    for j in range(ring_cols):
        phi = phi_from + (phi_to - phi_from) * j / cols
        hem = theta_at(j, phi)
        p = point(hem - 2.0, phi, radius_at(1.0, j, phi) - lip)
        lip_row.append(len(verts))
        verts.append(p)
    grid.append(lip_row)

    def quad(a, b, c, d):
        faces.append([a, b, c, d])

    span = cols if closed else cols
    if pole:
        for j in range(span):
            faces.append([0, grid[0][(j + 1) % ring_cols], grid[0][j]])
    for i in range(len(grid) - 1):
        for j in range(span):
            j1 = (j + 1) % ring_cols
            quad(grid[i][j], grid[i][j1], grid[i + 1][j1], grid[i + 1][j])

    counts = [len(f) for f in faces]
    conn = [v for f in faces for v in f]
    pts = om.MPointArray([om.MPoint(v) for v in verts])
    fn = om.MFnMesh()
    obj = fn.create(pts, counts, conn)
    node = om.MFnDependencyNode(obj).name()
    node = mc.rename(node, name)
    mc.polySoftEdge(node, angle=180, constructionHistory=False)
    return node


# ---- the main mass: crown, sides and back, the hem cut into pointed locks ----
MASS_COLS = 32


def mass_hem(j, phi):
    a = math.cos(math.radians(phi))                 # 1 at the face, -1 at the nape
    base = 76.0 + (1 - a) * 0.5 * 40.0               # hairline at the brow, down past the ears, to the nape
    base += 6.0 * smooth(0.2, 1.0, -a)               # a little longer at the nape
    tip = 15.0 if j % 2 == 0 else -3.0              # every other column ends in a point: the locks
    tip *= 0.4 + 0.6 * smooth(-0.3, 0.6, -a) + 0.3 * smooth(0.6, 1.0, a)
    return base + tip


def mass_radius(t, j, phi):
    r = RADIUS * (1.0 + 0.08 * math.sin(math.pi * min(t * 1.3, 1.0)))   # fuller at the sides of the crown
    if j % 2 == 0:
        r *= 1.0 + 0.11 * t * t                     # lock tips flick out
    else:
        r *= 1.0 - 0.015 * t * t                    # notches between locks tuck in
    return r


mass = shell("HairPip_Mass", MASS_COLS, 9, 0.0, 360.0, mass_hem, mass_radius, closed=True)

# ---- the fringe: seven chunky bangs over the blindfold, layered on the mass, on their own bone in game ----
BANG_COLS = 14


def bang_hem(j, phi):
    a = abs(phi) / 62.0                             # 0 at the middle, 1 at the temples
    base = 92.0 - 8.0 * a                           # middle bangs longest, over the blindfold
    tip = 12.0 if j % 2 == 1 else -4.0
    return base + tip * (1.0 - 0.3 * a)


def bang_radius(t, j, phi):
    r = RADIUS + 0.9 + 0.6 * math.sin(math.pi * t)  # sits over the mass, bowed out a touch
    if j % 2 == 1:
        r -= 0.8 * t * t                            # tips curve in toward the face
    return r


bangs = shell("HairPip_Bangs", BANG_COLS, 7, -62.0, 62.0, bang_hem, bang_radius, closed=False, crown_theta=24.0, lip=0.9)

for node in (mass, bangs):
    mc.polySmooth(node, divisions=1, keepBorder=True, constructionHistory=False)
    mc.polySoftEdge(node, angle=180, constructionHistory=False)
    # Faces must point away from the skull: test them and flip the whole piece if they point in.
    sel = om.MSelectionList(); sel.add(node)
    fn = om.MFnMesh(sel.getDagPath(0))
    out = 0.0
    for f in range(fn.numPolygons):
        ids = fn.getPolygonVertices(f)
        c = sum((om.MVector(fn.getPoint(i)) for i in ids), om.MVector()) / len(ids)
        out += fn.getPolygonNormal(f) * (c - CENTRE)
    if out < 0:
        mc.polyNormal(node, normalMode=0, userNormalMode=0, constructionHistory=False)
    print(node, "faced", "out" if out >= 0 else "in, flipped")

for node in (mass, bangs):
    print(node, "faces", mc.polyEvaluate(node, face=True), "verts", mc.polyEvaluate(node, vertex=True))

mc.file(rename=MA)
mc.file(save=True, type="mayaAscii")

os.makedirs(os.path.dirname(FBX), exist_ok=True)
mc.loadPlugin("fbxmaya", quiet=True)
mc.select([mass, bangs])
mel = __import__("maya.mel", fromlist=["eval"])
mel.eval("FBXResetExport")
mel.eval("FBXExportSmoothingGroups -v true")
mel.eval("FBXExportUpAxis y")
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
print("WROTE", FBX)
