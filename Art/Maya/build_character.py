"""Builds a character in Maya: the body, suit, gloves and cape as one connected model on the game's skeleton, plus a
blindfold as its own piece for those who wear one (Pip's comes off at dusk). Hair and swords are separate pieces.

Run headless:  mayapy build_character.py pip      (or celine)
Writes Art/Maya/<Name>.ma (open it in Maya to edit by hand), PrescriptGame/Assets/_Prescript/Models/Characters/<Name>.fbx
and <Name>_Paint.png. Each character's size and costume is one entry of SPECS.

Units are centimetres, feet on the ground at the origin, +Y up, +Z the way the character faces. Unity mirrors X on import, so
Maya's +X is the character's left (Unity's ArmL and HipL sit at Maya +X).
Bones carry the names the game looks for: Torso, HipL/Knee, HipR/Knee, ArmL/Elbow, ArmR/Elbow, Head, and the cape's
chains Cape_00 .. Cape_15, two bones each, which the game swings.
"""
import json
import math
import os
import sys

import maya.standalone

maya.standalone.initialize(name="python")
import maya.cmds as mc
import maya.mel as mel
import maya.api.OpenMaya as om
import maya.api.OpenMayaAnim as oma

# height: the game's h (1 = 1.8 m tall). width: scales the body, limbs and cape across, for stockier or slimmer people.
# cape: "short" ends at the elbows, parted under a brooch; "long" falls to the ankles, open down the front.
# suit: "proselyte" (belted jacket, gold piping) or "proxy" (three-piece suit: lapels, waistcoat, shirt and tie, gold
# toe caps). buttons: heights of the gold buttons down the front, in h.
SPECS = {
    "pip": dict(name="Pip", height=0.97, width=1.0, blindfold=True, cape="short", slit=(-34.0, -14.0), brooch=True,
                suit="proselyte", belt=True, buttons=(0.98, 1.05, 1.12), detail="hero"),
    "proselyte": dict(name="Proselyte", height=1.0, width=1.05, blindfold=True, cape="short", slit=(-34.0, -14.0),
                      brooch=True, suit="proselyte", belt=True, buttons=(1.0, 1.08, 1.16), detail="npc"),
    # The Thumb's Soldato: no Index, so no cape, no blindfold and no gold. A crimson coat with sleeves, its skirt from
    # the belt to the knees and open down the front; a fedora; a stockier build.
    "thumb": dict(name="Thumb", height=1.04, width=1.12, blindfold=False, cape="coat", slit=(-12.0, 12.0), brooch=False,
                  suit="thumb", belt=True, buttons=(1.0, 1.1, 1.2, 1.3), detail="npc", hat=True),
    # A local: a hip-length work jacket over a grey shirt, a stout build; hair is added in the game.
    "local": dict(name="Local", height=0.98, width=1.16, blindfold=False, cape="coat", hem=0.79, slit=(-26.0, 26.0),
                  brooch=False, suit="civilian", belt=False, buttons=(1.02, 1.12, 1.22), detail="npc",
                  coat={"base": "#5a5148", "shade": "#36302a", "ink": "#100d0a"}, shirt="#8f8b82"),
    # Hwan, the baker: the local's stout build in a blue-grey work shirt, sleeves rolled to the elbow, an off-white apron
    # open at the back (its skirt on the swinging bones, the bib painted on the chest) and a white baker's cap.
    "hwan": dict(name="Hwan", height=0.98, width=1.18, blindfold=False, cape="coat", hem=0.4, slit=(115.0, 245.0),
                 brooch=False, suit="baker", belt=True, buttons=(), detail="hero", hat="cap",
                 coat={"base": "#ebe4d2", "shade": "#bdb4a3", "ink": "#4d463d"},
                 shirt_pal={"base": "#5b6a7c", "shade": "#36404e", "ink": "#0d1118"},
                 hair={"base": "#6e6a64", "shade": "#48443f", "ink": "#171512"}),   # greying, under the cap
    "celine": dict(name="Celine", height=1.06, width=1.0, blindfold=False, cape="long", slit=(-30.0, 30.0),
                   brooch=False, suit="proxy", belt=False, buttons=(1.08, 1.17, 1.235, 1.3), detail="hero"),
}
SPEC = SPECS[sys.argv[1] if len(sys.argv) > 1 else "pip"]
NAME = SPEC["name"]

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
CHARS = os.path.join(ROOT, "PrescriptGame", "Assets", "_Prescript", "Models", "Characters")
FBX = os.path.join(CHARS, NAME + ".fbx")
MA = os.path.join(HERE, NAME + ".ma")

