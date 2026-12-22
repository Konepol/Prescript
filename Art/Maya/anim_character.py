"""Keys every move a character makes in the game, in Maya, on one timeline: standing, walking and running, the story
actions (bow, kneel, cower, fall, lunge, laugh, nod) and the street's loops (talking, smoking, sitting, sweeping,
minding a stall). Nothing in the game is simulated: the cape, coat and hair are keyed here too.

The motion follows The Animator's Survival Kit (see animation_notes.md next to this file):
- The walk is built on its four positions, contact, down, passing and up, with the body lowest just after contact
  and highest just after passing; the feet roll heel to toe and stay planted (the legs are solved to them).
- Hips and shoulders counter-rotate, the hip of the swinging leg drops, the weight shifts over the standing foot.
- Arms swing opposite the legs and reach their extreme a little after contact; hands drag behind the forearm.
- Actions have anticipation, the action, an overshoot and a settle; holds keep moving (breath, small shifts).
- Loose parts (cape, coat, hair) follow the body a few frames late, the lower bone later than the upper one, and
  carry on past a stop before settling (overlap and follow-through). They are pushed out of the arms and legs.
- Each character walks in their own way (CHAR): Pip light and eager, Celine long and level, the Thumb heavy, Hwan
  stooped and tired.

Run headless:  mayapy anim_character.py pip
Reads Art/Maya/<Name>.ma (build_character.py); writes Art/Maya/<Name>_Anim.ma (the keys, to open and change by hand),
PrescriptGame/Assets/_Prescript/Models/Characters/Anim/<Name>_Anim.fbx (the skeleton with the keys) and
<Name>_Anim.json (where each clip sits on the timeline, whether it loops, the speeds the loops were keyed for).

Everything here is in Maya's frame: +X is the character's left, +Y up, +Z forward, centimetres and degrees.
Angle signs: rx+ tips an upright bone forward and swings a hanging one back; ry+ turns toward the left;
rz+ tips an upright bone to the right and swings a hanging one out to the left.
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

WHO = (sys.argv[1] if len(sys.argv) > 1 else "pip").lower()
NAME = WHO.capitalize()
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, NAME + ".ma")
MA = os.path.join(HERE, NAME + "_Anim.ma")
OUT_DIR = os.path.join(HERE, "..", "..", "PrescriptGame", "Assets", "_Prescript", "Models", "Characters", "Anim")
FBX = os.path.normpath(os.path.join(OUT_DIR, NAME + "_Anim.fbx"))
FPS = 30
V = om.MVector

# ---------------------------------------------------------------- who walks how
# walk/run: frames for one full cycle (two steps) and step length as a share of the leg; bounce: how far the body
# drops at the down position (cm); lean: forward lean (deg); swing: arm swing (deg); out: arms held off the body;
# twist/tilt: hips' turn and drop (deg); shift: weight over the standing foot (cm); elbow: resting bend;
# stoop: extra forward bend of the chest; head: head bob (deg); wide: extra stance width (cm); rifle: right arm
# carries the rifle (small swing, elbow bent so the butt clears the ground).
BASE = dict(walk=30, step=0.74, run=18, run_step=1.55, bounce=2.0, lean=3.0, swing=18.0, out=6.0, twist=6.0, tilt=3.5,
            shift=1.8, elbow=12.0, stoop=0.0, head=1.2, wide=0.0, rifle=False, idle_look=8.0, breath=1.0)
CHAR = {
    "pip": dict(walk=26, step=0.76, bounce=2.4, lean=4.0, swing=22.0, twist=7.0, tilt=4.0, head=1.8, idle_look=12.0),
    "proselyte": dict(walk=30, step=0.76, bounce=1.4, lean=2.0, swing=13.0, out=4.5, twist=5.0, tilt=2.5, shift=1.2,
                      elbow=8.0, head=0.6, idle_look=5.0),
    "celine": dict(walk=30, step=0.82, bounce=1.3, lean=1.0, swing=15.0, out=5.0, twist=8.0, tilt=4.5, shift=1.6,
                   elbow=10.0, head=0.5, idle_look=6.0, breath=0.8),
    "thumb": dict(walk=32, step=0.78, bounce=2.6, lean=2.0, swing=20.0, out=9.0, twist=6.0, tilt=3.0, shift=2.4,
                  elbow=14.0, head=1.0, wide=3.0, rifle=True, idle_look=7.0),
    "local": dict(walk=30, step=0.72, bounce=2.0, lean=5.0, swing=17.0, out=7.0, twist=5.0, tilt=3.5, elbow=14.0, head=1.4),
    "hwan": dict(walk=34, step=0.66, bounce=1.8, lean=6.0, swing=14.0, out=8.0, twist=4.0, tilt=3.0, shift=2.2,
                 elbow=18.0, stoop=5.0, head=1.2, idle_look=6.0, breath=1.2),
}
C = dict(BASE, **CHAR.get(WHO, {}))

# Hair bones the game builds on the head, per character: name -> (parent, position in the head's frame, cm), and how
# each chain moves: delay in frames per bone, how strongly it follows, how much it hangs to gravity.
HAIR = {
    "pip": {
        "HairFringe_0": ("Head", (0.0, 9.0, 11.0)), "HairFringe_End": ("HairFringe_0", (0.0, -6.0, 3.0)),
        "Ahoge_0": ("Head", (0.0, 19.0, -6.0)), "Ahoge_1": ("Ahoge_0", (-0.6, 4.6, 1.0)), "Ahoge_End": ("Ahoge_1", (-1.6, 2.2, 4.6)),
    },
    "celine": {
        "Ponytail_0": ("Head", (0.0, -3.9, -14.2)), "Ponytail_1": ("Ponytail_0", (0.0, -11.9, -8.9)),
        "Ponytail_2": ("Ponytail_1", (0.0, -13.0, -5.2)), "Ponytail_End": ("Ponytail_2", (0.0, -12.9, -2.6)),
    },
}
HAIR_CHAINS = {
    "pip": [(["HairFringe_0", "HairFringe_End"], dict(delay=2, gain=0.7, grav=0.25, max=25)),
            (["Ahoge_0", "Ahoge_1", "Ahoge_End"], dict(delay=2, gain=1.0, grav=0.0, max=40))],
    "celine": [(["Ponytail_0", "Ponytail_1", "Ponytail_2", "Ponytail_End"], dict(delay=2, gain=0.75, grav=0.6, max=45, behind=True))],
}

mc.file(SRC, open=True, force=True)
mc.currentUnit(time="ntsc")      # 30 fps


def j(path):
    found = mc.ls(path, long=True)
    if not found:
        raise RuntimeError("no joint " + path)
    return found[0]


def wpos(node):
    return V(mc.xform(node, query=True, worldSpace=True, translation=True))


TORSO = j("Torso")
PELVIS = j("Torso|Pelvis")
HEAD = j("Torso|Head")
SIDES = ("L", "R")
SIGN = {"L": 1.0, "R": -1.0}
HIP = {s: j("Torso|Pelvis|Hip" + s) for s in SIDES}
KNEE = {s: j("Torso|Pelvis|Hip%s|Knee" % s) for s in SIDES}
FOOT = {s: j("Torso|Pelvis|Hip%s|Knee|Foot" % s) for s in SIDES}
ARM = {s: j("Torso|Arm" + s) for s in SIDES}
ELBOW = {s: j("Torso|Arm%s|Elbow" % s) for s in SIDES}
HAND = {s: j("Torso|Arm%s|Elbow|Hand" % s) for s in SIDES}

HIP_Y = wpos(PELVIS).y
LEG_X = wpos(HIP["L"]).x
KNEE_Y = wpos(KNEE["L"]).y
ANKLE_Y = wpos(FOOT["L"]).y
L1, L2 = HIP_Y - KNEE_Y, KNEE_Y - ANKLE_Y
LEG = L1 + L2
SHOULDER = {s: wpos(ARM[s]) for s in SIDES}
UPPER = SHOULDER["L"].y - wpos(ELBOW["L"]).y
FORE = wpos(ELBOW["L"]).y - wpos(HAND["L"]).y
HEAD_REST = wpos(HEAD)
HEIGHT = HEAD_REST.y / 160.0                       # 1 for a 1.8 m person
NECK = V(0.0, HEAD_REST.y - 10.0, -2.0)            # the head nods about the top of the neck, not the skull's middle
HEEL = V(0.0, -ANKLE_Y, -6.3)                      # from the ankle to the heel's and the ball's ground points
BALL = V(0.0, -ANKLE_Y, 9.0)
STAND_Y = HIP_Y - 0.6                              # knees never quite locked

# The cape (or coat skirt): each chain's points and where around the body it hangs (0 = front, +90 = the left).
CAPE_PARENT = None
CAPE = []
for parent in (TORSO, PELVIS):
    for top in sorted(mc.listRelatives(parent, children=True, type="joint", fullPath=True) or []):
        if not top.split("|")[-1].startswith("Cape_"):
            continue
        CAPE_PARENT = parent
        low = mc.listRelatives(top, children=True, type="joint", fullPath=True)[0]
        end = mc.listRelatives(low, children=True, type="joint", fullPath=True)[0]
        pts = [wpos(top), wpos(low), wpos(end)]
        if parent == PELVIS:
            pts = [p - V(0.0, HIP_Y, 0.0) for p in pts]     # in the pelvis's own frame
        phi = math.degrees(math.atan2(pts[0].x, pts[0].z))
        CAPE.append(dict(joints=[top, low], pts=pts, phi=phi))
COAT = CAPE_PARENT == PELVIS
LONG = bool(CAPE) and (CAPE[0]["pts"][0].y - CAPE[0]["pts"][2].y) > 60.0
CAPE_MOVE = dict(delay=3, gain=0.55, grav=0.5, max=60) if LONG else \
    dict(delay=2, gain=0.4, grav=0.35, max=45, push=0.35 if WHO == "thumb" else 1.0) if COAT else dict(delay=2, gain=0.5, grav=0.45, max=55)

HAIR_J = {}
for name, (parent, pos) in HAIR.get(WHO, {}).items():
    par = HEAD if parent == "Head" else HAIR_J[parent]
    mc.select(par)
    jt = mc.joint(name=name)
    mc.xform(jt, translation=pos, objectSpace=True)
    mc.setAttr(jt + ".jointOrient", 0, 0, 0)
    HAIR_J[name] = mc.ls(jt, long=True)[0]
HAIR_DEF = []
for names, move in HAIR_CHAINS.get(WHO, []):
    pts = [wpos(HAIR_J[n]) - HEAD_REST for n in names]
    HAIR_DEF.append(dict(joints=[HAIR_J[n] for n in names[:-1]], pts=pts, **move))


# ---------------------------------------------------------------- small maths
def lerp(a, b, t):
    return a + (b - a) * t


def clamp(x, a, b):
    return max(a, min(b, x))


def smooth(t):
    t = clamp(t, 0.0, 1.0)
    return t * t * (3 - 2 * t)


def quat(rx=0.0, ry=0.0, rz=0.0):
    return om.MEulerRotation(math.radians(rx), math.radians(ry), math.radians(rz)).asQuaternion()


def frame_quat(down, fwd):
    """The turn that points a bone's -Y along down, its +Z as near fwd as it can."""
    y = -down.normal()
    z = (fwd - y * (fwd * y)).normal()
    x = y ^ z
    m = om.MMatrix([[x.x, x.y, x.z, 0.0], [y.x, y.y, y.z, 0.0], [z.x, z.y, z.z, 0.0], [0.0, 0.0, 0.0, 1.0]])
    return om.MTransformationMatrix(m).rotation(asQuaternion=True)


