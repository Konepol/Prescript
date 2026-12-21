using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Turns a character's keyed Maya timeline (Models/Characters/Anim/&lt;Name&gt;_Anim.fbx, cut by &lt;Name&gt;_Anim.json)
    /// into clips in Animations/&lt;Name&gt;_&lt;Clip&gt;.anim. Only the bones' turns are kept, plus the torso's and the
    /// head's positions (the body's height, and the head nodding about the neck), so a clip never moves a bone off the
    /// place the model puts it.
    /// </summary>
    public static class AnimClips
    {
        const string AnimDir = "Assets/_Prescript/Models/Characters/Anim";
        const string ClipDir = "Assets/_Prescript/Animations";

        /// <summary>Characters whose cloak is cloth (<see cref="CloakSway"/>): their clips don't key the cape bones.</summary>
        static readonly HashSet<string> ClothCloaks = new HashSet<string> { "Pip", "Proselyte", "Celine" };

        [System.Serializable] class Clip { public string name; public int start, frames; public bool loop; public float speed; }
        [System.Serializable] class Spec { public int fps; public float walkSpeed, runSpeed; public Clip[] clips; }

        class Imported { public System.DateTime stamp; public int version; public Spec spec; public Dictionary<string, AnimationClip> clips; }
        const int Version = 2;          // bump when the copying rules change, so cached clips are written again
        static readonly Dictionary<string, Imported> cache = new Dictionary<string, Imported>();

        /// <summary>Imports the timeline and writes the clips; returns them by name. Cached until the Maya export changes.</summary>
        static Imported Import(string who)
        {
            string fbx = $"{AnimDir}/{who}_Anim.fbx";
            string jsonPath = $"{AnimDir}/{who}_Anim.json";
            var stamp = File.GetLastWriteTimeUtc(fbx);
            if (cache.TryGetValue(who, out var hit) && hit.stamp == stamp && hit.clips.Count > 0 && hit.version == Version)
            {
                bool alive = true;
                foreach (var c in hit.clips.Values) alive &= c;
                if (alive) return hit;
            }
            var spec = JsonUtility.FromJson<Spec>(File.ReadAllText(jsonPath));
            AssetDatabase.ImportAsset(fbx);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            string take = importer.defaultClipAnimations[0].takeName;
            var list = new List<ModelImporterClipAnimation>();
            foreach (var c in spec.clips)
                list.Add(new ModelImporterClipAnimation { name = c.name, takeName = take, firstFrame = c.start, lastFrame = c.start + c.frames, loopTime = c.loop });
            importer.clipAnimations = list.ToArray();
            importer.SaveAndReimport();

            Directory.CreateDirectory(ClipDir);
            var loops = new Dictionary<string, bool>();
            foreach (var c in spec.clips) loops[c.name] = c.loop;
            var result = new Dictionary<string, AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is not AnimationClip src || src.name.StartsWith("__preview__") || !loops.ContainsKey(src.name)) continue;
                var clip = new AnimationClip { name = $"{who}_{src.name}", frameRate = src.frameRate };
                foreach (var b in AnimationUtility.GetCurveBindings(src))
                {
                    bool turn = b.propertyName.StartsWith("m_LocalRotation");
                    bool move = b.propertyName.StartsWith("m_LocalPosition") && (b.path == "Torso" || b.path == "Torso/Head");
                    bool cape = ClothCloaks.Contains(who) && b.path.Contains("/Cape_");
                    if ((turn || move) && !cape) AnimationUtility.SetEditorCurve(clip, b, AnimationUtility.GetEditorCurve(src, b));
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loops[src.name];
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                clip.EnsureQuaternionContinuity();
                string path = $"{ClipDir}/{clip.name}.anim";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(clip, path);
                result[src.name] = clip;
            }
            AssetDatabase.SaveAssets();
            var imported = new Imported { stamp = stamp, version = Version, spec = spec, clips = result };
            cache[who] = imported;
            return imported;
        }

        /// <summary>
        /// Adds the named clips (newly keyed in Maya) to a character that already moves by its clips, leaving the rest
        /// of its setup alone. Returns how many were added. Import the clips before opening a scene that uses them
        /// (<see cref="Prepare"/>): writing them again drops the open scene's references.
        /// </summary>
        /// <summary>Writes the character's clips from its Maya export, if it changed.</summary>
        public static void Prepare(string who) => Import(who);

        public static int AddClips(GameObject root, string who, params string[] names)
        {
            var motion = root.GetComponent<ClipMotion>();
            if (!motion) return 0;
            var imported = Import(who);
            // Importing writes every clip of the character again: point the player at the fresh ones.
            motion.idle = imported.clips["Idle"];
            motion.walk = imported.clips["Walk"];
            motion.run = imported.clips["Run"];
            var list = new List<ClipMotion.Named>();
            foreach (var c in motion.clips)
                if (c != null && imported.clips.TryGetValue(c.name, out var fresh)) list.Add(new ClipMotion.Named { name = c.name, clip = fresh, loop = c.loop });
            int added = 0;
            foreach (var n in names)
            {
                if (!imported.clips.TryGetValue(n, out var clip)) continue;
                list.RemoveAll(c => c != null && c.name == n);
                bool loop = false;
                foreach (var c in imported.spec.clips) if (c.name == n) loop = c.loop;
                list.Add(new ClipMotion.Named { name = n, clip = clip, loop = loop });
                added++;
            }
            motion.clips = list.ToArray();
            EditorUtility.SetDirty(motion);
            return added;
        }

        /// <summary>
        /// Moves a character by its keyed clips instead of the code walk and the cloak and hair springs: removes the
        /// springs, adds an Animator and the clip player with every clip the character has.
        /// </summary>
        public static ClipMotion Apply(GameObject root, string who)
        {
            var imported = Import(who);
            foreach (var c in root.GetComponentsInChildren<CloakSway>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<SpringChain>(true)) Object.DestroyImmediate(c.gameObject);
            var animator = root.GetComponent<Animator>();
            if (!animator) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            var motion = root.GetComponent<ClipMotion>();
            if (!motion) motion = root.AddComponent<ClipMotion>();
            var clips = imported.clips;
            motion.idle = clips["Idle"];
            motion.walk = clips["Walk"];
            motion.run = clips["Run"];
            motion.walkSpeed = imported.spec.walkSpeed;
            motion.runSpeed = imported.spec.runSpeed;
            var named = new List<ClipMotion.Named>();
            foreach (var c in imported.spec.clips)
                if (c.name != "Idle" && c.name != "Walk" && c.name != "Run" && clips.TryGetValue(c.name, out var clip))
                    named.Add(new ClipMotion.Named { name = c.name, clip = clip, loop = c.loop });
            motion.clips = named.ToArray();
            return motion;
        }
    }
}
