using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Flat-shaded low-poly meshes, face images and the people body kit (art bible: chunky shapes,
    /// about 6 heads tall, slightly big head and hands). Meshes and images are saved as assets so scenes keep them.
    /// </summary>
    public static class LowPoly
    {
        public const string MeshDir = "Assets/_Prescript/Meshes";
        public const string FaceDir = "Assets/_Prescript/Textures/Face";
        const string MatDir = "Assets/_Prescript/Materials";

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        // ---------------------------------------------------------------- meshes

        /// <summary>A tapered prism standing on y = 0: radius r0 at the bottom, r1 at the top, depth squashed by zScale.</summary>
        public static Mesh Prism(int sides, float r0, float r1, float h, float zScale = 1f)
        {
            string key = $"Prism_{sides}_{r0:0.###}_{r1:0.###}_{h:0.###}_{zScale:0.###}";
            return Saved(key, (v, t) =>
            {
                float step = Mathf.PI * 2f / sides, start = step * 0.5f; // a flat face looks forward
                Vector3 P(float a, float r, float y) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * zScale);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = start + i * step, a1 = a0 + step;
                    Vector3 b0 = P(a0, r0, 0f), b1 = P(a1, r0, 0f), t0 = P(a0, r1, h), t1 = P(a1, r1, h);
                    Vector3 outward = P((a0 + a1) * 0.5f, 1f, 0f);
                    Quad(v, t, b0, b1, t1, t0, outward);
                    if (r0 > 0f) Tri(v, t, Vector3.zero, b0, b1, Vector3.down);
                    if (r1 > 0f) Tri(v, t, new Vector3(0f, h, 0f), t0, t1, Vector3.up);
                }
            });
        }

        /// <summary>A faceted ball of radius r: few rings so every facet reads under cel shading.</summary>
        public static Mesh Ball(int rings, int segments, float r)
        {
            string key = $"Ball_{rings}_{segments}_{r:0.###}";
            return Saved(key, (v, t) =>
            {
                Vector3 P(int ring, int seg)
                {
                    float lat = Mathf.PI * ring / rings, lon = Mathf.PI * 2f * (seg + 0.5f) / segments;
                    return new Vector3(Mathf.Sin(lat) * Mathf.Sin(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Cos(lon)) * r;
                }
                for (int i = 0; i < rings; i++)
                for (int j = 0; j < segments; j++)
                {
                    Vector3 a = P(i, j), b = P(i, j + 1), c = P(i + 1, j + 1), d = P(i + 1, j);
                    Vector3 outward = (a + b + c + d).normalized;
                    if (i == 0) Tri(v, t, a, c, d, outward);
                    else if (i == rings - 1) Tri(v, t, a, b, c, outward);
                    else Quad(v, t, a, b, c, d, outward);
                }
            });
        }

        /// <summary>
        /// Part of a tapered tube, open at both ends, running from fromDeg to toDeg (0 = forward). Both sides are
        /// drawn, so the inside shows through the opening: cloaks, hoods, sleeves that hang open.
        /// </summary>
        public static Mesh Arc(int sides, float r0, float r1, float h, float zScale, float fromDeg, float toDeg)
        {
            string key = $"Arc_{sides}_{r0:0.###}_{r1:0.###}_{h:0.###}_{zScale:0.###}_{fromDeg:0}_{toDeg:0}";
            return Saved(key, (v, t) =>
            {
                float a0 = fromDeg * Mathf.Deg2Rad, step = (toDeg - fromDeg) * Mathf.Deg2Rad / sides;
                Vector3 P(float a, float r, float y) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * zScale);
                for (int i = 0; i < sides; i++)
                {
                    float a = a0 + i * step, b = a + step;
                    Vector3 outward = P((a + b) * 0.5f, 1f, 0f);
                    Vector3 p0 = P(a, r0, 0f), p1 = P(b, r0, 0f), p2 = P(b, r1, h), p3 = P(a, r1, h);
                    Quad(v, t, p0, p1, p2, p3, outward);
                    Quad(v, t, p0, p1, p2, p3, -outward);
                }
            });
        }

        /// <summary>A faceted ball with the facets facing forward (within openDeg of +z) left out, both sides drawn: a hood.</summary>
        public static Mesh Hood(int rings, int segments, float r, float openDeg)
        {
            string key = $"Hood_{rings}_{segments}_{r:0.###}_{openDeg:0}";
            return Saved(key, (v, t) =>
            {
                Vector3 P(int ring, int seg)
                {
                    float lat = Mathf.PI * ring / rings, lon = Mathf.PI * 2f * (seg + 0.5f) / segments;
                    return new Vector3(Mathf.Sin(lat) * Mathf.Sin(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Cos(lon)) * r;
                }
                float cos = Mathf.Cos(openDeg * Mathf.Deg2Rad);
                for (int i = 0; i < rings; i++)
                for (int j = 0; j < segments; j++)
                {
                    Vector3 a = P(i, j), b = P(i, j + 1), c = P(i + 1, j + 1), d = P(i + 1, j);
                    Vector3 outward = (a + b + c + d).normalized;
                    if (outward.z > cos) continue;
                    foreach (var side in new[] { outward, -outward })
                    {
                        if (i == 0) Tri(v, t, a, c, d, side);
                        else if (i == rings - 1) Tri(v, t, a, b, c, side);
                        else Quad(v, t, a, b, c, d, side);
                    }
                }
            });
        }

        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(v, t, a, b, c, outward);
            Tri(v, t, a, c, d, outward);
        }

        /// <summary>Unshared corners give flat facets; winding is chosen so the face looks outward.</summary>
        static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(n); t.Add(n + 1); t.Add(n + 2);
        }

        static Mesh Saved(string key, Action<List<Vector3>, List<int>> fill)
        {
            if (Cache.TryGetValue(key, out var cached) && cached) return cached;
            EnsureFolder(MeshDir);
            string path = $"{MeshDir}/{key}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = !mesh;
            if (fresh) mesh = new Mesh { name = key };
            var v = new List<Vector3>();
            var t = new List<int>();
            fill(v, t);
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>A mesh part: its own GameObject, no collider.</summary>
        public static Transform Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 euler = default, Vector3? scale = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale ?? Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        public static Transform Cube(string name, Transform parent, Material mat, Vector3 pos, Vector3 size, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        public static Material Mat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat") ?? throw new InvalidOperationException("Material not found: " + name);

        // ---------------------------------------------------------------- people

        public class Look
        {
            public float height = 1f;
            public Material legs, shoes, top, sleeves, skin, hair;
            public bool eyes = true; // false when a blindfold covers them
        }

        public class Body
        {
            public Transform torso, head, armL, armR, lookPoint;
            public FaceDecal face;
        }

        /// <summary>
        /// Low-poly person under root: everything hangs off "Torso" (Actor poses it), with "Head" and "LookPoint"
        /// where the rest of the game looks for them. About 1.8 m at height 1: six heads.
        /// </summary>
        public static Body Person(Transform root, Look look)
        {
            float h = look.height;
            var b = new Body();
            b.torso = new GameObject("Torso").transform;
            b.torso.SetParent(root, false);
            var torso = b.torso;
            var sleeves = look.sleeves ? look.sleeves : look.top;

            for (int s = -1; s <= 1; s += 2)
            {
                Cube(s < 0 ? "ShoeL" : "ShoeR", torso, look.shoes, new Vector3(0.1f * s, 0.04f, 0.03f), new Vector3(0.12f, 0.08f, 0.25f));
                Part(s < 0 ? "LegL" : "LegR", torso, Prism(6, 0.072f, 0.095f, 0.78f * h), look.legs, new Vector3(0.1f * s, 0.06f, 0f));
            }
            Part("Hips", torso, Prism(6, 0.19f, 0.185f, 0.16f * h, 0.72f), look.legs, new Vector3(0f, 0.8f * h, 0f));
            Part("Chest", torso, Prism(6, 0.185f, 0.24f, 0.48f * h, 0.68f), look.top, new Vector3(0f, 0.94f * h, 0f));
            Part("Shoulders", torso, Prism(6, 0.24f, 0.1f, 0.08f, 0.68f), look.top, new Vector3(0f, 1.42f * h, 0f));
            Part("Neck", torso, Prism(6, 0.058f, 0.052f, 0.1f), look.skin, new Vector3(0f, 1.46f * h, 0f));

            b.head = new GameObject("Head").transform;
            b.head.SetParent(torso, false);
            b.head.localPosition = new Vector3(0f, 1.47f * h + 0.17f, 0f);
            Part("Skull", b.head, Ball(5, 8, 0.16f), look.skin, Vector3.zero, default, new Vector3(0.95f, 1.05f, 0.98f));
            if (look.hair) Part("Hair", b.head, Ball(4, 8, 0.165f), look.hair, new Vector3(0f, 0.035f, -0.025f), new Vector3(-12f, 0f, 0f), new Vector3(1f, 0.85f, 1f));
            b.lookPoint = new GameObject("LookPoint").transform;
            b.lookPoint.SetParent(torso, false);
            b.lookPoint.localPosition = b.head.localPosition;
            b.face = Face(b.head, 0.165f, look.eyes);

            Transform Arm(string name, float side)
            {
                var arm = new GameObject(name).transform;
                arm.SetParent(torso, false);
                arm.localPosition = new Vector3(0.265f * side, 1.4f * h, 0f);
                arm.localRotation = Quaternion.Euler(0f, 0f, 7f * side);
                Part("Upper", arm, Prism(6, 0.056f, 0.072f, 0.3f * h), sleeves, new Vector3(0f, -0.3f * h, 0f));
                Part("Fore", arm, Prism(6, 0.046f, 0.058f, 0.28f * h), sleeves, new Vector3(0f, -0.57f * h, 0f));
                Part("Hand", arm, Ball(3, 6, 0.062f), look.skin, new Vector3(0f, -0.62f * h, 0.01f), default, new Vector3(0.8f, 1.15f, 0.95f));
                return arm;
            }
            b.armL = Arm("ArmL", -1f);
            b.armR = Arm("ArmR", 1f);

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f * h, 0f);
            col.height = 1.8f * h;
            col.radius = 0.26f;
            return b;
        }

        // ---------------------------------------------------------------- the Index

        /// <summary>
        /// A Proselyte over black formal clothes: a short white hooded cloak, open at the front, with a gold hem,
        /// gold front edges and a gold clasp; a belt with a gold buckle and gold coat buttons; a black blindfold
        /// edged in gold (build the body with eyes = false).
        /// </summary>
        public static void ProselyteCostume(Body b, float h = 1f)
        {
            Material cloak = Mat("M_Cloak"), gold = Mat("M_GoldTrim"), black = Mat("M_Formal"), belt = Mat("M_Trim");
            var t = b.torso;
            const float Z = 0.78f, From = 22f, To = 338f;

            // Skirt from the waist, a band over the shoulders that clears the tops of the arms, then a yoke closing
            // at the neck; each piece has a gold strip along the front opening.
            var rings = new[] { (0.98f, 0.43f), (1.34f, 0.39f), (1.44f, 0.33f), (1.53f, 0.12f) };
            for (int i = 0; i < rings.Length - 1; i++)
            {
                var (y0, r0) = rings[i];
                var (y1, r1) = rings[i + 1];
                var at = new Vector3(0f, y0 * h, 0f);
                float tall = (y1 - y0) * h;
                Part("Cloak", t, Arc(10, r0, r1, tall, Z, From, To), cloak, at);
                foreach (var (a0, a1) in new[] { (From, From + 6f), (To - 6f, To) })
                    Part("CloakEdge", t, Arc(1, r0 + 0.006f, r1 + 0.006f, tall, Z, a0, a1), gold, at);
            }
            Part("CloakHem", t, Arc(10, 0.438f, 0.435f, 0.045f, Z, From, To), gold, new Vector3(0f, 0.976f * h, 0f));
            Part("Clasp", t, Ball(3, 6, 0.028f), gold, new Vector3(0f, 1.465f * h, 0.15f));
            Cube("ClaspChain", t, gold, new Vector3(0f, 1.465f * h, 0.145f), new Vector3(0.15f, 0.012f, 0.012f));

            // The hood, up, open at the face, with a drape behind the neck down into the yoke.
            Part("Hood", b.head, Hood(5, 8, 0.205f, 44f), cloak, new Vector3(0f, 0.02f, -0.035f), default, new Vector3(1.02f, 1.06f, 1.1f));
            Part("HoodDrape", t, Arc(4, 0.25f, 0.19f, 0.2f, 1f, 112f, 248f), cloak, new Vector3(0f, 1.45f * h, -0.03f));
            // Blindfold: a black band over the eyes with a gold line above and below.
            Part("Blindfold", b.head, Prism(8, 0.17f, 0.17f, 0.066f), black, new Vector3(0f, -0.012f, 0f), default, new Vector3(0.97f, 1f, 1f));
            foreach (float y in new[] { -0.016f, 0.05f })
                Part("BlindfoldTrim", b.head, Prism(8, 0.173f, 0.173f, 0.01f), gold, new Vector3(0f, y, 0f), default, new Vector3(0.97f, 1f, 1f));

            Part("Belt", t, Prism(8, 0.212f, 0.212f, 0.05f, 0.74f), belt, new Vector3(0f, 0.9f * h, 0f));
            Cube("Buckle", t, gold, new Vector3(0f, 0.925f * h, 0.153f), new Vector3(0.055f, 0.045f, 0.015f));
            foreach (float y in new[] { 1.05f, 1.17f, 1.29f })
            {
                float r = Mathf.Lerp(0.185f, 0.24f, (y - 0.94f) / 0.48f);
                Cube("Button", t, gold, new Vector3(0f, y * h, r * 0.68f * 0.866f + 0.006f), new Vector3(0.028f, 0.028f, 0.012f));
            }
        }

        /// <summary>
        /// The standard-issue short sword: a straight blade, a small gold guard and pommel, a grip wrapped in gold
        /// with black bands. Origin at the guard, blade along -y, grip along +y.
        /// </summary>
        public static Transform ShortSword(string name, Transform parent)
        {
            Material gold = Mat("M_GoldTrim"), black = Mat("M_Formal"), steel = Mat("M_Steel");
            var s = new GameObject(name).transform;
            s.SetParent(parent, false);
            Part("Grip", s, Prism(6, 0.019f, 0.021f, 0.15f), gold, new Vector3(0f, 0.012f, 0f));
            foreach (float y in new[] { 0.05f, 0.1f })
                Part("GripBand", s, Prism(6, 0.023f, 0.023f, 0.012f), black, new Vector3(0f, y, 0f));
            Part("Pommel", s, Ball(3, 6, 0.028f), gold, new Vector3(0f, 0.175f, 0f));
            Cube("Guard", s, gold, new Vector3(0f, 0f, 0f), new Vector3(0.13f, 0.024f, 0.034f));
            Cube("Blade", s, steel, new Vector3(0f, -0.29f, 0f), new Vector3(0.046f, 0.56f, 0.012f));
            Cube("Fuller", s, black, new Vector3(0f, -0.25f, 0f), new Vector3(0.01f, 0.42f, 0.0135f));
            Part("Tip", s, Prism(4, 0.033f, 0f, 0.05f, 0.26f), steel, new Vector3(0f, -0.57f, 0f), new Vector3(180f, 0f, 0f));
            return s;
        }

        /// <summary>A black lacquered sheath with a gold throat and tip, hung from the left hip, with the sword in it.
        /// Returns the sheath and the sword inside, so drawing hides that sword and shows one in the hand.</summary>
        public static (Transform sheath, Transform sword) SheathedSword(Body b, float h = 1f)
        {
            Material gold = Mat("M_GoldTrim"), black = Mat("M_Formal");
            var sheath = new GameObject("Sheath").transform;
            sheath.SetParent(b.torso, false);
            sheath.localPosition = new Vector3(-0.245f, 0.86f * h, 0.03f);
            sheath.localRotation = Quaternion.Euler(55f, 0f, -4f);
            Part("Scabbard", sheath, Prism(6, 0.03f, 0.036f, 0.6f, 0.5f), black, new Vector3(0f, -0.61f, 0f));
            Part("Throat", sheath, Prism(6, 0.041f, 0.041f, 0.045f, 0.55f), gold, new Vector3(0f, -0.05f, 0f));
            Part("Chape", sheath, Prism(6, 0.02f, 0.034f, 0.06f, 0.55f), gold, new Vector3(0f, -0.64f, 0f));
            Cube("Hanger", sheath, Mat("M_Trim"), new Vector3(0.03f, -0.1f, 0f), new Vector3(0.05f, 0.02f, 0.08f));
            var sword = ShortSword("SheathedSword", sheath);
            return (sheath, sword);
        }

        /// <summary>Eyes and mouth as floating images just in front of the head, facing forward.</summary>
        static FaceDecal Face(Transform head, float radius, bool withEyes)
        {
            var face = head.gameObject.AddComponent<FaceDecal>();
            var mat = FaceMaterial();
            Renderer Decal(string name, float y, Vector2 size)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = name;
                go.transform.SetParent(head, false);
                go.transform.localPosition = new Vector3(0f, y, radius + 0.012f);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                return r;
            }
            if (withEyes) face.eyes = Decal("Eyes", 0.015f, new Vector2(0.2f, 0.1f));
            face.mouth = Decal("Mouth", -0.075f, new Vector2(0.13f, 0.065f));
            var images = FaceImages();
            face.eyeImages = images.eyes;
            face.mouthImages = images.mouths;
            face.SetMood(FaceMood.Neutral);
            return face;
        }

        // ---------------------------------------------------------------- face images

        static (Texture2D[] eyes, Texture2D[] mouths) faceImages;

        static Material FaceMaterial()
        {
            string path = $"{MatDir}/M_FaceDecal.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", FaceImages().eyes[0]);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static (Texture2D[] eyes, Texture2D[] mouths) FaceImages()
        {
            if (faceImages.eyes != null && faceImages.eyes[0]) return faceImages;
            Color ink = Palette.Ink, white = Palette.Paper;
            const int EW = 256, EH = 128, MW = 128, MH = 64;
            float[] eyeX = { 74f, 182f };

            // Open: tall dark ovals with a catch-light. Wide: pale eyes, small pupils. Closed: lids down. Happy: arcs up.
            var open = Paint("eyes_open", EW, EH, (x, y) =>
            {
                foreach (var cx in eyeX)
                {
                    if (Ellipse(x, y, cx + 5f, 73f, 6.5f, 6.5f) < 0f) return white;
                    if (Ellipse(x, y, cx, 64f, 17f, 27f) < 0f) return ink;
                }
                return Color.clear;
            });
            var wide = Paint("eyes_wide", EW, EH, (x, y) =>
            {
                foreach (var cx in eyeX)
                {
                    float e = Ellipse(x, y, cx, 64f, 23f, 30f);
                    if (Ellipse(x, y, cx, 62f, 6f, 6f) < 0f) return ink;
                    if (e < -4.5f) return white;
                    if (e < 0f) return ink;
                }
                return Color.clear;
            });
            var closed = Paint("eyes_closed", EW, EH, (x, y) =>
            {
                foreach (var cx in eyeX)
                    if (Arc(x, y, cx, 66f, 22f, -9f) < 3.2f) return ink;
                return Color.clear;
            });
            var happy = Paint("eyes_happy", EW, EH, (x, y) =>
            {
                foreach (var cx in eyeX)
                    if (Arc(x, y, cx, 56f, 22f, 14f) < 3.4f) return ink;
                return Color.clear;
            });

            var neutral = Paint("mouth_neutral", MW, MH, (x, y) => Arc(x, y, 64f, 32f, 16f, 0f) < 3.2f ? ink : Color.clear);
            var smile = Paint("mouth_smile", MW, MH, (x, y) => Arc(x, y, 64f, 38f, 22f, -12f) < 3.4f ? ink : Color.clear);
            var openMouth = Paint("mouth_open", MW, MH, (x, y) => Ellipse(x, y, 64f, 30f, 10f, 14f) < 0f ? ink : Color.clear);
            var sad = Paint("mouth_sad", MW, MH, (x, y) => Arc(x, y, 64f, 26f, 18f, 9f) < 3.2f ? ink : Color.clear);

            faceImages = (new[] { open, wide, closed, happy }, new[] { neutral, smile, openMouth, sad });
            return faceImages;
        }

        /// <summary>Negative inside an ellipse, in pixels (approximate distance).</summary>
        static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        /// <summary>Distance to a parabola arc from (cx - half, cy) to (cx + half, cy) whose middle sits at cy + bend.</summary>
        static float Arc(float x, float y, float cx, float cy, float half, float bend)
        {
            float best = float.MaxValue;
            for (int i = 0; i <= 32; i++)
            {
                float u = -1f + 2f * i / 32f;
                float px = cx + u * half, py = cy + bend * (1f - u * u);
                best = Mathf.Min(best, (x - px) * (x - px) + (y - py) * (y - py));
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Draws at 4x and averages down, so edges are smooth; saves a PNG with clean transparent edges.</summary>
        static Texture2D Paint(string name, int w, int h, Func<float, float, Color> shade)
        {
            EnsureFolder(FaceDir);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            const int ss = 4;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color sum = Color.clear;
                float alpha = 0f;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    var c = shade(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss);
                    sum += c * c.a;
                    alpha += c.a;
                }
                px[y * w + x] = alpha > 0f ? new Color(sum.r / alpha, sum.g / alpha, sum.b / alpha, alpha / (ss * ss)) : Color.clear;
            }
            tex.SetPixels(px);
            tex.Apply();
            string path = $"{FaceDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