class Track:
    """A channel keyed at a few frames, eased through them without overshooting a key (monotone cubic): extremes
    get slow in and slow out, breakdowns keep their speed."""

    def __init__(self, keys):
        self.k = sorted(keys)
        xs, ys = [k[0] for k in self.k], [k[1] for k in self.k]
        n = len(xs)
        d = [(ys[i + 1] - ys[i]) / float(xs[i + 1] - xs[i]) for i in range(n - 1)]
        m = [0.0] * n
        for i in range(1, n - 1):
            m[i] = 0.0 if d[i - 1] * d[i] <= 0 else 2.0 / (1.0 / d[i - 1] + 1.0 / d[i])
        self.xs, self.ys, self.m = xs, ys, m

    def __call__(self, f):
        xs, ys, m = self.xs, self.ys, self.m
        if f <= xs[0]:
            return ys[0]
        if f >= xs[-1]:
            return ys[-1]
        i = max(k for k in range(len(xs) - 1) if xs[k] <= f)
        h = float(xs[i + 1] - xs[i])
        t = (f - xs[i]) / h
        t2, t3 = t * t, t * t * t
        return (2 * t3 - 3 * t2 + 1) * ys[i] + (t3 - 2 * t2 + t) * h * m[i] + (-2 * t3 + 3 * t2) * ys[i + 1] + (t3 - t2) * h * m[i + 1]


def wave(f, n, cycles, phase=0.0):
    """A sine that closes on itself over n frames."""
    return math.sin(2 * math.pi * (cycles * f / float(n) + phase))


# ---------------------------------------------------------------- a pose and the solve
CHANNELS = ["px", "py", "pz", "prx", "pry", "prz", "crx", "cry", "crz", "hrx", "hry", "hrz"] + \
    [s + c for s in SIDES for c in ("ax", "ay", "az", "e", "hx", "hy", "hz", "fx", "fy", "fz", "fp", "toe")]


def stand():
    """The standing pose every action starts from and adds to, in each character's own way."""
    p = dict.fromkeys(CHANNELS, 0.0)
    p["crx"] = C["stoop"]
    p["hrx"] = C["stoop"] * 0.4
    for s in SIDES:
        p[s + "az"] = SIGN[s] * C["out"] * 0.6
        p[s + "e"] = -C["elbow"] * 0.6
        p[s + "fx"] = SIGN[s] * C["wide"]
    if C["rifle"]:
        p["Re"] = -20.0
        p["Raz"] = -4.0
    return p


def solve(p, feet_world=None):
    """Joint turns for a pose. p's pelvis and feet channels are offsets from standing; feet_world, if given, are the
    ankles' own positions and the feet's turns (the walk plants them itself). Returns the joints' local turns, and
    where the torso, pelvis, head and the parts that push the cape are."""
    out = {}
    pelvis_pos = V(p["px"], STAND_Y + p["py"], p["pz"])
    pq = quat(p["prx"], p["pry"], p["prz"])
    cq = quat(p["crx"], p["cry"], p["crz"])
    out[TORSO] = cq
    out[PELVIS] = pq * cq.inverse()
    torso_t = pelvis_pos - V(0.0, HIP_Y, 0.0).rotateBy(cq)
    world = {"torso_t": torso_t, "cq": cq, "pq": pq, "pelvis": pelvis_pos, "push": []}

    fwd = V(0.0, 0.0, 1.0).rotateBy(pq)
    for s in SIDES:
        hip = pelvis_pos + V(SIGN[s] * LEG_X, 0.0, 0.0).rotateBy(pq)
        if feet_world:
            ankle, fq = feet_world[s]
        else:
            toe = p[s + "toe"]
            base = V(SIGN[s] * LEG_X + p[s + "fx"], ANKLE_Y + p[s + "fy"], p[s + "fz"])
            ankle = base
            if toe:                                  # the heel lifts, the ball stays where it was
                ankle = base + BALL - BALL.rotateBy(quat(toe))
            fq = quat(p[s + "fp"] + toe, p["pry"] * 0.3, 0.0)
        d = ankle - hip
        dist = clamp(d.length(), 1e-3, LEG * 0.9995)
        dn = d.normal()
        pole = (fwd + V(SIGN[s] * 0.12, 0.0, 0.0)).normal()
        pole = (pole - dn * (pole * dn)).normal()
        a = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist)
        h = math.sqrt(max(0.0, L1 * L1 - a * a))
        knee = hip + dn * a + pole * h
        reach = hip + dn * dist
        tq = frame_quat(knee - hip, pole)
        sq = frame_quat(reach - knee, pole)
        out[HIP[s]] = tq * pq.inverse()
        out[KNEE[s]] = sq * tq.inverse()
        out[FOOT[s]] = fq * sq.inverse()
        world["push"] += [((hip + knee) * 0.5, 9.0), (knee, 7.0), ((knee + reach) * 0.5, 6.5), (reach, 6.0)]

    for s in SIDES:
        aq = quat(p[s + "ax"], p[s + "ay"], p[s + "az"])
        eq = quat(p[s + "e"])
        hq = quat(p[s + "hx"], p[s + "hy"], p[s + "hz"])
        out[ARM[s]], out[ELBOW[s]], out[HAND[s]] = aq, eq, hq
        shoulder = torso_t + SHOULDER[s].rotateBy(cq)
        awq = aq * cq
        elbow = shoulder + V(0.0, -UPPER, 0.0).rotateBy(awq)
        ewq = eq * awq
        wrist = elbow + V(0.0, -FORE, 0.0).rotateBy(ewq)
        tip = wrist + V(0.0, -8.0, 0.0).rotateBy(hq * ewq)
        world["push"] += [((shoulder + elbow) * 0.5, 6.0), (elbow, 6.0), (wrist, 5.0), (tip, 4.5)]

    hl = quat(p["hrx"], p["hry"], p["hrz"])
    out[HEAD] = hl
    head_t = NECK + (HEAD_REST - NECK).rotateBy(hl)
    world["head_q"] = hl * cq
    world["head_p"] = torso_t + head_t.rotateBy(cq)
    world["head_t"] = head_t
    return out, world


