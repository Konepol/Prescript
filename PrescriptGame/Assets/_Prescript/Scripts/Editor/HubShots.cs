using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prescript.EditorTools
{
    /// <summary>Still renders of the hub's areas from the Editor, for checking art passes without playing.</summary>
    public static class HubShots
    {
        const string ShotDir = "Temp/HubShots";

        static readonly (string name, Vector3 eye, Vector3 at)[] Views =
        {
            ("alley", new Vector3(25f, 1.7f, -12f), new Vector3(25f, 2.5f, 2f)),
            ("intersection", new Vector3(48f, 1.7f, 6.5f), new Vector3(58f, 2.5f, 12f)),
            ("bakery", new Vector3(10f, 1.7f, 36f), new Vector3(-2f, 3f, 44f)),
            ("bakery_front", new Vector3(15f, 2.2f, 40f), new Vector3(0f, 4f, 40f)),
            ("bakery_inside", new Vector3(3.2f, 1.7f, 35.6f), new Vector3(-3.5f, 1.3f, 43f)),
            ("bakery_behind", new Vector3(-1.6f, 1.7f, 44f), new Vector3(-2.4f, 1.1f, 34.6f)),
            ("bread_street", new Vector3(10f, 1.7f, 12f), new Vector3(10f, 3f, 40f)),
            ("scrapyard", new Vector3(30f, 2f, 74f), new Vector3(40f, 3f, 90f)),
            ("thumb_street", new Vector3(110f, 1.7f, 14f), new Vector3(110f, 3f, 40f)),
            ("overview", new Vector3(40f, 30f, -10f), new Vector3(60f, 0f, 40f)),
            ("familia", new Vector3(26.6f, 1.7f, -9.6f), new Vector3(24.4f, 1.1f, -5f)),
            ("celine", new Vector3(25.2f, 1.75f, -7.2f), new Vector3(26.9f, 1.5f, -5.2f)),
            ("hwan", new Vector3(0.6f, 1.75f, 40.2f), new Vector3(-1.6f, 1.45f, 40.3f)),
            ("dog", new Vector3(37.3f, 0.95f, 84.2f), new Vector3(36f, 0.4f, 83f)),
            ("soldier", new Vector3(108.4f, 1.75f, 55.3f), new Vector3(106.6f, 1.6f, 55f)),
            ("south_street", new Vector3(30f, 1.7f, 10f), new Vector3(90f, 3f, 10f)),
            ("north_street", new Vector3(14f, 1.7f, 70f), new Vector3(80f, 3f, 70f)),
            ("middle_street", new Vector3(60f, 1.7f, 18f), new Vector3(60f, 3f, 70f)),
        };

        public static string Shots(string only = null, string phase = null) =>
            Render(System.Array.FindAll(Views, v => only == null || only.Contains(v.name)), phase, 60f);

        /// <summary>One still from anywhere, narrow by default for a close look at a surface.</summary>
        public static string Close(string name, Vector3 eye, Vector3 at, string phase = null, float fov = 30f) =>
            Render(new[] { (name, eye, at) }, phase, fov);

        static string Render((string name, Vector3 eye, Vector3 at)[] views, string phase, float fov)
        {
            EditorSceneManager.OpenScene("Assets/_Prescript/Scenes/Hub.unity", OpenSceneMode.Single);
            string suffix = "";
            if (phase != null && System.Enum.TryParse<DayPhase>(phase, out var ph))
            {
                Object.FindAnyObjectByType<TimeOfDay>().Preview(ph);
                suffix = "_" + phase.ToLowerInvariant();
            }
            Directory.CreateDirectory(ShotDir);
            var go = new GameObject("ShotCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;
            var main = Camera.main;
            if (main)
            {
                cam.clearFlags = main.clearFlags;
                cam.backgroundColor = main.backgroundColor;
                var src = main.GetComponent<UniversalAdditionalCameraData>();
                var dst = cam.GetUniversalAdditionalCameraData();
                if (src) { dst.renderPostProcessing = src.renderPostProcessing; dst.antialiasing = src.antialiasing; }
                main.enabled = false;
            }
            int n = 0;
            for (int pass = 0; pass < 2; pass++) // the first render after opening comes out blank
                foreach (var v in views)
                {
                    go.transform.position = v.eye;
                    go.transform.LookAt(v.at);
                    cam.Render();
                    if (pass == 0) break;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{ShotDir}/{v.name}{suffix}.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    n++;
                }
            Object.DestroyImmediate(go);
            rt.Release();
            if (main) main.enabled = true;
            return $"{n} shots in {ShotDir}";
        }
    }
}
