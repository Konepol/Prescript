"""Builds the player's own arms, seen in first person, in Maya: modelled, painted, rigged and keyed with every
interaction the player performs in the game. Nothing is moved by code in the game; the clips are played as keyed.

Run headless:  mayapy build_fp_arms.py
Writes Art/Maya/FPArms.ma (open it to change the keys by hand), and in PrescriptGame/Assets/_Prescript/Models/Characters:
FPArms.fbx (the arms, the held props and the keyed timeline), FPArms_Paint.png and FPArms_Anim.json (where each
clip sits on the timeline and whether it loops).

The model: the Proselyte's black uniform sleeves with gold piping and two gold buttons above the cuff, dark gloves
with jointed fingers and thumbs, and six strips of the white cloak's fabric on the right forearm (the promotion: the
game shows one per Grace). Held pieces stay separate meshes on their own bones: the loaf, the Prescript slip and the
standard-issue longsword. The carried dog is the game's own.

The rig: View is the eye (the game's camera follows it). The shoulders hang below and behind it; each arm is
shoulder, elbow, wrist, four two-jointed fingers and a two-jointed thumb. Each prop has its bone under a hand.

The motion follows The Animator's Survival Kit (animation_notes.md): anticipation before every move, the action, an
overshoot and a settle; holds keep breathing; the hand drags a beat behind the forearm and the fingers close one after
another; heavy things (the dog, rising from a kneel) start slow and stop hard, light ones change direction fast.

Maya's frame: +X is the player's left, +Y up, +Z forward, centimetres and degrees. Unity mirrors X on import.
"""
import json
import math
import os

import prescript_kit as kit
import paint_static

mc, mel, om = kit.mc, kit.mel, kit.om
V = om.MVector

NAME = "FPArms"
OUT = os.path.join(kit.MODELS, "Characters")
FBX = os.path.join(OUT, NAME + ".fbx")
MA = os.path.join(kit.HERE, NAME + ".ma")
ATLAS_JSON = os.path.join(kit.HERE, NAME + "_atlas.json")
JSON = os.path.join(OUT, NAME + "_Anim.json")
FPS = 30

paint_static.PALETTE.setdefault("steel", "#aeb6bf")
paint_static.PALETTE.setdefault("glove", "#2a2c33")

mc.file(new=True, force=True)
mc.currentUnit(linear="cm", angle="deg", time="ntsc")

PAINT = kit.material("M_FPArmsPaint")
atlas = kit.Atlas(512)
for kind in ("formal", "glove", "gold", "paper", "bread", "steel", "crimson"):
    atlas.swatch(kind, kind, px=48)

# ---------------------------------------------------------------- proportions (cm, bind pose: arms straight forward)
SH_X, SH_Y, SH_Z = 19.0, -23.0, -8.0       # shoulders below, beside and behind the eye, where a body has them
UPPER, FORE = 30.0, 26.0
EL_Z, WR_Z = SH_Z + UPPER, SH_Z + UPPER + FORE
KNUCKLE_Z = WR_Z + 9.5
SIDES = {"L": 1.0, "R": -1.0}              # sign of X for each side


def lerp(a, b, t):
    return a + (b - a) * t