# ---------------------------------------------------------------- the loose parts, following the body
def chain_turns(pts, disp, max_deg):
    """Local turns for a chain of bones (points pts in the parent's frame) whose points are moved by disp."""
    turns = []
    acc = om.MQuaternion()
    start = pts[0]
    for i in range(len(pts) - 1):
        rest = pts[i + 1] - pts[i]
        want = (pts[i + 1] + disp[i + 1]) - start
        local = want.rotateBy(acc.inverse())
        q = om.MQuaternion(rest, local) if local.length() > 1e-6 else om.MQuaternion()
        axis, ang = q.asAxisAngle()
        if math.degrees(ang) > max_deg:
            q = om.MQuaternion(math.radians(max_deg), axis)
        turns.append(q)
        acc = q * acc
        start = start + rest.rotateBy(acc)
    return turns


def follow(frames, loop, root, parent_of, chain, move, push=None):
    """Keys a loose chain to trail its parent: each point sits where the body carried it a few frames earlier (the
    lower points later), runs a little past where the body stopped (follow-through), hangs toward the ground, and
    is pushed out of the arms and legs. Returns the chain's local turns per frame."""
    n = len(frames)
    pts = chain["pts"]

    def world_pt(f, k):
        f0 = f % n if loop else int(clamp(f, 0, n - 1))
        pos, q = parent_of(frames[f0])
        return root(f) + pos + pts[k].rotateBy(q)

    phi = math.radians(chain.get("phi", 0.0))
    radial = V(math.sin(phi), 0.0, math.cos(phi))
    top, end = pts[0], pts[-1]
    result = []
    for f in range(n):
        pos, q = parent_of(frames[f])
        qi = q.inverse()
        g = V(0.0, -1.0, 0.0).rotateBy(qi)
        disp = [V()]
        for k in range(1, len(pts)):
            d = move["delay"] * k
            lag = world_pt(f - d, k)
            lag = lag + (lag - world_pt(f - 2 * d, k)) * 0.45
            dv = (lag - world_pt(f, k)).rotateBy(qi) * move["gain"]
            length = (pts[k] - pts[0]).length()
            dv = dv + V(g.x, 0.0, g.z) * (length * move["grav"] * frames[f].get("grav", 1.0))
            dv.y = 0.0
            if "phi" in chain:                       # cloth can't go into the body
                r = dv * radial
                if r < -0.8:
                    dv = dv - radial * (r + 0.8)
            if move.get("behind") and dv.z > 0.5:     # a tail lying on the back can't go through it
                dv.z = 0.5
            disp.append(dv)
        if push is not None:
            for (c, rad) in push(frames[f]):
                lc = (c - pos).rotateBy(qi)
                if not (end.y - 4.0 < lc.y < top.y - 2.0):
                    continue
                cr = V(lc.x, 0.0, lc.z)
                if cr.length() < 1e-3:
                    continue
                ang = math.degrees(math.acos(clamp(cr.normal() * radial, -1.0, 1.0)))
                if ang > 26.0:
                    continue
                s = (top.y - lc.y) / (top.y - end.y)
                cloth = top + (end + disp[-1] - top) * s
                need = cr * radial + rad - V(cloth.x, 0.0, cloth.z) * radial
                if need > 0:
                    w = 1.0 - ang / 26.0
                    extra = radial * (min(need * w / max(s, 0.15), 12.0) * move.get("push", 1.0))
                    for k in range(1, len(pts)):
                        disp[k] = disp[k] + extra * ((top.y - pts[k].y) / (top.y - end.y))
        result.append(chain_turns(pts, disp, move["max"]))
    return result


# ---------------------------------------------------------------- locomotion: the walk and the run
def foot_walk(fu, S):
    """One foot over a walk cycle (fu 0 = heel strike): the ankle's position (z from the body, y up) and the foot's
    pitch. Heel strike, flat, heel peel about the ball, toe off at 0.62, then the swing forward."""
    flat_z = lambda u: 2 * S * (0.25 - u)
    strike_pitch = -18.0
    if fu < 0.1:                                     # heel strike to flat: the toe comes down quickly
        a = strike_pitch * (1 - smooth(fu / 0.1))
        heel = V(0.0, 0.0, flat_z(fu) + HEEL.z)
        return heel - HEEL.rotateBy(quat(a)), a
    if fu < 0.45:
        return V(0.0, ANKLE_Y, flat_z(fu)), 0.0
    if fu < 0.62:                                    # the heel peels up, rolling over the ball
        b = 38.0 * smooth((fu - 0.45) / 0.17) ** 1.2
        ball = V(0.0, 0.0, flat_z(fu) + BALL.z)
        return ball - BALL.rotateBy(quat(b)), b
    s = (fu - 0.62) / 0.38
    a0, p0 = foot_walk(0.6199, S)
    a1, _ = foot_walk(0.0, S)
    z = lerp(a0.z, a1.z, smooth(s) * 0.85 + s * 0.15)
    y = lerp(a0.y, a1.y, s) + 7.5 * HEIGHT * math.sin(math.pi * s ** 0.8)
    pt = Track([(0.0, p0), (0.35, 8.0), (0.8, -10.0), (1.0, strike_pitch)])(s)
    return V(0.0, y, z), pt


def foot_run(fu, S):
    """One foot over a run cycle: lands on the midfoot under the body, pushes off the ball at 0.36, then a high,
    folded swing (the heel kicks up toward the seat) reaching forward for the next landing."""
    flat_z = lambda u: 2 * S * (0.16 - u)
    if fu < 0.2:
        return V(0.0, ANKLE_Y, flat_z(fu)), -4.0 * (1 - fu / 0.2)
    if fu < 0.36:
        b = 52.0 * smooth((fu - 0.2) / 0.16)
        ball = V(0.0, 0.0, flat_z(fu) + BALL.z)
        return ball - BALL.rotateBy(quat(b)), b
    s = (fu - 0.36) / 0.64
    a0, p0 = foot_run(0.3599, S)
    a1, _ = foot_run(0.0, S)
    z = lerp(a0.z, a1.z, smooth(s)) - 22.0 * HEIGHT * math.sin(math.pi * s) * (1 - s)
    y = lerp(a0.y, a1.y, s) + 34.0 * HEIGHT * math.sin(math.pi * s ** 0.75)
    pt = Track([(0.0, p0), (0.4, 30.0), (0.85, -6.0), (1.0, -4.0)])(s)
    return V(0.0, y, z), pt


def pelvis_reach(p, ankles, sides):
    """The highest the pelvis can be with the given ankles still reached by nearly straight legs."""
    pq = quat(p["prx"], p["pry"], p["prz"])
    best = 1e9
    for s in sides:
        o = V(SIGN[s] * LEG_X, 0.0, 0.0).rotateBy(pq)
        ankle = ankles[s]
        dx, dz = p["px"] + o.x - ankle.x, p["pz"] + o.z - ankle.z
        r = (LEG * 0.993) ** 2 - dx * dx - dz * dz
        best = min(best, ankle.y + math.sqrt(max(r, 0.0)) - o.y)
    return best


