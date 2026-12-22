using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Fixes applied to the hub scene in place, without rebuilding it, and the helpers the builder shares with them.
    /// </summary>
    public static class HubPatches
    {
        static readonly string[] Carried = { "ShoppingBag", "Crate", "Parcel" };

        /// <summary>
        /// Moves what a walking local carries into their right hand, hanging at their side: there is no carrying clip,
        /// so a bag, a parcel or a small crate held by the hand reads, where one stuck to the chest floats at the face.
        /// </summary>
        public static void CarryInHand(Transform person)
        {
            Transform hand = null;
            foreach (var t in person.GetComponentsInChildren<Transform>(true))
                if (t.name == "Hand" && t.parent && t.parent.parent && t.parent.parent.name == "ArmR") hand = t;
            if (!hand) return;
            foreach (var t in person.GetComponentsInChildren<Transform>(true))
            {
                int k = System.Array.IndexOf(Carried, t.name);
                if (k < 0) continue;
                // World sizes, hung below the fist (a Maya bone at rest is turned as the body is).
                Vector3 size = k switch { 0 => new Vector3(0.2f, 0.32f, 0.12f), 1 => new Vector3(0.34f, 0.24f, 0.26f), _ => new Vector3(0.3f, 0.2f, 0.22f) };
                float drop = size.y * 0.5f + 0.06f;
                t.SetParent(hand, false);
                Vector3 s = hand.lossyScale;
                t.localRotation = Quaternion.identity;
                t.localScale = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
                t.localPosition = new Vector3(0.04f / s.x, -drop / s.y, 0f);
            }
        }

        /// <summary>
        /// A building's mesh for walking into: every triangle that starts above head height is left out, so awnings,
        /// valances, signs and their arms hang over the player instead of catching their head. Walls still reach the
        /// ground, so nothing that matters goes. Saved next to path as an asset.
        /// </summary>
        public static Mesh WalkCollision(Mesh source, string path, float above = 1.5f)
        {
            var v = source.vertices;
            var keep = new System.Collections.Generic.List<int>();
            for (int sm = 0; sm < source.subMeshCount; sm++)
            {
                var t = source.GetTriangles(sm);
                for (int i = 0; i < t.Length; i += 3)
                    if (Mathf.Min(v[t[i]].y, Mathf.Min(v[t[i + 1]].y, v[t[i + 2]].y)) <= above)
                    { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = !mesh;
            if (fresh) mesh = new Mesh();
            mesh.Clear();
            mesh.name = source.name + "_Walk";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.triangles = keep.ToArray();
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        /// <summary>The bakery's collider without its awning, valance and arms, in the hub as it stands.</summary>
        public static string BakeryWalk()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            var mc = GameObject.Find("Area_HwansBakery").transform.Find("Bakery").GetComponent<MeshCollider>();
            var src = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Prescript/Models/Buildings/Bakery.fbx");
            if (!src) foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/_Prescript/Models/Buildings/Bakery.fbx")) if (o is Mesh m) src = m;
            int before = src.triangles.Length / 3;
            Undo.RecordObject(mc, "Bakery walk");
            mc.sharedMesh = WalkCollision(src, "Assets/_Prescript/Models/Buildings/Bakery_Walk.asset");
            EditorUtility.SetDirty(mc);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"bakery collider {before} -> {mc.sharedMesh.triangles.Length / 3} triangles";
        }

        /// <summary>
        /// Gives the bakery street's locals the builder's door-to-door rounds, in the hub as it stands, and lists any
        /// stretch of a route that runs into something solid (the last step of each, onto a doorstep, aside).
        /// </summary>
        public static string DoorRoutes()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var sb = new System.Text.StringBuilder();
            var walkers = Object.FindObjectsByType<Walker>(FindObjectsInactive.Include);
            foreach (var sp in PrescriptHubBuilder.BreadStreetSpecs())
            {
                var w = System.Array.Find(walkers, x => x.name == sp.name);
                if (!w) { sb.Append($"{sp.name} missing; "); continue; }
                Undo.RecordObject(w, "Door routes");
                Undo.RecordObject(w.transform, "Door routes");
                w.errands = sp.errands;
                w.startDelay = sp.delay;
                var p = sp.errands[0].points;
                w.transform.position = p[0];
                w.transform.rotation = Quaternion.LookRotation(p[1] - p[0]);
                EditorUtility.SetDirty(w);
                int blocked = 0;
                foreach (var e in sp.errands)
                    for (int i = 2; i < e.points.Length - 1; i++)
                        foreach (float h in new[] { 0.5f, 1.4f })
                        {
                            Vector3 a = e.points[i - 1] + Vector3.up * h, b = e.points[i] + Vector3.up * h;
                            foreach (var hit in Physics.SphereCastAll(a, 0.25f, (b - a).normalized, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
                            {
                                if (hit.collider.GetComponentInParent<Walker>() || hit.collider.GetComponentInParent<FirstPersonController>()) continue;
                                sb.Append($"{sp.name}: {e.points[i - 1].x:F1},{e.points[i - 1].z:F1} -> {e.points[i].x:F1},{e.points[i].z:F1} at {h} hits {hit.collider.name} ({hit.point.x:F1},{hit.point.z:F1}); ");
                                blocked++;
                            }
                        }
                sb.Append($"{sp.name} ok ({blocked} blocked); ");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return sb.ToString();
        }

        /// <summary>
        /// The crossing's locals in the hub as it stands: their ways from their doors, the passerby kept until their slip is
        /// taken, and P1's ending sending them home. Lists any stretch of a way that runs into something solid.
        /// </summary>
        public static string CrossingDoors()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var sb = new System.Text.StringBuilder();
            var group = Object.FindAnyObjectByType<BystanderGroup>(FindObjectsInactive.Include);
            for (int i = 0; i < group.members.Length; i++)
            {
                var b = group.members[i];
                var way = PrescriptHubBuilder.CrossingWays[i];
                Undo.RecordObject(b, "Crossing doors");
                b.wayOut = way;
                var slip = b.GetComponentInChildren<SlipPickup>(true);
                if (slip) b.keepUntilTaken = slip;
                EditorUtility.SetDirty(b);
                int blocked = 0;
                for (int k = 2; k < way.Length; k++)
                    foreach (float h in new[] { 0.5f, 1.4f })
                    {
                        Vector3 a = way[k - 1] + Vector3.up * h, c = way[k] + Vector3.up * h;
                        foreach (var hit in Physics.SphereCastAll(a, 0.25f, (c - a).normalized, (c - a).magnitude, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.GetComponentInParent<Bystander>() || hit.collider.GetComponentInParent<FirstPersonController>()) continue;
                            sb.Append($"{b.name}: segment {k} at {h} hits {hit.collider.name}; ");
                            blocked++;
                        }
                    }
                sb.Append($"{b.name} {(slip ? "keeps slip " : "")}({blocked} blocked); ");
            }
            var step = GameObject.Find("P1_Wave");
            foreach (var mb in step.GetComponents<MonoBehaviour>())
            {
                var type = mb.GetType();
                var ok = type.GetField("onSuccess")?.GetValue(mb) as UnityEngine.Events.UnityEvent;
                var bad = type.GetField("onFail")?.GetValue(mb) as UnityEngine.Events.UnityEvent;
                if (ok == null || bad == null) continue;
                bool Has(UnityEngine.Events.UnityEvent e, string m)
                {
                    for (int k = 0; k < e.GetPersistentEventCount(); k++) if (e.GetPersistentMethodName(k) == m) return true;
                    return false;
                }
                Undo.RecordObject(mb, "Crossing doors");
                if (!Has(ok, nameof(BystanderGroup.GoHomeSoon)))
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(ok, new UnityEngine.Events.UnityAction(group.GoHomeSoon));
                if (!Has(bad, nameof(BystanderGroup.GoHomeAfterStaring)))
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(bad, new UnityEngine.Events.UnityAction(group.GoHomeAfterStaring));
                EditorUtility.SetDirty(mb);
                sb.Append($"P1 hooked ({ok.GetPersistentEventCount()}/{bad.GetPersistentEventCount()}); ");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return sb.ToString();
        }

        /// <summary>Thumb street's Prescripts lose Celine's reading, in the hub as it stands.</summary>
        public static string NoReadingOnThumbStreet()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            var sb = new System.Text.StringBuilder();
            foreach (var step in Object.FindObjectsByType<PrescriptStep>(FindObjectsInactive.Include))
            {
                if (!step.name.StartsWith("P4")) continue;
                Undo.RecordObject(step, "No reading on Thumb street");
                sb.Append($"{step.name} {step.interpretLines.Length} -> 0; ");
                step.interpretLines = System.Array.Empty<DialogueLine>();
                EditorUtility.SetDirty(step);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return sb.ToString();
        }

        /// <summary>The bug fixes of 22 Dec, on the hub as it stands.</summary>
        public static string Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            var sb = new System.Text.StringBuilder();
            int carried = 0;
            foreach (var w in Object.FindObjectsByType<Walker>(FindObjectsInactive.Include)) { CarryInHand(w.transform); carried++; }
            sb.Append($"walkers {carried}; ");
            int gone = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t && (t.name == "SteamVent" || ((t.name == "Backplate" || t.name == "Backplate_Border") && t.parent && t.parent.name == "TrafficLight")))
                { Object.DestroyImmediate(t.gameObject); gone++; }
            sb.Append($"removed {gone}; ");
            foreach (var pc in Object.FindObjectsByType<PipCompanion>(FindObjectsInactive.Include))
            { pc.followOffset = new Vector3(-1.8f, 0f, -2.0f); EditorUtility.SetDirty(pc); sb.Append("pip offset; "); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return sb.ToString();
        }
    }
}