H = SPEC["height"] * 100.0           # the height scale, in cm
W = SPEC["width"]
LONG = SPEC["cape"] == "long"
COAT = SPEC["cape"] == "coat"          # a coat's skirt: from the belt down, on the same swinging bones as a cape
HIP_Y = 6.0 + 0.78 * H
KNEE_Y = HIP_Y - 0.36 * H
SHOULDER_Y = 1.4 * H
ELBOW_Y = SHOULDER_Y - 0.3 * H
WRIST_Y = ELBOW_Y - 0.27 * H
ANKLE_Y = 8.0                        # the ankle, where the shoe meets the leg
WAIST_Y = 0.93 * H                   # where the chest's weight hands over to the pelvis's
HEAD_Y = 1.47 * H + 17.0
HEAD_R = 14.0                        # skull radius: about six heads to the body (the art bible's proportions)
HEAD_K = HEAD_R / 16.0               # the hair and blindfold were drawn for a 16 cm skull
LEG_X, ARM_X = 7.6 * W, 20.5 * W     # hip and shoulder joints, off the centre line
CAPE_TOP, CAPE_SHOULDER = 1.47 * H, 1.395 * H
CAPE_MID, CAPE_HEM = (0.8 * H, 0.13 * H) if LONG else (1.25 * H, 1.12 * H)
CAPE_FLARE = (6.5, 7.5) if LONG else (2.5, 3.0)   # how much wider and deeper the cape is at the hem than the shoulder
CAPE_RX, CAPE_RZ = 28.0 * W, 20.0 * W   # the cape's half-width and half-depth at the shoulder
if COAT:
    CAPE_TOP = CAPE_SHOULDER = 0.93 * H    # under the belt, where the coat's painted top half meets its skirt
    CAPE_HEM = SPEC.get("hem", 0.42) * H
    CAPE_MID = (CAPE_TOP + CAPE_HEM) / 2
    CAPE_FLARE = (2.0, 1.5) if SPEC["suit"] == "thumb" else (6.0, 4.5)   # the Soldato's coat hangs close to the legs
    CAPE_RX, CAPE_RZ = 16.5 * W, 13.8 * W
CAPE_COLS = 16
SLIT = SPEC["slit"]                  # the cape parts here: under Pip's brooch (Maya -X is the right), or down the front


def in_slit(phi):
    """Whether phi lies in the parting; a parting across the back (Hwan's apron) runs past 180."""
    return SLIT[0] < phi < SLIT[1] or SLIT[0] < phi + 360.0 < SLIT[1]
OPEN_BELOW = CAPE_TOP + 1.0 if COAT else CAPE_TOP - 4.0 if LONG else CAPE_SHOULDER - 1.0   # the parting runs from this height to the hem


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
CIVIL = SPEC["suit"] in ("thumb", "civilian", "baker")    # outside the Index: no gold anywhere
BAKER = SPEC["suit"] == "baker"
GOLD = material("M_Metal", (0.4, 0.4, 0.4)) if CIVIL else material("M_GoldTrim", (0.85, 0.68, 0.3))
SKIN = material("M_Skin", (0.87, 0.7, 0.55))
PAINT = material("M_%sPaint" % NAME, (1.0, 1.0, 1.0))   # one painted texture for the whole model (paint_character.py)
PNG = os.path.join(CHARS, NAME + "_Paint.png")
ATLAS_JSON = os.path.join(HERE, NAME + "_atlas.json")


def assign(node, mat):
    mc.sets(node, edit=True, forceElement=mat + "SG")


# ---------------------------------------------------------------- mesh helpers
RINGS = {}                            # part -> [(world y, v)], so the painter can find a height on a part


def mesh(name, verts, faces, uvs=None, face_uvs=None):
    pts = om.MPointArray([om.MPoint(*v) for v in verts])
    fn = om.MFnMesh()
    obj = fn.create(pts, [len(f) for f in faces], [i for f in faces for i in f])
    if uvs:
        fn.setUVs([u for u, _ in uvs], [v for _, v in uvs])
        fn.assignUVs([len(f) for f in faces], [i for f in (face_uvs or faces) for i in f])
    return mc.rename(om.MFnDependencyNode(obj).name(), name)


def arc_v(rings, xs=1.0):
    """v from 0 at the first ring to 1 at the last, by length along the profile."""
    d = [0.0]
    for (y0, r0), (y1, r1) in zip(rings, rings[1:]):
        d.append(d[-1] + math.hypot(y1 - y0, (r1 - r0) * xs))
    return [x / (d[-1] or 1.0) for x in d]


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
    vs = arc_v(rings)
    half = sides // 2
    col = lambda s: (s - half) % sides                  # the seam at the back, the front at u = 0.5
    uvs = [(c / sides, vs[k]) for k in range(n) for c in range(sides + 1)]
    g = lambda k, c: k * (sides + 1) + c
    face_uvs = []
    for k in range(n - 1):
        for s in range(sides):
            c = col(s)
            face_uvs.append([g(k, c), g(k, c + 1), g(k + 1, c + 1), g(k + 1, c)])
    if cap_bottom:
        verts.append((cx, cy + rings[0][0], cz))
        p = len(verts) - 1
        for s in range(sides):
            c = col(s)
            uvs.append(((c + 0.5) / sides, 0.0))
            faces.append([p, (s + 1) % sides, s])
            face_uvs.append([len(uvs) - 1, g(0, c + 1), g(0, c)])
    if cap_top:
        verts.append((cx, cy + rings[-1][0], cz))
        p = len(verts) - 1
        top = (n - 1) * sides
        for s in range(sides):
            c = col(s)
            uvs.append(((c + 0.5) / sides, 1.0))
            faces.append([p, top + s, top + (s + 1) % sides])
            face_uvs.append([len(uvs) - 1, g(n - 1, c), g(n - 1, c + 1)])
    RINGS[name] = [(cy + y, v) for (y, _), v in zip(rings, vs)]
    return mesh(name, verts, faces, uvs, face_uvs)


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
    x = LEG_X * side
    leg = lathe("Leg%s" % ("L" if side > 0 else "R"),
                [(6.0 + d * H, r * W) for d, r in ((0.0, 4.0), (0.06, 4.4), (0.2, 5.6), (0.3, 4.9), (0.37, 5.2), (0.5, 6.3), (0.66, 7.0), (0.78, 7.4))],
                12, (x, 0.0, 0.0), cap_bottom=True, cap_top=False)
    assign(leg, FORMAL); parts.append(leg)
    shoe = lathe("Shoe%s" % ("L" if side > 0 else "R"), [(1.2, 4.2), (3.0, 5.0), (6.0, 4.9), (8.2, 3.7)], 12,
                 (x, 0.0, 3.8), zscale=2.25)
    assign(shoe, FORMAL); parts.append(shoe)
    sole = lathe("Sole%s" % ("L" if side > 0 else "R"), [(0.0, 4.4), (1.4, 4.55)], 12, (x, 0.0, 3.8), zscale=2.3)
    assign(sole, GOLD); parts.append(sole)