def locomotion(n, run):
    """One cycle of n frames. The left heel strikes at frame 0, the right at n/2."""
    S = (C["run_step"] if run else C["step"]) * LEG
    frames, feet_all = [], []
    for f in range(n):
        u = f / float(n)
        p = stand()
        twist, tilt = C["twist"] * (0.6 if run else 1.0), C["tilt"] * (0.5 if run else 1.0)
        p["pry"] = -twist * math.cos(2 * math.pi * u)
        p["prz"] = tilt * math.sin(2 * math.pi * (u + 0.03))
        p["px"] = C["shift"] * (0.4 if run else 1.0) * math.sin(2 * math.pi * (u - 0.02))
        lean = (C["lean"] + 8.0 if run else C["lean"]) + C["stoop"]
        p["prx"] = lean * 0.35
        p["cry"] = twist * 0.75 * math.cos(2 * math.pi * (u - 0.02))
        p["crz"] = -tilt * 0.4 * math.sin(2 * math.pi * (u + 0.03))
        p["crx"] = lean + (1.2 if run else 0.6) * math.cos(4 * math.pi * (u - 0.08))
        # the head steadies itself against the body: it keeps looking ahead, bobbing a beat after the body
        p["hrx"] = -lean * 0.55 + C["head"] * math.cos(4 * math.pi * (u - 0.14))
        p["hry"] = -p["cry"] * 0.7
        p["hrz"] = -p["crz"] * 0.8
        swing = C["swing"] * (1.45 if run else 1.0)
        for s, off in (("L", 0.0), ("R", 0.5)):
            k = 0.3 if (C["rifle"] and s == "R") else 1.0
            ang = 2 * math.pi * (u - off - 0.05)     # the arm's extreme comes just after the contact
            p[s + "ax"] = swing * k * math.cos(ang) + (-6.0 if run else 0.0)
            bend = (78.0 if run else C["elbow"]) + (22.0 if run else 14.0) * k * max(0.0, -math.cos(ang - 0.25))
            p[s + "e"] = -bend - (20.0 if (C["rifle"] and s == "R") else 0.0)
            p[s + "az"] = SIGN[s] * (C["out"] + (4.0 if run else 0.0))
            p[s + "hx"] = (6.0 if run else 10.0) * k * math.sin(ang - 0.3)      # the hand drags behind the forearm
        feet = {}
        for s, off in (("L", 0.0), ("R", 0.5)):
            fu = (u - off) % 1.0
            ankle, ptch = (foot_run if run else foot_walk)(fu, S)
            ankle.x = SIGN[s] * (LEG_X - (2.5 if run else 1.2) + C["wide"])
            feet[s] = (ankle, ptch, fu)
        feet_all.append(feet)
        frames.append(p)

    # The body's height: lowest just after contact (down), highest just after passing (up), and never so high that a
    # standing foot is out of reach.
    stance = 0.36 if run else 0.62

    def reach(f):
        feet = feet_all[f]
        sides = [s for s in SIDES if feet[s][2] < stance]
        return pelvis_reach(frames[f], {s: feet[s][0] for s in SIDES}, sides) if sides else 1e9
    reaches = [reach(f) for f in range(n)]
    half = n // 2
    if run:
        low = min(reaches) - 4.5 * HEIGHT
        keys = [(0.0, low + 2.0 * HEIGHT), (0.36, low), (0.72, low + 3.0 * HEIGHT), (0.86, low + 6.0 * HEIGHT), (1.0, low + 2.0 * HEIGHT)]
    else:
        contact = reaches[0] - 0.4
        top = min(reaches[int(0.25 * n) % n], reaches[int(0.75 * n) % n]) - 0.3
        keys = [(0.0, contact), (0.22, min(contact, top) - C["bounce"]), (0.5, top - 0.35 * C["bounce"]), (0.72, top), (1.0, contact)]
    prof = Track(keys)
    for f in range(n):
        y = prof((f % half) / float(half))
        if not run:
            y = min(y, reaches[f] - 0.15)
        frames[f]["py"] = y - STAND_Y
        frames[f]["_feet"] = {s: (feet_all[f][s][0], quat(feet_all[f][s][1], frames[f]["pry"] * 0.3, 0.0)) for s in SIDES}
    speed = 2 * S / (n / float(FPS)) / 100.0
    return frames, speed


IDLE_LOOK = Track([(0, 0), (30, 0), (44, 1), (70, 1), (84, -0.6), (104, -0.6), (120, 0)])


def idle(n):
    """A moving hold: two slow breaths, the weight drifting onto one foot and back, a glance each way."""
    frames = []
    for f in range(n):
        p = stand()
        breath = wave(f, n, 2) * C["breath"]
        drift = wave(f, n, 1, 0.1)
        p["py"] = 0.35 * breath - 0.6 * abs(drift)
        p["crx"] += 0.7 * breath
        p["px"] = 1.4 * drift
        p["prz"] = 1.6 * drift
        p["crz"] = -0.6 * drift
        p["hry"] = C["idle_look"] * IDLE_LOOK(f * 120.0 / n)
        p["hrx"] += 1.2 * wave(f, n, 1, -0.2) + 0.45 * breath
        p["hrz"] = 1.5 * drift
        for s in SIDES:
            p[s + "ax"] = 1.2 * wave(f, n, 2, -0.15 + (0.1 if s == "R" else 0))
            p[s + "az"] += SIGN[s] * 0.8 * breath
            p[s + "e"] += -1.5 * wave(f, n, 2, -0.3)
        frames.append(p)
    return frames


# ---------------------------------------------------------------- the actions, keyed as poses
def keyed(n, keys, extra=None):
    """A clip of n frames from key poses: keys maps a channel to [(frame, value added to standing)]."""
    tracks = {ch: Track(k) for ch, k in keys.items()}
    frames = []
    for f in range(n):
        p = stand()
        for ch, t in tracks.items():
            p[ch] += t(f)
        if extra:
            extra(f, p)
        frames.append(p)
    return frames


def mirror(keys, chans):
    """Copies the left arm's (or leg's) keys to the right, mirrored across the body."""
    out = dict(keys)
    for c in chans:
        src = keys.get("L" + c)
        if src is None:
            continue
        flip = -1.0 if c in ("ay", "az", "hy", "hz", "fx") else 1.0
        out["R" + c] = [(f, v * flip) for f, v in src]
    return out


def held(pose, n, extra):
    return keyed(n, {ch: [(0, v)] for ch, v in pose.items()}, extra)


def clip_stop():
    # The walk ends: the body overshoots forward over the planted feet, rocks back and settles; arms carry on forward.
    n = 30
    keys = {
        "crx": [(0, C["lean"] + 2), (7, C["lean"] + 5), (15, -2.0), (23, 0.6), (30, 0)],
        "pz": [(0, 2.5), (8, 3.5), (17, -0.8), (30, 0)],
        "py": [(0, -1.8), (8, -2.4), (17, 0.4), (30, 0)],
        "hrx": [(0, -2.0), (10, 5.0), (18, -2.5), (26, 0.8), (30, 0)],
        "Lax": [(0, -8), (8, -14), (17, 5), (25, -1), (30, 0)],
        "Le": [(0, -8), (9, -14), (18, 2), (30, 0)],
        "Lhx": [(0, 4), (10, 12), (19, -5), (27, 1), (30, 0)],
    }
    keys = mirror(keys, ["ax", "e", "hx"])
    keys["Rax"] = [(0, 6), (8, -6), (17, 4), (25, -1), (30, 0)]
    walk_v = C["step"] * LEG * 2 / C["walk"]
    return keyed(n, keys), dict(rootz=Track([(0, 0), (4, walk_v * 3.2), (9, walk_v * 4.6), (14, walk_v * 5.0), (30, walk_v * 5.0)]), v0=walk_v)


def arms_together(keys, f0, f1, f2, f3, reach=-14.0, bend=-28.0, inward=-8.0):
    keys["Lax"] = [(f0, 0), (f1, reach), (f2, reach), (f3, 0)]
    keys["Laz"] = [(f0, 0), (f1, inward), (f2, inward), (f3, 0)]
    keys["Le"] = [(f0, 0), (f1, bend), (f2, bend), (f3, 0)]
    keys["Lhx"] = [(f0, 0), (f1 + 3, -6), (f2, -6), (f3, 0)]


def clip_bow():
    # Anticipation (a small rise and lift), the bow from the waist with the head arriving last, a held bow that
    # still sinks a little, the chest leading back up with the head trailing, an overshoot and settle.
    n = 48
    keys = {
        "crx": [(0, 0), (5, -3.0), (18, 31.0), (31, 34.0), (41, -2.5), (48, 0)],
        "hrx": [(0, 0), (6, -2.0), (14, 3.0), (22, 15.0), (33, 16.0), (39, 10.0), (45, -2.0), (48, 0)],
        "py": [(0, 0), (5, 0.8), (18, -1.6), (31, -1.8), (42, 0.4), (48, 0)],
        "pz": [(0, 0), (18, -4.5), (31, -4.5), (43, 0.6), (48, 0)],
        "prx": [(0, 0), (18, 6.0), (31, 6.0), (43, 0)],
    }
    arms_together(keys, 0, 16, 34, 46)
    return keyed(n, mirror(keys, ["ax", "az", "e", "hx"])), {}


