"""Shared pieces for the painted static models (buildings and props), run inside mayapy.

Parts are placed in the game's own coordinates: metres, Unity axes, Unity rotations. The kit turns them into Maya's
centimetres and mirrors X, because Unity mirrors X when it imports an FBX.

Every painted face is projected flat on its own plane and fitted to one region of the model's texture atlas, so the
painter (paint_static.py) paints each region knowing which face it covers. Parts that glow (lit windows, neon, bulbs)
keep their own named materials and the game's glowing materials replace them on import.
"""
import json
import math
import os

import maya.standalone

try:
    maya.standalone.initialize(name="python")
except RuntimeError:
    pass
import maya.cmds as mc
import maya.mel as mel
import maya.api.OpenMaya as om

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
MODELS = os.path.join(ROOT, "PrescriptGame", "Assets", "_Prescript", "Models")
M = 100.0                                     # metres to centimetres
UP = om.MVector(0, 1, 0)


# ---------------------------------------------------------------- materials
def material(name, rgb=(1.0, 1.0, 1.0)):
    if mc.objExists(name):
        return name
    sh = mc.shadingNode("lambert", asShader=True, name=name)
    mc.setAttr(sh + ".color", *rgb, type="double3")
    sg = mc.sets(renderable=True, noSurfaceShader=True, empty=True, name=name + "SG")
    mc.connectAttr(sh + ".outColor", sg + ".surfaceShader")
    return name


def assign(node, mat):
    mc.sets(node, edit=True, forceElement=mat + "SG")


# ---------------------------------------------------------------- the atlas
class Atlas:
    """Regions of one texture, packed in shelves from the top left. Rects are (x, y, w, h) in pixels."""

    def __init__(self, size, pad=3):
        self.size, self.pad = size, pad
        self.tiles = {}
        self.x = self.y = self.row = 0

    def add(self, name, w, h, kind, **info):
        w, h = int(w), int(h)
        if self.x + w > self.size:
            self.x, self.y, self.row = 0, self.y + self.row, 0
        if self.y + h > self.size:
            raise ValueError("atlas full at " + name)
        self.tiles[name] = {"rect": [self.x, self.y, w, h], "kind": kind, **info}
        self.x += w
        self.row = max(self.row, h)
        return name

    def swatch(self, name, kind, px=48):
        """A material's three tones in a row: what faces up, what faces sideways, what faces down."""
        return self.add(name, px * 3, px, kind, swatch=True)

    def uv(self, name, part=None):
        x, y, w, h = self.tiles[name]["rect"]
        if part is not None:                           # one of a swatch's three squares
            w //= 3
            x += w * ("top", "side", "bottom").index(part)
        p, s = self.pad, float(self.size)
        return (x + p) / s, 1 - (y + h - p) / s, (x + w - p) / s, 1 - (y + p) / s

    def save(self, path, **extra):
        with open(path, "w") as f:
            json.dump({"size": self.size, "pad": self.pad, "tiles": self.tiles, **extra}, f, indent=1)


# ---------------------------------------------------------------- parts, in the game's coordinates
def to_maya(p):
    return (-p[0] * M, p[1] * M, p[2] * M)


def _place(node, pos, rot):
    rx, ry, rz = rot
    mc.xform(node, rotateOrder="zxy", rotation=(rx, -ry, -rz), translation=to_maya(pos), worldSpace=True)
    mc.makeIdentity(node, apply=True, translate=True, rotate=True, scale=True)
    return node


def box(name, centre, size, rot=(0, 0, 0)):
    sx, sy, sz = size
    node = mc.polyCube(name=name, width=sx * M, height=sy * M, depth=sz * M, constructionHistory=False)[0]
    return _place(node, centre, rot)


def prism(name, sides, r_bottom, r_top, height, base, rot=(0, 0, 0)):
    """A tapered n-sided column standing on its base point, like the game's LowPoly.Prism."""
    verts, faces = [], []
    for y, r in ((0.0, r_bottom), (height, r_top)):
        for s in range(sides):
            a = 2 * math.pi * (s + 0.5) / sides
            verts.append((math.sin(a) * r * M, y * M, math.cos(a) * r * M))
    for s in range(sides):
        s1 = (s + 1) % sides
        faces.append([s, sides + s, sides + s1, s1])
    faces.append(list(range(sides)))
    faces.append(list(range(2 * sides - 1, sides - 1, -1)))
    node = _mesh(name, verts, faces)
    return _place(node, base, rot)


def ball(name, r, centre, sides=8, rows=6):
    node = mc.polySphere(name=name, radius=r * M, subdivisionsAxis=sides, subdivisionsHeight=rows, constructionHistory=False)[0]
    return _place(node, centre, (0, 0, 0))


def _mesh(name, verts, faces):
    fn = om.MFnMesh()
    obj = fn.create(om.MPointArray([om.MPoint(*v) for v in verts]), [len(f) for f in faces], [i for f in faces for i in f])
    node = mc.rename(om.MFnDependencyNode(obj).name(), name)
    # make the faces point outward
    sel = om.MSelectionList(); sel.add(node)
    m = om.MFnMesh(sel.getDagPath(0))
    c = sum((om.MVector(m.getPoint(i)) for i in range(m.numVertices)), om.MVector()) / m.numVertices
    out = 0.0
    for f in range(m.numPolygons):
        ids = m.getPolygonVertices(f)
        fc = sum((om.MVector(m.getPoint(i)) for i in ids), om.MVector()) / len(ids)
        out += m.getPolygonNormal(f) * (fc - c)
    if out < 0:
        mc.polyNormal(node, normalMode=0, userNormalMode=0, constructionHistory=False)
    return node


