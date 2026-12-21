using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Prescript.EditorTools.LowPoly;

namespace Prescript.EditorTools
{
    /// <summary>
    /// One sample of each art group, in a scene of its own, for sign-off before the hub is rebuilt with them:
    /// a person (Hwan), a Backstreets building and a street lamp. The hub is not touched.
    /// </summary>
    public static class AssetSamples
    {
        const string ScenePath = "Assets/_Prescript/Scenes/AssetSamples.unity";
        const string ShotDir = "Temp/AssetSamples";

        static Transform Deep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [MenuItem("Prescript/Build Asset Samples")]
        public static string Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrescriptHubBuilder.CreateMaterials();
            var ground = Cube("Ground", null, Mat("M_Sidewalk"), new Vector3(0f, -0.05f, 0f), new Vector3(30f, 0.1f, 20f));
            Cube("Road", null, Mat("M_Asphalt"), new Vector3(0f, -0.04f, -6f), new Vector3(30f, 0.1f, 6f));
            Cube("Curb", null, Mat("M_ConcreteDark"), new Vector3(0f, 0.02f, -3f), new Vector3(30f, 0.14f, 0.25f));
            ground.gameObject.isStatic = true;

            BuildHwan(new Vector3(-1.2f, 0f, -1.4f), 200f);
            BuildProselyte(new Vector3(0.9f, 0f, -1.5f), 192f);
            BuildPip(new Vector3(2.7f, 0f, -1.6f), 186f);
            BuildPipMaya(new Vector3(10.5f, 0f, -1.5f), 180f);
            // The same Pip in motion: keyed Maya clips for the body and hair, cloth for the cloak.
            MayaPip(null, "PipMayaAnim", new Vector3(12.7f, 0f, -1.5f), 180f);
            BuildCeline(new Vector3(4.6f, 0f, -1.7f), 192f);
            MayaCeline(null, "CelineMaya", new Vector3(6.8f, 0f, -1.7f), 186f);
            BuildThumb("ThumbSoldier", new Vector3(-5.6f, 0f, -1.3f), 168f, false);
            BuildThumb("ThumbCapo", new Vector3(-7.6f, 0f, -1.5f), 176f, true);
            MayaThumb(null, "ThumbMaya", new Vector3(-9.8f, 0f, -1.4f), 172f);
            MayaLocal(null, "LocalMaya", new Vector3(-11.8f, 0f, -1.3f), 176f, Mat("M_ConcreteDark"));
            MayaHwan(null, "HwanMaya", new Vector3(15f, 0f, -1.5f), 184f);
            BuildBuilding(new Vector3(1.5f, 0f, 3.2f));
            BuildLamp(new Vector3(-3.6f, 0f, -2.5f));
            // The Maya building in both painted levels: detailed on the left, plain on the right of the code-built one.
            const string bld = "Assets/_Prescript/Models/Buildings/";
            MayaProp(null, "BuildingMaya_Detailed", bld + "Building.fbx", new Vector3(-6.5f, 0f, 3.2f), 0f, "M_BuildingPaint", bld + "Building_Paint.png");
            MayaProp(null, "BuildingMaya_Plain", bld + "Building.fbx", new Vector3(9.5f, 0f, 3.2f), 0f, "M_BuildingPaint_Npc", bld + "Building_Paint_Npc.png");
            const string prop = "Assets/_Prescript/Models/Props/";
            foreach (var (n, x, mat, png) in new[] { ("StreetLampMaya_Detailed", -13f, "M_StreetLampPaint", "StreetLamp_Paint.png"), ("StreetLampMaya_Plain", -10.5f, "M_StreetLampPaint_Npc", "StreetLamp_Paint_Npc.png") })
            {
                var lamp = MayaProp(null, n, prop + "StreetLamp.fbx", new Vector3(x, 0f, -2.5f), 0f, mat, prop + png);
                var light = new GameObject("LampLight").AddComponent<Light>();
                light.transform.SetParent(lamp.transform, false);
                light.transform.localPosition = new Vector3(0f, 4.05f, -0.95f);
                light.type = LightType.Point;
                light.color = Palette.Sodium;
                light.range = 9f;
                light.intensity = 16f;
                light.shadows = LightShadows.Soft;
                light.enabled = false;
            }

            BuildVariantStreet();
            BuildPropLine();
            BuildBakerySample();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(36f, 72f, 0f);
            var vol = new GameObject("Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Prescript/Settings/VP_Base.asset");
            Afternoon(sun);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            return "Built " + ScenePath;
        }

        /// <summary>The Backstreets building variants (Art/Maya/build_backstreet.py) in a row behind the samples, shoulder to shoulder.</summary>
        public static readonly (string name, float width)[] Variants =
        {
            ("Shophouse", 5.2f), ("Tenement", 10f), ("Workshop", 9f), ("BrickWalkup", 7f), ("Stacked", 6f), ("CornerBar", 8f),
            ("Kiosk", 4.5f), ("Bathhouse", 8f), ("Clinic", 6.5f), ("Stepped", 9f),
        };

        /// <summary>The street props (Art/Maya/build_props.py), in a line on the pavement across the road from the variants.</summary>
        public static readonly (string name, float width)[] Props =
        {
            ("Dumpster", 2.2f), ("TrashPile", 2.4f), ("Crates", 2.0f), ("Drums", 2.2f), ("VendingMachine", 1.3f), ("FoodCart", 3.0f),
            ("Bench", 2.0f), ("UtilityPole", 2.8f), ("NoticeBoard", 2.0f), ("Barricade", 3.6f), ("Planters", 2.0f), ("PhoneBooth", 1.5f),
        };

        static void BuildPropLine()
        {
            const string dir = "Assets/_Prescript/Models/Props/";
            float total = 0f;
            foreach (var v in Props) total += v.width;
            float x = -total * 0.5f;
            foreach (var (n, w) in Props)
            {
                MayaProp(null, "Prop_" + n, dir + n + ".fbx", new Vector3(x + w * 0.5f, 0f, 8.2f), 0f, $"M_{n}Paint", dir + n + "_Paint.png");
                x += w;
            }
        }

        /// <summary>The street props in daylight, in two halves and close, and at night. Temp/AssetSamples/props_*.png.</summary>
        public static string PropShots()
        {
            Build();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            Afternoon(sun);
            foreach (var go in scene.GetRootGameObjects())
                if (!go.name.StartsWith("Prop_") && !go.name.StartsWith("Variant") && go.name != "Sun" && go.name != "Volume") go.SetActive(false);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            Shot("props_left", new Vector3(-7.5f, 2.2f, 1.5f), new Vector3(-7.5f, 1.0f, 8.2f), 52f);
            Shot("props_right", new Vector3(7.5f, 2.2f, 1.5f), new Vector3(7.5f, 1.3f, 8.2f), 52f);
            foreach (var (n, w) in Props)
            {
                var c = GameObject.Find("Prop_" + n).transform.position;
                float h = n == "UtilityPole" ? 4.2f : n == "PhoneBooth" || n == "VendingMachine" || n == "FoodCart" ? 1.2f : 0.6f;
                float d = n == "UtilityPole" ? 7.5f : 2.6f + w * 0.3f;
                Shot("props_" + n, c + new Vector3(d * 0.45f, h + 0.6f, -d), c + Vector3.up * h, 45f);
            }
            sun.intensity = 0.05f;
            sun.color = Palette.Moon;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            Shot("props_night", new Vector3(3f, 2.2f, 1.5f), new Vector3(3f, 1.3f, 8.2f), 60f);
            return "Shots in " + ShotDir;
        }

        static void BuildVariantStreet()
        {
            Cube("VariantGround", null, Mat("M_Sidewalk"), new Vector3(0f, -0.05f, 18f), new Vector3(90f, 0.1f, 16f)).gameObject.isStatic = true;
            Cube("VariantRoad", null, Mat("M_Asphalt"), new Vector3(0f, -0.04f, 11.5f), new Vector3(90f, 0.1f, 3f));
            const string bld = "Assets/_Prescript/Models/Buildings/";
            float total = 0f;
            foreach (var v in Variants) total += v.width + 0.15f;
            float x = -total * 0.5f;
            int i = 0;
            foreach (var (n, w) in Variants)
            {
                float setback = i++ % 2 == 0 ? 0f : 0.6f;
                MayaProp(null, "Variant_" + n, bld + n + ".fbx", new Vector3(x + w * 0.5f, 0f, 18f + setback), 0f, $"M_{n}Paint", bld + n + "_Paint.png");
                x += w + 0.15f;
            }
        }

        /// <summary>The building variants: the whole row by day and at dusk, and each one close. Temp/AssetSamples/variant_*.png.</summary>
        public static string VariantShots()
        {
            Build();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            Afternoon(sun);
            foreach (var go in scene.GetRootGameObjects())               // only the variant street in these shots
                if (!go.name.StartsWith("Variant") && go.name != "Sun" && go.name != "Volume") go.SetActive(false);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            Shot("variant_row", new Vector3(0f, 8f, -26f), new Vector3(0f, 8f, 18f), 55f);
            Shot("variant_row_left", new Vector3(-17f, 7f, -10f), new Vector3(-17f, 7f, 18f), 55f);
            Shot("variant_row_right", new Vector3(19f, 7f, -10f), new Vector3(19f, 7f, 18f), 55f);
            Shot("variant_street", new Vector3(-38f, 1.7f, 10.5f), new Vector3(0f, 6f, 15.5f), 60f);
            Shot("variant_street_back", new Vector3(38f, 1.7f, 10.5f), new Vector3(0f, 6f, 15.5f), 60f);
            foreach (var (n, w) in Variants)
            {
                var t = GameObject.Find("Variant_" + n).transform;
                var c = t.position;
                float back = Mathf.Max(9f, w * 1.15f);
                Shot("variant_" + n, c + new Vector3(w * 0.35f, 1.7f, -back), c + new Vector3(0f, 5f, -2f), 58f);
            }
            sun.intensity = 0.05f;
            sun.color = Palette.Moon;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            Shot("variant_night", new Vector3(19f, 7f, -10f), new Vector3(19f, 7f, 18f), 55f);
            return "Shots in " + ShotDir;
        }