def clip_receive():
    # Reaching out with both hands for the loaf, drawing it in to the chest, then a grateful bow over it.
    n = 66
    keys = {
        "crx": [(0, 0), (6, 3.0), (16, 8.0), (26, 2.0), (36, 24.0), (48, 26.0), (58, -1.5), (66, 0)],
        "hrx": [(0, 0), (8, 6.0), (18, 8.0), (28, 2.0), (40, 14.0), (50, 15.0), (61, -2.0), (66, 0)],
        "pz": [(0, 0), (14, 4.0), (26, 0.0), (38, -3.5), (50, -3.5), (62, 0)],
        "py": [(0, 0), (14, -1.0), (26, 0.0), (38, -1.4), (50, -1.4), (62, 0)],
        "Lax": [(0, 0), (14, -52.0), (26, -38.0), (66, -38.0)],
        "Laz": [(0, 0), (14, -10.0), (26, -14.0), (66, -14.0)],
        "Le": [(0, 0), (14, -30.0), (26, -62.0), (66, -62.0)],
        "Lhx": [(0, 0), (10, -14.0), (18, 6.0), (26, -8.0), (66, -8.0)],
    }
    return keyed(n, mirror(keys, ["ax", "az", "e", "hx"])), {}


def clip_drop():
    # Holding the loaf out, a beat of hesitation, the arms sag and let it go, the shoulders drop, the head turns away.
    n = 54
    keys = {
        "Lax": [(0, 0), (10, -42.0), (26, -40.0), (32, -22.0), (42, -4.0), (54, 0)],
        "Laz": [(0, 0), (10, -12.0), (26, -12.0), (40, -2.0), (54, 0)],
        "Le": [(0, 0), (10, -40.0), (26, -42.0), (32, -14.0), (54, 0)],
        "Lhx": [(0, 0), (10, -8.0), (28, -6.0), (32, 14.0), (38, 4.0), (54, 0)],
        "crx": [(0, 0), (10, 4.0), (26, 5.0), (34, 9.0), (54, 6.0)],
        "hrx": [(0, 0), (10, 8.0), (26, 10.0), (36, 14.0), (54, 12.0)],
        "hry": [(0, 0), (30, 0.0), (44, -16.0), (54, -14.0)],
        "py": [(0, 0), (34, -1.6), (54, -1.0)],
    }
    return keyed(n, mirror(keys, ["ax", "az", "e", "hx"])), {}


def kneel_pose():
    """Down on the right knee, the left foot planted ahead, the head bowed, the left forearm on the left knee."""
    return {
        "py": -(STAND_Y - 0.52 * LEG - ANKLE_Y * 0.5), "pz": -0.32 * LEG, "prx": 4.0,
        "Rfz": -0.84 * LEG, "Rfy": 2.0, "Rfp": 62.0, "Rfx": 1.0,
        "crx": 4.0, "hrx": 24.0,
        "Lax": -40.0, "Le": -58.0, "Laz": -6.0, "Lhx": 12.0,
        "Rax": -10.0, "Re": -26.0, "Raz": 2.0, "Rhx": 8.0,
    }


def clip_kneel():
    # Weight onto the left foot (anticipation), the right foot steps back and the body lowers over it, the knee
    # lands a touch too low and the body settles up; the head bows last.
    n = 36
    k = kneel_pose()
    keys = {
        "px": [(0, 0), (6, 2.0), (24, 0.5), (36, 0.0)],
        "py": [(0, 0), (6, -1.5), (16, k["py"] * 0.4), (26, k["py"] - 2.0), (31, k["py"] + 0.8), (36, k["py"])],
        "pz": [(0, 0), (8, -2.0), (22, k["pz"] * 0.9), (36, k["pz"])],
        "prx": [(0, 0), (20, k["prx"] + 3.0), (36, k["prx"])],
        "Rfz": [(0, 0), (6, 0), (16, k["Rfz"] * 0.7), (24, k["Rfz"]), (36, k["Rfz"])],
        "Rfy": [(0, 0), (6, 0), (12, 7.0), (24, k["Rfy"]), (36, k["Rfy"])],
        "Rfp": [(0, 0), (10, 25.0), (24, k["Rfp"]), (36, k["Rfp"])],
        "Rfx": [(0, 0), (24, k["Rfx"])],
        "crx": [(0, 0), (6, -2.0), (18, 12.0), (28, 7.0), (36, k["crx"])],
        "hrx": [(0, 0), (14, 4.0), (28, k["hrx"] - 6.0), (34, k["hrx"] + 2.0), (36, k["hrx"])],
    }
    for ch in ("Lax", "Le", "Laz", "Lhx", "Rax", "Re", "Raz", "Rhx"):
        keys[ch] = [(0, 0), (10, k[ch] * 0.3), (26, k[ch] * 1.1), (36, k[ch])]
    return keyed(n, keys), {}


def clip_kneel_hold():
    n = 90

    def extra(f, p):
        b = wave(f, n, 2)
        p["crx"] += 0.8 * b
        p["py"] += 0.4 * b
        p["hrx"] += 0.8 * wave(f, n, 1, 0.2)
        p["Lax"] += 0.6 * b
    return held(kneel_pose(), n, extra), {"loop": True}


def cower_pose():
    """Shrunk down and turned away, the arms up over the head."""
    return {
        "py": -0.36 * LEG, "pz": -6.0, "prx": 10.0, "pry": 12.0,
        "Rfz": -14.0, "Lfz": 4.0, "Rfx": -2.0, "Lfx": 3.0,
        "crx": 24.0, "cry": 18.0, "crz": -4.0, "hrx": 16.0, "hry": 16.0,
        "Lax": -118.0, "Le": -112.0, "Laz": -22.0, "Lhx": -14.0,
        "Rax": -104.0, "Re": -122.0, "Raz": 26.0, "Rhx": -12.0,
    }


def clip_cower():
    # A start (a jolt up and back, the head lifting), then the body snaps down and away behind the arms, a little
    # past where it holds.
    n = 18
    k = cower_pose()
    keys = {}
    for ch, v in k.items():
        start = {"py": 2.0, "crx": -7.0, "hrx": -9.0, "pz": -2.0}.get(ch, v * 0.15)
        keys[ch] = [(0, 0), (3, start), (10, v * 1.1), (14, v * 0.97), (18, v)]
    for ch in ("Rfz", "Lfz", "Rfx", "Lfx"):
        keys[ch] = [(0, 0), (4, 0), (9, k[ch]), (18, k[ch])]
    keys["Rfy"] = [(0, 0), (4, 0), (6, 5.0), (9, 0), (18, 0)]
    return keyed(n, keys), {}


def clip_cower_hold():
    # Held, but alive: a fast tremble, quick breaths, a glance up from behind the arms.
    n = 60

    def extra(f, p):
        tremble = 0.5 * wave(f, n, 12) + 0.3 * wave(f, n, 17, 0.3)
        breath = wave(f, n, 3)
        p["crx"] += 1.2 * tremble + 0.8 * breath
        p["py"] += 0.6 * breath
        p["Lax"] += 2.0 * tremble
        p["Rax"] -= 1.5 * tremble
        p["hrx"] += -5.0 * max(0.0, wave(f, n, 1, 0.1)) ** 3
        p["hry"] += 3.0 * wave(f, n, 1, 0.35)
    return held(cower_pose(), n, extra), {"loop": True}


def fallen_pose():
    """On the back on the ground, legs out ahead, arms flung out, the head turned aside."""
    return {
        "py": 13.0 - STAND_Y, "pz": -0.78 * LEG, "prx": -84.0, "pry": 6.0,
        "Lfz": 0.18 * LEG, "Rfz": 0.1 * LEG, "Lfx": 6.0, "Rfx": -3.0, "Lfp": -70.0, "Rfp": -62.0,
        "crx": -86.0, "cry": 4.0, "crz": 3.0, "hrx": 4.0, "hry": -24.0, "hrz": -6.0,
        "Lax": 6.0, "Laz": 58.0, "Le": -10.0, "Lhx": 4.0, "Lhz": 10.0,
        "Rax": 8.0, "Raz": -40.0, "Re": -6.0, "Rhx": 6.0, "Rhz": -8.0,
    }


