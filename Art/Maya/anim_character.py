"""Keys a character's locomotion in Maya: stand, walk and run loops for the body, the cape's bone chains and the hair,
on one timeline, so nothing in the game is simulated. Each moving part follows the body a little late (overlap):
the lower cape bone later than the upper one, the hair tips later than their roots.

Run headless:  mayapy anim_character.py pip
Reads Art/Maya/<Name>.ma (from build_character.py); writes Art/Maya/<Name>_Anim.ma (open it in Maya to change the keys
by hand) and PrescriptGame/Assets/_Prescript/Models/Characters/Anim/<Name>_Anim.fbx, the skeleton with the keys.
The game cuts the timeline into clips by the ranges in CLIPS, which it reads from <Name>_Anim.json.

The poses are written in the game's frame (x to the character's right, as Unity sees it) and turned into Maya's here:
Unity mirrors X on import, so rotations about Y and Z and translation along X change sign.
"""
import json
import math
import os
import sys

import maya.standalone

maya.standalone.initialize(name="python")
import maya.cmds as mc
import maya.mel as mel

WHO = (sys.argv[1] if len(sys.argv) > 1 else "pip").lower()
NAME = WHO.capitalize()
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, NAME + ".ma")
MA = os.path.join(HERE, NAME + "_Anim.ma")
OUT_DIR = os.path.join(HERE, "..", "..", "PrescriptGame", "Assets", "_Prescript", "Models", "Characters", "Anim")
FBX = os.path.normpath(os.path.join(OUT_DIR, NAME + "_Anim.fbx"))
FPS = 30

# Ground speed each loop is keyed for, in m/s, and how many frames one full cycle (two steps) takes.
CLIPS = {
    "Idle": {"start": 0, "frames": 90, "speed": 0.0},
    "Walk": {"start": 100, "frames": 27, "speed": 1.4},
    "Run": {"start": 140, "frames": 16, "speed": 4.5},
}

# Hair bones the game builds on the head, per character: name -> (parent, position in the head's frame, cm).
HAIR = {
    "pip": {
        "HairFringe_0": ("Head", (0.0, 9.0, 11.0)), "HairFringe_End": ("HairFringe_0", (0.0, -6.0, 3.0)),
        "Ahoge_0": ("Head", (0.0, 19.0, -6.0)), "Ahoge_1": ("Ahoge_0", (0.6, 4.6, 1.0)), "Ahoge_End": ("Ahoge_1", (1.6, 2.2, 4.6)),
    },
}

mc.file(SRC, open=True, force=True)
mc.currentUnit(time="ntsc")      # 30 fps

def j(path):
    found = mc.ls(path, long=True)
    if not found:
        raise RuntimeError("no joint " + path)
    return found[0]

TORSO = j("Torso")
HEAD = j("Torso|Head")
HIP = {s: j("Torso|Hip" + s) for s in "LR"}
KNEE = {s: j("Torso|Hip%s|Knee" % s) for s in "LR"}
ARM = {s: j("Torso|Arm" + s) for s in "LR"}
ELBOW = {s: j("Torso|Arm%s|Elbow" % s) for s in "LR"}
HIP_Y = mc.xform(HIP["L"], query=True, worldSpace=True, translation=True)[1]
HEIGHT = mc.xform(HEAD, query=True, worldSpace=True, translation=True)[1] / 160.0   # 1 for a 1.8 m person

# The cape: each chain's top and lower bone, and where around the body it hangs (0 = front, +90 = the left side).
CAPE = []
for top in sorted(mc.listRelatives(TORSO, children=True, type="joint", fullPath=True) or []):
    short = top.split("|")[-1]
    if not short.startswith("Cape_"):
        continue
    low = (mc.listRelatives(top, children=True, type="joint", fullPath=True) or [None])[0]
    x, _, z = mc.xform(top, query=True, worldSpace=True, translation=True)
    phi = math.degrees(math.atan2(x, z))           # Maya +x is the character's left
    CAPE.append((top, low, phi))

HAIR_J = {}
for name, (parent, pos) in HAIR.get(WHO, {}).items():
    par = HEAD if parent == "Head" else HAIR_J[parent]
    mc.select(par)
    jt = mc.joint(name=name)
    mc.xform(jt, translation=pos, objectSpace=True)
    mc.setAttr(jt + ".jointOrient", 0, 0, 0)
    HAIR_J[name] = mc.ls(jt, long=True)[0]