BODY = [(y, r * W) for y, r in ((0.8 * H, 14.6), (0.86 * H, 15.6), (0.95 * H, 13.6), (1.04 * H, 13.8), (1.16 * H, 15.8),
                                 (1.26 * H, 17.2), (1.34 * H, 17.6), (1.4 * H, 16.6), (1.44 * H, 12.6), (1.47 * H, 7.0))]
BODY_Z = 0.7


def body_radius(y):
    for (y0, r0), (y1, r1) in zip(BODY, BODY[1:]):
        if y0 <= y <= y1:
            return r0 + (r1 - r0) * (y - y0) / (y1 - y0)
    return BODY[-1][1]


body = lathe("Body", BODY, 16, zscale=BODY_Z)
# Depth by height, so the side view has a chest in front and a seat behind instead of one flat slab.
DEPTH = [(0.78 * H, 0.0, 0.0), (0.86 * H, 0.9, 2.6), (0.95 * H, 0.2, 0.4), (1.04 * H, 0.6, 0.0), (1.2 * H, 2.4, 0.4),
         (1.3 * H, 2.0, 0.8), (1.4 * H, 0.6, 0.6), (1.47 * H, 0.0, 0.0)]       # (height, front push, back push) in cm


def depth_push(y):
    for (y0, f0, b0), (y1, f1, b1) in zip(DEPTH, DEPTH[1:]):
        if y0 <= y <= y1:
            t = (y - y0) / (y1 - y0)
            t = t * t * (3 - 2 * t)
            return f0 + (f1 - f0) * t, b0 + (b1 - b0) * t
    return 0.0, 0.0


sel = om.MSelectionList(); sel.add(body)
fn_body = om.MFnMesh(sel.getDagPath(0))
pts = fn_body.getPoints(om.MSpace.kWorld)
for i, q in enumerate(pts):
    front, back = depth_push(q.y)
    q.z += front * max(0.0, q.z) / 12.0 if q.z > 0 else -back * max(0.0, -q.z) / 12.0
fn_body.setPoints(pts, om.MSpace.kWorld)
assign(body, FORMAL); parts.append(body)
if SPEC["belt"]:
    belt = lathe("Belt", [(0.88 * H, body_radius(0.88 * H) + 0.5), (0.93 * H, body_radius(0.93 * H) + 0.5)], 16, zscale=0.72, cap_bottom=False, cap_top=False)
    assign(belt, FORMAL); parts.append(belt)
    buckle = None if BAKER else lathe("Buckle", [(0.885 * H, 2.4), (0.925 * H, 2.4)], 4, (0, 0, (body_radius(0.905 * H) + 0.5) * 0.72 + 0.3), zscale=0.35)
    if buckle:                         # the baker's apron string has no buckle
        assign(buckle, GOLD); parts.append(buckle)
for i, y in enumerate(SPEC["buttons"]):
    b = ball("Button%d" % i, 1.0, (0.0, y * H, body_radius(y * H) * BODY_Z + 0.3), sides=8, rows=6)
    assign(b, GOLD); parts.append(b)
neck = lathe("Neck", [(1.44 * H, 5.0), (HEAD_Y - 6.0, 4.6)], 10, cap_bottom=False, cap_top=False)
assign(neck, SKIN); parts.append(neck)
head = ball("Skull", HEAD_R, (0.0, HEAD_Y, 0.0), scale=(0.95, 1.05, 0.98))
assign(head, SKIN); parts.append(head)

for side in (1, -1):
    x = ARM_X * side
    tag = "L" if side > 0 else "R"
    upper = lathe("Upper" + tag, [(y, r * W) for y, r in ((ELBOW_Y, 4.5), (ELBOW_Y + 0.1 * H, 4.9), (ELBOW_Y + 0.22 * H, 5.5),
                                                          (SHOULDER_Y - 1.0, 5.7), (SHOULDER_Y + 0.8, 5.1), (SHOULDER_Y + 2.2, 3.1))],
                  10, (x, 0.0, 0.0), cap_bottom=False, cap_top=True)
    fore = lathe("Fore" + tag, [(y, r * W) for y, r in ((WRIST_Y, 3.2), (WRIST_Y + 0.1 * H, 3.9), (WRIST_Y + 0.2 * H, 4.6), (ELBOW_Y + 0.5, 4.5))],
                 10, (x, 0.0, 0.0), cap_bottom=False, cap_top=False)
    hand_y = ELBOW_Y - 0.32 * H
    hand = ball("Hand" + tag, 5.0, (x, hand_y + 1.0, 0.8), scale=(0.5, 1.2, 0.95), sides=10, rows=8)
    # the thumb: a short capsule on the front of the hand, angled in toward the body and forward
    thumb = lathe("Thumb" + tag, [(-3.4, 0.5), (-2.9, 1.3), (0.0, 1.5), (0.7, 1.2)], 8, (0, 0, 0))
    mc.xform(thumb, rotation=(28, 0, 22 * side), translation=(x - 1.4 * side, hand_y + 2.2, 3.6), worldSpace=True)
    mc.makeIdentity(thumb, apply=True, translate=True, rotate=True)
    for p in (upper, fore, hand, thumb):
        assign(p, FORMAL); parts.append(p)