# ---------------------------------------------------------------- painting faces into the atlas
def facing(n):
    """'top', 'bottom', or which side a face points to in the game's axes: 'front' (-Z), 'back', 'left' (-X), 'right'."""
    if n.y > 0.7:
        return "top"
    if n.y < -0.7:
        return "bottom"
    gx, gz = -n.x, n.z                                  # back to the game's axes
    if abs(gz) >= abs(gx):
        return "front" if gz < 0 else "back"
    return "left" if gx < 0 else "right"


def paint_faces(node, atlas, pick, mat):
    """Projects every face of the node flat and fits it to the rect pick(facing) names in the atlas.
    pick returns a tile name, a (tile, part) pair for a swatch, or None to leave the face on its own UVs."""
    sel = om.MSelectionList(); sel.add(node)
    fn = om.MFnMesh(sel.getDagPath(0))
    us, vs, counts, ids = [], [], [], []
    for f in range(fn.numPolygons):
        n = fn.getPolygonNormal(f, om.MSpace.kWorld)
        where = facing(n)
        choice = pick(where)
        if isinstance(choice, tuple):
            u0, v0, u1, v1 = atlas.uv(*choice)
        else:
            u0, v0, u1, v1 = atlas.uv(choice)
        if where in ("top", "bottom"):
            t, b = om.MVector(-1, 0, 0), om.MVector(0, 0, 1 if where == "top" else -1)
        else:
            h = om.MVector(n.x, 0, n.z).normalize()
            t, b = (UP ^ h).normalize(), UP                  # u runs to the viewer's right, v up
        pts = [om.MVector(fn.getPoint(i, om.MSpace.kWorld)) for i in fn.getPolygonVertices(f)]
        a = [p * t for p in pts]
        c = [p * b for p in pts]
        a0, a1, c0, c1 = min(a), max(a), min(c), max(c)
        for ai, ci in zip(a, c):
            us.append(u0 + (u1 - u0) * (ai - a0) / ((a1 - a0) or 1.0))
            vs.append(v0 + (v1 - v0) * (ci - c0) / ((c1 - c0) or 1.0))
            ids.append(len(us) - 1)
        counts.append(len(pts))
    fn.clearUVs()
    fn.setUVs(us, vs)
    fn.assignUVs(counts, ids)
    assign(node, mat)


def swatch_part(tile):
    """The usual pick for a small part: its top, sides and underside take the swatch's three tones."""
    return lambda where: (tile, where if where in ("top", "bottom") else "side")


# ---------------------------------------------------------------- one model, out to the game
def export_static(nodes, name, fbx, ma):
    node = mc.polyUnite(*nodes, name=name, constructionHistory=False)[0] if len(nodes) > 1 else mc.rename(nodes[0], name)
    mc.polySoftEdge(node, angle=30, constructionHistory=False)
    mc.delete(node, constructionHistory=True)
    mc.file(rename=ma)
    mc.file(save=True, type="mayaAscii")
    os.makedirs(os.path.dirname(fbx), exist_ok=True)
    mc.loadPlugin("fbxmaya", quiet=True)
    mc.select(node)
    mel.eval("FBXResetExport")
    mel.eval("FBXExportSmoothingGroups -v true")
    mel.eval("FBXExportUpAxis y")
    mel.eval('FBXExport -f "{}" -s'.format(fbx.replace("\\", "/")))
    print(name, "faces", mc.polyEvaluate(node, face=True), "->", fbx)
    return node


def solid(name, verts, faces, base, rot=(0, 0, 0)):
    """A closed mesh from vertices in the game's metres (around its base point), each face wound to point outward."""
    pts = [(-x * M, y * M, z * M) for x, y, z in verts]
    cx = [sum(p[i] for p in pts) / len(pts) for i in range(3)]
    fixed = []
    for f in faces:
        a, b, c = (pts[i] for i in f[:3])
        u = [b[i] - a[i] for i in range(3)]
        v = [c[i] - a[i] for i in range(3)]
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        fc = [sum(pts[i][k] for i in f) / len(f) for k in range(3)]
        out = sum(n[k] * (fc[k] - cx[k]) for k in range(3))
        fixed.append(list(f) if out > 0 else list(reversed(f)))
    fn = om.MFnMesh()
    obj = fn.create(om.MPointArray([om.MPoint(*p) for p in pts]), [len(f) for f in fixed], [i for f in fixed for i in f])
    node = mc.rename(om.MFnDependencyNode(obj).name(), name)
    return _place(node, base, rot)


def gable(name, w, d, rise, base, rot=(0, 0, 0)):
    """A pitched roof w wide (its ridge runs along x) and d deep, standing on its base point."""
    v = [(-w / 2, 0, -d / 2), (w / 2, 0, -d / 2), (w / 2, 0, d / 2), (-w / 2, 0, d / 2), (-w / 2, rise, 0), (w / 2, rise, 0)]
    return solid(name, v, [[0, 1, 2, 3], [0, 1, 5, 4], [3, 2, 5, 4], [0, 4, 3], [1, 2, 5]], base, rot)


def wedge(name, w, d, rise, base, rot=(0, 0, 0)):
    """One sloping roof (a lean-to or a sawtooth): flat at the front edge, rise high along the back edge."""
    v = [(-w / 2, 0, -d / 2), (w / 2, 0, -d / 2), (w / 2, 0, d / 2), (-w / 2, 0, d / 2), (-w / 2, rise, d / 2), (w / 2, rise, d / 2)]
    return solid(name, v, [[0, 1, 2, 3], [0, 1, 5, 4], [3, 2, 5, 4], [0, 4, 3], [1, 2, 5]], base, rot)
