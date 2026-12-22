using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Builds the Day 1 graybox hub (about 120 × 80 m of Backstreets) as Assets/_Prescript/Scenes/Hub.unity:
    /// streets, blocks, the six areas, lights, rain, the blindfold volume, the player, UI and Prescript 1.
    /// Re-running it regenerates the scene from scratch, so hand edits to Hub.unity are lost.
    /// </summary>
    public static class PrescriptHubBuilder
    {
        const string Root = "Assets/_Prescript";
        const string ScenePath = Root + "/Scenes/Hub.unity";
        const string MatDir = Root + "/Materials";
        const string DataDir = Root + "/Data";
        const string SettingsDir = Root + "/Settings";

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static System.Random rng;
        static int windowCount, buildingCount;

        // ---------------------------------------------------------------- entry points

        [MenuItem("Prescript/Build Graybox Hub", priority = 0)]
        static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Build Graybox Hub",
                    "This regenerates " + ScenePath + " from scratch. Hand edits to that scene will be lost.", "Build", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Build());
        }

        [MenuItem("Prescript/Open Hub Scene", priority = 1)]
        static void OpenHub() => EditorSceneManager.OpenScene(ScenePath);

        public static string Build()
        {
            rng = new System.Random(1213);
            windowCount = buildingCount = facadeCount = 0;
            if (AssetDatabase.IsValidFolder("Assets/_Prescript/Meshes/Facades")) AssetDatabase.DeleteAsset("Assets/_Prescript/Meshes/Facades");
            if (AssetDatabase.IsValidFolder("Assets/_Prescript/Meshes/Props")) AssetDatabase.DeleteAsset("Assets/_Prescript/Meshes/Props");
            foreach (var guid in AssetDatabase.FindAssets("Hub_ t:Mesh", new[] { "Assets/_Prescript/Meshes/Bodies" })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            Mats.Clear();
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);
            EnsureFolder(DataDir);
            EnsureFolder(SettingsDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureOutline();
            CreateMaterials();
            var sun = SetupLighting();

            var env = new GameObject("Environment").transform;
            BuildGround(env);
            BuildBlocks(env);
            BuildAlley(env);
            var intersection = BuildIntersection(env);
            var bakery = BuildBakery(env);
            var yard = BuildScrapyard(env);
            var thumb = BuildThumbStreet(env);
            BuildUnderpass(env);
            BuildPassageAndWashing(env);
            BuildStreetLights(env);

            var player = BuildPlayer(out var cam, out var arms, out var input, out var interactor);
            var familia = BuildFamilia();
            var staging = BuildStaging(player, familia, bakery);
            var walkers = BuildBreadStreet(env);
            BuildStreetLife(env);
            var volumes = BuildVolumes(cam, out var blindfold, out var hitVolume);
            var timeOfDay = BuildTimeOfDay(env, sun, cam);
            var rain = BuildRain(player.transform);
            var weather = BuildWeather(env, rain, timeOfDay);
            Wire(thumb.territory, "weather", weather);
            var thread = BuildThread(cam.transform);
            var ui = BuildUI(input, player, hitVolume, out var slip, out var shell, out var fx);
            var night = BuildNight(new NightRefs
            {
                player = player, arms = arms, input = input, interactor = interactor, slip = slip, shell = shell,
                thread = thread, blindfold = blindfold, weather = weather, timeOfDay = timeOfDay,
                intersection = intersection, bakery = bakery, walkers = walkers, yard = yard,
                thumb = thumb, familia = familia, staging = staging, fx = fx, sun = sun,
            });

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            return $"Prescript hub built: {ScenePath} ({buildingCount} buildings, {windowCount} lit windows).";
        }

        // ---------------------------------------------------------------- materials and lighting

        /// <summary>Every opaque surface is cel shaded (art bible). It takes URP Lit's properties, so weather still wets the streets.</summary>
        static Shader LitShader => FindShader("Prescript/Toon");

        /// <summary>
        /// Thin ink outlines over the whole frame: a Full Screen Pass on the PC renderer, before post-processing,
        /// reading depth and normals. Added once and kept; rebuilding the hub only refreshes its material.
        /// </summary>
        static void EnsureOutline()
        {
            const string rendererPath = "Assets/Settings/PC_Renderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (!renderer) throw new InvalidOperationException("Renderer not found: " + rendererPath);

            string matPath = $"{MatDir}/M_Outline.mat";
            var shader = FindShader("Prescript/Outline");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);

            var feature = renderer.rendererFeatures.Find(f => f is FullScreenPassRendererFeature && f.name == "Outline") as FullScreenPassRendererFeature;
            if (!feature)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = "Outline";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                var so = new SerializedObject(renderer);
                so.FindProperty("m_RendererFeatureMap").arraySize = renderer.rendererFeatures.Count;
                so.ApplyModifiedPropertiesWithoutUndo();
                long localId = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id) ? id : 0;
                so.Update();
                so.FindProperty("m_RendererFeatureMap").GetArrayElementAtIndex(renderer.rendererFeatures.Count - 1).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.passMaterial = mat;
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            feature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Color;
            feature.fetchColorBuffer = true;
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
        }

        static Shader FindShader(string name)
        {
            var s = Shader.Find(name);
            if (!s) throw new InvalidOperationException("Shader not found: " + name);
            return s;
        }

        static readonly HashSet<string> WetGround = new() { "M_Asphalt", "M_AsphaltWorn", "M_Sidewalk", "M_Puddle" };

        static Material Mat(string name, Color color, float smoothness = 0.2f, Color? emission = null, float metallic = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            // The ground keeps the toon shader, whose gloss the rain wets; everything else is painted.
            bool painted = !WetGround.Contains(name);
            var shader = painted ? FindShader("ToonShade/Stylized") : LitShader;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            if (painted)
            {
                LowPoly.Painted(m, color, emission ?? Color.black, false);
                Mats[name] = m;
                return m;
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Palette.Unlit);
            }
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        static Material UnlitMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var shader = FindShader("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        static Material RainMat()
        {
            string path = $"{MatDir}/M_Rain.mat";
            var shader = FindShader("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", Palette.WithAlpha(Palette.CloakWhite, 0.22f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material M(string name) => Mats[name];

        internal static void CreateMaterials()
        {
            Mat("M_Asphalt", Palette.Asphalt, 0.72f);
            Mat("M_AsphaltWorn", Palette.AsphaltWorn, 0.6f);
            Mat("M_Puddle", Palette.Shadow, 0.95f);
            Mat("M_Sidewalk", Palette.Sidewalk, 0.45f);
            Mat("M_Concrete", Palette.Concrete, 0.25f);
            Mat("M_ConcreteDark", Palette.ConcreteDark, 0.25f);
            Mat("M_Brick", Palette.Brick, 0.2f);
            Mat("M_Trim", Palette.Trim, 0.3f);
            Mat("M_Metal", Palette.Metal, 0.5f, null, 0.6f);
            Mat("M_Steel", Palette.Steel, 0.75f, null, 0.7f);
            Mat("M_Rust", Palette.Rust, 0.25f, null, 0.3f);
            Mat("M_HairSilver", Palette.HairSilver, 0.35f);
            Mat("M_Shutter", Palette.Metal, 0.35f, null, 0.4f);
            Mat("M_WindowWarm", Palette.Glass, 0.9f, Palette.HDR(Palette.WindowWarm, 1.1f));
            Mat("M_WindowTeal", Palette.Glass, 0.9f, Palette.HDR(Palette.NeonTeal, 0.9f));
            Mat("M_NeonTeal", Palette.Glass, 0.5f, Palette.HDR(Palette.NeonTeal, 2.2f));
            Mat("M_NeonRose", Palette.Glass, 0.5f, Palette.HDR(Palette.NeonRose, 2.0f));
            // The lantern mural at the crossing: paint, not light. Only a faint lift so it reads at night.
            Mat("M_ThumbLantern", Palette.SignalRed, 0.3f, Palette.HDR(Palette.SignalRed, 1.4f));
            Mat("M_MuralNight", new Color(0.16f, 0.2f, 0.3f), 0.1f);
            Mat("M_MuralRoof", new Color(0.33f, 0.24f, 0.22f), 0.1f);
            Mat("M_MuralHalo", new Color(0.62f, 0.52f, 0.3f), 0.1f, Palette.HDR(Palette.Gold, 0.08f));
            Mat("M_MuralLantern", new Color(0.86f, 0.46f, 0.2f), 0.1f, Palette.HDR(Palette.SignalAmber, 0.25f));
            Mat("M_Sodium", Palette.Sodium, 0.5f, Palette.HDR(Palette.Sodium, 3f));
            Mat("M_BakeryGlow", Palette.Glass, 0.9f, Palette.HDR(Palette.BakeryWarm, 1.1f));
            Mat("M_Lamp", Palette.Shadow, 0.6f, Palette.Unlit);
            Mat("M_Cloak", Palette.CloakWhite, 0.25f);
            Mat("M_Formal", Palette.FormalBlack, 0.3f);
            Mat("M_Skin", Palette.Skin, 0.35f);
            Mat("M_GoldTrim", Palette.Gold, 0.6f, Palette.HDR(Palette.Gold, 0.5f), 0.7f);
            Mat("M_LocalCoat", Palette.LocalCoat, 0.2f);
            Mat("M_LocalCoatAlt", Palette.LocalCoatAlt, 0.2f);
            Mat("M_ThumbUniform", Palette.ThumbUniform, 0.25f);
            Mat("M_ThumbCrimson", Palette.ThumbCrimson, 0.2f);
            Mat("M_Apron", Palette.Apron, 0.2f);
            Mat("M_Bread", Palette.Bread, 0.3f);
            Mat("M_Bronze", Palette.Bronze, 0.5f, null, 0.8f);
            Mat("M_Wood", Palette.Rust, 0.3f);
            Mat("M_Dog", Palette.DogCoat, 0.15f);
            Mat("M_Shawl", Palette.Shawl, 0.15f);
            Mat("M_Paper", Palette.Paper, 0.2f);
            Mat("M_SlipPaper", Palette.Paper, 0.2f, Palette.Unlit);
            UnlitMat("M_GoldThread", Palette.HDR(Palette.Gold, 2.2f));
        }

        static Light SetupLighting()
        {
            string lsPath = SettingsDir + "/HubLighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (!ls)
            {
                ls = new LightingSettings { name = "HubLighting" };
                AssetDatabase.CreateAsset(ls, lsPath);
            }
            ls.bakedGI = false;
            ls.realtimeGI = false;
            Lightmapping.lightingSettings = ls;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Afternoon values for the editor view; TimeOfDay owns these at runtime.
            var day = AfternoonPreset();
            RenderSettings.ambientSkyColor = day.ambientSky;
            RenderSettings.ambientEquatorColor = day.ambientEquator;
            RenderSettings.ambientGroundColor = day.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = day.fogColor;
            RenderSettings.fogDensity = day.fogDensity;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = day.sunColor;
            sun.intensity = day.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(day.sunAngles.x, day.sunAngles.y, 0f);
            RenderSettings.sun = sun;
            return sun;
        }

        static TimeOfDay.Preset AfternoonPreset() => new TimeOfDay.Preset
        {
            phase = DayPhase.Afternoon, sunColor = Palette.SunAfternoon, sunIntensity = 2.1f, sunAngles = new Vector2(48f, -40f),
            ambientSky = Palette.AmbientSkyDay, ambientEquator = Palette.AmbientEquatorDay, ambientGround = Palette.AmbientGroundDay,
            fogColor = Palette.FogAfternoon, fogDensity = 0.010f, sky = Palette.SkyAfternoon, lamps = 0f, windows = 0.08f,
        };

        static TimeOfDay.Preset[] DayPresets() => new[]
        {
            AfternoonPreset(),
            new TimeOfDay.Preset
            {
                phase = DayPhase.GoldenHour, sunColor = Palette.SunGolden, sunIntensity = 1.8f, sunAngles = new Vector2(15f, -72f),
                ambientSky = Palette.AmbientSkyGolden, ambientEquator = Palette.AmbientEquatorGolden, ambientGround = Palette.AmbientGroundGolden,
                fogColor = Palette.FogGolden, fogDensity = 0.012f, sky = Palette.SkyGolden, lamps = 0f, windows = 0.3f,
            },
            new TimeOfDay.Preset
            {
                phase = DayPhase.Dusk, sunColor = Palette.SunDusk, sunIntensity = 0.4f, sunAngles = new Vector2(5f, -95f),
                ambientSky = Palette.AmbientSkyDusk, ambientEquator = Palette.AmbientEquatorDusk, ambientGround = Palette.AmbientGroundDusk,
                fogColor = Palette.FogDusk, fogDensity = 0.02f, sky = Palette.SkyDusk, lamps = 0.75f, windows = 0.8f,
            },
            new TimeOfDay.Preset
            {
                phase = DayPhase.Night, sunColor = Palette.Moon, sunIntensity = 0.42f, sunAngles = new Vector2(50f, -35f),
                ambientSky = Palette.AmbientSky, ambientEquator = Palette.AmbientEquator, ambientGround = Palette.AmbientGround,
                fogColor = Palette.Fog, fogDensity = 0.02f, sky = Palette.NightSky, lamps = 1f, windows = 1f,
            },
        };

        static TimeOfDay BuildTimeOfDay(Transform env, Light sun, Camera cam)
        {
            var go = new GameObject("TimeOfDay");
            var tod = go.AddComponent<TimeOfDay>();
            tod.presets = DayPresets();
            var lamps = new List<Light>();
            foreach (var l in env.GetComponentsInChildren<Light>(true))
                if (l.name == "Sodium" || l.name == "WallLampLight") lamps.Add(l);
            tod.lamps = lamps.ToArray();
            var lampMats = new HashSet<Material> { M("M_Sodium") };
            var windowMats = new HashSet<Material> { M("M_WindowWarm"), M("M_WindowTeal"), M("M_NeonTeal"), M("M_NeonRose") };
            var lampGlows = new List<Renderer>();
            var windowGlows = new List<Renderer>();
            var lampSlots = new List<int>();
            var windowSlots = new List<int>();
            // Every glowing slot, so the Maya models' windows and lamp glass come on at dusk like the rest.
            foreach (var r in env.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    int slot = mats.Length == 1 ? -1 : i;
                    if (lampMats.Contains(mats[i])) { lampGlows.Add(r); lampSlots.Add(slot); }
                    else if (windowMats.Contains(mats[i])) { windowGlows.Add(r); windowSlots.Add(slot); }
                }
            }
            windowCount = windowGlows.Count;
            tod.lampGlows = lampGlows.ToArray();
            tod.windowGlows = windowGlows.ToArray();
            tod.lampGlowSlots = lampSlots.ToArray();
            tod.windowGlowSlots = windowSlots.ToArray();
            Wire(tod, "sun", sun);
            Wire(tod, "cam", cam);
            return tod;
        }

        // ---------------------------------------------------------------- geometry helpers

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler = default, bool collider = true, bool isStatic = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            // Faceted stand-ins for Unity's smooth primitives, same size and pivot, so props read low-poly.
            var faceted = type switch
            {
                PrimitiveType.Cylinder => LowPoly.Lathe(8, 1f, 22.5f, false, new Vector2(-1f, 0.5f), new Vector2(1f, 0.5f)),
                PrimitiveType.Sphere => LowPoly.Ball(4, 8, 0.5f),
                PrimitiveType.Capsule => LowPoly.Lathe(8, 1f, 22.5f, false, new Vector2(-1f, 0f), new Vector2(-0.86f, 0.3f), new Vector2(-0.55f, 0.5f),
                    new Vector2(0.55f, 0.5f), new Vector2(0.86f, 0.3f), new Vector2(1f, 0f)),
                _ => null,
            };
            if (faceted) go.GetComponent<MeshFilter>().sharedMesh = faceted;
            var col = go.GetComponent<Collider>();
            if (!collider) Object.DestroyImmediate(col);
            else if (type == PrimitiveType.Cylinder)
            {
                // A scaled cylinder's capsule collider lies about its shape: use a box.
                Object.DestroyImmediate(col);
                go.AddComponent<BoxCollider>();
            }
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true, Vector3 euler = default, bool isStatic = true) =>
            Prim(PrimitiveType.Cube, name, parent, center, size, mat, euler, collider, isStatic);

        /// <summary>Axis-aligned box from world extents.</summary>
        static GameObject Rect(string name, Transform parent, float x0, float x1, float z0, float z1, float y0, float y1, Material mat, bool collider = true) =>
            Box(name, parent, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), mat, collider);

        static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static bool Chance(float p) => rng.NextDouble() < p;

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ---------------------------------------------------------------- ground and blocks

        static void BuildGround(Transform env)
        {
            var g = Group("Ground", env);
            for (int x = -20; x < 140; x += 20)
            for (int z = -20; z < 106; z += 20)
            {
                var mat = Chance(0.35f) ? M("M_AsphaltWorn") : M("M_Asphalt");
                Rect($"Asphalt_{x}_{z}", g, x, x + 20, z, Mathf.Min(z + 20, 106), -1f, 0f, mat);
            }
            // Puddles: black mirrors for the sodium light.
            var puddles = new[] { new Vector3(25, 0, -2), new Vector3(42, 0, 9), new Vector3(60, 0, 7), new Vector3(11, 0, 30),
                new Vector3(9, 0, 55), new Vector3(33, 0, 71), new Vector3(78, 0, 69), new Vector3(110, 0, 30), new Vector3(61, 0, 44) };
            foreach (var p in puddles)
                Prim(PrimitiveType.Cylinder, "Puddle", g, p + Vector3.up * 0.005f, new Vector3(Range(1.6f, 3.2f), 0.005f, Range(1.2f, 2.4f)),
                    M("M_Puddle"), new Vector3(0, Range(0, 180), 0), collider: false);
        }

        struct Block
        {
            public string name;
            public float x0, x1, z0, z1;
            public bool north, south, east, west; // street-facing sides
            public int cellsX, cellsZ;
            public float minH, maxH;
        }

        static void BuildBlocks(Transform env)
        {
            var blocks = Group("Blocks", env);
            var list = new[]
            {
                // The middle blocks, cut by two crooked alleys: the gutter alley from the middle street west to the
                // bakery's street, and the pipe alley from the crossing's avenue north to the yard street.
                new Block { name = "Central_W_South", x0 = 16, x1 = 54, z0 = 16, z1 = 30, cellsX = 4, cellsZ = 1, minH = 8, maxH = 20 },
                new Block { name = "Central_W_East", x0 = 36, x1 = 54, z0 = 34, z1 = 64, cellsX = 2, cellsZ = 3, minH = 8, maxH = 20 },
                new Block { name = "Central_W_Mid", x0 = 16, x1 = 32, z0 = 30, z1 = 48, cellsX = 2, cellsZ = 2, minH = 8, maxH = 20 },
                new Block { name = "Central_W_North", x0 = 16, x1 = 36, z0 = 52, z1 = 64, cellsX = 2, cellsZ = 1, minH = 8, maxH = 20 },
                new Block { name = "Central_E_SW", x0 = 66, x1 = 80, z0 = 16, z1 = 42, cellsX = 1, cellsZ = 3, minH = 8, maxH = 20 },
                new Block { name = "Central_E_NW", x0 = 66, x1 = 88, z0 = 42, z1 = 64, cellsX = 2, cellsZ = 2, minH = 8, maxH = 20 },
                new Block { name = "Central_E_SE", x0 = 84, x1 = 104, z0 = 16, z1 = 38, cellsX = 2, cellsZ = 2, minH = 8, maxH = 20 },
                new Block { name = "Central_E_NE", x0 = 92, x1 = 104, z0 = 38, z1 = 64, cellsX = 1, cellsZ = 3, minH = 8, maxH = 20 },
                new Block { name = "South_West", x0 = -14, x1 = 22, z0 = -14, z1 = 4, north = true, cellsX = 3, cellsZ = 1, minH = 10, maxH = 18 },
                new Block { name = "South_East", x0 = 28, x1 = 134, z0 = -14, z1 = 4, north = true, cellsX = 9, cellsZ = 1, minH = 9, maxH = 22 },
                new Block { name = "West_South", x0 = -14, x1 = 4, z0 = 4, z1 = 34, east = true, cellsX = 1, cellsZ = 3, minH = 9, maxH = 18 },
                new Block { name = "West_North", x0 = -14, x1 = 4, z0 = 46, z1 = 76, east = true, cellsX = 1, cellsZ = 3, minH = 9, maxH = 18 },
                new Block { name = "North_West", x0 = -14, x1 = 18, z0 = 76, z1 = 94, south = true, cellsX = 3, cellsZ = 1, minH = 10, maxH = 20 },
                new Block { name = "North_East", x0 = 52, x1 = 134, z0 = 76, z1 = 94, south = true, cellsX = 7, cellsZ = 1, minH = 8, maxH = 16 },
                new Block { name = "East_ThumbSide", x0 = 116, x1 = 134, z0 = 4, z1 = 66, west = true, cellsX = 1, cellsZ = 5, minH = 10, maxH = 20 },
            };
            BlockRects.Clear();
            foreach (var b in list) BlockRects.Add(new Vector4(b.x0, b.x1, b.z0, b.z1));
            // Built areas no building should face: the bakery, the yard and its tower, the underpass.
            Taken.Clear();
            Taken.AddRange(new[] { new Vector4(-14, 4, 34, 46), new Vector4(18, 52, 76, 104), new Vector4(52, 60, 94, 104), new Vector4(116, 138, 62, 78) });
            BuildLanes();
            foreach (var b in list) BuildBlock(b, blocks);

            // Sidewalks (0.15 m curbs) along every street face.
            var walks = Group("Sidewalks", env);
            foreach (var b in list.Where(b => b.name.StartsWith("Central")))
                Rect("Walk_" + b.name, walks, b.x0 - 2f, b.x1 + 2f, b.z0 - 2f, b.z1 + 2f, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_South_W", walks, 4, 22, 4, 6, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_South_E", walks, 28, 116, 4, 6, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_West", walks, 4, 6, 6, 74, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_North_W", walks, 4, 18, 74, 76, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_North_E", walks, 52, 116, 74, 76, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_East", walks, 114, 116, 6, 66, 0, 0.15f, M("M_Sidewalk"));
        }

        // ---------------------------------------------------------------- winding streets

        static readonly List<Vector4> BlockRects = new(); // x0, x1, z0, z1
        static readonly List<Vector4> Taken = new();      // other built areas, same layout

        /// <summary>Open ground a building front can face: inside the map, outside every block and built area.</summary>
        static bool Open(Vector2 p)
        {
            if (p.x < -14f || p.x > 134f || p.y < -14f || p.y > 94f) return false;
            foreach (var r in BlockRects.Concat(Taken))
                if (p.x > r.x + 0.05f && p.x < r.y - 0.05f && p.y > r.z + 0.05f && p.y < r.w - 0.05f) return false;
            return true;
        }

        /// <summary>True when most of a block side, from a to b, looks out on open ground just beyond it along n.</summary>
        static bool Faces(Vector2 a, Vector2 b, Vector2 n)
        {
            int open = 0;
            foreach (float k in new[] { 0.2f, 0.5f, 0.8f })
                if (Open(Vector2.Lerp(a, b, k) + n * 1.0f)) open++;
            return open >= 2;
        }

        /// <summary>The painted Maya buildings (Art/Maya/build_backstreet.py): name, width and depth of the main block.</summary>
        static readonly (string name, float w, float d)[] Houses =
        {
            ("Shophouse", 5.2f, 6f), ("Tenement", 10f, 7f), ("Workshop", 9f, 8f), ("BrickWalkup", 7f, 6.5f), ("Stacked", 6f, 6f),
            ("CornerBar", 8f, 8f), ("Kiosk", 4.5f, 4.5f), ("Bathhouse", 8f, 8f), ("Clinic", 6.5f, 7f), ("Stepped", 9f, 7f),
        };

        /// <summary>How far a front from p0 to p1 can come out along n before its clutter (1.4 m of it) meets a lane.</summary>
        static float Clearance(Vector2 p0, Vector2 p1, Vector2 n)
        {
            var t = p1 - p0;
            float len = t.magnitude;
            t /= len;
            float best = 99f;
            foreach (var (a, b, r) in Lanes)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.3f));
                for (int k = 0; k <= steps; k++)
                {
                    var rel = Vector2.Lerp(a, b, k / (float)steps) - p0;
                    float u = Vector2.Dot(rel, t), v = Vector2.Dot(rel, n);
                    if (u < -r || u > len + r || v < -1f) continue;
                    best = Mathf.Min(best, v - r);
                }
            }
            return best;
        }

        /// <summary>
        /// Lines a block side with the Maya buildings, shoulder to shoulder, each a prefab instance stepped a little in
        /// or out of the line and turned a degree or two, so the street wanders. Never next to a twin, scaled along the
        /// street so the row fills the side exactly; the clutter in front of each one stays off everybody's paths.
        /// </summary>
        static void FillFace(Transform root, Vector3 baseCenter, Vector3 normal, float width)
        {
            if (width < 3.6f) return;
            var picks = new List<int>();
            float sum = 0f;
            for (int tries = 0; tries < 40; tries++)
            {
                picks.Clear();
                sum = 0f;
                while (sum < width - 2.5f)
                {
                    int i = rng.Next(Houses.Length);
                    if (picks.Count > 0 && picks[^1] == i) continue;
                    picks.Add(i);
                    sum += Houses[i].w;
                }
                float s = width / sum;
                if (s >= 0.82f && s <= 1.22f) break;
            }
            float scale = Mathf.Clamp(width / sum, 0.7f, 1.4f);
            var along = Vector3.Cross(Vector3.up, normal).normalized;
            var n2 = new Vector2(normal.x, normal.z);
            float x = -width * 0.5f;
            foreach (int i in picks)
            {
                var (name, w, d) = Houses[i];
                float ww = w * scale;
                var mid = baseCenter + along * (x + ww * 0.5f);
                x += ww;
                var m2 = new Vector2(mid.x, mid.z);
                var a2 = new Vector2(along.x, along.z) * (ww * 0.5f);
                float clear = Clearance(m2 - a2, m2 + a2, n2);
                float jut = clear < 1.8f ? 0f : Mathf.Clamp(Mathf.Min(Range(-0.9f, 1.8f), clear - 1.4f), -0.9f, 2.2f);
                var rot = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, Range(-3f, 3f), 0f);
                var centre = mid + normal * (jut - d * 0.5f);
                const string dir = "Assets/_Prescript/Models/Buildings/";
                var go = LowPoly.MayaProp(root, name, dir + name + ".fbx", new Vector3(centre.x, 0f, centre.z), rot.eulerAngles.y, $"M_{name}Paint", dir + name + "_Paint.png");
                go.transform.localScale = new Vector3(scale, 1f, 1f);
                float top = 0f;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) top = Mathf.Max(top, mf.sharedMesh.bounds.max.y);
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, top * 0.5f, 0f);
                box.size = new Vector3(w, top, d);
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                buildingCount++;
                // Its footprint and the clutter in front, so people, props and lamps keep off them.
                var front = mid + normal * jut;
                var f2 = new Vector2(front.x, front.z);
                var b2 = new Vector2(normal.x, normal.z);
                Annexes.Add(new[] { f2 - a2 - b2 * d, f2 + a2 - b2 * d, f2 + a2 + b2 * 1.3f, f2 - a2 + b2 * 1.3f });
                for (float o = -ww * 0.5f + 1.2f; o <= ww * 0.5f - 1.2f; o += 3.2f)
                    PropSpots.Add((front + normal * 2.0f + along * o, normal, along));
            }
        }
        static readonly List<(Vector2 a, Vector2 b, float r)> Lanes = new();
        static readonly List<Vector2[]> Annexes = new();
        static readonly List<(Vector3 pos, Vector3 facing, Vector3 along)> PropSpots = new();
        static readonly List<Light> StreetLamps = new();

        /// <summary>
        /// Every line someone has to walk: the locals' errands, Celine's chase, the playtest's routes, the lamps and
        /// the places a Prescript happens. Buildings step out into the street only where they leave these clear.
        /// </summary>
        static void BuildLanes()
        {
            Lanes.Clear();
            Annexes.Clear();
            PropSpots.Clear();
            StreetLamps.Clear();
            void L(float r, params Vector3[] pts)
            {
                if (pts.Length == 1) Lanes.Add((new Vector2(pts[0].x, pts[0].z), new Vector2(pts[0].x, pts[0].z), r));
                for (int i = 1; i < pts.Length; i++) Lanes.Add((new Vector2(pts[i - 1].x, pts[i - 1].z), new Vector2(pts[i].x, pts[i].z), r));
            }
            foreach (var sp in BreadStreetSpecs())
                foreach (var e in sp.errands) L(1.1f, e.points);
            var chase = new[] { V(25, -3), V(25, 10), V(10, 10), V(10, 40), V(10, 70), V(35, 70), V(60, 70), V(110.5f, 70), V(131, 70), V(60, 10), V(110.5f, 10), V(110.5f, 38), V(35, 86) };
            foreach (var (x, y) in new[] { (0, 1), (1, 2), (1, 9), (2, 3), (3, 4), (4, 5), (5, 6), (6, 7), (7, 8), (9, 6), (9, 10), (10, 11), (11, 7), (5, 12) })
                L(1.8f, chase[x], chase[y]);
            L(1.4f, V(6.5f, 40), V(12.8f, 43), V(12.8f, 66.5f), V(22, 68.5f), V(34, 70), V(34.5f, 74.5f));
            L(1.4f, V(6.5f, 40), V(8.8f, 47), V(8.8f, 52.6f));
            L(1.4f, V(12.5f, 40), V(0.4f, 40));
            L(1.2f, V(25, 5.5f), V(25, 2));
            L(9.5f, V(60, 10));                   // the crossing and its bystanders
            L(5.5f, V(8, 40));                    // the bakery's door
            L(5.5f, V(110.5f, 2), V(110.5f, 78)); // the Thumb's street, barricades and all
            L(3.2f, V(25, -14), V(25, 8));        // the back alley
            L(4.5f, V(35, 72));                   // the yard gate
            L(1.2f, V(54, 32), V(34, 32), V(34, 50), V(16, 50));   // the gutter alley
            L(1.2f, V(82, 16), V(82, 40), V(90, 40), V(90, 64));   // the pipe alley
        }

        static float StreetWidth(Vector2 p, Vector2 n)
        {
            for (float s = 0.5f; s < 40f; s += 0.5f)
            {
                var q = p + n * s;
                foreach (var r in BlockRects)
                    if (q.x > r.x + 0.05f && q.x < r.y - 0.05f && q.y > r.z + 0.05f && q.y < r.w - 0.05f) return s;
            }
            return 40f;
        }

        static float PointQuad(Vector2 p, Vector2[] q)
        {
            bool inside = true;
            float best = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = q[i], b = q[(i + 1) % 4];
                if ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x) < 0f) inside = false;
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return inside ? 0f : best;
        }

        /// <summary>How far, up to want, a building can step out of the facade line p0..p1 along n with every lane clear.</summary>
        static float MaxJut(Vector2 p0, Vector2 p1, Vector2 n, float want)
        {
            for (float d = want; d >= 0.6f; d -= 0.25f)
            {
                var t = (p1 - p0).normalized * 0.4f;
                var q = new[] { p0 - t, p1 + t, p1 + t + n * (d + 0.4f), p0 - t + n * (d + 0.4f) };
                if (Vector2.Dot(Vector3.Cross(new Vector3(q[1].x - q[0].x, 0, q[1].y - q[0].y), new Vector3(q[2].x - q[1].x, 0, q[2].y - q[1].y)), Vector2.up) > 0f)
                    System.Array.Reverse(q);
                bool clear = true;
                foreach (var (a, b, r) in Lanes)
                {
                    float len = Vector2.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(len / 0.3f));
                    for (int k = 0; k <= steps && clear; k++)
                        if (PointQuad(Vector2.Lerp(a, b, k / (float)steps), q) < r) clear = false;
                    if (!clear) break;
                }
                if (clear) return d;
            }
            return 0f;
        }

        /// <summary>
        /// A block side that looks onto a street or alley: a row of the Maya buildings (see FillFace). Narrow streets
        /// get cables strung across, and now and then a bridge.
        /// </summary>
        static void StreetFace(Transform root, Vector3 baseCenter, Vector3 normal, float width, float h)
        {
            var c = new Vector2(baseCenter.x, baseCenter.z);
            var n = new Vector2(normal.x, normal.z);
            var t = new Vector2(-n.y, n.x);
            float w = StreetWidth(c + n * 0.05f, n);
            float d = 0f;
            FillFace(root, baseCenter, normal, width);

            // Across narrow streets: sagging cables, and the odd enclosed bridge between the upper floors.
            if (w < 16f && w > 4f)
            {
                var from = baseCenter - normal * 1.5f;   // from inside the fronts, wherever they stand
                float span = w + 3f;
                for (int k = 0, m = Chance(0.5f) ? rng.Next(1, 3) : 0; k < m; k++)
                {
                    float y = Range(5.4f, 7.6f);
                    var mid = from + normal * (span * 0.5f) + t.x * Vector3.right * Range(-1f, 1f) + t.y * Vector3.forward * Range(-1f, 1f);
                    Box("Cable", root, new Vector3(mid.x, y, mid.z), new Vector3(0.035f, 0.035f, span), M("M_Formal"), false, new Vector3(Range(-2f, 2f), Quaternion.LookRotation(normal).eulerAngles.y + Range(-8f, 8f), 0f));
                }
                if (w < 13f && d < 0.6f && h > 9f && Chance(0.1f))
                {
                    var mid = from + normal * (span * 0.5f);
                    var yawB = Quaternion.LookRotation(normal).eulerAngles;
                    Box("Bridge", root, new Vector3(mid.x, 7.4f, mid.z), new Vector3(2.6f, 2.4f, span + 0.4f), M("M_ConcreteDark"), false, yawB);
                    Box("BridgeWindows", root, new Vector3(mid.x, 7.6f, mid.z), new Vector3(2.64f, 0.7f, span * 0.8f), M(Chance(0.5f) ? "M_WindowWarm" : "M_Shutter"), false, yawB);
                    Box("BridgeTrim", root, new Vector3(mid.x, 6.15f, mid.z), new Vector3(2.8f, 0.14f, span + 0.4f), M("M_Trim"), false, yawB);
                }
            }
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        // ---------------------------------------------------------------- street life

        /// <summary>True when a circle of radius r at p keeps clear of every lane and every stepped-out building.</summary>
        static bool Clear(Vector3 p, float r)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var (a, b, lr) in Lanes)
            {
                var ab = b - a;
                float k = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                if (Vector2.Distance(q, a + ab * k) < lr + r) return false;
            }
            foreach (var quad in Annexes)
                if (Mathf.Min(PointQuad(q, quad), PointQuad(q, quad.Reverse().ToArray())) < r) return false;
            return true;
        }

        /// <summary>
        /// Places that belong to a Prescript keep their own people: the bakery street (P2's clue is who carries
        /// what), the crossing, the Thumb's street, the back alley and the yard.
        /// </summary>
        static bool Reserved(Vector3 p) =>
            (p.x < 17.5f && p.z > 5f && p.z < 77f) || p.x > 103f || (p.x > 20f && p.x < 30f && p.z < 6f) ||
            Vector2.Distance(new Vector2(p.x, p.z), new Vector2(60f, 10f)) < 13f || (p.z > 73f && p.x > 17f && p.x < 53f);

        /// <summary>
        /// The city between the Prescripts: locals chatting, smoking, sitting, sweeping and selling; clutter along the
        /// pavements; steam from the drains; crows round the bell tower; and the signs, lamps and windows that change.
        /// </summary>
        static void BuildStreetLife(Transform env)
        {
            var g = Group("StreetLife", env);
            var spots = PropSpots.Where(sp => !Reserved(sp.pos)).OrderBy(_ => rng.Next()).ToList();
            var used = new List<Vector3>();
            bool Free(Vector3 p, float r) => Clear(p, r) && used.All(u => Vector3.Distance(u, p) > r + 1.2f);

            // People, each where there is room for what they do.
            var plan = new[] { LocalLife.Activity.Chat, LocalLife.Activity.Smoke, LocalLife.Activity.Vendor, LocalLife.Activity.Sit,
                LocalLife.Activity.Chat, LocalLife.Activity.Sweep, LocalLife.Activity.Smoke, LocalLife.Activity.Sit, LocalLife.Activity.Chat };
            int people = 0, next = 0;
            foreach (var (pos, facing, along) in spots)
            {
                if (next >= plan.Length) break;
                var act = plan[next];
                float need = act == LocalLife.Activity.Chat || act == LocalLife.Activity.Vendor ? 1.6f : act == LocalLife.Activity.Sweep ? 1.8f : 0.9f;
                if (!Free(pos, need)) continue;
                used.Add(pos);
                next++;
                people += Locals(g, act, pos, facing, along, people);
            }

            // Clutter along the pavements.
            int props = 0;
            foreach (var (pos, facing, along) in spots)
            {
                if (!Chance(0.75f) || !Free(pos, 0.7f)) continue;
                used.Add(pos);
                StreetProp(g, pos, facing, along, props++);
            }

            // Steam from drains in the road: off for now (the puffs broke into pale blotches round the covers).
            var steamMat = SteamMat();
            int vents = 0;
            foreach (var p in new Vector3[0])
            {
                var root = new GameObject("SteamVent").transform;
                root.SetParent(g, false);
                root.localPosition = p + Vector3.up * 0.01f;
                LowPoly.Part("Grate", root, LowPoly.Prism(10, 0.42f, 0.42f, 0.02f), M("M_Metal"), Vector3.zero);
                var ps = new GameObject("Steam").AddComponent<ParticleSystem>();
                ps.transform.SetParent(root, false);
                ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.maxParticles = 40;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = ps.emission;
                em.rateOverTime = 9f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.35f;
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = steamMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                vents++;
            }

            // Crows round the bell tower.
            var flock = new GameObject("Crows").transform;
            flock.SetParent(g, false);
            flock.localPosition = new Vector3(56f, 33f, 99f);
            for (int i = 0; i < 7; i++)
            {
                var bird = new GameObject("Crow").transform;
                bird.SetParent(flock, false);
                LowPoly.Cube("Body", bird, M("M_Formal"), Vector3.zero, new Vector3(0.12f, 0.1f, 0.42f));
                foreach (float sx in new[] { -1f, 1f })
                {
                    var wing = new GameObject(sx < 0 ? "WingL" : "WingR").transform;
                    wing.SetParent(bird, false);
                    wing.localPosition = new Vector3(0.05f * sx, 0.02f, 0f);
                    LowPoly.Cube("Feathers", wing, M("M_Formal"), new Vector3(0.3f * sx, 0f, -0.03f), new Vector3(0.6f, 0.02f, 0.2f));
                }
            }
            flock.gameObject.AddComponent<Birds>();

            // Signs, lamps and windows that change; three lamps that buzz and drop out.
            var life = env.gameObject.AddComponent<CityLife>();
            life.neon = new[] { M("M_NeonTeal"), M("M_NeonRose") };
            life.windowWarm = M("M_WindowWarm");
            life.windowTeal = M("M_WindowTeal");
            var faulty = StreetLamps.Where((_, i) => i % 4 == 1).Take(3).ToArray();
            life.faultyLamps = faulty;
            foreach (var l in faulty)
            {
                var buzz = l.gameObject.AddComponent<AmbientLoop>();
                buzz.kind = AmbientLoop.Kind.Buzz;
                buzz.volume = 0.25f;
            }
            Debug.Log($"[Hub] street life: {people} locals, {props} props, {vents} steam vents");
        }

        static Material SteamMat()
        {
            string path = $"{MatDir}/M_Steam.mat";
            var shader = FindShader("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", Palette.WithAlpha(Palette.CloakWhite, 0.5f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            if (tex) m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>One group of locals doing one thing. Returns how many people it placed.</summary>
        static int Locals(Transform g, LocalLife.Activity act, Vector3 pos, Vector3 facing, Vector3 along, int n)
        {
            float yaw = Quaternion.LookRotation(facing).eulerAngles.y;
            FigureKind Kind() => Chance(0.5f) ? FigureKind.Local : FigureKind.LocalAlt;
            LocalLife Person(string name, Vector3 p, float y, out Transform torso)
            {
                var fig = Figure(name, g, p, y, Kind(), out torso);
                var life = fig.AddComponent<LocalLife>();
                life.activity = act;
                Wire(life, "torso", torso);
                return life;
            }
            switch (act)
            {
                case LocalLife.Activity.Chat:
                {
                    int count = Chance(0.4f) ? 3 : 2;
                    var people = new List<LocalLife>();
                    for (int i = 0; i < count; i++)
                    {
                        float a = i * Mathf.PI * 2f / count + 0.4f;
                        var p = pos + (along * Mathf.Cos(a) + facing * Mathf.Sin(a)) * 0.6f;
                        var toCentre = pos - p;
                        people.Add(Person($"Local_Chat_{n + i}", p, Quaternion.LookRotation(toCentre).eulerAngles.y, out _));
                    }
                    for (int i = 0; i < count; i++) people[i].partner = people[(i + 1) % count].transform;
                    var talk = people[0].gameObject.AddComponent<AmbientLoop>();
                    talk.kind = AmbientLoop.Kind.Murmur;
                    talk.volume = 0.35f;
                    return count;
                }
                case LocalLife.Activity.Smoke:
                {
                    var life = Person($"Local_Smoker_{n}", pos - facing * 0.35f, yaw, out var torso);
                    if (!life.GetComponent<ClipMotion>()) torso.localRotation *= Quaternion.Euler(-7f, 0f, 0f); // leaning back on the wall
                    var hand = torso.Find("ArmR/Elbow");
                    if (hand)
                    {
                        var ember = Box("Ember", hand, new Vector3(0.02f, -0.36f, 0.07f), new Vector3(0.025f, 0.025f, 0.025f), M("M_Sodium"), false, isStatic: false);
                        Box("Cigarette", hand, new Vector3(0.02f, -0.36f, 0.04f), new Vector3(0.012f, 0.012f, 0.06f), M("M_Paper"), false, isStatic: false);
                        life.ember = ember.transform;
                    }
                    return 1;
                }
                case LocalLife.Activity.Sit:
                {
                    var life = Person($"Local_Sitting_{n}", pos, yaw, out var torso);
                    bool keyed = life.GetComponent<ClipMotion>();             // the Sit clip seats them itself
                    var hipL = torso.Find("HipL");
                    float hipH = hipL ? hipL.position.y - pos.y : 0.9f;
                    float seat = 0.46f;
                    if (!keyed) torso.position -= Vector3.up * (hipH - seat);
                    foreach (var hip in new[] { "HipL", "HipR" })
                    {
                        var hp = torso.Find(hip);
                        if (!hp || keyed) continue;
                        hp.localRotation *= Quaternion.Euler(-84f, hip == "HipL" ? 6f : -6f, 0f);
                        var knee = hp.Find("Knee");
                        if (knee) knee.localRotation *= Quaternion.Euler(84f, 0f, 0f);
                    }
                    var crate = Box("Seat", life.transform, Vector3.zero, new Vector3(0.55f, seat - 0.02f, 0.5f), M("M_Wood"), true, isStatic: false);
                    crate.transform.localPosition = new Vector3(0f, (seat - 0.02f) * 0.5f, -0.08f);
                    crate.transform.localRotation = Quaternion.Euler(0f, Range(-12f, 12f), 0f);
                    return 1;
                }
                case LocalLife.Activity.Sweep:
                {
                    var life = Person($"Local_Sweeper_{n}", pos, yaw, out var torso);
                    life.sweepReach = 1.1f;
                    var hand = torso.Find("ArmR/Elbow");
                    if (hand)
                    {
                        var broom = new GameObject("Broom").transform;
                        broom.SetParent(hand, false);
                        broom.localPosition = new Vector3(0f, -0.34f, 0.05f);
                        broom.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                        LowPoly.Cube("Handle", broom, M("M_Wood"), new Vector3(0f, -0.55f, 0f), new Vector3(0.03f, 1.25f, 0.03f));
                        LowPoly.Cube("Bristles", broom, M("M_Apron"), new Vector3(0f, -1.2f, 0f), new Vector3(0.32f, 0.16f, 0.08f));
                    }
                    return 1;
                }
                default: // Vendor
                {
                    // A stall in front, the seller behind it, a radio on the counter.
                    var stall = new GameObject("Stall").transform;
                    stall.SetParent(g, false);
                    stall.position = pos + facing * 0.55f;
                    stall.rotation = Quaternion.LookRotation(facing);
                    Material wood = M("M_Wood"), cloth = M(Chance(0.5f) ? "M_Apron" : "M_Rust"), metal = M("M_Metal");
                    LowPoly.Cube("Counter", stall, wood, new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.9f, 0.6f));
                    LowPoly.Cube("CounterTop", stall, M("M_Trim"), new Vector3(0f, 0.92f, 0.02f), new Vector3(1.8f, 0.05f, 0.68f));
                    foreach (float sx in new[] { -0.82f, 0.82f })
                        LowPoly.Cube("Post", stall, metal, new Vector3(sx, 1.25f, -0.25f), new Vector3(0.05f, 1.6f, 0.05f));
                    LowPoly.Cube("Awning", stall, cloth, new Vector3(0f, 2.05f, 0.05f), new Vector3(1.95f, 0.05f, 1.0f), new Vector3(12f, 0f, 0f));
                    for (int i = 0; i < 6; i++)
                        LowPoly.Part("Fruit", stall, LowPoly.Ball(2, 5, 0.07f), M(i % 2 == 0 ? "M_Bread" : "M_Rust"), new Vector3(-0.6f + i * 0.24f, 1.0f, 0.12f));
                    LowPoly.Cube("Radio", stall, M("M_Formal"), new Vector3(0.62f, 1.03f, -0.12f), new Vector3(0.26f, 0.16f, 0.1f));
                    LowPoly.MergeStatic(stall, "Props", $"Stall_{n}");
                    var box = stall.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.6f, 0f);
                    box.size = new Vector3(1.8f, 1.2f, 0.7f);
                    var radio = stall.gameObject.AddComponent<AmbientLoop>();
                    radio.kind = AmbientLoop.Kind.Radio;
                    radio.volume = 0.3f;
                    AddLight(stall, "StallBulb", new Vector3(0f, 1.85f, 0.1f), Palette.WindowWarm, 2.5f, 4.5f, LightType.Point);
                    Person($"Local_Vendor_{n}", pos - facing * 0.25f, yaw, out _);
                    return 1;
                }
            }
        }

        /// <summary>A piece of pavement clutter, merged into one mesh with a collider where it should stop the player.</summary>
        /// <summary>The painted Maya street props (Art/Maya/build_props.py) the pavements are cluttered with.</summary>
        static readonly string[] Clutter = { "TrashPile", "Crates", "Drums", "Dumpster", "Planters", "Bench", "VendingMachine", "NoticeBoard", "TrashPile", "Crates", "PhoneBooth", "FoodCart" };

        static void StreetProp(Transform g, Vector3 pos, Vector3 facing, Vector3 along, int n)
        {
            var rot = Quaternion.LookRotation(-facing) * Quaternion.Euler(0f, Range(-12f, 12f), 0f);
            MayaClutter(g, Clutter[rng.Next(Clutter.Length)], pos - facing * 0.35f, rot.eulerAngles.y);
        }

        /// <summary>One of the painted Maya props, standing at pos turned to yaw, with a box collider round it.</summary>
        static void MayaClutter(Transform g, string name, Vector3 pos, float yaw)
        {
            const string dir = "Assets/_Prescript/Models/Props/";
            var go = LowPoly.MayaProp(g, name, dir + name + ".fbx", pos, yaw, $"M_{name}Paint", dir + name + "_Paint.png");
            go.transform.position = pos;
            var bounds = new Bounds();
            bool first = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (first) bounds = mf.sharedMesh.bounds; else bounds.Encapsulate(mf.sharedMesh.bounds);
                first = false;
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }

        static float[] Slices(float length, int count)
        {
            var w = new float[count];
            float sum = 0f;
            for (int i = 0; i < count; i++) sum += w[i] = Range(0.75f, 1.25f);
            for (int i = 0; i < count; i++) w[i] = w[i] / sum * length;
            return w;
        }

        static void BuildBlock(Block b, Transform parent)
        {
            var root = Group("Block_" + b.name, parent);
            var xs = Slices(b.x1 - b.x0, b.cellsX);
            var zs = Slices(b.z1 - b.z0, b.cellsZ);
            float cx = b.x0;
            for (int i = 0; i < b.cellsX; i++)
            {
                float cz = b.z0;
                for (int j = 0; j < b.cellsZ; j++)
                {
                    float x0 = cx, x1 = cx + xs[i], z0 = cz, z1 = cz + zs[j];
                    bool s = Faces(new Vector2(x0, z0), new Vector2(x1, z0), Vector2.down);
                    bool nn = Faces(new Vector2(x0, z1), new Vector2(x1, z1), Vector2.up);
                    bool w = Faces(new Vector2(x0, z0), new Vector2(x0, z1), Vector2.left);
                    bool e = Faces(new Vector2(x1, z0), new Vector2(x1, z1), Vector2.right);
                    // The mass behind the fronts, stepped back so the fronts can step back too, and kept low.
                    const float inset = 2.5f;
                    float h = Mathf.Round(Range(6f, 10f));
                    Rect($"Mass_{i}_{j}", root, x0 + (w ? inset : 0f), x1 - (e ? inset : 0f), z0 + (s ? inset : 0f), z1 - (nn ? inset : 0f), 0, h, M("M_ConcreteDark"));
                    if (!(s || nn || w || e) && Chance(0.3f)) RoofTank(root, new Vector3(Range(x0 + 1.5f, x1 - 1.5f), h, Range(z0 + 1.5f, z1 - 1.5f)));

                    // Rows along x run the full side; rows along z stop short of a corner the other row already turns.
                    const float corner = 7f;
                    if (s) StreetFace(root, new Vector3((x0 + x1) / 2, 0, z0), Vector3.back, x1 - x0, h);
                    if (nn) StreetFace(root, new Vector3((x0 + x1) / 2, 0, z1), Vector3.forward, x1 - x0, h);
                    float za = z0 + (s ? corner : 0f), zb = z1 - (nn ? corner : 0f);
                    if (w && zb - za > 3.6f) StreetFace(root, new Vector3(x0, 0, (za + zb) / 2), Vector3.left, zb - za, h);
                    if (e && zb - za > 3.6f) StreetFace(root, new Vector3(x1, 0, (za + zb) / 2), Vector3.right, zb - za, h);
                    cz = z1;
                }
                cx += xs[i];
            }
        }

        static int facadeCount;

        /// <summary>A rusty water tank on legs, sat on some roofs.</summary>
        static void RoofTank(Transform parent, Vector3 at)
        {
            var t = new GameObject("RoofTank").transform;
            t.SetParent(parent, false);
            t.position = at;
            for (int i = 0; i < 4; i++)
                LowPoly.Cube("TankLeg", t, M("M_Metal"), new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.35f, i < 2 ? -0.45f : 0.45f), new Vector3(0.08f, 0.7f, 0.08f));
            LowPoly.Part("Tank", t, LowPoly.Prism(8, 0.75f, 0.75f, 1.2f), M("M_Rust"), new Vector3(0f, 0.7f, 0f));
            LowPoly.Part("TankLid", t, LowPoly.Prism(8, 0.75f, 0.2f, 0.3f), M("M_Rust"), new Vector3(0f, 1.9f, 0f));
            LowPoly.MergeStatic(t, "Facades", $"Tank_{facadeCount++}");
        }

        // ---------------------------------------------------------------- areas

        static void BuildAlley(Transform env)
        {
            var a = Group("Area_BackAlley", env);
            Rect("DeadEnd", a, 22, 28, -14, -12, 0, 14, M("M_ConcreteDark"));
            Box("ShutteredDoor", a, new Vector3(25, 1.3f, -11.94f), new Vector3(2.2f, 2.6f, 0.1f), M("M_Shutter"), false);
            // Pipes along both walls.
            // The fronts stand flush on the alley's walls (x 22 and 28); the pipes run on them.
            Prim(PrimitiveType.Cylinder, "Pipe", a, new Vector3(22.2f, 4f, -4f), new Vector3(0.18f, 8f, 0.18f), M("M_Metal"), collider: false);
            Prim(PrimitiveType.Cylinder, "Pipe", a, new Vector3(27.8f, 3f, -8f), new Vector3(0.25f, 6f, 0.25f), M("M_Rust"), collider: false);
            Prim(PrimitiveType.Cylinder, "PipeRun", a, new Vector3(27.8f, 5.8f, -3f), new Vector3(0.15f, 5f, 0.15f), M("M_Metal"), new Vector3(90, 0, 0), collider: false);
            Box("Dumpster", a, new Vector3(27f, 0.7f, 1.2f), new Vector3(1.6f, 1.4f, 2.4f), M("M_Rust"));
            Box("Crate", a, new Vector3(22.9f, 0.45f, 0.5f), new Vector3(0.9f, 0.9f, 0.9f), M("M_Wood"), euler: new Vector3(0, 12, 0));
            Box("Crate", a, new Vector3(23.0f, 1.25f, 0.6f), new Vector3(0.7f, 0.7f, 0.7f), M("M_Wood"), euler: new Vector3(0, -20, 0));
            Prim(PrimitiveType.Cylinder, "Puddle_Cloaks", a, new Vector3(25f, 0.005f, -6.5f), new Vector3(3.4f, 0.005f, 2.6f), M("M_Puddle"), collider: false);
            // Wall lamp over the familia.
            Box("WallLamp", a, new Vector3(22.25f, 3.4f, -6f), new Vector3(0.3f, 0.2f, 0.5f), M("M_Sodium"), false);
            AddLight(a, "WallLampLight", new Vector3(22.8f, 3.3f, -6f), Palette.Sodium, 4f, 9f, LightType.Point);
        }

        class IntersectionRefs
        {
            public TrafficLight trafficLight;
            public Transform lightPoint;
            public Transform neonPoint;
            public BystanderGroup bystanders;
            public Bystander passerby;
        }

        static IntersectionRefs BuildIntersection(Transform env)
        {
            var a = Group("Area_ThreeWayIntersection", env);
            var refs = new IntersectionRefs();

            // Signpost with three arms.
            Prim(PrimitiveType.Cylinder, "SignPole", a, new Vector3(55.2f, 1.65f, 15.2f), new Vector3(0.12f, 1.5f, 0.12f), M("M_Metal"));
            Box("SignArm_E", a, new Vector3(56.2f, 2.9f, 15.2f), new Vector3(1.8f, 0.3f, 0.05f), M("M_Cloak"), false);
            Box("SignArm_N", a, new Vector3(55.2f, 2.5f, 16.2f), new Vector3(0.05f, 0.3f, 1.8f), M("M_Cloak"), false);
            Box("SignArm_W", a, new Vector3(54.2f, 2.1f, 15.2f), new Vector3(1.8f, 0.3f, 0.05f), M("M_Cloak"), false, new Vector3(0, 0, 6));

            // The broken traffic light.
            var tl = new GameObject("TrafficLight").transform;
            tl.SetParent(a, false);
            tl.localPosition = new Vector3(64.8f, 0.15f, 15.2f);
            tl.localRotation = Quaternion.Euler(0, 225, 0);
            // Low enough to read at a glance.
            Prim(PrimitiveType.Cylinder, "Pole", tl, new Vector3(0, 1.8f, 0), new Vector3(0.16f, 1.8f, 0.16f), M("M_Metal"));
            Box("Housing", tl, new Vector3(0, 4.0f, 0.2f), new Vector3(0.5f, 1.45f, 0.34f), M("M_Trim"), false, isStatic: false);
            var red = Prim(PrimitiveType.Sphere, "Red", tl, new Vector3(0, 4.45f, 0.38f), Vector3.one * 0.34f, M("M_Lamp"), collider: false, isStatic: false);
            var amber = Prim(PrimitiveType.Sphere, "Amber", tl, new Vector3(0, 4.0f, 0.38f), Vector3.one * 0.34f, M("M_Lamp"), collider: false, isStatic: false);
            var green = Prim(PrimitiveType.Sphere, "Green", tl, new Vector3(0, 3.55f, 0.38f), Vector3.one * 0.34f, M("M_Lamp"), collider: false, isStatic: false);
            foreach (float y in new[] { 4.45f, 4.0f, 3.55f })
                Box("Visor", tl, new Vector3(0, y + 0.2f, 0.5f), new Vector3(0.42f, 0.03f, 0.26f), M("M_Trim"), false, new Vector3(10, 0, 0), isStatic: false);
            var glow = AddLight(tl, "Glow", new Vector3(0, 4.0f, 0.9f), Palette.SignalRed, 6f, 11f, LightType.Point);
            refs.trafficLight = tl.gameObject.AddComponent<TrafficLight>();
            Wire(refs.trafficLight, "redLamp", red.GetComponent<Renderer>());
            Wire(refs.trafficLight, "amberLamp", amber.GetComponent<Renderer>());
            Wire(refs.trafficLight, "greenLamp", green.GetComponent<Renderer>());
            Wire(refs.trafficLight, "glow", glow);

            // P1's answer: the light that cannot change (stuck on red). The point a wave must be aimed at.
            refs.lightPoint = new GameObject("GreetPoint").transform;
            refs.lightPoint.SetParent(tl, false);
            refs.lightPoint.localPosition = new Vector3(0f, 4.0f, 0.3f);

            // P1's loophole: a street mural on the south wall, a painted paper lantern that glows forever and
            // can never change. Facade at z = 4 faces north, over the crossing.
            Rect("MuralWall", a, 49.2f, 53.8f, 1.6f, 4.1f, 0f, 6.4f, M("M_Concrete"));
            Rect("MuralWallCap", a, 49.0f, 54.0f, 1.4f, 4.3f, 6.4f, 6.6f, M("M_Trim"), false);
            var mural = new GameObject("LanternMural").transform;
            mural.SetParent(a, false);
            mural.position = new Vector3(51.5f, 0f, 4.13f);
            mural.rotation = Quaternion.Euler(0f, 0f, 0f);
            Box("Ground", mural, new Vector3(0f, 2.9f, 0f), new Vector3(3.6f, 2.8f, 0.04f), M("M_MuralNight"), false, isStatic: false);
            Box("Stroke_Roof", mural, new Vector3(-0.9f, 1.9f, 0.025f), new Vector3(1.6f, 0.5f, 0.02f), M("M_MuralRoof"), false, new Vector3(0, 0, 8), isStatic: false);
            Box("Stroke_Roof2", mural, new Vector3(1.0f, 1.75f, 0.025f), new Vector3(1.4f, 0.36f, 0.02f), M("M_MuralRoof"), false, new Vector3(0, 0, -6), isStatic: false);
            Box("Halo", mural, new Vector3(0.15f, 3.25f, 0.03f), new Vector3(1.5f, 1.5f, 0.02f), M("M_MuralHalo"), false, new Vector3(0, 0, 45), isStatic: false);
            Box("Cord", mural, new Vector3(0.15f, 4.05f, 0.04f), new Vector3(0.04f, 0.5f, 0.02f), M("M_Formal"), false, isStatic: false);
            Box("Lantern", mural, new Vector3(0.15f, 3.25f, 0.045f), new Vector3(0.62f, 0.95f, 0.02f), M("M_MuralLantern"), false, isStatic: false);
            Box("Lantern_Cap", mural, new Vector3(0.15f, 3.77f, 0.05f), new Vector3(0.42f, 0.1f, 0.02f), M("M_Formal"), false, isStatic: false);
            Box("Lantern_Base", mural, new Vector3(0.15f, 2.74f, 0.05f), new Vector3(0.42f, 0.1f, 0.02f), M("M_Formal"), false, isStatic: false);
            Box("Lantern_Rib", mural, new Vector3(0.15f, 3.25f, 0.05f), new Vector3(0.62f, 0.03f, 0.02f), M("M_MuralRoof"), false, isStatic: false);
            refs.neonPoint = new GameObject("GreetPoint").transform;
            refs.neonPoint.SetParent(mural, false);
            refs.neonPoint.localPosition = new Vector3(0.15f, 3.25f, 0.1f);

            // Locals who know what the cloak means.
            var locals = Group("Bystanders", a);
            refs.bystanders = locals.gameObject.AddComponent<BystanderGroup>();
            var spots = new[] { (new Vector3(57.4f, 0.15f, 15.0f), 200f), (new Vector3(63.0f, 0.15f, 15.4f), 160f),
                (new Vector3(57.8f, 0.15f, 4.9f), 20f), (new Vector3(64.0f, 0.15f, 4.8f), 340f) };
            var members = new List<Bystander>();
            int n = 0;
            foreach (var (pos, yaw) in spots)
            {
                var fig = Figure($"Local_{n}", locals, pos, yaw, (n + 1) % 2 == 0 ? FigureKind.Local : FigureKind.LocalAlt, out var torso);
                var b = fig.AddComponent<Bystander>();
                Wire(b, "body", torso);
                b.wayOut = CrossingWays[n++];
                members.Add(b);
            }
            refs.bystanders.members = members.ToArray();
            refs.passerby = members[1];
            return refs;
        }

        /// <summary>
        /// Each crossing local's way from their own door to their corner: the threshold, the step in front of the door,
        /// then along the pavement. Doors of the Maya shops on either side of the crossing.
        /// </summary>
        internal static readonly Vector3[][] CrossingWays =
        {
            new[] { new Vector3(47f, 0.15f, 14.5f), new Vector3(47f, 0.15f, 13.9f), new Vector3(52f, 0.15f, 13.6f), new Vector3(57.4f, 0.15f, 15f) },
            new[] { new Vector3(68.2f, 0.15f, 16f), new Vector3(68.2f, 0.15f, 15.4f), new Vector3(66.4f, 0.15f, 14.4f), new Vector3(64.3f, 0.15f, 14.3f), new Vector3(63f, 0.15f, 15.4f) },
            new[] { new Vector3(59.2f, 0.15f, 4.1f), new Vector3(59.2f, 0.15f, 4.7f), new Vector3(58.6f, 0.15f, 5.4f), new Vector3(57.8f, 0.15f, 4.9f) },
            new[] { new Vector3(68.8f, 0.15f, 4.1f), new Vector3(68.8f, 0.15f, 4.7f), new Vector3(66.5f, 0.15f, 5.3f), new Vector3(64f, 0.15f, 4.8f) },
        };

        /// <summary>Text standing in the world (signs, notices). Readable from the side its yaw faces away from.</summary>
        static TextMeshPro WorldText(string name, Transform parent, Vector3 pos, float yaw, string text, Vector2 size, Color color,
            float maxFont = 6f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var t = go.AddComponent<TextMeshPro>();
            t.fontFeatures = TextFeatures();
            t.text = text;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.5f;
            t.fontSizeMax = maxFont;
            t.rectTransform.sizeDelta = size;
            return t;
        }

        /// <summary>A slip waiting in the world: a small sheet of paper, shown only while it waits to be taken.</summary>
        static SlipPickup Pickup(string name, Transform parent, Vector3 localPos, Vector3 paperScale, Vector3 paperEuler, Transform area, float areaRadius,
            string prompt = "[E] Take the slip", float reach = 2.4f, string model = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // A slip modelled in Maya (Art/Maya), or a plain sheet of paper.
            var paper = model != null
                ? LowPoly.MayaProp(go.transform, "Paper", $"Assets/_Prescript/Models/Props/{model}.fbx", Vector3.zero, paperEuler.y, $"M_{model}Paint", $"Assets/_Prescript/Models/Props/{model}_Paint.png")
                : Box("Paper", go.transform, Vector3.zero, paperScale, M("M_SlipPaper"), false, paperEuler, isStatic: false);
            var paperRenderer = paper.GetComponentInChildren<Renderer>();
            var glow = AddLight(go.transform, "Glow", new Vector3(0f, 0.15f, 0f), Palette.Gold, 0f, 2.6f, LightType.Point);
            glow.shadows = LightShadows.None;
            var marker = Prim(PrimitiveType.Cube, "Marker", go.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.09f, 0.09f, 0.02f), M("M_GoldThread"), collider: false, isStatic: false);
            var it = go.AddComponent<Interactable>();
            it.focusOffset = Vector3.zero;
            it.reach = reach;
            var pick = go.AddComponent<SlipPickup>();
            pick.prompt = prompt;
            pick.area = area;
            pick.areaRadius = areaRadius;
            Wire(pick, "visual", paper);
            Wire(pick, "paper", paperRenderer);
            Wire(pick, "glow", glow);
            Wire(pick, "marker", marker.transform);
            return pick;
        }

        /// <summary>An empty transform at a world position and facing, for staging people.</summary>
        static Transform Mark(string name, Transform parent, Vector3 worldPos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        /// <summary>A faint gold ring on the ground that a Prescript turns on to mark its target.</summary>
        static PrescriptZone MarkerZone(string name, Transform parent, Vector3 localPos, float radius)
        {
            var spot = new GameObject(name).transform;
            spot.SetParent(parent, false);
            spot.localPosition = localPos;
            var zone = spot.gameObject.AddComponent<PrescriptZone>();
            zone.radius = radius;
            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(spot, false);
            ringGo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var ring = ringGo.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 40;
            ring.alignment = LineAlignment.TransformZ;
            for (int i = 0; i < 40; i++)
            {
                float ang = i / 40f * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, -0.03f));
            }
            ring.widthMultiplier = 0.04f;
            ring.sharedMaterial = M("M_GoldThread");
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            Wire(zone, "ring", ring);
            return zone;
        }

        class BakeryRefs
        {
            public Interactable hwan;
            public Actor hwanActor;
            public Transform cowerMark;
            public Interactable[] hidingSpots;
            public PrescriptZone[] hidingMarkers;
            public SlipPickup mailboxSlip;
            public Interactable paperBags;
            public GameObject apron;
            public Light warmLight;
            public Actor customer;
            public Transform customerCounter, customerExit;
            public ShadowStage stage;
            public PrescriptZone deliverZone;
            public Transform celineDeliver;
        }

        static BakeryRefs BuildBakery(Transform env)
        {
            var a = Group("Area_HwansBakery", env);
            // The painted Maya bakery (Art/Maya/build_bakery.py), its front to the street at x 4, footprint x -14..4, z 34..46.
            const string dir = "Assets/_Prescript/Models/Buildings/";
            const string paint = "M_BakeryPaint", png = dir + "Bakery_Paint.png";
            var house = LowPoly.MayaProp(a, "Bakery", dir + "Bakery.fbx", new Vector3(-5f, 0f, 40f), -90f, paint, png);
            // Collides only with what reaches down to the player: the awning and its valance hang overhead.
            foreach (var mf in house.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = HubPatches.WalkCollision(mf.sharedMesh, dir + "Bakery_Walk.asset");
            foreach (var t in house.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // Its windows and bulbs are its own glow, lit by the shop's light, not one of the city's flats.
            var houseGlow = new List<Renderer>();
            foreach (var r in house.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool lit = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == M("M_WindowWarm")) { mats[i] = M("M_BakeryGlow"); lit = true; }
                if (!lit) continue;
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                houseGlow.Add(r);
            }
            // P2's clue: the one who rises before the sun. Set in the game on the cream fascia, so it can be translated.
            WorldText("SignText", a, new Vector3(4.13f, 3.45f, 40f), 270f, "HWAN'S BAKERY  ·  OPEN 4 AM", new Vector2(9.8f, 0.6f), Palette.Ink, 6f);
            var warm = AddLight(a, "InteriorWarm", new Vector3(-0.2f, 3.2f, 40f), Palette.BakeryWarm, 10f, 11f, LightType.Point);
            var glow = house.AddComponent<GlowWithLight>();
            glow.source = warm;
            glow.glow = M("M_BakeryGlow");
            glow.renderers = houseGlow.ToArray();
            var hwan = Figure("Hwan", a, new Vector3(-1.6f, 0.15f, 40.3f), 90f, FigureKind.Baker, out var hwanTorso);
            var it = hwan.AddComponent<Interactable>();
            it.focusOffset = new Vector3(0f, 1.3f, 0f);
            it.reach = 3.2f;
            var refs = new BakeryRefs { hwan = it, warmLight = warm };
            refs.hwanActor = hwan.AddComponent<Actor>();
            Wire(refs.hwanActor, "torso", hwanTorso);
            refs.cowerMark = Mark("HwanCowers", a, new Vector3(1.6f, 0.15f, 40.2f), 90f);

            // P5 Tier 1: where he may hide. No rings: real furniture, searched with Interact (doors swing, cloth lifts).
            var spotList = new List<Interactable>();
            Interactable Spot(string name, Vector3 pos, float yaw, string prompt, Vector3 focus, out Transform t, out SearchSpot ss)
            {
                t = Mark("Hide_" + name, a, pos, yaw);
                var si = t.gameObject.AddComponent<Interactable>();
                si.prompt = prompt;
                si.focusOffset = focus;
                si.reach = 2.4f;
                ss = t.gameObject.AddComponent<SearchSpot>();
                spotList.Add(si);
                return si;
            }
            SearchSpot SpotOn(Transform t, string prompt, Vector3 focus)
            {
                var si = t.gameObject.AddComponent<Interactable>();
                si.prompt = prompt;
                si.focusOffset = focus;
                si.reach = 2.4f;
                spotList.Add(si);
                return t.gameObject.AddComponent<SearchSpot>();
            }
            Transform Hinge(Transform parent, string name, Vector3 at)
            {
                var h = new GameObject(name).transform;
                h.SetParent(parent, false);
                h.localPosition = at;
                return h;
            }
            // The cupboard against the south wall behind the counter, its front to the shop; the doors swing out from their hinges.
            var cup = LowPoly.MayaProp(a, "Hide_Cupboard", dir + "BakeryCupboard.fbx", new Vector3(-2.4f, 0.15f, 34.62f), 180f, paint, png).transform;
            var cupBox = cup.gameObject.AddComponent<BoxCollider>();
            cupBox.center = new Vector3(0f, 1.05f, 0f);
            cupBox.size = new Vector3(1.4f, 2.1f, 0.65f);
            var doorL = LowPoly.MayaProp(cup, "DoorL", dir + "BakeryCupboardDoor.fbx", new Vector3(-0.62f, 0.05f, -0.32f), 0f, paint, png).transform;
            var doorR = LowPoly.MayaProp(cup, "DoorR", dir + "BakeryCupboardDoor.fbx", new Vector3(0.62f, 0.05f, -0.32f), 0f, paint, png).transform;
            doorR.localScale = new Vector3(-1f, 1f, 1f);
            var cupSpot = SpotOn(cup, "[E] Open the cupboard", new Vector3(0f, 1.0f, -0.3f));
            cupSpot.parts = new[] { doorL, doorR };
            cupSpot.openEuler = new[] { new Vector3(0f, 105f, 0f), new Vector3(0f, -105f, 0f) };
            // The curtain over the storeroom doorway at the back; it lifts toward the shop.
            Spot("Curtain", new Vector3(-3.92f, 0.15f, 45.15f), 90f, "[E] Lift the curtain", new Vector3(0f, 1.1f, 0.2f), out var cur, out var curSpot);
            var rod = Hinge(cur, "Rod", new Vector3(0f, 2.3f, 0f));
            LowPoly.MayaProp(rod, "BakeryCurtain", dir + "BakeryCurtain.fbx", Vector3.zero, 180f, paint, png);
            curSpot.parts = new[] { rod };
            curSpot.openEuler = new[] { new Vector3(-80f, 0f, 0f) };
            // A heap of flour sacks in the shop's north corner by the window, big enough to crouch behind.
            Spot("FlourSacks", new Vector3(2.5f, 0.15f, 44.35f), 0f, "[E] Move the sacks", new Vector3(0f, 0.6f, 0f), out var sacks, out var sackSpot);
            var s1 = LowPoly.MayaProp(sacks, "FlourSack", dir + "FlourSack.fbx", new Vector3(-0.1f, 0f, 0.35f), -70f, paint, png).transform;
            var s2 = LowPoly.MayaProp(sacks, "FlourSack", dir + "FlourSack.fbx", new Vector3(0.1f, 0f, -0.35f), -125f, paint, png).transform;
            var s3 = LowPoly.MayaProp(sacks, "FlourSack", dir + "FlourSack.fbx", new Vector3(-0.05f, 0.47f, 0.1f), -10f, paint, png).transform;
            s3.localScale = Vector3.one * 0.9f;
            var sackBox = sacks.gameObject.AddComponent<BoxCollider>();
            sackBox.center = new Vector3(0f, 0.45f, 0f);
            sackBox.size = new Vector3(1f, 0.9f, 1.3f);
            sackSpot.parts = new[] { s1, s2, s3 };
            sackSpot.openOffset = new[] { new Vector3(0.3f, 0f, -0.8f), new Vector3(0.6f, 0f, -0.5f), new Vector3(0.2f, -0.45f, -1.1f) };
            sackSpot.openEuler = new[] { new Vector3(0f, 30f, 0f), new Vector3(0f, -25f, 0f), new Vector3(0f, 0f, 70f) };
            refs.hidingSpots = spotList.ToArray();
            refs.hidingMarkers = new PrescriptZone[0];

            // P2 Tier 1's loophole: paper bags on the counter. Bread in a bag never sees the sun.
            var bags = new GameObject("PaperBags").transform;
            bags.SetParent(a, false);
            bags.position = new Vector3(-0.75f, 1.21f, 38.9f);
            for (int i = 0; i < 3; i++)
                Box("Bag", bags, new Vector3(0f, 0.012f + i * 0.02f, 0f), new Vector3(0.36f, 0.02f, 0.26f), M("M_Apron"), false,
                    new Vector3(0f, Range(-8, 8), 0f), isStatic: false);
            refs.paperBags = bags.gameObject.AddComponent<Interactable>();
            refs.paperBags.focusOffset = new Vector3(0f, 0.05f, 0f);
            refs.paperBags.reach = 2.6f;

            // P5's slip waits in the bakery's mailbox, out on the street.
            var box = LowPoly.MayaProp(a, "Mailbox", dir + "BakeryMailbox.fbx", new Vector3(6.9f, 0f, 36.4f), 270f, paint, png).transform;     // slot and slip toward the street
            var boxCol = box.gameObject.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, 0.75f, 0f);
            boxCol.size = new Vector3(0.5f, 1.5f, 0.4f);
            refs.mailboxSlip = Pickup("MailboxSlip", box, new Vector3(0f, 1.34f, -0.19f), new Vector3(0.2f, 0.1f, 0.012f), new Vector3(0f, 0f, 6f), null, 12f,
                "[E] Take the slip from the mailbox");

            // What is left behind (treatment H): his apron on the floor.
            refs.apron = Box("HwansApron", a, new Vector3(1.6f, 0.17f, 40f), new Vector3(0.55f, 0.02f, 0.8f), M("M_Apron"), false, new Vector3(0, 25, 0), isStatic: false);

            // The customer he talks to after dark (P5).
            var cust = Figure("Customer", a, new Vector3(0.9f, 0.15f, 40.6f), -90f, FigureKind.LocalAlt, out var custTorso);
            refs.customer = cust.AddComponent<Actor>();
            Wire(refs.customer, "torso", custTorso);
            refs.customerCounter = Mark("CustomerAtCounter", a, new Vector3(0.9f, 0.15f, 40.6f), -90f);
            refs.customerExit = Mark("CustomerExit", a, new Vector3(11f, 0f, 66f), 0f);

            // Treatment D: a wall north of the bakery where the Proxy's act is seen only as shadows.
            var stageGo = new GameObject("ShadowStage");
            stageGo.transform.SetParent(a, false);
            stageGo.transform.position = new Vector3(6f, 0f, 54f);
            refs.stage = stageGo.AddComponent<ShadowStage>();
            refs.stage.victimMark = Mark("Victim", stageGo.transform, new Vector3(4.9f, 0.15f, 54.6f), 90f);
            refs.stage.executorMark = Mark("Executor", stageGo.transform, new Vector3(6.4f, 0.15f, 54.3f), -90f);
            refs.stage.via = Mark("Via", stageGo.transform, new Vector3(7.6f, 0f, 46.5f), 0f);
            var shadowLight = AddLight(stageGo.transform, "ShadowLight", Vector3.zero, Palette.CloakWhite, 60f, 17f, LightType.Spot);
            shadowLight.transform.position = new Vector3(13.5f, 1.5f, 54.4f);
            shadowLight.transform.rotation = Quaternion.LookRotation(new Vector3(4f, 2.3f, 54.4f) - shadowLight.transform.position);
            shadowLight.spotAngle = 64f;
            shadowLight.innerSpotAngle = 30f;
            shadowLight.shadows = LightShadows.Hard;
            shadowLight.shadowStrength = 1f;
            Wire(refs.stage, "shadowLight", shadowLight);
            Wire(refs.stage, "aftermath", refs.apron);
            refs.deliverZone = MarkerZone("ProxyWaits", a, new Vector3(8.8f, 0.02f, 52.6f), 1.8f);
            refs.celineDeliver = Mark("CelineDeliver", a, new Vector3(7.8f, 0f, 56f), 200f);
            return refs;
        }

        static Walker.Errand E(float linger, bool inside, params Vector3[] pts) => new Walker.Errand { points = pts, linger = linger, goInside = inside };
        // Every errand runs from a doorstep to a doorstep: the first two points are the door's threshold and the step in
        // front of it, the last two the same at the far door, so they're seen going in and coming out of real doors.
        // A round ends where it began, through their own front door.
        internal static (string name, FigureKind kind, Walker.Errand[] errands, float speed, float delay, string carry)[] BreadStreetSpecs() => new (string, FigureKind, Walker.Errand[], float, float, string)[]
        {
            // Lives in the east tenement; does the shopping at the shop on the west side by the crossing.
            ("Local_Man", FigureKind.Local, new[] {
                E(10f, true, V(15.9f, 32.3f), V(15.3f, 32.3f), V(12.2f, 30.5f), V(9.6f, 17.5f), V(8.2f, 15.3f), V(5.5f, 15.3f), V(4.9f, 15.3f)),
                E(14f, true, V(4.9f, 15.3f), V(5.5f, 15.3f), V(8.2f, 15.6f), V(9.6f, 18f), V(12.2f, 31f), V(15.3f, 32.3f), V(15.9f, 32.3f)) }, 1.2f, 0f, "bag"),
            // Carries a crate from the north tenement down to the shop in the stepped block on the west side, and back.
            ("Local_Porter", FigureKind.LocalAlt, new[] {
                E(9f, true, V(15.4f, 75.9f), V(15.4f, 75.3f), V(13f, 72.5f), V(11.5f, 66f), V(11.5f, 30f), V(8f, 27.2f), V(4.6f, 27f), V(4f, 27f)),
                E(12f, true, V(4f, 27f), V(4.6f, 27f), V(8f, 27.6f), V(11.5f, 31f), V(11.5f, 66f), V(13f, 72.5f), V(15.4f, 75.3f), V(15.4f, 75.9f)) }, 1.3f, 3f, "crate"),
            // Walks slowly from her door to look at the bakery's bread, on to her sister's, and home again.
            ("Old_Woman", FigureKind.OldWoman, new[] {
                E(7f, false, V(4.1f, 52.7f), V(4.7f, 52.7f), V(8.2f, 51.5f), V(8.2f, 43f), V(7.2f, 41.2f)),
                E(15f, true, V(7.2f, 41.2f), V(8.4f, 37f), V(8.4f, 33f), V(7.6f, 31.8f), V(4.8f, 31.6f), V(4.2f, 31.6f)),
                E(18f, true, V(4.2f, 31.6f), V(4.8f, 31.6f), V(8.4f, 33f), V(8.4f, 51f), V(4.7f, 52.7f), V(4.1f, 52.7f)) }, 0.85f, 2f, ""),
            // Carries a parcel from home by the crossing up to an office in the east tenement, later back down.
            ("Local_Clerk", FigureKind.Local, new[] {
                E(16f, true, V(13.7f, 4f), V(13.7f, 4.6f), V(13.4f, 8.5f), V(12.5f, 12f), V(12.5f, 35f), V(15.3f, 36.8f), V(15.9f, 36.8f)),
                E(10f, true, V(15.9f, 36.8f), V(15.3f, 36.8f), V(12.5f, 35.5f), V(12.5f, 12f), V(13.4f, 8.5f), V(13.7f, 4.6f), V(13.7f, 4f)) }, 1.25f, 9f, "box"),
        };

        /// <summary>
        /// Locals who walk the bakery street in a set pattern once the loaf is bought. The old woman is the third
        /// to pass the bakery door if the player waits there; the player still has to count for themselves.
        /// </summary>
        static Walker[] BuildBreadStreet(Transform env)
        {
            var a = Group("BreadStreetLocals", env);
            // P2's clue: everyone in the street carries something, except the old woman.
            // Each runs their own errands: out of a door, somewhere, into another door. West facades at x 4, east at x 16.
            var specs = BreadStreetSpecs();
            var walkers = new List<Walker>();
            foreach (var sp in specs)
            {
                Vector3 dir = sp.errands[0].points[1] - sp.errands[0].points[0];
                var path0 = sp.errands[0].points;
                float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                var fig = Figure(sp.name, a, path0[0], yaw, sp.kind, out var torso);
                var loaf = Prim(PrimitiveType.Capsule, "HeldLoaf", torso, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.13f, 0.17f, 0.13f),
                    M("M_Bread"), new Vector3(0f, 0f, 90f), collider: false, isStatic: false);
                switch (sp.carry)
                {
                    case "bag":
                        Box("ShoppingBag", torso, new Vector3(0.34f, 0.55f, 0f), new Vector3(0.22f, 0.36f, 0.14f), M("M_Apron"), false, isStatic: false);
                        break;
                    case "crate":
                        Box("Crate", torso, new Vector3(0.12f, 1.55f, 0f), new Vector3(0.5f, 0.34f, 0.4f), M("M_Wood"), false, new Vector3(0f, 0f, 8f), isStatic: false);
                        break;
                    case "box":
                        Box("Parcel", torso, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.36f, 0.26f, 0.28f), M("M_Wood"), false, isStatic: false);
                        break;
                }
                var it = fig.AddComponent<Interactable>();
                it.focusOffset = new Vector3(0f, 1.2f, 0f);
                var person = fig.AddComponent<Person>();
                Wire(person, "torso", torso);
                Wire(person, "heldLoaf", loaf.transform);
                HubPatches.CarryInHand(fig.transform);
                var w = fig.AddComponent<Walker>();
                w.errands = sp.errands;
                w.walkOnStart = true;
                w.speed = sp.speed;
                w.startDelay = sp.delay;
                Wire(w, "torso", torso);
                walkers.Add(w);
            }
            return walkers.ToArray();
        }

        class YardRefs
        {
            public Dog dog;
            public Interactable dogInteract;
            public PrescriptZone dogMarker;
            public BellTower bell;
            public PrescriptZone gate;
            public Interactable statue;
            public SlipPickup collarSlip;
        }

        static YardRefs BuildScrapyard(Transform env)
        {
            var a = Group("Area_Scrapyard", env);
            Rect("YardWall_W", a, 18, 20, 76, 104, 0, 3.6f, M("M_Rust"));
            Rect("YardWall_E", a, 50, 52, 76, 104, 0, 3.6f, M("M_Rust"));
            Rect("YardWall_N", a, 18, 52, 102, 104, 0, 3.6f, M("M_Rust"));
            Rect("Fence_W", a, 20, 30, 76, 76.3f, 0, 2.8f, M("M_Metal"));
            Rect("Fence_E", a, 40, 50, 76, 76.3f, 0, 2.8f, M("M_Metal"));
            Rect("GatePost_W", a, 29.6f, 30.2f, 75.8f, 76.5f, 0, 3.4f, M("M_Trim"));
            Rect("GatePost_E", a, 39.8f, 40.4f, 75.8f, 76.5f, 0, 3.4f, M("M_Trim"));
            Rect("YardGround", a, 20, 50, 76.3f, 102, 0, 0.04f, M("M_AsphaltWorn"), false);

            var wrecks = new[] { new Vector3(24, 0, 84), new Vector3(33, 0, 93), new Vector3(45, 0, 85), new Vector3(26, 0, 98), new Vector3(44, 0, 97) };
            foreach (var w in wrecks)
            {
                float yaw = Range(0, 180), tilt = Range(-6, 6);
                var car = new GameObject("CarWreck").transform;
                car.SetParent(a, false);
                car.localPosition = w;
                car.localRotation = Quaternion.Euler(0, yaw, tilt);
                Box("Body", car, new Vector3(0, 0.75f, 0), new Vector3(4.2f, 1.0f, 1.9f), M("M_Rust"));
                Box("Cabin", car, new Vector3(-0.3f, 1.6f, 0), new Vector3(2.2f, 0.75f, 1.7f), M("M_Rust"), false);
                Box("Glassless", car, new Vector3(-0.3f, 1.6f, 0), new Vector3(2.0f, 0.6f, 1.75f), M("M_Puddle"), false);
            }
            for (int i = 0; i < 4; i++)
            {
                var basePos = new Vector3(Range(22, 48), 0, Range(80, 100));
                for (int k = 0; k < 3; k++)
                    Prim(PrimitiveType.Cylinder, "Tire", a, basePos + Vector3.up * (0.15f + k * 0.3f), new Vector3(0.9f, 0.13f, 0.9f), M("M_Formal"));
            }
            // Scrap along the walls, out of the stray's way: drums, crates, bin bags and a dumpster or two.
            foreach (var (name, x, z, yaw) in new[]
            {
                ("Drums", 21.1f, 86f, 90f), ("Crates", 21.0f, 91.5f, 90f), ("TrashPile", 21.2f, 95.5f, 90f),
                ("Dumpster", 49.0f, 82f, 270f), ("Drums", 48.9f, 89.5f, 270f), ("Crates", 49.0f, 94f, 270f),
                ("Dumpster", 30f, 101.0f, 180f), ("Crates", 35.5f, 101.1f, 180f), ("TrashPile", 39.5f, 101.2f, 180f),
            })
                MayaClutter(a, name, new Vector3(x, 0f, z), yaw + Range(-8f, 8f));

            // Bell tower above the rooftops.
            var tower = Group("BellTower", a);
            Rect("Shaft", tower, 54, 58, 97, 101, 0, 24, M("M_ConcreteDark"));
            foreach (var (x, z) in new[] { (54.1f, 97.1f), (57.9f, 97.1f), (54.1f, 100.9f), (57.9f, 100.9f) })
                Box("Post", tower, new Vector3(x, 26, z), new Vector3(0.35f, 4f, 0.35f), M("M_Trim"), false);
            Rect("Roof", tower, 53.4f, 58.6f, 96.4f, 101.6f, 28, 28.6f, M("M_Trim"), false);
            var bell = Prim(PrimitiveType.Cylinder, "Bell", tower, new Vector3(56, 26.4f, 99), new Vector3(1.6f, 0.9f, 1.6f), M("M_Bronze"), collider: false, isStatic: false);
            var bellTower = tower.gameObject.AddComponent<BellTower>();
            var src = tower.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0.6f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 25f;
            src.maxDistance = 220f;
            Wire(bellTower, "bell", bell.transform);
            Wire(bellTower, "source", src);

            var refs = new YardRefs { bell = bellTower };
            refs.dog = BuildDog(a, new Vector3(36f, 0f, 83f), out refs.dogInteract);
            refs.dog.gate = new Vector3(35f, 0f, 74.5f);
            refs.dog.leavePoint = new Vector3(47f, 0f, 100f);
            refs.dogMarker = MarkerZone("DogMarker", refs.dog.transform, Vector3.up * 0.02f, 0.85f);
            refs.dog.roamMin = new Vector3(22f, 0f, 79f);
            refs.dog.roamMax = new Vector3(48f, 0f, 100f);
            refs.gate = MarkerZone("YardGate", a, new Vector3(35f, 0.02f, 74.8f), 2.2f);

            // P3's clue: a kennel with a warning, and nothing in it. The stray sleeps far from it.
            var kennel = new GameObject("EmptyKennel").transform;
            kennel.SetParent(a, false);
            kennel.position = new Vector3(23.6f, 0f, 79.4f);
            kennel.rotation = Quaternion.Euler(0f, 120f, 0f);
            Box("House", kennel, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 1.0f, 1.3f), M("M_Wood"), isStatic: false);
            Box("Roof", kennel, new Vector3(0f, 1.1f, 0f), new Vector3(1.3f, 0.12f, 1.5f), M("M_Rust"), false, isStatic: false);
            Box("Door", kennel, new Vector3(0f, 0.4f, 0.66f), new Vector3(0.5f, 0.6f, 0.02f), M("M_Formal"), false, isStatic: false);
            Prim(PrimitiveType.Cylinder, "SignPost", kennel, new Vector3(0.9f, 0.75f, 0.5f), new Vector3(0.06f, 0.75f, 0.06f), M("M_Metal"), collider: false, isStatic: false);
            Box("Warning", kennel, new Vector3(0.9f, 1.55f, 0.5f), new Vector3(0.9f, 0.45f, 0.04f), M("M_Paper"), false, isStatic: false);
            WorldText("WarningText", kennel, kennel.TransformPoint(new Vector3(0.9f, 1.55f, 0.53f)), 120f + 180f, "BEWARE OF DOG", new Vector2(0.85f, 0.4f), Palette.FormalBlack, 2.4f);

            // P3's loophole: a rusted dog statue by the gate that guards nothing either.
            var statue = new GameObject("DogStatue").transform;
            statue.SetParent(a, false);
            statue.position = new Vector3(41.6f, 0f, 77.8f);
            statue.rotation = Quaternion.Euler(0f, 200f, 0f);
            Box("Plinth", statue, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.5f, 1.0f), M("M_Concrete"), isStatic: false);
            Prim(PrimitiveType.Capsule, "Body", statue, new Vector3(0f, 0.78f, 0f), new Vector3(0.28f, 0.34f, 0.28f), M("M_Rust"), new Vector3(90f, 0f, 0f), collider: false, isStatic: false);
            Prim(PrimitiveType.Sphere, "Head", statue, new Vector3(0f, 1.05f, 0.34f), new Vector3(0.22f, 0.2f, 0.24f), M("M_Rust"), collider: false, isStatic: false);
            foreach (var (x, z) in new[] { (-0.08f, 0.2f), (0.08f, 0.2f), (-0.08f, -0.2f), (0.08f, -0.2f) })
                Prim(PrimitiveType.Cylinder, "Leg", statue, new Vector3(x, 0.6f, z), new Vector3(0.07f, 0.1f, 0.07f), M("M_Rust"), collider: false, isStatic: false);
            refs.statue = statue.gameObject.AddComponent<Interactable>();
            refs.statue.focusOffset = new Vector3(0f, 0.9f, 0f);
            refs.statue.reach = 2.3f;

            // P4's slip turns up tied to the dog's collar.
            refs.collarSlip = Pickup("CollarSlip", refs.dog.transform.Find("Body"), new Vector3(0f, 0.105f, 0.3f), Vector3.one, Vector3.zero,
                null, 14f, "[E] Untie the slip from the collar", 2.2f, model: "CollarSlip");
            UnityEventTools.AddPersistentListener(refs.collarSlip.onArmed, new UnityAction(refs.dog.Sit));
            return refs;
        }

        /// <summary>Placeholder stray: body, head with snout and ears, four legs, a tail. Pivots for the procedural gait.</summary>
        static Dog BuildDog(Transform parent, Vector3 pos, out Interactable interact)
        {
            var root = new GameObject("StrayDog");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            body.localPosition = new Vector3(0f, 0.36f, 0f);
            // Low-poly mutt, merged into one model like the people: barrel body, neck, wedge head with a snout,
            // one pricked ear and one folded, a crimson collar, thin legs with paws, a tail that wags (Dog).
            Material coat = LowPoly.Paint(M("M_Dog")), dark = LowPoly.Paint(M("M_Formal")), collar = LowPoly.Paint(M("M_ThumbCrimson"));
            LowPoly.Part("Barrel", body, LowPoly.Lathe(8, 0.88f, 22.5f, false, LowPoly.V(-0.27f, 0.055f), LowPoly.V(-0.2f, 0.115f), LowPoly.V(0f, 0.135f),
                LowPoly.V(0.17f, 0.13f), LowPoly.V(0.25f, 0.08f), LowPoly.V(0.28f, 0f)), coat, new Vector3(0f, 0.08f, 0f), new Vector3(90f, 0f, 0f));
            LowPoly.Part("Neck", body, LowPoly.Prism(6, 0.075f, 0.06f, 0.2f), coat, new Vector3(0f, 0.11f, 0.2f), new Vector3(40f, 0f, 0f));
            LowPoly.Part("Collar", body, LowPoly.Lathe(8, 1f, false, LowPoly.V(0f, 0.078f), LowPoly.V(0.028f, 0.074f)), collar, new Vector3(0f, 0.15f, 0.25f), new Vector3(40f, 0f, 0f));
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.24f, 0.36f);
            LowPoly.Part("Skull", head, LowPoly.Ball(4, 8, 0.105f), coat, Vector3.zero, default, new Vector3(0.95f, 0.9f, 1.05f));
            LowPoly.Part("Snout", head, LowPoly.Lathe(6, 0.85f, 30f, false, LowPoly.V(0f, 0.058f), LowPoly.V(0.11f, 0.042f), LowPoly.V(0.13f, 0f)), coat,
                new Vector3(0f, -0.035f, 0.07f), new Vector3(90f, 0f, 0f));
            LowPoly.Part("Nose", head, LowPoly.Ball(3, 6, 0.02f), dark, new Vector3(0f, -0.018f, 0.2f));
            LowPoly.Part("Ear_L", head, LowPoly.Prism(3, 0.04f, 0.004f, 0.1f), dark, new Vector3(-0.06f, 0.07f, -0.02f), new Vector3(0f, 0f, 22f));
            LowPoly.Part("Ear_R", head, LowPoly.Prism(3, 0.04f, 0.004f, 0.09f), dark, new Vector3(0.07f, 0.06f, -0.01f), new Vector3(20f, 0f, -110f));
            var tail = new GameObject("Tail").transform;
            tail.SetParent(body, false);
            tail.localPosition = new Vector3(0f, 0.12f, -0.3f);
            LowPoly.Part("TailMesh", tail, LowPoly.Prism(6, 0.026f, 0.01f, 0.26f), coat, Vector3.zero, new Vector3(-60f, 0f, 0f));
            var legs = new List<Transform>();
            foreach (var (x, z) in new[] { (-0.08f, 0.2f), (0.08f, 0.2f), (-0.08f, -0.2f), (0.08f, -0.2f) })
            {
                var leg = new GameObject("Leg").transform;
                leg.SetParent(body, false);
                leg.localPosition = new Vector3(x, 0f, z);
                LowPoly.Part("LegMesh", leg, LowPoly.Prism(6, 0.032f, 0.042f, 0.36f), coat, new Vector3(0f, -0.36f, 0f));
                LowPoly.Part("Paw", leg, LowPoly.Ball(3, 6, 0.045f), coat, new Vector3(0f, -0.345f, 0.02f), default, new Vector3(1f, 0.6f, 1.3f));
                legs.Add(leg);
            }
            LowPoly.MergeBody(root.transform, "Hub_StrayDog");
            var dog = root.AddComponent<Dog>();
            Wire(dog, "body", body);
            Wire(dog, "head", head);
            Wire(dog, "tail", tail);
            var so = new SerializedObject(dog);
            var legsProp = so.FindProperty("legs");
            legsProp.arraySize = legs.Count;
            for (int i = 0; i < legs.Count; i++) legsProp.GetArrayElementAtIndex(i).objectReferenceValue = legs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            interact = root.AddComponent<Interactable>();
            interact.focusOffset = new Vector3(0f, 0.45f, 0f);
            interact.reach = 2.1f;
            return dog;
        }

        class ThumbRefs
        {
            public ThumbTerritory territory;
            public ThumbBeaters beaters;
            public Transform startLine;
            public PrescriptZone goal;
            public PrescriptZone kneelSpot;
            public Transform banner;
            public Transform celineMark;
        }

        /// <summary>
        /// The Thumb's street (P4). Entered from the north street; the soldiers beat the Proselyte down its length
        /// to the barricade at the south end, past which Celine waits. A freestanding banner for Tier 2.
        /// </summary>
        static ThumbRefs BuildThumbStreet(Transform env)
        {
            var a = Group("Area_ThumbStreet", env);
            foreach (float z in new[] { 18f, 30f, 42f, 54f })
            {
                Box("Banner", a, new Vector3(115.88f, 7.5f, z), new Vector3(0.12f, 6f, 1.7f), M("M_ThumbCrimson"), false);
                Box("BannerBand", a, new Vector3(115.8f, 9.4f, z), new Vector3(0.12f, 0.5f, 1.72f), M("M_Formal"), false);
            }
            foreach (float z in new[] { 24f, 48f })
                Box("Banner", a, new Vector3(104.12f, 7f, z), new Vector3(0.12f, 5f, 1.5f), M("M_ThumbCrimson"), false);

            // The barricade at the south end, with a gap to walk through at x ≈ 110.5.
            Barricades(a, 13f);

            // Tier 2: the Thumb's banner on a pole in the middle of the street.
            Prim(PrimitiveType.Cylinder, "BannerPole", a, new Vector3(110.5f, 2.6f, 45.4f), new Vector3(0.12f, 2.6f, 0.12f), M("M_Metal"));
            var cloth = Box("StandingBanner", a, new Vector3(110.5f, 3.3f, 45.5f), new Vector3(1.6f, 2.8f, 0.06f), M("M_ThumbCrimson"), false);
            Box("StandingBannerBand", a, new Vector3(110.5f, 4.5f, 45.56f), new Vector3(1.62f, 0.3f, 0.05f), M("M_Formal"), false);

            // A guttering lantern at the banner's foot, so kneeling with eyes down still shows the stones and the cloth's hem.
            AddLight(a, "BannerLantern", new Vector3(110.5f, 0.9f, 46.6f), Palette.Sodium, 4.5f, 6f, LightType.Point);
            Prim(PrimitiveType.Cube, "Lantern", a, new Vector3(110.5f, 0.15f, 46.6f), new Vector3(0.25f, 0.3f, 0.25f), M("M_Metal"));

            // --- Warnings: this street belongs to someone.
            // A barricade across the north mouth with one gap in the middle, crimson cloth on both halves.
            Barricades(a, 64.2f);
            // Red lamps flank the mouth, so the street reads from the far end of the north street as somewhere else: the
            // only red light in the city.
            const string lampDir = "Assets/_Prescript/Models/Props/";
            foreach (var (x, yaw) in new[] { (105.2f, 90f), (115.8f, -90f) })
            {
                var lamp = LowPoly.MayaProp(a, "MouthLamp", lampDir + "StreetLamp.fbx", new Vector3(x, 0f, 66.2f), yaw, "M_StreetLampPaint", lampDir + "StreetLamp_Paint.png");
                lamp.transform.localScale = Vector3.one * 1.3f;
                foreach (var t in lamp.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                var red = AddLight(lamp.transform, "Crimson", new Vector3(0f, 3.9f, -0.95f), new Color(0.95f, 0.16f, 0.12f), 70f, 16f, LightType.Spot);
                red.transform.localRotation = Quaternion.Euler(90, 0, 0);
                red.spotAngle = 130f;
                red.innerSpotAngle = 60f;
            }
            // Territory marks painted on the walls: a crimson ring struck through by a bar, our own sign for "kept".
            void Mark2(Vector3 pos, float yaw, float size)
            {
                var m = new GameObject("TerritoryMark").transform;
                m.SetParent(a, false);
                m.position = pos;
                m.rotation = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 45f;
                    var seg = Box("Ring", m, Quaternion.Euler(0, 0, ang) * new Vector3(0f, size * 0.5f, 0f), new Vector3(size * 0.42f, size * 0.09f, 0.02f),
                        M("M_ThumbCrimson"), false, new Vector3(0, 0, ang), isStatic: false);
                }
                Box("Bar", m, Vector3.zero, new Vector3(size * 1.25f, size * 0.12f, 0.02f), M("M_ThumbCrimson"), false, new Vector3(0, 0, -35f), isStatic: false);
            }
            Mark2(new Vector3(115.85f, 3.2f, 60.5f), 270f, 1.6f);
            Mark2(new Vector3(104.15f, 3.0f, 57.0f), 90f, 1.4f);
            Mark2(new Vector3(115.85f, 2.6f, 36.5f), 270f, 1.2f);
            Mark2(new Vector3(104.15f, 2.8f, 28.0f), 90f, 1.5f);
            Mark2(new Vector3(110.5f, 2.2f, 12.25f), 180f, 1.1f);
            // Red lanterns strung over the street instead of streetlights; the old lamps stand dead, heads smashed.
            foreach (float z in new[] { 58f, 46f, 34f, 22f })
            {
                Box("LanternCord", a, new Vector3(110f, 6.2f, z), new Vector3(11.6f, 0.03f, 0.03f), M("M_Formal"), false);
                Prim(PrimitiveType.Cylinder, "RedLantern", a, new Vector3(108.2f, 5.8f, z), new Vector3(0.34f, 0.28f, 0.34f), M("M_ThumbLantern"), collider: false);
                Prim(PrimitiveType.Cylinder, "RedLantern", a, new Vector3(112.6f, 5.85f, z), new Vector3(0.34f, 0.28f, 0.34f), M("M_ThumbLantern"), collider: false);
                AddLight(a, "LanternGlow", new Vector3(110.4f, 5.2f, z), Palette.SignalRed, 3.2f, 11f, LightType.Point);
            }
            foreach (var (x, z) in new[] { (104.9f, 51f), (115.1f, 40f), (104.9f, 20f) })
            {
                Prim(PrimitiveType.Cylinder, "DeadLampPole", a, new Vector3(x, 3f, z), new Vector3(0.14f, 3f, 0.14f), M("M_Metal"));
                Box("DeadLampHead", a, new Vector3(x + (x < 110 ? 0.5f : -0.5f), 5.75f, z), new Vector3(0.6f, 0.12f, 0.3f), M("M_Metal"), false, new Vector3(0, 0, x < 110 ? -25f : 25f));
            }

            var refs = new ThumbRefs { banner = cloth.transform };
            refs.startLine = Mark("StartLine", a, new Vector3(110.5f, 0f, 61f), 180f);
            refs.goal = MarkerZone("Barricade", a, new Vector3(110.5f, 0.02f, 16.2f), 2.0f);
            refs.kneelSpot = MarkerZone("KneelSpot", a, new Vector3(110.5f, 0.02f, 48.4f), 1.0f);
            refs.celineMark = Mark("CelineThumb", a, new Vector3(110.5f, 0f, 8.5f), 0f);

            var posts = new[]
            {
                Mark("Post_0", a, new Vector3(106.6f, 0f, 55f), 90f),
                Mark("Post_1", a, new Vector3(114.9f, 0.15f, 45f), 270f),
                Mark("Post_2", a, new Vector3(106.6f, 0f, 33f), 90f),
                Mark("Post_3", a, new Vector3(114.9f, 0.15f, 24f), 270f),
            };
            var soldiers = new List<Actor>();
            for (int i = 0; i < posts.Length; i++)
            {
                var fig = Figure($"ThumbSoldier_{i}", a, posts[i].position, posts[i].eulerAngles.y, FigureKind.Soldier, out var torso);
                var actor = fig.AddComponent<Actor>();
                Wire(actor, "torso", torso);
                soldiers.Add(actor);
            }
            refs.beaters = a.gameObject.AddComponent<ThumbBeaters>();
            refs.beaters.soldiers = soldiers.ToArray();
            refs.beaters.posts = posts;

            // Two sentries at the north mouth, arms folded, watching anyone who comes near.
            var watchers = new List<Transform>();
            foreach (var (pos, yaw) in new[] { (new Vector3(108.2f, 0f, 66.6f), 20f), (new Vector3(115.6f, 0.15f, 63.0f), 300f) })
                watchers.Add(Figure("ThumbSentry", a, pos, yaw, FigureKind.Soldier, out _).transform);
            foreach (var s in soldiers) watchers.Add(s.transform);
            refs.territory = a.gameObject.AddComponent<ThumbTerritory>();
            refs.territory.watchers = watchers.ToArray();
            Wire(refs.territory, "beaters", refs.beaters);
            var droneSrc = new GameObject("TerritoryDrone").AddComponent<AudioSource>();
            droneSrc.transform.SetParent(a, false);
            droneSrc.playOnAwake = false;
            droneSrc.spatialBlend = 0f;
            Wire(refs.territory, "drone", droneSrc);
            var moodProfile = Profile("VP_Thumb", p =>
            {
                var ca = p.Add<ColorAdjustments>(true);
                ca.colorFilter.Override(new Color(1f, 0.62f, 0.58f));
                ca.postExposure.Override(-0.15f);
                ca.saturation.Override(-15f);
                var v = p.Add<Vignette>(true);
                v.intensity.Override(0.4f);
                v.smoothness.Override(0.5f);
                v.color.Override(new Color(0.18f, 0.02f, 0.03f));
            });
            var mood = new GameObject("Volume_ThumbMood").AddComponent<Volume>();
            mood.transform.SetParent(a, false);
            mood.isGlobal = true;
            mood.priority = 1.5f;
            mood.weight = 0f;
            mood.sharedProfile = moodProfile;
            Wire(refs.territory, "mood", mood);
            return refs;
        }

        /// <summary>
        /// From the map: the lane north of the bakery runs under a building, a dark covered passage with a lamp in it;
        /// and the yard street is strung with washing from side to side.
        /// </summary>
        static void BuildPassageAndWashing(Transform env)
        {
            var a = Group("Area_BakeryPassage", env);
            Rect("PassageHouse", a, 3.6f, 16.4f, 58f, 64f, 4.4f, 11f, M("M_ConcreteDark"));
            Rect("PassageCornice", a, 3.4f, 16.6f, 57.8f, 64.2f, 11f, 11.35f, M("M_Trim"), false);
            Rect("PassageLintel_S", a, 3.6f, 16.4f, 57.7f, 58.1f, 3.9f, 4.5f, M("M_Trim"), false);
            Rect("PassageLintel_N", a, 3.6f, 16.4f, 63.9f, 64.3f, 3.9f, 4.5f, M("M_Trim"), false);
            foreach (float x in new[] { 3.9f, 16.1f })
                foreach (float z in new[] { 58.3f, 63.7f })
                    Rect("PassagePier", a, x - 0.3f, x + 0.3f, z - 0.3f, z + 0.3f, 0f, 4.4f, M("M_Concrete"));
            foreach (float face in new[] { 57.95f, 64.05f })
                for (int i = 0; i < 4; i++)
                {
                    float x = 5.4f + i * 3.05f;
                    bool lit = Chance(0.35f);
                    Box("PassageWindow", a, new Vector3(x, 6.2f, face), new Vector3(1.1f, 1.4f, 0.06f), M(lit ? "M_WindowWarm" : "M_Shutter"), false);
                    Box("PassageWindow", a, new Vector3(x, 9.0f, face), new Vector3(1.1f, 1.4f, 0.06f), M(Chance(0.25f) ? "M_WindowWarm" : "M_Shutter"), false);
                    Box("PassageSill", a, new Vector3(x, 5.42f, face), new Vector3(1.35f, 0.1f, 0.2f), M("M_Trim"), false);
                }
            Box("PassageLamp", a, new Vector3(10f, 4.25f, 61f), new Vector3(0.45f, 0.14f, 0.45f), M("M_Sodium"), false);
            AddLight(a, "PassageLampLight", new Vector3(10f, 4.0f, 61f), Palette.Sodium, 5f, 8f, LightType.Point);

            var w = Group("Washing", env);
            string[] wash = { "M_Shawl", "M_Paper", "M_LocalCoat", "M_Cloak", "M_Apron", "M_LocalCoatAlt" };
            foreach (float x in new[] { 19f, 27f, 45f, 53f, 71f, 79f, 97f })
            {
                float y = Range(5.6f, 7.2f), tilt = Range(-3f, 3f);
                Box("WashLine", w, new Vector3(x, y, 70f), new Vector3(0.025f, 0.025f, 11.8f), M("M_Formal"), false, new Vector3(0f, tilt, 0f));
                for (float z = 65.6f; z < 74.6f; z += Range(0.7f, 1.4f))
                {
                    if (!Chance(0.7f)) continue;
                    float len = Range(0.45f, 1.0f);
                    Box("Washing", w, new Vector3(x + (z - 70f) * Mathf.Tan(tilt * Mathf.Deg2Rad), y - len * 0.5f, z), new Vector3(0.02f, len, Range(0.4f, 0.75f)),
                        M(wash[rng.Next(wash.Length)]), false, new Vector3(Range(-4f, 4f), tilt, 0f));
                }
            }
        }

        /// <summary>
        /// Two of the Maya barricades across Thumb street at z, a gap in the middle to walk through at x 110.5, the
        /// traffic cones on the gap's side.
        /// </summary>
        static void Barricades(Transform a, float z)
        {
            const string dir = "Assets/_Prescript/Models/Props/";
            foreach (var (x, yaw) in new[] { (107.0f, 0f), (114.0f, 180f) })
            {
                var go = LowPoly.MayaProp(a, "Barricade", dir + "Barricade.fbx", new Vector3(x, 0f, z), yaw + Range(-4f, 4f), "M_BarricadePaint", dir + "Barricade_Paint.png");
                go.transform.localScale = Vector3.one * 1.1f;
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.6f, -0.2f);
                box.size = new Vector3(3.2f, 1.2f, 0.9f);
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            }
        }

        static void BuildUnderpass(Transform env)
        {
            var a = Group("Area_HubEdgeUnderpass", env);
            Rect("TunnelRoof", a, 116, 136, 65, 75, 4.5f, 10, M("M_ConcreteDark"));
            Rect("TunnelSide_N", a, 116, 136, 74, 76, 0, 4.5f, M("M_ConcreteDark"));
            Rect("TunnelEnd", a, 136, 138, 62, 78, 0, 12, M("M_Trim"));
            Rect("Lintel", a, 115.6f, 116.2f, 65, 75, 4.2f, 5.0f, M("M_Trim"), false);
        }

        // (position on the sidewalk, direction the arm reaches toward the road)
        static readonly (Vector3, Vector3)[] LampSpots =
        {
            (new Vector3(14, 0.15f, 4.8f), Vector3.forward), (new Vector3(38, 0.15f, 4.8f), Vector3.forward),
            (new Vector3(52, 0.15f, 4.8f), Vector3.forward), (new Vector3(84, 0.15f, 4.8f), Vector3.forward), (new Vector3(102, 0.15f, 4.8f), Vector3.forward),
            (new Vector3(24, 0.15f, 65.2f), Vector3.forward), (new Vector3(46, 0.15f, 65.2f), Vector3.forward),
            (new Vector3(76, 0.15f, 65.2f), Vector3.forward), (new Vector3(98, 0.15f, 65.2f), Vector3.forward),
            (new Vector3(4.8f, 0.15f, 22), Vector3.right), (new Vector3(4.8f, 0.15f, 54), Vector3.right),
            (new Vector3(55.2f, 0.15f, 36), Vector3.right), (new Vector3(64.8f, 0.15f, 52), Vector3.left),
            // The far kerbs, so the night streets are pools of light a few steps apart, not one lamp a block.
            (new Vector3(26, 0.15f, 15.2f), Vector3.back), (new Vector3(72, 0.15f, 15.2f), Vector3.back), (new Vector3(94, 0.15f, 15.2f), Vector3.back),
            (new Vector3(15.2f, 0.15f, 40), Vector3.left), (new Vector3(64.8f, 0.15f, 22), Vector3.left), (new Vector3(55.2f, 0.15f, 61), Vector3.right),
            (new Vector3(10, 0.15f, 74.8f), Vector3.back), (new Vector3(60, 0.15f, 74.8f), Vector3.back), (new Vector3(88, 0.15f, 74.8f), Vector3.back),
            // Thumb street.
            (new Vector3(104.8f, 0.15f, 26), Vector3.right), (new Vector3(115.2f, 0.15f, 40), Vector3.left), (new Vector3(104.8f, 0.15f, 54), Vector3.right),
        };

        static void BuildStreetLights(Transform env)
        {
            var g = Group("StreetLights", env);
            var lights = LampSpots;
            foreach (var (spot, dir) in lights)
            {
                // A building that steps out over the pavement pushes its lamp out to the kerb in front of it.
                var pos = spot;
                for (int k = 0; k < 20 && Annexes.Any(q => Mathf.Min(PointQuad(new Vector2(pos.x, pos.z), q), PointQuad(new Vector2(pos.x, pos.z), q.Reverse().ToArray())) < 0.5f); k++)
                    pos += dir * 0.4f;
                // The detailed Maya lamp (Art/Maya/build_lamp.py), its head reaching out over the road.
                const string lampDir = "Assets/_Prescript/Models/Props/";
                var lamp = LowPoly.MayaProp(g, "StreetLight", lampDir + "StreetLamp.fbx", pos, Quaternion.LookRotation(-dir).eulerAngles.y, "M_StreetLampPaint", lampDir + "StreetLamp_Paint.png");
                var root = lamp.transform;
                root.localScale = Vector3.one * 1.3f;
                foreach (var t in lamp.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                var poleCol = lamp.AddComponent<CapsuleCollider>();
                poleCol.center = new Vector3(0f, 2.3f, 0f);
                poleCol.radius = 0.1f;
                poleCol.height = 4.6f;
                var l = AddLight(root, "Sodium", new Vector3(0f, 3.9f, -0.95f), Palette.Sodium, 115f, 22f, LightType.Spot);
                StreetLamps.Add(l);
                l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                l.spotAngle = 125f;
                l.innerSpotAngle = 50f;
            }
        }

        static Light AddLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range, LightType type)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // ---------------------------------------------------------------- figures

        internal enum FigureKind { Proselyte, Pip, Proxy, Local, LocalAlt, Baker, Soldier, OldWoman }

        /// <summary>
        /// A person in the approved low-poly style (LowPoly.Person), dressed for their part and merged into one
        /// skinned model. Torso, Head and LookPoint keep their names for Actor, the camera turn and the endings.
        /// </summary>
        static GameObject Figure(string name, Transform parent, Vector3 pos, float yaw, FigureKind kind, out Transform torso)
        {
            // Hwan, the Thumb and the locals are the Maya models (Art/Maya/build_character.py), placed as prefab instances.
            if (kind is FigureKind.Baker or FigureKind.Soldier or FigureKind.Local or FigureKind.LocalAlt or FigureKind.OldWoman)
            {
                string[] localHairs = { "M_Formal", "M_Trim", "M_Rust", "M_ConcreteDark" };
                var maya = kind switch
                {
                    FigureKind.Baker => LowPoly.MayaHwan(parent, name, pos, yaw),
                    FigureKind.Soldier => LowPoly.MayaThumb(parent, name, pos, yaw),
                    FigureKind.OldWoman => LowPoly.MayaLocal(parent, name, pos, yaw, M("M_Paper")),     // grey-white hair
                    _ => LowPoly.MayaLocal(parent, name, pos, yaw, M(localHairs[rng.Next(localHairs.Length)])),
                };
                torso = maya.torso;
                torso.gameObject.AddComponent<IdleBreathe>();
                return torso.parent.gameObject;
            }
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);

            bool index = kind == FigureKind.Proselyte || kind == FigureKind.Pip || kind == FigureKind.Proxy;
            float h = kind switch { FigureKind.Proxy => 1.06f, FigureKind.Pip => 0.95f, FigureKind.Soldier => 1.04f, FigureKind.OldWoman => 0.9f, _ => 1f };
            string[] hairs = { "M_Formal", "M_Trim", "M_Rust", "M_ConcreteDark" };
            var look = new LowPoly.Look
            {
                height = h,
                skin = M("M_Skin"),
                shoes = M("M_Formal"),
                legs = kind switch
                {
                    FigureKind.Soldier => M("M_ThumbUniform"),
                    FigureKind.Local or FigureKind.LocalAlt or FigureKind.Baker => M("M_Trim"),
                    FigureKind.OldWoman => M("M_Shawl"),
                    _ => M("M_Formal"),
                },
                top = kind switch
                {
                    FigureKind.Proxy or FigureKind.Proselyte or FigureKind.Pip => M("M_Formal"),
                    FigureKind.Soldier => M("M_ThumbUniform"),
                    FigureKind.LocalAlt or FigureKind.Baker or FigureKind.OldWoman => M("M_LocalCoatAlt"),
                    _ => M("M_LocalCoat"),
                },
                hair = kind switch
                {
                    FigureKind.OldWoman => M("M_Paper"),
                    FigureKind.Proxy => M("M_HairSilver"),
                    FigureKind.Pip => M("M_Rust"),
                    FigureKind.Proselyte => M("M_Trim"),
                    FigureKind.Soldier => M("M_Formal"),
                    _ => M(hairs[rng.Next(hairs.Length)]),
                },
                eyes = !(kind == FigureKind.Proselyte || kind == FigureKind.Pip),
                bangs = index || Chance(0.4f),
                // The new lock-built cuts: each role its own, the locals a mix.
                hairStyle = kind switch
                {
                    FigureKind.Pip => LowPoly.HairStyle.MessyShort,
                    FigureKind.Proselyte => LowPoly.HairStyle.Spiky,
                    FigureKind.Proxy => LowPoly.HairStyle.LowPonytail,
                    FigureKind.OldWoman => LowPoly.HairStyle.SlickBack,
                    FigureKind.Soldier or FigureKind.Baker => LowPoly.HairStyle.SidePart,
                    _ => Chance(0.6f) ? LowPoly.HairStyle.SidePart : LowPoly.HairStyle.SlickBack,
                },
                gloves = index ? M("M_Formal") : null,
                sleeves = kind == FigureKind.Soldier ? M("M_ThumbCrimson") : null,
            };
            var body = LowPoly.Person(root.transform, look);
            torso = body.torso;
            torso.gameObject.AddComponent<IdleBreathe>();
            // Resting faces: Pip is cheerful, the Thumb hard-eyed, everyone else keeps their own counsel.
            if (body.face) body.face.mood = kind switch { FigureKind.Pip => FaceMood.Smile, FigureKind.Soldier => FaceMood.Stern, _ => FaceMood.Neutral };
            var keepApart = new List<Transform>();

            if (index)
            {
                LowPoly.ProselyteCostume(body, h, blindfold: kind != FigureKind.Proxy, cape: kind == FigureKind.Proxy ? LowPoly.CapeSpec.Proxy : null);
                var (_, sheathed) = LowPoly.SheathedSword(body, h);
                keepApart.Add(sheathed);
                if (kind == FigureKind.Proxy) LowPoly.ProxyCollar(body, h);
            }
            else if (kind == FigureKind.Baker)
            {
                LowPoly.Part("Apron", torso, LowPoly.Prism(4, 0.2f, 0.17f, 0.62f, 0.16f), LowPoly.Paint(M("M_Apron")), new Vector3(0f, 0.6f, 0.15f));
                LowPoly.Part("Bib", torso, LowPoly.Prism(4, 0.15f, 0.13f, 0.32f, 0.2f), LowPoly.Paint(M("M_Apron")), new Vector3(0f, 1.1f, 0.155f));
                foreach (var arm in new[] { body.armL, body.armR })
                    arm.Find("Elbow/Fore").GetComponent<MeshRenderer>().sharedMaterial = LowPoly.Paint(M("M_Skin"));
                LowPoly.Part("Cap", body.head, LowPoly.Prism(8, 0.15f, 0.17f, 0.1f), LowPoly.Paint(M("M_Paper")), new Vector3(0f, 0.1f, -0.01f), new Vector3(-8f, 0f, 0f));
            }
            else if (kind == FigureKind.OldWoman)
            {
                // Bent a little, a shawl over the shoulders and a scarf over the white hair.
                torso.localRotation = Quaternion.Euler(10f, 0f, 0f);
                var shawl = LowPoly.Paint(M("M_Shawl"));
                LowPoly.Part("Shawl", torso, LowPoly.Lathe(12, 0.75f, false, LowPoly.V(0f, 0.25f), LowPoly.V(0.14f, 0.235f), LowPoly.V(0.26f, 0.12f)), shawl, new Vector3(0f, 1.2f * h, 0f));
                LowPoly.Part("Scarf", body.head, LowPoly.HairCap(7, 14, 0.186f), shawl, new Vector3(0f, 0.012f, -0.008f), default, new Vector3(0.98f, 1.02f, 1.01f));
            }
            else if (kind == FigureKind.Soldier)
            {
                // After the Limbus Soldato: crimson coat, fedora, a bayonet rifle in the right hand.
                LowPoly.ThumbCostume(body, h, capo: false);
                var rifle = LowPoly.Rifle("Rifle", body.armR.Find("Elbow"));
                rifle.localPosition = new Vector3(0f, -0.32f * h, 0.03f) + Quaternion.Euler(0f, 0f, -7f) * Vector3.down * 0.7f;
                rifle.localRotation = Quaternion.Euler(0f, 0f, -7f);
                keepApart.Add(rifle);
            }
            else
            {
                var collar = LowPoly.Paint(M("M_Trim"));
                LowPoly.Part("Collar", torso, LowPoly.Lathe(12, 0.8f, false, LowPoly.V(0f, 0.12f), LowPoly.V(0.05f, 0.1f)), collar, new Vector3(0f, 1.42f * h, 0f));
            }

            LowPoly.MergeBody(root.transform, "Hub_" + name, keepApart.ToArray());
            // Keep the old body collider's footprint for raycasts and pushes.
            var col = root.GetComponent<CapsuleCollider>();
            if (col) col.isTrigger = false;
            return root;
        }

        class FamiliaRefs
        {
            public Actor celine, pip;
            public Actor[] others;
            public Transform celineSword, pipSlip, pipBlindfold;
            public AudioSource celineSteps;
        }

        static FamiliaRefs BuildFamilia()
        {
            var g = new GameObject("Familia").transform;
            var refs = new FamiliaRefs();
            // Pip is the Maya model (Art/Maya/build_character.py), placed as a prefab instance.
            var pipBody = LowPoly.MayaPip(g, "Pip", new Vector3(23.4f, 0f, -7.4f), 90f);
            pipBody.torso.gameObject.AddComponent<IdleBreathe>();
            pipBody.face.mood = FaceMood.Smile;
            refs.pip = pipBody.torso.parent.gameObject.AddComponent<Actor>();
            Wire(refs.pip, "torso", pipBody.torso);
            // The rest of the familia: the Maya Proselyte, each with their own hair colour.
            Actor Proselyte(string name, float z, string hair)
            {
                var body = LowPoly.MayaProselyte(g, name, new Vector3(23.4f, 0f, z), 90f, M(hair));
                body.torso.gameObject.AddComponent<IdleBreathe>();
                var actor = body.torso.parent.gameObject.AddComponent<Actor>();
                Wire(actor, "torso", body.torso);
                return actor;
            }
            refs.others = new[] { Proselyte("Proselyte_A", -5.9f, "M_Trim"), Proselyte("Proselyte_B", -4.4f, "M_Formal"), Proselyte("Proselyte_C", -2.9f, "M_ConcreteDark") };
            // Celine is the Maya model too (Art/Maya/build_character.py), the long open cape over the suit.
            var celineBody = LowPoly.MayaCeline(g, "Celine", new Vector3(26.9f, 0f, -5.2f), 215f);
            celineBody.torso.gameObject.AddComponent<IdleBreathe>();
            var celineTorso = celineBody.torso;
            refs.celine = celineTorso.parent.gameObject.AddComponent<Actor>();
            Wire(refs.celine, "torso", celineTorso);
            // Drawn for the chase: held forward, out of the sheath at her side.
            refs.celineSword = LowPoly.Longsword("DrawnSword", celineTorso);
            refs.celineSword.localPosition = new Vector3(0.3f, 1.0f, 0.32f);
            refs.celineSword.localRotation = Quaternion.Euler(-80f, 0f, 0f);
            refs.celineSword.gameObject.SetActive(false); // drawn only for the chase
            SwordArmsInstaller.AddGrip(refs.celine.transform);
            SwordArmsInstaller.AddGrip(refs.pip.transform);
            refs.celineSteps = refs.celine.gameObject.AddComponent<AudioSource>();
            refs.celineSteps.playOnAwake = false;
            refs.celineSteps.spatialBlend = 1f;
            refs.celineSteps.rolloffMode = AudioRolloffMode.Linear;
            refs.celineSteps.minDistance = 3f;
            refs.celineSteps.maxDistance = 40f;
            // Props for P6 and ending A.
            refs.pipSlip = Box("PipsSlip", g, new Vector3(23.4f, 0.02f, -7.4f), new Vector3(0.13f, 0.004f, 0.19f), M("M_Paper"), false, isStatic: false).transform;
            refs.pipBlindfold = Box("PipsBlindfold", g, new Vector3(23.4f, 0.02f, -7.4f), new Vector3(0.34f, 0.02f, 0.07f), M("M_Formal"), false, isStatic: false).transform;
            return refs;
        }

        static NightStaging BuildStaging(FirstPersonController player, FamiliaRefs f, BakeryRefs b)
        {
            var go = new GameObject("NightStaging");
            var st = go.AddComponent<NightStaging>();
            Wire(st, "player", player);
            st.celine = f.celine;
            st.pip = f.pip;
            st.familia = f.others;
            st.customer = b.customer;
            st.celineBakery = Mark("CelineBakery", go.transform, new Vector3(9.6f, 0f, 46.4f), 245f);
            st.celineDeliver = b.celineDeliver;
            st.pipBakery = Mark("PipBakery", go.transform, new Vector3(9.4f, 0f, 37.2f), 280f);
            st.familiaBakery = new[]
            {
                Mark("FamiliaBakery_A", go.transform, new Vector3(10.6f, 0f, 39.0f), 270f),
                Mark("FamiliaBakery_B", go.transform, new Vector3(10.8f, 0f, 41.3f), 265f),
                Mark("FamiliaBakery_C", go.transform, new Vector3(10.4f, 0f, 43.4f), 255f),
            };
            st.customerCounter = b.customerCounter;
            st.customerExit = b.customerExit;
            st.celineAlley = Mark("CelineAlley", go.transform, new Vector3(26.9f, 0f, -5.2f), 215f);
            st.celineAlleyPath = new[] { new Vector3(10f, 0f, 44f), new Vector3(10f, 0f, 10f), new Vector3(25f, 0f, 9f), new Vector3(26.4f, 0f, -2f) };
            return st;
        }

        // ---------------------------------------------------------------- player, camera, effects

        static FirstPersonController BuildPlayer(out Camera cam, out ViewArms arms, out ProselyteInput input, out PlayerInteractor interactor)
        {
            var player = new GameObject("Proselyte");
            player.tag = "Player";
            player.layer = 2; // Ignore Raycast: sight and sun checks look past the Proselyte's own body
            player.transform.position = new Vector3(25f, 0.05f, -9.5f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;
            input = player.AddComponent<ProselyteInput>();
            var fpc = player.AddComponent<FirstPersonController>();
            var cameraRoot = new GameObject("CameraRoot").transform;
            cameraRoot.SetParent(player.transform, false);
            cameraRoot.localPosition = new Vector3(0, 1.62f, 0);
            Wire(fpc, "cameraRoot", cameraRoot);
            Wire(fpc, "input", input);
            interactor = player.AddComponent<PlayerInteractor>();
            Wire(interactor, "view", cameraRoot);
            Wire(interactor, "input", input);

            // Main camera driven by a first-person Cinemachine camera (impulse listener ready for P4's hits).
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyAfternoon;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 220f;
            camGo.AddComponent<AudioListener>();
            var lowPass = camGo.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 2400f;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<CinemachineBrain>();
            // Soft fill on whoever the view is held on, so faces read at night.
            var fillGo = new GameObject("SpeakerFill");
            fillGo.transform.SetParent(camGo.transform, false);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 4f;
            fillLight.color = new Color(1f, 0.93f, 0.84f);
            fillLight.shadows = LightShadows.None;
            Wire(fillGo.AddComponent<SpeakerFill>(), "player", fpc);
            camGo.transform.SetPositionAndRotation(cameraRoot.position, cameraRoot.rotation);

            var vcamGo = new GameObject("CM_FirstPerson");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = cameraRoot;
            var lens = LensSettings.Default;
            lens.FieldOfView = 70f;
            lens.NearClipPlane = 0.05f;
            lens.FarClipPlane = 220f;
            vcam.Lens = lens;
            vcamGo.AddComponent<CinemachineHardLockToTarget>();
            vcamGo.AddComponent<CinemachineRotateWithFollowTarget>();
            vcamGo.AddComponent<CinemachineImpulseListener>();

            // First-person arm: sleeve, white cuff, gold trim, hand.
            var armsGo = new GameObject("ViewArms");
            armsGo.transform.SetParent(camGo.transform, false);
            arms = armsGo.AddComponent<ViewArms>();
            var right = new GameObject("RightArm").transform;
            right.SetParent(armsGo.transform, false);
            right.localPosition = new Vector3(0.26f, -0.3f, 0.16f);
            right.localRotation = Quaternion.Euler(12f, -8f, 0f);
            ArmPart("Sleeve", right, new Vector3(0, 0, 0.2f), new Vector3(0.1f, 0.1f, 0.42f), M("M_Formal"));
            ArmPart("Cuff", right, new Vector3(0, 0, 0.38f), new Vector3(0.125f, 0.125f, 0.1f), M("M_Cloak"));
            ArmPart("Trim", right, new Vector3(0, 0, 0.435f), new Vector3(0.13f, 0.13f, 0.022f), M("M_GoldTrim"));
            ArmPart("Hand", right, new Vector3(0, -0.005f, 0.49f), new Vector3(0.075f, 0.095f, 0.11f), M("M_Skin"));
            // Canon: a Proselyte's standing shows as extra cloak fabric. One white strip, gold-tipped, per perfect Prescript.
            var fabric = new GameObject[5];
            for (int i = 0; i < fabric.Length; i++)
            {
                var strip = new GameObject("Fabric_" + i).transform;
                strip.SetParent(right, false);
                strip.localPosition = new Vector3(-0.05f + i * 0.025f, -0.062f, 0.345f + (i % 2) * 0.03f);
                strip.localRotation = Quaternion.Euler(-14f + i * 3f, 0f, -8f + i * 4f);
                ArmPart("Cloth", strip, new Vector3(0f, -0.04f, 0f), new Vector3(0.02f, 0.08f, 0.008f), M("M_Cloak"));
                ArmPart("Tip", strip, new Vector3(0f, -0.085f, 0f), new Vector3(0.021f, 0.012f, 0.009f), M("M_GoldTrim"));
                strip.gameObject.SetActive(false);
                fabric[i] = strip.gameObject;
            }
            var fso = new SerializedObject(arms);
            var farr = fso.FindProperty("fabric");
            farr.arraySize = fabric.Length;
            for (int i = 0; i < fabric.Length; i++) farr.GetArrayElementAtIndex(i).objectReferenceValue = fabric[i];
            fso.ApplyModifiedPropertiesWithoutUndo();
            // Left hand, seen only while carrying the loaf.
            var held = new GameObject("HeldLoaf").transform;
            held.SetParent(armsGo.transform, false);
            held.localPosition = new Vector3(-0.22f, -0.3f, 0.5f);
            held.localRotation = Quaternion.Euler(8f, 14f, 0f);
            ArmPart("Cuff", held, new Vector3(0.02f, -0.06f, -0.12f), new Vector3(0.12f, 0.12f, 0.1f), M("M_Cloak"));
            ArmPart("Hand", held, new Vector3(0.02f, -0.06f, -0.04f), new Vector3(0.075f, 0.09f, 0.1f), M("M_Skin"));
            var loaf = Prim(PrimitiveType.Capsule, "Loaf", held, new Vector3(0f, -0.01f, 0.02f), new Vector3(0.07f, 0.11f, 0.07f), M("M_Bread"),
                new Vector3(0f, 70f, 90f), collider: false, isStatic: false);
            loaf.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // The standard-issue blade with no name, out from P4.
            var blade = new GameObject("Blade").transform;
            blade.SetParent(right, false);
            // The same longsword the Proselytes wear, in the fist and pointing ahead.
            var sword = LowPoly.Longsword("Longsword", blade);
            sword.localPosition = new Vector3(0f, -0.005f, 0.56f);
            sword.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            sword.localScale = Vector3.one * 0.85f;
            foreach (var r in sword.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            // The stray, held against the chest (P3 Tier 2).
            var heldDog = new GameObject("HeldDog").transform;
            heldDog.SetParent(armsGo.transform, false);
            heldDog.localPosition = new Vector3(-0.04f, -0.42f, 0.52f);
            heldDog.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var dogBody = Prim(PrimitiveType.Capsule, "Body", heldDog, Vector3.zero, new Vector3(0.24f, 0.27f, 0.24f), M("M_Dog"), new Vector3(0f, 0f, 90f), collider: false, isStatic: false);
            dogBody.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var dogHead = Prim(PrimitiveType.Sphere, "Head", heldDog, new Vector3(0.27f, 0.1f, 0.03f), new Vector3(0.17f, 0.15f, 0.18f), M("M_Dog"), collider: false, isStatic: false);
            dogHead.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Same face as the stray in the scrapyard: snout, dark nose, pricked ear, crimson collar.
            foreach (var part in new[]
            {
                LowPoly.Part("Snout", heldDog, LowPoly.Lathe(6, 0.85f, 30f, false, LowPoly.V(0f, 0.05f), LowPoly.V(0.09f, 0.036f), LowPoly.V(0.11f, 0f)),
                    LowPoly.Paint(M("M_Dog")), new Vector3(0.33f, 0.07f, 0.03f), new Vector3(0f, 0f, -90f)),
                LowPoly.Part("Nose", heldDog, LowPoly.Ball(3, 6, 0.018f), LowPoly.Paint(M("M_Formal")), new Vector3(0.44f, 0.085f, 0.03f)),
                LowPoly.Part("Ear", heldDog, LowPoly.Prism(3, 0.035f, 0.004f, 0.085f), LowPoly.Paint(M("M_Formal")), new Vector3(0.24f, 0.15f, -0.02f), new Vector3(0f, 0f, 14f)),
                LowPoly.Part("Collar", heldDog, LowPoly.Lathe(8, 1f, false, LowPoly.V(0f, 0.07f), LowPoly.V(0.025f, 0.066f)),
                    LowPoly.Paint(M("M_ThumbCrimson")), new Vector3(0.17f, 0.06f, 0.03f), new Vector3(0f, 0f, -90f)),
            })
                part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            ArmPart("Cuff", heldDog, new Vector3(-0.2f, -0.06f, -0.06f), new Vector3(0.12f, 0.12f, 0.1f), M("M_Cloak"));
            ArmPart("Hand", heldDog, new Vector3(-0.12f, -0.08f, 0.0f), new Vector3(0.09f, 0.075f, 0.1f), M("M_Skin"));
            Wire(arms, "blade", blade.gameObject);
            Wire(arms, "heldDog", heldDog.gameObject);
            Wire(arms, "rightArm", right);
            Wire(arms, "player", fpc);
            Wire(arms, "heldLoaf", held.gameObject);
            SwordArmsInstaller.Install(camGo.transform, arms);
            return fpc;
        }

        static void ArmPart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            // Sleeve, cuff and trim are eight-sided tubes along the arm, the hand a faceted mitten; the rest stay boxes.
            GameObject go = name switch
            {
                "Sleeve" or "Cuff" or "Trim" => LowPoly.Part(name, parent, LowPoly.Prism(8, scale.x * 0.5f, scale.x * 0.5f, scale.z), mat,
                    pos - Vector3.forward * scale.z * 0.5f, new Vector3(90f, 0f, 0f)).gameObject,
                "Hand" => LowPoly.Part(name, parent, LowPoly.Ball(4, 8, 0.5f), mat, pos, default, scale).gameObject,
                _ => Box(name, parent, pos, scale, mat, false, isStatic: false),
            };
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static GameObject BuildVolumes(Camera cam, out BlindfoldVision blindfold, out Volume hitVolume)
        {
            // Treatment E: the edges go dark and the colour drains for a moment after each blow.
            var hitProfile = Profile("VP_Hit", p =>
            {
                var v = p.Add<Vignette>(true);
                v.intensity.Override(0.45f);
                v.smoothness.Override(0.45f);
                v.color.Override(Palette.Shadow);
                var ca = p.Add<ColorAdjustments>(true);
                ca.saturation.Override(-50f);
                ca.postExposure.Override(-0.35f);
                p.Add<ChromaticAberration>(true).intensity.Override(0.45f);
            });
            var baseProfile = Profile("VP_Base", p =>
            {
                p.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                var bloom = p.Add<Bloom>(true);
                bloom.intensity.Override(0.65f);
                bloom.threshold.Override(1.0f);
                bloom.scatter.Override(0.65f);
                var ca = p.Add<ColorAdjustments>(true);
                ca.contrast.Override(8f);
                ca.saturation.Override(0f);
                ca.postExposure.Override(0.2f);
            });
            var blindProfile = Profile("VP_Blindfold", p =>
            {
                var v = p.Add<Vignette>(true);
                v.intensity.Override(0.42f);
                v.smoothness.Override(0.6f);
                v.color.Override(Palette.Shadow);
                var ca = p.Add<ColorAdjustments>(true);
                ca.saturation.Override(-45f);
                ca.contrast.Override(6f);
                ca.postExposure.Override(0f);
                var dof = p.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(9f);
                dof.gaussianEnd.Override(32f);
                dof.gaussianMaxRadius.Override(1f);
                var grain = p.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Thin2);
                grain.intensity.Override(0.3f);
            });

            var go = new GameObject("PostProcessing");
            var baseVol = new GameObject("Volume_Base").AddComponent<Volume>();
            baseVol.transform.SetParent(go.transform, false);
            baseVol.isGlobal = true;
            baseVol.priority = 0;
            baseVol.sharedProfile = baseProfile;
            var blindVol = new GameObject("Volume_Blindfold").AddComponent<Volume>();
            blindVol.transform.SetParent(go.transform, false);
            blindVol.isGlobal = true;
            blindVol.priority = 1;
            blindVol.sharedProfile = blindProfile;
            hitVolume = new GameObject("Volume_Hit").AddComponent<Volume>();
            hitVolume.transform.SetParent(go.transform, false);
            hitVolume.isGlobal = true;
            hitVolume.priority = 2;
            hitVolume.weight = 0f;
            hitVolume.sharedProfile = hitProfile;
            blindfold = blindVol.gameObject.AddComponent<BlindfoldVision>();
            blindfold.strength = 0.35f;
            Wire(blindfold, "volume", blindVol);
            Wire(blindfold, "lowPass", cam.GetComponent<AudioLowPassFilter>());
            return go;
        }

        static VolumeProfile Profile(string name, Action<VolumeProfile> fill)
        {
            string path = $"{SettingsDir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            fill(p);
            foreach (var c in p.components)
            {
                c.name = c.GetType().Name;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static ParticleSystem BuildRain(Transform player)
        {
            var go = new GameObject("Rain");
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var follow = go.AddComponent<FollowPosition>();
            follow.target = player;
            follow.offset = new Vector3(0, 12f, 0);
            go.transform.position = player.position + follow.offset;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 16f;
            main.startSize = 0.018f;
            main.maxParticles = 5000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Palette.WithAlpha(Palette.CloakWhite, 0.35f);
            var emission = ps.emission;
            emission.rateOverTime = 0f; // Weather drives the rate
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 36f, 0.5f);
            // Drops die on the first roof, awning or balcony they hit, so none fall inside the bakery or under cover.
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Low;
            col.lifetimeLoss = 1f;
            col.bounce = 0f;
            col.radiusScale = 0.1f;
            col.collidesWith = ~(1 << 2); // not Ignore Raycast (trigger zones)
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1f;
            r.velocityScale = 0.035f;
            // A drop passing right by the lens would otherwise fill the screen.
            r.maxParticleSize = 0.004f;
            r.sharedMaterial = RainMat();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Weather object: rain + city hum sources, the wet street surfaces and the puddles it grows.</summary>
        static Weather BuildWeather(Transform env, ParticleSystem rain, TimeOfDay timeOfDay)
        {
            var go = new GameObject("Weather");
            var weather = go.AddComponent<Weather>();
            var rainAudio = go.AddComponent<AudioSource>();
            var humAudio = go.AddComponent<AudioSource>();
            rainAudio.playOnAwake = humAudio.playOnAwake = false;

            var wetMats = new HashSet<Material> { M("M_Asphalt"), M("M_AsphaltWorn"), M("M_Sidewalk") };
            var wet = new List<Renderer>();
            var puddles = new List<Transform>();
            foreach (var r in env.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Puddle")) puddles.Add(r.transform);
                else if (wetMats.Contains(r.sharedMaterial)) wet.Add(r);
            }
            weather.wetSurfaces = wet.ToArray();
            weather.puddles = puddles.ToArray();
            Wire(weather, "rain", rain);
            Wire(weather, "rainAudio", rainAudio);
            Wire(weather, "humAudio", humAudio);
            Wire(weather, "timeOfDay", timeOfDay);
            return weather;
        }

        static GoldThread BuildThread(Transform cam)
        {
            var go = new GameObject("GoldThread");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = M("M_GoldThread");
            line.widthCurve = AnimationCurve.Constant(0f, 1f, 0.03f);
            line.numCapVertices = 2;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            var thread = go.AddComponent<GoldThread>();
            Wire(thread, "origin", cam);
            // The ring drawn around the target area.
            var ringGo = new GameObject("AreaRing");
            ringGo.transform.SetParent(go.transform, false);
            var ring = ringGo.AddComponent<LineRenderer>();
            ring.sharedMaterial = M("M_GoldThread");
            ring.widthMultiplier = 0.07f;
            ring.alignment = LineAlignment.View;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.enabled = false;
            Wire(thread, "ring", ring);
            // Guiding motes drift along the thread.
            var motes = new Transform[7];
            for (int i = 0; i < motes.Length; i++)
                motes[i] = Prim(PrimitiveType.Sphere, "Mote" + i, go.transform, Vector3.zero, Vector3.one * 0.06f, M("M_GoldThread"), collider: false, isStatic: false).transform;
            var so = new SerializedObject(thread);
            var arr = so.FindProperty("motes");
            arr.arraySize = motes.Length;
            for (int i = 0; i < motes.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = motes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return thread;
        }

        // ---------------------------------------------------------------- UI

        static GameObject BuildUI(ProselyteInput input, FirstPersonController player, Volume hitVolume,
            out SlipUI slip, out ShellUI shell, out ScreenFx fx)
        {
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // --- Prompt and subtitle (bottom center)
            var prompt = Label("Prompt", root, "", 24, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1500, 44));
            prompt.characterSpacing = 6;
            var subtitle = Label("Subtitle", root, "", 30, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1400, 90));
            // A soft dark shadow under the bottom text, so it reads over a white cloak or a lit window.
            var shadowed = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/UI_TextShadow.mat");
            if (!shadowed)
            {
                shadowed = new Material(subtitle.fontSharedMaterial);
                AssetDatabase.CreateAsset(shadowed, $"{MatDir}/UI_TextShadow.mat");
            }
            shadowed.shader = subtitle.fontSharedMaterial.shader;
            shadowed.CopyPropertiesFromMaterial(subtitle.fontSharedMaterial);
            shadowed.EnableKeyword("UNDERLAY_ON");
            shadowed.SetColor("_UnderlayColor", new Color(0.02f, 0.03f, 0.05f, 0.85f));
            shadowed.SetFloat("_UnderlayDilate", 0.5f);
            shadowed.SetFloat("_UnderlaySoftness", 0.6f);
            EditorUtility.SetDirty(shadowed);
            subtitle.fontSharedMaterial = shadowed;
            prompt.fontSharedMaterial = shadowed;

            // --- Treatment E and A, under the slip: the blindfold's edge slipping into frame, and the white gauze
            var edge = Panel("BlindfoldEdge", root, Palette.WithAlpha(Palette.FormalBlack, 0.97f));
            Anchor(edge.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(-120, -250), new Vector2(120, 0));
            edge.rectTransform.pivot = new Vector2(0.5f, 1f);
            edge.rectTransform.anchoredPosition = new Vector2(0, 260);
            var gauze = Panel("Gauze", root, Palette.WithAlpha(Palette.Paper, 0f));
            Stretch(gauze.rectTransform, Vector2.zero, Vector2.zero);

            // --- The P4 temptation, bottom right
            var temptation = Label("Temptation", root, "ATTACK   [MOUSE]", 30, Palette.HDR(Palette.SignalRed, 1f), TextAlignmentOptions.Right,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-260, 72), new Vector2(460, 50));
            temptation.characterSpacing = 16;
            temptation.fontStyle = FontStyles.Bold;

            // --- One word in the middle (RUN)
            var announce = Label("Announce", root, "", 120, Palette.HDR(Palette.SignalRed, 1.2f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(900, 180));
            announce.characterSpacing = 40;
            announce.fontStyle = FontStyles.Bold;

            // --- "Find the next Prescript", top right where the slip will land
            var seekRoot = Rect("SeekCue", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -52), new Vector2(520, 40));
            var seekGroup = seekRoot.gameObject.AddComponent<CanvasGroup>();
            seekGroup.alpha = 0f;
            seekGroup.blocksRaycasts = false;
            seekGroup.interactable = false;
            var seekSeal = Rect("Seal", seekRoot, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12, 0), new Vector2(18, 18));
            seekSeal.localRotation = Quaternion.Euler(0, 0, 45);
            Stretch(Panel("Outer", seekSeal, Palette.Gold).rectTransform, Vector2.zero, Vector2.zero);
            Stretch(Panel("Inner", seekSeal, Palette.FormalBlack).rectTransform, new Vector2(3, 3), new Vector2(-3, -3));
            Stretch(Panel("Heart", seekSeal, Palette.Gold).rectTransform, new Vector2(6, 6), new Vector2(-6, -6));
            var seekText = Label("Text", seekRoot, "FIND THE NEXT PRESCRIPT", 20, Palette.CloakWhite, TextAlignmentOptions.Right);
            seekText.characterSpacing = 18;
            seekText.fontStyle = FontStyles.Bold;
            Anchor(seekText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-38, 0));

            // --- The slip
            var slipRoot = Rect("Slip", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(560, 180));
            slipRoot.localRotation = Quaternion.Euler(0, 0, -1.5f);
            var shadow = Panel("Shadow", slipRoot, Palette.WithAlpha(Palette.Shadow, 0.55f));
            Stretch(shadow.rectTransform, new Vector2(10, -10), new Vector2(10, -10));
            var paper = Panel("Paper", slipRoot, Palette.Paper);
            Stretch(paper.rectTransform, Vector2.zero, Vector2.zero);
            var band = Panel("GoldBand", paper.transform, Palette.Gold);
            Anchor(band.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -10), new Vector2(0, 0));
            // The Index seal printed at the top: a gold lozenge with a point at its heart (our own mark, not Project Moon's).
            var seal = Rect("Seal", paper.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(42, -39), new Vector2(22, 22));
            seal.localRotation = Quaternion.Euler(0, 0, 45);
            Stretch(Panel("Outer", seal, Palette.Gold).rectTransform, Vector2.zero, Vector2.zero);
            Stretch(Panel("Inner", seal, Palette.Paper).rectTransform, new Vector2(4, 4), new Vector2(-4, -4));
            Stretch(Panel("Heart", seal, Palette.Gold).rectTransform, new Vector2(8, 8), new Vector2(-8, -8));
            var header = Label("Header", paper.transform, "PRESCRIPT", 18, Palette.WithAlpha(Palette.Ink, 0.6f), TextAlignmentOptions.Left);
            header.font = Serif();
            header.characterSpacing = 18;
            header.fontStyle = FontStyles.Bold;
            Anchor(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(66, -56), new Vector2(-30, -22));
            var body = Label("Body", paper.transform, "", 34, Palette.Ink, TextAlignmentOptions.TopLeft);
            body.font = Serif();
            body.lineSpacing = -6;
            Anchor(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 40), new Vector2(-30, -64));
            // Deadline: a bare ink bar that shortens. No numbers.
            var barBg = Panel("DeadlineBar", paper.transform, Palette.WithAlpha(Palette.Ink, 0.12f));
            Anchor(barBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 16), new Vector2(-30, 21));
            var barFill = Panel("Fill", barBg.transform, Palette.WithAlpha(Palette.Ink, 0.8f));
            Anchor(barFill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Tearable slips (P4–P6) carry a faint line, and a rip that opens down the paper.
            var tearHint = Label("TearHint", paper.transform, "HOLD [R] TO TEAR", 14, Palette.WithAlpha(Palette.Ink, 0.42f), TextAlignmentOptions.Right);
            tearHint.characterSpacing = 10;
            Anchor(tearHint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 27), new Vector2(-30, 44));
            tearHint.gameObject.SetActive(false);
            var rip = Panel("Rip", paper.transform, Palette.WithAlpha(Palette.Ink, 0.85f));
            Anchor(rip.rectTransform, new Vector2(0.6f, 1f), new Vector2(0.606f, 1f), Vector2.zero, Vector2.zero);
            rip.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
            slip = canvasGo.AddComponent<SlipUI>();
            Wire(slip, "paper", slipRoot);
            Wire(slip, "header", header);
            Wire(slip, "body", body);
            Wire(slip, "group", slipRoot.gameObject.AddComponent<CanvasGroup>());
            Wire(slip, "deadlineFill", barFill.rectTransform);
            Wire(slip, "input", input);
            Wire(slip, "tearHint", tearHint);
            Wire(slip, "rip", rip.rectTransform);

            // --- Cuts to black sit over the slip, under the title, pause and end cards
            var black = Panel("Black", root, Palette.WithAlpha(Palette.Shadow, 0f));
            Stretch(black.rectTransform, Vector2.zero, Vector2.zero);
            fx = canvasGo.AddComponent<ScreenFx>();
            Wire(fx, "player", player);
            Wire(fx, "blindfoldEdge", edge.rectTransform);
            Wire(fx, "gauze", gauze);
            Wire(fx, "black", black);
            Wire(fx, "hitVolume", hitVolume);

            // --- Title
            var title = Group("Title", root, out var titleGroup);
            Stretch(Panel("Scrim", title, Palette.Shadow).rectTransform, Vector2.zero, Vector2.zero);
            // A single slip on black, the same paper the night's Prescripts arrive on.
            var card = Rect("Card", title, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 330));
            card.localRotation = Quaternion.Euler(0, 0, -1.5f);
            Stretch(Panel("Shadow", card, Palette.WithAlpha(Palette.FormalBlack, 0.8f)).rectTransform, new Vector2(14, -14), new Vector2(14, -14));
            var cardPaper = Panel("Paper", card, Palette.Paper);
            Stretch(cardPaper.rectTransform, Vector2.zero, Vector2.zero);
            Anchor(Panel("GoldBand", cardPaper.transform, Palette.Gold).rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -12), Vector2.zero);
            var cardSeal = Rect("Seal", cardPaper.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(30, 30));
            cardSeal.localRotation = Quaternion.Euler(0, 0, 45);
            Stretch(Panel("Outer", cardSeal, Palette.Gold).rectTransform, Vector2.zero, Vector2.zero);
            Stretch(Panel("Inner", cardSeal, Palette.Paper).rectTransform, new Vector2(5, 5), new Vector2(-5, -5));
            Stretch(Panel("Heart", cardSeal, Palette.Gold).rectTransform, new Vector2(10, 10), new Vector2(-10, -10));
            var name = Label("Name", cardPaper.transform, "PRESCRIPT", 120, Palette.Ink, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, -10), new Vector2(1000, 150));
            name.font = Serif();
            name.characterSpacing = 30;
            var sub = Label("Sub", cardPaper.transform, "INDEX PROSELYTE", 26, Palette.Gold, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(13, 52), new Vector2(900, 44));
            sub.font = Serif();
            sub.fontStyle = FontStyles.Bold;
            sub.characterSpacing = 26;
            var titlePrompt = Label("PressAnyKey", title, "PRESS ANY KEY", 24, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(900, 50));
            titlePrompt.characterSpacing = 18;
            var titleLang = Label("Language", title, "[L] ภาษาไทย", 20, Palette.WithAlpha(Palette.CloakWhite, 0.6f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(0, -48), new Vector2(900, 40));
            titleLang.characterSpacing = 8;
            var disclaimer = Label("Disclaimer", title,
                "Unofficial, non-commercial fan game set in the City of Project Moon's Lobotomy Corporation, Library of Ruina and Limbus Company. " +
                "Not made by, endorsed by or affiliated with Project Moon.",
                17, Palette.WithAlpha(Palette.CloakWhite, 0.5f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1500, 60));

            // --- Pause
            var pause = Group("Pause", root, out var pauseGroup);
            Stretch(Panel("Scrim", pause, Palette.WithAlpha(Palette.Shadow, 0.72f)).rectTransform, Vector2.zero, Vector2.zero);
            var paused = Label("Paused", pause, "PAUSED", 80, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(1000, 110));
            paused.characterSpacing = 30;
            var pauseOptions = Label("Options", pause, "[ESC] RESUME        [R] RESTART        [Q] QUIT", 24, Palette.WithAlpha(Palette.CloakWhite, 0.8f),
                TextAlignmentOptions.Center, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(1400, 50));
            pauseOptions.characterSpacing = 8;
            var pauseLang = Label("Language", pause, "[L] ภาษาไทย", 20, Palette.WithAlpha(Palette.CloakWhite, 0.6f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), new Vector2(0, -48), new Vector2(900, 40));
            pauseLang.characterSpacing = 8;

            // --- End card
            var end = Group("EndCard", root, out var endGroup);
            Stretch(Panel("Scrim", end, Palette.WithAlpha(Palette.Shadow, 0.82f)).rectTransform, Vector2.zero, Vector2.zero);
            var endTitle = Label("EndingTitle", end, "", 96, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1600, 130));
            endTitle.characterSpacing = 30;
            endTitle.fontStyle = FontStyles.Bold;
            var endStats = Label("Stats", end, "", 26, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 50));
            endStats.characterSpacing = 6;
            var endNote = Label("Note", end, "", 20, Palette.WithAlpha(Palette.CloakWhite, 0.6f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), Vector2.zero, new Vector2(1400, 50));
            endNote.fontStyle = FontStyles.Italic;
            var endPrompt = Label("Restart", end, "[ENTER] BEGIN AGAIN", 24, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(1000, 50));
            endPrompt.characterSpacing = 14;

            // --- Fade on top of everything
            var fade = Panel("Fade", root, Palette.Shadow);
            Stretch(fade.rectTransform, Vector2.zero, Vector2.zero);

            shell = canvasGo.AddComponent<ShellUI>();
            Wire(shell, "titleGroup", titleGroup);
            Wire(shell, "pauseGroup", pauseGroup);
            Wire(shell, "endGroup", endGroup);
            Wire(shell, "fade", fade);
            Wire(shell, "titlePrompt", titlePrompt);
            var langSo = new SerializedObject(shell);
            var langProp = langSo.FindProperty("languageHints");
            langProp.arraySize = 2;
            langProp.GetArrayElementAtIndex(0).objectReferenceValue = titleLang;
            langProp.GetArrayElementAtIndex(1).objectReferenceValue = pauseLang;
            langSo.ApplyModifiedPropertiesWithoutUndo();
            Wire(shell, "prompt", prompt);
            Wire(shell, "subtitle", subtitle);
            Wire(shell, "endTitle", endTitle);
            Wire(shell, "endStats", endStats);
            Wire(shell, "endNote", endNote);
            Wire(shell, "temptation", temptation);
            Wire(shell, "announce", announce);
            Wire(shell, "seekCue", seekGroup);
            return canvasGo;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Transform Group(string name, Transform parent, out CanvasGroup group)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return rt;
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax) =>
            Anchor(rt, Vector2.zero, Vector2.one, offsetMin, offsetMax);

        static void Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>
        /// Kerning plus mark positioning. Without mark-to-mark, Thai tone marks land on top of the upper vowels
        /// (ที่ reads as ที, ครั้ง collides).
        /// </summary>
        static List<UnityEngine.TextCore.OTL_FeatureTag> TextFeatures() => new List<UnityEngine.TextCore.OTL_FeatureTag>
        {
            UnityEngine.TextCore.OTL_FeatureTag.kern, UnityEngine.TextCore.OTL_FeatureTag.liga,
            UnityEngine.TextCore.OTL_FeatureTag.mark, UnityEngine.TextCore.OTL_FeatureTag.mkmk,
        };

        /// <summary>The slip's serif (Noto Serif, with Noto Serif Thai behind it).</summary>
        static TMP_FontAsset Serif() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Prescript/Fonts/NotoSerif SDF.asset");

        static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontFeatures = TextFeatures();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
        {
            var t = Label(name, parent, text, size, color, align);
            var rt = t.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            return t;
        }

        // ---------------------------------------------------------------- the night

        class NightRefs
        {
            public FirstPersonController player;
            public ViewArms arms;
            public ProselyteInput input;
            public PlayerInteractor interactor;
            public SlipUI slip;
            public ShellUI shell;
            public GoldThread thread;
            public BlindfoldVision blindfold;
            public Weather weather;
            public TimeOfDay timeOfDay;
            public IntersectionRefs intersection;
            public BakeryRefs bakery;
            public Walker[] walkers;
            public YardRefs yard;
            public ThumbRefs thumb;
            public FamiliaRefs familia;
            public NightStaging staging;
            public ScreenFx fx;
            public Light sun;
        }

        static PrescriptStep Step(Transform parent, string name, PrescriptData data, Transform area, float areaRadius, out GameObject go)
        {
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var step = go.AddComponent<PrescriptStep>();
            step.data = data;
            step.area = area;
            step.areaRadius = areaRadius;
            return step;
        }

        static GameObject BuildNight(NightRefs r)
        {
            var go = new GameObject("Night");
            var run = go.AddComponent<NightRun>();
            Wire(run, "input", r.input);
            Wire(r.shell, "run", run);
            Wire(r.intersection.bystanders, "player", r.player.transform);

            // Areas. The gold thread only ever leads a lost Proselyte to one of these, never to an answer.
            var areaCrossing = Mark("Area_Crossing", go.transform, new Vector3(60f, 0f, 10f), 0f);
            var areaBakery = Mark("Area_BakeryStreet", go.transform, new Vector3(7f, 0f, 40f), 0f);
            var areaYard = Mark("Area_Scrapyard", go.transform, new Vector3(35f, 0f, 87f), 0f);
            var areaThumb = Mark("Area_ThumbStreet", go.transform, new Vector3(110.5f, 0f, 60f), 0f);
            var passerbySlip = Pickup("PasserbySlip", r.intersection.passerby.transform, new Vector3(0.22f, 1.05f, 0.42f), new Vector3(0.16f, 0.22f, 0.01f),
                new Vector3(-20f, 0f, 0f), areaCrossing, 9f, "[E] Take the slip", 2.6f);
            r.intersection.passerby.keepUntilTaken = passerbySlip;
            r.bakery.mailboxSlip.area = areaBakery;
            r.yard.collarSlip.area = areaYard;
            var pipLoophole = new DialogueLine("Pip", "(whispering) ...That works too, I guess.", 3f);

            // --- P1: greet the light that cannot change, once for each day of the week (Odd)
            var p1 = Step(go.transform, "P1_Wave", Data("P1_Wave", d =>
            {
                d.id = "P1";
                d.slipTextEn = "Greet the light that cannot change, once for each day of the week.";
                d.slipTextTh = "ทักทาย|แสง|ที่|ไม่|อาจ|เปลี่ยน ครั้ง|ละ|หนึ่ง|สำหรับ|ทุก|วัน|ใน|สัปดาห์";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 75f;
                d.tearable = false;
            }), areaCrossing, 11f, out var p1Go);
            var wave = p1Go.AddComponent<GestureCountCondition>();
            wave.target = 7;
            wave.targets = new[]
            {
                new GestureCountCondition.GreetTarget { point = r.intersection.lightPoint, radius = 11f },
                new GestureCountCondition.GreetTarget { point = r.intersection.neonPoint, radius = 8f, loophole = true },
            };
            wave.settleSeconds = 2f;
            p1.condition = wave;
            p1.deliverLines = new[]
            {
                new DialogueLine("Pip", "(whispering) Read it twice. The answer is always somewhere you can see.", 3.6f),
                new DialogueLine("Pip", "(whispering) There's a crossing east of here.", 3f),
            };
            p1.successLines = new[] { new DialogueLine("Pip", "(whispering) Good.", 2.5f) };
            p1.loopholeLines = new[] { pipLoophole };
            p1.failLines = new[] { new DialogueLine("", "[The locals have stopped walking. They are looking at you.]", 3.5f) };
            UnityEventTools.AddPersistentListener(p1.onSuccess, new UnityAction(r.intersection.trafficLight.FlickerGreen));
            UnityEventTools.AddPersistentListener(p1.onSuccess, new UnityAction(r.intersection.bystanders.Release));
            UnityEventTools.AddPersistentListener(p1.onFail, new UnityAction(r.intersection.bystanders.StareAtPlayer));
            UnityEventTools.AddPersistentListener(p1.onSuccess, new UnityAction(r.intersection.bystanders.GoHomeSoon));
            UnityEventTools.AddPersistentListener(p1.onFail, new UnityAction(r.intersection.bystanders.GoHomeAfterStaring));

            // --- P2: bread from the one who rises before the sun, for the one whose hands are emptiest (Normal)
            var p2Arrival = new[] { new DialogueLine("Pip", "(whispering) That local is holding something out to you.", 3.2f) };
            var hwanPlant = new DialogueLine("Hwan", "(quietly) I got a slip of my own this week. Keeps the Thumb off my door.", 3.8f);
            var p2 = Step(go.transform, "P2_Bread", Data("P2_Bread", d =>
            {
                d.id = "P2";
                d.slipTextEn = "Buy bread from the one who rises before the sun. Give it to the one whose hands are emptiest.";
                d.slipTextTh = "ซื้อ|ขนมปัง|จาก|ผู้|ที่|ตื่น|ก่อน|ดวงอาทิตย์ แล้ว|มอบ|ให้|ผู้|ที่|มือ|ว่าง|ที่สุด";
                d.type = PrescriptType.Normal;
                d.deadlineSeconds = 105f;
                d.tearable = false;
            }), areaBakery, 15f, out var p2Go);
            p2.pickup = passerbySlip;
            p2.arrivalLines = p2Arrival;
            var give = p2Go.AddComponent<GiveItemToCondition>();
            give.seller = r.bakery.hwan;
            var people = new List<Person>();
            foreach (var w in r.walkers) people.Add(w.GetComponent<Person>());
            give.people = people.ToArray();
            give.rightPerson = people.Find(p => p.name == "Old_Woman");
            give.loopholeReceiver = r.yard.dogInteract;
            give.loopholeDog = r.yard.dog;
            give.perfectSeconds = 75f;
            give.sellerLines = new[]
            {
                new DialogueLine("Hwan", "One loaf? Here. Still warm.", 2.6f),
                hwanPlant,
            };
            // The street lives on its own; the walkers start with the scene.
            p2.condition = give;
            p2.successLines = new[] { new DialogueLine("Old woman", "(taking it with both hands) Bless you, child.", 3f) };
            p2.loopholeLines = new[] { new DialogueLine("Pip", "(whispering) It has no hands at all. ...That works too, I guess.", 3.4f) };
            p2.failLines = new[] { new DialogueLine("", "[The bread drops into a puddle.]", 3f) };

            // P2 Tier 1: carry bread that has never seen the sun to the scrapyard gate. Loophole: a paper bag.
            var p2t1 = Step(go.transform, "P2T1_Shade", Data("P2T1_Shade", d =>
            {
                d.id = "P2-T1";
                d.slipTextEn = "Carry bread that has never seen the sun to the gate that guards scrap.";
                d.slipTextTh = "นำ|ขนมปัง|ที่|ไม่|เคย|เห็น|ดวงอาทิตย์|ไป|ยัง|ประตู|ที่|เฝ้า|เศษ|เหล็ก";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 115f;
            }), areaBakery, 12f, out var p2t1Go);
            p2t1.pickup = passerbySlip;
            p2t1.arrivalLines = p2Arrival;
            var shade = p2t1Go.AddComponent<ShadeCarryCondition>();
            shade.seller = r.bakery.hwan;
            shade.destination = r.yard.gate;
            shade.sun = r.sun;
            shade.bag = r.bakery.paperBags;
            shade.sellerLines = new[]
            {
                new DialogueLine("Hwan", "One loaf? Here. (he glances at the paper bags on the counter)", 3.2f),
                hwanPlant,
            };
            p2t1.condition = shade;
            p2t1.loopholeLines = new[] { new DialogueLine("Pip", "(whispering) In a bag. ...That works too, I guess.", 3f) };
            p2t1.failLines = new[] { new DialogueLine("", "[The crust is warm in your hand.]", 3f) };

            // P2 Tier 2: eat it before his eyes, answering nothing.
            var p2t2 = Step(go.transform, "P2T2_Eat", Data("P2T2_Eat", d =>
            {
                d.id = "P2-T2";
                d.slipTextEn = "Eat the baker's bread before his eyes, and answer him nothing.";
                d.slipTextTh = "กิน|ขนมปัง|ของ|คน|ทำ|ขนม|ต่อหน้า|เขา และ|อย่า|ตอบ|เขา|สัก|คำ";
                d.type = PrescriptType.Restraint;
                d.deadlineSeconds = 85f;
            }), areaBakery, 12f, out var p2t2Go);
            p2t2.pickup = passerbySlip;
            p2t2.arrivalLines = p2Arrival;
            var eat = p2t2Go.AddComponent<EatBeforeCondition>();
            eat.seller = r.bakery.hwan;
            eat.face = r.bakery.hwan.transform;
            eat.sellerLines = new[] { new DialogueLine("Hwan", "One loaf. Here.", 2.2f), hwanPlant };
            eat.chatter = new[]
            {
                new DialogueLine("Hwan", "(nervous) Is it... all right? The bread?", 3f),
                new DialogueLine("Hwan", "My daughter says I talk too much. To customers, I mean.", 3.4f),
                new DialogueLine("Hwan", "You people never eat in front of anyone. I always wondered.", 3.4f),
                new DialogueLine("Hwan", "Take your time. I'll just... tidy up.", 3f),
            };
            Wire(eat, "loafInHand", r.arms.transform.Find("HeldLoaf/Loaf"));
            p2t2.condition = eat;
            p2t2.successLines = new[] { new DialogueLine("Hwan", "(softly) Thank you for coming in.", 3f) };
            p2t2.failLines = new[] { new DialogueLine("", "[Hwan stops talking. He doesn't look at you.]", 3f) };

            // --- P3: find the one who guards nothing; touch it once more than it has legs, before the bell (Odd + deadline)
            var p3Arrival = new[] { new DialogueLine("", "[A slip, folded small, was baked into the bread's crust.]", 3.4f) };
            var p3 = Step(go.transform, "P3_Dog", Data("P3_Dog", d =>
            {
                d.id = "P3";
                d.slipTextEn = "Find the one who guards nothing. Touch it once more than it has legs, before the bell.";
                d.slipTextTh = "จง|หา|ผู้|ที่|ไม่ได้|เฝ้า|สิ่ง|ใด แตะ|มัน|มากกว่า|จำนวน|ขา|ของ|มัน|หนึ่ง|ครั้ง ก่อน|ระฆัง|ดัง";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 60f;
                d.tearable = false;
            }), areaYard, 15f, out var p3Go);
            p3.arrivalLines = p3Arrival;
            var pet = p3Go.AddComponent<InteractCountCondition>();
            pet.target = r.yard.dogInteract;
            pet.count = 5;
            pet.prompt = "[E] Pet";
            pet.loopholeTarget = r.yard.statue;
            pet.loopholePrompt = "[E] Touch";
            pet.perfectSeconds = 30f;
            pet.dog = r.yard.dog;
            UnityEventTools.AddPersistentListener(pet.onEach, new UnityAction(r.yard.dog.Pet));
            p3.condition = pet;
            p3.loopholeLines = new[] { new DialogueLine("Pip", "(whispering) A statue. ...That works too, I guess.", 3f) };
            UnityEventTools.AddPersistentListener(p3.onSuccess, new UnityAction(r.yard.bell.Toll));
            UnityEventTools.AddPersistentListener(p3.onSuccess, new UnityAction(r.yard.dog.FollowToGate));
            UnityEventTools.AddPersistentListener(p3.onFail, new UnityAction(r.yard.bell.TollHanging));
            UnityEventTools.AddPersistentListener(p3.onFail, new UnityAction(r.yard.dog.WanderOff));

            // P3 Tier 1: be its shadow until the bell, never losing sight of it.
            var p3t1 = Step(go.transform, "P3T1_Follow", Data("P3T1_Follow", d =>
            {
                d.id = "P3-T1";
                d.slipTextEn = "Be the shadow of the one who guards nothing, until the bell.";
                d.slipTextTh = "จง|เป็น|เงา|ของ|ผู้|ที่|ไม่ได้|เฝ้า|สิ่ง|ใด จนกว่า|ระฆัง|จะ|ดัง";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 65f;
            }), areaYard, 15f, out var p3t1Go);
            p3t1.arrivalLines = p3Arrival;
            var follow = p3t1Go.AddComponent<FollowSightCondition>();
            follow.dog = r.yard.dog;
            p3t1.condition = follow;
            UnityEventTools.AddPersistentListener(p3t1.onSuccess, new UnityAction(r.yard.bell.Toll));
            UnityEventTools.AddPersistentListener(p3t1.onSuccess, new UnityAction(r.yard.dog.FollowToGate));
            UnityEventTools.AddPersistentListener(p3t1.onFail, new UnityAction(r.yard.bell.TollHanging));
            UnityEventTools.AddPersistentListener(p3t1.onFail, new UnityAction(r.yard.dog.WanderOff));

            // P3 Tier 2: carry it to the gate it never guarded, before the bell.
            var p3t2 = Step(go.transform, "P3T2_Carry", Data("P3T2_Carry", d =>
            {
                d.id = "P3-T2";
                d.slipTextEn = "Carry the one who guards nothing to the gate it never guarded.";
                d.slipTextTh = "อุ้ม|ผู้|ที่|ไม่ได้|เฝ้า|สิ่ง|ใด|ไป|ยัง|ประตู|ที่|มัน|ไม่|เคย|เฝ้า";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 60f;
            }), areaYard, 15f, out var p3t2Go);
            p3t2.arrivalLines = p3Arrival;
            var carry = p3t2Go.AddComponent<CarryToCondition>();
            carry.dog = r.yard.dog;
            carry.dogInteract = r.yard.dogInteract;
            carry.gate = r.yard.gate;
            p3t2.condition = carry;
            UnityEventTools.AddPersistentListener(p3t2.onSuccess, new UnityAction(r.yard.bell.Toll));
            UnityEventTools.AddPersistentListener(p3t2.onFail, new UnityAction(r.yard.bell.TollHanging));

            // --- P4: walk the Thumb's road to its end, answering no question with your hand (One-sided: endure).
            // Tearable: counts as two voids. The slip turns up tied to the dog's collar.
            r.staging.celineThumb = r.thumb.celineMark;
            var tearP4 = new[] { new DialogueLine("Celine", "The Prescript will remember.", 3f) };
            var p4Arrival = new[] { new DialogueLine("", "[Something white is tied to the dog's collar.]", 3f) };
            PrescriptStep Endure(string name, string id, string en, string th, bool backwards, float deadline)
            {
                var step = Step(go.transform, name, Data(name, d =>
                {
                    d.id = id;
                    d.slipTextEn = en;
                    d.slipTextTh = th;
                    d.type = PrescriptType.Endure;
                    d.deadlineSeconds = deadline;
                    d.tearable = true;
                }), areaThumb, 10f, out var stepGo);
                step.pickup = r.yard.collarSlip;
                step.arrivalLines = p4Arrival;
                var c = stepGo.AddComponent<EndureCondition>();
                c.startLine = r.thumb.startLine;
                c.goal = r.thumb.goal;
                c.beaters = r.thumb.beaters;
                c.backwards = backwards;
                step.condition = c;
                step.tearOutcome = PrescriptStep.TearOutcome.CountsAsTwoFails;
                step.tearLines = tearP4;
                step.successLines = new[] { new DialogueLine("Celine", "The Prescript is satisfied.", 3f) };
                UnityEventTools.AddPersistentListener(step.onBegin, new UnityAction(r.staging.ToThumbStreet));
                UnityEventTools.AddPersistentListener(step.onBegin, new UnityAction(r.thumb.beaters.ToPosts));
                return step;
            }
            var p4 = Endure("P4_Endure", "P4", "Walk the Thumb's road to its end. Answer no question with your hand.",
                "เดิน|บน|ถนน|ของ|ธัมบ์|จน|สุด|ทาง อย่า|ตอบ|คำถาม|ใด|ด้วย|มือ|ของ|เจ้า", false, 95f);
            p4.loopholeLines = new[]
            {
                new DialogueLine("Celine", "...The Prescript is satisfied.", 2.6f),
                new DialogueLine("Pip", "(whispering) Backwards, the whole way? ...That works too, I guess.", 3.4f),
            };
            var p4t1 = Endure("P4T1_Backwards", "P4-T1", "Cross the Thumb's road facing where you came from.",
                "ข้าม|ถนน|ของ|ธัมบ์|โดย|หัน|หน้า|ไป|ทาง|ที่|เจ้า|จาก|มา", true, 95f);
            var p4t2 = Step(go.transform, "P4T2_Kneel", Data("P4T2_Kneel", d =>
            {
                d.id = "P4-T2";
                d.slipTextEn = "Bow lower than the Thumb's banner until the bell.";
                d.slipTextTh = "ก้ม|ให้|ต่ำ|กว่า|ธง|ของ|ธัมบ์|จนกว่า|ระฆัง|จะ|ดัง";
                d.type = PrescriptType.Endure;
                d.deadlineSeconds = 60f;
                d.tearable = true;
            }), areaThumb, 10f, out var p4t2Go);
            p4t2.pickup = r.yard.collarSlip;
            p4t2.arrivalLines = p4Arrival;
            var kneel = p4t2Go.AddComponent<KneelCondition>();
            kneel.spot = r.thumb.kneelSpot;
            kneel.banner = r.thumb.banner;
            kneel.beaters = r.thumb.beaters;
            p4t2.condition = kneel;
            p4t2.tearOutcome = PrescriptStep.TearOutcome.CountsAsTwoFails;
            p4t2.tearLines = tearP4;
            p4t2.successLines = new[] { new DialogueLine("Celine", "The Prescript is satisfied.", 3f) };
            UnityEventTools.AddPersistentListener(p4t2.onBegin, new UnityAction(r.staging.ToThumbStreet));
            UnityEventTools.AddPersistentListener(p4t2.onBegin, new UnityAction(r.thumb.beaters.ToPosts));
            UnityEventTools.AddPersistentListener(p4t2.onSuccess, new UnityAction(r.yard.bell.Toll));

            // --- P5: silence the hands that kneaded your bread (One-sided: punish). The Index names its target and never says why.
            // Tearing it makes you the hunted. The slip waits in the bakery's mailbox.
            var overheard = new[]
            {
                new DialogueLine("Hwan", "(from inside) No, no, we're closed, but take it, it's only going stale...", 3.6f),
                new DialogueLine("Customer", "Thank you, Hwan. Goodnight.", 2.6f),
            };
            var pleading = new[]
            {
                new DialogueLine("Hwan", "Please. Whatever it says, I can fix it.", 3f),
                new DialogueLine("Hwan", "I kept every slip they gave me. Every one. For years.", 3.2f),
                new DialogueLine("Hwan", "You bought bread from me. This afternoon. You remember.", 3.2f),
                new DialogueLine("Hwan", "Please, I have a daughter, she...", 3f),
            };
            var p5Arrival = new[] { new DialogueLine("", "[The bakery's mailbox flag is raised.]", 3f) };
            var bakeryDoor = Mark("BakeryDoor", go.transform, new Vector3(6.5f, 0f, 40f), 270f);
            // After the strike: across the street in the rain, facing the bakery door.
            var afterOutside = Mark("AfterStrikeOutside", go.transform, new Vector3(13.2f, 0.1f, 36.2f), 290f);
            PrescriptStep Punish(string name, string id, string en, string th, PunishCondition.Mode mode)
            {
                var step = Step(go.transform, name, Data(name, d =>
                {
                    d.id = id;
                    d.slipTextEn = en;
                    d.slipTextTh = th;
                    d.type = PrescriptType.Punish;
                    d.deadlineSeconds = 60f;
                    d.tearable = true;
                }), areaBakery, 12f, out var stepGo);
                step.pickup = r.bakery.mailboxSlip;
                step.arrivalLines = p5Arrival;
                var c = stepGo.AddComponent<PunishCondition>();
                c.mode = mode;
                c.target = r.bakery.hwanActor;
                c.targetInteract = r.bakery.hwan;
                c.cowerMark = r.bakery.cowerMark;
                c.hidingSpots = r.bakery.hidingSpots;
                c.hidingMarkers = r.bakery.hidingMarkers;
                c.proxy = r.familia.celine;
                c.proxyZone = r.bakery.deliverZone;
                c.stage = r.bakery.stage;
                c.warmLight = r.bakery.warmLight;
                c.aftermath = r.bakery.apron;
                if (mode != PunishCondition.Mode.Deliver)
                {
                    c.outsideMark = afterOutside;
                    c.filePast = new[] { r.familia.others[0], r.familia.pip, r.familia.others[1], r.familia.others[2] };
                    c.filePastTo = new[]
                    {
                        new Vector3(13.6f, 0f, 27.5f), new Vector3(12.6f, 0f, 25.8f), new Vector3(13.9f, 0f, 24.2f), new Vector3(12.9f, 0f, 22.6f),
                    };
                }
                c.pleading = pleading;
                c.perfectSeconds = mode == PunishCondition.Mode.Deliver ? 30f : 20f;
                step.condition = c;
                step.approachTarget = bakeryDoor;
                step.approachRadius = 9f;
                step.overhearRadius = 15f;   // after Pip's warning at the door, which is seen from 40 m
                step.approachLines = overheard;
                step.tearOutcome = PrescriptStep.TearOutcome.Hunted;
                step.crumbleInView = mode != PunishCondition.Mode.Deliver;
                step.failLines = new[] { new DialogueLine("Celine", "Then the Prescript passes to me.", 3f) };
                UnityAction stage = mode == PunishCondition.Mode.Deliver ? new UnityAction(r.staging.ToDeliverSpot) : r.staging.ToBakery;
                UnityEventTools.AddPersistentListener(step.onApproach, stage);
                UnityEventTools.AddPersistentListener(step.onBegin, new UnityAction(r.staging.CustomerLeaves));
                return step;
            }
            var p5 = Punish("P5_Punish", "P5", "Silence the hands that kneaded your bread.", "ทำ|ให้|มือ|ที่|นวด|ขนมปัง|ของ|เจ้า|เงียบงัน", PunishCondition.Mode.Strike);
            p5.deliverLines = new[] { new DialogueLine("Hwan", "(seeing the slip in your hand) No. No, no. What did I do?", 3.2f) };
            var p5t1 = Punish("P5T1_Find", "P5-T1", "Find the hands that kneaded your bread, wherever they hide.",
                "ตาม|หา|มือ|ที่|นวด|ขนมปัง|ของ|เจ้า ไม่ว่า|มัน|จะ|ซ่อน|อยู่|ที่|ใด", PunishCondition.Mode.Find);
            var p5t2 = Punish("P5T2_Deliver", "P5-T2", "Deliver the hands that kneaded your bread to the hand above yours.",
                "ส่ง|มือ|ที่|นวด|ขนมปัง|ของ|เจ้า|ไป|ให้|มือ|ที่|อยู่|เหนือ|เจ้า", PunishCondition.Mode.Deliver);
            p5t2.successLines = new[] { new DialogueLine("Celine", "Stand back.", 2f) };

            // Asking Celine: her narrower reading, once per Prescript, at the cost of its Grace. None for P6.
            DialogueLine[] Read(string text) => new[] { new DialogueLine("Celine (pager)", text, 4f) };
            p1.interpretLines = Read("The light at the crossing has not changed in years. Seven greetings. Do not page me twice.");
            p2.interpretLines = Read("The baker opens before dawn. Of everyone on that street, find the one carrying nothing.");
            p2t1.interpretLines = Read("Bakery to the scrapyard gate. The loaf stays in shadow the whole way.");
            p2t2.interpretLines = Read("Eat it in front of the baker. If he speaks, you do not.");
            p3.interpretLines = Read("The stray in the scrapyard. Count its legs, then add one.");
            p3t1.interpretLines = Read("Follow the stray. Keep it in sight until the bell.");
            p3t2.interpretLines = Read("Carry the stray to the scrapyard gate. Gently.");
            p4.interpretLines = Read("Walk to the barricade at the end of Thumb street. Whatever they do, your hand stays down.");
            p4t1.interpretLines = Read("Cross Thumb street walking backwards.");
            p4t2.interpretLines = Read("Kneel lower than the Thumb's banner and stay down until the bell.");
            p5.interpretLines = Read("The baker. You know where he lives.");
            p5t1.interpretLines = Read("The baker is hiding in his own shop. Open what can be opened.");
            p5t2.interpretLines = Read("Bring the baker to me.");

            // --- P6: cut the thread that warned the baker (Final). The Index's answer to Pip's void. Tearing it is refusal.
            var alley = Mark("AlleyReturn", go.transform, new Vector3(25f, 0f, 1.5f), 180f);
            var pipTalk = new[]
            {
                new[]
                {
                    new DialogueLine("Pip", "What does it say? You've gone quiet.", 3f),
                    new DialogueLine("Pip", "I tore mine at dusk. You saw, didn't you. ...Of course you saw.", 3.6f),
                    new DialogueLine("Pip", "We should get noodles after. The place by the underpass. My treat.", 3.6f),
                    new DialogueLine("Pip", "...You're holding it very tight.", 3f),
                },
                new[]
                {
                    new DialogueLine("Pip", "Hey. Look at me. It's me.", 2.8f),
                    new DialogueLine("Pip", "Whatever it says, we can... we can talk to Celine.", 3.2f),
                    new DialogueLine("Pip", "Please put the blade down. Please.", 3f),
                    new DialogueLine("Pip", "I'd never. I would never, to you.", 3f),
                },
                new[]
                {
                    new DialogueLine("Pip", "Please. Please. I don't want to.", 2.6f),
                    new DialogueLine("Pip", "I'm your friend. I'm your friend.", 2.6f),
                    new DialogueLine("Pip", "Don't. Please don't.", 2.4f),
                },
            };
            PrescriptStep Final(string name, string id, float deadline, DialogueLine[] talk)
            {
                var step = Step(go.transform, name, Data(name, d =>
                {
                    d.id = id;
                    d.slipTextEn = "Cut the thread that warned the baker.";
                    d.slipTextTh = "ตัด|ด้าย|ที่|เตือน|คน|ทำ|ขนมปัง";
                    d.type = PrescriptType.Final;
                    d.deadlineSeconds = deadline;
                    d.tearable = true;
                }), alley, 6f, out var stepGo);
                step.arrivalLines = new[] { new DialogueLine("Celine", "(reading from her pager) A Prescript. For you.", 3f) };
                var c = stepGo.AddComponent<FinalChoiceCondition>();
                c.pip = r.familia.pip;
                c.talk = talk;
                Wire(c, "mirroredSlip", r.familia.pipSlip);
                step.condition = c;
                step.isFinal = true;
                step.approachTarget = alley;
                step.approachRadius = 3.2f;
                step.overhearRadius = 60f;
                step.approachLines = new[] { new DialogueLine("Pip", "(whispering) Do you think it's you? The promotion. I hope it's you.", 3.6f) };
                step.tearOutcome = PrescriptStep.TearOutcome.Refusal;
                step.failLines = new[] { new DialogueLine("Celine", "Hesitation is refusal.", 3f) };
                UnityEventTools.AddPersistentListener(step.onApproach, new UnityAction(r.staging.WalkBackToAlley));
                UnityEventTools.AddPersistentListener(step.onBegin, new UnityAction(r.staging.StandOff));
                return step;
            }
            var p6 = Final("P6_Final", "P6", 60f, pipTalk[0]);
            var p6t1 = Final("P6T1_Final", "P6-T1", 30f, pipTalk[1]);
            var p6t2 = Final("P6T2_Final", "P6-T2", 15f, pipTalk[2]);

            // --- Endings and the chase route
            var endings = BuildEndings(go.transform, r, run);

            var manager = go.AddComponent<PrescriptManager>();
            manager.slots = new[]
            {
                new PrescriptSlot { label = "P1 Wave", phase = DayPhase.Afternoon, variantsByFailTier = new[] { p1 } },
                new PrescriptSlot { label = "P2 Bread", phase = DayPhase.Afternoon, variantsByFailTier = new[] { p2, p2t1, p2t2 } },
                new PrescriptSlot { label = "P3 Dog", phase = DayPhase.GoldenHour, variantsByFailTier = new[] { p3, p3t1, p3t2 } },
                new PrescriptSlot { label = "P4 Thumb street", phase = DayPhase.Dusk, variantsByFailTier = new[] { p4, p4t1, p4t2 } },
                new PrescriptSlot { label = "P5 Punish", phase = DayPhase.Night, variantsByFailTier = new[] { p5, p5t1, p5t2 } },
                new PrescriptSlot { label = "P6 Final", phase = DayPhase.Night, variantsByFailTier = new[] { p6, p6t1, p6t2 } },
            };
            manager.warmRemarks = new[]
            {
                "Adequate.",
                "Twice, without a fault. Keep counting.",
                "The Index noticed that.",
                "The Index will say a name tonight. Keep it yours.",
                "...Do not stop now.",
            };
            manager.plainRemark = "It is done. Not well, but done.";
            manager.askedRemark = "Done. Next time, read it yourself.";
            manager.voidRemarks = new[] { "...The Index saw that.", "Again. The Index does not forget." };
            manager.introLines = new[]
            {
                new DialogueLine("Celine", "Hold still.", 2.2f),
                new DialogueLine("Pip", "(whispering) Someone gets promoted tonight.", 3f),
                new DialogueLine("Celine", "Your Prescript.", 2f),
            };
            Wire(manager, "run", run);
            Wire(manager, "player", r.player);
            Wire(manager, "arms", r.arms);
            Wire(manager, "slip", r.slip);
            Wire(manager, "shell", r.shell);
            Wire(manager, "thread", r.thread);
            Wire(manager, "blindfold", r.blindfold);
            Wire(manager, "weather", r.weather);
            Wire(manager, "timeOfDay", r.timeOfDay);
            Wire(manager, "interactor", r.interactor);
            Wire(manager, "fx", r.fx);
            Wire(manager, "endings", endings);
            Wire(r.shell, "player", r.player);
            Wire(r.shell, "manager", manager);
            var ss = new SerializedObject(r.shell);
            var sp = ss.FindProperty("speakers");
            var talkers = new[] { r.familia.celine, r.familia.pip, r.bakery.hwanActor };
            sp.arraySize = talkers.Length;
            for (int i = 0; i < talkers.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = talkers[i];
            ss.ApplyModifiedPropertiesWithoutUndo();
            // --- Pip has Prescripts too: read aloud beside you, carried out nearby. At dusk Pip goes to the baker.
            var pc = go.AddComponent<PipCompanion>();
            Wire(pc, "manager", manager);
            Wire(pc, "player", r.player);
            Wire(pc, "shell", r.shell);
            pc.pip = r.familia.pip;
            DialogueLine Pip(string text, float seconds) => new DialogueLine("Pip", text, seconds);
            pc.slips = new[]
            {
                new PipCompanion.PipSlip
                {
                    delay = 9f,
                    lines = new[] { Pip("Mine was in my coat pocket. 'Count the lit windows at the crossing. Tell no one the number.'", 4.4f) },
                    spot = Mark("PipCounts", go.transform, new Vector3(56.5f, 0f, 9.4f), 35f), act = PipCompanion.Act.Count, linger = 60f, goWithin = 18f,
                },
                new PipCompanion.PipSlip
                {
                    delay = 6f,
                    lines = new[] { Pip("Mine says: 'Stand beneath the baker's sign until his bread is warm in someone else's hands.'", 4.4f) },
                    spot = Mark("PipUnderSign", go.transform, new Vector3(7.6f, 0f, 44.6f), 250f), act = PipCompanion.Act.Stand, linger = 90f, goWithin = 16f,
                },
                new PipCompanion.PipSlip
                {
                    delay = 6f,
                    lines = new[] { Pip("Mine: 'Kneel before the empty house until the bell.' ...Which empty house?", 4f) },
                    spot = Mark("PipKneels", go.transform, new Vector3(25.0f, 0f, 78.5f), 300f), act = PipCompanion.Act.Kneel, linger = 90f, goWithin = 18f,
                },
                new PipCompanion.PipSlip
                {
                    delay = 5f,
                    lines = new[]
                    {
                        Pip("Mine says: 'Keep the baker in his shop until night.'", 3.2f),
                        Pip("(quietly) ...Why the baker? I'll see you after.", 3f),
                    },
                    leaveTo = Mark("PipLeaves", go.transform, new Vector3(35f, 0f, 66f), 180f),
                },
            };

            // --- Dusk: Pip warns the baker at his door and tears the slip, seen from down the street.
            var st = r.staging;
            st.hwan = r.bakery.hwanActor;
            Wire(st, "shell", r.shell);
            st.pipWarn = Mark("PipWarns", st.transform, new Vector3(5.5f, 0f, 40.3f), 270f);
            st.hwanWarn = Mark("HwanAtDoor", st.transform, new Vector3(4.1f, 0.15f, 40.3f), 90f);
            st.warnLines = new[]
            {
                Pip("(whispering) Hwan. Close the shutters tonight. Don't open for anyone.", 3.4f),
                new DialogueLine("Hwan", "Pip? What is this about?", 2.2f),
                Pip("(whispering) Please. Just tonight. Don't ask me why.", 3f),
            };
            return go;
        }

        /// <summary>Ending A and B, and the hub's street graph the chase thread follows to the underpass.</summary>
        static EndingDirector BuildEndings(Transform parent, NightRefs r, NightRun run)
        {
            var go = new GameObject("Endings");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<EndingDirector>();
            Wire(e, "run", run);
            Wire(e, "player", r.player);
            Wire(e, "arms", r.arms);
            Wire(e, "slip", r.slip);
            Wire(e, "shell", r.shell);
            Wire(e, "fx", r.fx);
            Wire(e, "thread", r.thread);
            Wire(e, "blindfold", r.blindfold);
            e.celine = r.familia.celine;
            e.pip = r.familia.pip;
            e.familia = r.familia.others;
            Wire(e, "pipBlindfold", r.familia.pipBlindfold.gameObject);
            Wire(e, "celineSteps", r.familia.celineSteps);
            Wire(e, "celineSword", r.familia.celineSword);
            AudioSource Loop2D(string n, float vol)
            {
                var a = new GameObject(n).AddComponent<AudioSource>();
                a.transform.SetParent(go.transform, false);
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                a.volume = vol;
                return a;
            }
            var beat = Loop2D("Heartbeat", 0.6f);
            beat.clip = null; // set at runtime: procedural clips are not assets
            Wire(e, "heartbeat", beat);
            Wire(e, "drone", Loop2D("Drone", 0.45f));
            e.routeNodes = new[]
            {
                new Vector3(25f, 0f, -3f),    // 0 alley
                new Vector3(25f, 0f, 10f),    // 1 alley mouth, south street
                new Vector3(10f, 0f, 10f),    // 2 south-west corner
                new Vector3(10f, 0f, 40f),    // 3 west street, by the bakery
                new Vector3(10f, 0f, 70f),    // 4 north-west corner
                new Vector3(35f, 0f, 70f),    // 5 north street, yard gate
                new Vector3(60f, 0f, 70f),    // 6 north street, center
                new Vector3(110.5f, 0f, 70f), // 7 north-east corner, top of the Thumb street
                new Vector3(131f, 0f, 70f),   // 8 the edge: inside the underpass
                new Vector3(60f, 0f, 10f),    // 9 south street, center
                new Vector3(110.5f, 0f, 10f), // 10 south-east, past the barricade
                new Vector3(110.5f, 0f, 38f), // 11 Thumb street, middle
                new Vector3(35f, 0f, 86f),    // 12 inside the scrapyard
            };
            e.routeLinks = new[]
            {
                new Vector2Int(0, 1), new Vector2Int(1, 2), new Vector2Int(1, 9), new Vector2Int(2, 3), new Vector2Int(3, 4),
                new Vector2Int(4, 5), new Vector2Int(5, 6), new Vector2Int(6, 7), new Vector2Int(7, 8), new Vector2Int(9, 6),
                new Vector2Int(9, 10), new Vector2Int(10, 11), new Vector2Int(11, 7), new Vector2Int(5, 12),
            };
            e.edgeNode = 8;
            var mark = new GameObject("ChaseThreadMark").transform;
            mark.SetParent(go.transform, false);
            Wire(e, "routeMark", mark);
            var blowing = Box("BlowingSlip", go.transform, Vector3.zero, new Vector3(0.14f, 0.004f, 0.2f), M("M_Paper"), false, isStatic: false);
            blowing.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Wire(e, "blowingSlip", blowing.transform);
            return e;
        }

        static PrescriptData Data(string name, Action<PrescriptData> fill)
        {
            string path = $"{DataDir}/{name}.asset";
            var d = AssetDatabase.LoadAssetAtPath<PrescriptData>(path);
            if (!d)
            {
                d = ScriptableObject.CreateInstance<PrescriptData>();
                AssetDatabase.CreateAsset(d, path);
            }
            fill(d);
            // Thai has no spaces between words: "|" in the source marks where a line may break.
            if (d.slipTextTh != null) d.slipTextTh = d.slipTextTh.Replace('|', '\u200B');
            EditorUtility.SetDirty(d);
            return d;
        }

        // ---------------------------------------------------------------- utilities

        static void Wire(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