# ---------------------------------------------------------------- the cape: a stand-up collar, a yoke over the
# shoulders and a skirt, to the elbows and parted under the brooch, or to the ankles and open down the front. Gold
# edges the collar and the hem.
def body_extent(y):
    """The torso's half-width and its depth in front and behind at height y; below the torso, the two legs."""
    if y < BODY[0][0]:
        r = 7.4 * W
        return LEG_X + r, r, r
    r = body_radius(y)
    front, back = depth_push(y)
    return r, r * BODY_Z * (1 + front / 12.0), r * BODY_Z * (1 + back / 12.0)


def coat_radii(y):
    """A coat's skirt hangs from the body itself: snug at the belt, over the widest of the hips above it, then
    flaring to the hem. Returns half-width, front depth and back depth."""
    ex = ef = eb = 0.0
    yy = CAPE_TOP
    while yy >= y - 0.01:                              # the widest the body gets anywhere above: the cloth hangs over it
        bx, bf, bb = body_extent(yy)
        ex, ef, eb = max(ex, bx), max(ef, bf), max(eb, bb)
        yy -= 1.0
    t = max(0.0, (CAPE_TOP - y) / (CAPE_TOP - CAPE_HEM))
    k = min(1.0, (CAPE_TOP - CAPE_HEM) / (0.5 * H))     # a short jacket hangs straight; only a long coat flares
    off = 0.5 + 0.9 * t * k
    fx, fz = CAPE_FLARE[0] * t * t * k, CAPE_FLARE[1] * t * t * k
    return ex + off + fx, ef + off + fz, eb + off + fz


def cape_point(phi, y):
    """phi in degrees around the body, 0 = front. From the collar the yoke slopes out over the shoulders, then the
    skirt falls past the arms, flaring a little to the hem."""
    if COAT:
        rx, zf, zb = coat_radii(y)
        a = math.radians(phi)
        return (math.sin(a) * rx, y, math.cos(a) * (zf if math.cos(a) > 0 else zb))
    if y >= CAPE_SHOULDER:
        drop = (CAPE_TOP - y) / (CAPE_TOP - CAPE_SHOULDER)
        t = (math.acos(max(-1.0, min(1.0, 1.0 - drop))) / (math.pi / 2)) ** 0.7
        rx, rz = 10.5 + (CAPE_RX - 10.5) * t, 8.6 + (CAPE_RZ - 8.6) * t
    else:
        t = (CAPE_SHOULDER - y) / (CAPE_SHOULDER - CAPE_HEM)
        rx, rz = CAPE_RX + CAPE_FLARE[0] * t, CAPE_RZ + CAPE_FLARE[1] * t
    a = math.radians(phi)
    return (math.sin(a) * rx, y, math.cos(a) * rz)


cape_rows = [CAPE_TOP, CAPE_TOP - 0.6, CAPE_TOP - 2.2, CAPE_TOP - 4.6, CAPE_SHOULDER + 2.0, CAPE_SHOULDER + 0.5, CAPE_SHOULDER]
if COAT:                                 # closer rows over the hips, where the cloth turns from snug to hanging
    cape_rows = [CAPE_TOP - (CAPE_TOP - CAPE_HEM) * (k / 10.0) ** 1.4 for k in range(11)]
elif LONG:                               # more rows down the long skirt, so it bends smoothly where its bones meet
    cape_rows += [CAPE_SHOULDER - (CAPE_SHOULDER - CAPE_MID) * k / 4 for k in (1, 2, 3)] + [CAPE_MID]
    cape_rows += [CAPE_MID - (CAPE_MID - CAPE_HEM) * k / 5 for k in (1, 2, 3, 4)] + [CAPE_HEM]
else:
    cape_rows += [CAPE_MID + 6.0, CAPE_MID, CAPE_MID - 6.0, CAPE_HEM]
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
        if cape_rows[k + 1] < OPEN_BELOW and in_slit(phi):
            continue
        faces.append([index[(k, c)], index[(k, c + 1)], index[(k + 1, c + 1)], index[(k + 1, c)]])
cut = [-180.0 + 360.0 * (c + 0.5) / cape_cols for c in range(cape_cols)]
cut = [phi if phi > SLIT[0] else phi + 360.0 for phi in cut if in_slit(phi)]
half_col = 180.0 / cape_cols
SLIT_EDGES = (min(cut) - half_col, max(cut) + half_col)   # where the cloth really ends, on whole columns
prof = [(y, math.hypot(*cape_point(0.0, y)[0::2])) for y in reversed(cape_rows)]
cv = list(reversed(arc_v(prof)))
uvs = [(c / cape_cols, cv[k]) for k in range(len(cape_rows)) for c in range(cape_cols + 1)]
cape = mesh("Cape", verts, faces, uvs)
RINGS["Cape"] = list(zip(reversed(cape_rows), reversed(cv)))
mc.polyMergeVertex(cape, distance=0.01, constructionHistory=False)   # close the back seam
assign(cape, CLOAK)
if COAT:                               # the black shirt's mandarin collar, standing round the neck
    collar = lathe("Collar", [(1.425 * H, 7.4), (1.47 * H + 2.6, 6.4)], 16, zscale=0.92, cap_bottom=False, cap_top=False)
    assign(collar, FORMAL)