        // ---------------------------------------------------------------- the bakery (Art/Maya/build_bakery.py)

        static readonly Vector3 BakeryAt = new Vector3(-75f, 0f, -2f);

        /// <summary>Hwan's bakery on a street of its own, west of the samples: the house, and the pieces the story moves.</summary>
        static void BuildBakerySample()
        {
            const string bld = "Assets/_Prescript/Models/Buildings/";
            const string mat = "M_BakeryPaint", png = bld + "Bakery_Paint.png";
            Cube("BakeryStreet", null, Mat("M_Sidewalk"), BakeryAt + new Vector3(0f, -0.05f, -8f), new Vector3(30f, 0.1f, 36f)).gameObject.isStatic = true;
            Cube("BakeryRoad", null, Mat("M_Asphalt"), BakeryAt + new Vector3(0f, -0.04f, -16f), new Vector3(30f, 0.1f, 6f));
            Cube("BakeryCurb", null, Mat("M_ConcreteDark"), BakeryAt + new Vector3(0f, 0.02f, -13f), new Vector3(30f, 0.14f, 0.25f));
            var house = MayaProp(null, "Bakery", bld + "Bakery.fbx", BakeryAt, 0f, mat, png).transform;

            // The cupboard on the left wall, its front to the shop, doors on their hinges, a little open.
            var cup = MayaProp(house, "BakeryCupboard", bld + "BakeryCupboard.fbx", new Vector3(-5.38f, 0.15f, -2.6f), -90f, mat, png).transform;
            var doorL = MayaProp(cup, "DoorL", bld + "BakeryCupboardDoor.fbx", new Vector3(-0.62f, 0.05f, -0.32f), 0f, mat, png).transform;
            var doorR = MayaProp(cup, "DoorR", bld + "BakeryCupboardDoor.fbx", new Vector3(0.62f, 0.05f, -0.32f), 0f, mat, png).transform;
            doorR.localScale = new Vector3(-1f, 1f, 1f);
            doorL.localRotation = Quaternion.Euler(0f, 18f, 0f);
            MayaProp(house, "BakeryCurtain", bld + "BakeryCurtain.fbx", new Vector3(5.15f, 2.45f, -1.08f), 0f, mat, png);
            MayaProp(house, "FlourSack", bld + "FlourSack.fbx", new Vector3(4.7f, 0.15f, -7.4f), 20f, mat, png);
            MayaProp(house, "FlourSack2", bld + "FlourSack.fbx", new Vector3(4.0f, 0.15f, -7.6f), -35f, mat, png);
            MayaProp(house, "FlourSack3", bld + "FlourSack.fbx", new Vector3(4.45f, 0.62f, -7.45f), 80f, mat, png).transform.localScale = Vector3.one * 0.9f;
            MayaProp(house, "BakeryMailbox", bld + "BakeryMailbox.fbx", new Vector3(-4.9f, 0f, -9.8f), 0f, mat, png);

            // The words on the cream fascia are set in the game, not painted, so they can be translated.
            var sign = new GameObject("BakerySign").AddComponent<TMPro.TextMeshPro>();
            sign.transform.SetParent(house, false);
            sign.transform.localPosition = new Vector3(0f, 3.45f, -9.13f);
            sign.text = "HWAN'S BAKERY  ·  OPEN 4 AM";
            sign.color = Palette.Ink;
            sign.alignment = TMPro.TextAlignmentOptions.Center;
            sign.enableAutoSizing = true;
            sign.fontSizeMin = 0.5f;
            sign.fontSizeMax = 6f;
            sign.rectTransform.sizeDelta = new Vector2(9.8f, 0.6f);

            var warm = new GameObject("InteriorWarm").AddComponent<Light>();
            warm.transform.SetParent(house, false);
            warm.transform.localPosition = new Vector3(0f, 3.2f, -4.8f);
            warm.type = LightType.Point;
            warm.color = Palette.BakeryWarm;
            warm.range = 11f;
            warm.intensity = 10f;
            warm.shadows = LightShadows.Soft;

            BuildHwan(BakeryAt + new Vector3(0.6f, 0.15f, -3.5f), 180f);
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == "Hwan" && (go.transform.position - BakeryAt).sqrMagnitude < 40f) go.transform.SetParent(house, true);
        }

        /// <summary>The bakery sample by day, at dusk with the shop lit, inside, and the hiding places. Temp/AssetSamples/bakery_*.png.</summary>
        public static string BakeryShots()
        {
            Build();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            Afternoon(sun);
            foreach (var go in scene.GetRootGameObjects())
                if (!go.name.StartsWith("Bakery") && go.name != "Sun" && go.name != "Volume") go.SetActive(false);
            var b = BakeryAt;
            Shot("warmup", b + new Vector3(0f, 2f, -20f), b, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            Shot("bakery_front", b + new Vector3(0f, 4.5f, -24f), b + new Vector3(0f, 4.2f, -9f), 50f);
            Shot("bakery_three", b + new Vector3(-12f, 3f, -21f), b + new Vector3(0f, 4f, -5f), 52f);
            Shot("bakery_street", b + new Vector3(9f, 1.7f, -15.5f), b + new Vector3(0f, 2.6f, -9f), 60f);
            Shot("bakery_door", b + new Vector3(0.3f, 1.6f, -12.5f), b + new Vector3(0f, 1.4f, -3f), 58f);
            Shot("bakery_inside", b + new Vector3(-4.6f, 1.7f, -8.2f), b + new Vector3(2.5f, 1.2f, -2f), 68f);
            Shot("bakery_counter", b + new Vector3(4.2f, 1.7f, -7.6f), b + new Vector3(-3.5f, 1.2f, -2.4f), 68f);
            Shot("bakery_roof", b + new Vector3(-16f, 16f, -14f), b + new Vector3(0f, 5f, 0f), 50f);
            sun.intensity = 0.05f;
            sun.color = Palette.Moon;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            Shot("bakery_night", b + new Vector3(-6f, 2.2f, -20f), b + new Vector3(0f, 3f, -7f), 55f);
            return "Shots in " + ShotDir;
        }

        static void Afternoon(Light sun)
        {
            sun.color = Palette.SunAfternoon;
            sun.intensity = 1.7f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSkyDay;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquatorDay;
            RenderSettings.ambientGroundColor = Palette.AmbientGroundDay;
            RenderSettings.fog = false;
        }

        // ---------------------------------------------------------------- person

        static void BuildHwan(Vector3 pos, float yaw)
        {
            var root = new GameObject("Hwan").transform;
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = Person(root, new Look
            {
                height = 1f,
                legs = Mat("M_Trim"),
                shoes = Mat("M_Formal"),
                top = Mat("M_LocalCoatAlt"),
                skin = PMat("M_Skin"),
                hair = Mat("M_Formal"),
                hairStyle = HairStyle.SidePart,
            });
            // Baker: apron front and bib, rolled sleeves (bare forearms), a flour-pale cap.
            var t = body.torso;
            Part("Apron", t, Prism(4, 0.2f, 0.17f, 0.62f, 0.16f), PMat("M_Apron"), new Vector3(0f, 0.6f, 0.15f));
            Part("Bib", t, Prism(4, 0.15f, 0.13f, 0.32f, 0.2f), PMat("M_Apron"), new Vector3(0f, 1.1f, 0.155f));
            foreach (var arm in new[] { body.armL, body.armR })
                arm.Find("Elbow/Fore").GetComponent<MeshRenderer>().sharedMaterial = PMat("M_Skin");
            Part("Cap", body.head, Prism(8, 0.15f, 0.17f, 0.1f), PMat("M_Paper"), new Vector3(0f, 0.1f, -0.01f), new Vector3(-8f, 0f, 0f));
            MergeBody(root, "Hwan");
        }

        /// <summary>A Proselyte: black formal clothes, the short white hooded cloak, the blindfold and the short
        /// sword sheathed at the left hip. A second sword waits hidden in the right hand for the drawn pose.</summary>
        static void BuildProselyte(Vector3 pos, float yaw)
        {
            var root = new GameObject("Proselyte").transform;
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = Person(root, new Look
            {
                height = 1f,
                legs = Mat("M_Formal"),
                shoes = Mat("M_Formal"),
                top = Mat("M_Formal"),
                skin = PMat("M_Skin"),
                hair = Mat("M_Trim"),
                eyes = false,
                bangs = true,
                hairStyle = HairStyle.Spiky,
                gloves = Mat("M_Formal"),
            });
            ProselyteCostume(body);
            SheathedSword(body);
            var drawn = Longsword("DrawnSword", body.armR);
            MergeBody(root, "Proselyte", drawn, Deep(root, "SheathedSword"));
            drawn.gameObject.SetActive(false);
        }

        /// <summary>
        /// Pip: the Proselyte costume with messy short hair on its own bones. The blindfold stays a separate piece so
        /// it can come off at dusk, showing the eyes under a lower fringe.
        /// </summary>
        static void BuildPipMaya(Vector3 pos, float yaw)
        {
            var b = MayaPip(null, "PipMaya", pos, yaw);
            b.face.SetMood(FaceMood.Smile);
        }

        /// <summary>Front, three-quarter, side, back and face of the Maya Pip, then the cape in motion.</summary>
        /// <summary>The Maya buildings, detailed and plain, beside the code-built one: Temp/AssetSamples/mayabld_*.png.</summary>
        public static string BuildingShots()
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            Afternoon(GameObject.Find("Sun").GetComponent<Light>());
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            foreach (var (n, x) in new[] { ("detailed", -6.5f), ("plain", 9.5f), ("code", 1.5f) })
            {
                Shot("mayabld_" + n, new Vector3(x + 3.5f, 2.6f, -9.5f), new Vector3(x, 4.6f, 1f), 50f);
                Shot("mayabld_" + n + "_close", new Vector3(x + 1.2f, 2.0f, -4.2f), new Vector3(x - 1.2f, 2.4f, 0.7f), 50f);
            }
            Shot("mayabld_row", new Vector3(1.5f, 4.5f, -19f), new Vector3(1.5f, 4.2f, 3f), 55f);
            return "Shots in " + ShotDir;
        }

        /// <summary>The Maya street lamps, detailed and plain, by day and lit at night: Temp/AssetSamples/mayalamp_*.png.</summary>
        public static string LampShots()
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            Afternoon(sun);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            Shot("mayalamp_day", new Vector3(-11.75f, 2.2f, -8.5f), new Vector3(-11.75f, 2.4f, -2f), 45f);
            Shot("mayalamp_detailed_close", new Vector3(-12.4f, 2.0f, -4.4f), new Vector3(-13f, 1.9f, -2.5f), 45f);
            sun.intensity = 0.05f;
            sun.color = Palette.Moon;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.name == "LampLight" && l.transform.parent.name.StartsWith("StreetLampMaya")) l.enabled = true;
            Shot("mayalamp_night", new Vector3(-11.75f, 2.2f, -9.5f), new Vector3(-11.75f, 2.4f, -2f), 50f);
            return "Shots in " + ShotDir;
        }

        public static string PipMayaShots()
        {
            var p = TurnShots("PipMaya", "pipmaya", 1f);
            var wearer = p.GetComponent<BlindfoldWearer>();
            Vector3 head = p.position + Vector3.up * 1.6f;
            wearer.Wear(false);
            Shot("pipmaya_dusk", head + p.forward * 1.1f + p.right * 0.25f + Vector3.up * 0.04f, head + Vector3.up * 0.02f, 35f);
            wearer.Wear(true);
            Motion(p, "pipmaya", 1.5f);
            return "Shots in " + ShotDir;
        }

        /// <summary>The Maya Celine from all sides, posed and in motion, and beside the code-built one.</summary>
        public static string CelineMayaShots()
        {
            var p = TurnShots("CelineMaya", "celinemaya", 1.06f / 0.97f);
            var code = GameObject.Find("Celine").transform;
            Vector3 both = (p.position + code.position) / 2f + Vector3.up * 1.0f;
            Shot("celinemaya_compare", both + p.forward * 5.2f + Vector3.up * 0.15f, both, 35f);
            Motion(p, "celinemaya", 1.6f);
            return "Shots in " + ShotDir;
        }

        /// <summary>The Maya local from all sides and in motion, beside the Maya Thumb for the difference in build.</summary>
        public static string LocalMayaShots()
        {
            var p = TurnShots("LocalMaya", "localmaya", 1f);
            var thumb = GameObject.Find("ThumbMaya").transform;
            Vector3 both = (p.position + thumb.position) / 2f + Vector3.up * 1.0f;
            Shot("localmaya_compare", both + Vector3.back * 5.6f + Vector3.up * 0.15f, both, 35f);
            Motion(p, "localmaya", 1.55f);
            return "Shots in " + ShotDir;
        }

        /// <summary>The Maya Hwan from all sides, posed and in motion, and beside the code-built one.</summary>
        public static string HwanMayaShots()
        {
            var p = TurnShots("HwanMaya", "hwanmaya", 1f);
            var local = GameObject.Find("PipMaya").transform;
            Vector3 both = (p.position + local.position) / 2f + Vector3.up * 1.0f;
            Shot("hwanmaya_compare", both + Vector3.back * 5.2f + Vector3.up * 0.15f, both, 35f);
            Motion(p, "hwanmaya", 1.55f);
            return "Shots in " + ShotDir;
        }

        /// <summary>
        /// A flipbook of one person moving: standing, easing into a walk, stopping, turning, running and stopping again,
        /// once with the old even swing and once with the <see cref="Gait"/>. Frames go to Temp/AssetSamples/film as
        /// old_###.jpg and new_###.jpg at 30 a second; the camera tracks alongside.
        /// </summary>
        public static string WalkFilm(string person = "PipMaya", float eye = 1.55f, bool cloakOnly = false)
        {
            var who = GameObject.Find(person).transform;
            var torso = who.Find("Torso");
            string dir = ShotDir + "/film";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            Vector3 home = who.position;
            Quaternion homeRot = who.rotation;
            // Filmed on the empty road in front of the samples, walking along it and running back.
            Vector3 start = new Vector3(-10f, 0f, -7f);
            Quaternion facing = Quaternion.Euler(0f, 90f, 0f);
            Vector3 torsoRest = torso.localPosition;
            Quaternion torsoRestRot = torso.localRotation;
            var springs = who.GetComponentsInChildren<SpringChain>();
            var cloak = who.GetComponentInChildren<CloakSway>();
            // Bones put back exactly between the two takes.
            var bones = who.GetComponentsInChildren<Transform>();
            var rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;

            const float dt = 1f / 30f;
            int frames = 0;
            foreach (bool second in new[] { false, true })
            {
                // cloakOnly: both takes walk the new way; the first wears the old light cloak settings.
                bool gaitOn = second || cloakOnly;
                if (cloak && cloakOnly)
                {
                    var fresh = cloak.gameObject.AddComponent<CloakSway>();
                    (cloak.stiffness, cloak.damping, cloak.gravity, cloak.flutter, cloak.maxSwing) = second
                        ? (fresh.stiffness, fresh.damping, fresh.gravity, fresh.flutter, fresh.maxSwing)
                        : (0.06f, 0.14f, 2f, 2.5f, 50f);
                    Object.DestroyImmediate(fresh);
                }
                for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
                who.SetPositionAndRotation(start, facing);
                foreach (var sp in springs) sp.Init();
                if (cloak) cloak.Init();
                var gait = new Gait(who, torso);
                var limbs = Limbs.Find(torso);
                float speed = 0f, yawVel = 0f, bob = 0f, stride = 0f;
                Vector3 camSide = who.right;
                int f = 0;
                // (seconds, target speed, turn to yaw offset)
                var beats = new (float until, float speed, float turn)[] { (0.6f, 0f, 0f), (3.2f, 1.4f, 0f), (4.4f, 0f, 0f), (5.4f, 0f, 180f), (7.0f, 4.5f, 180f), (8.4f, 0f, 180f) };
                float baseYaw = facing.eulerAngles.y;
                for (float t = 0f; t < 8.4f; t += dt, f++)
                {
                    var beat = beats[0];
                    foreach (var b in beats) { beat = b; if (t < b.until) break; }
                    float rate = beat.speed > 3f || speed > 3f ? 7f : 2.6f;
                    // Old movers started and stopped dead; the new ones ease.
                    speed = gaitOn ? Mathf.MoveTowards(speed, beat.speed, rate * dt) : beat.speed;
                    float targetYaw = baseYaw + beat.turn;
                    float yaw = gaitOn
                        ? Mathf.SmoothDampAngle(who.eulerAngles.y, targetYaw, ref yawVel, 0.16f, 480f, dt)
                        : Mathf.MoveTowardsAngle(who.eulerAngles.y, targetYaw, 300f * dt);
                    who.rotation = Quaternion.Euler(0f, yaw, 0f);
                    who.position += who.forward * speed * dt;
                    if (gaitOn)
                    {
                        gait.Tick(dt, out var pos, out var tilt);
                        torso.localPosition = torsoRest + pos;
                        torso.localRotation = torsoRestRot * tilt;
                    }
                    else
                    {
                        bool moving = speed > 0.01f;
                        if (moving) bob += dt * Mathf.Lerp(5f, 11f, Mathf.InverseLerp(1f, 4.5f, speed));
                        torso.localPosition = Vector3.Lerp(torso.localPosition, torsoRest + Vector3.up * (moving ? Mathf.Abs(Mathf.Sin(bob)) * 0.05f : 0f), 1f - Mathf.Exp(-12f * dt));
                        torso.localRotation = Quaternion.Slerp(torso.localRotation, torsoRestRot * Quaternion.Euler(0f, 0f, moving ? Mathf.Sin(bob) * 3f : 0f), 1f - Mathf.Exp(-12f * dt));
                        stride = Mathf.MoveTowards(stride, moving ? Mathf.Lerp(24f, 38f, Mathf.InverseLerp(1.4f, 4.5f, speed)) : 0f, dt * 160f);
                        limbs.Swing(Mathf.Sin(bob) * stride);
                    }
                    foreach (var sp in springs) sp.Simulate(dt);
                    if (cloak) cloak.Simulate(dt);
                    Vector3 at = who.position + Vector3.up * (eye * 0.55f);
                    BakedShot(who, $"film/{(second ? "new" : "old")}_{f:000}", at + camSide * 4.6f + Vector3.up * 0.4f, at, 42f, 480, 360);
                }
                frames = f;
            }
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
            who.SetPositionAndRotation(home, homeRot);
            torso.localPosition = torsoRest;
            torso.localRotation = torsoRestRot;
            foreach (var sp in springs) sp.Init();
            if (cloak) cloak.Init();
            return $"{frames} frames a take in {dir}";
        }

        /// <summary>
        /// The same walk, stop, turn and run as <see cref="WalkFilm"/>, played by a character's keyed clips
        /// (<see cref="ClipMotion"/>): frames go to film/new_###.jpg, beside a WalkFilm take's old_###.jpg.
        /// </summary>
        public static string ClipFilm(string person = "PipMayaAnim", float eye = 1.55f)
        {
            var who = GameObject.Find(person).transform;
            var loco = who.GetComponent<ClipMotion>();
            var bones = who.GetComponentsInChildren<Transform>();
            var rest = new Quaternion[bones.Length];
            var restPos = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) (rest[i], restPos[i]) = (bones[i].localRotation, bones[i].localPosition);
            Vector3 home = who.position;
            Quaternion homeRot = who.rotation;
            Vector3 start = new Vector3(-10f, 0f, -7f);
            Quaternion facing = Quaternion.Euler(0f, 90f, 0f);
            who.SetPositionAndRotation(start, facing);
            loco.Build();
            const float dt = 1f / 30f;
            float speed = 0f, yawVel = 0f, baseYaw = 90f;
            Vector3 camSide = who.right;
            var beats = new (float until, float speed, float turn)[] { (0.6f, 0f, 0f), (3.2f, 1.4f, 0f), (4.4f, 0f, 0f), (5.4f, 0f, 180f), (7.0f, 4.5f, 180f), (8.4f, 0f, 180f) };
            int f = 0;
            for (float t = 0f; t < 8.4f; t += dt, f++)
            {
                var beat = beats[0];
                foreach (var b in beats) { beat = b; if (t < b.until) break; }
                speed = Mathf.MoveTowards(speed, beat.speed, (beat.speed > 3f || speed > 3f ? 7f : 2.6f) * dt);
                float yaw = Mathf.SmoothDampAngle(who.eulerAngles.y, baseYaw + beat.turn, ref yawVel, 0.16f, 480f, dt);
                who.rotation = Quaternion.Euler(0f, yaw, 0f);
                who.position += who.forward * speed * dt;
                loco.Tick(dt);
                Vector3 at = who.position + Vector3.up * (eye * 0.55f);
                BakedShot(who, $"film/new_{f:000}", at + camSide * 4.6f + Vector3.up * 0.4f, at, 42f, 480, 360);
            }
            loco.enabled = false;
            loco.enabled = true;
            for (int i = 0; i < bones.Length; i++) (bones[i].localRotation, bones[i].localPosition) = (rest[i], restPos[i]);
            who.SetPositionAndRotation(home, homeRot);
            return $"{f} frames in {ShotDir}/film";
        }

        /// <summary>
        /// Films a character's clips from a script of steps separated by ';': "walk:secs:speed", "turn:secs:degrees",
        /// "play:Name", "hold:Name:secs", "stand:secs", "base:Name:secs", "wait:secs". Frames go to film/{prefix}_###.jpg.
        /// </summary>
        public static string MotionFilm(string person, string steps, string prefix = "new", float eye = 1.55f, float side = 4.2f, float camYaw = 0f, int width = 480, int height = 360, int from = 0)
        {
            var who = GameObject.Find(person).transform;
            var motion = who.GetComponent<ClipMotion>();
            var bones = who.GetComponentsInChildren<Transform>();
            var rest = new Quaternion[bones.Length];
            var restPos = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) (rest[i], restPos[i]) = (bones[i].localRotation, bones[i].localPosition);
            Vector3 home = who.position;
            Quaternion homeRot = who.rotation;
            who.SetPositionAndRotation(new Vector3(-10f, 0f, -7f), Quaternion.Euler(0f, 90f, 0f));
            motion.Build();
            var cloak = who.GetComponentInChildren<CloakSway>();
            if (cloak) { motion.Tick(0f); cloak.Init(); }
            const float dt = 1f / 30f;
            float speed = 0f, yaw = 90f, yawVel = 0f, targetYaw = 90f;
            Vector3 camDir = Quaternion.Euler(0f, camYaw, 0f) * -who.right;
            int f = 0;
            foreach (var step in steps.Split(';'))
            {
                var a = step.Split(':');
                string kind = a[0];
                float secs = a.Length > 1 && float.TryParse(a[1], out var x) ? x : 0f;
                float target = 0f;
                switch (kind)
                {
                    case "walk": target = float.Parse(a[2]); break;
                    case "turn": targetYaw += float.Parse(a[2]); break;
                    case "play": motion.Play(a[1]); secs = motion.Length(a[1]) + 0.5f; break;
                    case "hold": motion.Hold(a[1]); secs = float.Parse(a[2]); break;
                    case "stand": motion.Stand(); break;
                    case "base": motion.SetBase(a[1]); secs = float.Parse(a[2]); break;
                    case "nobase": motion.SetBase(null); break;
                }
                for (float t = 0f; t < secs; t += dt, f++)
                {
                    speed = Mathf.MoveTowards(speed, target, (target > 3f || speed > 3f ? 7f : 2.6f) * dt);
                    yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVel, 0.16f, 480f, dt);
                    who.rotation = Quaternion.Euler(0f, yaw, 0f);
                    who.position += who.forward * speed * dt;
                    motion.Tick(dt);
                    if (cloak) cloak.Tick(dt);
                    Vector3 at = who.position + Vector3.up * (eye * 0.55f);
                    if (f >= from) BakedShot(who, $"film/{prefix}_{f:000}", at + camDir * side + Vector3.up * 0.4f, at, 42f, width, height);
                }
            }
            motion.enabled = false;
            motion.enabled = true;
            for (int i = 0; i < bones.Length; i++) (bones[i].localRotation, bones[i].localPosition) = (rest[i], restPos[i]);
            who.SetPositionAndRotation(home, homeRot);
            return $"{f} frames in {ShotDir}/film";
        }

        const string FPArmsFbx = "Assets/_Prescript/Models/Characters/FPArms.fbx";

        [System.Serializable] class FPClipSpec { public string name; public int start, frames; public bool loop; }
        [System.Serializable] class FPSpec { public FPClipSpec[] clips; }

        /// <summary>Cuts the first-person arms' Maya timeline into its clips (every curve kept: the view moves too).</summary>
        static Dictionary<string, AnimationClip> FPArmsClips()
        {
            var spec = JsonUtility.FromJson<FPSpec>(File.ReadAllText("Assets/_Prescript/Models/Characters/FPArms_Anim.json"));
            AssetDatabase.ImportAsset(FPArmsFbx, ImportAssetOptions.ForceUpdate);
            var importer = (ModelImporter)AssetImporter.GetAtPath(FPArmsFbx);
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
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(FPArmsFbx))
                if (a is AnimationClip c && !c.name.StartsWith("__preview__")) clips[c.name] = c;
            return clips;
        }

        /// <summary>
        /// Films every interaction the player performs, from the player's own eye: the Maya arms play their keyed clips
        /// and the camera rides the rig's View bone. Steps are "Clip" or "Clip:seconds" (a loop held that long), split by
        /// ';', each take "prefix=steps" split by '|'. Writes Temp/AssetSamples/fp/&lt;prefix&gt;_###.jpg.
        /// </summary>
        public static string FirstPersonFilm(string takes = null, int width = 480, int height = 360)
        {
            takes ??= "wave=Idle:0.5;Wave;Wave;Idle:0.4" +
                      "|slip=Idle:0.4;TakeSlip;ReadSlip:1" +
                      "|loaf=Idle:0.3;TakeLoaf;HoldLoaf:0.6;Offer;OfferHold:0.6;Give;Idle:0.4" +
                      "|eat=HoldLoaf:0.4;Eat;HoldLoaf:0.4" +
                      "|pet=Idle:0.3;Kneel;KneelHold:0.4;Pet;Pet;Pet;KneelHold:0.3;Rise;Idle:0.3" +
                      "|dog=Kneel;LiftDog;CarryDog:1.5;PutDownDog;Idle:0.3" +
                      "|bow=Idle:0.3;KneelBow;BowHold:1" +
                      "|blow=Idle:0.4;Blow;Idle:0.5;Blow;Idle:0.5" +
                      "|blade=Idle:0.3;Draw;RaisedHold:1.8;Strike;Sheathe;Idle:0.3" +
                      "|walk=Walk:2.4";
            Build();
            var clips = FPArmsClips();
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            GameObject.Find("LampLight").GetComponent<Light>().enabled = false;
            Afternoon(sun);
            ShaderUtil.allowAsyncCompilation = false;
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FPArmsFbx));
            rig.name = "FPArms";
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials,
                    m => PaintedTexture("M_FPArmsPaint", "Assets/_Prescript/Models/Characters/FPArms_Paint.png"));
            // Two strips of the cloak's fabric on the sleeve, as after the first Grace.
            for (int i = 3; i <= 6; i++) Deep(rig.transform, "Fabric" + i)?.gameObject.SetActive(false);
            var view = Deep(rig.transform, "View");
            var handL = Deep(rig.transform, "HandL");
            var handR = Deep(rig.transform, "HandR");
            // The stray dog from the hub, on the ground ahead for the kneel, pet and lift.
            var build = typeof(PrescriptHubBuilder).GetMethod("BuildDog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var dogArgs = new object[] { null, Vector3.zero, null };
            var dog = ((Component)build.Invoke(null, dogArgs)).transform;
            Directory.CreateDirectory($"{ShotDir}/fp");
            foreach (var old in Directory.GetFiles($"{ShotDir}/fp", "*.jpg")) File.Delete(old);

            // Where each take stands: facing Hwan across the street for the bread, on open ground for the rest.
            Vector3 eyeAtHwan = new Vector3(15.1f, 1.62f, -2.75f), eyeOpen = new Vector3(0.5f, 1.62f, -6.5f);
            int total = 0;
            const float dt = 1f / 30f;
            foreach (var take in takes.Split('|'))
            {
                var kv = take.Split('=');
                string prefix = kv[0];
                bool bread = prefix == "loaf" || prefix == "eat";
                Vector3 eye = bread ? eyeAtHwan : eyeOpen;
                rig.transform.SetPositionAndRotation(eye, Quaternion.identity);
                bool withDog = prefix == "pet" || prefix == "dog";
                dog.gameObject.SetActive(withDog);
                // The dog stands facing away, so a stroke runs down its back; carried, it lies across the arms.
                Vector3 dogGround = new Vector3(eye.x, 0f, eye.z + (prefix == "pet" ? 0.22f : 0.45f));
                dog.SetPositionAndRotation(dogGround, Quaternion.identity);
                int f = 0;
                foreach (var step in kv[1].Split(';'))
                {
                    var a = step.Split(':');
                    if (!clips.TryGetValue(a[0], out var clip)) return "no clip " + a[0];
                    float secs = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : clip.length;
                    for (float t = 0f; t < secs - 1e-4f; t += dt, f++)
                    {
                        float ct = clip.isLooping ? t % clip.length : Mathf.Min(t, clip.length);
                        clip.SampleAnimation(rig, ct);
                        float up = a[0] == "CarryDog" ? 1f
                                 : a[0] == "LiftDog" ? Mathf.SmoothStep(0f, 1f, (ct / clip.length - 16f / 42f) / (18f / 42f))
                                 : a[0] == "PutDownDog" ? 1f - Mathf.SmoothStep(0f, 1f, ct / clip.length / (15f / 36f)) : 0f;
                        if (withDog)
                        {
                            var carryRot = Quaternion.LookRotation(view.right, view.up);
                            Vector3 carryPos = view.TransformPoint(0f, -0.34f, 0.46f) - view.up * 0.36f;
                            dog.SetPositionAndRotation(Vector3.Lerp(dogGround, carryPos, up), Quaternion.Slerp(Quaternion.identity, carryRot, up));
                        }
                        FPShot(rig.transform, $"fp/{prefix}_{f:000}", view, width, height);
                    }
                }
                total += f;
            }
            Object.DestroyImmediate(rig);
            Object.DestroyImmediate(dog.gameObject);
            ShaderUtil.allowAsyncCompilation = true;
            return $"{total} frames in {ShotDir}/fp";
        }

        static void FPShot(Transform rig, string name, Transform view, int width, int height)
        {
            var stand = new List<(SkinnedMeshRenderer skin, GameObject go, Mesh baked)>();
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var go = new GameObject("Baked" + skin.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                go.GetComponent<MeshFilter>().sharedMesh = baked;
                go.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
                stand.Add((skin, go, baked));
            }
            Shot(name, view.position, view.position + view.forward, 70f, width, height, view.rotation);
            foreach (var (skin, go, baked) in stand)
            {
                skin.enabled = true;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(baked);
            }
        }

        /// <summary>
        /// Runs a character's cloak through stand, speed-up, run and stop without filming, and reports the worst
        /// frame-to-frame jolts of each hem against the body: a smooth swing changes speed gently, a glitch jumps.
        /// </summary>
        public static string CloakProbe(string person, float speed = 3.9f, float fps = 30f)
        {
            var who = GameObject.Find(person).transform;
            var motion = who.GetComponent<ClipMotion>();
            var cloak = who.GetComponentInChildren<CloakSway>();
            if (!cloak) return "no cloak";
            Vector3 home = who.position;
            Quaternion homeRot = who.rotation;
            who.SetPositionAndRotation(new Vector3(-10f, 0f, -7f), Quaternion.Euler(0f, 90f, 0f));
            motion.Build();
            motion.Tick(0f);
            cloak.Init();
            var hems = new Transform[cloak.chains.Length];
            for (int i = 0; i < hems.Length; i++) hems[i] = cloak.chains[i].GetChild(0).GetChild(0);
            var prev = new Vector3[hems.Length];
            var vel = new Vector3[hems.Length];
            var restHem = new Vector3[hems.Length];
            for (int i = 0; i < hems.Length; i++) restHem[i] = cloak.body.InverseTransformPoint(hems[i].position);
            float far = 0f, rise = -9f;
            float dt = 1f / fps, v = 0f, t = 0f;
            var sb = new System.Text.StringBuilder();
            float worst = 0f;
            string worstAt = "";
            var phaseWorst = new Dictionary<string, float>();
            for (int f = 0; t < 9f; f++, t += dt)
            {
                string phase = t < 1f ? "stand" : t < 6f ? "run" : "stop";
                float target = phase == "run" ? speed : 0f;
                v = Mathf.MoveTowards(v, target, 7f * dt);
                who.position += who.forward * v * dt;
                motion.Tick(dt);
                cloak.Tick(dt);
                for (int i = 0; i < hems.Length; i++)
                {
                    Vector3 local = cloak.body.InverseTransformPoint(hems[i].position);
                    Vector3 nv = (local - prev[i]) / dt;
                    if (f > 1)
                    {
                        float jolt = (nv - vel[i]).magnitude * dt;   // m/s change per frame
                        if (!phaseWorst.TryGetValue(phase, out var w) || jolt > w) phaseWorst[phase] = jolt;
                        if (jolt > worst) { worst = jolt; worstAt = $"t={t:0.00} {phase} chain {i} ({cloak.chains[i].name})"; }
                        if (jolt > 0.35f) sb.Append($"  t={t:0.00} {phase} {cloak.chains[i].name} jolt {jolt:0.00} local {local}\n");
                    }
                    vel[i] = nv;
                    prev[i] = local;
                    far = Mathf.Max(far, (local - restHem[i]).magnitude);
                    rise = Mathf.Max(rise, local.y - restHem[i].y);
                }
            }
            motion.enabled = false;
            motion.enabled = true;
            who.SetPositionAndRotation(home, homeRot);
            var head = $"{person} @ {fps} fps, worst jolt {worst:0.00} m/s at {worstAt}, hem furthest {far:0.00} m, rise {rise:0.00} m\n";
            foreach (var kv in phaseWorst) head += $"  {kv.Key}: {kv.Value:0.00}\n";
            string list = sb.ToString();
            if (list.Length > 2500) list = list.Substring(0, 2500) + "...";
            return head + list;
        }

        /// <summary>The Maya Thumb Soldato from all sides, in motion, and beside the code-built one.</summary>
        public static string ThumbMayaShots()
        {
            var p = TurnShots("ThumbMaya", "thumbmaya", 1.04f / 0.97f);
            var code = GameObject.Find("ThumbSoldier").transform;
            Vector3 both = (p.position + code.position) / 2f + Vector3.up * 1.0f;
            Shot("thumbmaya_compare", both + Vector3.back * 6.2f + Vector3.up * 0.15f, both, 35f);
            Motion(p, "thumbmaya", 1.7f);
            return "Shots in " + ShotDir;
        }

        /// <summary>Front, three-quarter, side, back and face of a Maya character, then a pose that bends the rig.</summary>
        static Transform TurnShots(string objName, string prefix, float k)
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            GameObject.Find("LampLight").GetComponent<Light>().enabled = false;
            Afternoon(sun);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            var p = GameObject.Find(objName).transform;
            Vector3 mid = p.position + Vector3.up * 0.95f * k, head = p.position + Vector3.up * 1.6f * k;
            float d = 3.6f * k;
            Shot(prefix + "_front", mid + p.forward * d + Vector3.up * 0.1f, mid, 35f);
            Shot(prefix + "_three", mid + (p.forward + p.right).normalized * d + Vector3.up * 0.2f, mid, 35f);
            Shot(prefix + "_side", mid + p.right * d, mid, 35f);
            Shot(prefix + "_back", mid - p.forward * 2.0f * k + Vector3.up * 0.3f, mid, 55f);   // close, so the buildings behind stay out of it
            Shot(prefix + "_face", head + p.forward * 1.1f + p.right * 0.25f + Vector3.up * 0.08f, head + Vector3.up * 0.03f, 35f);
            // The rig bends where the game bends it: a step, a raised forearm, a turned head.
            var t = p.Find("Torso");
            Transform hipL = t.Find("HipL"), kneeL = t.Find("HipL/Knee"), armR = t.Find("ArmR"), elbowR = t.Find("ArmR/Elbow"), headB = t.Find("Head");
            var rest = new[] { hipL.localRotation, kneeL.localRotation, armR.localRotation, elbowR.localRotation, headB.localRotation };
            hipL.localRotation *= Quaternion.Euler(-40f, 0f, 0f);
            kneeL.localRotation *= Quaternion.Euler(55f, 0f, 0f);
            armR.localRotation *= Quaternion.Euler(-35f, 0f, 0f);
            elbowR.localRotation *= Quaternion.Euler(-80f, 0f, 0f);
            headB.localRotation *= Quaternion.Euler(0f, 30f, 0f);
            BakedShot(p, prefix + "_pose", mid + (p.forward - p.right).normalized * 3.4f * k + Vector3.up * 0.2f, mid, 35f);
            hipL.localRotation = rest[0]; kneeL.localRotation = rest[1]; armR.localRotation = rest[2]; elbowR.localRotation = rest[3]; headB.localRotation = rest[4];
            return p;
        }

        static void BuildPip(Vector3 pos, float yaw)
        {
            var root = new GameObject("Pip").transform;
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = Person(root, new Look
            {
                height = 0.97f,
                legs = Mat("M_Formal"),
                shoes = Mat("M_Formal"),
                top = Mat("M_Formal"),
                skin = PMat("M_Skin"),
                hair = Mat("M_Rust"),
                hairStyle = HairStyle.MessyShort,
                gloves = Mat("M_Formal"),
            });
            ProselyteCostume(body, 0.97f);
            SheathedSword(body);
            var blindfold = body.head.Find("Blindfold");
            MergeBody(root, "Pip", Deep(root, "SheathedSword"), blindfold);
            var wearer = root.gameObject.AddComponent<BlindfoldWearer>();
            wearer.blindfold = blindfold.gameObject;
            wearer.eyes = body.face.eyes;
            wearer.fringe = body.head.Find("HairFringe_0");
            wearer.hair = body.hair;
            wearer.Wear(true);
            body.face.SetMood(FaceMood.Smile);
        }

        /// <summary>Celine: the Proxy's long white coat and cloak, no blindfold, silver hair in a low ponytail.</summary>
        static void BuildCeline(Vector3 pos, float yaw)
        {
            const float h = 1.06f;
            var root = new GameObject("Celine").transform;
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = Person(root, new Look
            {
                height = h,
                legs = Mat("M_Formal"),
                shoes = Mat("M_Formal"),
                top = Mat("M_Formal"),
                skin = PMat("M_Skin"),
                hair = Mat("M_HairSilver"),
                hairStyle = HairStyle.LowPonytail,
                gloves = Mat("M_Formal"),
            });
            // After the Proxy references (Hubert, Esther): a black suit under a white cape from the shoulders to
            // the ankles, open at the front.
            ProselyteCostume(body, h, blindfold: false, cape: CapeSpec.Proxy);
            ProxyCollar(body, h);
            SheathedSword(body, h);
            MergeBody(root, "Celine", Deep(root, "SheathedSword"));
            body.face.SetMood(FaceMood.Neutral);
        }

        /// <summary>
        /// Each character from the same angle as its wiki reference: full length, from the front and a little to
        /// the character's left (the viewer's right), at chest height, with a narrow lens. One image per character.
        /// </summary>
        public static string RefShots()
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            GameObject.Find("LampLight").GetComponent<Light>().enabled = false;
            Afternoon(sun);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            foreach (var name in new[] { "Proselyte", "Pip", "Celine", "ThumbSoldier", "ThumbCapo", "Hwan" })
            {
                var c = GameObject.Find(name).transform;
                // Hide everyone else so the figure stands alone, as in the reference sheets.
                var others = new List<GameObject>();
                foreach (var o in new[] { "Proselyte", "Pip", "Celine", "ThumbSoldier", "ThumbCapo", "Hwan" })
                    if (o != name) { var g = GameObject.Find(o); g.SetActive(false); others.Add(g); }
                var dir = Quaternion.AngleAxis(-22f, Vector3.up) * c.forward;
                Shot($"ref_{name}", c.position + dir * 5.4f + Vector3.up * 1.05f, c.position + Vector3.up * 0.95f, 24f);
                foreach (var g in others) g.SetActive(true);
            }
            return "Shots in " + ShotDir;
        }

        /// <summary>A Thumb Soldato with the rifle grounded at the right side, or their Capo, glaring.</summary>
        static void BuildThumb(string name, Vector3 pos, float yaw, bool capo)
        {
            float h = capo ? 1.05f : 1.03f;
            var root = new GameObject(name).transform;
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = Person(root, new Look
            {
                height = h,
                legs = Mat("M_ThumbUniform"),
                shoes = Mat("M_Formal"),
                top = Mat("M_ThumbUniform"),
                sleeves = Mat("M_ThumbCrimson"),
                skin = PMat("M_Skin"),
                hair = Mat(capo ? "M_ConcreteDark" : "M_Formal"),
                hairStyle = capo ? HairStyle.SlickBack : HairStyle.SidePart,
            });
            ThumbCostume(body, h, capo);
            var keep = new List<Transform>();
            if (!capo)
            {
                var elbow = body.armR.Find("Elbow");
                var rifle = Rifle("Rifle", elbow);
                // Grounded at the right foot, upright, the hand round the stock 0.7 m up. The arm hangs 7 degrees
                // out, so in the elbow's frame straight down is turned back by 7 degrees.
                var down = Quaternion.Euler(0f, 0f, -7f) * Vector3.down;
                rifle.localPosition = new Vector3(0f, -0.32f * h, 0.03f) + down * 0.7f;
                rifle.localRotation = Quaternion.Euler(0f, 0f, -7f);
                keep.Add(rifle);
            }
            MergeBody(root, name, keep.ToArray());
            body.face.SetMood(FaceMood.Stern);
        }

        /// <summary>The Thumb pair: full length, close on the soldier's cap and badge, the Capo's coat from behind.</summary>
        public static string ThumbShots()
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            GameObject.Find("LampLight").GetComponent<Light>().enabled = false;
            Afternoon(sun);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");
            var sol = GameObject.Find("ThumbSoldier").transform;
            var capo = GameObject.Find("ThumbCapo").transform;
            var mid = (sol.position + capo.position) * 0.5f;
            Shot("thumb_pair", mid + Vector3.back * 4.2f + Vector3.up * 1.2f + Vector3.right * 0.3f, mid + Vector3.up * 0.95f, 40f);
            Shot("thumb_soldier_close", sol.position + Quaternion.AngleAxis(-22f, Vector3.up) * sol.forward * 1.6f + Vector3.up * 1.6f, sol.position + Vector3.up * 1.5f, 35f);
            Shot("thumb_capo_back", capo.position - capo.forward * 2.6f + capo.right * 1.2f + Vector3.up * 1.5f, capo.position + Vector3.up * 1.1f, 40f);
            var cel = GameObject.Find("Celine").transform;
            var line = new Vector3(-1.5f, 1.55f, -1.5f);
            Shot("hair_line_front", line + new Vector3(0f, 0.25f, -5.2f), line, 42f);
            Shot("hair_line_back", line + new Vector3(0f, 0.6f, 4.2f), line, 42f);
            var hw = GameObject.Find("Hwan").transform;
            Shot("hwan_face", hw.position + hw.forward * 1.2f + Vector3.up * 1.65f, hw.position + Vector3.up * 1.6f, 35f);
            var pr = GameObject.Find("Proselyte").transform;
            Shot("proselyte_face", pr.position + pr.forward * 1.2f + Vector3.up * 1.65f, pr.position + Vector3.up * 1.6f, 35f);
            Shot("capo_face", capo.position + capo.forward * 1.2f + Vector3.up * 1.7f, capo.position + Vector3.up * 1.65f, 35f);
            var pro = GameObject.Find("Proselyte").transform;
            Shot("proselyte_blindfold", pro.position + Quaternion.AngleAxis(-22f, Vector3.up) * pro.forward * 1.3f + Vector3.up * 1.68f, pro.position + Vector3.up * 1.62f, 30f);
            Shot("celine_collar", cel.position + cel.forward * 1.5f + Vector3.up * 1.55f, cel.position + Vector3.up * 1.4f, 35f);
            return "Shots in " + ShotDir;
        }

        /// <summary>
        /// Hair close-ups: Pip and Celine from the front, side and back, Pip with the blindfold off, and both in
        /// motion (running, stopping, turning) with the hair and cloak stepped by hand and baked for the shot.
        /// </summary>
        public static string HairShots()
        {
            Build();
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            GameObject.Find("LampLight").GetComponent<Light>().enabled = false;
            Afternoon(sun);
            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f);
            File.Delete($"{ShotDir}/warmup.png");

            var pip = GameObject.Find("Pip").transform;
            var ph = pip.position + Vector3.up * 1.6f;
            Shot("pip_face", ph + pip.forward * 1.1f + pip.right * 0.25f + Vector3.up * 0.08f, ph + Vector3.up * 0.03f, 35f);
            Shot("pip_side", ph + pip.right * 1.1f + Vector3.up * 0.05f, ph + Vector3.up * 0.03f, 35f);
            Shot("pip_back", ph - pip.forward * 1.0f - pip.right * 0.5f + Vector3.up * 0.25f, ph + Vector3.up * 0.03f, 35f);
            var wearer = pip.GetComponent<BlindfoldWearer>();
            wearer.Wear(false);
            Shot("pip_dusk", ph + pip.forward * 1.0f + pip.right * 0.2f + Vector3.up * 0.03f, ph + Vector3.up * 0.01f, 35f);
            wearer.Wear(true);
            Motion(pip, "pip", 1.5f);

            var cel = GameObject.Find("Celine").transform;
            var ch = cel.position + Vector3.up * 1.72f;
            Shot("celine_face", ch + cel.forward * 1.2f + cel.right * 0.3f + Vector3.up * 0.05f, ch, 35f);
            Shot("celine_side", ch + cel.right * 1.6f + Vector3.down * 0.15f, ch + Vector3.down * 0.25f, 40f);
            Shot("celine_back", cel.position - cel.forward * 2.4f - cel.right * 0.9f + Vector3.up * 1.6f, cel.position + Vector3.up * 1.35f, 40f);
            Shot("celine_full", cel.position + cel.forward * 3.2f - cel.right * 0.8f + Vector3.up * 1.2f, cel.position + Vector3.up * 1.0f, 40f);
            Motion(cel, "celine", 1.7f);
            return "Shots in " + ShotDir;
        }

        /// <summary>Runs who forward, stops, then turns on the spot, stepping every spring and the cloak by hand.</summary>
        static void Motion(Transform who, string name, float eye)
        {
            Vector3 home = who.position;
            Quaternion facing = who.rotation;
            var springs = who.GetComponentsInChildren<SpringChain>();
            var cloak = who.GetComponentInChildren<CloakSway>();
            void Step(Vector3 velocity)
            {
                who.position += velocity / 60f;
                foreach (var s in springs) s.Simulate(1f / 60f);
                if (cloak) cloak.Simulate(1f / 60f);
            }
            foreach (var s in springs) s.Init();
            if (cloak) cloak.Init();
            for (int i = 0; i < 50; i++) Step(who.forward * 4.5f);
            BakedShot(who, name + "_run", who.position + who.right * 2.2f + Vector3.up * (eye - 0.2f), who.position + Vector3.up * (eye - 0.45f), 40f);
            for (int i = 0; i < 10; i++) Step(Vector3.zero);
            BakedShot(who, name + "_stop", who.position + who.right * 2.2f + Vector3.up * (eye - 0.2f), who.position + Vector3.up * (eye - 0.45f), 40f);
            for (int i = 0; i < 90; i++) Step(Vector3.zero);
            for (int i = 0; i < 18; i++)
            {
                who.Rotate(0f, 8f, 0f);
                Step(Vector3.zero);
            }
            BakedShot(who, name + "_turn", who.position - who.forward * 2.0f + who.right * 1.2f + Vector3.up * (eye - 0.1f), who.position + Vector3.up * (eye - 0.45f), 40f);
            who.SetPositionAndRotation(home, facing);
            foreach (var s in springs) s.Init();
            if (cloak) cloak.Init();
        }

        /// <summary>Right arm raised forward, the sword out of the sheath and angled up in the fist.</summary>
        static void PoseDrawn(Transform proselyte, bool drawn)
        {
            var arm = proselyte.Find("Torso/ArmR");
            arm.localRotation = drawn ? Quaternion.Euler(-48f, -12f, 7f) : Quaternion.Euler(0f, 0f, 7f);
            var sword = arm.Find("DrawnSword");
            var dir = Quaternion.Inverse(arm.localRotation) * new Vector3(-0.2f, 0.42f, 0.88f).normalized;
            sword.localRotation = Quaternion.FromToRotation(Vector3.down, dir);
            sword.localPosition = new Vector3(0f, -0.62f, 0.01f) + sword.localRotation * new Vector3(0f, 0.07f, 0f);
            sword.gameObject.SetActive(drawn);
            Deep(proselyte, "SheathedSword").gameObject.SetActive(!drawn);
        }

        // ---------------------------------------------------------------- building
        /// <summary>Three storeys of Backstreets: a shuttered shop, lit and dark windows, a balcony with laundry,
        /// AC units, a drainpipe, a hanging sign and a water tank. Chunky, every detail a separate shape.</summary>
        static void BuildBuilding(Vector3 pos)
        {
            var b = new GameObject("Building").transform;
            b.position = pos;
            const float W = 7f, D = 5f, H = 9.6f;
            Material concrete = Mat("M_Concrete"), dark = Mat("M_ConcreteDark"), trim = Mat("M_Trim"), metal = Mat("M_Metal");

            Cube("Block", b, concrete, new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, D));
            Cube("Plinth", b, dark, new Vector3(0f, 0.3f, 0f), new Vector3(W + 0.1f, 0.6f, D + 0.1f));
            foreach (float y in new[] { 3.2f, 6.4f })
                Cube("Ledge", b, trim, new Vector3(0f, y, 0f), new Vector3(W + 0.3f, 0.18f, D + 0.3f));
            Cube("Parapet", b, dark, new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 0.2f, 0.5f, D + 0.2f));

            float front = -D * 0.5f;
            // Shop: roller shutter with ribs, a slanted awning, a lit doorway.
            Cube("Shutter", b, Mat("M_Shutter"), new Vector3(-1.2f, 1.35f, front - 0.02f), new Vector3(3.4f, 2.4f, 0.08f));
            for (int i = 0; i < 8; i++)
                Cube("Rib", b, metal, new Vector3(-1.2f, 0.35f + i * 0.3f, front - 0.07f), new Vector3(3.4f, 0.05f, 0.04f));
            Cube("ShutterBox", b, metal, new Vector3(-1.2f, 2.68f, front - 0.15f), new Vector3(3.6f, 0.3f, 0.3f));
            Cube("Awning", b, Mat("M_ThumbCrimson"), new Vector3(-1.2f, 2.95f, front - 0.6f), new Vector3(3.9f, 0.08f, 1.2f), new Vector3(-16f, 0f, 0f));
            Cube("Door", b, Mat("M_WindowWarm"), new Vector3(2.2f, 1.2f, front - 0.01f), new Vector3(1.1f, 2.2f, 0.06f));
            Cube("DoorFrame", b, trim, new Vector3(2.2f, 2.38f, front - 0.06f), new Vector3(1.35f, 0.16f, 0.12f));

            // Upper floors: framed windows, two lit, one with a teal TV glow, the rest dark.
            string[] glass = { "M_WindowWarm", "M_Shutter", "M_Shutter", "M_WindowTeal", "M_Shutter", "M_WindowWarm" };
            int n = 0;
            foreach (float y in new[] { 4.7f, 7.9f })
            foreach (float x in new[] { -2.3f, 0f, 2.3f })
            {
                Cube("Window", b, Mat(glass[n++]), new Vector3(x, y, front - 0.01f), new Vector3(1.1f, 1.5f, 0.05f));
                Cube("Sill", b, trim, new Vector3(x, y - 0.82f, front - 0.1f), new Vector3(1.35f, 0.1f, 0.22f));
                Cube("Lintel", b, trim, new Vector3(x, y + 0.82f, front - 0.06f), new Vector3(1.3f, 0.12f, 0.14f));
                Cube("Mullion", b, trim, new Vector3(x, y, front - 0.04f), new Vector3(0.06f, 1.5f, 0.05f));
            }

            // Balcony on the second floor with railings and a laundry line.
            Cube("Balcony", b, dark, new Vector3(2.3f, 3.75f, front - 0.55f), new Vector3(2.2f, 0.16f, 1.1f));
            for (int i = 0; i <= 8; i++)
                Cube("Rail", b, metal, new Vector3(1.25f + i * 0.26f, 4.15f, front - 1.07f), new Vector3(0.035f, 0.8f, 0.035f));
            Cube("RailTop", b, metal, new Vector3(2.3f, 4.56f, front - 1.07f), new Vector3(2.2f, 0.06f, 0.06f));
            Cube("Line", b, trim, new Vector3(2.3f, 5.5f, front - 1.0f), new Vector3(2.1f, 0.02f, 0.02f));
            string[] cloth = { "M_Shawl", "M_Paper", "M_LocalCoat" };
            for (int i = 0; i < 3; i++)
                Cube("Laundry", b, Mat(cloth[i]), new Vector3(1.6f + i * 0.65f, 5.18f - i * 0.05f, front - 1.0f), new Vector3(0.45f, 0.62f + i * 0.08f, 0.03f), new Vector3(0f, 0f, i * 3f - 3f));

            // AC units bolted under windows, a drainpipe, cables over the roof edge.
            foreach (var p in new[] { new Vector3(-2.3f, 6.85f, 0f), new Vector3(0f, 3.75f, 0f) })
            {
                Cube("AC", b, metal, new Vector3(p.x, p.y, front - 0.3f), new Vector3(0.9f, 0.55f, 0.55f));
                Part("Fan", b, Prism(8, 0.2f, 0.2f, 0.03f), dark, new Vector3(p.x, p.y, front - 0.58f), new Vector3(90f, 0f, 0f));
            }
            Part("Drainpipe", b, Prism(6, 0.07f, 0.07f, H + 0.2f), metal, new Vector3(-W * 0.5f + 0.2f, 0f, front - 0.1f));
            for (int i = 0; i < 3; i++)
                Cube("Cable", b, Mat("M_Formal"), new Vector3(1.0f + i * 0.4f, H - 0.6f - i * 0.25f, front - 0.08f), new Vector3(0.025f, 1.6f + i * 0.5f, 0.025f), new Vector3(0f, 0f, 8f - i * 6f));

            // Hanging sign: dark board with a teal neon strip; and a roof water tank on legs.
            Cube("SignArm", b, metal, new Vector3(-3.0f, 5.6f, front - 0.5f), new Vector3(0.06f, 0.06f, 1.0f));
            Cube("Sign", b, trim, new Vector3(-3.0f, 4.9f, front - 0.95f), new Vector3(0.12f, 1.4f, 0.6f));
            Cube("Neon", b, Mat("M_NeonTeal"), new Vector3(-3.0f, 4.9f, front - 0.95f), new Vector3(0.14f, 1.2f, 0.12f));
            var tank = new Vector3(1.8f, H + 0.5f, 0.8f);
            for (int i = 0; i < 4; i++)
                Cube("TankLeg", b, metal, tank + new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.35f, i < 2 ? -0.45f : 0.45f), new Vector3(0.08f, 0.7f, 0.08f));
            Part("Tank", b, Prism(8, 0.75f, 0.75f, 1.2f), Mat("M_Rust"), tank + new Vector3(0f, 0.7f, 0f));
            Part("TankLid", b, Prism(8, 0.75f, 0.2f, 0.3f), Mat("M_Rust"), tank + new Vector3(0f, 1.9f, 0f));
        }

        // ---------------------------------------------------------------- street prop

        static Light lampLight;

        static void BuildLamp(Vector3 pos)
        {
            var l = new GameObject("StreetLamp").transform;
            l.position = pos;
            Material metal = Mat("M_Metal"), dark = Mat("M_Trim");
            Part("Base", l, Prism(6, 0.16f, 0.12f, 0.35f), dark, Vector3.zero);
            Part("Pole", l, Prism(6, 0.07f, 0.055f, 4.3f), metal, new Vector3(0f, 0.35f, 0f));
            Cube("Arm", l, metal, new Vector3(0f, 4.55f, -0.45f), new Vector3(0.07f, 0.07f, 1.0f), new Vector3(-10f, 0f, 0f));
            Part("Head", l, Prism(6, 0.26f, 0.09f, 0.2f), dark, new Vector3(0f, 4.25f, -0.95f));
            Part("Bulb", l, Ball(3, 6, 0.11f), Mat("M_Sodium"), new Vector3(0f, 4.24f, -0.95f));
            Cube("JunctionBox", l, metal, new Vector3(0f, 1.5f, -0.1f), new Vector3(0.22f, 0.34f, 0.12f));
            Cube("Flyer", l, Mat("M_Paper"), new Vector3(0f, 1.95f, -0.075f), new Vector3(0.18f, 0.24f, 0.01f), new Vector3(0f, 0f, 4f));
            Cube("Flyer", l, Mat("M_Paper"), new Vector3(0.05f, 2.2f, -0.072f), new Vector3(0.14f, 0.2f, 0.01f), new Vector3(0f, 0f, -7f));
            Cube("Cable", l, Mat("M_Formal"), new Vector3(0f, 4.4f, 1.6f), new Vector3(0.025f, 0.025f, 3.4f), new Vector3(8f, 0f, 0f));

            lampLight = new GameObject("LampLight").AddComponent<Light>();
            lampLight.transform.SetParent(l, false);
            lampLight.transform.localPosition = new Vector3(0f, 4.05f, -0.95f);
            lampLight.type = LightType.Point;
            lampLight.color = Palette.Sodium;
            lampLight.range = 9f;
            lampLight.intensity = 16f;
            lampLight.shadows = LightShadows.Soft;
            lampLight.enabled = false;
        }

        // ---------------------------------------------------------------- shots

        /// <summary>Renders the sign-off shots to Temp/AssetSamples: overview, the person's four moods, building, lamp at night.</summary>
        public static string Shots()
        {
            if (!File.Exists(ScenePath)) Build();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(ShotDir);
            var sun = GameObject.Find("Sun").GetComponent<Light>();
            lampLight = GameObject.Find("LampLight").GetComponent<Light>();
            var face = GameObject.Find("Hwan").GetComponentInChildren<FaceDecal>();
            Afternoon(sun);
            lampLight.enabled = false;

            Shot("warmup", new Vector3(0f, 2f, -8f), Vector3.zero, 50f); // the first render after opening comes out blank
            File.Delete($"{ShotDir}/warmup.png");
            Shot("overview", new Vector3(-6.5f, 2.6f, -9.5f), new Vector3(0f, 3.2f, 1f), 50f);
            Shot("building", new Vector3(5.5f, 3.2f, -9f), new Vector3(1.2f, 4.8f, 1f), 50f);
            string[] moods = { "neutral", "smile", "scared", "sad", "closed", "stern", "worried" };
            var hwan = GameObject.Find("Hwan").transform;
            var headPos = hwan.position + Vector3.up * 1.64f;
            var front = hwan.forward;
            for (int i = 0; i < moods.Length; i++)
            {
                face.SetMood((FaceMood)i);
                Shot("person_" + moods[i], headPos + front * 1.4f + hwan.right * 0.45f + Vector3.up * 0.05f, headPos + Vector3.down * 0.12f, 35f);
            }
            face.SetMood(FaceMood.Neutral);

            var pro = GameObject.Find("Proselyte").transform;
            var proHead = pro.position + Vector3.up * 1.64f;
            PoseDrawn(pro, false);
            Shot("proselyte_full", pro.position + pro.forward * 3.0f - pro.right * 0.9f + Vector3.up * 1.15f, pro.position + Vector3.up * 0.95f, 40f);
            Shot("proselyte_face", proHead + pro.forward * 1.2f + pro.right * 0.4f + Vector3.up * 0.05f, proHead + Vector3.down * 0.1f, 35f);
            Shot("proselyte_back", pro.position - pro.forward * 2.6f - pro.right * 1.7f + Vector3.up * 1.3f, pro.position + Vector3.up * 0.95f, 40f);
            Shot("proselyte_hip", pro.position + pro.forward * 1.0f - pro.right * 1.3f + Vector3.up * 1.0f, pro.position + Vector3.up * 0.8f - pro.right * 0.25f, 40f);
            PoseDrawn(pro, true);
            var sway = pro.GetComponentInChildren<CloakSway>();
            sway.Init();
            for (int i = 0; i < 120; i++) sway.Simulate(1f / 60f);
            BakedShot(pro, "proselyte_drawn", pro.position + pro.forward * 3.0f + pro.right * 1.1f + Vector3.up * 1.2f, pro.position + Vector3.up * 1.05f, 40f);
            PoseDrawn(pro, false);
            CloakMotion(pro);
            Shot("person_full", hwan.position + front * 3.2f + hwan.right * 1.2f + Vector3.up * 1.2f, hwan.position + Vector3.up * 0.95f, 40f);

            sun.intensity = 0.05f;
            sun.color = Palette.Moon;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            lampLight.enabled = true;
            Shot("lamp_night", new Vector3(-7f, 1.8f, -8f), new Vector3(-2.5f, 2.3f, -1f), 50f);
            Afternoon(sun);
            lampLight.enabled = false;
            return "Shots in " + ShotDir;
        }

        /// <summary>Steps the cloak by hand while the Proselyte runs, stops and turns, with a shot of each.</summary>
        static void CloakMotion(Transform pro)
        {
            var sway = pro.GetComponentInChildren<CloakSway>();
            Vector3 home = pro.position;
            Quaternion facing = pro.rotation;
            sway.Init();
            for (int i = 0; i < 50; i++) Settle(sway, pro, pro.forward * 4.5f);
            BakedShot(pro, "cloak_run", pro.position + pro.right * 2.8f - pro.forward * 0.2f + Vector3.up * 1.2f, pro.position + Vector3.up * 1.1f, 40f);
            for (int i = 0; i < 9; i++) Settle(sway, pro, Vector3.zero);
            BakedShot(pro, "cloak_stop", pro.position + pro.right * 2.8f - pro.forward * 0.2f + Vector3.up * 1.2f, pro.position + Vector3.up * 1.1f, 40f);
            for (int i = 0; i < 90; i++) Settle(sway, pro, Vector3.zero);
            for (int i = 0; i < 24; i++)
            {
                pro.Rotate(0f, 5f, 0f);
                Settle(sway, pro, Vector3.zero);
            }
            BakedShot(pro, "cloak_turn", pro.position + pro.forward * 2.4f + pro.right * 0.8f + Vector3.up * 1.4f, pro.position + Vector3.up * 1.1f, 40f);
            pro.SetPositionAndRotation(home, facing);
            sway.Init();
        }

        /// <summary>Editor renders reuse the last skinning, so the swung cloak is baked into a plain mesh for the shot.</summary>
        static void BakedShot(Transform who, string name, Vector3 from, Vector3 to, float fov, int width = 1600, int height = 900)
        {
            // Skinned meshes don't follow their bones in an Edit-mode still, so each is baked into the pose first.
            var stand = new List<(SkinnedMeshRenderer skin, GameObject go, Mesh baked)>();
            foreach (var skin in who.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var go = new GameObject("Baked" + skin.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                go.GetComponent<MeshFilter>().sharedMesh = baked;
                go.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
                stand.Add((skin, go, baked));
            }
            Shot(name, from, to, fov, width, height);
            foreach (var (skin, go, baked) in stand)
            {
                skin.enabled = true;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(baked);
            }
        }

        static void Settle(CloakSway sway, Transform who, Vector3 velocity)
        {
            who.position += velocity / 60f;
            sway.Simulate(1f / 60f);
        }

        static void Shot(string name, Vector3 from, Vector3 to, float fov, int width = 1600, int height = 900, Quaternion? rotation = null)
        {
            var go = new GameObject("ShotCamera");
            var cam = go.AddComponent<Camera>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyAfternoon;
            if (RenderSettings.ambientSkyColor == Palette.AmbientSky) cam.backgroundColor = Palette.NightSky;
            go.transform.position = from;
            if (rotation.HasValue) go.transform.rotation = rotation.Value;
            else go.transform.LookAt(to);
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            if (width < 1000) File.WriteAllBytes($"{ShotDir}/{name}.jpg", tex.EncodeToJPG(80));
            else File.WriteAllBytes($"{ShotDir}/{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
