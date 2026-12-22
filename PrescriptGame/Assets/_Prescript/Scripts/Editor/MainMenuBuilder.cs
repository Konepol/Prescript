using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Builds the MainMenu scene from the hub's own title screen, so the two never drift apart in look, over a still of
    /// the Backstreets at night, and puts it first in the build.
    /// </summary>
    public static class MainMenuBuilder
    {
        const string HubPath = "Assets/_Prescript/Scenes/Hub.unity";
        const string MenuPath = "Assets/_Prescript/Scenes/MainMenu.unity";
        const string BackdropPath = "Assets/_Prescript/UI/MenuBackdrop.png";

        [MenuItem("Prescript/Build Main Menu")]
        public static string Build()
        {
            var hub = EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Single);
            var shell = Object.FindAnyObjectByType<ShellUI>(FindObjectsInactive.Include);
            var hubCanvas = shell ? shell.GetComponentInParent<Canvas>(true) : null;
            if (!hubCanvas) return "no hub canvas";
            var hubTitle = hubCanvas.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Title" && t.parent == shell.transform);
            if (!hubTitle) hubTitle = hubCanvas.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Title");
            if (!hubTitle) return "no hub title";

            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(menu);

            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.tag = "MainCamera";

            var canvasGo = Object.Instantiate(hubCanvas.gameObject);
            canvasGo.name = "MenuCanvas";
            SceneManager.MoveGameObjectToScene(canvasGo, menu);
            foreach (var mb in canvasGo.GetComponentsInChildren<MonoBehaviour>(true))
                if (!(mb is Graphic) && !(mb is CanvasScaler) && !(mb is GraphicRaycaster) && !(mb is TMP_SubMeshUI)) Object.DestroyImmediate(mb);
            var title = canvasGo.GetComponentsInChildren<Transform>(true).First(t => t.name == hubTitle.name && t.GetComponent<CanvasGroup>());
            // Keep the title only, and lift it to the canvas root.
            title.SetParent(canvasGo.transform, true);
            for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            {
                var c = canvasGo.transform.GetChild(i);
                if (c != title) Object.DestroyImmediate(c.gameObject);
            }
            var group = title.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            // The street at night behind a thinner scrim.
            var backdrop = AssetDatabase.LoadAssetAtPath<Texture2D>(BackdropPath);
            var scrim = title.Find("Scrim");
            if (backdrop)
            {
                var raw = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                raw.transform.SetParent(title, false);
                raw.transform.SetSiblingIndex(0);
                var rt = raw.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                raw.texture = backdrop;
                raw.raycastTarget = false;
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = backdrop.width / (float)backdrop.height;
                if (scrim) { var img = scrim.GetComponent<Image>(); var c = img.color; c.a = 0.55f; img.color = c; }
            }

            var options = title.Find("PressAnyKey").GetComponent<TextMeshProUGUI>();
            options.name = "Options";
            var language = title.Find("Language").GetComponent<TextMeshProUGUI>();
            var mm = new GameObject("MainMenu").AddComponent<MainMenu>();
            var so = new SerializedObject(mm);
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("options").objectReferenceValue = options;
            so.FindProperty("language").objectReferenceValue = language;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(menu, MenuPath);
            EditorSceneManager.CloseScene(hub, true);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(HubPath, true),
            };
            EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Single);
            return "menu built, backdrop " + (backdrop ? "yes" : "no");
        }
    }
}