def clip_fall():
    # Struck: the chest snaps back and the head whips after it, the arms fly up, a stagger back, the knees buckle,
    # the body hits the ground, bounces once and lies still; the arms and head land last.
    n = 42
    k = fallen_pose()
    keys = {
        "crx": [(0, 0), (3, -16.0), (9, -20.0), (18, -34.0), (28, k["crx"] + 2.0), (31, k["crx"] + 9.0), (36, k["crx"] - 1.0), (42, k["crx"])],
        "hrx": [(0, 0), (2, 4.0), (5, -22.0), (12, -14.0), (28, -10.0), (31, 14.0), (36, k["hrx"] - 2.0), (42, k["hrx"])],
        "hry": [(0, 0), (20, -6.0), (34, k["hry"]), (42, k["hry"])],
        "hrz": [(0, 0), (34, k["hrz"])],
        "prx": [(0, 0), (9, -6.0), (18, -22.0), (28, k["prx"] + 3.0), (32, k["prx"] + 7.0), (37, k["prx"])],
        "pry": [(0, 0), (28, k["pry"])],
        "py": [(0, 0), (4, -2.0), (10, -8.0), (18, -0.34 * LEG), (27, k["py"]), (31, k["py"] + 4.0), (35, k["py"]), (42, k["py"])],
        "pz": [(0, 0), (4, -4.0), (10, -0.16 * LEG), (18, -0.34 * LEG), (28, k["pz"]), (42, k["pz"])],
        "Rfz": [(0, 0), (4, 0), (9, -0.32 * LEG), (18, -0.3 * LEG), (28, k["Rfz"]), (42, k["Rfz"])],
        "Rfy": [(0, 0), (4, 0), (7, 6.0), (9, 0.0), (20, 0.0), (26, 6.0), (30, 0.0)],
        "Lfz": [(0, 0), (18, 0.0), (28, k["Lfz"]), (42, k["Lfz"])],
        "Lfy": [(0, 0), (20, 0.0), (25, 8.0), (30, 0.0)],
        "Lfp": [(0, 0), (18, 0.0), (30, k["Lfp"]), (42, k["Lfp"])],
        "Rfp": [(0, 0), (18, 0.0), (30, k["Rfp"]), (42, k["Rfp"])],
        "Lfx": [(0, 0), (30, k["Lfx"])], "Rfx": [(0, 0), (30, k["Rfx"])],
        "cry": [(0, 0), (30, k["cry"])], "crz": [(0, 0), (30, k["crz"])],
        "Lax": [(0, 0), (4, -60.0), (12, -48.0), (28, -50.0), (33, k["Lax"] - 6.0), (42, k["Lax"])],
        "Laz": [(0, 0), (4, 24.0), (12, 30.0), (28, 40.0), (34, k["Laz"] + 4.0), (42, k["Laz"])],
        "Le": [(0, 0), (4, -30.0), (28, -20.0), (34, k["Le"]), (42, k["Le"])],
        "Rax": [(0, 0), (4, -54.0), (12, -40.0), (28, -36.0), (34, k["Rax"] - 4.0), (42, k["Rax"])],
        "Raz": [(0, 0), (4, -20.0), (12, -26.0), (28, -36.0), (34, k["Raz"] - 3.0), (42, k["Raz"])],
        "Re": [(0, 0), (4, -24.0), (28, -40.0), (42, k["Re"])],
        "Lhx": [(0, 0), (6, 18.0), (30, 10.0), (36, k["Lhx"])], "Rhx": [(0, 0), (6, 16.0), (30, 10.0), (36, k["Rhx"])],
    }
    return keyed(n, keys), {"grav": Track([(0, 1.0), (18, 1.0), (28, 0.0)])}


def clip_fallen_hold():
    n = 90

    def extra(f, p):
        p["crx"] += 0.4 * wave(f, n, 2)
    return held(fallen_pose(), n, extra), {"loop": True, "grav": Track([(0, 0.0)])}


def clip_lunge():
    # Wind up (the body draws back and turns, the striking arm cocks back), then the strike: a step in on the left
    # foot, the body and the right arm thrown forward, a moment held, and the recovery back onto the old spot.
    n = 26
    keys = {
        "pz": [(0, 0), (5, -6.0), (10, 0.3 * LEG), (14, 0.32 * LEG), (22, 2.0), (26, 0)],
        "py": [(0, 0), (5, -1.5), (10, -7.0), (14, -7.5), (22, -1.0), (26, 0)],
        "crx": [(0, 0), (5, -8.0), (10, 24.0), (14, 22.0), (22, 2.0), (26, 0)],
        "cry": [(0, 0), (5, 14.0), (10, -16.0), (14, -14.0), (22, -2.0), (26, 0)],
        "pry": [(0, 0), (5, 8.0), (10, -10.0), (14, -8.0), (24, 0)],
        "hrx": [(0, 0), (5, 4.0), (10, -10.0), (14, -9.0), (24, 0)],
        "Lfz": [(0, 0), (5, 0.0), (10, 0.42 * LEG), (16, 0.42 * LEG), (23, 0.0), (26, 0)],
        "Lfy": [(0, 0), (5, 0.0), (7, 8.0), (10, 0.0), (16, 0.0), (19, 6.0), (23, 0.0)],
        "Lfp": [(0, 0), (6, 0.0), (8, -12.0), (10, 0.0), (17, 0.0), (19, 10.0), (23, 0.0)],
        "Rtoe": [(0, 0), (7, 0.0), (10, 24.0), (15, 24.0), (22, 0.0)],
        "Rax": [(0, 0), (5, 26.0), (10, -92.0), (14, -86.0), (22, -8.0), (26, 0)],
        "Re": [(0, 0), (5, -64.0), (10, -8.0), (14, -14.0), (22, -16.0), (26, 0)],
        "Rhx": [(0, 0), (5, 14.0), (9, 12.0), (11, -16.0), (16, -4.0), (24, 0)],
        "Lax": [(0, 0), (5, -18.0), (10, 26.0), (14, 22.0), (24, 0)],
        "Le": [(0, 0), (5, -30.0), (10, -40.0), (24, 0)],
    }
    return keyed(n, keys), {}


def clip_laugh():
    # A breath in (anticipation), the head thrown back on the first burst, then the body shaking forward in time with
    # the laugh, the left hand to the belly, and back to standing.
    n = 46
    crx = [(0, 0), (4, -4.0), (8, -6.0)]
    py = [(0, 0), (4, 0.8), (8, 0.6)]
    for i, f in enumerate([13, 18, 23, 28, 33]):
        amp = 1.0 - i / 6.0
        crx += [(f - 2, 9.0 * amp), (f, 4.0 * amp)]
        py += [(f - 2, -1.4 * amp), (f, -0.2 * amp)]
    crx += [(40, 1.0), (46, 0)]
    py += [(40, -0.2), (46, 0)]
    keys = {
        "crx": crx, "py": py,
        "hrx": [(0, 0), (4, -5.0), (9, -18.0), (16, -10.0), (26, -4.0), (36, 2.0), (46, 0)],
        "hrz": [(0, 0), (12, 4.0), (30, -2.0), (46, 0)],
        "Lax": [(0, 0), (10, -24.0), (34, -22.0), (44, 0)],
        "Laz": [(0, 0), (10, -14.0), (34, -14.0), (44, 0)],
        "Le": [(0, 0), (10, -82.0), (34, -80.0), (44, 0)],
        "Lhx": [(0, 0), (12, -10.0), (34, -10.0), (44, 0)],
        "Rax": [(0, 0), (10, -6.0), (34, -4.0), (44, 0)],
        "Raz": [(0, 0), (10, 4.0), (34, 4.0), (44, 0)],
    }
    return keyed(n, keys), {}


def clip_nod():
    # A tiny lift (anticipation), the chin dips, a rebound past level, a second smaller dip, settle.
    n = 24
    keys = {
        "hrx": [(0, 0), (3, -3.0), (8, 15.0), (12, 13.0), (16, -2.5), (20, 2.0), (24, 0)],
        "crx": [(0, 0), (9, 2.2), (16, -0.4), (24, 0)],
        "py": [(0, 0), (9, -0.6), (24, 0)],
    }
    return keyed(n, keys), {}


# ---------------------------------------------------------------- the street's loops
def look_around(f, n, amount):
    return amount * (0.7 * wave(f, n, 1, 0.05) + 0.3 * wave(f, n, 3, 0.4))


def clip_talk():
    # Telling a story: the right hand marks the accents, the head nods on them, the weight drifts.
    n = 120
    keys = {
        "Rax": [(0, -30.0), (12, -44.0), (20, -28.0), (40, -48.0), (52, -30.0), (70, -40.0), (84, -26.0), (100, -46.0), (110, -30.0), (120, -30.0)],
        "Re": [(0, -70.0), (12, -84.0), (20, -64.0), (40, -88.0), (52, -66.0), (70, -80.0), (84, -62.0), (100, -86.0), (120, -70.0)],
        "Ray": [(0, 0.0), (12, -18.0), (24, 6.0), (40, -22.0), (56, 8.0), (70, -14.0), (88, 10.0), (100, -20.0), (120, 0.0)],
        "Rhx": [(0, -6.0), (14, 14.0), (22, -10.0), (42, 16.0), (54, -8.0), (72, 12.0), (86, -8.0), (102, 14.0), (120, -6.0)],
        "Rhz": [(0, 0.0), (40, -16.0), (80, 10.0), (120, 0.0)],
        "Raz": [(0, 4.0), (40, 10.0), (80, 2.0), (120, 4.0)],
        "hrx": [(0, 0.0), (10, 5.0), (18, -1.0), (38, 6.0), (46, 0.0), (66, 4.0), (74, -1.0), (98, 5.0), (106, 0.0), (120, 0.0)],
        "hry": [(0, -4.0), (30, 6.0), (60, -2.0), (90, 8.0), (120, -4.0)],
        "crx": [(0, 0.0), (12, 2.0), (40, 2.5), (100, 2.0), (120, 0.0)],
        "Lax": [(0, -4.0), (60, -8.0), (120, -4.0)], "Le": [(0, -18.0), (60, -26.0), (120, -18.0)],
    }

    def extra(f, p):
        p["px"] += 1.2 * wave(f, n, 1)
        p["prz"] += 1.4 * wave(f, n, 1)
        p["py"] += 0.3 * wave(f, n, 2) - 0.4
    return keyed(n, keys, extra), {"loop": True}