def lerp(a, b, t):
    return a + (b - a) * t


def outward(phi, deg):
    """Euler (game frame) that lifts a hanging cape bone at phi outward from the body by deg."""
    a = math.radians(phi)
    # Maya: tip (0,-1,0) toward (sin, 0, cos): rx = -deg*cos, rz = deg*sin. Into the game frame rz flips.
    return (-deg * math.cos(a), 0.0, -deg * math.sin(a))


def add(*eulers):
    return tuple(sum(e[i] for e in eulers) for i in range(3))


def locomotion(p, run):
    """The body at cycle phase p (radians) of a walk (run 0) or run (run 1). Returns rotations and the torso offset."""
    pose = {}
    thigh, fold = lerp(24, 38, run), lerp(46, 92, run)
    lean = lerp(3, 11, run)
    roll = 2.2 * (1 - 0.5 * run) * math.cos(p)

    def knee(q):
        return 5 + 8 * max(0.0, math.cos(q + 0.9)) + fold * max(0.0, -math.cos(q + 0.3)) ** 1.4

    pose[HIP["L"]] = (thigh * math.sin(p) - lean, 0, -roll)
    pose[HIP["R"]] = (-thigh * math.sin(p) - lean, 0, -roll)
    pose[KNEE["L"]] = (knee(p), 0, 0)
    pose[KNEE["R"]] = (knee(p + math.pi), 0, 0)
    swing, lag = lerp(20, 34, run), math.sin(p - 0.35)
    base, extra = lerp(8, 72, run), lerp(18, 26, run)
    pose[ARM["L"]] = (-swing * lag, 0, 0)
    pose[ARM["R"]] = (swing * lag, 0, 0)
    pose[ELBOW["L"]] = (-(base + extra * max(0.0, math.sin(p - 0.7))), 0, 0)
    pose[ELBOW["R"]] = (-(base + extra * max(0.0, -math.sin(p - 0.7))), 0, 0)
    pose[TORSO] = (lean, 0, roll)
    pose[HEAD] = (-lean * 0.55 + 2 * run * math.cos(2 * p - 0.5), 0, -roll * 0.8)
    rise = lerp(2.2, 4.5, run) * HEIGHT * math.cos(2 * p)                 # cm
    shift = -1.8 * HEIGHT * (1 - 0.6 * run) * math.cos(p)
    # Lean about the hips, not the feet: move the root so the hips stay put.
    a = math.radians(lean)
    pivot_z = HIP_Y * math.sin(a)
    pivot_y = HIP_Y * (1 - math.cos(a))
    offset = (shift, rise + pivot_y, -pivot_z)

    # The cape: lifted outward a little by the air (most at the back), lifting with each bounce a beat late, and
    # swinging side to side with the hips, the lower bone later and further than the upper.
    for top, low, phi in CAPE:
        back = max(0.0, -math.cos(math.radians(phi)))
        air = lerp(2.0, 20.0, run) * (0.25 + 0.75 * back)
        bounce = lerp(2.5, 6.0, run) * (0.5 + 0.5 * math.cos(2 * p - 1.1))
        sway = lerp(4.0, 2.5, run)
        pose[top] = add(outward(phi, air + bounce), (0, 0, sway * math.cos(p - 0.7)))
        if low:
            pose[low] = add(outward(phi, lerp(1.0, 9.0, run) * (0.3 + 0.7 * back) + bounce * 0.8),
                            (0, 0, 1.3 * sway * math.cos(p - 1.4)))

    # Hair: the fringe bobs a beat after each step and blows back at a run; the loose strand whips later still.
    if "HairFringe_0" in HAIR_J:
        pose[HAIR_J["HairFringe_0"]] = (lerp(2.5, 6.0, run) * math.cos(2 * p - 1.0) - lerp(0, 9, run), 0, 1.5 * math.cos(p - 0.8))
    if "Ahoge_0" in HAIR_J:
        pose[HAIR_J["Ahoge_0"]] = (lerp(5, 9, run) * math.cos(2 * p - 0.9) - lerp(2, 18, run), 0, 4 * math.cos(p - 0.8))
        pose[HAIR_J["Ahoge_1"]] = (lerp(7, 12, run) * math.cos(2 * p - 1.6) - lerp(2, 14, run), 0, 6 * math.cos(p - 1.5))
    return pose, offset


