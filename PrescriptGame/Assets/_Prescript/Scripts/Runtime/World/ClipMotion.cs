using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Prescript
{
    /// <summary>
    /// Plays a character's keyed clips, all made in Maya (Art/Maya/anim_character.py): the stand, walk and run loops
    /// blended by how fast the character really moves (the step timed to the ground, so the feet keep pace), a stop
    /// that settles when a walk ends, story actions played once or held (kneel, cower, fall), and a standing loop that
    /// can replace the plain stand (talking, smoking, sitting). Movers only move and turn the root; nothing here is
    /// simulated.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ClipMotion : MonoBehaviour
    {
        [Serializable]
        public class Named
        {
            public string name;
            public AnimationClip clip;
            public bool loop;
        }

        public AnimationClip idle, walk, run;
        [Tooltip("Actions and standing loops, by name (Bow, Kneel, KneelHold, Talk, ...).")]
        public Named[] clips = new Named[0];
        [Tooltip("The ground speeds the walk and run loops were keyed for, m/s.")]
        public float walkSpeed = 1.4f, runSpeed = 4.5f;
        [Tooltip("Seconds to blend between standing, walking and running.")]
        public float blend = 0.18f;
        [Tooltip("A bone put back at rest after every pose: the first-person arms' View, since the camera moves itself.")]
        public Transform pinned;

        PlayableGraph graph;
        AnimationMixerPlayable top, loco;
        AnimationClipPlayable pIdle, pWalk, pRun;
        readonly AnimationClipPlayable[] bases = new AnimationClipPlayable[2];
        readonly AnimationClipPlayable[] acts = new AnimationClipPlayable[2];
        readonly float[] actW = new float[2], baseW = new float[2];
        readonly Named[] actClip = new Named[2];
        readonly float[] actTime = new float[2], baseTimes = new float[2];
        readonly string[] baseName = new string[2];
        int act = -1, baseSlot = -1;
        float actFade = 0.15f, baseFade = 0.4f;
        string then;
        bool releasing;
        Vector3 lastPos;
        bool primed;
        float speed, speedVel, phase, idleTime, wasMovingFor;
        Transform offsetBone;
        Quaternion offset = Quaternion.identity;

        /// <summary>The speed the loops are being played for, m/s.</summary>
        public float Speed => speed;
        /// <summary>An action is showing (more than half its weight).</summary>
        public bool Busy => act >= 0 && actW[act] > 0.5f;
        /// <summary>The name of the action playing or held, or null.</summary>
        public string Action => act >= 0 && !releasing ? actClip[act].name : null;
        /// <summary>Seconds into the standing loop now set (for things timed to it, like a cigarette's ember).</summary>
        public float BaseTime => baseSlot >= 0 ? baseTimes[baseSlot] : 0f;

        void OnEnable() => Build();
        void OnDisable() => Release();
        void Update() => Tick(Time.deltaTime);

        public void Build()
        {
            Release();
            if (!idle || !walk || !run) return;
            graph = PlayableGraph.Create(name + " motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Motion", GetComponent<Animator>());
            loco = AnimationMixerPlayable.Create(graph, 5);
            pIdle = AnimationClipPlayable.Create(graph, idle);
            pWalk = AnimationClipPlayable.Create(graph, walk);
            pRun = AnimationClipPlayable.Create(graph, run);
            graph.Connect(pIdle, 0, loco, 0);
            graph.Connect(pWalk, 0, loco, 1);
            graph.Connect(pRun, 0, loco, 2);
            top = AnimationMixerPlayable.Create(graph, 3);
            graph.Connect(loco, 0, top, 0);
            output.SetSourcePlayable(top);
            act = baseSlot = -1;
            actW[0] = actW[1] = baseW[0] = baseW[1] = 0f;
            baseName[0] = baseName[1] = null;
            primed = false;
            speed = speedVel = phase = idleTime = wasMovingFor = 0f;
        }

        void Release()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        Named Find(string clipName)
        {
            foreach (var c in clips)
                if (c != null && c.clip && c.name == clipName) return c;
            return null;
        }

        public bool Has(string clipName) => Find(clipName) != null;

        /// <summary>Seconds the named clip lasts (0 if there is none).</summary>
        public float Length(string clipName)
        {
            var c = Find(clipName);
            return c != null ? c.clip.length : 0f;
        }

        /// <summary>Plays an action once (or keeps looping it, if it loops), then returns to moving and standing.</summary>
        public bool Play(string clipName, float fade = 0.15f) => StartAction(clipName, fade, null);

        /// <summary>
        /// Plays an action and stays in it: its "Hold" loop after it if there is one (Kneel, then KneelHold), or its
        /// last frame. <see cref="Stand"/> lets go.
        /// </summary>
        public bool Hold(string clipName, float fade = 0.15f) => StartAction(clipName, fade, Has(clipName + "Hold") ? clipName + "Hold" : clipName);

        /// <summary>Back from any action to moving and standing.</summary>
        public void Stand(float fade = 0.35f)
        {
            if (act < 0) return;
            releasing = true;
            then = null;
            actFade = fade;
        }

        bool StartAction(string clipName, float fade, string next)
        {
            var c = Find(clipName);
            if (c == null || !graph.IsValid()) return false;
            int slot = act == 0 ? 1 : 0;
            if (acts[slot].IsValid())
            {
                graph.Disconnect(top, 1 + slot);
                acts[slot].Destroy();
            }
            acts[slot] = AnimationClipPlayable.Create(graph, c.clip);
            graph.Connect(acts[slot], 0, top, 1 + slot);
            actClip[slot] = c;
            actTime[slot] = 0f;
            if (act < 0) actW[slot] = 0f;
            act = slot;
            actFade = Mathf.Max(0.01f, fade);
            then = next;
            releasing = false;
            return true;
        }

        /// <summary>
        /// Sets the loop shown while standing still (Talk, Listen, Smoke, Sit, Sweep, Vendor), or the plain stand for
        /// null. The change blends over <paramref name="fade"/> seconds.
        /// </summary>
        public void SetBase(string clipName, float fade = 0.4f)
        {
            if (!graph.IsValid()) return;
            if (baseSlot >= 0 && baseName[baseSlot] == clipName) return;
            baseFade = Mathf.Max(0.01f, fade);
            if (clipName == null)
            {
                baseSlot = -1;
                return;
            }
            var c = Find(clipName);
            if (c == null) return;
            int slot = baseSlot == 0 ? 1 : 0;
            if (bases[slot].IsValid())
            {
                graph.Disconnect(loco, 3 + slot);
                bases[slot].Destroy();
            }
            bases[slot] = AnimationClipPlayable.Create(graph, c.clip);
            graph.Connect(bases[slot], 0, loco, 3 + slot);
            baseName[slot] = clipName;
            baseTimes[slot] = 0f;
            baseW[slot] = 0f;
            baseSlot = slot;
        }

        /// <summary>
        /// A turn added on top of the clips for one bone (Pip's fringe dropping once the blindfold is off).
        /// </summary>
        public void SetOffset(Transform bone, Quaternion turn)
        {
            offsetBone = bone;
            offset = turn;
        }

        /// <summary>One frame: reads how far the root moved, sets the blends and the clips' times, poses the bones.</summary>
        public void Tick(float dt)
        {
            if (!graph.IsValid() || dt <= 0f) return;
            Vector3 pos = transform.position;
            if (!primed)
            {
                lastPos = pos;
                primed = true;
            }
            Vector3 d = pos - lastPos;
            d.y = 0f;
            lastPos = pos;
            float v = d.magnitude > 1f ? 0f : d.magnitude / dt;          // a jump to a new place is not a step
            speed = Mathf.SmoothDamp(speed, v, ref speedVel, blend * 0.5f, Mathf.Infinity, dt);

            // A walk that ends settles with the stop: the body rocks over the feet and the cape swings on.
            if (speed > walkSpeed * 0.6f) wasMovingFor += dt;
            else if (speed < 0.15f)
            {
                if (wasMovingFor > 0.4f && act < 0 && baseSlot < 0) Play("Stop", 0.2f);
                wasMovingFor = 0f;
            }

            float toWalk = Mathf.Clamp01(speed / (walkSpeed * 0.55f));
            float toRun = Mathf.Clamp01((speed - walkSpeed) / (runSpeed - walkSpeed));
            float wStand = 1f - toWalk, wRun = toWalk * toRun, wWalk = toWalk - wRun;
            float k = dt / baseFade;
            for (int i = 0; i < 2; i++) baseW[i] = Mathf.MoveTowards(baseW[i], i == baseSlot ? 1f : 0f, k);
            float wBase = baseW[0] + baseW[1];
            float scale = wBase > 1f ? 1f / wBase : 1f;
            loco.SetInputWeight(0, wStand * Mathf.Max(0f, 1f - wBase));
            loco.SetInputWeight(1, wWalk);
            loco.SetInputWeight(2, wRun);
            for (int i = 0; i < 2; i++)
            {
                loco.SetInputWeight(3 + i, wStand * baseW[i] * scale);
                if (bases[i].IsValid())
                {
                    baseTimes[i] += dt;
                    bases[i].SetTime(baseTimes[i] % bases[i].GetAnimationClip().length);
                }
            }

            // Walk and run share one step phase; a cycle covers the ground the loop was keyed to cover.
            float cycleWalk = walkSpeed * walk.length, cycleRun = runSpeed * run.length;
            float cycle = Mathf.Lerp(cycleWalk, cycleRun, toRun);
            phase = Mathf.Repeat(phase + Mathf.Max(speed, walkSpeed * 0.5f * toWalk) / cycle * dt, 1f);
            idleTime += dt;
            pIdle.SetTime(idleTime % idle.length);
            pWalk.SetTime(phase * walk.length);
            pRun.SetTime(phase * run.length);

            TickAction(dt);
            float wAct = 0f;
            for (int i = 0; i < 2; i++)
            {
                top.SetInputWeight(1 + i, Ease(actW[i]));
                wAct += Ease(actW[i]);
            }
            top.SetInputWeight(0, Mathf.Max(0f, 1f - wAct));
            graph.Evaluate(0f);
            if (offsetBone) offsetBone.localRotation *= offset;
            if (pinned) pinned.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void TickAction(float dt)
        {
            if (act < 0) return;
            var c = actClip[act];
            actTime[act] += dt;
            float len = c.clip.length;
            if (!releasing && !c.loop && actTime[act] >= len)
            {
                if (then == c.name) actTime[act] = len;                    // held on its last frame
                else if (then != null) StartAction(then, 0.12f, then);           // into its hold loop
                else releasing = true;
                c = actClip[act];
            }
            float t = c.loop ? actTime[act] % len : Mathf.Min(actTime[act], len);
            acts[act].SetTime(t);
            float k = dt / actFade;
            for (int i = 0; i < 2; i++)
            {
                float target = i == act && !releasing ? 1f : 0f;
                actW[i] = Mathf.MoveTowards(actW[i], target, k);
                if (i != act && actW[i] <= 0f && acts[i].IsValid())
                {
                    graph.Disconnect(top, 1 + i);
                    acts[i].Destroy();
                }
            }
            if (releasing && actW[act] <= 0f)
            {
                graph.Disconnect(top, 1 + act);
                acts[act].Destroy();
                act = -1;
                releasing = false;
                actFade = 0.15f;
            }
        }

        static float Ease(float w) => w * w * (3f - 2f * w);

        /// <summary>Back to standing (a placed or teleported character).</summary>
        public void ResetMotion()
        {
            primed = false;
            speed = speedVel = wasMovingFor = 0f;
        }
    }
}