else:
    collar = lathe("Collar", [(CAPE_TOP - 1.0, 10.6), (CAPE_TOP + 2.8, 10.2)], 16, zscale=0.82, cap_bottom=False, cap_top=False)
    assign(collar, CLOAK)
collar_gold = lathe("CollarGold", [(CAPE_TOP + 2.4, 10.5), (CAPE_TOP + 3.4, 10.4)], 16, zscale=0.84, cap_bottom=False, cap_top=False)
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
    if in_slit(phi):
        continue
    faces.append([2 * c, 2 * c + 2, 2 * c + 3, 2 * c + 1])
hem = mesh("HemGold", verts, faces, [(c / cape_cols, dy) for c in range(cape_cols + 1) for dy in (0.0, 1.0)])
assign(hem, GOLD)
if COAT:                               # no gold edges: a plain hem, the cloth's own
    mc.delete(collar_gold, hem)
    parts += [cape, collar]
else:
    parts += [cape, collar, collar_gold, hem]
if SPEC["brooch"]:
    bx, by, bz = cape_point(-22.0, CAPE_SHOULDER + 2.0)
    brooch = lathe("Brooch", [(0.0, 2.6), (0.9, 2.6), (1.3, 1.6)], 12, (0, 0, 0), cap_bottom=True, cap_top=True)
    mc.xform(brooch, rotation=(90, -24, 0), translation=(bx * 1.03, by, bz * 1.03), worldSpace=True)
    mc.makeIdentity(brooch, apply=True, translate=True, rotate=True)
    assign(brooch, GOLD)
    parts.append(brooch)

# ---------------------------------------------------------------- the blindfold: its own piece, on the Head bone
blind_parts = []
if SPEC["blindfold"]:
    blind_parts = [lathe("Blindfold", [(HEAD_Y - 1.0, 16.2), (HEAD_Y + 4.6, 16.4)], 20, zscale=1.0, xscale=0.96, cap_bottom=False, cap_top=False)]
    assign(blind_parts[0], FORMAL)
    for tilt in (8.0, -8.0):
        g = lathe("BlindGold", [(-0.35, 16.7), (0.35, 16.7)], 20, (0, 0, 0), xscale=0.96, cap_bottom=False, cap_top=False)
        mc.xform(g, rotation=(0, 0, tilt), translation=(0, HEAD_Y + 1.8, 0), worldSpace=True)
        mc.makeIdentity(g, apply=True, translate=True, rotate=True)
        assign(g, GOLD)
        blind_parts.append(g)
if SPEC.get("hat") == "cap":           # a baker's cap: a soft white drum, a little fuller at the top, its own piece
    Y = HEAD_Y
    crown = lathe("Crown", [(Y + 4.6, 16.5), (Y + 9.0, 16.9), (Y + 13.2, 17.6), (Y + 14.6, 16.2), (Y + 15.2, 9.0)],
                  20, zscale=1.04, cap_bottom=False, cap_top=True)
    band = lathe("HatBand", [(Y + 4.4, 16.8), (Y + 6.6, 16.9)], 20, zscale=1.04, cap_bottom=False, cap_top=False)
    for hp in (crown, band):
        assign(hp, CLOAK)
        mc.xform(hp, rotation=(-6, 0, 0), pivots=(0, Y, 0), worldSpace=True)   # set back on the head
        mc.makeIdentity(hp, apply=True, rotate=True)
    blind_parts = [crown, band]
elif SPEC.get("hat"):                  # a fedora, drawn for the 16 cm skull like the blindfold and shrunk with it
    Y = HEAD_Y
    brim = lathe("Brim", [(Y + 5.2, 16.0), (Y + 5.0, 21.5), (Y + 5.6, 25.0), (Y + 6.4, 25.2), (Y + 6.4, 21.5), (Y + 6.8, 16.0)],
                 20, zscale=1.08, cap_bottom=False, cap_top=False)
    crown = lathe("Crown", [(Y + 6.0, 16.6), (Y + 12.0, 16.3), (Y + 17.0, 15.0), (Y + 19.6, 12.6), (Y + 20.6, 8.0)],
                  20, zscale=1.08, cap_bottom=False, cap_top=True)
    band = lathe("HatBand", [(Y + 6.4, 16.9), (Y + 9.6, 16.75)], 20, zscale=1.08, cap_bottom=False, cap_top=False)
    for hp in (brim, crown):
        assign(hp, FORMAL)
    assign(band, FORMAL)
    for hp in (brim, crown, band):              # tipped a little forward over the eyes
        mc.xform(hp, rotation=(7, 0, 0), pivots=(0, Y, 0), worldSpace=True)
        mc.makeIdentity(hp, apply=True, rotate=True)
    blind_parts = [brim, crown, band]