def smooth(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- mesh helpers
def mesh(name, verts, faces):
    fn = om.MFnMesh()
    pts = [om.MPoint(*v) for v in verts]
    counts = [len(f) for f in faces]
    ids = [i for f in faces for i in f]
    obj = fn.create(pts, counts, ids)
    node = mc.rename(om.MFnDagNode(obj).fullPathName(), name)
    mc.sets(node, edit=True, forceElement="initialShadingGroup")
    return node


def loft(name, rings, cap0=True, cap1=True):
    """A closed tube through rings of points (each ring the same count, wound the same way)."""
    n = len(rings[0])
    verts = [p for r in rings for p in r]
    faces = []
    for k in range(len(rings) - 1):
        for i in range(n):
            a, b = k * n + i, k * n + (i + 1) % n
            faces.append([a, b, b + n, a + n])
    if cap0:
        c = len(verts); verts.append(tuple(sum(p[j] for p in rings[0]) / n for j in range(3)))
        faces += [[c, (i + 1) % n, i] for i in range(n)]
    if cap1:
        c = len(verts); verts.append(tuple(sum(p[j] for p in rings[-1]) / n for j in range(3)))
        base = (len(rings) - 1) * n
        faces += [[c, base + i, base + (i + 1) % n] for i in range(n)]
    node = mesh(name, verts, faces)
    if mc.polyInfo(node, nonManifoldEdges=True):
        pass
    return node


def ring_xy(c, rx, ry, z, sides, start=0.0):
    """A ring around the Z axis at (c.x, c.y), z."""
    return [(c[0] + rx * math.cos(start + 2 * math.pi * i / sides), c[1] + ry * math.sin(start + 2 * math.pi * i / sides), z)
            for i in range(sides)]


def tube_along(name, a, b, radii, sides=8, ry_scale=1.0, cap0=True, cap1=True):
    """A tube from point a to point b, radii given as (t, r) along it, round in cross-section."""
    a, b = V(*a), V(*b)
    axis = (b - a).normal()
    side = (V(0, 1, 0) ^ axis)
    if side.length() < 1e-3:
        side = V(1, 0, 0) ^ axis
    side = side.normal()
    up = (axis ^ side).normal()
    rings = []
    for t, r in radii:
        c = a + (b - a) * t
        rings.append([tuple(c + side * (r * math.cos(2 * math.pi * i / sides)) + up * (r * ry_scale * math.sin(2 * math.pi * i / sides)))
                      for i in range(sides)])
    return loft(name, rings, cap0, cap1)


def flip_out(node):
    """Turns every face to point away from the mesh's middle (lofts can come out inside-out)."""
    mc.polyNormal(node, normalMode=2, userNormalMode=0, constructionHistory=False)


# ---------------------------------------------------------------- the model
parts = []          # (mesh, side, kind) kept in build order, for skinning by region
props = []


def part(node, kind, side, region):
    kit.paint_faces(node, atlas, kit.swatch_part(kind), PAINT)
    parts.append((node, side, region))
    return node


def finger_layout(s):
    """(name, x offset from the hand's middle, proximal length, distal length, radius). The thumb sits on the
    side toward the body: +X for the right hand (s = -1), -X for the left."""
    inward = -s
    return [("Index", inward * 2.9, 4.0, 3.3, 0.98), ("Middle", inward * 0.95, 4.3, 3.5, 1.0),
            ("Ring", -inward * 0.95, 4.0, 3.2, 0.92), ("Pinky", -inward * 2.75, 3.2, 2.6, 0.8)]


def thumb_base(s):
    inward = -s
    x = s * SH_X
    return V(x + inward * 3.7, SH_Y - 0.6, WR_Z + 2.6), V(inward * 0.55, -0.3, 1.0).normal()


for tag, s in SIDES.items():
    x = s * SH_X
    c = (x, SH_Y)
    # The sleeve: from inside the shoulder to the cuff, a little flared where it ends over the glove.
    rings = []
    for z, r in ((SH_Z - 6, 5.8), (SH_Z + 4, 5.7), (EL_Z - 4, 5.1), (EL_Z, 5.0), (EL_Z + 4, 4.9),
                 (WR_Z - 9, 4.45), (WR_Z - 3, 4.2), (WR_Z - 0.6, 4.5), (WR_Z + 0.4, 4.6)):
        rings.append(ring_xy(c, r, r * 0.94, z, 12))
    part(loft("Sleeve" + tag, rings, cap0=True, cap1=False), "formal", tag, "sleeve")
    # Gold piping round the sleeve above the cuff, and two gold buttons on its outside.
    pip = [ring_xy(c, r, r * 0.94, z, 12) for z, r in ((WR_Z - 7.2, 4.47), (WR_Z - 7.0, 4.62), (WR_Z - 6.2, 4.62), (WR_Z - 6.0, 4.47))]
    part(loft("Piping" + tag, pip), "gold", tag, "fore")
    for dz in (-3.6, -1.6):
        b = kit.mc.polySphere(name="Button" + tag, radius=0.55, subdivisionsAxis=8, subdivisionsHeight=6, constructionHistory=False)[0]
        mc.xform(b, translation=(x + s * 4.35, SH_Y + 0.6, WR_Z + dz), worldSpace=True)
        mc.makeIdentity(b, apply=True, translate=True)
        part(b, "gold", tag, "fore")
    # The glove: the wrist inside the cuff, the back of the hand, the palm, fingers and thumb.
    wrist = [ring_xy(c, r, r * 0.8, z, 10) for z, r in ((WR_Z - 3.0, 3.2), (WR_Z + 0.5, 3.25), (WR_Z + 1.8, 3.6))]
    part(loft("GloveWrist" + tag, wrist), "glove", tag, "hand")
    palm_rings = []
    for z, w, h in ((WR_Z + 1.2, 3.5, 1.7), (WR_Z + 3.5, 4.1, 1.65), (WR_Z + 6.5, 4.35, 1.5), (KNUCKLE_Z - 0.6, 4.3, 1.3), (KNUCKLE_Z + 0.5, 4.0, 1.15)):
        # a rounded box: flatter on the palm side, the back of the hand a little domed
        ring = []
        for i in range(12):
            a = 2 * math.pi * i / 12
            cx, cy = math.cos(a), math.sin(a)
            k = 1.0 + 0.12 * max(0.0, cy)
            ring.append((x + w * math.copysign(abs(cx) ** 0.7, cx), SH_Y + h * k * math.copysign(abs(cy) ** 0.85, cy), z))
        palm_rings.append(ring)
    part(loft("Palm" + tag, palm_rings), "glove", tag, "hand")
    for fname, fx, l1, l2, r in finger_layout(s):
        z0 = KNUCKLE_Z - 0.3 - (0.5 if fname == "Pinky" else 0.0)
        fc = (x + fx, SH_Y - 0.15)
        f_rings = [ring_xy(fc, r, r * 0.88, z, 8) for z in (z0 - 0.8, z0 + l1 * 0.5, z0 + l1, z0 + l1 + l2 * 0.6)]
        f_rings.append(ring_xy(fc, r * 0.82, r * 0.72, z0 + l1 + l2 - 0.5, 8))
        part(loft(fname + tag, f_rings), "glove", tag, ("finger", fname, z0, l1))
    tb, td = thumb_base(s)
    t_end1 = tb + td * 3.6
    t_end2 = t_end1 + td * 3.0
    part(tube_along("Thumb" + tag, tb - td * 1.0, t_end2, [(0.0, 1.35), (0.45, 1.15), (0.62, 1.1), (0.9, 0.95), (1.0, 0.7)], 8),
         "glove", tag, ("thumb", tb, td))

# The promotion: six strips of the cloak's white fabric with a gold edge, tied round the right forearm.
for i in range(6):
    z = EL_Z + 3.0 + i * 2.6
    x = -SH_X
    r = 5.0 - i * 0.09
    strip = [ring_xy((x, SH_Y), rr, rr * 0.94, zz, 12, start=0.3 * i) for zz, rr in ((z, r - 0.1), (z + 0.15, r + 0.18), (z + 1.6, r + 0.18), (z + 1.75, r - 0.1))]
    node = loft("Fabric%d" % (i + 1), strip)
    kit.paint_faces(node, atlas, kit.swatch_part("paper"), PAINT)
    props.append((node, "fabric"))

# ---------------------------------------------------------------- held pieces, built at the origin of their bone
def make_loaf():
    """A long loaf lying along X, a little flat underneath."""
    rings = []
    for t, r in ((-0.97, 0.3), (-0.85, 0.6), (-0.5, 0.9), (0.0, 1.0), (0.5, 0.9), (0.85, 0.6), (0.97, 0.3)):
        ring = []
        for i in range(10):
            a = 2 * math.pi * i / 10
            y = math.sin(a) * 3.4 * r
            ring.append((t * 10.0, max(y * 2.9 / 3.4, -1.9 * r), math.cos(a) * 3.7 * r))
        rings.append(ring[::-1])
    node = loft("Loaf", rings)
    kit.paint_faces(node, atlas, kit.swatch_part("bread"), PAINT)
    for k, xx in enumerate((-5.0, 0.0, 5.0)):                     # three scores across the top
        sc = kit.mc.polyCube(name="LoafScore", width=0.5, height=0.3, depth=4.0, constructionHistory=False)[0]
        mc.xform(sc, translation=(xx, 2.8 - abs(xx) * 0.05, 0), rotation=(0, 25, 0), worldSpace=True)
        mc.makeIdentity(sc, apply=True, translate=True, rotate=True)
        kit.paint_faces(sc, atlas, kit.swatch_part("paper"), PAINT)
        node = mc.polyUnite(node, sc, name="Loaf", constructionHistory=False)[0]
    return node


def make_slip():
    sl = kit.mc.polyCube(name="Slip", width=7.5, height=0.08, depth=10.5, subdivisionsDepth=3, constructionHistory=False)[0]
    kit.paint_faces(sl, atlas, kit.swatch_part("paper"), PAINT)
    seal = kit.mc.polyCylinder(name="SlipSeal", radius=0.9, height=0.25, subdivisionsAxis=10, constructionHistory=False)[0]
    mc.xform(seal, translation=(0, 0.15, -3.6), worldSpace=True)
    mc.makeIdentity(seal, apply=True, translate=True)
    kit.paint_faces(seal, atlas, kit.swatch_part("gold"), PAINT)
    lines = []
    for k in range(4):                                               # lines of print
        ln = kit.mc.polyCube(name="SlipLine", width=5.0 - (k % 2) * 1.4, height=0.1, depth=0.28, constructionHistory=False)[0]
        mc.xform(ln, translation=(-(k % 2) * 0.7, 0.07, 3.4 - k * 1.3), worldSpace=True)
        mc.makeIdentity(ln, apply=True, translate=True)
        kit.paint_faces(ln, atlas, kit.swatch_part("formal"), PAINT)
        lines.append(ln)
    # a slight curl, as paper held between two fingers
    node = mc.polyUnite(sl, seal, *lines, name="Slip", constructionHistory=False)[0]
    vs = mc.ls(node + ".vtx[*]", flatten=True)
    for v in vs:
        p = mc.pointPosition(v, world=True)
        mc.move(p[0], p[1] + 0.012 * p[0] * p[0], p[2], v, absolute=True, worldSpace=True)
    return node


def make_blade():
    """The standard-issue longsword, held so its grip runs across the palm: the blade points along +Z here."""
    pieces = []
    blade = tube_along("BladeSteel", (0, 0, 2.0), (0, 0, 98.0), [(0.0, 1.9), (0.88, 1.5), (1.0, 0.05)], 4, ry_scale=0.15)
    kit.paint_faces(blade, atlas, kit.swatch_part("steel"), PAINT); pieces.append(blade)
    fuller = tube_along("BladeFuller", (0, 0, 4.0), (0, 0, 70.0), [(0.0, 0.35), (1.0, 0.2)], 4, ry_scale=0.62)
    kit.paint_faces(fuller, atlas, kit.swatch_part("formal"), PAINT); pieces.append(fuller)
    guard = kit.mc.polyCube(name="Guard", width=11.0, height=1.6, depth=2.2, constructionHistory=False)[0]
    mc.xform(guard, translation=(0, 0, 1.0), worldSpace=True); mc.makeIdentity(guard, apply=True, translate=True)
    kit.paint_faces(guard, atlas, kit.swatch_part("gold"), PAINT); pieces.append(guard)
    grip = tube_along("Grip", (0, 0, 0.0), (0, 0, -21.0), [(0.0, 1.7), (0.5, 1.95), (1.0, 1.7)], 8)
    kit.paint_faces(grip, atlas, kit.swatch_part("formal"), PAINT); pieces.append(grip)
    for z in (-5.0, -11.0, -17.0):
        band = tube_along("GripBand", (0, 0, z + 0.4), (0, 0, z - 0.4), [(0.0, 2.05), (1.0, 2.05)], 8)
        kit.paint_faces(band, atlas, kit.swatch_part("gold"), PAINT); pieces.append(band)
    pommel = kit.mc.polySphere(name="Pommel", radius=2.6, subdivisionsAxis=10, subdivisionsHeight=6, constructionHistory=False)[0]
    mc.xform(pommel, translation=(0, 0, -22.5), scale=(1, 1, 0.6), worldSpace=True); mc.makeIdentity(pommel, apply=True, translate=True, scale=True)
    kit.paint_faces(pommel, atlas, kit.swatch_part("gold"), PAINT); pieces.append(pommel)
    node = mc.polyUnite(*pieces, name="Blade", constructionHistory=False)[0]
    mc.move(0, 0, 5.0, node, relative=True)                 # the fist closes on the grip just below the guard
    mc.makeIdentity(node, apply=True, translate=True)
    return node


loaf, slip, blade = make_loaf(), make_slip(), make_blade()

# ---------------------------------------------------------------- the skeleton
mc.select(clear=True)
J = {}
J["View"] = mc.joint(name="View", position=(0, 0, 0))
for tag, s in SIDES.items():
    x = s * SH_X
    mc.select(J["View"])
    J["Shoulder" + tag] = mc.joint(name="Shoulder" + tag, position=(x, SH_Y, SH_Z))
    J["Elbow" + tag] = mc.joint(name="Elbow" + tag, position=(x, SH_Y, EL_Z))
    J["Hand" + tag] = mc.joint(name="Hand" + tag, position=(x, SH_Y, WR_Z))
    for fname, fx, l1, l2, r in finger_layout(s):
        z0 = KNUCKLE_Z - 0.3 - (0.5 if fname == "Pinky" else 0.0)
        mc.select(J["Hand" + tag])
        J[fname + tag + "1"] = mc.joint(name=fname + tag + "1", position=(x + fx, SH_Y - 0.15, z0))
        J[fname + tag + "2"] = mc.joint(name=fname + tag + "2", position=(x + fx, SH_Y - 0.15, z0 + l1))
        mc.joint(name=fname + tag + "End", position=(x + fx, SH_Y - 0.15, z0 + l1 + l2))
    tb, td = thumb_base(s)
    mc.select(J["Hand" + tag])
    J["Thumb" + tag + "1"] = mc.joint(name="Thumb" + tag + "1", position=tuple(tb))
    J["Thumb" + tag + "2"] = mc.joint(name="Thumb" + tag + "2", position=tuple(tb + td * 3.6))
    mc.joint(name="Thumb" + tag + "End", position=tuple(tb + td * 6.6))
# Prop bones: under the hand that holds them, at the grip.
mc.select(J["HandL"]); J["LoafBone"] = mc.joint(name="LoafBone", position=(SH_X, SH_Y - 3.8, WR_Z + 5.5))
mc.select(J["HandR"]); J["SlipBone"] = mc.joint(name="SlipBone", position=(-SH_X + 2.0, SH_Y - 1.2, KNUCKLE_Z + 3.0))
GRIP_TILT = 35.0   # degrees the grip crosses the palm diagonally (heel of the hand to the index knuckle), as a real fist holds a handle
mc.select(J["HandR"]); J["BladeBone"] = mc.joint(name="BladeBone", position=(-SH_X, SH_Y - 1.8, WR_Z + 5.2))
for k in list(J):
    J[k] = mc.ls(J[k], long=True)[0]
for jt in mc.ls(type="joint", long=True):
    mc.setAttr(jt + ".jointOrient", 0, 0, 0)


def wpos(node):
    return V(*mc.xform(node, query=True, translation=True, worldSpace=True))


def place_prop(node, bone, rot=(0, 0, 0)):
    mc.xform(node, rotation=rot, translation=tuple(wpos(bone)), worldSpace=True)
    mc.makeIdentity(node, apply=True, translate=True, rotate=True)


# The loaf lies across the left palm; the slip is pinched between the right thumb and fingers; the sword's grip runs
# across the right palm with the blade out of the thumb side.
place_prop(loaf, J["LoafBone"], (0, 0, 0))
place_prop(slip, J["SlipBone"], (0, 0, 0))
place_prop(blade, J["BladeBone"], (0, 90 - GRIP_TILT, 0))   # out of the thumb side (+X), tilted toward the knuckles: the grip lies diagonally across the palm

# ---------------------------------------------------------------- one model, skinned by region
arm_nodes = [p[0] for p in parts]
counts = [mc.polyEvaluate(n, vertex=True) for n in arm_nodes]
model = mc.polyUnite(*arm_nodes, name=NAME, constructionHistory=False)[0]
mc.polySoftEdge(model, angle=40, constructionHistory=False)
mc.delete(model, constructionHistory=True)

bones = [J[k] for k in J]
skin = mc.skinCluster(bones, model, toSelectedBones=True, maximumInfluences=2, name=NAME + "Skin")[0]
inf = mc.skinCluster(skin, query=True, influence=True)
inf = [mc.ls(i, long=True)[0] for i in inf]


def idx(key):
    return inf.index(J[key])


sel = om.MSelectionList(); sel.add(model)
fn = om.MFnMesh(sel.getDagPath(0))
points = fn.getPoints(om.MSpace.kWorld)
weights = [[0.0] * len(inf) for _ in range(len(points))]
start = 0
for (node, tag, region), n in zip(parts, counts):
    for vi in range(start, start + n):
        p = points[vi]
        w = weights[vi]
        if region == "sleeve":
            if p.z < EL_Z - 3.0:
                w[idx("Shoulder" + tag)] = 1.0
            elif p.z < EL_Z + 3.0:
                t = smooth((p.z - (EL_Z - 3.0)) / 6.0)
                w[idx("Shoulder" + tag)], w[idx("Elbow" + tag)] = 1 - t, t
            elif p.z < WR_Z - 2.0:
                w[idx("Elbow" + tag)] = 1.0
            else:                                            # the cuff follows the hand a little
                t = 0.35 * smooth((p.z - (WR_Z - 2.0)) / 2.5)
                w[idx("Elbow" + tag)], w[idx("Hand" + tag)] = 1 - t, t
        elif region == "fore":
            w[idx("Elbow" + tag)] = 1.0
        elif region == "hand":
            if p.z < WR_Z - 0.5:
                t = 0.4
                w[idx("Elbow" + tag)], w[idx("Hand" + tag)] = t, 1 - t
            else:
                w[idx("Hand" + tag)] = 1.0
        elif region[0] == "finger":
            _, fname, z0, l1 = region
            if p.z < z0 + 0.4:
                t = smooth((p.z - (z0 - 0.8)) / 1.2)
                w[idx("Hand" + tag)], w[idx(fname + tag + "1")] = 1 - t, t
            elif p.z < z0 + l1 - 0.4:
                w[idx(fname + tag + "1")] = 1.0
            else:
                t = smooth((p.z - (z0 + l1 - 0.4)) / 0.8)
                w[idx(fname + tag + "1")], w[idx(fname + tag + "2")] = 1 - t, t
        elif region[0] == "thumb":
            _, tb, td = region
            d = (V(p) - tb) * td
            if d < 0.3:
                t = smooth((d + 1.0) / 1.3)
                w[idx("Hand" + tag)], w[idx("Thumb" + tag + "1")] = 1 - t, t
            elif d < 3.3:
                w[idx("Thumb" + tag + "1")] = 1.0
            else:
                t = smooth((d - 3.3) / 0.7)
                w[idx("Thumb" + tag + "1")], w[idx("Thumb" + tag + "2")] = 1 - t, t
    start += n

dag = sel.getDagPath(0)
sk = om.MSelectionList(); sk.add(skin)
import maya.api.OpenMayaAnim as oma
fn_skin = oma.MFnSkinCluster(sk.getDependNode(0))
comp = om.MFnSingleIndexedComponent()
comp_obj = comp.create(om.MFn.kMeshVertComponent)
comp.addElements(list(range(len(points))))
flat = om.MDoubleArray([x for w in weights for x in w])
fn_skin.setWeights(dag, comp_obj, om.MIntArray(list(range(len(inf)))), flat, normalize=True)

# The held pieces and the fabric strips: each its own mesh, rigid on one bone.
for node, bone in ((loaf, "LoafBone"), (slip, "SlipBone"), (blade, "BladeBone")):
    mc.polySoftEdge(node, angle=40, constructionHistory=False)
    mc.skinCluster([J[bone]], node, toSelectedBones=True, maximumInfluences=1, name=node + "Skin")
for node, _ in props:
    mc.skinCluster([J["ElbowR"]], node, toSelectedBones=True, maximumInfluences=1, name=node + "Skin")

atlas.save(ATLAS_JSON)
paint_static.paint(ATLAS_JSON, os.path.join(OUT, NAME + "_Paint.png"), detail="hero")


# ================================================================ the motion
def vnorm(v):
    v = V(*v) if not isinstance(v, V) else V(v)
    return v.normal() if v.length() > 1e-6 else V(0, 0, 1)


def frame_q(fwd, up):
    """The rotation turning local +Z to fwd and local +Y toward up."""
    z = vnorm(fwd)
    u = vnorm(up)
    x = u ^ z
    if x.length() < 1e-4:
        x = V(0, 1, 0) ^ z if abs(z.y) < 0.9 else V(1, 0, 0) ^ z
    x = x.normal()
    y = z ^ x
    m = om.MMatrix([x.x, x.y, x.z, 0, y.x, y.y, y.z, 0, z.x, z.y, z.z, 0, 0, 0, 0, 1])
    return om.MTransformationMatrix(m).rotation(asQuaternion=True)


def euler_q(rx, ry, rz):
    return om.MEulerRotation(math.radians(rx), math.radians(ry), math.radians(rz)).asQuaternion()


SHOULDER = {t: wpos(J["Shoulder" + t]) for t in SIDES}
BIND = {k: wpos(J[k]) for k in J}


def perp(v, axis):
    v = V(v)
    return v - axis * (v * axis)


def solve_arm(tag, P, F, B, pole, view_q):
    """World rotations (shoulder, elbow, hand) putting the wrist at P (view space) with the fingers along F and
    the back of the hand toward B; the elbow bends toward pole."""
    S = SHOULDER[tag]
    P = V(*P)
    d = P - S
    dist = min(max(d.length(), 8.0), (UPPER + FORE) * 0.995)
    u = d.normal()
    P = S + u * dist
    xd = (UPPER * UPPER - FORE * FORE + dist * dist) / (2 * dist)
    h = math.sqrt(max(UPPER * UPPER - xd * xd, 0.0))
    pp = perp(vnorm(pole), u)
    pp = pp.normal() if pp.length() > 1e-4 else V(0, -1, 0)
    E = S + u * xd + pp * h
    Bv = vnorm(B)
    up_s = perp(Bv, (E - S).normal())
    up_e = perp(Bv, (P - E).normal())
    q_s = frame_q(E - S, up_s if up_s.length() > 0.2 else -pp)
    q_e = frame_q(P - E, up_e if up_e.length() > 0.2 else -pp)
    q_h = frame_q(F, Bv)
    return q_s, q_e, q_h


def blade_hand(D, B, s=-1.0):
    """Fingers' direction for a fist whose blade points along D, back of the hand toward B (right hand)."""
    Dv, Bv = vnorm(D), vnorm(B)
    x_local = Dv * (-s)
    return tuple(x_local ^ Bv)


# Poses: an arm is dict(p=wrist, f=fingers, b=back of hand, pole=elbow hint, g=grip 0 open-1 fist).
def arm(p, f, b, pole, g):
    return dict(p=p, f=f, b=b, pole=pole, g=g)


REST_R = arm((-17.5, -21.0, 39.0), (0.16, 0.05, 1.0), (-0.35, 0.94, 0.0), (-1.0, -1.0, -0.2), 0.38)
LOW_R = arm((-20.0, -60.0, 10.0), (0.1, -0.5, 0.86), (-1.0, 0.0, 0.0), (-1.0, -0.3, -1.0), 0.35)
LOW_L = arm((20.0, -60.0, 10.0), (-0.1, -0.5, 0.86), (1.0, 0.0, 0.0), (1.0, -0.3, -1.0), 0.35)
HOLD_LOAF = None   # set below, once loaf_hold exists
EYE = dict(p=(0.0, 0.0, 0.0), r=(0.0, 0.0, 0.0))
KNEEL_V = dict(p=(0.0, -66.0, 14.0), r=(18.0, 0.0, 0.0))
LEAN_V = dict(p=(0.0, -72.0, 18.0), r=(28.0, 0.0, 0.0))
BOW_V = dict(p=(0.0, -66.0, 7.0), r=(62.0, 0.0, 0.0))
def elbow_at(tag, P, pole):
    """Where the elbow sits for the wrist at P (the same solve as solve_arm)."""
    S, P = SHOULDER[tag], V(*P)
    d = P - S
    dist = min(max(d.length(), 8.0), (UPPER + FORE) * 0.995)
    u = d.normal()
    xd = (UPPER * UPPER - FORE * FORE + dist * dist) / (2 * dist)
    h = math.sqrt(max(UPPER * UPPER - xd * xd, 0.0))
    pp = perp(vnorm(pole), u)
    pp = pp.normal() if pp.length() > 1e-4 else V(0, -1, 0)
    return S + u * xd + pp * h


def grip_fingers(d, fore, hint):
    """The knuckle line of a fist on a grip along d: the grip crosses the palm at GRIP_TILT, so the fingers'
    direction is GRIP_TILT off square to the blade; of those, the one in line with the forearm keeps the wrist
    straight. `hint` (toward the back of the hand) decides only if the forearm runs along the blade."""
    a = math.radians(GRIP_TILT)
    side = perp(fore, d)
    if side.length() < 0.15:
        side = d ^ perp(vnorm(hint), d).normal()
    return (d * math.sin(a) + side.normal() * math.cos(a)).normal()


def sword(p, blade, back, pole):
    """The right fist closed on the grip with the blade along `blade`, the hand turned on the grip so the wrist runs
    straight out of the forearm (`back` breaks the tie only when the forearm lies along the blade)."""
    d = vnorm(blade)
    a = math.radians(GRIP_TILT)
    fore = (V(*p) - elbow_at("R", p, pole)).normal()
    f = grip_fingers(d, fore, back)
    x = ((d - f * math.sin(a)) * (1.0 / math.cos(a))).normal()     # the hand's thumb-side axis
    b = (f ^ x).normal()
    return arm(p, tuple(f), tuple(b), pole, 1.0)


# Held in both hands: the right just under the guard, the left lower on the grip (see two_hands).
READY = sword((-8.0, -11.0, 40.0), (0.25, 0.62, 0.74), (-0.5, 0.6, -0.6), (-1.0, -1.0, -0.3))
# The cut itself is an overhead cut down the centre line. The blade turns in the vertical plane through the eye:
# `phi` is its angle from straight up (negative leans back over the head, 90 is level, past 90 points down).
# The back of the right hand faces right the whole way, so the edge always leads.
CUT_ROLL = 12.0    # the cutting plane leans top-left: the cut falls from the upper left, curving down to the right


def cut_dir(phi):
    a, r = math.radians(phi), math.radians(CUT_ROLL)
    y, z = math.cos(a), math.sin(a)
    return V(y * math.sin(r), y * math.cos(r), z)


def vertical(phi, wrist, pole=(-0.5, -1.0, -0.4)):
    r = math.radians(CUT_ROLL)
    return sword(tuple(wrist), tuple(cut_dir(phi)), (-math.cos(r), math.sin(r), 0.0), pole)


# The hands rise out of the top of the view over the head, then bring the sword down a hand's width right of the
# eye (straight down the eye's own line it would be seen edge-on, a thin line).
# The raised guard, the wind-up and the cut all turn the blade in this one plane: raised it stands just behind
# upright with the hands before the forehead; the wind-up tips it further back over the head as the hands rise;
# the cut brings it forward and down. It never changes direction sideways.
W_RAISE, W_OVER = V(-11.0, 4.0, 34.0), V(-11.0, 13.0, 28.0)
W_OUT, W_LOW, W_FLOOR = V(-11.0, 8.0, 46.0), V(-14.0, -24.0, 38.0), V(-16.0, -30.0, 34.0)    # the hands sweep out of the bottom of the view
POLE_UP, POLE_CUT = (-0.9, -0.15, -0.3), (-0.5, -1.0, -0.4)     # elbows out beside the head overhead; hanging in the cut
RAISED = vertical(-12.0, W_RAISE, (-0.8, -0.5, -0.4))
STRUCK = vertical(145.0, W_FLOOR, (-0.5, -1.0, -0.4))    # the cut carried through: the blade down at the floor ahead, the hands by the right hip


def shifted(a, dp=(0, 0, 0), **over):
    out = dict(a)
    out["p"] = tuple(a["p"][i] + dp[i] for i in range(3))
    out.update(over)
    return out


def to_view(a, pitch):
    """A hand pose given relative to the eye but upright, turned into the view's own space when the head is
    pitched down by `pitch` degrees (so hands can rest on the thighs while the head bows)."""
    c, s_ = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    def tv(v):
        return (v[0], v[1] * c + v[2] * s_, -v[1] * s_ + v[2] * c)
    return dict(p=tv(a["p"]), f=tv(a["f"]), b=tv(a["b"]), pole=tv(a["pole"]), g=a["g"])


def loaf_hold(centre, axis, pole, g=0.62):
    """The left hand, palm up, under a loaf whose middle is at `centre` and whose length runs along `axis`."""
    u = vnorm(axis)
    down = V(0, -1, 0)
    b = (down - u * (down * u)).normal()
    f = ((-u) ^ b).normal()
    h = V(*centre) - f * 5.5 + b * 3.8
    return arm(tuple(h), tuple(f), tuple(b), pole, g)


EASE = {"io": smooth, "lin": lambda t: t, "out": lambda t: 1 - (1 - t) ** 2.2, "in": lambda t: t ** 2.2,
        "snap": lambda t: 1 - (1 - t) ** 4}


def interp(a, b, t):
    if isinstance(a, dict):
        return {k: interp(a[k], b.get(k, a[k]), t) for k in a}
    if isinstance(a, tuple):
        return tuple(interp(x, y, t) for x, y in zip(a, b))
    if isinstance(a, (int, float)):
        return a + (b - a) * t
    return a if t < 1.0 else b


# A clip: name, frames, loop, keys [(frame, {"R": arm, "L": arm, "V": view, "loaf": 0/1, "slip": 0/1, "blade": 0/1,
# "ease": how this key is reached}), ...], and a moving hold: breath amplitude (cm) and squirm (the carried dog).
CLIPS = []


TEMPO = 1.7     # the keys below were blocked fast; every one-shot clip is played out this much longer


def clip(name, n, keys, loop=False, breath=0.35, squirm=0.0, events=None, tempo=None):
    if tempo is None:
        tempo = 1.0 if loop else TEMPO
    sc = lambda x: int(round(x * tempo))
    keys = [(sc(kf), ease, st) for (kf, ease, st) in keys]
    CLIPS.append(dict(name=name, frames=sc(n), keys=keys, loop=loop, breath=breath, squirm=squirm,
                      events={k: sc(v) for k, v in (events or {}).items()}))


BASE = dict(R=REST_R, L=LOW_L, V=EYE, loaf=0, slip=0, blade=0, two=0.0)


def K(f, ease="io", **state):
    return (f, ease, state)


HOLD_LOAF = loaf_hold((9.0, -19.0, 38.0), (0.9, 0.15, 0.4), (1.0, -1.0, -0.3))
EAT_NEAR = loaf_hold((4.5, -11.0, 17.4), (0.447, -0.496, 0.744), (1.0, -1.0, -0.6))
EAT_L = loaf_hold((6.7, -13.4, 21.2), (0.447, -0.496, 0.744), (1.0, -1.0, -0.6))
BOW_R = to_view(arm((-13.0, -42.0, 14.0), (0.05, -0.3, 0.95), (0.0, 0.95, 0.3), (-1.0, -0.3, -0.5), 0.3), 62.0)
BOW_L = to_view(arm((13.0, -42.0, 14.0), (-0.05, -0.3, 0.95), (0.0, 0.95, 0.3), (1.0, -0.3, -0.5), 0.3), 62.0)

# --- empty hands
clip("Idle", 90, [K(0), K(90)], loop=True, breath=0.45)
clip("Walk", 36, [K(0, R=shifted(REST_R, (0.6, 0.8, -1.2))), K(9, R=shifted(REST_R, (-0.4, -0.6, 0.6))),
                  K(18, R=shifted(REST_R, (-0.8, 0.9, 1.4))), K(27, R=shifted(REST_R, (0.3, -0.5, -0.4))),
                  K(36, R=shifted(REST_R, (0.6, 0.8, -1.2)))], loop=True, breath=0.2)
# P1: greet. A dip, the hand comes up palm out, two waves, and drops back past rest before settling.
WAVE_UP = arm((-22.0, -5.0, 40.0), (0.12, 1.0, 0.22), (0.05, 0.12, -1.0), (-1.0, -0.6, -0.4), 0.04)
clip("Wave", 23, [K(0), K(3, R=shifted(REST_R, (1.0, -3.0, -3.0), g=0.5)),
                  K(9, "out", R=WAVE_UP),
                  K(12, R=shifted(WAVE_UP, (2.0, 0.5, 0.0), f=(0.55, 0.85, 0.2))),
                  K(15, R=shifted(WAVE_UP, (-2.0, 0.0, 0.0), f=(-0.35, 0.95, 0.2))),
                  K(17, R=shifted(WAVE_UP, (0.5, 0.5, 0.0))),
                  K(21, "in", R=shifted(REST_R, (0.0, -2.0, -1.0), g=0.3)), K(23, R=REST_R)],
     events={"Waved": 11})
# --- the slip: reach, pinch, bring it up to read, and hold it there
SLIP_REACH = arm((-9.0, -30.0, 47.0), (0.25, -0.55, 0.8), (-0.3, 0.8, 0.5), (-1.0, -1.0, -0.2), 0.0)
SLIP_READ = arm((-5.0, -13.0, 30.0), (0.45, 0.6, 0.66), (-0.2, 0.55, -0.81), (-1.0, -0.8, -0.3), 0.55)
SLIP_READ_L = arm((9.0, -15.0, 31.0), (-0.45, 0.55, 0.7), (0.2, 0.55, -0.81), (1.0, -0.8, -0.3), 0.55)
clip("TakeSlip", 32, [K(0), K(4, R=shifted(REST_R, (0.0, 1.5, -3.0), g=0.15)), K(12, "out", R=SLIP_REACH),
                      K(15, R=shifted(SLIP_REACH, (0, -0.8, 0), g=0.65), slip=1),
                      K(26, "out", R=shifted(SLIP_READ, (0, 1.2, 1.0)), L=SLIP_READ_L), K(32, R=SLIP_READ, L=SLIP_READ_L)],
     events={"Taken": 15})
clip("ReadSlip", 60, [K(0, R=SLIP_READ, L=SLIP_READ_L, slip=1), K(60, R=SLIP_READ, L=SLIP_READ_L, slip=1)], loop=True, breath=0.3)
# --- bread: taken from the baker into the left hand, held, offered, given, eaten
TAKE_L = arm((8.0, -19.0, 47.0), (-0.2, 0.1, 1.0), (0.0, -1.0, 0.1), (1.0, -1.0, -0.2), 0.0)
clip("TakeLoaf", 24, [K(0), K(4, L=shifted(LOW_L, (0, 8, 6))), K(12, "out", L=TAKE_L),
                      K(14, L=shifted(TAKE_L, (0, -1.5, -0.5), g=0.6), loaf=1),
                      K(21, "out", L=shifted(HOLD_LOAF, (0, 1.0, 1.0)), loaf=1), K(24, L=HOLD_LOAF, loaf=1)],
     events={"Taken": 14})
clip("HoldLoaf", 60, [K(0, L=HOLD_LOAF, loaf=1), K(60, L=HOLD_LOAF, loaf=1)], loop=True)
OFFER_L = arm((5.0, -17.0, 50.0), (-0.35, 0.15, 0.92), (0.05, -0.98, 0.15), (1.0, -1.0, -0.1), 0.45)
clip("Offer", 14, [K(0, L=HOLD_LOAF, loaf=1), K(3, L=shifted(HOLD_LOAF, (0.5, -1.0, -2.0)), loaf=1),
                   K(11, "out", L=shifted(OFFER_L, (0, 0, 1.2)), loaf=1), K(14, L=OFFER_L, loaf=1)])
clip("OfferHold", 40, [K(0, L=OFFER_L, loaf=1), K(40, L=OFFER_L, loaf=1)], loop=True, breath=0.25)
clip("Give", 18, [K(0, L=OFFER_L, loaf=1), K(3, L=shifted(OFFER_L, (0, 0.5, 1.5)), loaf=1),
                  K(5, L=shifted(OFFER_L, (0, 0.3, 1.0), g=0.0), loaf=0), K(9, L=shifted(OFFER_L, (1, -2, -3), g=0.1)),
                  K(18, "in", L=LOW_L)], events={"Given": 5})
BITE_V = dict(p=(0, -1.0, 1.5), r=(5.0, 0, 0))
clip("Eat", 84, [K(0, L=HOLD_LOAF, loaf=1), K(4, L=shifted(HOLD_LOAF, (0, -1.5, -1.0)), loaf=1),
                 K(14, "out", L=EAT_L, loaf=1), K(18, L=EAT_NEAR, V=dict(p=(0, -0.4, 0.6), r=(2.0, 0, 0)), loaf=1),
                 K(20, L=EAT_NEAR, V=BITE_V, loaf=1),
                 K(25, "out", L=shifted(EAT_L, (0, -1.0, 0.5)), V=EYE, loaf=1),
                 K(33, L=EAT_L, loaf=1), K(36, L=EAT_NEAR, V=dict(p=(0, -0.4, 0.6), r=(2.0, 0, 0)), loaf=1),
                 K(38, L=EAT_NEAR, V=BITE_V, loaf=1),
                 K(43, "out", L=shifted(EAT_L, (0, -1.0, 0.5)), V=EYE, loaf=1),
                 K(58, "io", L=shifted(HOLD_LOAF, (0, 2, 2)), V=dict(p=(0, 0, 0), r=(-1.5, 0, 0)), loaf=1),
                 K(66, L=HOLD_LOAF, V=dict(p=(0, 0, 0), r=(1.0, 0, 0)), loaf=1),
                 K(76, V=dict(p=(0, 0, 0), r=(-1.0, 0, 0)), L=HOLD_LOAF, loaf=1), K(84, L=HOLD_LOAF, V=EYE, loaf=1)],
     events={"Bite": 20, "Bite2": 38}, tempo=1.3)
# --- kneeling by the dog, one pet, rising
clip("Kneel", 28, [K(0), K(5, V=dict(p=(0, 2.0, -1.0), r=(-2.0, 0, 0)), R=shifted(REST_R, (0, 1, 0))),
                   K(18, "in", V=dict(p=(0, -66.0, 5.5), r=(9.0, 0, 0)), R=shifted(REST_R, (0, 3, 0))),
                   K(22, V=dict(p=(0, -62.0, 5.0), r=(6.0, 0, 0))), K(28, V=KNEEL_V, R=REST_R)])
clip("KneelHold", 60, [K(0, V=KNEEL_V), K(60, V=KNEEL_V)], loop=True, breath=0.5)
PET_DOWN = arm((-3.0, -7.0, 47.0), (0.05, -0.5, 0.86), (0.0, 0.86, 0.5), (-1.0, -0.4, -0.4), 0.1)
clip("Pet", 21, [K(0, V=KNEEL_V), K(3, V=KNEEL_V, R=shifted(REST_R, (0, 1.5, -2.0))), K(8, "out", V=KNEEL_V, R=PET_DOWN),
                 K(15, V=KNEEL_V, R=shifted(PET_DOWN, (0.0, -5.0, -13.0), f=(0.05, -0.25, 0.97))),
                 K(18, V=KNEEL_V, R=shifted(REST_R, (0, 2.0, 0))), K(21, V=KNEEL_V)], events={"Petted": 11})
clip("Rise", 26, [K(0, V=KNEEL_V), K(5, V=dict(p=(0, -66.0, 7.0), r=(10.0, 0, 0))),
                  K(19, "out", V=dict(p=(0, 1.5, 0), r=(-1.5, 0, 0))), K(26, V=EYE)])
# --- lifting and carrying the dog (it is heavy) and putting it down
SCOOP_R = arm((-16.0, -33.0, 46.0), (0.15, -0.55, 0.82), (-1.0, 0.0, 0.1), (-1.0, -0.3, -0.6), 0.2)
SCOOP_L = arm((16.0, -33.0, 46.0), (-0.15, -0.55, 0.82), (1.0, 0.0, 0.1), (1.0, -0.3, -0.6), 0.2)
CRADLE_R = arm((-9.0, -15.0, 44.0), (0.95, -0.25, 0.15), (0.2, 0.97, 0.0), (-1.0, -0.6, -0.4), 0.5)
CRADLE_L = arm((8.0, -48.0, 36.0), (-0.9, 0.1, 0.4), (0.0, -1.0, 0.0), (1.0, -1.0, -0.3), 0.5)
clip("LiftDog", 42, [K(0, V=KNEEL_V), K(9, "io", V=LEAN_V, R=SCOOP_R, L=SCOOP_L),
                     K(13, V=LEAN_V, R=shifted(SCOOP_R, g=0.6), L=shifted(SCOOP_L, g=0.6)),
                     K(17, V=dict(p=(0, -74.0, 19.0), r=(30.0, 0, 0)), R=shifted(SCOOP_R, (0, -1.0, 0), g=0.65), L=shifted(SCOOP_L, (0, -1.0, 0), g=0.65)),
                     K(34, "in", V=dict(p=(0, 0.8, 0), r=(-1.0, 0, 0)), R=CRADLE_R, L=CRADLE_L),
                     K(38, V=dict(p=(0, -1.5, 0.0), r=(2.0, 0, 0)), R=shifted(CRADLE_R, (0, -1.5, 0)), L=shifted(CRADLE_L, (0, -1.5, 0))),
                     K(42, V=EYE, R=CRADLE_R, L=CRADLE_L)], events={"Lifted": 14})
clip("CarryDog", 40, [K(0, R=CRADLE_R, L=CRADLE_L), K(40, R=CRADLE_R, L=CRADLE_L)], loop=True, breath=0.6, squirm=1.0)
clip("PutDownDog", 36, [K(0, R=CRADLE_R, L=CRADLE_L), K(3, V=dict(p=(0, 1.0, -0.5), r=(-1.0, 0, 0)), R=CRADLE_R, L=CRADLE_L),
                        K(15, "io", V=LEAN_V, R=SCOOP_R, L=SCOOP_L),
                        K(18, V=dict(p=(0, -71.0, 17.0), r=(27.0, 0, 0)), R=shifted(SCOOP_R, (0, 1.0, -1.0), g=0.1), L=shifted(SCOOP_L, (0, 1.0, -1.0), g=0.1)),
                        K(32, "out", V=dict(p=(0, 0.8, 0), r=(-1.0, 0, 0)), R=REST_R, L=LOW_L), K(36, V=EYE)], events={"Released": 15})
# --- P4: kneel before the banner with the head bowed; a blow taken without raising a hand
clip("KneelBow", 34, [K(0), K(5, V=dict(p=(0, 2.0, -1.0), r=(-2.0, 0, 0))), K(18, "in", V=dict(p=(0, -66.0, 6.0), r=(15.0, 0, 0)), R=LOW_R),
                      K(23, V=KNEEL_V, R=LOW_R), K(31, "out", V=dict(p=BOW_V["p"], r=(65.0, 0, 0)), R=BOW_R, L=BOW_L), K(34, V=BOW_V, R=BOW_R, L=BOW_L)])
clip("BowHold", 60, [K(0, V=BOW_V, R=BOW_R, L=BOW_L), K(60, V=BOW_V, R=BOW_R, L=BOW_L)], loop=True, breath=0.4)
clip("Blow", 18, [K(0), K(2, "snap", V=dict(p=(3.0, -2.0, -5.0), r=(-6.0, 9.0, -8.0)), R=shifted(REST_R, (1.0, 4.0, -3.0), g=1.0)),
                  K(6, V=dict(p=(-0.8, -0.5, -1.0), r=(1.5, -2.0, 2.0)), R=shifted(REST_R, (0.0, -3.5, -1.0), g=0.95)),
                  K(11, V=dict(p=(0.3, 0, 0), r=(-0.5, 0.6, -0.6)), R=shifted(REST_R, (0.0, -1.0, 0.0), g=0.85)),
                  K(18, R=shifted(REST_R, g=0.8))], tempo=1.4)
# --- the blade: drawn from the left hip, held ready, raised, the strike, sheathed again
HIP_R = arm((12.0, -55.0, 12.0), (-0.3, -0.7, 0.6), (-0.6, 0.3, 0.7), (-1.0, -0.2, -1.0), 0.95)
DRAWING = sword((-2.0, -30.0, 30.0), (0.55, 0.3, 0.78), (-0.4, 0.8, -0.3), (-1.0, -1.0, -0.4))
clip("Draw", 22, [K(0), K(5, R=shifted(HIP_R, g=0.3)), K(8, R=HIP_R, blade=1),
                  K(14, R=DRAWING, blade=1), K(19, R=shifted(READY, (-1.0, 1.5, 1.5)), blade=1, two=1.0),
                  K(22, R=READY, blade=1, two=1.0)], events={"Drawn": 8})
clip("Ready", 60, [K(0, R=READY, blade=1, two=1.0), K(60, R=READY, blade=1, two=1.0)], loop=True, breath=0.35)
clip("Raise", 20, [K(0, R=READY, blade=1, two=1.0), K(4, R=shifted(READY, (0.5, -2.0, 1.0)), blade=1, two=1.0),
                   K(16, R=shifted(RAISED, (-1.0, 1.2, -1.0)), blade=1, two=1.0), K(20, R=RAISED, blade=1, two=1.0)])
clip("RaisedHold", 60, [K(0, R=RAISED, blade=1, two=1.0), K(60, R=RAISED, blade=1, two=1.0)], loop=True, breath=0.6, squirm=0.12)
def strike_keys():
    """An overhead cut, every part in one plane. The wind-up: from the raised guard the hands rise and draw back
    while the blade tips further back over the head, and it holds there a beat. The cut: the blade accelerates
    forward and down the centre line as the arms push out, lands with the tip at head height, checks just past it
    and settles pointing at what it cut (from the eye the tip falls from the top of the view to its middle; a
    blade carried level or lower hides behind the fists)."""
    keys = [K(0, R=RAISED, blade=1, two=1.0),
            K(10, R=vertical(-38.0, W_RAISE * 0.3 + W_OVER * 0.7, (-0.85, -0.3, -0.35)), blade=1, two=1.0,
              V=dict(p=(0, 0.4, -0.4), r=(-1.0, 0, 0))),
            K(14, R=vertical(-48.0, W_OVER, POLE_UP), blade=1, two=1.0, V=dict(p=(0, 0.6, -0.6), r=(-1.5, 0, 0))),
            K(18, R=vertical(-50.0, W_OVER + V(0.0, 0.4, -0.3), POLE_UP), blade=1, two=1.0,     # the beat's hold
              V=dict(p=(0, 0.6, -0.6), r=(-1.5, 0, 0)))]
    # 2. the cut: fast and through. The blade falls from over the head on the upper left, curving down to the right,
    # through the target and on toward the floor; the hands push out, then sweep down to the right hip, and the
    # eyes follow the blade down. It is still at speed when the hands reach the bottom.
    cut = 8
    POLE_OUT = (-0.9, -0.45, -0.3)              # elbows out to the sides while the hands come over, then they drop
    for i in range(1, cut + 1):
        t = i / float(cut)
        u = t ** 1.6
        phi = -50.0 + 200.0 * u
        w = W_OVER * ((1 - t) ** 2) + W_OUT * (2 * t * (1 - t)) + W_LOW * (t * t)
        view = dict(p=(0, 0.6 - 3.0 * u, -0.6 + 6.0 * u), r=(-1.5 + 20.0 * u, 0, 0))
        if t < 0.5:
            pole = tuple(lerp(a, c, smooth(t / 0.5)) for a, c in zip(POLE_UP, POLE_OUT))
        else:
            pole = tuple(lerp(a, c, smooth((t - 0.5) / 0.5)) for a, c in zip(POLE_OUT, POLE_CUT))
        keys.append(K(18 + i, R=vertical(phi, w, pole), blade=1, two=1.0, V=view))
    # 3. the stop: three frames to brake, a held moment with the blade low, then the head comes back up
    end = 18 + cut
    for i in range(1, 4):
        e = 1 - (1 - i / 3.0) ** 2
        w = W_LOW * (1 - e) + W_FLOOR * e
        keys.append(K(end + i, R=vertical(150.0 - 5.0 * e, w, POLE_CUT), blade=1, two=1.0,
                      V=dict(p=(0, -2.4 - 0.4 * e, 5.4 + 0.4 * e), r=(18.5 + 2.0 * e, 0, 0))))
    keys.append(K(end + 10, R=STRUCK, V=dict(p=(0, -2.6, 5.6), r=(19.5, 0, 0)), blade=1, two=1.0))
    keys.append(K(end + 26, R=STRUCK, V=EYE, blade=1, two=1.0))
    return keys


clip("Strike", 52, strike_keys(), events={"Struck": 25}, tempo=1.0)
clip("Sheathe", 24, [K(0, R=shifted(STRUCK, (0.5, -1.0, 0)), blade=1, two=1.0), K(5, R=shifted(STRUCK, (0, 1.0, -2.0)), blade=1, two=0.0),
                     K(13, R=HIP_R, blade=1), K(15, R=HIP_R, blade=0), K(24, "out", R=REST_R)])
clip("SheatheReady", 24, [K(0, R=READY, blade=1, two=1.0), K(5, R=shifted(READY, (0, -2.0, -2.0)), blade=1, two=0.0),
                          K(13, R=HIP_R, blade=1), K(15, R=HIP_R, blade=0), K(24, "out", R=REST_R)])


NUM_PARTS = [(side, k) for side in ("R", "L") for k in ("p", "f", "b", "pole", "g")] + [("V", "p"), ("V", "r"), ("two", None)]


def flat(st):
    out = []
    for side, k in NUM_PARTS:
        v = st[side] if k is None else st[side][k]
        out.extend(v if isinstance(v, tuple) else (v,))
    return out


def unflat(vals, like):
    out = {k: (dict(v) if isinstance(v, dict) else v) for k, v in like.items()}
    i = 0
    for side, k in NUM_PARTS:
        v = like[side] if k is None else like[side][k]
        n = len(v) if isinstance(v, tuple) else 1
        piece = tuple(vals[i:i + n]) if isinstance(v, tuple) else vals[i]
        if k is None:
            out[side] = piece
        else:
            out[side][k] = piece
        i += n
    return out


def key_states(c):
    if "_states" not in c:
        cur = dict(BASE)
        states = []
        for (kf, ease, st) in c["keys"]:
            cur = dict(cur); cur.update(st)
            states.append((kf, ease, cur, flat(cur)))
        c["_states"] = states
    return c["_states"]


def tangents(c):
    """Per key and per channel slope: the average of the neighbouring slopes, flattened to zero where the curve
    turns back (so nothing overshoots a key that is a peak or a hold). Loops wrap; one-shots start and end still."""
    if "_tan" in c:
        return c["_tan"]
    st = key_states(c)
    n, m = len(st), len(st[0][3])
    tan = [[0.0] * m for _ in range(n)]
    for i in range(n):
        if (i == 0 or i == n - 1) and not c["loop"]:
            continue
        if c["loop"] and (i == 0 or i == n - 1):
            ia, ib = n - 2, 1
            ta, tb = st[ia][0] - c["frames"], st[ib][0]
            ti = 0.0
        else:
            ia, ib = i - 1, i + 1
            ta, tb, ti = st[ia][0], st[ib][0], st[i][0]
        for j in range(m):
            ya, yi, yb = st[ia][3][j], st[i if not (c["loop"] and i == n - 1) else 0][3][j], st[ib][3][j]
            d0, d1 = (yi - ya) / max(ti - ta, 1e-3), (yb - yi) / max(tb - ti, 1e-3)
            tan[i][j] = 0.0 if d0 * d1 <= 0 else (2 * d0 * d1) / (d0 + d1)   # harmonic mean keeps it monotone
    c["_tan"] = tan
    return tan


def evaluate(c, f):
    """The state at frame f (may be fractional) of a clip, plus the moving hold."""
    if c["loop"]:
        f = f % c["frames"]
    st = key_states(c)
    tan = tangents(c)
    if f <= st[0][0]:
        out = dict(st[0][2])
    elif f >= st[-1][0]:
        out = dict(st[-1][2])
    else:
        for i in range(len(st) - 1):
            f0, f1 = st[i][0], st[i + 1][0]
            if f0 <= f <= f1:
                h = float(max(f1 - f0, 1))
                u = (f - f0) / h
                ease = st[i + 1][1]
                if ease != "io":
                    u = EASE[ease](u)
                h00, h10 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u
                h01, h11 = -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
                y0, y1 = st[i][3], st[i + 1][3]
                vals = [h00 * a + h10 * h * ta + h01 * b + h11 * h * tb for a, b, ta, tb in zip(y0, y1, tan[i], tan[i + 1])]
                out = unflat(vals, st[i][2])
                for k in ("loaf", "slip", "blade"):
                    out[k] = st[i + 1][2][k] if f >= f1 else st[i][2][k]
                break
    # moving hold: breath on the view and a slow drift of the hands; the dog squirms in the arms
    n = c["frames"]
    ph = 2 * math.pi * f / (n if c["loop"] else 90.0)
    br = c["breath"]
    v = dict(out["V"]); v["p"] = (v["p"][0], v["p"][1] + br * 0.6 * math.sin(ph), v["p"][2])
    out["V"] = v
    sq = 2 * math.pi * f / (n if c["loop"] else 40.0)
    for tag, k in (("R", 1.0), ("L", -1.0)):
        a = dict(out[tag])
        dx = br * 0.5 * math.sin(ph + 1.1 * k) + c["squirm"] * (1.6 * math.sin(2 * sq + k) + 0.8 * math.sin(3 * sq + 0.5))
        dy = br * math.sin(ph + 0.6) + c["squirm"] * 1.2 * math.sin(2 * sq + 2 * k)
        a["p"] = (a["p"][0] + dx, a["p"][1] + dy, a["p"][2])
        out[tag] = a
    return out


def two_hands(r, pole=None):
    """The left hand closed on the grip below the right: same blade line, backs of both hands the same way."""
    fR = vnorm(r["f"])
    bR = perp(vnorm(r["b"]), fR).normal()
    a = math.radians(GRIP_TILT)
    d = ((bR ^ fR) * math.cos(a) + fR * math.sin(a)).normal()        # the blade, out of the right fist's diagonal grip
    palm_r = V(*r["p"]) + fR * 5.2 - bR * 1.8
    palm_l = palm_r - d * 9.5
    rp = r.get("pole", (-1.0, -1.0, -0.4))
    pole_l = (-rp[0], rp[1], rp[2])
    # the left fist turns on the grip to line up with its own forearm, like the right (a few passes: the wrist
    # moves as the hand turns)
    fL = ((-d) ^ bR).normal()
    bL = bR
    for _ in range(3):
        wrist = palm_l - fL * 5.2 + bL * 1.8
        fore = (wrist - elbow_at("L", tuple(wrist), pole_l)).normal()
        fL = grip_fingers(d, fore, bR)
        xL = ((fL * math.sin(a) - d) * (1.0 / math.cos(a))).normal()   # the left hand's local X points to the pommel
        bL = (fL ^ xL).normal()
    wrist = palm_l - fL * 5.2 + bL * 1.8
    return arm(tuple(wrist), tuple(fL), tuple(bL), pole_l, 1.0)


def blend_arm(a, b, w):
    return {k: interp(a[k], b[k], w) for k in a}


def finger_turns(tag, gs):
    """Per finger joint rotations (x curls toward the palm); gs holds each finger's grip, index to little finger,
    then the thumb's: each was read a little later on the clip, so the fingers close one after another."""
    s = SIDES[tag]
    out = {}
    g = gs[4]
    for k, (fname, *_rest) in enumerate(finger_layout(s)):
        gk = min(1.0, max(0.0, gs[k]))
        spread = (1.0 - g) * (k - 1.5) * 3.0 * s
        out[fname + tag + "1"] = euler_q(12 + 72 * gk, spread, 0)
        out[fname + tag + "2"] = euler_q(10 + 75 * gk, 0, 0)
    out["Thumb" + tag + "1"] = euler_q(10 + 22 * g, s * (8 + 30 * g), -s * 10 * g)
    out["Thumb" + tag + "2"] = euler_q(8 + 40 * g, 0, 0)
    return out


ROT_KEYS = {}        # joint -> list of (frame, quaternion local)
POS_KEYS = {"View": []}
SCALE_KEYS = {"LoafBone": [], "SlipBone": [], "BladeBone": []}
for k in J:
    ROT_KEYS[k] = []

timeline = []
t0 = 0
GAP = 4
prev_hand = {}
for c in CLIPS:
    n = c["frames"]
    timeline.append({"name": c["name"], "start": t0, "frames": n, "loop": c["loop"], "speed": 0.0,
                     "events": [{"name": k, "frame": v} for k, v in c["events"].items()]})
    for f in range(n + 1):
        st = evaluate(c, f)
        T = t0 + f
        vq = euler_q(*st["V"]["r"])
        POS_KEYS["View"].append((T, V(*st["V"]["p"])))
        ROT_KEYS["View"].append((T, vq))
        lag = lambda d: evaluate(c, f - d if c["loop"] else max(0.0, f - d))
        hand_lag, finger_lag = lag(2.0), [lag(d) for d in (2.5, 3.2, 3.9, 4.6, 2.0)]
        for tag in SIDES:
            a = dict(st[tag])
            # follow-through: the hand turns a beat after the forearm moves, the fingers after the hand
            a["f"], a["b"] = hand_lag[tag]["f"], hand_lag[tag]["b"]
            gs = [x[tag]["g"] for x in finger_lag]
            if tag == "L" and st["two"] > 0.001:
                r = dict(st["R"]); r["f"], r["b"] = hand_lag["R"]["f"], hand_lag["R"]["b"]
                held = two_hands(r)
                a = blend_arm(a, held, smooth(st["two"]))
                gs = [lerp(g, 1.0, smooth(st["two"])) for g in gs]
            q_s, q_e, q_h = solve_arm(tag, a["p"], a["f"], a["b"], a["pole"], vq)
            # locals: shoulder's parent is View (identity in view space), elbow under shoulder, hand under elbow
            ROT_KEYS["Shoulder" + tag].append((T, q_s * om.MQuaternion()))
            ROT_KEYS["Elbow" + tag].append((T, q_e * q_s.inverse()))
            ROT_KEYS["Hand" + tag].append((T, q_h * q_e.inverse()))
            for jn, q in finger_turns(tag, gs).items():
                ROT_KEYS[jn].append((T, q))
        for prop, bone in (("loaf", "LoafBone"), ("slip", "SlipBone"), ("blade", "BladeBone")):
            SCALE_KEYS[bone].append((T, 1.0 if st[prop] else 0.001))
    t0 += n + 1 + GAP
last = t0

# The joints were built with world-aligned axes, so a joint's local rotation is relative to its parent's frame,
# which at bind is the world frame too: the quaternions above are exactly the joints' rotations.
mc.playbackOptions(minTime=0, maxTime=last, animationStartTime=0, animationEndTime=last)


def key_rot(node, keys):
    ts = [k[0] for k in keys]
    eul = []
    prev = None
    for _, q in keys:
        e = q.asEulerRotation()
        if prev is not None:
            e = e.closestSolution(prev)
        eul.append(e)
        prev = e
    for axis, attr in enumerate(("rotateX", "rotateY", "rotateZ")):
        vals = [math.degrees((e.x, e.y, e.z)[axis]) for e in eul]
        set_curve(node, attr, ts, vals)


def set_curve(node, attr, ts, vals):
    fn = oma.MFnAnimCurve()
    sel2 = om.MSelectionList(); sel2.add(node + "." + attr)
    plug = sel2.getPlug(0)
    fn.create(plug, oma.MFnAnimCurve.kAnimCurveTA if attr.startswith("rotate") else oma.MFnAnimCurve.kAnimCurveTL
              if attr.startswith("translate") else oma.MFnAnimCurve.kAnimCurveTU)
    times = om.MTimeArray([om.MTime(t, om.MTime.kNTSCFrame) for t in ts])
    if attr.startswith("rotate"):
        vals = [math.radians(v) for v in vals]
    fn.addKeys(times, om.MDoubleArray(vals), oma.MFnAnimCurve.kTangentLinear, oma.MFnAnimCurve.kTangentLinear)


for k, keys in ROT_KEYS.items():
    if keys:
        key_rot(J[k], keys)
for axis, attr in enumerate(("translateX", "translateY", "translateZ")):
    set_curve(J["View"], attr, [t for t, _ in POS_KEYS["View"]], [(p.x, p.y, p.z)[axis] for _, p in POS_KEYS["View"]])
for bone, keys in SCALE_KEYS.items():
    for attr in ("scaleX", "scaleY", "scaleZ"):
        set_curve(J[bone], attr, [t for t, _ in keys], [v for _, v in keys])

mc.currentTime(0)
mc.file(rename=MA)
mc.file(save=True, type="mayaAscii")
os.makedirs(OUT, exist_ok=True)
mc.loadPlugin("fbxmaya", quiet=True)
mc.select([J["View"], model, loaf, slip, blade] + [p for p, _ in props])
mel.eval("FBXResetExport")
mel.eval("FBXExportSmoothingGroups -v true")
mel.eval("FBXExportSkins -v true")
mel.eval("FBXExportUpAxis y")
mel.eval("FBXExportBakeComplexAnimation -v true")
mel.eval("FBXExportBakeComplexStart -v 0")
mel.eval("FBXExportBakeComplexEnd -v %d" % last)
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
with open(JSON, "w") as fh:
    json.dump({"fps": FPS, "walkSpeed": 0.0, "runSpeed": 0.0, "clips": timeline}, fh, indent=1)
print(NAME, "verts", len(points), "clips", len(CLIPS), "frames", last, "->", FBX)
