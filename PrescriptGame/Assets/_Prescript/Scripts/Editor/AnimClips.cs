using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Turns a character's keyed Maya timeline (Models/Characters/Anim/&lt;Name&gt;_Anim.fbx, cut by &lt;Name&gt;_Anim.json)
    /// into looping clips in Animations/&lt;Name&gt;_&lt;Clip&gt;.anim. Only the bones' turns are kept, plus the torso's
    /// position, so a clip never moves a bone off the place the model puts it.
    /// </summary>
    public static class AnimClips
    {
        const string AnimDir = "Assets/_Prescript/Models/Characters/Anim";
        const string ClipDir = "Assets/_Prescript/Animations";

        [System.Serializable] class Clip { public int start, frames; public float speed; }
        [System.Serializable] class Spec { public int fps; }

        /// <summary>Imports the timeline and writes the clips; returns them by name (Idle, Walk, Run).</summary>
        public static Dictionary<string, AnimationClip> Import(string who)
        {
            string fbx = $"{AnimDir}/{who}_Anim.fbx";
            string json = File.ReadAllText($"{AnimDir}/{who}_Anim.json");
            var clips = ParseClips(json);
            AssetDatabase.ImportAsset(fbx);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            var list = new List<ModelImporterClipAnimation>();
            foreach (var (name, c) in clips)
                list.Add(new ModelImporterClipAnimation { name = name, takeName = importer.defaultClipAnimations[0].takeName, firstFrame = c.start, lastFrame = c.start + c.frames, loopTime = true });
            importer.clipAnimations = list.ToArray();
            importer.SaveAndReimport();

            Directory.CreateDirectory(ClipDir);
            var result = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is not AnimationClip src || src.name.StartsWith("__preview__")) continue;
                var clip = new AnimationClip { name = $"{who}_{src.name}", frameRate = src.frameRate };
                foreach (var b in AnimationUtility.GetCurveBindings(src))
                {
                    bool turn = b.propertyName.StartsWith("m_LocalRotation");
                    bool torsoMove = b.propertyName.StartsWith("m_LocalPosition") && b.path == "Torso";
                    if (turn || torsoMove) AnimationUtility.SetEditorCurve(clip, b, AnimationUtility.GetEditorCurve(src, b));
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                clip.EnsureQuaternionContinuity();
                string path = $"{ClipDir}/{clip.name}.anim";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(clip, path);
                result[src.name] = clip;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>The Maya timeline's cut, by hand: JsonUtility can't read a dictionary.</summary>
        static List<(string, Clip)> ParseClips(string json)
        {
            var list = new List<(string, Clip)>();
            foreach (var name in new[] { "Idle", "Walk", "Run" })
            {
                int at = json.IndexOf($"\"{name}\"");
                if (at < 0) continue;
                int open = json.IndexOf('{', at), close = json.IndexOf('}', open);
                list.Add((name, JsonUtility.FromJson<Clip>(json.Substring(open, close - open + 1))));
            }
            return list;
        }

        /// <summary>
        /// Moves a character by its keyed clips instead of the code walk and the cloak and hair springs: removes the
        /// springs, adds an Animator and the clip player.
        /// </summary>
        public static ClipLocomotion Apply(GameObject root, string who)
        {
            var clips = Import(who);
            foreach (var c in root.GetComponentsInChildren<CloakSway>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<SpringChain>(true)) Object.DestroyImmediate(c.gameObject);
            var animator = root.GetComponent<Animator>();
            if (!animator) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            var loco = root.GetComponent<ClipLocomotion>();
            if (!loco) loco = root.AddComponent<ClipLocomotion>();
            loco.idle = clips["Idle"];
            loco.walk = clips["Walk"];
            loco.run = clips["Run"];
            return loco;
        }
    }
}
