using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The two endings. A: Grace (obey) — the thread to Pip fades, a cut to what is left on the wet ground,
    /// the familia's blindfolded faces and Celine's nod, then she unties the blindfold and the world comes clear.
    /// A new slip arrives; cut before it can be read. B: Severed (refuse, hesitate, tear at P5, or the third void) —
    /// Celine's pager, her sword, and a blind chase by the gold thread to the hub's edge.
    /// </summary>
    public class EndingDirector : MonoBehaviour
    {
        public enum Cause { Refused, Hesitated, TornAtPunish, Hunted }

        [Header("Chase sound")]
        [Tooltip("Heartbeat during the chase; faster as Celine closes in.")]
        [SerializeField] AudioSource heartbeat;
        [SerializeField] AudioSource drone;

        [SerializeField] NightRun run;
        [SerializeField] FirstPersonController player;
        [SerializeField] ViewArms arms;
        [SerializeField] SlipUI slip;
        [SerializeField] ShellUI shell;
        [SerializeField] ScreenFx fx;
        [SerializeField] GoldThread thread;
        [SerializeField] BlindfoldVision blindfold;

        [Header("People")]
        public Actor celine;
        public Actor pip;
        public Actor[] familia = new Actor[0];
        [Tooltip("Pip's blindfold, left on the wet ground (treatment H).")]
        [SerializeField] GameObject pipBlindfold;
        [SerializeField] AudioSource celineSteps;
        [SerializeField] Transform celineSword;

        [Header("Chase")]
        [Tooltip("Street nodes of the hub, for the thread's route to the edge.")]
        public Vector3[] routeNodes = new Vector3[0];
        [Tooltip("Pairs of node indices joined by a street.")]
        public Vector2Int[] routeLinks = new Vector2Int[0];
        public int edgeNode;
        public float reachEdgeRadius = 4f;
        [SerializeField] Transform routeMark;
        [SerializeField] Transform blowingSlip;
        public float celineSpeed = 3.7f;
        public float celineCatchUpSpeed = 4.6f;
        public float catchUpBeyond = 16f;
        public float catchRadius = 1.5f;
        public float headStart = 2.6f;
        [Tooltip("Celine starts from where she stands if this close; otherwise she comes from where you stood.")]
        public float nearbyStart = 30f;

        public bool Chasing { get; private set; }
        public int Catches { get; private set; }
        public float CelineDistance => celine ? Vector3.Distance(celine.transform.position, player.transform.position) : -1f;

        readonly Queue<Vector3> crumbs = new Queue<Vector3>();

        void Awake()
        {
            if (pipBlindfold) pipBlindfold.SetActive(false);
            if (blowingSlip) blowingSlip.gameObject.SetActive(false);
            if (celineSword) celineSword.gameObject.SetActive(false);
            SheathedOnCeline(true);
        }

        // ------------------------------------------------------------------ A: Grace

        public IEnumerator Grace()
        {
            int grace = run.Grace;
            player.MoveLocked = true;
            slip.TearEnabled = false;

            // G: the thread to Pip dims and disappears.
            float fade = thread.fadeSeconds;
            thread.fadeSeconds = 2.4f;
            thread.Clear();
            yield return new WaitForSeconds(1.4f);

            // H: cut to what is left behind on the wet ground.
            pip.Fall();
            if (pipBlindfold)
            {
                Vector3 p = pip.transform.position + pip.transform.forward * 0.7f + pip.transform.right * 0.3f;
                pipBlindfold.transform.SetPositionAndRotation(new Vector3(p.x, 0.02f, p.z), Quaternion.Euler(0f, Random.Range(0f, 180f), 0f));
                pipBlindfold.SetActive(true);
                yield return fx.Cut(0.5f, 0.5f);
                player.LookTarget = pipBlindfold.transform;
                yield return new WaitForSeconds(2.8f);
            }
            thread.fadeSeconds = fade;

            // I: the familia's blindfolded faces; Celine gives one small nod.
            yield return fx.Cut(0.3f, 0.4f);
            foreach (var f in familia)
            {
                if (!f || !f.gameObject.activeInHierarchy) continue;
                player.LookTarget = f.HeadTransform;
                yield return new WaitForSeconds(1.3f);
            }
            player.LookTarget = celine.HeadTransform;
            yield return new WaitForSeconds(0.9f);
            celine.Nod();
            yield return new WaitForSeconds(1.6f);

            // She unties the blindfold. The gauze lifts; the Backstreets come clear for the first time.
            Vector3 toPlayer = player.transform.position - celine.transform.position;
            toPlayer.y = 0f;
            Vector3 stand = player.transform.position - toPlayer.normalized * 1.35f;
            yield return celine.WalkAndWait(stand, 1.4f, 6f);
            celine.Face(player.transform);
            shell.Say(new[] { new DialogueLine("Celine", "Hold still.", 2.2f) });
            yield return new WaitForSeconds(1.4f);
            Sfx.Play(Sfx.Rustle, 0.9f);
            blindfold.FadeTo(0f, 3.5f);
            yield return new WaitForSeconds(3.8f);

            player.LookTarget = pip.Torso;
            yield return new WaitForSeconds(2.6f);
            player.LookTarget = celine.HeadTransform;
            yield return new WaitForSeconds(0.8f);

            // The promotion, by Prescript as the Index does it: the blindfold is gone, and a blade of your own.
            yield return shell.PlayLines(new[]
            {
                new DialogueLine("Celine", "A Prescript came for you tonight. It names you Proxy.", 3.4f),
            });
            Sfx.Play(Sfx.Draw, 0.8f);
            arms.BladeOut = true;
            arms.BladeRaise = 0.55f;

            // Grace changes only the Proxy's comment and how long the cloak gets.
            arms.SetTrimLength(grace);
            string comment = grace >= 5 ? "The Index has seen you. Your cloak will reach the ground."
                : grace >= 3 ? "You will do. The cloak is longer now."
                : "Adequate. The cloak is longer now.";
            yield return shell.PlayLines(new[]
            {
                new DialogueLine("Celine", "Your sword. It has a name now. Learn it.", 3.2f),
                new DialogueLine("Celine", comment, 3.6f),
            });

            // A new slip slides into the pouch. Cut before it can be read.
            slip.ShowUnread(1);
            yield return new WaitForSeconds(1.0f);
            fx.SetBlack(1f, 0.01f);
            Sfx.Play(Sfx.Stamp, 0.6f);
            yield return new WaitForSeconds(1.6f);
            run.EndRun("GRACE", "");
        }

        // ------------------------------------------------------------------ B: Severed

        public IEnumerator Severed(Cause cause)
        {
            slip.TearEnabled = false;
            player.ResetConstraints();
            thread.Clear();
            Vector3 startPos = player.transform.position;
            float startYaw = player.Yaw;
            bool nearby = Vector3.Distance(celine.transform.position, startPos) <= nearbyStart;
            Vector3 celineStart = celine.transform.position;

            // The pager clicks. She reads it with no expression, and draws.
            Sfx.Play(Sfx.Pager, 0.9f);
            if (cause == Cause.Refused) arms.BladeOut = false; // the blade is dropped with the torn slip
            var lines = new List<DialogueLine>();
            if (cause == Cause.Hunted)
                lines.Add(new DialogueLine("", "[Celine's pager: \"The one who failed thrice.\"]", 3.2f));
            else if (cause == Cause.TornAtPunish)
                lines.Add(new DialogueLine("", "[Celine's pager clicks. She reads it, and looks at you.]", 3f));
            else
                lines.Add(new DialogueLine("", "[Celine's pager clicks. She reads it with no expression.]", 3f));
            // The moment must be unmistakable: you are held, turned to face her, and she tells you.
            player.MoveLocked = true;
            if (!nearby)
            {
                // She comes round the corner behind you.
                Vector3 back = startPos - player.transform.forward * 9f;
                celine.Show();
                celine.Place(back, Quaternion.LookRotation(Flat(startPos - back)).eulerAngles.y);
            }
            celine.StopMoving();
            celine.Face(player.transform);
            var celineHead = celine.transform.Find("Torso/LookPoint") ?? celine.transform;
            player.LookTarget = celineHead;
            shell.Say(lines.ToArray());
            StartDrone(true);
            yield return new WaitForSeconds(1.6f);
            Sfx.Play(Sfx.Draw, 1f);
            if (celineSword) celineSword.gameObject.SetActive(true);
            SheathedOnCeline(false); // the blade in her hand is the one from her hip
            celine.Mood(FaceMood.Stern);
            fx.Hit(0.5f);
            yield return new WaitForSeconds(0.6f);
            shell.Say(new[] { new DialogueLine("Celine", "Run.", 1.6f) });
            yield return new WaitForSeconds(1.1f);
            player.LookTarget = null;
            player.MoveLocked = false;
            shell.Announce("RUN", 2.4f);
            fx.Dread = 1f;
            if (heartbeat)
            {
                heartbeat.clip = Sfx.Heartbeat;
                heartbeat.Play();
            }

            Chasing = true;
            Catches = 0;
            yield return Chase(startPos, startYaw, true, celine.transform.position);
            fx.Dread = 0f;
            if (heartbeat) heartbeat.Stop();
            StartDrone(false);
            if (Catches > 0) run.EndRun("CAUGHT", "");
            else run.EndRun("SEVERED", "");
        }

        void StartDrone(bool on)
        {
            if (!drone) return;
            if (on)
            {
                if (!drone.clip) drone.clip = Sfx.Drone;
                drone.loop = true;
                drone.Play();
            }
            else drone.Stop();
        }

        /// <summary>The chase. Returns at the edge (Chasing false) or once caught (Catches 1): one catch is final.</summary>
        IEnumerator Chase(Vector3 startPos, float startYaw, bool nearby, Vector3 celineStart)
        {
            var route = Route(startPos);
            int k = 0;
            routeMark.position = route[0];
            thread.SetTarget(routeMark);
            crumbs.Clear();
            crumbs.Enqueue(startPos);
            Vector3 lastCrumb = startPos;
            celine.StopMoving();
            celine.Face(null);

            float t = 0f, step = 0f;
            bool hunting = false;
            while (true)
            {
                float dt = Time.deltaTime;
                t += dt;
                Vector3 p = player.transform.position;

                // The thread points straight at the next turn of the route, then the one after.
                while (k < route.Count - 1 && Flat(route[k] - p).magnitude < 4f) k++;
                routeMark.position = route[k];
                if (Flat(route[route.Count - 1] - p).magnitude < reachEdgeRadius) break;

                if (Flat(p - lastCrumb).magnitude > 1.2f)
                {
                    crumbs.Enqueue(p);
                    lastCrumb = p;
                }

                if (!hunting && t >= headStart) hunting = true;
                float dist = Vector3.Distance(celine.transform.position, p);
                if (heartbeat)
                {
                    // 70 bpm far away, up to 150 bpm at arm's length.
                    float near = Mathf.InverseLerp(20f, 2f, dist);
                    fx.DreadRate = Mathf.Lerp(1.15f, 2.5f, near);
                    heartbeat.pitch = 1f;
                    if (!heartbeat.isPlaying || heartbeat.time > 60f / Mathf.Lerp(70f, 150f, near))
                    {
                        heartbeat.Stop();
                        heartbeat.volume = Mathf.Lerp(0.35f, 0.9f, near);
                        heartbeat.Play();
                    }
                }
                if (hunting)
                {
                    float speed = dist > catchUpBeyond ? celineCatchUpSpeed : celineSpeed;
                    Vector3 goal = crumbs.Count > 0 ? crumbs.Peek() : p;
                    if (dist < 4f) goal = p;
                    Vector3 to = Flat(goal - celine.transform.position);
                    if (to.magnitude < 0.5f && crumbs.Count > 0) crumbs.Dequeue();
                    else
                    {
                        celine.transform.position += to.normalized * Mathf.Min(to.magnitude, speed * dt);
                        celine.transform.rotation = Quaternion.RotateTowards(celine.transform.rotation, Quaternion.LookRotation(to), 540f * dt);
                    }
                    step += dt;
                    if (step > 0.34f && celineSteps)
                    {
                        step = 0f;
                        celineSteps.pitch = Random.Range(0.92f, 1.08f);
                        celineSteps.PlayOneShot(Sfx.Footstep, 0.9f);
                    }
                    if (dist < catchRadius)
                    {
                        Catches = 1;
                        Chasing = false;
                        thread.Clear();
                        yield return Caught();
                        yield break;
                    }
                }
                yield return null;
            }

            // The edge: the thread goes dark, a slip blows past in the rain.
            Chasing = false;
            thread.Clear();
            celine.StopMoving();
            if (blowingSlip) StartCoroutine(BlowPast());
            yield return new WaitForSeconds(3.2f);
            fx.SetBlack(1f, 1.6f);
            yield return new WaitForSeconds(1.8f);
        }

        /// <summary>Treatment F: one hard jolt, white gauze, then black. The night ends there.</summary>
        IEnumerator Caught()
        {
            player.MoveLocked = true;
            celine.StopMoving();
            fx.Hit(1.5f);
            player.Kick(new Vector3(-16f, 10f, 22f));
            fx.SetGauze(1f, 0.15f);
            yield return new WaitForSeconds(0.7f);
            fx.SetBlack(1f, 0.4f);
            yield return new WaitForSeconds(2.2f);
        }

        IEnumerator BlowPast()
        {
            var cam = Camera.main.transform;
            blowingSlip.gameObject.SetActive(true);
            Vector3 a = cam.position + cam.forward * 2.2f - cam.right * 2.4f + Vector3.up * 0.6f;
            Vector3 b = cam.position + cam.forward * 1.6f + cam.right * 2.6f - Vector3.up * 0.4f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.7f)
            {
                blowingSlip.position = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI * 3f) * 0.25f;
                blowingSlip.rotation = Quaternion.Euler(t * 540f, t * 260f, t * 380f);
                yield return null;
            }
            Sfx.Play(Sfx.Rustle, 0.5f);
            blowingSlip.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ route

        /// <summary>Street nodes from the nearest reachable one to the edge (Dijkstra over a dozen nodes).</summary>
        public List<Vector3> Route(Vector3 from)
        {
            int n = routeNodes.Length;
            int start = 0;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = Flat(routeNodes[i] - from).magnitude;
                bool clear = !Physics.Linecast(from + Vector3.up * 1.2f, routeNodes[i] + Vector3.up * 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!clear) d += 1000f;
                if (d < best)
                {
                    best = d;
                    start = i;
                }
            }
            var dist = new float[n];
            var prev = new int[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++)
            {
                dist[i] = float.MaxValue;
                prev[i] = -1;
            }
            dist[start] = 0f;
            for (int iter = 0; iter < n; iter++)
            {
                int u = -1;
                for (int i = 0; i < n; i++)
                    if (!done[i] && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0 || dist[u] == float.MaxValue) break;
                done[u] = true;
                foreach (var link in routeLinks)
                {
                    int v = link.x == u ? link.y : link.y == u ? link.x : -1;
                    if (v < 0) continue;
                    float alt = dist[u] + Vector3.Distance(routeNodes[u], routeNodes[v]);
                    if (alt < dist[v])
                    {
                        dist[v] = alt;
                        prev[v] = u;
                    }
                }
            }
            var path = new List<Vector3>();
            for (int v = edgeNode; v >= 0; v = prev[v]) path.Insert(0, routeNodes[v]);
            if (path.Count == 0) path.Add(routeNodes[edgeNode]);
            return path;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void SheathedOnCeline(bool shown)
        {
            if (!celine) return;
            foreach (var t in celine.GetComponentsInChildren<Transform>(true))
                if (t.name == "SheathedSword") t.gameObject.SetActive(shown);
        }
    }
}