# ---------------------------------------------------------------- the texture atlas: each part its own rectangle
ATLAS = 2048
TILES = {                              # part: (x, y, w, h) in pixels from the top left, and what it is painted as
    "Cape": ((0, 0, 1024, 512), "white"), "Body": ((1024, 0, 1024, 512), "cloth"),
    "LegL": ((0, 512, 512, 512), "cloth"), "LegR": ((512, 512, 512, 512), "cloth"),
    "Skull": ((1024, 512, 512, 512), "skin"),
    "UpperL": ((1536, 512, 256, 256), "cloth"), "UpperR": ((1792, 512, 256, 256), "cloth"),
    "ForeL": ((1536, 768, 256, 256), "cloth"), "ForeR": ((1792, 768, 256, 256), "cloth"),
    "Collar": ((0, 1024, 512, 128), "white"), "CollarGold": ((512, 1024, 512, 64), "gold"),
    "HemGold": ((512, 1088, 512, 64), "gold"), "Belt": ((0, 1152, 512, 64), "cloth"),
    "Neck": ((0, 1216, 256, 128), "skin"), "Blindfold": ((512, 1152, 512, 128), "cloth"),
    "BlindGold": ((1024, 1024, 256, 32), "gold"), "BlindGold1": ((1024, 1056, 256, 32), "gold"),
    "ShoeL": ((1024, 1088, 256, 128), "leather"), "ShoeR": ((1280, 1088, 256, 128), "leather"),
    "SoleL": ((1024, 1216, 256, 32), "gold"), "SoleR": ((1280, 1216, 256, 32), "gold"),
    "HandL": ((1536, 1024, 128, 128), "cloth"), "HandR": ((1664, 1024, 128, 128), "cloth"),
    "ThumbL": ((1792, 1024, 64, 64), "cloth"), "ThumbR": ((1856, 1024, 64, 64), "cloth"),
    "Buckle": ((1920, 1024, 32, 32), "gold"), "Brooch": ((1536, 1152, 128, 128), "gold"),
}
for i, x in enumerate((1952, 1984, 2016, 1920)[:len(SPEC["buttons"])]):
    TILES["Button%d" % i] = ((x, 1024, 32, 32), "gold")
if SPEC["suit"] == "proxy":
    TILES["Collar"] = (TILES["Collar"][0], "gold")         # the Proxy's collar is gold
if CIVIL:
    for k in ("Body", "UpperL", "UpperR", "ForeL", "ForeR", "Cape"):
        TILES[k] = (TILES[k][0], "coat")
    TILES["Collar"] = (TILES["Collar"][0], "cloth")
    for k in [k for k, (_, kind) in TILES.items() if kind == "gold"]:
        TILES[k] = (TILES[k][0], "leather" if k.startswith("Sole") else "metal")
    TILES.update({"Crown": ((1024, 1280, 512, 256), "coat"), "Brim": ((1536, 1280, 512, 256), "coat"),
                  "HatBand": ((1024, 1536, 512, 64), "cloth")})
if BAKER:                              # shirt sleeves to the elbow, bare forearms and hands, the apron and cap in white
    for k in ("Body", "UpperL", "UpperR", "Collar"):
        TILES[k] = (TILES[k][0], "shirt")
    for k in ("ForeL", "ForeR", "HandL", "HandR", "ThumbL", "ThumbR"):
        TILES[k] = (TILES[k][0], "skin")
    for k in ("Belt", "Crown", "HatBand"):
        TILES[k] = (TILES[k][0], "coat")
TILES = {k: v for k, v in TILES.items() if mc.objExists(k)}
TILES["Lining"] = ((0, 1344, 1024, 512), "coat" if BAKER else "cloth" if COAT else "white")   # the cape's inside, made from the cape after it faces outward
RINGS["Lining"] = RINGS["Cape"]
PAD = 3


def place(node):
    """Moves the part's 0-1 UVs into its rectangle of the atlas."""
    (x, y, w, h), _ = TILES[node]
    sel = om.MSelectionList(); sel.add(node)
    fn = om.MFnMesh(sel.getDagPath(0))
    us, vs = fn.getUVs()
    u0, u1 = (x + PAD) / ATLAS, (x + w - PAD) / ATLAS
    v0, v1 = 1 - (y + h - PAD) / ATLAS, 1 - (y + PAD) / ATLAS
    fn.setUVs([u0 + (u1 - u0) * u for u in us], [v0 + (v1 - v0) * v for v in vs])
    assign(node, PAINT)


for node in parts + blind_parts:
    place(node)
with open(ATLAS_JSON, "w") as f:
    json.dump({"size": ATLAS, "pad": PAD,
               "tiles": {k: {"rect": r, "kind": kind, "rings": RINGS.get(k, [])} for k, (r, kind) in TILES.items()},
               "heights": {"knee": KNEE_Y, "elbow": ELBOW_Y, "wrist": WRIST_Y, "hip": HIP_Y, "head": HEAD_Y,
                           "cape_top": CAPE_TOP, "cape_shoulder": CAPE_SHOULDER, "cape_hem": CAPE_HEM,
                           "belt": 0.905 * H, "jacket_hem": 0.835 * H, "slit": SLIT, "head_k": HEAD_K,
                           "h": H, "buttons": [y * H for y in SPEC["buttons"]], "open_below": OPEN_BELOW,
                           "slit_edges": SLIT_EDGES},
               "style": {"suit": SPEC["suit"], "cape": SPEC["cape"], "blindfold": SPEC["blindfold"], "hat": SPEC.get("hat", False),
                         "coat": SPEC.get("coat"), "shirt": SPEC.get("shirt"), "shirt_pal": SPEC.get("shirt_pal"), "hair": SPEC.get("hair"),
                         "belt": SPEC["belt"]}}, f, indent=1)
import paint_character
paint_character.paint(ATLAS_JSON, PNG, detail=SPEC["detail"])
blindfold = None
if blind_parts:
    blindfold = mc.polyUnite(*blind_parts, name="Hat_Mesh" if SPEC.get("hat") else "Blindfold_Mesh", constructionHistory=False)[0]
    mc.xform(blindfold, scale=(HEAD_K, HEAD_K, HEAD_K), scalePivot=(0, HEAD_Y, 0), worldSpace=True)
    mc.makeIdentity(blindfold, apply=True, scale=True)

