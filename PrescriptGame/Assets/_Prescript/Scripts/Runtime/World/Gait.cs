using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The walk of a person, read from how their root actually moves: the step keeps pace with the ground, knees bend
    /// through the swing, elbows trail the shoulders, the body rises over each step and shifts onto the standing leg,
    /// leans into speed and rocks back when it stops, and the head leads a turn. Movers (Actor, Walker) only move and
    /// turn the root, easing in and out; this turns that into a body in motion.
    /// </summary>
    public class Gait
    {
        readonly Transform root, torso, head;
        readonly Transform hipL, hipR, kneeL, kneeR, armL, armR, elbowL, elbowR;
        readonly Quaternion hipLRest, hipRRest, kneeLRest, kneeRRest, armLRest, armRRest, elbowLRest, elbowRRest, headRest;
        readonly float height, hipY;

        Vector3 lastPos;
        float lastYaw;
        bool primed;
        float speed;            // smoothed ground speed, m/s
        float accel;            // smoothed change of speed, m/s²
        float phase;            // radians; one full turn is two steps
        float amount;           // 0 standing, 1 in full stride
        float lean, leanVel;    // a sprung forward lean, so a stop rocks back
        float headYaw, headYawVel;

        /// <summary>The speed the body is actually moving at, as the walk reads it.</summary>
        public float Speed => speed;

        public Gait(Transform root, Transform torso)
        {
            this.root = root;
            this.torso = torso;
            if (!torso) return;
            head = torso.Find("Head");
            hipL = torso.Find("HipL");
            hipR = torso.Find("HipR");
            armL = torso.Find("ArmL");
            armR = torso.Find("ArmR");
            kneeL = hipL ? hipL.Find("Knee") : null;
            kneeR = hipR ? hipR.Find("Knee") : null;
            elbowL = armL ? armL.Find("Elbow") : null;
            elbowR = armR ? armR.Find("Elbow") : null;
            if (hipL) hipLRest = hipL.localRotation;
            if (hipR) hipRRest = hipR.localRotation;
            if (kneeL) kneeLRest = kneeL.localRotation;
            if (kneeR) kneeRRest = kneeR.localRotation;
            if (armL) armLRest = armL.localRotation;
            if (armR) armRRest = armR.localRotation;
            if (elbowL) elbowLRest = elbowL.localRotation;
            if (elbowR) elbowRRest = elbowR.localRotation;
            if (head) headRest = head.localRotation;
            hipY = hipL ? hipL.localPosition.y : 0.9f;
            height = head ? Mathf.Max(0.5f, (head.position.y - root.position.y) / 1.6f) : 1f;
        }

        /// <summary>
        /// Call once a frame after the root has moved. Writes the legs, arms and head, and gives the torso's offset
        /// and tilt for the caller to put on top of its own pose (a cower, a nod).
        /// </summary>
        public void Tick(float dt, out Vector3 torsoOffset, out Quaternion torsoTilt)
        {
            torsoOffset = Vector3.zero;
            torsoTilt = Quaternion.identity;
            if (!torso || dt <= 0f) return;

            Vector3 pos = root.position;
            float yaw = root.eulerAngles.y;
            if (!primed)
            {
                lastPos = pos;
                lastYaw = yaw;
                primed = true;
            }
            Vector3 d = pos - lastPos;
            d.y = 0f;
            bool jumped = d.magnitude > 1f;                     // placed somewhere else, not walked there
            float v = jumped ? 0f : d.magnitude / dt;
            float yawRate = jumped || Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) > 90f ? 0f : Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastPos = pos;
            lastYaw = yaw;

            float before = speed;
            speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-14f * dt));
            accel = Mathf.Lerp(accel, (speed - before) / dt, 1f - Mathf.Exp(-8f * dt));
            float run = Mathf.InverseLerp(1.8f, 4.5f, speed);
            amount = Mathf.MoveTowards(amount, Mathf.Clamp01(speed / 0.7f), dt * 3f);

            // The feet keep pace with the ground: one step per stride length travelled.
            float step = Mathf.Lerp(0.62f, 1.15f, run) * height;
            phase += speed * dt / step * Mathf.PI;
            if (amount < 0.01f) phase = Mathf.MoveTowards(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, dt * 4f);

            float a = amount;
            float sinL = Mathf.Sin(phase), cosL = Mathf.Cos(phase);
            // Legs: the thigh swings; the knee folds as the foot comes through, and stays a little soft on landing.
            float thigh = Mathf.Lerp(24f, 38f, run) * a;
            float fold = Mathf.Lerp(46f, 92f, run);
            float KneeBend(float p) => a * (5f + 8f * Mathf.Max(0f, Mathf.Cos(p + 0.9f)) + fold * Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(p + 0.3f)), 1.4f));
            Set(kneeL, kneeLRest, Quaternion.Euler(KneeBend(phase), 0f, 0f));
            Set(kneeR, kneeRRest, Quaternion.Euler(KneeBend(phase + Mathf.PI), 0f, 0f));

            // Arms against the legs, a little behind them; the elbow bends more as the arm comes forward, more at a run.
            float swing = Mathf.Lerp(20f, 34f, run) * a;
            float sinLag = Mathf.Sin(phase - 0.35f);
            float elbowBase = Mathf.Lerp(8f, 72f, run);
            float elbowSwing = Mathf.Lerp(18f, 26f, run);
            Set(armL, armLRest, Quaternion.Euler(-swing * sinLag, 0f, 0f));
            Set(armR, armRRest, Quaternion.Euler(swing * sinLag, 0f, 0f));
            Set(elbowL, elbowLRest, Quaternion.Euler(-a * (elbowBase + elbowSwing * Mathf.Max(0f, Mathf.Sin(phase - 0.7f))), 0f, 0f));
            Set(elbowR, elbowRRest, Quaternion.Euler(-a * (elbowBase + elbowSwing * Mathf.Max(0f, -Mathf.Sin(phase - 0.7f))), 0f, 0f));

            // The body: up over each passing leg, down on each landing; over onto the standing leg; leaning into speed,
            // sprung so that stopping rocks it back before it settles.
            float rise = Mathf.Lerp(0.022f, 0.045f, run) * height * a * Mathf.Cos(2f * phase);
            float shift = -0.018f * height * a * (1f - 0.6f * run) * cosL;
            float roll = 2.2f * a * (1f - 0.5f * run) * cosL;
            float leanTarget = Mathf.Lerp(2f, 10f, run) * a + Mathf.Clamp(accel * 2.2f, -6f, 6f);
            leanVel += ((leanTarget - lean) * 90f - leanVel * 11f) * dt;
            lean += leanVel * dt;
            torsoTilt = Quaternion.Euler(lean, 0f, roll);
            // The legs hang from the torso, so they take back its lean and roll and stay under the body.
            Set(hipL, hipLRest, Quaternion.Euler(thigh * sinL - lean, 0f, -roll));
            Set(hipR, hipRRest, Quaternion.Euler(-thigh * sinL - lean, 0f, -roll));
            // Tilt about the hips, not the feet, so the lean bends the body instead of tipping it like a post.
            Vector3 pivot = new Vector3(0f, hipY, 0f);
            torsoOffset = new Vector3(shift, rise, 0f) + (pivot - torsoTilt * pivot);

            // The head keeps level against the body's lean and roll, and looks into a turn before the body follows.
            float lookInto = Mathf.Clamp(yawRate * 0.14f, -35f, 35f);
            headYaw = Mathf.SmoothDamp(headYaw, lookInto, ref headYawVel, 0.12f, Mathf.Infinity, dt);
            Set(head, headRest, Quaternion.Euler(-lean * 0.55f, headYaw, -roll * 0.8f));
        }

        /// <summary>Back to standing still, without the step's leftovers (a placed or teleported person).</summary>
        public void Reset()
        {
            primed = false;
            speed = accel = amount = lean = leanVel = headYaw = headYawVel = 0f;
        }

        static void Set(Transform t, Quaternion rest, Quaternion delta)
        {
            if (t) t.localRotation = rest * delta;
        }
    }
}
