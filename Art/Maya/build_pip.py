"""Builds Pip in Maya: the body, suit, gloves and high-collared cape as one connected model on the game's skeleton,
plus the blindfold as its own piece (it comes off at dusk). Hair is HairPip.fbx; the sword stays a Unity piece.

Run headless:  mayapy build_pip.py
Writes Art/Maya/Pip.ma (open it in Maya to edit by hand) and PrescriptGame/Assets/_Prescript/Models/Characters/Pip.fbx.

Units are centimetres, feet on the ground at the origin, +Y up, +Z the way Pip faces. Unity mirrors X on import, so
Maya's +X is Pip's left (Unity's ArmL and HipL sit at Maya +X).
Bones carry the names the game looks for: Torso, HipL/Knee, HipR/Knee, ArmL/Elbow, ArmR/Elbow, Head, and the cape's
chains Cape_00 .. Cape_15, two bones each, which the game swings.
"""
import math
import os

import maya.standalone

maya.standalone.initialize(name="python")
import maya.cmds as mc
import maya.mel as mel
import maya.api.OpenMaya as om
import maya.api.OpenMayaAnim as oma

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
FBX = os.path.join(ROOT, "PrescriptGame", "Assets", "_Prescript", "Models", "Characters", "Pip.fbx")
MA = os.path.join(HERE, "Pip.ma")

H = 0.97 * 100.0                     # Pip's height scale, in cm (the game's h = 0.97)
HIP_Y = 6.0 + 0.78 * H
KNEE_Y = HIP_Y - 0.36 * H
SHOULDER_Y = 1.4 * H
ELBOW_Y = SHOULDER_Y - 0.3 * H
WRIST_Y = ELBOW_Y - 0.27 * H
HEAD_Y = 1.47 * H + 17.0
CAPE_TOP, CAPE_SHOULDER, CAPE_MID, CAPE_HEM = 1.47 * H, 1.41 * H, 1.25 * H, 1.12 * H
CAPE_COLS = 16
SLIT = (-34.0, -14.0)                # the cape parts here, under the brooch on Pip's right (Maya -X)


# ---------------------------------------------------------------- materials (names match the game's materials)
def material(name, rgb):
    if mc.objExists(name):
        return name
    sh = mc.shadingNode("lambert", asShader=True, name=name)
    mc.setAttr(sh + ".color", *rgb, type="double3")
    sg = mc.sets(renderable=True, noSurfaceShader=True, empty=True, name=name + "SG")
    mc.connectAttr(sh + ".outColor", sg + ".surfaceShader")
    return name


FORMAL = material("M_Formal", (0.05, 0.05, 0.07))
CLOAK = material("M_Cloak", (0.9, 0.9, 0.86))
GOLD = material("M_GoldTrim", (0.85, 0.68, 0.3))
SKIN = material("M_Skin", (0.87, 0.7, 0.55))


def assign(node, mat):
    mc.sets(node, edit=True, forceElement=mat + "SG")


# ---------------------------------------------------------------- mesh helpers
def mesh(name, verts, faces):
    pts = om.MPointArray([om.MPoint(*v) for v in verts])
    fn = om.MFnMesh()
    obj = fn.create(pts, [len(f) for f in faces], [i for f in faces for i in f])
    return mc.rename(om.MFnDependencyNode(obj).name(), name)


def lathe(name, rings, sides=16, centre=(0.0, 0.0, 0.0), zscale=1.0, xscale=1.0, cap_bottom=True, cap_top=True):
    """A closed tube through rings of (y, radius), bottom to top, with quad faces and poles at the ends."""
    cx, cy, cz = centre
    verts, faces = [], []
    for y, r in rings:
        for s in range(sides):
            a = 2 * math.pi * s / sides
            verts.append((cx + math.sin(a) * r * xscale, cy + y, cz + math.cos(a) * r * zscale))
    n = len(rings)
    for k in range(n - 1):
        for s in range(sides):
            s1 = (s + 1) % sides
            faces.append([k * sides + s, k * sides + s1, (k + 1) * sides + s1, (k + 1) * sides + s])
    if cap_bottom:
        verts.append((cx, cy + rings[0][0], cz))
        p = len(verts) - 1
        for s in range(sides):
            faces.append([p, (s + 1) % sides, s])
    if cap_top:
        verts.append((cx, cy + rings[-1][0], cz))
        p = len(verts) - 1
        top = (n - 1) * sides
        for s in range(sides):
            faces.append([p, top + s, top + (s + 1) % sides])
    return mesh(name, verts, faces)