# ---------------------------------------------------------------- one connected model, smoothed once
for p in parts:
    bb = mc.exactWorldBoundingBox(p)
    cx, cy, cz = (bb[0] + bb[3]) / 2, (bb[1] + bb[4]) / 2, (bb[2] + bb[5]) / 2
    tall = (bb[4] - bb[1]) > 2.5 * max(bb[3] - bb[0], bb[5] - bb[2])
    face_out(p, (lambda c, cx=cx, cz=cz: om.MVector(cx, c.y, cz)) if tall else (lambda c, cx=cx, cy=cy, cz=cz: om.MVector(cx, cy, cz)))
# ---------------------------------------------------------------- the cape's lining: a copy just inside it, facing in,
# so the inside shows cloth (not the outline behind it) where the cape opens or swings
lining = mc.duplicate(cape, name="Lining")[0]
mc.polyNormal(lining, normalMode=0, userNormalMode=0, constructionHistory=False)
sel = om.MSelectionList(); sel.add(lining)
fn_lin = om.MFnMesh(sel.getDagPath(0))
pts = fn_lin.getPoints(om.MSpace.kWorld)
for q in pts:
    r = math.hypot(q.x, q.z)
    if r > 1e-3:
        k = max(0.0, r - 0.6) / r
        q.x *= k
        q.z *= k
fn_lin.setPoints(pts, om.MSpace.kWorld)
us, vs = fn_lin.getUVs()
(cx_, cy_, cw_, ch_), _ = TILES["Cape"]
(lx_, ly_, lw_, lh_), _ = TILES["Lining"]
fn_lin.setUVs([(lx_ + (u * ATLAS - cx_) * lw_ / cw_) / ATLAS for u in us],
              [1 - (ly_ + ((1 - v) * ATLAS - cy_) * lh_ / ch_) / ATLAS for v in vs])
assign(lining, PAINT)
parts.append(lining)
TAGS = {"cape": (1, 0, 0), "arm": (0, 1, 0), "head": (0, 0, 1), "leg": (1, 1, 0), "body": (0, 0, 0),
        "foot": (0, 1, 1), "hand": (1, 0, 1)}


def tag_of(p):
    if p in ("Cape", "Lining", "Collar", "CollarGold", "HemGold", "Brooch"):
        return "cape" if p in ("Cape", "Lining", "HemGold") else "body"
    if p.startswith(("Hand", "Thumb")):
        return "hand"
    if p.startswith(("Upper", "Fore")):
        return "arm"
    if p == "Skull":
        return "head"
    if p.startswith(("Shoe", "Sole")):
        return "foot"
    if p.startswith("Leg"):
        return "leg"
    return "body"


for p in parts:
    mc.polyColorPerVertex(p, rgb=TAGS[tag_of(p)], colorDisplayOption=True)
model = mc.polyUnite(*parts, name=NAME + "_Body", constructionHistory=False)[0]
mc.polySmooth(model, divisions=1, keepBorder=True, constructionHistory=False)
mc.polySoftEdge(model, angle=60, constructionHistory=False)
if blindfold:
    mc.polySoftEdge(blindfold, angle=60, constructionHistory=False)

# ---------------------------------------------------------------- the skeleton
# Torso is the root, at the feet, and carries the chest, arms and head. The Pelvis hangs from it at hip height and
# carries the legs, so the hips can tilt and twist against the shoulders; a coat's skirt hangs from the pelvis too.
# Feet turn at the ankle (heel strike, toe off) and hands at the wrist (so they can drag behind the forearm).
mc.select(clear=True)
torso = mc.joint(name="Torso", position=(0, 0, 0))
joints = {"Torso": torso}
mc.select(torso)
pelvis = mc.joint(name="Pelvis", position=(0, HIP_Y, 0))
joints["Pelvis"] = mc.ls(pelvis, long=True)[0]
for side, tag in ((1, "L"), (-1, "R")):
    mc.select(joints["Pelvis"])
    hip = mc.joint(name="Hip" + tag, position=(LEG_X * side, HIP_Y, 0))
    knee = mc.joint(name="Knee", position=(LEG_X * side, KNEE_Y, 0))
    foot = mc.joint(name="Foot", position=(LEG_X * side, ANKLE_Y, 0))
    joints["Hip" + tag], joints["Knee" + tag], joints["Foot" + tag] = mc.ls(hip, long=True)[0], mc.ls(knee, long=True)[0], mc.ls(foot, long=True)[0]
    mc.select(torso)
    arm = mc.joint(name="Arm" + tag, position=(ARM_X * side, SHOULDER_Y, 0))
    elbow = mc.joint(name="Elbow", position=(ARM_X * side, ELBOW_Y, 0))
    hand = mc.joint(name="Hand", position=(ARM_X * side, WRIST_Y, 0))
    joints["Arm" + tag], joints["Elbow" + tag], joints["Hand" + tag] = arm, mc.ls(elbow, long=True)[0], mc.ls(hand, long=True)[0]
