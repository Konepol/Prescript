# Animation checklist

How `anim_character.py` keys the clips, written from the principles in Richard Williams' *The Animator's Survival Kit*. Everything is keyed in Maya; nothing is simulated in Unity.

## Walk and run
- Four positions per step: contact (heel down, legs widest), down (weight lands, body lowest), passing (the free leg swings past, body rising), up (pushing off, body highest).
- The foot rolls: the heel strikes tipped up, goes flat, then peels about the ball before the toe leaves. A planted foot stays planted (two-bone leg IK on the key).
- Hips and shoulders turn against each other. The hip of the swinging leg drops; the weight shifts over the standing foot.
- The arm's widest swing comes just after contact, and the hands drag behind the forearm.
- The head is steadier than the body: its bob is smaller and comes a beat later.
- A run has no double support: a flight phase, more lean, the swing leg folds tight.
- Each person walks their own way: Pip light and bouncy, Celine level, the Thumb heavy and wide with the rifle arm held still, Hwan slow and stooped.

## Actions
- Anticipation before every move: a small move the other way first (dip before the bow, wind-up before the lunge).
- Then the action, an overshoot past the pose, and a settle back into it.
- No dead holds: a held pose keeps breathing and drifting slightly (moving hold).
- Joints break in order (successive breaking): hips lead, then chest, then shoulder, elbow, wrist. The head arrives last.
- Timing carries the weight: heavy things start slow and stop hard; light things change direction quickly.

## Cloth and hair
- Overlap and follow-through come from the body's motion, not from physics: each bone of a cape or hair chain follows where the body was a few frames earlier, further down the chain lagging more.
- A little overshoot when the body stops, then it settles.
- Gravity hangs it straight down at rest.
- It never passes through the body or the limbs: the keys push it out of the legs and arms.