def ball(name, r, centre, scale=(1, 1, 1), sides=16, rows=12):
    rings = []
    for k in range(1, rows):
        t = math.pi * k / rows
        rings.append((-math.cos(t) * r * scale[1], math.sin(t) * r))
    return lathe(name, rings, sides, centre, zscale=scale[2], xscale=scale[0])


def face_out(node, centre_fn):
    """Flip the piece if its faces point inward."""
    sel = om.MSelectionList(); sel.add(node)
    fn = om.MFnMesh(sel.getDagPath(0))
    out = 0.0
    for f in range(fn.numPolygons):
        ids = fn.getPolygonVertices(f)
        c = sum((om.MVector(fn.getPoint(i)) for i in ids), om.MVector()) / len(ids)
        out += fn.getPolygonNormal(f) * (c - centre_fn(c))
    if out < 0:
        mc.polyNormal(node, normalMode=0, userNormalMode=0, constructionHistory=False)


# ---------------------------------------------------------------- the body
parts = []

for side in (1, -1):                                   # +1 = Pip's left (Maya +X)
    x = 10.0 * side
    leg = lathe("Leg%s" % ("L" if side > 0 else "R"),
                [(6.0 + d * H, r) for d, r in ((0.0, 6.0), (0.12, 6.8), (0.28, 8.3), (0.42, 7.6), (0.56, 8.8), (0.78, 9.8))],
                12, (x, 0.0, 0.0), cap_bottom=True, cap_top=False)
    assign(leg, FORMAL); parts.append(leg)
    shoe = lathe("Shoe%s" % ("L" if side > 0 else "R"), [(1.2, 5.2), (3.0, 6.3), (6.0, 6.2), (8.5, 4.6)], 12,
                 (x, 0.0, 3.5), zscale=1.85)
    assign(shoe, FORMAL); parts.append(shoe)
    sole = lathe("Sole%s" % ("L" if side > 0 else "R"), [(0.0, 5.4), (1.4, 5.6)], 12, (x, 0.0, 3.5), zscale=1.9)
    assign(sole, GOLD); parts.append(sole)

body = lathe("Body", [(0.8 * H, 18.6), (0.88 * H, 19.4), (0.94 * H, 18.4), (1.06 * H, 18.0), (1.24 * H, 21.4),
                      (1.36 * H, 23.6), (1.42 * H, 23.0), (1.45 * H, 18.0), (1.47 * H, 9.0)], 16, zscale=0.7)
assign(body, FORMAL); parts.append(body)
belt = lathe("Belt", [(0.88 * H, 19.9), (0.93 * H, 19.5)], 16, zscale=0.72, cap_bottom=False, cap_top=False)
assign(belt, FORMAL); parts.append(belt)
buckle = lathe("Buckle", [(0.885 * H, 2.4), (0.925 * H, 2.4)], 4, (0, 0, 14.0), zscale=0.35)
assign(buckle, GOLD); parts.append(buckle)
for i, y in enumerate((0.98, 1.05, 1.12)):
    b = ball("Button%d" % i, 1.1, (0.0, y * H, 13.2), sides=8, rows=6)
    assign(b, GOLD); parts.append(b)
neck = lathe("Neck", [(1.44 * H, 5.6), (1.47 * H + 8.0, 5.3)], 10, cap_bottom=False, cap_top=False)
assign(neck, SKIN); parts.append(neck)
head = ball("Skull", 16.0, (0.0, HEAD_Y, 0.0), scale=(0.95, 1.05, 0.98))
assign(head, SKIN); parts.append(head)

for side in (1, -1):
    x = 26.5 * side
    tag = "L" if side > 0 else "R"
    upper = lathe("Upper" + tag, [(ELBOW_Y, 5.6), (ELBOW_Y + 0.1 * H, 6.0), (ELBOW_Y + 0.22 * H, 7.0), (SHOULDER_Y, 7.2)],
                  10, (x, 0.0, 0.0), cap_bottom=False, cap_top=True)
    fore = lathe("Fore" + tag, [(WRIST_Y, 4.6), (WRIST_Y + 0.1 * H, 5.0), (WRIST_Y + 0.2 * H, 5.8), (ELBOW_Y + 0.5, 5.7)],
                 10, (x, 0.0, 0.0), cap_bottom=False, cap_top=False)
    hand = ball("Hand" + tag, 6.2, (x, ELBOW_Y - 0.32 * H, 1.0), scale=(0.8, 1.15, 0.95), sides=10, rows=8)
    for p in (upper, fore, hand):
        assign(p, FORMAL); parts.append(p)