def clip_listen():
    # Listening: the weight on the left leg (the right hip drops, the right knee eases forward), hands loosely held in
    # front, the head tipped toward the talker, now and then a slow nod.
    n = 150
    keys = {
        "hrx": [(0, 0.0), (60, 0.0), (70, 6.0), (78, 1.0), (86, 4.0), (96, 0.0), (150, 0.0)],
        "Lax": [(0, -16.0)], "Laz": [(0, -14.0)], "Le": [(0, -24.0)], "Lhx": [(0, -8.0)],
    }
    keys = mirror(keys, ["ax", "az", "e", "hx"])

    def extra(f, p):
        lean = 0.8 + 0.2 * wave(f, n, 1)
        p["px"] += 2.6 * lean
        p["prz"] += 3.2 * lean
        p["crz"] += -1.4 * lean
        p["py"] += -1.0 * lean + 0.3 * wave(f, n, 3)
        p["Rfz"] += 5.0
        p["Rfx"] += -1.0
        p["Rtoe"] = 6.0 * lean
        p["hrz"] += 4.0 + 1.0 * wave(f, n, 1, 0.3)
        p["hry"] += 3.0 * wave(f, n, 1, 0.6)
        p["crx"] += 0.6 * wave(f, n, 3)
    return keyed(n, keys, extra), {"loop": True}


SMOKE_UP = Track([(0, 0.0), (27, 1.0), (78, 1.0), (105, 0.0), (270, 0.0)])


def clip_smoke():
    # Leaning back on a wall: a draw every nine seconds (the hand up, held, down), the smoke let out with the head back,
    # the other arm folded under the chest, eyes wandering.
    n = 270
    keys = {
        "Lax": [(0, -34.0)], "Laz": [(0, -24.0)], "Le": [(0, -96.0)], "Lhx": [(0, -10.0)],
        "hrx": [(0, 0.0), (27, -4.0), (78, -3.0), (110, -11.0), (140, -2.0), (270, 0.0)],
    }

    def extra(f, p):
        u = SMOKE_UP(f)
        p["prx"] += -7.0
        p["crx"] += -7.0
        p["pz"] += -6.0
        p["Lfz"] += 10.0
        p["Rfz"] += 15.0
        p["Rfx"] += -2.0
        p["Rax"] = lerp(-16.0, -72.0, u)          # the hand comes up in front to the mouth, not over the head
        p["Re"] = lerp(-58.0, -140.0, u)
        p["Raz"] = lerp(4.0, 26.0, u)
        p["Ray"] = lerp(0.0, -24.0, u)
        p["Rhx"] = lerp(-8.0, -24.0, u)
        p["hry"] += look_around(f, n, 18.0) * (1 - u)
        p["py"] += 0.4 * wave(f, n, 3) - 0.8
        p["crx"] += 0.6 * wave(f, n, 3)
    return keyed(n, keys, extra), {"loop": True}


def clip_sit():
    # Sitting on a crate: slouched, forearms on the thighs, hands hanging, breathing, looking up and down the street.
    n = 240
    seat = 53.0
    keys = mirror({"Lax": [(0, -6.0)], "Le": [(0, -62.0)], "Laz": [(0, -4.0)], "Lhx": [(0, 24.0)]}, ["ax", "az", "e", "hx"])

    def extra(f, p):
        p["py"] = seat - STAND_Y + 0.4 * wave(f, n, 4)
        p["pz"] = -8.0
        p["prx"] = -10.0
        p["crx"] += 30.0 + 0.8 * wave(f, n, 4)    # leaning over the knees, so the forearms rest on the thighs
        p["Lfz"] = 0.44 * LEG
        p["Rfz"] = 0.4 * LEG
        p["Lfx"] = 4.0
        p["Rfx"] = -4.0
        p["hry"] = look_around(f, n, 30.0)
        p["hrx"] = -20.0 + 3.0 * wave(f, n, 2, 0.2)
    return keyed(n, keys, extra), {"loop": True, "grav": Track([(0, 0.6)])}


def clip_sweep():
    # Sweeping a shopfront: the broom pulled across in long strokes, the body turning into each one, a small shuffle
    # of the feet between strokes.
    n = 78

    def extra(f, p):
        st = wave(f, n, 1)
        p["crx"] += 14.0
        p["prx"] += 4.0
        p["cry"] += 14.0 * st
        p["pry"] += 5.0 * st
        p["px"] += 1.5 * st
        p["py"] += -2.0 + 0.6 * wave(f, n, 2)
        p["Lax"] = -40.0 + 10.0 * st
        p["Le"] = -36.0
        p["Laz"] = -12.0
        p["Rax"] = -30.0 - 10.0 * st
        p["Re"] = -30.0
        p["Raz"] = 6.0
        p["hrx"] += 10.0
        p["hry"] += -6.0 * st
        p["Lfy"] = 3.0 * math.sin(math.pi * (f - 14) / 10.0) if 14 <= f < 24 else 0.0
        p["Rfy"] = 3.0 * math.sin(math.pi * (f - 53) / 10.0) if 53 <= f < 63 else 0.0
    return keyed(n, {}, extra), {"loop": True}


def clip_vendor():
    # Minding a stall: a wipe of the counter, then leaning on it with both hands, watching the street, upright again.
    n = 360
    keys = {
        "Rax": [(0, 0.0), (10, 0.0), (22, -56.0), (70, -56.0), (84, 0.0), (110, 0.0), (126, -32.0), (320, -32.0), (340, 0.0), (360, 0.0)],
        "Re": [(0, 0.0), (10, 0.0), (22, -30.0), (70, -30.0), (84, 0.0), (110, 0.0), (126, -42.0), (320, -42.0), (340, 0.0), (360, 0.0)],
        "Lax": [(0, 0.0), (110, 0.0), (126, -32.0), (320, -32.0), (340, 0.0), (360, 0.0)],
        "Le": [(0, 0.0), (110, 0.0), (126, -42.0), (320, -42.0), (340, 0.0), (360, 0.0)],
        "crx": [(0, 0.0), (22, 9.0), (70, 9.0), (84, 0.0), (110, 0.0), (126, 7.0), (320, 7.0), (340, 0.0), (360, 0.0)],
        "pz": [(0, 0.0), (110, 0.0), (126, -2.0), (320, -2.0), (340, 0.0), (360, 0.0)],
    }

    def extra(f, p):
        wipe = 1.0 if 22 <= f <= 70 else 0.0
        stroke = math.sin(2 * math.pi * (f - 22) / 12.0)
        p["Ray"] += 18.0 * stroke * wipe
        p["Rhz"] += 10.0 * math.sin(2 * math.pi * (f - 22) / 12.0 + 1.0) * wipe
        p["cry"] += 4.0 * stroke * wipe
        p["hry"] += look_around(f, n, 40.0)
        p["hrx"] += 6.0 * wipe + 2.0 * wave(f, n, 2)
        p["px"] += 1.4 * wave(f, n, 2, 0.2)
        p["prz"] += 1.6 * wave(f, n, 2, 0.2)
        p["py"] += 0.3 * wave(f, n, 6)
    return keyed(n, keys, extra), {"loop": True}


def windup_pose():
    """Both hands on the hilt over the head, the elbows out, the blade laid back over the shoulders: a cut held."""
    return {
        "py": -2.5, "pz": -1.5, "prx": -2.0, "Rfz": -0.18 * LEG, "Lfz": 0.06 * LEG,
        "crx": -6.0, "cry": 6.0, "hrx": 4.0, "hry": -4.0,
        "Lax": -162.0, "Laz": 14.0, "Le": -74.0, "Lhx": 40.0,
        "Rax": -168.0, "Raz": -14.0, "Re": -70.0, "Rhx": 40.0,
    }


