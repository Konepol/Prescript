using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Puts the Maya sword arms (FPArms.fbx) under the player's camera and hands them to <see cref="ViewArms"/>.
    /// The hub builder calls <see cref="Install"/>; <see cref="InstallInHub"/> adds them to the saved hub without
    /// rebuilding it.
    /// </summary>
    public static class SwordArmsInstaller
    {
        const string Fbx = "Assets/_Prescript/Models/Characters/FPArms.fbx";
        const string Paint = "Assets/_Prescript/Models/Characters/FPArms_Paint.png";

        public static BladeArms Install(Transform cam, ViewArms arms)
        {
            var old = cam.Find("SwordArms");
            if (old) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("SwordArms").transform;
            holder.SetParent(cam, false);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx), holder);
            rig.name = "FPArms";
            var mat = LowPoly.PaintedTexture("M_FPArmsPaint", Paint);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, _ => mat);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                // Only the arms and the blade belong to the sword; the loaf, slip and extra fabric stay hidden.
                string n = r.gameObject.name;
                if (n.StartsWith("Loaf") || n.StartsWith("Slip") || n.StartsWith("Fabric")) r.gameObject.SetActive(false);
            }
            var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var blade = holder.gameObject.AddComponent<BladeArms>();
            var so = new SerializedObject(blade);
            so.FindProperty("rig").objectReferenceValue = rig;
            so.FindProperty("view").objectReferenceValue = Deep(rig.transform, "View");
            so.FindProperty("draw").objectReferenceValue = clips["Draw"];
            so.FindProperty("raisedHold").objectReferenceValue = clips["RaisedHold"];
            so.FindProperty("strike").objectReferenceValue = clips["Strike"];
            so.FindProperty("sheathe").objectReferenceValue = clips["Sheathe"];
            so.ApplyModifiedPropertiesWithoutUndo();
            if (arms)
            {
                var a = new SerializedObject(arms);
                a.FindProperty("sword").objectReferenceValue = blade;
                a.ApplyModifiedPropertiesWithoutUndo();
            }
            return blade;
        }

        /// <summary>
        /// A "SwordGrip" mark in a character's right fist: where their longsword sits when they draw it two-handed
        /// (<see cref="Actor.WindUp"/>). Placed with the body standing at rest, the blade pointing ahead, edge down.
        /// </summary>
        public static Transform AddGrip(Transform person)
        {
            Transform hand = null;
            foreach (var t in person.GetComponentsInChildren<Transform>(true))
                if (t.name == "Hand" && t.parent && t.parent.parent && t.parent.parent.name == "ArmR") hand = t;
            if (!hand) return null;
            var old = hand.Find("SwordGrip");
            if (old) Object.DestroyImmediate(old.gameObject);
            var grip = new GameObject("SwordGrip").transform;
            grip.SetParent(hand, false);
            // Worked out in the rest pose, whatever pose the body is in now: a Maya bone at rest is turned as the body
            // is, so in the hand's own frame forward is +Z, up +Y and right +X. The guard sits just ahead of the fist
            // and the blade points ahead, edge down.
            float h = person.name.StartsWith("Pip") ? 0.97f : 1.06f;
            Vector3 s = hand.lossyScale, root = person.lossyScale;
            grip.localPosition = new Vector3(0f, -0.075f * h * root.y / s.y, 0.07f * h * root.z / s.z);
            grip.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.back);
            grip.localScale = new Vector3(root.x / s.x, root.y / s.y, root.z / s.z);
            return grip;
        }

        public static string InstallInHub()
        {
            AnimClips.Prepare("Celine");
            AnimClips.Prepare("Pip");
            var scene = EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            var arms = Object.FindAnyObjectByType<ViewArms>(FindObjectsInactive.Include);
            if (!arms) return "no ViewArms";
            Install(arms.transform.parent, arms);
            foreach (var who in new[] { "Familia/Celine", "Familia/Pip" })
            {
                var person = GameObject.Find(who);
                if (!person) continue;
                AddGrip(person.transform);
                AnimClips.AddClips(person, person.name, "WindUp", "WindUpHold");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "installed under " + arms.transform.parent.name;
        }

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = Deep(c, name);
                if (f) return f;
            }
            return null;
        }
    }
}