# ---------------------------------------------------------------- the cape: a stand-up collar, a yoke over the
# shoulders, a skirt to the elbows, parted under the brooch. Gold edges the collar and the hem.
def cape_point(phi, y):
    """phi in degrees around the body, 0 = front. From the collar the yoke slopes out over the shoulders, then the
    skirt falls past the arms, flaring a little to the hem."""
    if y >= CAPE_SHOULDER:
        t = math.sin((y - CAPE_SHOULDER) / (CAPE_TOP - CAPE_SHOULDER) * math.pi / 2)
        rx, rz = 36.0 + (10.5 - 36.0) * t, 24.0 + (8.6 - 24.0) * t
    else:
        t = (CAPE_SHOULDER - y) / (CAPE_SHOULDER - CAPE_HEM)
        rx, rz = 36.0 + 3.5 * t, 24.0 + 3.5 * t
    a = math.radians(phi)
    return (math.sin(a) * rx, y, math.cos(a) * rz)


cape_rows = [CAPE_TOP, CAPE_TOP - 1.5, CAPE_TOP - 4.0, CAPE_SHOULDER + 1.5, CAPE_SHOULDER, CAPE_MID + 6.0, CAPE_MID, CAPE_MID - 6.0, CAPE_HEM]
cape_cols = CAPE_COLS * 2                               # two columns of faces per chain
verts, faces, index = [], [], {}
for k, y in enumerate(cape_rows):
    for c in range(cape_cols + 1):                      # an open seam at the back, so the slit can be cut cleanly
        phi = -180.0 + 360.0 * c / cape_cols
        index[(k, c)] = len(verts)
        verts.append(cape_point(phi, y))
for k in range(len(cape_rows) - 1):
    for c in range(cape_cols):
        phi = -180.0 + 360.0 * (c + 0.5) / cape_cols
        if cape_rows[k + 1] < CAPE_SHOULDER - 1 and SLIT[0] < phi < SLIT[1]:
            continue
        faces.append([index[(k, c)], index[(k, c + 1)], index[(k + 1, c + 1)], index[(k + 1, c)]])
cape = mesh("Cape", verts, faces)
mc.polyMergeVertex(cape, distance=0.01, constructionHistory=False)   # close the back seam
assign(cape, CLOAK)
collar = lathe("Collar", [(CAPE_TOP - 1.0, 10.6), (CAPE_TOP + 4.0, 10.2)], 16, zscale=0.82, cap_bottom=False, cap_top=False)
assign(collar, CLOAK)
collar_gold = lathe("CollarGold", [(CAPE_TOP + 3.6, 10.5), (CAPE_TOP + 4.8, 10.4)], 16, zscale=0.84, cap_bottom=False, cap_top=False)
assign(collar_gold, GOLD)
hem_gold = []
verts, faces = [], []
for c in range(cape_cols + 1):
    phi = -180.0 + 360.0 * c / cape_cols
    for dy in (0.0, 1.6):
        x, y, z = cape_point(phi, CAPE_HEM + dy)
        verts.append((x * 1.01, y - 0.4, z * 1.01))
for c in range(cape_cols):
    phi = -180.0 + 360.0 * (c + 0.5) / cape_cols
    if SLIT[0] < phi < SLIT[1]:
        continue
    faces.append([2 * c, 2 * c + 2, 2 * c + 3, 2 * c + 1])
hem = mesh("HemGold", verts, faces)
assign(hem, GOLD)
bx, by, bz = cape_point(-22.0, CAPE_SHOULDER + 1.0)
brooch = lathe("Brooch", [(0.0, 2.6), (0.9, 2.6), (1.3, 1.6)], 12, (0, 0, 0), cap_bottom=True, cap_top=True)
mc.xform(brooch, rotation=(90, -24, 0), translation=(bx * 1.03, by, bz * 1.03), worldSpace=True)
mc.makeIdentity(brooch, apply=True, translate=True, rotate=True)
assign(brooch, GOLD)
parts += [cape, collar, collar_gold, hem, brooch]

