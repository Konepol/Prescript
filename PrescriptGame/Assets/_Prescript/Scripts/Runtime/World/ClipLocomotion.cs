using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Prescript
{
    /// <summary>
    /// Plays a character's keyed stand, walk and run loops (made in Maya, Art/Maya/anim_character.py), blended by how
    /// fast the character is really moving. The step is timed to the ground, so the feet keep pace whatever the speed.
    /// Movers only move and turn the root; nothing here is simulated.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ClipLocomotion : MonoBehaviour
    {
        public AnimationClip idle, walk, run;
        [Tooltip("The ground speeds the walk and run loops were keyed for, m/s.")]
        public float walkSpeed = 1.4f, runSpeed = 4.5f;
        [Tooltip("Seconds to blend between standing, walking and running.")]
        public float blend = 0.18f;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable pIdle, pWalk, pRun;
        Vector3 lastPos;
        bool primed;
        float speed, speedVel, phase, idleTime;

        /// <summary>The speed the loops are being played for, m/s.</summary>
        public float Speed => speed;

        void OnEnable() => Build();
        void OnDisable() => Release();
        void Update() => Tick(Time.deltaTime);

        public void Build()
        {
            Release();
            if (!idle || !walk || !run) return;
            graph = PlayableGraph.Create(name + " locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Locomotion", GetComponent<Animator>());
            mixer = AnimationMixerPlayable.Create(graph, 3);
            pIdle = AnimationClipPlayable.Create(graph, idle);
            pWalk = AnimationClipPlayable.Create(graph, walk);
            pRun = AnimationClipPlayable.Create(graph, run);
            graph.Connect(pIdle, 0, mixer, 0);
            graph.Connect(pWalk, 0, mixer, 1);
            graph.Connect(pRun, 0, mixer, 2);
            output.SetSourcePlayable(mixer);
            primed = false;
            speed = speedVel = phase = idleTime = 0f;
        }

        void Release()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        /// <summary>One frame: reads how far the root moved, sets the blend and the loops' times, poses the bones.</summary>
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

            float toWalk = Mathf.Clamp01(speed / (walkSpeed * 0.55f));
            float toRun = Mathf.Clamp01((speed - walkSpeed) / (runSpeed - walkSpeed));
            float wIdle = 1f - toWalk, wRun = toWalk * toRun, wWalk = toWalk - wRun;
            mixer.SetInputWeight(0, wIdle);
            mixer.SetInputWeight(1, wWalk);
            mixer.SetInputWeight(2, wRun);

            // Walk and run share one step phase; a cycle covers the ground the loop was keyed to cover.
            float cycleWalk = walkSpeed * walk.length, cycleRun = runSpeed * run.length;
            float cycle = Mathf.Lerp(cycleWalk, cycleRun, toRun);
            phase = Mathf.Repeat(phase + Mathf.Max(speed, walkSpeed * 0.5f * toWalk) / cycle * dt, 1f);
            idleTime += dt;
            pIdle.SetTime(idleTime % idle.length);
            pWalk.SetTime(phase * walk.length);
            pRun.SetTime(phase * run.length);
            graph.Evaluate(0f);
        }

        /// <summary>Back to standing (a placed or teleported character).</summary>
        public void ResetMotion()
        {
            primed = false;
            speed = speedVel = 0f;
        }
    }
}
