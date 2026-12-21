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
            filmStrikes = scenario.EndsWith("+film");
            scenario = scenario.Replace("+film", "");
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
                "StandStill" => StandStill(),
                "Hunted" => Hunted(),
                "TierOne" => TierOne(),
                "TierTwo" => TierTwo(),
                "Loopholes" => Loopholes(),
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
            yield return P2Give(loophole: false);
            yield return P3Pet(loophole: false);
            yield return P4Walk(false);
            yield return CheckLostGuide();
            yield return P5Strike();
            yield return P6(obey: true);
            yield return WaitEnded(80f);
            Shot("end_card");
        }

        /// <summary>
        /// A clean night that freezes at both strikes: at P5 Celine steps in and does it while the eyes close; at P6
        /// Pip carries out their own slip. Expected ending SEVERED, with no chase.
        /// </summary>
        static IEnumerator StandStill()
        {
            yield return P1(7);
            yield return P2Give(loophole: false);
            yield return P3Pet(loophole: false);
            yield return P4Walk(false);
            yield return P5Strike(standStill: true);
            yield return P6(obey: true, standStill: true);
            yield return WaitEnded(80f);
            Shot("end_card");
        }

        /// <summary>Every base riddle carried out through its loophole: the neon sign, the dog, the statue, walking backwards.</summary>
        static IEnumerator Loopholes()
        {
            yield return P1(7, loophole: true);
            yield return P2Give(loophole: true);
            yield return P3Pet(loophole: true);
            yield return P4Walk(true, "P4");
            yield return P5Strike();
            yield return P6(obey: true);
            yield return WaitEnded(80f);
            Shot("end_card");
        }

        /// <summary>Stands still far from the bakery when P5 starts: the thread should appear, pointing to the area.</summary>
        static IEnumerator CheckLostGuide()
        {
            yield return WaitPhase(PrescriptManager.Phase.Approach, 40f);
            Log("lost guide at approach start=" + mgr.GuideShown);
            yield return new WaitForSeconds(mgr.lostAfterSeconds + 1.5f);
            Log("lost guide after standing still=" + mgr.GuideShown);
            Shot("lost_thread");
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
            yield return P2BagCarry();                // Tier 1: the paper-bag loophole, through the sun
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
            yield return new WaitForSeconds(0.5f);
            Keys(Key.E); // hold to kneel, and keep holding
            yield return new WaitForSeconds(4.5f);
            Shot("p4t2_kneel");
            yield return WaitResolved("P4-T2");
            Keys();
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

        static IEnumerator P1(int waves, bool checkRecall = false, bool loophole = false)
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
            if (loophole)
            {
                // Page Celine once: her reading arrives, the guide shows, and this Prescript can no longer earn Grace.
                yield return Tap(Key.F);
                yield return new WaitForSeconds(mgr.askReplySeconds + 0.4f);
                Log($"P1 asked Celine={mgr.AskedCeline} guide={mgr.GuideShown}");
            }
            var wave = (GestureCountCondition)mgr.Current.condition;
            var tgt = wave.targets.First(t => t.loophole == loophole).point;
            Vector3 centre = new Vector3(60f, 0f, 10f);
            Vector3 at = Flat(tgt.position) + (centre - Flat(tgt.position)).normalized * 4.5f;
            player.Teleport(new Vector3(at.x, 0.1f, at.z), Yaw(at, tgt.position));
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < waves; i++)
            {
                Aim(tgt.position);
                yield return Tap(Key.Q);
                yield return new WaitForSeconds(0.95f);
            }
            Log($"P1 waves counted={wave.Count} at {(wave.Chosen != null ? wave.Chosen.point.parent.name : "nothing")}");
            yield return WaitResolved("P1");
        }

        static IEnumerator BuyFromHwan()
        {
            player.Teleport(new Vector3(0.4f, 0.2f, 40f), 270f);
            yield return new WaitForSeconds(0.4f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator P2Give(bool loophole)
        {
            yield return WaitActive("P2");
            yield return BuyFromHwan();
            var give = (GiveItemToCondition)mgr.Current.condition;
            Log("P2 bought=" + give.Bought);
            yield return new WaitForSeconds(3f);
            var who = loophole ? give.loopholeReceiver : give.rightPerson.Interactable;
            yield return InteractWith(who, 1.4f, () => mgr.CurrentPhase != PrescriptManager.Phase.Active);
            yield return WaitResolved("P2");
        }

        /// <summary>P2 Tier 1 by its loophole: a paper bag from the counter, then straight through the sun.</summary>
        static IEnumerator P2BagCarry()
        {
            yield return WaitActive("P2-T1");
            var shade = (ShadeCarryCondition)mgr.Current.condition;
            yield return InteractWith(shade.bag, 1.2f, () => shade.Bagged);
            Log("P2-T1 bagged=" + shade.Bagged);
            yield return BuyFromHwan();
            Vector3 sunny = SunnySpot(shade);
            player.Teleport(sunny + Vector3.up * 0.1f, 0f);
            yield return new WaitForSeconds(4f);
            Log($"P2-T1 four seconds in the sun with the bag: phase={mgr.CurrentPhase} inSun={shade.InSun:0.0}");
            player.Teleport(new Vector3(35f, 0.1f, 74.8f), 0f);
            yield return WaitResolved("P2-T1");
        }

        static Vector3 SunnySpot(ShadeCarryCondition shade)
        {
            for (float x = 6f; x < 60f; x += 2f)
            for (float z = 6f; z < 74f; z += 2f)
            {
                var p = new Vector3(x, 0f, z);
                if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, 2.5f) && shade.Sunlit(p + Vector3.up * 1.2f)) return p;
            }
            return Vector3.zero;
        }

        static IEnumerator P2SunFail()
        {
            yield return WaitActive("P2-T1");
            yield return BuyFromHwan();
            var shade = (ShadeCarryCondition)mgr.Current.condition;
            Vector3 sunny = SunnySpot(shade);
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

        static IEnumerator P3Pet(bool loophole)
        {
            yield return WaitActive("P3");
            var pet = (InteractCountCondition)mgr.Current.condition;
            var dog = UnityEngine.Object.FindAnyObjectByType<Dog>();
            var target = loophole ? pet.loopholeTarget : pet.target;
            if (!loophole)
            {
                yield return InteractWith(target, 1.3f, () => pet.Kneeling);
                Log("P3 knelt by the dog: " + pet.Kneeling);
            }
            for (int i = 0; i < 5 && mgr.CurrentPhase == PrescriptManager.Phase.Active; i++)
            {
                int before = loophole ? pet.DoneLoophole : pet.Done;
                yield return InteractWith(target, 1.3f, () => (loophole ? pet.DoneLoophole : pet.Done) > before);
                Log($"P3 touch {i + 1}: pets={pet.Done} statue={pet.DoneLoophole}");
                yield return new WaitForSeconds(0.55f);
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
            yield return new WaitForSeconds(1.4f);
            var carry = (CarryToCondition)mgr.Current.condition;
            Log("P3-T2 carrying=" + carry.Carrying);
            Shot("p3t2_carry");
            // Hurry for two seconds (it squirms), then walk gently the rest of the way.
            float t = 0f;
            var gate = new Vector3(35f, 0f, 74.8f);
            while (Flat(gate - player.transform.position).magnitude > 1f && t < 30f && mgr.CurrentPhase == PrescriptManager.Phase.Active)
            {
                player.FaceYaw(Yaw(player.transform.position, gate));
                if (t < 2f) Keys(Key.W); else Keys(Key.W, Key.LeftShift);
                t += Time.deltaTime;
                yield return null;
            }
            Keys();
            Log($"P3-T2 squirm peaked, now {carry.Squirm:0.00}");
            yield return WaitResolved("P3-T2");
        }

        static IEnumerator P4Walk(bool backwards, string idOverride = null)
        {
            string id = idOverride ?? (backwards ? "P4-T1" : "P4");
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
                // Knocked down: press E to get up.
                Key getUp = beaters.Downed && Mathf.Repeat(t, 0.3f) < 0.15f ? Key.E : Key.None;
                if (backwards) Keys(Key.S, dx > 0.4f ? Key.A : dx < -0.4f ? Key.D : Key.None, getUp);
                else Keys(Key.W, dx > 0.4f ? Key.D : dx < -0.4f ? Key.A : Key.None, getUp);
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
            yield return new WaitForSeconds(0.5f);
            Keys(Key.E);
            yield return new WaitForSeconds(3.5f);
            Shot("p4t2_kneel");
            var kneel = (KneelCondition)mgr.Current.condition;
            Log("P4-T2 kneeling=" + kneel.Kneeling);
            Keys(Key.E, Key.R);
            yield return new WaitForSeconds(0.5f);
            Shot("p4t2_tearing");
            yield return new WaitForSeconds(1.0f);
            Keys();
            yield return WaitResolved("P4-T2");
        }

        static IEnumerator P5Strike(bool standStill = false)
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
            if (standStill)
            {
                yield return new WaitForSeconds(21f);
                Shot("p5_celine_turn");
                yield return new WaitForSeconds(3.2f);
                Shot("p5_celine_windup");
                yield return new WaitForSeconds(2.4f);
                Shot("p5_eyes_closing");
                yield return WaitResolved("P5");
                yield return new WaitForSeconds(5f);
                Shot("p5_after_celine");
                yield break;
            }
            // A player whose strike doesn't land simply strikes again.
            for (int attempt = 0; attempt < 3 && mgr.CurrentPhase == PrescriptManager.Phase.Active; attempt++)
            {
                if (attempt > 0) Log($"P5 strike retry {attempt}");
                yield return DragStrike("P5");
                yield return new WaitForSeconds(0.45f);
                if (attempt == 0) Shot("p5_gauze");
                yield return new WaitForSeconds(1.2f);
            }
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
            yield return DragStrike("P5-T1");
            yield return WaitResolved("P5-T1");
        }

        static IEnumerator P6(bool obey, bool standStill = false)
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
            if (standStill)
            {
                yield return new WaitForSeconds(15f);
                Shot("p6_pip_turn");
                yield return new WaitForSeconds(3.6f);
                Shot("p6_pip_windup");
                yield return new WaitForSeconds(2.4f);
                Shot("p6_eyes_closing");
                yield break;
            }
            if (obey)
            {
                yield return DragStrike("P6");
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
                Log("after standing still: catches=" + endings.Catches + " chasing=" + endings.Chasing);
                if (endings.Catches > 0) yield break; // one catch ends the night
                yield return new WaitForSeconds(2.5f);
            }
            var guide = UnityEngine.Object.FindAnyObjectByType<GoldThread>();
            float t = 0f;
            bool shot = false;
            while (endings.Chasing && t < 120f)
            {
                player.FaceYaw(Yaw(player.transform.position, guide.Ahead));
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
            float t = 0f;
            while (!(mgr.Current && mgr.Current.data.id == id && mgr.CurrentPhase == PrescriptManager.Phase.Active) && t < timeout)
            {
                if (mgr.CurrentPhase == PrescriptManager.Phase.Arrival && mgr.Current && mgr.Current.pickup && !mgr.Current.pickup.Taken)
                    yield return TakeSlip();
                t += Time.deltaTime;
                yield return null;
            }
            if (!(mgr.Current && mgr.Current.data.id == id)) Log($"!! expected {id}, got {(mgr.Current ? mgr.Current.data.id : "none")} phase={mgr.CurrentPhase}");
        }

        static IEnumerator WaitResolved(string id, float timeout = 120f)
        {
            yield return WaitUntil(() => mgr.CurrentPhase != PrescriptManager.Phase.Active, timeout);
            Log($"{id} -> {mgr.LastOutcome}{(mgr.LastLoophole ? " (loophole)" : "")} fails={run.FailCount} grace={run.Grace}");
        }

        /// <summary>Walks up to the slip waiting in the world (a passerby, a collar, a mailbox) and takes it.</summary>
        static IEnumerator TakeSlip()
        {
            var step = mgr.Current;
            var pick = step.pickup;
            yield return new WaitForSeconds(0.6f);
            yield return InteractWith(pick.Interactable, 1.2f, () => pick.Taken);
            Log($"{step.data.id} slip taken from {pick.name}: {pick.Taken}");
        }

        /// <summary>Stands near an interactable, looks at it, presses E; retries until done() or four tries.</summary>
        static IEnumerator InteractWith(Interactable it, float distance, Func<bool> done)
        {
            for (int tries = 0; tries < 4 && !done(); tries++)
            {
                Vector3 f = it.FocusPoint;
                Vector3 dir = Flat(player.transform.position - f);
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
                Vector3 at = Flat(f) + dir.normalized * distance;
                player.Teleport(new Vector3(at.x, 0.1f, at.z), Yaw(at, f));
                yield return null;
                Aim(it.FocusPoint);
                yield return new WaitForSeconds(0.3f);
                Aim(it.FocusPoint);
                var focus = UnityEngine.Object.FindAnyObjectByType<PlayerInteractor>().Focus;
                if (focus != it) Log($"  focus on {(focus ? focus.name : "none")}, wanted {it.name}");
                if (it.holdSeconds > 0f)
                {
                    Keys(Key.E);
                    yield return new WaitForSeconds(it.holdSeconds + 0.35f);
                    Keys();
                }
                else yield return Tap(Key.E);
                yield return new WaitForSeconds(0.35f);
            }
        }

        static void Aim(Vector3 point)
        {
            Vector3 d = point - Camera.main.transform.position;
            player.FaceYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            player.FacePitch(-Mathf.Atan2(d.y, Flat(d).magnitude) * Mathf.Rad2Deg);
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

        /// <summary>
        /// Raises the blade on the gauge: holds the button and pushes the mouse up every frame until the gauge's
        /// knob tops out (or the time runs out), then lets go to strike. Logs how long the raise took.
        /// </summary>
        static IEnumerator DragStrike(string id, float maxSeconds = 14f)
        {
            float t = 0f, nextShot = 0f;
            int n = 0;
            string tag = id.ToLower().Replace("-", "");
            while (t < maxSeconds && mgr.CurrentPhase == PrescriptManager.Phase.Active)
            {
                var state = new MouseState { delta = new Vector2(0f, 40f) }.WithButton(MouseButton.Left);
                InputSystem.QueueStateEvent(Mouse.current, state);
                t += Time.deltaTime;
                if (filmStrikes && t >= nextShot)
                {
                    Shot($"{tag}_film_{n++:00}");
                    nextShot += 0.5f;
                }
                if (GaugeAtTop()) break;
                yield return null;
            }
            Log($"{id} raise took {t:0.0}s, top={GaugeAtTop()}");
            // The arms trail the knob a little: give them a moment to reach the hold.
            if (filmStrikes)
                for (int i = 0; i < 3; i++)
                {
                    InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left));
                    yield return new WaitForSeconds(0.4f);
                    Shot($"{tag}_film_{n++:00}");
                }
            Shot(tag + "_raised");
            MouseDown(false);
            yield return null;
            if (filmStrikes)
                foreach (float wait in new[] { 0.05f, 0.08f, 0.1f, 0.25f, 0.5f })
                {
                    yield return new WaitForSeconds(wait);
                    Shot($"{tag}_film_{n++:00}");
                }
        }

        /// <summary>Shots through each raise and strike, for a flipbook.</summary>
        public static bool filmStrikes;

        static bool GaugeAtTop()
        {
            var c = mgr.Current ? mgr.Current.condition : null;
            var f = c ? c.GetType().GetField("draw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) : null;
            return f != null && ((BladeDraw)f.GetValue(c)).AtTop;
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