mc.select(torso)
joints["Head"] = mc.joint(name="Head", position=(0, HEAD_Y, 0))
cape_bones = []
for i in range(CAPE_COLS):
    phi = -180.0 + 360.0 * (i + 0.5) / CAPE_COLS
    mc.select(joints["Pelvis"] if COAT else torso)
    b0 = mc.joint(name="Cape_%02d" % i, position=cape_point(phi, CAPE_SHOULDER))
    b1 = mc.joint(name="Cape_%02d_1" % i, position=cape_point(phi, CAPE_MID))
    mc.joint(name="Cape_%02d_End" % i, position=cape_point(phi, CAPE_HEM))
    cape_bones.append((mc.ls(b0, long=True)[0], mc.ls(b1, long=True)[0], phi))
for j in mc.ls(type="joint"):
    mc.setAttr(j + ".jointOrient", 0, 0, 0)

# ---------------------------------------------------------------- skin weights, set by rule
all_joints = mc.ls(type="joint", long=True)
skin = mc.skinCluster(all_joints, model, toSelectedBones=True, maximumInfluences=2, name=NAME + "Skin")[0]
sel = om.MSelectionList(); sel.add(model); sel.add(skin)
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
    kind = (c.r > 0.5, c.g > 0.5, c.b > 0.5)
    side = "L" if p.x > 0 else "R"
    if kind == (True, False, False):                   # the cape skirt: two chains, upper or lower bone by height
        if p.y > CAPE_SHOULDER + 0.5:
            w[jidx(joints["Pelvis"] if COAT else torso)] = 1.0
        else:
            if COAT:
                rx, zf, zb = coat_radii(p.y)
                phi = math.degrees(math.atan2(p.x / rx, p.z / (zf if p.z > 0 else zb)))
            else:
                phi = math.degrees(math.atan2(p.x / CAPE_RX, p.z / CAPE_RZ))
            f = (phi + 180.0) / (360.0 / CAPE_COLS) - 0.5
            i0 = int(math.floor(f)) % CAPE_COLS
            i1 = (i0 + 1) % CAPE_COLS
            t = f - math.floor(f)
            blend = 18.0 if LONG else 5.0
            low = smoothstep(CAPE_MID + blend, CAPE_MID - blend, p.y)
            for i, wt in ((i0, 1 - t), (i1, t)):
                b0, b1, _ = cape_bones[i]
                w[jidx(b0)] = w.get(jidx(b0), 0.0) + wt * (1 - low)
                w[jidx(b1)] = w.get(jidx(b1), 0.0) + wt * low
    elif kind == (False, False, True):
        w[jidx(joints["Head"])] = 1.0
    elif kind == (True, False, True):                  # hand and thumb
        w[jidx(joints["Hand" + side])] = 1.0
    elif kind == (False, True, True):                  # shoe and sole
        w[jidx(joints["Foot" + side])] = 1.0
    elif kind == (False, True, False):                 # upper arm and forearm; the cuff follows the hand a little
        t = smoothstep(ELBOW_Y + 4, ELBOW_Y - 4, p.y)
        wrist = smoothstep(WRIST_Y + 3, WRIST_Y - 1, p.y) * 0.5
        w[jidx(joints["Arm" + side])] = 1 - t
        w[jidx(joints["Elbow" + side])] = t - wrist
        if wrist > 0:
            w[jidx(joints["Hand" + side])] = wrist
    elif kind == (True, True, False):                  # the leg: pelvis, thigh, shin, and the ankle into the foot
        t = smoothstep(KNEE_Y + 5, KNEE_Y - 5, p.y)
        top = smoothstep(HIP_Y + 2, HIP_Y - 8, p.y)
        ankle = smoothstep(ANKLE_Y + 5, ANKLE_Y - 1, p.y)
        w[jidx(joints["Hip" + side])] = (1 - t) * top
        w[jidx(joints["Knee" + side])] = t * (1 - ankle)
        w[jidx(joints["Pelvis"])] = (1 - t) * (1 - top)
        if ankle > 0:
            w[jidx(joints["Foot" + side])] = ankle
    else:                                              # the body: chest above the waist, pelvis below
        low = smoothstep(WAIST_Y + 0.06 * H, WAIST_Y - 0.06 * H, p.y)
        w[jidx(torso)] = 1 - low
        if low > 0:
            w[jidx(joints["Pelvis"])] = low
    # keep the two strongest, as the game skins with two bones
    top2 = sorted(w.items(), key=lambda kv: -kv[1])[:2]
    total = sum(val for _, val in top2) or 1.0
    for k, val in top2:
        weights[v * n_infl + k] = val / total

comp = om.MFnSingleIndexedComponent()
vcomp = comp.create(om.MFn.kMeshVertComponent)
comp.setCompleteData(len(points))
fn_skin.setWeights(dag, vcomp, om.MIntArray(list(range(n_infl))), weights, normalize=False)

print(NAME + "_Body faces", mc.polyEvaluate(model, face=True), "verts", mc.polyEvaluate(model, vertex=True), "bones", n_infl)

if blindfold:
    mc.skinCluster([joints["Head"]], blindfold, toSelectedBones=True, maximumInfluences=1, name="BlindfoldSkin")
for node in (model,):
    for cs in mc.polyColorSet(node, query=True, allColorSets=True) or []:
        mc.polyColorSet(node, delete=True, colorSet=cs)
mc.file(rename=MA)
mc.file(save=True, type="mayaAscii")

os.makedirs(os.path.dirname(FBX), exist_ok=True)
mc.loadPlugin("fbxmaya", quiet=True)
mc.select([n for n in (model, blindfold, torso) if n])
mel.eval("FBXResetExport")
mel.eval("FBXExportSmoothingGroups -v true")
mel.eval("FBXExportSkins -v true")
mel.eval("FBXExportUpAxis y")
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
print("WROTE", FBX)
