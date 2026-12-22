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

        /// <summary>The bug fixes of 22 Dec, on the hub as it stands.</summary>
        public static string Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            var sb = new System.Text.StringBuilder();
            int carried = 0;
            foreach (var w in Object.FindObjectsByType<Walker>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { CarryInHand(w.transform); carried++; }
            sb.Append($"walkers {carried}; ");
            int gone = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && (t.name == "SteamVent" || ((t.name == "Backplate" || t.name == "Backplate_Border") && t.parent && t.parent.name == "TrafficLight")))
                { Object.DestroyImmediate(t.gameObject); gone++; }
            sb.Append($"removed {gone}; ");
            foreach (var pc in Object.FindObjectsByType<PipCompanion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { pc.followOffset = new Vector3(-1.8f, 0f, -2.0f); EditorUtility.SetDirty(pc); sb.Append("pip offset; "); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return sb.ToString();
        }
    }
}