# ---------------------------------------------------------------- the blindfold: its own piece, on the Head bone
band = lathe("Blindfold", [(HEAD_Y - 1.0, 16.2), (HEAD_Y + 4.6, 16.4)], 20, zscale=1.0, xscale=0.96, cap_bottom=False, cap_top=False)
assign(band, FORMAL)
crosses = []
for tilt in (8.0, -8.0):
    g = lathe("BlindGold", [(-0.35, 16.7), (0.35, 16.7)], 20, (0, 0, 0), xscale=0.96, cap_bottom=False, cap_top=False)
    mc.xform(g, rotation=(0, 0, tilt), translation=(0, HEAD_Y + 1.8, 0), worldSpace=True)
    mc.makeIdentity(g, apply=True, translate=True, rotate=True)
    assign(g, GOLD)
    crosses.append(g)
blindfold = mc.polyUnite(band, *crosses, name="Blindfold_Mesh", constructionHistory=False)[0]

# ---------------------------------------------------------------- one connected model, smoothed once
for p in parts:
    bb = mc.exactWorldBoundingBox(p)
    cx, cy, cz = (bb[0] + bb[3]) / 2, (bb[1] + bb[4]) / 2, (bb[2] + bb[5]) / 2
    tall = (bb[4] - bb[1]) > 2.5 * max(bb[3] - bb[0], bb[5] - bb[2])
    face_out(p, (lambda c, cx=cx, cz=cz: om.MVector(cx, c.y, cz)) if tall else (lambda c, cx=cx, cy=cy, cz=cz: om.MVector(cx, cy, cz)))
TAGS = {"cape": (1, 0, 0), "arm": (0, 1, 0), "head": (0, 0, 1), "leg": (1, 1, 0), "body": (0, 0, 0)}


def tag_of(p):
    if p in ("Cape", "Collar", "CollarGold", "HemGold", "Brooch"):
        return "cape" if p in ("Cape", "HemGold") else "body"
    if p.startswith(("Upper", "Fore", "Hand")):
        return "arm"
    if p == "Skull":
        return "head"
    if p.startswith(("Leg", "Shoe", "Sole")):
        return "leg"
    return "body"


for p in parts:
    mc.polyColorPerVertex(p, rgb=TAGS[tag_of(p)], colorDisplayOption=True)
pip = mc.polyUnite(*parts, name="Pip_Body", constructionHistory=False)[0]
mc.polySmooth(pip, divisions=1, keepBorder=True, constructionHistory=False)
mc.polySoftEdge(pip, angle=60, constructionHistory=False)
mc.polySoftEdge(blindfold, angle=60, constructionHistory=False)

# ---------------------------------------------------------------- the skeleton
mc.select(clear=True)
torso = mc.joint(name="Torso", position=(0, 0, 0))
joints = {"Torso": torso}
for side, tag in ((1, "L"), (-1, "R")):
    mc.select(torso)
    hip = mc.joint(name="Hip" + tag, position=(10.0 * side, HIP_Y, 0))
    knee = mc.joint(name="Knee", position=(10.0 * side, KNEE_Y, 0))
    joints["Hip" + tag], joints["Knee" + tag] = hip, mc.ls(knee, long=True)[0]
    mc.select(torso)
    arm = mc.joint(name="Arm" + tag, position=(26.5 * side, SHOULDER_Y, 0))
    elbow = mc.joint(name="Elbow", position=(26.5 * side, ELBOW_Y, 0))
    joints["Arm" + tag], joints["Elbow" + tag] = arm, mc.ls(elbow, long=True)[0]
mc.select(torso)
joints["Head"] = mc.joint(name="Head", position=(0, HEAD_Y, 0))
cape_bones = []
for i in range(CAPE_COLS):
    phi = -180.0 + 360.0 * (i + 0.5) / CAPE_COLS
    mc.select(torso)
    b0 = mc.joint(name="Cape_%02d" % i, position=cape_point(phi, CAPE_SHOULDER))
    b1 = mc.joint(name="Cape_%02d_1" % i, position=cape_point(phi, CAPE_MID))
    mc.joint(name="Cape_%02d_End" % i, position=cape_point(phi, CAPE_HEM))
    cape_bones.append((mc.ls(b0, long=True)[0], mc.ls(b1, long=True)[0], phi))
for j in mc.ls(type="joint"):
    mc.setAttr(j + ".jointOrient", 0, 0, 0)

