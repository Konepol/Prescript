using System;
using System.Collections.Generic;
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
            windowCount = buildingCount = 0;
            Mats.Clear();
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);
            EnsureFolder(DataDir);
            EnsureFolder(SettingsDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMaterials();
            var sun = SetupLighting();

            var env = new GameObject("Environment").transform;
            BuildGround(env);
            BuildBlocks(env);
            BuildAlley(env);
            var intersection = BuildIntersection(env);
            var bakery = BuildBakery(env);
            var yard = BuildScrapyard(env);
            BuildThumbStreet(env);
            BuildUnderpass(env);
            BuildStreetLights(env);

            var player = BuildPlayer(out var cam, out var arms, out var input, out var interactor);
            var familia = BuildFamilia();
            var walkers = BuildBreadStreet(env);
            var volumes = BuildVolumes(cam, out var blindfold);
            var timeOfDay = BuildTimeOfDay(env, sun, cam);
            var rain = BuildRain(player.transform);
            var weather = BuildWeather(env, rain, timeOfDay);
            var thread = BuildThread(cam.transform);
            var ui = BuildUI(input, out var slip, out var shell);
            var night = BuildNight(new NightRefs
            {
                player = player, arms = arms, input = input, interactor = interactor, slip = slip, shell = shell,
                thread = thread, blindfold = blindfold, weather = weather, timeOfDay = timeOfDay,
                intersection = intersection, bakery = bakery, walkers = walkers, yard = yard,
            });

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            return $"Prescript hub built: {ScenePath} ({buildingCount} buildings, {windowCount} lit windows).";
        }

        // ---------------------------------------------------------------- materials and lighting

        static Shader LitShader => GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;

        static Shader FindShader(string name)
        {
            var s = Shader.Find(name);
            if (!s) throw new InvalidOperationException("Shader not found: " + name);
            return s;
        }

        static Material Mat(string name, Color color, float smoothness = 0.2f, Color? emission = null, float metallic = 0f)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(LitShader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != LitShader) m.shader = LitShader;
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

        static void CreateMaterials()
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
            Mat("M_Rust", Palette.Rust, 0.25f, null, 0.3f);
            Mat("M_Shutter", Palette.Metal, 0.35f, null, 0.4f);
            Mat("M_WindowWarm", Palette.Glass, 0.9f, Palette.HDR(Palette.WindowWarm, 1.1f));
            Mat("M_WindowTeal", Palette.Glass, 0.9f, Palette.HDR(Palette.NeonTeal, 0.9f));
            Mat("M_NeonTeal", Palette.Glass, 0.5f, Palette.HDR(Palette.NeonTeal, 2.2f));
            Mat("M_NeonRose", Palette.Glass, 0.5f, Palette.HDR(Palette.NeonRose, 2.0f));
            Mat("M_Sodium", Palette.Sodium, 0.5f, Palette.HDR(Palette.Sodium, 3f));
            Mat("M_BakerySign", Palette.Paper, 0.3f, Palette.HDR(Palette.BakeryWarm, 1.2f));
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
            foreach (var r in env.GetComponentsInChildren<Renderer>(true))
            {
                if (lampMats.Contains(r.sharedMaterial)) lampGlows.Add(r);
                else if (windowMats.Contains(r.sharedMaterial)) windowGlows.Add(r);
            }
            tod.lampGlows = lampGlows.ToArray();
            tod.windowGlows = windowGlows.ToArray();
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
                new Block { name = "Central_West", x0 = 16, x1 = 54, z0 = 16, z1 = 64, north = true, south = true, east = true, west = true, cellsX = 4, cellsZ = 4, minH = 8, maxH = 20 },
                new Block { name = "Central_East", x0 = 66, x1 = 104, z0 = 16, z1 = 64, north = true, south = true, east = true, west = true, cellsX = 4, cellsZ = 4, minH = 8, maxH = 20 },
                new Block { name = "South_West", x0 = -14, x1 = 22, z0 = -14, z1 = 4, north = true, cellsX = 3, cellsZ = 1, minH = 10, maxH = 18 },
                new Block { name = "South_East", x0 = 28, x1 = 134, z0 = -14, z1 = 4, north = true, cellsX = 9, cellsZ = 1, minH = 9, maxH = 22 },
                new Block { name = "West_South", x0 = -14, x1 = 4, z0 = 4, z1 = 34, east = true, cellsX = 1, cellsZ = 3, minH = 9, maxH = 18 },
                new Block { name = "West_North", x0 = -14, x1 = 4, z0 = 46, z1 = 76, east = true, cellsX = 1, cellsZ = 3, minH = 9, maxH = 18 },
                new Block { name = "North_West", x0 = -14, x1 = 18, z0 = 76, z1 = 94, south = true, cellsX = 3, cellsZ = 1, minH = 10, maxH = 20 },
                new Block { name = "North_East", x0 = 52, x1 = 134, z0 = 76, z1 = 94, south = true, cellsX = 7, cellsZ = 1, minH = 8, maxH = 16 },
                new Block { name = "East_ThumbSide", x0 = 116, x1 = 134, z0 = 4, z1 = 66, west = true, cellsX = 1, cellsZ = 5, minH = 10, maxH = 20 },
            };
            foreach (var b in list) BuildBlock(b, blocks);

            // Sidewalks (0.15 m curbs) along every street face.
            var walks = Group("Sidewalks", env);
            Rect("Walk_CentralWest", walks, 14, 56, 14, 66, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_CentralEast", walks, 64, 106, 14, 66, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_South_W", walks, 4, 22, 4, 6, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_South_E", walks, 28, 116, 4, 6, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_West", walks, 4, 6, 6, 74, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_North_W", walks, 4, 18, 74, 76, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_North_E", walks, 52, 116, 74, 76, 0, 0.15f, M("M_Sidewalk"));
            Rect("Walk_East", walks, 114, 116, 6, 66, 0, 0.15f, M("M_Sidewalk"));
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
            string[] wallMats = { "M_Concrete", "M_ConcreteDark", "M_Brick" };
            float cx = b.x0;
            for (int i = 0; i < b.cellsX; i++)
            {
                float cz = b.z0;
                for (int j = 0; j < b.cellsZ; j++)
                {
                    float x0 = cx, x1 = cx + xs[i], z0 = cz, z1 = cz + zs[j];
                    float h = Mathf.Round(Range(b.minH, b.maxH));
                    Rect($"Building_{i}_{j}", root, x0, x1, z0, z1, 0, h, M(wallMats[rng.Next(wallMats.Length)]));
                    buildingCount++;
                    // Cornice: the bevel cheat that reads as built, not extruded.
                    Rect("Cornice", root, x0 - 0.25f, x1 + 0.25f, z0 - 0.25f, z1 + 0.25f, h, h + 0.45f, M("M_Trim"), false);

                    if (b.south && j == 0) Facade(root, new Vector3((x0 + x1) / 2, 0, z0), Vector3.back, x1 - x0, h);
                    if (b.north && j == b.cellsZ - 1) Facade(root, new Vector3((x0 + x1) / 2, 0, z1), Vector3.forward, x1 - x0, h);
                    if (b.west && i == 0) Facade(root, new Vector3(x0, 0, (z0 + z1) / 2), Vector3.left, z1 - z0, h);
                    if (b.east && i == b.cellsX - 1) Facade(root, new Vector3(x1, 0, (z0 + z1) / 2), Vector3.right, z1 - z0, h);
                    cz = z1;
                }
                cx += xs[i];
            }
        }

        /// <summary>Street face: a few lit windows (most of the Backstreets sleeps), a shutter, sometimes neon.</summary>
        static void Facade(Transform parent, Vector3 baseCenter, Vector3 normal, float width, float height)
        {
            var rot = Quaternion.LookRotation(normal);
            Vector3 right = rot * Vector3.right;
            Vector3 face = baseCenter + normal * 0.06f;
            int slots = Mathf.Max(1, Mathf.FloorToInt(width / 3.2f));
            for (float y = 4.2f; y < height - 1.5f; y += 3.2f)
            for (int s = 0; s < slots; s++)
            {
                if (!Chance(0.2f)) continue;
                float u = (s + 0.5f) / slots - 0.5f;
                var mat = Chance(0.12f) ? M("M_WindowTeal") : M("M_WindowWarm");
                Box("Window", parent, face + right * (u * width) + Vector3.up * y, new Vector3(1.1f, 1.5f, 0.08f), mat, false, rot.eulerAngles);
                windowCount++;
            }
            if (Chance(0.55f))
            {
                float sw = Mathf.Min(width * 0.6f, 6f);
                Box("Shutter", parent, face + right * Range(-width * 0.2f, width * 0.2f) + Vector3.up * 1.4f,
                    new Vector3(sw, 2.8f, 0.1f), M("M_Shutter"), false, rot.eulerAngles);
            }
            if (Chance(0.18f))
            {
                var mat = Chance(0.5f) ? M("M_NeonTeal") : M("M_NeonRose");
                Box("NeonSign", parent, face + normal * 0.5f + right * Range(-width * 0.35f, width * 0.35f) + Vector3.up * Range(4f, 7f),
                    new Vector3(0.25f, 2.4f, 0.7f), mat, false, rot.eulerAngles);
            }
        }

        // ---------------------------------------------------------------- areas

        static void BuildAlley(Transform env)
        {
            var a = Group("Area_BackAlley", env);
            Rect("DeadEnd", a, 22, 28, -14, -12, 0, 14, M("M_ConcreteDark"));
            Box("ShutteredDoor", a, new Vector3(25, 1.3f, -11.94f), new Vector3(2.2f, 2.6f, 0.1f), M("M_Shutter"), false);
            // Pipes along both walls.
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
            public PrescriptZone zone;
            public TrafficLight trafficLight;
            public BystanderGroup bystanders;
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
            Prim(PrimitiveType.Cylinder, "Pole", tl, new Vector3(0, 2.25f, 0), new Vector3(0.16f, 2.25f, 0.16f), M("M_Metal"));
            Box("Housing", tl, new Vector3(0, 5.1f, 0.15f), new Vector3(0.45f, 1.35f, 0.4f), M("M_Trim"), false, isStatic: false);
            var red = Prim(PrimitiveType.Sphere, "Red", tl, new Vector3(0, 5.55f, 0.36f), Vector3.one * 0.28f, M("M_Lamp"), collider: false, isStatic: false);
            var amber = Prim(PrimitiveType.Sphere, "Amber", tl, new Vector3(0, 5.1f, 0.36f), Vector3.one * 0.28f, M("M_Lamp"), collider: false, isStatic: false);
            var green = Prim(PrimitiveType.Sphere, "Green", tl, new Vector3(0, 4.65f, 0.36f), Vector3.one * 0.28f, M("M_Lamp"), collider: false, isStatic: false);
            var glow = AddLight(tl, "Glow", new Vector3(0, 5.1f, 0.8f), Palette.SignalAmber, 3f, 8f, LightType.Point);
            refs.trafficLight = tl.gameObject.AddComponent<TrafficLight>();
            Wire(refs.trafficLight, "redLamp", red.GetComponent<Renderer>());
            Wire(refs.trafficLight, "amberLamp", amber.GetComponent<Renderer>());
            Wire(refs.trafficLight, "greenLamp", green.GetComponent<Renderer>());
            Wire(refs.trafficLight, "glow", glow);

            // The marked spot: a faint gold ring that appears with the Prescript.
            var spot = new GameObject("P1_WaveSpot").transform;
            spot.SetParent(a, false);
            spot.localPosition = new Vector3(60f, 0f, 10f);
            refs.zone = spot.gameObject.AddComponent<PrescriptZone>();
            refs.zone.radius = 1.6f;
            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(spot, false);
            var ring = ringGo.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 48;
            ring.alignment = LineAlignment.TransformZ;
            ringGo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 48; i++)
            {
                float ang = i / 48f * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(ang) * 1.6f, Mathf.Sin(ang) * 1.6f, -0.03f));
            }
            ring.widthMultiplier = 0.05f;
            ring.sharedMaterial = M("M_GoldThread");
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            Wire(refs.zone, "ring", ring);

            // Locals who know what the cloak means.
            var locals = Group("Bystanders", a);
            refs.bystanders = locals.gameObject.AddComponent<BystanderGroup>();
            var spots = new[] { (new Vector3(57.4f, 0.15f, 15.0f), 200f), (new Vector3(63.0f, 0.15f, 15.4f), 160f),
                (new Vector3(57.8f, 0.15f, 4.9f), 20f), (new Vector3(64.0f, 0.15f, 4.8f), 340f) };
            var members = new List<Bystander>();
            int n = 0;
            foreach (var (pos, yaw) in spots)
            {
                var fig = Figure($"Local_{n++}", locals, pos, yaw, n % 2 == 0 ? FigureKind.Local : FigureKind.LocalAlt, out var torso);
                var b = fig.AddComponent<Bystander>();
                Wire(b, "body", torso);
                members.Add(b);
            }
            refs.bystanders.members = members.ToArray();
            return refs;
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
        }

        static BakeryRefs BuildBakery(Transform env)
        {
            var a = Group("Area_HwansBakery", env);
            Rect("BakeryBack", a, -14, -4, 34, 46, 0, 9, M("M_Brick"));
            Rect("BakeryUpper", a, -4, 4, 34, 46, 4, 9, M("M_Brick"));
            Rect("Cornice", a, -14.25f, 4.25f, 33.75f, 46.25f, 9, 9.45f, M("M_Trim"), false);
            Rect("BakeryFloor", a, -4, 4, 34, 46, 0, 0.15f, M("M_Wood"));
            Rect("Counter", a, -1.2f, -0.2f, 37, 43, 0.15f, 1.1f, M("M_Wood"));
            Rect("CounterTop", a, -1.3f, -0.1f, 36.9f, 43.1f, 1.1f, 1.16f, M("M_Concrete"), false);
            // Racks and loaves along the back wall.
            for (int r = 0; r < 3; r++)
            {
                float y = 0.9f + r * 0.6f;
                Rect("Rack", a, -4f, -3.3f, 35.5f, 44.5f, y, y + 0.05f, M("M_Metal"), false);
                for (float z = 36f; z < 44.2f; z += Range(0.7f, 1.0f))
                    Prim(PrimitiveType.Capsule, "Loaf", a, new Vector3(-3.65f, y + 0.12f, z), new Vector3(0.18f, 0.22f, 0.18f), M("M_Bread"),
                        new Vector3(90, Range(-15, 15), 0), collider: false);
            }
            Box("Awning", a, new Vector3(5.0f, 3.3f, 40f), new Vector3(2.4f, 0.1f, 11f), M("M_ThumbUniform"), false, new Vector3(0, 0, -14));
            Box("Sign", a, new Vector3(4.12f, 4.4f, 40f), new Vector3(0.12f, 0.7f, 5.5f), M("M_BakerySign"), false);
            AddLight(a, "InteriorWarm", new Vector3(-0.8f, 3.4f, 40f), Palette.BakeryWarm, 10f, 11f, LightType.Point);
            var hwan = Figure("Hwan", a, new Vector3(-2.2f, 0.15f, 40f), 90f, FigureKind.Baker, out _);
            var it = hwan.AddComponent<Interactable>();
            it.focusOffset = new Vector3(0f, 1.3f, 0f);
            it.reach = 3.2f;
            return new BakeryRefs { hwan = it };
        }

        /// <summary>
        /// Locals who walk the bakery street in a set pattern once the loaf is bought. The old woman is the third
        /// to pass the bakery door if the player waits there; the player still has to count for themselves.
        /// </summary>
        static Walker[] BuildBreadStreet(Transform env)
        {
            var a = Group("BreadStreetLocals", env);
            var specs = new (string name, FigureKind kind, Vector3[] path, float speed, float delay)[]
            {
                ("Local_Man", FigureKind.Local, new[] { new Vector3(9f, 0f, 47f), new Vector3(9f, 0f, 20f) }, 1.2f, 0f),
                ("Local_Porter", FigureKind.LocalAlt, new[] { new Vector3(11f, 0f, 24f), new Vector3(11f, 0f, 60f) }, 1.3f, 1.5f),
                ("Old_Woman", FigureKind.OldWoman, new[] { new Vector3(9.5f, 0f, 55f), new Vector3(9.5f, 0f, 22f) }, 0.85f, 2.5f),
                ("Local_Clerk", FigureKind.Local, new[] { new Vector3(10.5f, 0f, 12f), new Vector3(10.5f, 0f, 60f) }, 1.25f, 7f),
            };
            var walkers = new List<Walker>();
            foreach (var sp in specs)
            {
                Vector3 dir = sp.path[1] - sp.path[0];
                float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                var fig = Figure(sp.name, a, sp.path[0], yaw, sp.kind, out var torso);
                var loaf = Prim(PrimitiveType.Capsule, "HeldLoaf", torso, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.13f, 0.17f, 0.13f),
                    M("M_Bread"), new Vector3(0f, 0f, 90f), collider: false, isStatic: false);
                var it = fig.AddComponent<Interactable>();
                it.focusOffset = new Vector3(0f, 1.2f, 0f);
                var person = fig.AddComponent<Person>();
                Wire(person, "torso", torso);
                Wire(person, "heldLoaf", loaf.transform);
                var w = fig.AddComponent<Walker>();
                w.path = sp.path;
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
            Prim(PrimitiveType.Capsule, "Torso", body, new Vector3(0f, 0.08f, 0f), new Vector3(0.3f, 0.36f, 0.3f), M("M_Dog"), new Vector3(90f, 0f, 0f), collider: false, isStatic: false);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.24f, 0.36f);
            Prim(PrimitiveType.Sphere, "Skull", head, Vector3.zero, new Vector3(0.22f, 0.2f, 0.24f), M("M_Dog"), collider: false, isStatic: false);
            Box("Snout", head, new Vector3(0f, -0.04f, 0.14f), new Vector3(0.1f, 0.08f, 0.14f), M("M_Dog"), false, isStatic: false);
            Box("Nose", head, new Vector3(0f, -0.02f, 0.215f), new Vector3(0.04f, 0.03f, 0.02f), M("M_Formal"), false, isStatic: false);
            Box("Ear_L", head, new Vector3(-0.07f, 0.11f, -0.02f), new Vector3(0.05f, 0.09f, 0.03f), M("M_Formal"), false, new Vector3(0f, 0f, 18f), isStatic: false);
            Box("Ear_R", head, new Vector3(0.07f, 0.11f, -0.02f), new Vector3(0.05f, 0.09f, 0.03f), M("M_Formal"), false, new Vector3(0f, 0f, -18f), isStatic: false);
            var tail = new GameObject("Tail").transform;
            tail.SetParent(body, false);
            tail.localPosition = new Vector3(0f, 0.12f, -0.34f);
            Prim(PrimitiveType.Capsule, "TailMesh", tail, new Vector3(0f, 0f, -0.12f), new Vector3(0.05f, 0.13f, 0.05f), M("M_Dog"), new Vector3(90f, 0f, 0f), collider: false, isStatic: false);
            var legs = new List<Transform>();
            foreach (var (x, z) in new[] { (-0.09f, 0.22f), (0.09f, 0.22f), (-0.09f, -0.22f), (0.09f, -0.22f) })
            {
                var leg = new GameObject("Leg").transform;
                leg.SetParent(body, false);
                leg.localPosition = new Vector3(x, 0f, z);
                Prim(PrimitiveType.Cylinder, "LegMesh", leg, new Vector3(0f, -0.18f, 0f), new Vector3(0.07f, 0.18f, 0.07f), M("M_Dog"), collider: false, isStatic: false);
                legs.Add(leg);
            }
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

        static void BuildThumbStreet(Transform env)
        {
            var a = Group("Area_ThumbStreet", env);
            foreach (float z in new[] { 18f, 30f, 42f, 54f })
            {
                Box("Banner", a, new Vector3(115.88f, 7.5f, z), new Vector3(0.12f, 6f, 1.7f), M("M_ThumbCrimson"), false);
                Box("BannerBand", a, new Vector3(115.8f, 9.4f, z), new Vector3(0.12f, 0.5f, 1.72f), M("M_Formal"), false);
            }
            foreach (float z in new[] { 24f, 48f })
                Box("Banner", a, new Vector3(104.12f, 7f, z), new Vector3(0.12f, 5f, 1.5f), M("M_ThumbCrimson"), false);
            // The barricade at the street's end, with a gap you have to walk through.
            foreach (float x in new[] { 107f, 109.4f, 113f })
                Box("Barrier", a, new Vector3(x, 0.55f, 62f), new Vector3(2.3f, 1.1f, 0.7f), M("M_Concrete"), euler: new Vector3(0, Range(-6, 6), 0));
            Box("BarricadeBoard", a, new Vector3(108.2f, 1.6f, 62.4f), new Vector3(4.6f, 1.0f, 0.1f), M("M_ThumbCrimson"), false);
            Figure("ThumbSoldier_0", a, new Vector3(107.5f, 0f, 60f), 180f, FigureKind.Soldier, out _);
            Figure("ThumbSoldier_1", a, new Vector3(112.6f, 0f, 60.4f), 190f, FigureKind.Soldier, out _);
            Figure("ThumbSoldier_2", a, new Vector3(114.8f, 0.15f, 40f), 250f, FigureKind.Soldier, out _);
        }

        static void BuildUnderpass(Transform env)
        {
            var a = Group("Area_HubEdgeUnderpass", env);
            Rect("TunnelRoof", a, 116, 136, 65, 75, 4.5f, 10, M("M_ConcreteDark"));
            Rect("TunnelSide_N", a, 116, 136, 74, 76, 0, 4.5f, M("M_ConcreteDark"));
            Rect("TunnelEnd", a, 136, 138, 62, 78, 0, 12, M("M_Trim"));
            Rect("Lintel", a, 115.6f, 116.2f, 65, 75, 4.2f, 5.0f, M("M_Trim"), false);
        }

        static void BuildStreetLights(Transform env)
        {
            var g = Group("StreetLights", env);
            // (position on the sidewalk, direction the arm reaches toward the road)
            var lights = new (Vector3, Vector3)[]
            {
                (new Vector3(14, 0.15f, 4.8f), Vector3.forward), (new Vector3(38, 0.15f, 4.8f), Vector3.forward),
                (new Vector3(52, 0.15f, 4.8f), Vector3.forward), (new Vector3(84, 0.15f, 4.8f), Vector3.forward), (new Vector3(102, 0.15f, 4.8f), Vector3.forward),
                (new Vector3(24, 0.15f, 65.2f), Vector3.forward), (new Vector3(46, 0.15f, 65.2f), Vector3.forward),
                (new Vector3(76, 0.15f, 65.2f), Vector3.forward), (new Vector3(98, 0.15f, 65.2f), Vector3.forward),
                (new Vector3(4.8f, 0.15f, 22), Vector3.right), (new Vector3(4.8f, 0.15f, 60), Vector3.right),
                (new Vector3(55.2f, 0.15f, 36), Vector3.right), (new Vector3(64.8f, 0.15f, 52), Vector3.left),
            };
            foreach (var (pos, dir) in lights)
            {
                var root = new GameObject("StreetLight").transform;
                root.SetParent(g, false);
                root.localPosition = pos;
                root.localRotation = Quaternion.LookRotation(dir);
                Prim(PrimitiveType.Cylinder, "Pole", root, new Vector3(0, 3f, 0), new Vector3(0.14f, 3f, 0.14f), M("M_Metal"));
                Box("Arm", root, new Vector3(0, 5.9f, 0.7f), new Vector3(0.1f, 0.1f, 1.5f), M("M_Metal"), false);
                Box("Head", root, new Vector3(0, 5.8f, 1.4f), new Vector3(0.35f, 0.14f, 0.6f), M("M_Sodium"), false);
                var l = AddLight(root, "Sodium", new Vector3(0, 5.6f, 1.4f), Palette.Sodium, 34f, 18f, LightType.Spot);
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

        enum FigureKind { Proselyte, Pip, Proxy, Local, LocalAlt, Baker, Soldier, OldWoman }

        /// <summary>Primitive placeholder person: silhouette first, two tones minimum, breathing.</summary>
        static GameObject Figure(string name, Transform parent, Vector3 pos, float yaw, FigureKind kind, out Transform torso)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            torso = new GameObject("Torso").transform;
            torso.SetParent(root.transform, false);
            torso.gameObject.AddComponent<IdleBreathe>();

            bool index = kind == FigureKind.Proselyte || kind == FigureKind.Pip || kind == FigureKind.Proxy;
            float h = kind switch { FigureKind.Proxy => 1.1f, FigureKind.Pip => 0.95f, FigureKind.Soldier => 1.08f, FigureKind.OldWoman => 0.86f, _ => 1f };
            Material coat = kind switch
            {
                FigureKind.Proselyte or FigureKind.Pip or FigureKind.Proxy => M("M_Formal"),
                FigureKind.Soldier => M("M_ThumbUniform"),
                FigureKind.LocalAlt or FigureKind.Baker or FigureKind.OldWoman => M("M_LocalCoatAlt"),
                _ => M("M_LocalCoat"),
            };

            var body = Prim(PrimitiveType.Capsule, "Body", torso, new Vector3(0, 0.72f * h, 0), new Vector3(0.52f, 0.72f * h, 0.4f), coat, isStatic: false);
            Prim(PrimitiveType.Sphere, "Head", torso, new Vector3(0, 1.56f * h, 0.02f), Vector3.one * 0.3f, M("M_Skin"), collider: false, isStatic: false);

            if (index)
            {
                // White cloak over black formal clothes, gold trim; longer trim for the Proxy.
                Box("Cloak", torso, new Vector3(0, 1.08f * h, -0.04f), new Vector3(0.62f, 0.62f * h, 0.46f), M("M_Cloak"), false, isStatic: false);
                Prim(PrimitiveType.Sphere, "Hood", torso, new Vector3(0, 1.6f * h, -0.06f), new Vector3(0.36f, 0.34f, 0.38f), M("M_Cloak"), collider: false, isStatic: false);
                float trim = kind == FigureKind.Proxy ? 0.12f : 0.04f;
                Box("Trim", torso, new Vector3(0, 0.77f * h + trim * 0.5f, -0.04f), new Vector3(0.63f, trim, 0.47f), M("M_GoldTrim"), false, isStatic: false);
                if (kind != FigureKind.Proxy)
                    Box("Blindfold", torso, new Vector3(0, 1.6f * h, 0.03f), new Vector3(0.31f, 0.06f, 0.3f), M("M_Formal"), false, isStatic: false);
                if (kind == FigureKind.Proxy)
                    Box("Sword", torso, new Vector3(0.36f, 0.75f, 0.05f), new Vector3(0.05f, 1.05f, 0.09f), M("M_Metal"), false, new Vector3(0, 0, 12), isStatic: false);
            }
            else if (kind == FigureKind.Baker)
            {
                Box("Apron", torso, new Vector3(0, 0.72f, 0.2f), new Vector3(0.46f, 0.8f, 0.04f), M("M_Apron"), false, isStatic: false);
            }
            else if (kind == FigureKind.OldWoman)
            {
                // Bent a little, a shawl over the shoulders and a head scarf.
                torso.localRotation = Quaternion.Euler(10f, 0f, 0f);
                Box("Shawl", torso, new Vector3(0, 1.08f * h, -0.02f), new Vector3(0.58f, 0.34f, 0.44f), M("M_Shawl"), false, isStatic: false);
                Prim(PrimitiveType.Sphere, "Scarf", torso, new Vector3(0, 1.6f * h, -0.04f), new Vector3(0.33f, 0.31f, 0.34f), M("M_Shawl"), collider: false, isStatic: false);
            }
            else if (kind == FigureKind.Soldier)
            {
                Prim(PrimitiveType.Cylinder, "Cap", torso, new Vector3(0, 1.72f * h, 0), new Vector3(0.32f, 0.05f, 0.32f), M("M_ThumbUniform"), collider: false, isStatic: false);
                Box("Armband", torso, new Vector3(0.27f, 1.15f * h, 0), new Vector3(0.06f, 0.14f, 0.3f), M("M_ThumbCrimson"), false, isStatic: false);
            }
            else
            {
                Box("Collar", torso, new Vector3(0, 1.38f, 0), new Vector3(0.42f, 0.12f, 0.36f), M("M_Trim"), false, isStatic: false);
            }
            body.name = "Body";
            return root;
        }

        static Transform BuildFamilia()
        {
            var g = new GameObject("Familia").transform;
            Figure("Pip", g, new Vector3(23.4f, 0f, -7.4f), 90f, FigureKind.Pip, out _);
            Figure("Proselyte_A", g, new Vector3(23.4f, 0f, -5.9f), 90f, FigureKind.Proselyte, out _);
            Figure("Proselyte_B", g, new Vector3(23.4f, 0f, -4.4f), 90f, FigureKind.Proselyte, out _);
            Figure("Proselyte_C", g, new Vector3(23.4f, 0f, -2.9f), 90f, FigureKind.Proselyte, out _);
            Figure("Celine", g, new Vector3(26.9f, 0f, -5.2f), 215f, FigureKind.Proxy, out _);
            return g;
        }

        // ---------------------------------------------------------------- player, camera, effects

        static FirstPersonController BuildPlayer(out Camera cam, out ViewArms arms, out ProselyteInput input, out PlayerInteractor interactor)
        {
            var player = new GameObject("Proselyte");
            player.tag = "Player";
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
            Wire(arms, "rightArm", right);
            Wire(arms, "player", fpc);
            Wire(arms, "heldLoaf", held.gameObject);
            return fpc;
        }

        static void ArmPart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = Box(name, parent, pos, scale, mat, false, isStatic: false);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static GameObject BuildVolumes(Camera cam, out BlindfoldVision blindfold)
        {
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
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.004f), new Keyframe(1f, 0.035f));
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            var thread = go.AddComponent<GoldThread>();
            Wire(thread, "origin", cam);
            return thread;
        }

        // ---------------------------------------------------------------- UI

        static GameObject BuildUI(ProselyteInput input, out SlipUI slip, out ShellUI shell)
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
            header.characterSpacing = 18;
            header.fontStyle = FontStyles.Bold;
            Anchor(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(66, -56), new Vector2(-30, -22));
            var body = Label("Body", paper.transform, "", 34, Palette.Ink, TextAlignmentOptions.TopLeft);
            body.fontStyle = FontStyles.Bold;
            body.lineSpacing = -6;
            Anchor(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 40), new Vector2(-30, -64));
            // Deadline: a bare ink bar that shortens. No numbers.
            var barBg = Panel("DeadlineBar", paper.transform, Palette.WithAlpha(Palette.Ink, 0.12f));
            Anchor(barBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 16), new Vector2(-30, 21));
            var barFill = Panel("Fill", barBg.transform, Palette.WithAlpha(Palette.Ink, 0.8f));
            Anchor(barFill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            slip = canvasGo.AddComponent<SlipUI>();
            Wire(slip, "paper", slipRoot);
            Wire(slip, "header", header);
            Wire(slip, "body", body);
            Wire(slip, "group", slipRoot.gameObject.AddComponent<CanvasGroup>());
            Wire(slip, "deadlineFill", barFill.rectTransform);
            Wire(slip, "input", input);

            // --- Title
            var title = Group("Title", root, out var titleGroup);
            Stretch(Panel("Scrim", title, Palette.WithAlpha(Palette.Shadow, 0.45f)).rectTransform, Vector2.zero, Vector2.zero);
            var name = Label("Name", title, "PRESCRIPT", 132, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1600, 170));
            name.characterSpacing = 40;
            name.fontStyle = FontStyles.Bold;
            var sub = Label("Sub", title, "INDEX PROSELYTE", 28, Palette.Gold, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(0, -105), new Vector2(1000, 50));
            sub.characterSpacing = 26;
            var titlePrompt = Label("PressAnyKey", title, "PRESS ANY KEY", 24, Palette.CloakWhite, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(900, 50));
            titlePrompt.characterSpacing = 18;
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
            Wire(shell, "prompt", prompt);
            Wire(shell, "subtitle", subtitle);
            Wire(shell, "endTitle", endTitle);
            Wire(shell, "endStats", endStats);
            Wire(shell, "endNote", endNote);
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

        static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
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
        }

        static PrescriptStep Step(Transform parent, string name, PrescriptData data, Transform threadTarget, out GameObject go)
        {
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var step = go.AddComponent<PrescriptStep>();
            step.data = data;
            step.threadTarget = threadTarget;
            return step;
        }

        static GameObject BuildNight(NightRefs r)
        {
            var go = new GameObject("Night");
            var run = go.AddComponent<NightRun>();
            Wire(run, "input", r.input);
            Wire(r.shell, "run", run);
            Wire(r.intersection.bystanders, "player", r.player.transform);

            // --- P1: wave seven times at the three-way intersection (Odd)
            var p1 = Step(go.transform, "P1_Wave", Data("P1_Wave", d =>
            {
                d.id = "P1";
                d.slipTextEn = "Wave seven times at the three-way intersection.";
                d.slipTextTh = "โบกมือเจ็ดครั้งที่สามแยก";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 60f;
                d.tearable = false;
            }), r.intersection.zone.transform, out var p1Go);
            var wave = p1Go.AddComponent<GestureCountCondition>();
            wave.target = 7;
            wave.zone = r.intersection.zone;
            wave.settleSeconds = 2f;
            p1.condition = wave;
            p1.deliverLines = new[] { new DialogueLine("Pip", "(whispering) The intersection is east of here. Follow the thread.", 3.5f) };
            p1.successLines = new[] { new DialogueLine("Pip", "(whispering) Good.", 2.5f) };
            p1.failLines = new[] { new DialogueLine("", "[The locals have stopped walking. They are looking at you.]", 3.5f) };
            UnityEventTools.AddPersistentListener(p1.onSuccess, new UnityAction(r.intersection.trafficLight.FlickerGreen));
            UnityEventTools.AddPersistentListener(p1.onSuccess, new UnityAction(r.intersection.bystanders.Release));
            UnityEventTools.AddPersistentListener(p1.onFail, new UnityAction(r.intersection.bystanders.StareAtPlayer));

            // --- P2: buy one loaf, give it to the third person you meet (Normal)
            var p2 = Step(go.transform, "P2_Bread", Data("P2_Bread", d =>
            {
                d.id = "P2";
                d.slipTextEn = "Buy one loaf of bread. Give it to the third person you meet.";
                d.slipTextTh = "ซื้อขนมปังหนึ่งก้อน แล้วมอบให้คนที่สามที่คุณพบ";
                d.type = PrescriptType.Normal;
                d.deadlineSeconds = 90f;
                d.tearable = false;
            }), r.bakery.hwan.transform, out var p2Go);
            var give = p2Go.AddComponent<GiveItemToNthCondition>();
            give.seller = r.bakery.hwan;
            var people = new List<Person>();
            foreach (var w in r.walkers) people.Add(w.GetComponent<Person>());
            give.people = people.ToArray();
            give.nth = 3;
            give.meetDistance = 3f;
            give.perfectSeconds = 60f;
            give.sellerLines = new[]
            {
                new DialogueLine("Hwan", "One loaf? Here. Still warm.", 2.6f),
                new DialogueLine("Hwan", "(quietly) Busy day for your people. I got a slip of my own this week.", 3.6f),
                new DialogueLine("Hwan", "I can't speak to customers after dark. Easy enough. I close early.", 3.8f),
            };
            foreach (var w in r.walkers) UnityEventTools.AddPersistentListener(give.onBought, new UnityAction(w.Begin));
            p2.condition = give;
            p2.successLines = new[] { new DialogueLine("Old woman", "(taking it with both hands) Bless you, child.", 3f) };
            p2.failLines = new[] { new DialogueLine("", "[The bread drops into a puddle.]", 3f) };

            // --- P3: pet a four-legged animal five times before the bell (Odd + deadline)
            var p3 = Step(go.transform, "P3_Dog", Data("P3_Dog", d =>
            {
                d.id = "P3";
                d.slipTextEn = "Pet a four-legged animal five times before the bell.";
                d.slipTextTh = "ลูบสัตว์สี่ขาห้าครั้งก่อนระฆังดัง";
                d.type = PrescriptType.Odd;
                d.deadlineSeconds = 45f;
                d.tearable = false;
            }), r.yard.dog.transform, out var p3Go);
            var pet = p3Go.AddComponent<InteractCountCondition>();
            pet.target = r.yard.dogInteract;
            pet.count = 5;
            pet.prompt = "[E] Pet";
            pet.perfectSeconds = 20f;
            pet.marker = r.yard.dogMarker;
            UnityEventTools.AddPersistentListener(pet.onEach, new UnityAction(r.yard.dog.Pet));
            p3.condition = pet;
            UnityEventTools.AddPersistentListener(p3.onSuccess, new UnityAction(r.yard.bell.Toll));
            UnityEventTools.AddPersistentListener(p3.onSuccess, new UnityAction(r.yard.dog.FollowToGate));
            UnityEventTools.AddPersistentListener(p3.onFail, new UnityAction(r.yard.bell.TollHanging));
            UnityEventTools.AddPersistentListener(p3.onFail, new UnityAction(r.yard.dog.WanderOff));

            var manager = go.AddComponent<PrescriptManager>();
            manager.slots = new[]
            {
                new PrescriptSlot { label = "P1 Wave", phase = DayPhase.Afternoon, variantsByFailTier = new[] { p1 } },
                new PrescriptSlot { label = "P2 Bread", phase = DayPhase.Afternoon, variantsByFailTier = new[] { p2 } },
                new PrescriptSlot { label = "P3 Dog", phase = DayPhase.GoldenHour, variantsByFailTier = new[] { p3 } },
            };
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
            return go;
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