def clip_windup():
    # Slow: the right hand goes to the hilt at the hip and draws, both hands come together before the chest, then
    # rise over the head and lay the blade back, the body settling into the stance a little lower at the end.
    n = 90
    k = windup_pose()
    keys = {}
    for ch, v in k.items():
        keys[ch] = [(0, 0), (30, v * 0.35), (62, v * 1.04), (78, v * 0.99), (90, v)]
    keys["Rax"] = [(0, 0), (10, 18.0), (22, -30.0), (40, -70.0), (64, k["Rax"] - 6.0), (80, k["Rax"] + 1.0), (90, k["Rax"])]
    keys["Raz"] = [(0, 0), (10, -22.0), (22, 6.0), (90, k["Raz"])]
    keys["Re"] = [(0, 0), (10, -40.0), (24, -60.0), (40, -50.0), (90, k["Re"])]
    keys["Lax"] = [(0, 0), (20, -6.0), (34, -60.0), (64, k["Lax"] - 6.0), (80, k["Lax"] + 1.0), (90, k["Lax"])]
    return keyed(n, keys), {}


def clip_windup_hold():
    # Held, ready to fall: slow breath, the blade's weight shifting a little in the hands.
    n = 90

    def extra(f, p):
        b = wave(f, n, 2)
        p["crx"] += 0.8 * b
        p["py"] += 0.4 * b
        p["Rax"] += 1.2 * wave(f, n, 1, 0.2)
        p["Lax"] += 1.2 * wave(f, n, 1, 0.25)
    return held(windup_pose(), n, extra), {"loop": True}


# ---------------------------------------------------------------- build the timeline
walk_frames, walk_speed = locomotion(C["walk"], False)
run_frames, run_speed = locomotion(C["run"], True)
CLIPS = [
    ("Idle", idle(120), {"loop": True}),
    ("Walk", walk_frames, {"loop": True, "speed": walk_speed, "rootz": lambda f: walk_speed * 100.0 / FPS * f}),
    ("Run", run_frames, {"loop": True, "speed": run_speed, "rootz": lambda f: run_speed * 100.0 / FPS * f}),
]
for name, fn in (("Stop", clip_stop), ("Bow", clip_bow), ("Receive", clip_receive), ("Drop", clip_drop),
                 ("Kneel", clip_kneel), ("KneelHold", clip_kneel_hold), ("Cower", clip_cower), ("CowerHold", clip_cower_hold),
                 ("Fall", clip_fall), ("FallHold", clip_fallen_hold), ("Lunge", clip_lunge), ("Laugh", clip_laugh),
                 ("Nod", clip_nod), ("Talk", clip_talk), ("Listen", clip_listen), ("Smoke", clip_smoke), ("Sit", clip_sit),
                 ("Sweep", clip_sweep), ("Vendor", clip_vendor), ("WindUp", clip_windup), ("WindUpHold", clip_windup_hold)):
    frames, opts = fn()
    CLIPS.append((name, frames, opts))


def root_fn(opts):
    r = opts.get("rootz")
    if isinstance(r, Track):
        v0 = opts.get("v0", 0.0)
        return lambda f: V(0.0, 0.0, r(f) if f >= 0 else v0 * f)
    if r is not None:
        return lambda f: V(0.0, 0.0, r(f))
    return lambda f: V()


ALL = [TORSO, PELVIS, HEAD] + [d[s] for d in (HIP, KNEE, FOOT, ARM, ELBOW, HAND) for s in SIDES] \
    + [jt for c in CAPE for jt in c["joints"]] + [jt for h in HAIR_DEF for jt in h["joints"]]
curves = {jt: ([], [], [], []) for jt in ALL}          # times, rx, ry, rz (radians)
torso_t, head_t = [], []
timeline = []
start = 0


def put(jt, t, q):
    e = q.asEulerRotation()
    c = curves[jt]
    c[0].append(t); c[1].append(e.x); c[2].append(e.y); c[3].append(e.z)


for name, frames, opts in CLIPS:
    n = len(frames)
    loop = opts.get("loop", False)
    if "grav" in opts:
        for f, p in enumerate(frames):
            p["grav"] = opts["grav"](f)
    solved = [solve(p, p.get("_feet")) for p in frames]
    for p, (_, w) in zip(frames, solved):
        p["_w"] = w
    root = root_fn(opts)

    cape_turns = []
    if CAPE:
        if COAT:
            parent_of = lambda p: (p["_w"]["pelvis"], p["_w"]["pq"])
        else:
            parent_of = lambda p: (p["_w"]["torso_t"], p["_w"]["cq"])
        for c in CAPE:
            cape_turns.append(follow(frames, loop, root, parent_of, c, CAPE_MOVE, lambda p: p["_w"]["push"]))
    hair_turns = [follow(frames, loop, root, lambda p: (p["_w"]["head_p"], p["_w"]["head_q"]), h, h) for h in HAIR_DEF]

    count = n + 1 if loop else n                     # a loop's last key repeats its first
    for f in range(count):
        g = f % n
        out, w = solved[g]
        t = start + f
        for jt, q in out.items():
            put(jt, t, q)
        for c, turns in zip(CAPE, cape_turns):
            for jt, q in zip(c["joints"], turns[g]):
                put(jt, t, q)
        for h, turns in zip(HAIR_DEF, hair_turns):
            for jt, q in zip(h["joints"], turns[g]):
                put(jt, t, q)
        torso_t.append((t, w["torso_t"]))
        head_t.append((t, w["head_t"]))
    timeline.append({"name": name, "start": start, "frames": n, "loop": loop, "speed": round(opts.get("speed", 0.0), 4)})
    print("keyed", name, n, "frames")
    start += count + 9


def unwrap(rx, ry, rz):
    """Euler angles that never jump: each frame takes whichever equivalent angles lie nearest the last frame's."""
    ox, oy, oz = [rx[0]], [ry[0]], [rz[0]]
    for x, y, z in list(zip(rx, ry, rz))[1:]:
        best, bd = None, 1e9
        for cx, cy, cz in ((x, y, z), (x + math.pi, math.pi - y, z + math.pi)):
            cx += round((ox[-1] - cx) / (2 * math.pi)) * 2 * math.pi
            cy += round((oy[-1] - cy) / (2 * math.pi)) * 2 * math.pi
            cz += round((oz[-1] - cz) / (2 * math.pi)) * 2 * math.pi
            d = abs(cx - ox[-1]) + abs(cy - oy[-1]) + abs(cz - oz[-1])
            if d < bd:
                best, bd = (cx, cy, cz), d
        ox.append(best[0]); oy.append(best[1]); oz.append(best[2])
    return ox, oy, oz


def key_curve(node, attr, ts, vals, angular):
    sel = om.MSelectionList()
    sel.add(node + "." + attr)
    plug = sel.getPlug(0)
    for c in mc.listConnections(node + "." + attr, type="animCurve") or []:
        mc.delete(c)
    fn = oma.MFnAnimCurve()
    fn.create(plug, oma.MFnAnimCurve.kAnimCurveTA if angular else oma.MFnAnimCurve.kAnimCurveTL)
    fn.addKeys([om.MTime(t, om.MTime.kNTSCFrame) for t in ts], vals,
               oma.MFnAnimCurve.kTangentLinear, oma.MFnAnimCurve.kTangentLinear)


for jt, (ts, rx, ry, rz) in curves.items():
    if not ts:
        continue
    rx, ry, rz = unwrap(rx, ry, rz)
    key_curve(jt, "rotateX", ts, rx, True)
    key_curve(jt, "rotateY", ts, ry, True)
    key_curve(jt, "rotateZ", ts, rz, True)
for node, data in ((TORSO, torso_t), (HEAD, head_t)):
    ts = [t for t, _ in data]
    for axis in "XYZ":
        key_curve(node, "translate" + axis, ts, [getattr(v, axis.lower()) for _, v in data], False)

last = start
mc.playbackOptions(minTime=0, maxTime=last)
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
mel.eval("FBXExportBakeComplexEnd -v %d" % last)
mel.eval('FBXExport -f "{}" -s'.format(FBX.replace("\\", "/")))
with open(os.path.join(OUT_DIR, NAME + "_Anim.json"), "w") as fh:
    json.dump({"fps": FPS, "walkSpeed": round(walk_speed, 4), "runSpeed": round(run_speed, 4), "clips": timeline}, fh, indent=1)
print("WROTE", FBX, "clips", len(timeline), "frames", last, "walk %.2f m/s run %.2f m/s" % (walk_speed, run_speed),
      "cape chains", len(CAPE), "coat" if COAT else "", "hair chains", len(HAIR_DEF))
