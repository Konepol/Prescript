using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Punish the one who spoke after dark." (P5, One-sided: punish) and its replacements.
    /// Strike (base): every step toward Hwan is a held press while he pleads; reach him and raise the blade with the
    /// gauge (<see cref="BladeDraw"/>), letting go at the top to strike. Lowered all the way, it is not done; left
    /// standing twenty seconds, Celine steps in and does it while the eyes close.
    /// Find (Tier 1): he hides in the bakery; search the marked spots, then strike.
    /// Deliver (Tier 2): take him to the Proxy, who carries it out as shadows on a wall.
    /// The hit is never shown: white gauze, a muffled thud, his voice cut off mid-word, the warm light dying.
    /// </summary>
    public class PunishCondition : PrescriptCondition
    {
        public enum Mode { Strike, Find, Deliver }

        public Mode mode = Mode.Strike;
        public Actor target;
        public Interactable targetInteract;
        [Tooltip("Where he cowers when the slip arrives (Strike, Deliver).")]
        public Transform cowerMark;
        [Tooltip("Find: marked places he may be hiding.")]
        public Interactable[] hidingSpots = new Interactable[0];
        public PrescriptZone[] hidingMarkers = new PrescriptZone[0];
        [Tooltip("Deliver: the Proxy and where she waits.")]
        public Actor proxy;
        public PrescriptZone proxyZone;
        public ShadowStage stage;
        [Tooltip("The bakery's warm light: it flickers out after the hit.")]
        public Light warmLight;
        [Tooltip("Left on the floor after the hit (treatment H).")]
        public GameObject aftermath;
        [Header("After the strike: cut outside")]
        [Tooltip("Where the Proselyte stands in the rain after the cut to black, facing the bakery.")]
        public Transform outsideMark;
        [Tooltip("The familia, filing out past the Proselyte without a word.")]
        public Actor[] filePast = new Actor[0];
        public Vector3[] filePastTo = new Vector3[0];
        public float blackSeconds = 1.6f;

        public float strikeRange = 1.9f;
        public float perfectSeconds = 20f;
        public float pleadInterval = 3.4f;
        public DialogueLine[] pleading = new DialogueLine[0];
        public string dragPrompt = "[Hold Mouse] Drag up to raise the blade, let go at the top to strike";
        [Tooltip("Left standing this long with the blade offered, the Proxy does it instead.")]
        public float idleSeconds = 20f;
        [Tooltip("Where the Proxy steps in beside you, from you toward him: sideways (m) and along (share of the way).")]
        public float proxySide = 1.3f;
        public string searchPrompt = "[E] Search";
        [Tooltip("Found, he runs this far before the bakery's walls stop him.")]
        public float boltDistance = 3f;
        public Vector2 boltMin = new Vector2(-3.6f, 34.2f);
        public Vector2 boltMax = new Vector2(3.4f, 45.8f);
        bool bolting;
        public string takePrompt = "[E] Take him";

        readonly BladeDraw draw = new BladeDraw();
        float elapsed, nextPlea, struckAt;
        int plea;
        bool found, taken, done, inRange, abandoned, held;
        Interactable hiddenIn;

        public override bool Perfect => struckAt <= perfectSeconds;

        public override DeadlineClock Clock => draw.Clock;

        public override string Prompt
        {
            get
            {
                if (done) return null;
                if (mode != Mode.Deliver && found && inRange && draw.Progress < 0.995f) return dragPrompt;
                return null;
            }
        }

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            draw.Reset();
            draw.idleSeconds = idleSeconds;
            abandoned = held = false;
            elapsed = 0f;
            struckAt = 999f;
            plea = 0;
            nextPlea = 1.5f;
            found = mode != Mode.Find;
            taken = done = inRange = false;
            ctx.Arms.BladeOut = true;

            if (mode == Mode.Find)
            {
                hiddenIn = hidingSpots[Random.Range(0, hidingSpots.Length)];
                target.Hide();
                foreach (var spot in hidingSpots)
                {
                    if (string.IsNullOrEmpty(spot.prompt) || spot.prompt == "[E] Interact") spot.prompt = searchPrompt;
                    spot.Available = true;
                    spot.Interacted += OnSearch;
                }
                foreach (var m in hidingMarkers) if (m) m.SetHighlighted(true);
            }
            else
            {
                target.Show();
                target.Place(cowerMark);
                target.Face(ctx.Player.transform);
                target.Cower();
            }

            if (mode == Mode.Strike) ctx.Player.Style = FirstPersonController.MoveStyle.Heavy;
            if (mode == Mode.Deliver)
            {
                targetInteract.prompt = takePrompt;
                targetInteract.Available = true;
                targetInteract.Interacted += OnTake;
                proxyZone.SetHighlighted(true);
            }
        }

        void OnSearch(Interactable spot)
        {
            spot.Available = false;
            int i = System.Array.IndexOf(hidingSpots, spot);
            if (i >= 0 && i < hidingMarkers.Length && hidingMarkers[i]) hidingMarkers[i].SetHighlighted(false);
            Ctx.Arms.Reach();
            var furniture = spot.GetComponent<SearchSpot>();
            if (furniture) furniture.Open();
            if (spot != hiddenIn)
            {
                Sfx.Play(Sfx.Rustle, 0.5f);
                return;
            }
            found = true;
            foreach (var s in hidingSpots)
            {
                s.Available = false;
                s.Interacted -= OnSearch;
            }
            foreach (var m in hidingMarkers) if (m) m.SetHighlighted(false);
            target.Show();
            // Found, he scrambles out of the hiding place toward the searcher, within reach of the blade.
            Vector3 outOfHiding = Vector3.Lerp(Flat(spot.transform.position), Flat(Ctx.PlayerPosition), 0.45f);
            outOfHiding.y = spot.transform.position.y;
            target.Place(outOfHiding, spot.transform.eulerAngles.y);
            // He bolts: a few desperate steps away from the cloak, until the wall stops him.
            Vector3 away = Flat(outOfHiding - Ctx.PlayerPosition);
            if (away.sqrMagnitude < 0.01f) away = -Ctx.Player.transform.forward;
            Vector3 bolt = outOfHiding + away.normalized * boltDistance;
            bolt.x = Mathf.Clamp(bolt.x, boltMin.x, boltMax.x);
            bolt.z = Mathf.Clamp(bolt.z, boltMin.y, boltMax.y);
            target.Face(null);
            target.WalkTo(bolt, 3.4f);
            bolting = true;
            Sfx.Play(Sfx.Huff, 0.5f);
            Sfx.Play(Sfx.Footstep, 0.7f);
            nextPlea = elapsed;
        }

        void OnTake(Interactable _)
        {
            taken = true;
            targetInteract.Available = false;
            targetInteract.Interacted -= OnTake;
            target.Stand();
            target.Face(null);
            target.Follow(Ctx.Player.transform, new Vector3(0.9f, 0f, -1.3f), 3.8f);
            Ctx.Arms.Reach();
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (found && !taken && elapsed >= nextPlea && pleading.Length > 0)
            {
                Ctx.Manager.Say(new[] { pleading[plea % pleading.Length] });
                plea++;
                nextPlea = elapsed + pleadInterval;
            }

            if (mode == Mode.Deliver)
            {
                if (taken && proxyZone.Contains(Ctx.PlayerPosition)
                          && Vector3.Distance(target.transform.position, Ctx.PlayerPosition) < 4.5f)
                {
                    struckAt = elapsed;
                    done = true;
                    return ConditionStatus.Success;
                }
                return ConditionStatus.Running;
            }

            if (bolting && !target.Moving)
            {
                bolting = false;
                target.Face(Ctx.Player.transform);
                target.Cower();
            }
            inRange = found && Vector3.Distance(Flat(target.transform.position), Flat(Ctx.PlayerPosition)) <= strikeRange;
            // Once the blade is offered the Proselyte stands where they are: no walking about with the prompt up.
            if (inRange != held)
            {
                held = inRange;
                Ctx.Player.MoveLocked = held;
            }
            draw.Update(Ctx, dt, inRange);
            draw.Present(Ctx, inRange);
            if (draw.Struck)
            {
                struckAt = elapsed;
                done = true;
                return ConditionStatus.Success;
            }
            if (draw.Lowered)
            {
                FailReason = "The blade was lowered.";
                done = true;
                return ConditionStatus.Fail;
            }
            if (draw.Abandoned)
            {
                FailReason = "Stood still; the Proxy did it.";
                abandoned = done = true;
                return ConditionStatus.Fail;
            }
            return ConditionStatus.Running;
        }

        public override void End(bool success)
        {
            draw.Close(Ctx);
            if (held) Ctx.Player.MoveLocked = held = false;
            if (!success && Ctx.Arms.Sword) Ctx.Arms.Sword.Lower();
            Ctx.Arms.BladeRaise = 0f;
            Ctx.Player.Style = FirstPersonController.MoveStyle.Free;
            foreach (var s in hidingSpots)
            {
                s.Available = false;
                s.Interacted -= OnSearch;
            }
            foreach (var m in hidingMarkers) if (m) m.SetHighlighted(false);
            targetInteract.Available = false;
            targetInteract.Interacted -= OnTake;
            if (proxyZone) proxyZone.SetHighlighted(false);
            target.StopMoving();
        }

        public override IEnumerator Aftermath(bool success)
        {
            if (success && mode != Mode.Deliver)
            {
                // A + C: the blade comes down into white gauze; his voice stops mid-word.
                Ctx.Arms.Strike();
                if (Ctx.Shell) Ctx.Shell.CutOff();
                yield return new WaitForSeconds(0.18f);
                if (Ctx.Fx) StartCoroutine(Ctx.Fx.Gauze(1.3f, 0.08f, 1.8f));
                yield return new WaitForSeconds(0.4f);
                if (aftermath)
                {
                    aftermath.transform.position = new Vector3(target.transform.position.x, target.transform.position.y + 0.02f, target.transform.position.z);
                    aftermath.SetActive(true);
                }
                target.Hide();
                if (!outsideMark || !Ctx.Fx)
                {
                    yield return new WaitForSeconds(1.2f);
                    if (warmLight) yield return FlickerOut(warmLight);
                    yield break;
                }

                // Cut to black. Then the Proselyte is outside in the rain, the light dies, and the familia files past.
                Ctx.Fx.SetBlack(1f, 0.3f);
                yield return new WaitForSeconds(0.45f);
                Ctx.Player.MoveLocked = true;
                Ctx.Player.Teleport(outsideMark.position, outsideMark.eulerAngles.y);
                yield return new WaitForSeconds(blackSeconds);
                Ctx.Fx.SetBlack(0f, 1.4f);
                yield return new WaitForSeconds(1.8f);
                if (warmLight) yield return FlickerOut(warmLight);
                yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < filePast.Length && i < filePastTo.Length; i++)
                {
                    if (!filePast[i] || !filePast[i].gameObject.activeInHierarchy) continue;
                    filePast[i].Face(null);
                    filePast[i].Stand();
                    filePast[i].WalkTo(filePastTo[i], 1.3f);
                    yield return new WaitForSeconds(0.7f);
                }
                yield return new WaitForSeconds(1.2f);
                Ctx.Player.MoveLocked = false;
                yield break;
            }

            if (abandoned && proxy)
            {
                // Celine steps in at your side, draws and winds up at him; the eyes close before it falls.
                Vector3 me = Flat(Ctx.PlayerPosition), him = Flat(target.transform.position);
                Vector3 along = (him - me).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, along);
                Vector3 at = me + along * Vector3.Distance(me, him) * 0.35f + side * proxySide;
                at.y = target.transform.position.y;
                proxy.Show();
                proxy.Place(at, Quaternion.LookRotation(him - at).eulerAngles.y);
                yield return BladeDraw.TakenFromYou(Ctx, proxy, target.transform);
                if (Ctx.Shell) Ctx.Shell.CutOff();
                Sfx.Play(Sfx.Thud, 0.5f);
                target.Hide();
                if (aftermath)
                {
                    aftermath.transform.position = target.transform.position + Vector3.up * 0.02f;
                    aftermath.SetActive(true);
                }
                if (warmLight) warmLight.enabled = false;
                proxy.Sheathe();
                proxy.Mood(proxy.restMood);
                Ctx.Player.LookTarget = null;
                yield return new WaitForSeconds(1.4f);
                Ctx.Fx.SetBlack(0f, 2.2f);
                yield return new WaitForSeconds(2f);
                Ctx.Player.MoveLocked = false;
                yield break;
            }

            // D: the Proxy carries it out. Seen only as shadows on the wall.
            if (!target.gameObject.activeSelf)
            {
                target.Show();
                target.Place(cowerMark);
            }
            target.Stand();
            yield return new WaitForSeconds(success ? 0.6f : 1.8f);
            yield return stage.Play(proxy, target);
            if (warmLight) yield return FlickerOut(warmLight);
        }

        static IEnumerator FlickerOut(Light l)
        {
            float base_ = l.intensity;
            foreach (float f in new[] { 0.6f, 1f, 0.2f, 0.7f, 0.05f, 0.3f, 0f })
            {
                l.intensity = base_ * f;
                yield return new WaitForSeconds(0.08f);
            }
            l.enabled = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