def idle(p):
    """Standing: one slow breath a loop, the weight drifting from foot to foot, the cape and hair barely moving."""
    pose = {}
    breath = math.sin(p)
    pose[TORSO] = (0.4 * breath, 0, 0.8 * math.sin(p + 0.4))
    pose[HEAD] = (1.2 * math.sin(p - 0.6), 1.5 * math.sin(p * 1 + 1.3), -0.6 * math.sin(p + 0.4))
    for s, k in (("L", 1), ("R", -1)):
        pose[HIP[s]] = (0, 0, -0.8 * math.sin(p + 0.4))
        pose[KNEE[s]] = (3 + 1.5 * k * math.sin(p + 0.4), 0, 0)
        pose[ARM[s]] = (1.0 * math.sin(p - 0.4), 0, k * -(1.5 + 0.8 * breath))
        pose[ELBOW[s]] = (-(6 + 1.5 * math.sin(p - 0.9)), 0, 0)
    for top, low, phi in CAPE:
        pose[top] = add(outward(phi, 0.8 + 0.6 * math.sin(p - 0.8)), (0, 0, 0.8 * math.sin(p - 0.5)))
        if low:
            pose[low] = add(outward(phi, 0.6 * math.sin(p - 1.4)), (0, 0, 1.0 * math.sin(p - 1.1)))
    if "HairFringe_0" in HAIR_J:
        pose[HAIR_J["HairFringe_0"]] = (1.0 * math.sin(p - 0.7), 0, 0)
    if "Ahoge_0" in HAIR_J:
        pose[HAIR_J["Ahoge_0"]] = (3 * math.sin(p - 0.6), 0, 2 * math.sin(p * 2 - 0.3))
        pose[HAIR_J["Ahoge_1"]] = (4 * math.sin(p - 1.2), 0, 3 * math.sin(p * 2 - 0.9))
    return pose, (0.0, 0.6 * HEIGHT * breath, 0.0)


ALL = [TORSO, HEAD] + list(HIP.values()) + list(KNEE.values()) + list(ARM.values()) + list(ELBOW.values()) \
    + [b for c in CAPE for b in c[:2] if b] + list(HAIR_J.values())
REST_T = mc.getAttr(TORSO + ".translate")[0]


def key(frame, pose, offset):
    for jt in ALL:
        rx, ry, rz = pose.get(jt, (0.0, 0.0, 0.0))
        mc.setKeyframe(jt, attribute="rotateX", time=frame, value=rx)
        mc.setKeyframe(jt, attribute="rotateY", time=frame, value=-ry)
        mc.setKeyframe(jt, attribute="rotateZ", time=frame, value=-rz)
    ox, oy, oz = offset
    for axis, v in zip("XYZ", (REST_T[0] - ox, REST_T[1] + oy, REST_T[2] + oz)):
        mc.setKeyframe(TORSO, attribute="translate" + axis, time=frame, value=v)


for clip, c in CLIPS.items():
    n = c["frames"]
    for f in range(n + 1):                         # the last key repeats the first, so the loop closes
        p = 2 * math.pi * f / n
        pose, offset = idle(p) if clip == "Idle" else locomotion(p, 1.0 if clip == "Run" else 0.0)
        key(c["start"] + f, pose, offset)
mc.keyTangent(ALL, inTangentType="spline", outTangentType="spline")
mc.playbackOptions(minTime=0, maxTime=max(c["start"] + c["frames"] for c in CLIPS.values()))

mc.file(rename=MA)
mc.file(save=True, type="mayaAscii")

os.makedirs(OUT_DIR, exist_ok=True)
mc.loadPlugin("fbxmaya", quiet=True)
mc.select(TORSO)
mel.eval("FBXResetExport")
mel.eval("FBXExportUpAxis y")
mel.eval("FBXExportSkins -v false")
mel.eval("FBXExportBakeComplexAnimation -v true")
mel.eval("FBXExportBakeComplexStart -v 0")
mel.eval("FBXExportBakeComplexEnd -v %d" % max(c["start"] + c["frames"] for c in CLIPS.values()))
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
with open(os.path.join(OUT_DIR, NAME + "_Anim.json"), "w") as fh:
    json.dump({"fps": FPS, "clips": CLIPS}, fh, indent=1)
print("WROTE", FBX, "cape chains", len(CAPE), "hair bones", len(HAIR_J))