# ---------------------------------------------------------------- skin weights, set by rule
all_joints = mc.ls(type="joint", long=True)
skin = mc.skinCluster(all_joints, pip, toSelectedBones=True, maximumInfluences=2, name="PipSkin")[0]
sel = om.MSelectionList(); sel.add(pip); sel.add(skin)
dag = sel.getDagPath(0)
fn_skin = oma.MFnSkinCluster(sel.getDependNode(1))
infl = [p.fullPathName() for p in fn_skin.influenceObjects()]
col = {name: infl.index(name) for name in infl}


def jidx(name):
    return col[mc.ls(name, long=True)[0]]


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


fn_mesh = om.MFnMesh(dag)
points = fn_mesh.getPoints(om.MSpace.kWorld)
n_infl = len(infl)
weights = om.MDoubleArray(len(points) * n_infl, 0.0)
colors = fn_mesh.getVertexColors()
for v, p in enumerate(points):
    c = colors[v]
    w = {}
    if c.r > 0.5 and c.g < 0.5:                        # the cape skirt: two chains, upper or lower bone by height
        if p.y > CAPE_SHOULDER + 0.5:
            w[jidx(torso)] = 1.0
        else:
            phi = math.degrees(math.atan2(p.x / 36.0, p.z / 24.0))
            f = (phi + 180.0) / (360.0 / CAPE_COLS) - 0.5
            i0 = int(math.floor(f)) % CAPE_COLS
            i1 = (i0 + 1) % CAPE_COLS
            t = f - math.floor(f)
            low = smoothstep(CAPE_MID + 5, CAPE_MID - 5, p.y)
            for i, wt in ((i0, 1 - t), (i1, t)):
                b0, b1, _ = cape_bones[i]
                w[jidx(b0)] = w.get(jidx(b0), 0.0) + wt * (1 - low)
                w[jidx(b1)] = w.get(jidx(b1), 0.0) + wt * low
    elif c.b > 0.5:
        w[jidx(joints["Head"])] = 1.0
    elif c.g > 0.5 and c.r < 0.5:
        tag = "L" if p.x > 0 else "R"
        t = smoothstep(ELBOW_Y + 4, ELBOW_Y - 4, p.y)
        w[jidx(joints["Arm" + tag])] = 1 - t
        w[jidx(joints["Elbow" + tag])] = t
    elif c.r > 0.5 and c.g > 0.5:
        tag = "L" if p.x > 0 else "R"
        t = smoothstep(KNEE_Y + 5, KNEE_Y - 5, p.y)
        top = smoothstep(HIP_Y + 2, HIP_Y - 8, p.y)
        w[jidx(joints["Hip" + tag])] = (1 - t) * top
        w[jidx(joints["Knee" + tag])] = t
        w[jidx(torso)] = (1 - t) * (1 - top)
    else:
        w[jidx(torso)] = 1.0
    # keep the two strongest, as the game skins with two bones
    top2 = sorted(w.items(), key=lambda kv: -kv[1])[:2]
    total = sum(val for _, val in top2) or 1.0
    for k, val in top2:
        weights[v * n_infl + k] = val / total

comp = om.MFnSingleIndexedComponent()
vcomp = comp.create(om.MFn.kMeshVertComponent)
comp.setCompleteData(len(points))
fn_skin.setWeights(dag, vcomp, om.MIntArray(list(range(n_infl))), weights, normalize=False)

print("Pip_Body faces", mc.polyEvaluate(pip, face=True), "verts", mc.polyEvaluate(pip, vertex=True), "bones", n_infl)

mc.skinCluster([joints["Head"]], blindfold, toSelectedBones=True, maximumInfluences=1, name="BlindfoldSkin")
for node in (pip,):
    for cs in mc.polyColorSet(node, query=True, allColorSets=True) or []:
        mc.polyColorSet(node, delete=True, colorSet=cs)
mc.file(rename=MA)
mc.file(save=True, type="mayaAscii")

os.makedirs(os.path.dirname(FBX), exist_ok=True)
mc.loadPlugin("fbxmaya", quiet=True)
mc.select([pip, blindfold, torso])
mel.eval("FBXResetExport")
mel.eval("FBXExportSmoothingGroups -v true")
mel.eval("FBXExportSkins -v true")
mel.eval("FBXExportUpAxis y")
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
print("WROTE", FBX)
