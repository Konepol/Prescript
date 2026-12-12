using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Editor-only play-test driver: plays whole nights through the real controls by queueing keyboard and mouse
    /// state, so conditions, slips, tearing and endings run exactly as for a player. Start one from an eval in
    /// Play mode: <c>Playtest.Start("Clean")</c>. Logs lines tagged [Playtest] and saves shots to Temp/Playtest.
    /// </summary>
    public static class Playtest
    {
        static PrescriptManager mgr;
        static NightRun run;
        static FirstPersonController player;
        static EndingDirector endings;
        static string shotPrefix = "";

        public static string Start(string scenario)
        {
            var s = InputSystem.settings;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mgr = UnityEngine.Object.FindAnyObjectByType<PrescriptManager>();
            run = NightRun.Instance;
            player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            endings = UnityEngine.Object.FindAnyObjectByType<EndingDirector>();
            shotPrefix = scenario;
            System.IO.Directory.CreateDirectory("Temp/Playtest");
            IEnumerator body = scenario switch
            {
                "Clean" => Clean(),
                "Hunted" => Hunted(),
                "TierOne" => TierOne(),
                "TierTwo" => TierTwo(),
                _ => null,
            };
            if (body == null) return "Unknown scenario " + scenario;
            run.BeginNight();
            mgr.StartCoroutine(Guard(body));
            return "Started " + scenario;
        }

        static IEnumerator Guard(IEnumerator body)
        {
            float t0 = Time.time;
            while (true)
            {
                object cur;
                try
                {
                    if (!body.MoveNext()) break;
                    cur = body.Current;
                }
                catch (Exception e)
                {
                    Log("EXCEPTION " + e);
                    Keys();
                    yield break;
                }
                yield return cur;
            }
            Keys();
            MouseDown(false);
            Log($"DONE in {Time.time - t0:0}s state={run.State} ending='{run.EndingTitle}' grace={run.Grace} fails={run.FailCount}");
        }

        // ------------------------------------------------------------------ scenarios

        static IEnumerator Clean()
        {
            yield return P1(7);
            yield return P2Give();
            yield return P3Pet();
            yield return P4Walk(false);
            yield return P5Strike();
            yield return P6(obey: true);
            yield return WaitEnded(80f);
            Shot("end_card");
        }

        static IEnumerator Hunted()
        {
            yield return P1(8);                       // miscount: void 1
            yield return P2SunFail();                 // Tier 1 in the sun: void 2
            yield return P3Carry();                   // Tier 2: carry the dog
            yield return P4KneelThenTear();           // Tier 2: kneel, then tear: +2 → hunted
            yield return Chase(standStillFirst: 7f);
            yield return WaitEnded(30f);
            Shot("end_card");
        }

        static IEnumerator TierOne()
        {
            yield return P1(6, checkRecall: true);    // miscount: void 1
            yield return P2ShadeCarry();              // Tier 1: walk the loaf through the shade
            yield return P3Follow();                  // Tier 1: keep the dog in sight
            yield return P4Walk(true);                // Tier 1: backwards
            yield return P5Find();                    // Tier 1: search, then strike
            yield return P6(obey: false);             // Tier 1: tear (refusal)
            yield return Chase(standStillFirst: 0f);
            yield return WaitEnded(30f);
            Shot("end_card");
        }

        static IEnumerator TierTwo()
        {
            yield return P1(8);                       // void 1
            yield return P2SunFail();                 // void 2
            yield return P3Carry();                   // Tier 2: carry the dog
            yield return P4Kneel();                   // Tier 2: kneel until the bell
            yield return P5Deliver();                 // Tier 2: take him to Celine
            yield return P6(obey: true);              // Tier 2: 15 s choice
            yield return WaitEnded(80f);
            Shot("end_card");
        }

        static IEnumerator P4Kneel()
        {
            yield return WaitActive("P4-T2");
            player.Teleport(new Vector3(110.5f, 0.05f, 48.6f), 180f);
            yield return new WaitForSeconds(5f);
            Shot("p4t2_kneel");
            yield return WaitResolved("P4-T2");
        }

        static IEnumerator P5Deliver()
        {
            yield return WaitPhase(PrescriptManager.Phase.Approach, 40f);
            player.Teleport(new Vector3(12.5f, 0.05f, 40f), 270f);
            yield return WaitActive("P5-T2");
            if (!mgr.Current) yield break;
            var hwan = GameObject.Find("Hwan").transform;
            yield return new WaitForSeconds(6.5f);
            Vector3 near = hwan.position + (player.transform.position - hwan.position).normalized * 1.4f;
            player.Teleport(new Vector3(near.x, 0.2f, near.z), Yaw(near, hwan.position));
            yield return new WaitForSeconds(0.3f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.5f);
            Log("P5-T2 Hwan following=" + hwan.GetComponent<Actor>().Moving);
            yield return WalkTo(new Vector3(6.5f, 0f, 40f), 1f, 15f, () => mgr.CurrentPhase != PrescriptManager.Phase.Active);
            yield return WalkTo(new Vector3(8.8f, 0f, 47f), 1f, 15f, () => mgr.CurrentPhase != PrescriptManager.Phase.Active);
            yield return WalkTo(new Vector3(8.8f, 0f, 52.6f), 0.8f, 15f, () => mgr.CurrentPhase != PrescriptManager.Phase.Active);
            Log($"P5-T2 Hwan {Flat(hwan.position - player.transform.position).magnitude:0.0} m behind");
            yield return WaitResolved("P5-T2");
            yield return new WaitForSeconds(2.5f);
            Shot("p5t2_shadow");
        }

        // ------------------------------------------------------------------ Prescripts

        static IEnumerator P1(int waves, bool checkRecall = false)
        {
            yield return WaitActive("P1");
            if (checkRecall)
            {
                var slip = UnityEngine.Object.FindAnyObjectByType<SlipUI>();
                Log("slip reading on arrival=" + slip.IsReading);
                yield return new WaitForSeconds(7f);
                Log("slip reading after 7s=" + slip.IsReading);
                yield return Tap(Key.Tab);
                yield return new WaitForSeconds(0.6f);
                Log("after Tab reading=" + slip.IsReading);
                Shot("slip_recalled");
                MouseDown(true);
                yield return null;
                yield return null;
                bool held = slip.HoldsPointer;
                MouseDown(false);
                yield return new WaitForSeconds(0.6f);
                Log($"after click reading={slip.IsReading} heldPointerDuringClick={held}");
                yield return Tap(Key.Tab);
                yield return new WaitForSeconds(0.4f);
                Log("after second Tab reading=" + slip.IsReading);
                yield return Tap(Key.Tab);
                yield return new WaitForSeconds(0.4f);
                Log("after third Tab reading=" + slip.IsReading);
            }
            var zone = UnityEngine.Object.FindObjectsByType<PrescriptZone>().First(z => z.name == "P1_WaveSpot");
            player.Teleport(zone.transform.position + Vector3.up * 0.1f, 90f);
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < waves; i++)
            {
                yield return Tap(Key.Q);
                yield return new WaitForSeconds(0.75f);
            }
            yield return WaitResolved("P1");
        }

        static IEnumerator BuyFromHwan()
        {
            player.Teleport(new Vector3(0.4f, 0.2f, 40f), 270f);
            yield return new WaitForSeconds(0.4f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator P2Give()
        {
            yield return WaitActive("P2");
            yield return BuyFromHwan();
            var give = (GiveItemToNthCondition)mgr.Current.condition;
            Log("P2 bought=" + give.Bought);
            yield return new WaitForSeconds(3f);
            foreach (var name in new[] { "Local_Man", "Local_Porter", "Old_Woman" })
            {
                var who = GameObject.Find(name).transform;
                Vector3 front = who.position + who.forward * 1.8f;
                player.Teleport(new Vector3(front.x, 0.05f, front.z), Yaw(front, who.position));
                yield return new WaitForSeconds(0.25f);
            }
            Log("P2 met=" + string.Join(",", give.Met.Select(m => m.name)));
            yield return Tap(Key.E);
            yield return WaitResolved("P2");
        }

        static IEnumerator P2SunFail()
        {
            yield return WaitActive("P2-T1");
            yield return BuyFromHwan();
            var shade = (ShadeCarryCondition)mgr.Current.condition;
            Vector3 sunny = Vector3.zero;
            for (float x = 6f; x < 60f && sunny == Vector3.zero; x += 2f)
            for (float z = 6f; z < 74f && sunny == Vector3.zero; z += 2f)
            {
                var p = new Vector3(x, 0f, z);
                if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, 2.5f) && shade.Sunlit(p + Vector3.up * 1.2f)) sunny = p;
            }
            Log("P2-T1 sunny spot " + sunny);
            player.Teleport(sunny + Vector3.up * 0.1f, 0f);
            yield return WaitResolved("P2-T1");
        }

        static IEnumerator P2ShadeCarry()
        {
            yield return WaitActive("P2-T1");
            yield return BuyFromHwan();
            var shade = (ShadeCarryCondition)mgr.Current.condition;
            float worst = 0f;
            foreach (var wp in new[] { new Vector3(6.5f, 0f, 40f), new Vector3(12.8f, 0f, 43f), new Vector3(12.8f, 0f, 66.5f), new Vector3(22f, 0f, 68.5f), new Vector3(34f, 0f, 70f), new Vector3(34.5f, 0f, 74.5f) })
            {
                yield return WalkTo(wp, 1.2f, 30f, () => { worst = Mathf.Max(worst, shade.InSun); return mgr.CurrentPhase != PrescriptManager.Phase.Active; });
                if (mgr.CurrentPhase != PrescriptManager.Phase.Active) break;
            }
            Log($"P2-T1 longest stretch in sun {worst:0.0}s");
            yield return WaitResolved("P2-T1");
        }

        static IEnumerator P3Pet()
        {
            yield return WaitActive("P3");
            var dog = UnityEngine.Object.FindAnyObjectByType<Dog>();
            Vector3 at = dog.transform.position + Vector3.back * 1.4f;
            player.Teleport(at, 0f);
            for (int i = 0; i < 5; i++)
            {
                if (Flat(dog.transform.position - player.transform.position).magnitude > 1.8f)
                    player.Teleport(dog.transform.position + (player.transform.position - dog.transform.position).normalized * 1.4f + Vector3.up * 0.05f, 0f);
                player.FaceYaw(Yaw(player.transform.position, dog.transform.position));
                yield return new WaitForSeconds(0.25f);
                var focus = UnityEngine.Object.FindAnyObjectByType<PlayerInteractor>().Focus;
                Log($"P3 pet {i + 1}: focus={(focus ? focus.name : "none")} dogDist={Flat(dog.transform.position - player.transform.position).magnitude:0.0} dogMode={dog.Current}");
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.45f);
            }
            yield return WaitResolved("P3");
            Log("P3 dog " + dog.Current);
        }

        static IEnumerator P3Follow()
        {
            yield return WaitActive("P3-T1");
            var dog = UnityEngine.Object.FindAnyObjectByType<Dog>();
            player.Teleport(dog.transform.position + Vector3.back * 3f, 0f);
            var follow = (FollowSightCondition)mgr.Current.condition;
            float blind = 0f;
            while (mgr.CurrentPhase == PrescriptManager.Phase.Active)
            {
                blind = follow.InSight() ? 0f : blind + Time.deltaTime;
                if (blind > 1.5f && blind - Time.deltaTime <= 1.5f)
                {
                    Vector3 eye = Camera.main.transform.position, tgt = dog.transform.position + Vector3.up * 0.45f;
                    Physics.Linecast(eye, tgt, out var h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    Log($"P3-T1 losing the dog: dist={(tgt - eye).magnitude:0.0} blocker={(h.transform ? h.transform.name : "none")} player={player.transform.position} dog={dog.transform.position}");
                }
                Vector3 d = dog.transform.position - player.transform.position;
                d.y = 0f;
                player.FaceYaw(Yaw(player.transform.position, dog.transform.position));
                if (d.magnitude > 3.5f) Keys(Key.W);
                else Keys();
                yield return null;
            }
            Keys();
            Log("P3-T1 dog " + dog.Current);
            yield return WaitResolved("P3-T1");
        }

        static IEnumerator P3Carry()
        {
            yield return WaitActive("P3-T2");
            var dog = UnityEngine.Object.FindAnyObjectByType<Dog>();
            player.Teleport(dog.transform.position + Vector3.back * 1.4f, 0f);
            player.FaceYaw(Yaw(player.transform.position, dog.transform.position));
            yield return new WaitForSeconds(0.3f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.3f);
            Shot("p3t2_carry");
            yield return WalkTo(new Vector3(35f, 0f, 74.8f), 1f, 20f, () => mgr.CurrentPhase != PrescriptManager.Phase.Active);
            yield return WaitResolved("P3-T2");
        }

        static IEnumerator P4Walk(bool backwards)
        {
            string id = backwards ? "P4-T1" : "P4";
            yield return WaitActive(id);
            player.Teleport(new Vector3(110.5f, 0.05f, 65f), backwards ? 0f : 180f);
            yield return new WaitForSeconds(0.4f);
            var beaters = UnityEngine.Object.FindAnyObjectByType<ThumbBeaters>();
            float t = 0f;
            bool shot = false;
            while (mgr.CurrentPhase == PrescriptManager.Phase.Active && t < 70f)
            {
                player.FaceYaw(backwards ? 0f : 180f);
                // Steer to the barricade's gap.
                float dx = player.transform.position.x - 110.5f;
                if (backwards) Keys(Key.S, dx > 0.4f ? Key.A : dx < -0.4f ? Key.D : Key.None);
                else Keys(Key.W, dx > 0.4f ? Key.D : dx < -0.4f ? Key.A : Key.None);
                if (!shot && beaters.Hits >= 2)
                {
                    shot = true;
                    Shot(backwards ? "p4t1_backwards" : "p4_beating");
                }
                if (Mathf.FloorToInt(t / 3f) != Mathf.FloorToInt((t + Time.deltaTime) / 3f))
                    Log($"{id} t={t:0} pos={player.transform.position} hits={beaters.Hits}");
                t += Time.deltaTime;
                yield return null;
            }
            Keys();
            Log($"{id} hits={beaters.Hits} z={player.transform.position.z:0.0} t={t:0.0}s");
            yield return WaitResolved(id);
        }

        static IEnumerator P4KneelThenTear()
        {
            yield return WaitActive("P4-T2");
            player.Teleport(new Vector3(110.5f, 0.05f, 48.6f), 180f);
            yield return new WaitForSeconds(4f);
            Shot("p4t2_kneel");
            var kneel = (KneelCondition)mgr.Current.condition;
            Log("P4-T2 kneeling=" + kneel.Kneeling);
            Keys(Key.R);
            yield return new WaitForSeconds(0.5f);
            Shot("p4t2_tearing");
            yield return new WaitForSeconds(1.0f);
            Keys();
            yield return WaitResolved("P4-T2");
        }

        static IEnumerator P5Strike()
        {
            yield return WaitPhase(PrescriptManager.Phase.Approach, 40f);
            player.Teleport(new Vector3(12.5f, 0.05f, 40f), 270f);
            yield return WaitActive("P5");
            var hwan = GameObject.Find("Hwan").transform;
            Shot("p5_slip");
            float t = 0f;
            while (Flat(hwan.position - player.transform.position).magnitude > 1.7f && t < 40f)
            {
                player.FaceYaw(Yaw(player.transform.position, hwan.position));
                Keys(Key.W);
                t += Time.deltaTime;
                yield return null;
            }
            Keys();
            Log($"P5 heavy approach took {t:0.0}s");
            Shot("p5_close");
            MouseDown(true);
            yield return new WaitForSeconds(1.3f);
            MouseDown(false);
            yield return new WaitForSeconds(0.45f);
            Shot("p5_gauze");
            yield return WaitResolved("P5");
            yield return new WaitForSeconds(1f);
            Shot("p5_after");
        }

        static IEnumerator P5Find()
        {
            yield return WaitPhase(PrescriptManager.Phase.Approach, 40f);
            player.Teleport(new Vector3(12.5f, 0.05f, 40f), 270f);
            yield return WaitActive("P5-T1");
            if (!mgr.Current) yield break;
            var punish = (PunishCondition)mgr.Current.condition;
            foreach (var spot in punish.hidingSpots)
            {
                if (GameObject.Find("Hwan") && GameObject.Find("Hwan").activeInHierarchy) break;
                Vector3 p = spot.transform.position;
                Vector3 from = p + (new Vector3(4f, 0f, 40f) - p).normalized * 1.3f;
                player.Teleport(new Vector3(from.x, 0.2f, from.z), Yaw(from, p));
                yield return new WaitForSeconds(0.3f);
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.4f);
                Log("P5-T1 searched " + spot.name);
            }
            var hwan = GameObject.Find("Hwan").transform;
            Log($"P5-T1 Hwan out of hiding, {Flat(hwan.position - player.transform.position).magnitude:0.0} m away");
            var slip = UnityEngine.Object.FindAnyObjectByType<SlipUI>();
            yield return WaitUntil(() => !slip.IsReading, 8f);
            yield return WalkTo(hwan.position, 1.5f, 10f, null);
            Shot("p5t1_found");
            MouseDown(true);
            yield return new WaitForSeconds(1.3f);
            MouseDown(false);
            yield return WaitResolved("P5-T1");
        }

        static IEnumerator P6(bool obey)
        {
            yield return WaitPhase(PrescriptManager.Phase.Approach, 60f);
            yield return new WaitForSeconds(1.5f);
            player.Teleport(new Vector3(25f, 0.05f, 5.5f), 180f);
            yield return WalkTo(new Vector3(25f, 0f, 2f), 0.6f, 6f, () => mgr.CurrentPhase != PrescriptManager.Phase.Approach);
            yield return WaitPhase(PrescriptManager.Phase.Active, 20f);
            yield return new WaitForSeconds(8f);
            Shot("p6_standoff");
            if (!mgr.Current) yield break;
            var final = (FinalChoiceCondition)mgr.Current.condition;
            Log("P6 mirrored slip=" + final.Mirrored);
            if (obey)
            {
                MouseDown(true);
                yield return new WaitForSeconds(1.8f);
                MouseDown(false);
                yield return new WaitForSeconds(9f);
                Shot("endingA_witness");
                yield return new WaitForSeconds(9f);
                Shot("endingA_clear");
            }
            else
            {
                Keys(Key.R);
                yield return new WaitForSeconds(1.4f);
                Keys();
            }
        }

        static IEnumerator Chase(float standStillFirst)
        {
            yield return WaitUntil(() => endings.Chasing, 20f);
            Log("chase started, Celine " + endings.CelineDistance.ToString("0.0") + " m away");
            if (standStillFirst > 0f)
            {
                yield return new WaitForSeconds(standStillFirst);
                Log("after standing still: catches=" + endings.Catches);
                yield return new WaitForSeconds(2.5f);
            }
            var mark = GameObject.Find("ChaseThreadMark").transform;
            float t = 0f;
            bool shot = false;
            while (endings.Chasing && t < 120f)
            {
                player.FaceYaw(Yaw(player.transform.position, mark.position));
                Keys(Key.W);
                if (!shot && t > 6f)
                {
                    shot = true;
                    Shot("chase");
                }
                t += Time.deltaTime;
                yield return null;
            }
            Keys();
            Log($"chase ran {t:0.0}s catches={endings.Catches} reachedEdge={!endings.Chasing} at {player.transform.position}");
            yield return new WaitForSeconds(1.2f);
            Shot("edge");
        }

        // ------------------------------------------------------------------ helpers

        static IEnumerator WaitActive(string id, float timeout = 90f)
        {
            yield return WaitUntil(() => mgr.Current && mgr.Current.data.id == id && mgr.CurrentPhase == PrescriptManager.Phase.Active, timeout);
            if (!(mgr.Current && mgr.Current.data.id == id)) Log($"!! expected {id}, got {(mgr.Current ? mgr.Current.data.id : "none")} phase={mgr.CurrentPhase}");
        }

        static IEnumerator WaitResolved(string id, float timeout = 120f)
        {
            yield return WaitUntil(() => mgr.CurrentPhase != PrescriptManager.Phase.Active, timeout);
            Log($"{id} -> {mgr.LastOutcome} fails={run.FailCount} grace={run.Grace}");
        }

        static IEnumerator WaitPhase(PrescriptManager.Phase phase, float timeout) => WaitUntil(() => mgr.CurrentPhase == phase, timeout);

        static IEnumerator WaitEnded(float timeout) => WaitUntil(() => run.State == RunState.Ended, timeout);

        static IEnumerator WaitUntil(Func<bool> cond, float timeout)
        {
            float t = 0f;
            while (!cond() && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        static IEnumerator WalkTo(Vector3 target, float radius, float timeout, Func<bool> stop)
        {
            float t = 0f;
            while (Flat(target - player.transform.position).magnitude > radius && t < timeout && (stop == null || !stop()))
            {
                player.FaceYaw(Yaw(player.transform.position, target));
                Keys(Key.W);
                t += Time.deltaTime;
                yield return null;
            }
            Keys();
        }

        static IEnumerator Tap(Key key)
        {
            Keys(key);
            yield return new WaitForSeconds(0.08f);
            Keys();
            yield return null;
        }

        static void Keys(params Key[] keys)
        {
            var list = keys.Where(k => k != Key.None).ToArray();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(list));
        }

        static void MouseDown(bool down)
        {
            var state = new MouseState();
            if (down) state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(Mouse.current, state);
        }

        static float Yaw(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static void Shot(string name)
        {
            string path = $"Temp/Playtest/{shotPrefix}_{name}.png";
            ScreenCapture.CaptureScreenshot(path);
            Log("shot " + path);
        }

        static void Log(string s) => Debug.Log("[Playtest] " + s);
    }
}
