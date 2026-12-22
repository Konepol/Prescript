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

        /// <summary>
        /// Rig joints and how they blend: at merge, vertices within `blend` of a joint's pivot, measured along its
        /// axis, share their weight between the joint and its parent bone, so elbows, knees and hair chains bend
        /// smoothly instead of hinging like separate blocks. Two bones at most per vertex.
        /// </summary>
        static readonly Dictionary<Transform, (float blend, Vector3 axis)> Joints = new Dictionary<Transform, (float, Vector3)>();

        /// <summary>Marks bone as a joint of its parent; axis is local, pointing from the joint away from the parent.</summary>
        public static void Joint(Transform bone, float blend, Vector3 axis) => Joints[bone] = (blend, axis.normalized);

        /// <summary>An empty bone under parent at localPos.</summary>
        public static Transform Bone(Transform parent, string name, Vector3 localPos)
        {
            var b = new GameObject(name).transform;
            b.SetParent(parent, false);
            b.localPosition = localPos;
            return b;
        }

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

        /// <summary>
        /// A revolved profile: rings of (y, radius) pairs from bottom to top, with as many edge loops as the profile
        /// has points. A flat face looks forward unless startDeg is given (0 puts a corner forward). Ends with a
        /// radius are capped; twoSided draws the inside too, for open collars and cuffs.
        /// </summary>
        public static Mesh Lathe(int sides, float zScale, bool twoSided, params Vector2[] profile) =>
            Lathe(sides, zScale, 180f / sides, twoSided, profile);

        public static Mesh Lathe(int sides, float zScale, float startDeg, bool twoSided, params Vector2[] profile)
        {
            var key = new System.Text.StringBuilder($"Lathe_{sides}_{zScale:0.###}_{startDeg:0.#}_{(twoSided ? 2 : 1)}");
            foreach (var q in profile) key.Append($"_{q.x:0.###}x{q.y:0.###}");
            return Saved(key.ToString(), (v, t) => LatheFill(v, t, sides, zScale, startDeg, twoSided, profile));
        }

        static void LatheFill(List<Vector3> v, List<int> t, int sides, float zScale, float startDeg, bool twoSided, Vector2[] profile)
        {
            float step = Mathf.PI * 2f / sides, start = startDeg * Mathf.Deg2Rad;
            Vector3 P(float a, float r, float y) => new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * zScale);
            for (int i = 0; i < sides; i++)
            {
                float a0 = start + i * step, a1 = a0 + step;
                Vector3 across = P((a0 + a1) * 0.5f, 1f, 0f);
                for (int k = 0; k < profile.Length - 1; k++)
                {
                    Vector2 lo = profile[k], hi = profile[k + 1];
                    // Outward in the (radius, y) plane: the tangent turned a quarter.
                    Vector3 outward = across * (hi.x - lo.x) + Vector3.up * -(hi.y - lo.y);
                    Vector3 p0 = P(a0, lo.y, lo.x), p1 = P(a1, lo.y, lo.x), p2 = P(a1, hi.y, hi.x), p3 = P(a0, hi.y, hi.x);
                    Quad(v, t, p0, p1, p2, p3, outward);
                    if (twoSided) Quad(v, t, p0, p1, p2, p3, -outward);
                }
                Vector2 bottom = profile[0], top = profile[profile.Length - 1];
                if (bottom.y > 0f && !twoSided) Tri(v, t, new Vector3(0f, bottom.x, 0f), P(a0, bottom.y, bottom.x), P(a1, bottom.y, bottom.x), Vector3.down);
                if (top.y > 0f && !twoSided) Tri(v, t, new Vector3(0f, top.x, 0f), P(a0, top.y, top.x), P(a1, top.y, top.x), Vector3.up);
            }
        }

        /// <summary>The radius of a lathe profile at height y, for placing things on its surface.</summary>
        public static float RadiusAt(Vector2[] profile, float y)
        {
            if (y <= profile[0].x) return profile[0].y;
            for (int k = 0; k < profile.Length - 1; k++)
                if (y <= profile[k + 1].x)
                    return Mathf.Lerp(profile[k].y, profile[k + 1].y, Mathf.InverseLerp(profile[k].x, profile[k + 1].x, y));
            return profile[profile.Length - 1].y;
        }

        /// <summary>
        /// A ball of hair that sits over the skull, down to a smooth hairline: frontLat degrees from the crown at the
        /// forehead, round the ears at the sides and low at the nape. Every column ends exactly on the hairline, so the
        /// edge is one clean curve instead of steps.
        /// </summary>
        public static Mesh HairCap(int rings, int segments, float r, float frontLat = 68f)
        {
            return Saved($"HairCapS_{rings}_{segments}_{r:0.###}_{frontLat:0}", (v, t) =>
            {
                const float sideLat = 112f, backLat = 125f;
                float a = ((frontLat + backLat) * 0.5f + sideLat) * 0.5f, b = (frontLat - backLat) * 0.5f, c = (frontLat + backLat) * 0.5f - a;
                float Edge(float lon) => (a + b * Mathf.Cos(lon) + c * Mathf.Cos(2f * lon)) * Mathf.Deg2Rad;
                Vector3 P(int ring, float lon)
                {
                    float lat = Edge(lon) * ring / rings;
                    return new Vector3(Mathf.Sin(lat) * Mathf.Sin(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Cos(lon)) * r;
                }
                for (int j = 0; j < segments; j++)
                {
                    float lon0 = Mathf.PI * 2f * j / segments, lon1 = Mathf.PI * 2f * (j + 1) / segments;
                    for (int i = 0; i < rings; i++)
                    {
                        Vector3 p0 = P(i, lon0), p1 = P(i, lon1), p2 = P(i + 1, lon1), p3 = P(i + 1, lon0);
                        Vector3 outward = ((p0 + p1 + p2 + p3) * 0.25f).normalized;
                        foreach (var side in new[] { outward, -outward })
                        {
                            if (i == 0) Tri(v, t, p0, p2, p3, side);
                            else Quad(v, t, p0, p1, p2, p3, side);
                        }
                    }
                }
            });
        }

        /// <summary>One thick, pointed lock of hair, from root to tip, and the bone group it rides.</summary>
        public struct Lock
        {
            public Vector3 root, tip, outHint;
            public float w, th, bulge;
            public string group;
        }

        /// <summary>
        /// A lock as flat facets: wide across, thin toward the head, bowing outward by bulge so it arcs over the head
        /// instead of cutting into it. The root sinks into the cap.
        /// </summary>
        static void Clump(List<Vector3> v, List<int> t, Lock l)
        {
            var axis = l.tip - l.root;
            var ax = axis.normalized;
            var o = (l.outHint - Vector3.Dot(l.outHint, ax) * ax).normalized;
            var s = Vector3.Cross(ax, o).normalized;
            Vector3[] Sec(Vector3 c, float ww, float tt) => new[] { c + s * ww, c + o * tt, c - s * ww, c - o * tt * 0.35f };
            Vector3 c0 = l.root, c1 = l.root + axis * 0.45f + o * l.bulge;
            var a = Sec(c0, l.w, l.th);
            var b = Sec(c1, l.w * 0.85f, l.th * 0.8f);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(v, t, a[i], a[j], b[j], b[i], (a[i] + a[j] + b[i] + b[j]) * 0.25f - (c0 + c1) * 0.5f);
                Tri(v, t, b[i], b[j], l.tip, (b[i] + b[j] + l.tip) / 3f - (c1 + l.tip) * 0.5f);
            }
            Quad(v, t, a[0], a[1], a[2], a[3], -ax);
        }

        static Mesh LockMesh(string key, List<Lock> locks) => Saved(key, (v, t) =>
        {
            foreach (var l in locks) Clump(v, t, l);
        });

        // The hair cap's centre, radius and squash, matching the "Hair" part.
        static readonly Vector3 CapCentre = new Vector3(0f, 0.006f, -0.006f);
        static readonly Vector3 CapScale = new Vector3(0.97f, 1.02f, 1f);
        const float CapR = 0.166f; // inside the blindfold band (0.165 across) so the band sits over the hair
        static Vector3 OnCap(float latDeg, float lonDeg, float r)
        {
            float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
            return CapCentre + Vector3.Scale(new Vector3(Mathf.Sin(la) * Mathf.Sin(lo), Mathf.Cos(la), Mathf.Sin(la) * Mathf.Cos(lo)), CapScale) * r;
        }

        /// <summary>A lock rooted on the cap at (lat, lon) that falls along the head, lifted off it by `lift`.</summary>
        static Lock Falling(string group, float lat, float lon, float len, float lift, float w, float th, Vector3 sway = default)
        {
            var root = OnCap(lat, lon, CapR * 0.96f);
            var n = (root - CapCentre).normalized;
            var down = Vector3.down - Vector3.Dot(Vector3.down, n) * n;
            if (down.sqrMagnitude < 1e-4f) down = Vector3.back;
            var dir = (down.normalized + n * lift + sway).normalized;
            return new Lock { root = root, tip = root + dir * len, outHint = n, w = w, th = th, bulge = len * 0.12f, group = group };
        }

        /// <summary>A lock lying back over the head from (lat, lon), as if combed toward the nape.</summary>
        static Lock Swept(float lat, float lon, float len, float w, float th)
        {
            var root = OnCap(lat, lon, CapR * 0.9f); // buried, so only the combed length shows
            var n = (root - CapCentre).normalized;
            var back = Vector3.back - Vector3.Dot(Vector3.back, n) * n;
            if (back.sqrMagnitude < 1e-4f) back = Vector3.down;
            var dir = (back.normalized + n * 0.05f + Vector3.down * 0.1f).normalized;
            return new Lock { root = root, tip = root + dir * len, outHint = n, w = w, th = th, bulge = len * 0.07f, group = "Swept" };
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

        static Mesh Saved(string key, Action<List<Vector3>, List<int>> fill, Action<Mesh> after = null)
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
            after?.Invoke(mesh);
            mesh.RecalculateNormals();
            SmoothOutlineNormals(mesh);
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Flat facets split the inked outline open at every hard edge, so each vertex also carries the average of
        /// the facet normals meeting at its corner, in the tangent channel (skinning bends it with the cloak), with
        /// w = 2 to tell ToonShade's outline to use it. Facets facing the other way (the inside of a two-sided cloak)
        /// are kept apart.
        /// </summary>
        internal static void SmoothOutlineNormals(Mesh mesh)
        {
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = Vector3Int.RoundToInt(verts[i] * 10000f);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<int>();
                list.Add(i);
            }
            var tangents = new Vector4[verts.Length];
            foreach (var list in groups.Values)
                foreach (int i in list)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (int j in list)
                        if (Vector3.Dot(normals[j], normals[i]) > 0f) sum += normals[j];
                    var n = sum.sqrMagnitude > 1e-8f ? sum.normalized : normals[i];
                    tangents[i] = new Vector4(n.x, n.y, n.z, 2f);
                }
            mesh.tangents = tangents;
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

        const string PaintDir = MatDir + "/Painted";

        /// <summary>A material by name, as its painted character version.</summary>
        public static Material PMat(string name) => Paint(Mat(name));

        /// <summary>
        /// The painted version of a material for people: ToonShade/Stylized with its Painterly preset (painted shadow
        /// edge, hue-shifted shadows, inked outline that swells and tapers), faint brush strokes and blue-black ink.
        /// Colour and glow come from the source material, so the world and the people stay one palette.
        /// </summary>
        public static Material Paint(Material src)
        {
            if (!src || src.name.EndsWith("_Paint")) return src;
            EnsureFolder(PaintDir);
            string path = $"{PaintDir}/{src.name}_Paint.mat";
            var shader = Shader.Find("ToonShade/Stylized");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            Painted(m, src.GetColor("_BaseColor"), src.GetColor("_EmissionColor"), true);
            return m;
        }

        /// <summary>
        /// A model whose texture was hand-painted with it (light, shadow and ink lines in the texture): the stylized
        /// shader shows it as painted and only adds the outline, highlight and rim.
        /// </summary>
        public static Material PaintedTexture(string name, string texturePath, bool matte = false)
        {
            EnsureFolder(PaintDir);
            string path = $"{PaintDir}/{name}.mat";
            var shader = Shader.Find("ToonShade/Stylized");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            Painted(m, Color.white, Color.black, true);
            AssetDatabase.ImportAsset(texturePath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!tex)
            {
                AssetDatabase.Refresh();                    // a texture Maya just wrote may not be known yet
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            if (!tex) Debug.LogError("Painted texture not found: " + texturePath);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_PaintedLight", 1f);
            m.SetFloat("_StrokeStrength", 0f);
            m.SetFloat("_HatchStrength", 0f);
            if (matte)                                       // walls and props: a broad shine would wash a whole flat face white
            {
                m.SetFloat("_SpecStrength", 0f);
                m.SetFloat("_RimStrength", 0.08f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Hair gets its own painted copy: flat colour, no specular dabs, lighter streaks.</summary>
        public static Material PaintHair(Material src)
        {
            if (!src) return src;
            string name = src.name.Replace("_Paint", "").Replace("_Hair", "");
            EnsureFolder(PaintDir);
            string path = $"{PaintDir}/{name}_Hair.mat";
            var shader = Shader.Find("ToonShade/Stylized");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            Painted(m, src.GetColor("_BaseColor"), Color.black, true);
            m.SetFloat("_SpecStrength", 0f);
            m.SetFloat("_StrokeStrength", 0.08f);
            m.SetFloat("_HairStrands", 0.8f);
            m.SetFloat("_HairStrandFreq", 34f);
            m.SetFloat("_HairBand", 0.85f);
            m.SetFloat("_HairBandHeight", 0.45f);
            m.SetFloat("_HairBandWidth", 0.12f);
            m.SetFloat("_HairBandLift", 0.45f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// The Painterly look on a ToonShade/Stylized material, tuned to Prescript's palette. People get the ink hull
        /// outline; the world leaves it to the screen outline, which suits big flat boxes better.
        /// </summary>
        public static void Painted(Material m, Color color, Color emission, bool hullOutline)
        {
            ToonPresets.Apply(m, 2);
            m.SetColor("_BaseColor", color);
            m.SetColor("_EmissionColor", emission);
            m.SetShaderPassEnabled("ToonOutline", hullOutline);
            m.SetColor("_OutlineColor", Palette.Ink);
            m.SetFloat("_OutlineFromAlbedo", 0.2f);
            // One even line around the whole figure: a strong thick/thin swing read as a shifted shadow copy
            // on thin parts like hair strands.
            m.SetFloat("_OutlineWidth", 4f);
            m.SetFloat("_OutlineVariation", 0.3f);
            m.SetFloat("_OutlineThinMin", 0.6f);
            m.SetFloat("_OutlineThickMax", 1.4f);
            m.SetFloat("_OutlineDepthPush", 2f);
            // Every part of a figure shares group 1, so no line is drawn where hair meets hair or face; the world
            // writes 0 and keeps the screen outline.
            m.SetFloat("_OutlineGroup", hullOutline ? 1f : 0f);
            // Shadows cool toward the palette's blue-grey rather than the preset's violet.
            m.SetColor("_ShadowTint", new Color(0.74f, 0.78f, 0.92f));
            m.SetFloat("_ShadowHueShift", 0.35f);
            m.SetColor("_BounceColor", new Color(0.75f, 0.78f, 0.9f));
            m.SetFloat("_BounceStrength", 0.06f);
            m.SetFloat("_PaintScale", 9f);
            // Only a wobble on the shadow's edge: stronger, the noise breaks a grazed surface into blotches.
            m.SetFloat("_PaintAmount", 0.1f);
            m.SetFloat("_SpecStrength", 0.22f);
            m.SetFloat("_StrokeStrength", 0.16f);
            m.SetFloat("_StrokeScale", 18f);
            if (!hullOutline)
            {
                // Walls are big: broader brush, fewer streaks, and no highlight glinting off concrete.
                m.SetFloat("_PaintScale", 4f);
                m.SetFloat("_StrokeScale", 7f);
                m.SetFloat("_StrokeStrength", 0.12f);
                m.SetFloat("_SpecStrength", 0f);
                m.SetFloat("_RimStrength", 0.1f);
            }
            EditorUtility.SetDirty(m);
        }

        public static Material Mat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat") ?? throw new InvalidOperationException("Material not found: " + name);

        // ---------------------------------------------------------------- hair rigs

        static SpringChain HairSpring(Transform root, Body b, string name, float stiffness, float damping, float gravity, float flutter, float maxSwing, params Transform[] roots)
        {
            var go = new GameObject(name);
            go.transform.SetParent(b.head, false);
            var sc = go.AddComponent<SpringChain>();
            sc.roots = roots;
            sc.body = root;
            sc.stiffness = stiffness;
            sc.damping = damping;
            sc.gravity = gravity;
            sc.flutter = flutter;
            sc.maxSwing = maxSwing;
            sc.colliderBones = new[] { b.head };
            sc.colliderOffsets = new[] { Vector3.zero };
            sc.colliderRadii = new[] { 0.15f };
            return sc;
        }

        // ---------------------------------------------------------------- hair: blockout, then strands

        /// <summary>
        /// The big shape of a hairstyle (the blockout): a shell around the head whose radius and hem vary with
        /// direction, the hem cut into points. Strands are then laid along its surface for detail.
        /// </summary>
        public class HairBlock
        {
            public Vector3 centre;
            public float radius;
            public Func<float, float> hem;               // hem's angle from the crown (deg) at longitude lon (deg, 0 = face)
            public Func<float, float, float> fullness;   // radius multiplier at (lat, lon)
            public Func<float, float> tooth;             // how far the hem's points reach past the hem (deg) at lon
            public int teeth = 14;
            public float R(float lat, float lon) => radius * fullness(lat, lon);
        }

        static Vector3 Sphere(float latDeg, float lonDeg)
        {
            float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(la) * Mathf.Sin(lo), Mathf.Cos(la), Mathf.Sin(la) * Mathf.Cos(lo));
        }

        static void LatLon(Vector3 n, out float lat, out float lon)
        {
            lat = Mathf.Acos(Mathf.Clamp(n.y, -1f, 1f)) * Mathf.Rad2Deg;
            lon = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
        }

        static Vector3 Tangent(Vector3 d, Vector3 n) => (d - Vector3.Dot(d, n) * n).normalized;

        /// <summary>
        /// The blockout mesh: rings from latStart down to the hem, every other column reaching on into a point, the
        /// last rings tucking in toward the head like hair ends do. Two-sided, since the underside shows.
        /// </summary>
        static Mesh HairShell(string key, HairBlock d, float latStart = 0f, int rings = 8) => Saved(key, (v, t) =>
        {
            int cols = d.teeth * 2;
            var grid = new Vector3[rings + 1, cols + 1];
            for (int k = 0; k <= cols; k++)
            {
                float lon = 360f * k / cols;
                for (int i = 0; i <= rings; i++)
                {
                    float f = (float)i / rings;
                    float lat = Mathf.Lerp(latStart, d.hem(lon), f) + (i == rings && k % 2 == 1 ? d.tooth(lon) : 0f);
                    float tuck = Mathf.Lerp(1f, 0.93f, f * f);
                    grid[i, k] = d.centre + Sphere(lat, lon) * d.R(lat, lon) * tuck;
                }
            }
            for (int k = 0; k < cols; k++)
            for (int i = 0; i < rings; i++)
            {
                // Where the block closes to nothing (a nape toward the face), leave it out instead of drawing slivers.
                float lonA = 360f * k / cols, lonB = 360f * (k + 1) / cols;
                if (d.hem(lonA) + d.tooth(lonA) - latStart < 2f && d.hem(lonB) + d.tooth(lonB) - latStart < 2f) continue;
                Vector3 a = grid[i, k], b = grid[i, k + 1], c = grid[i + 1, k + 1], e = grid[i + 1, k];
                Vector3 outward = ((a + b + c + e) * 0.25f - d.centre).normalized;
                foreach (var side in new[] { outward, -outward })
                {
                    if (i == 0 && latStart <= 0f) Tri(v, t, a, c, e, side);
                    else Quad(v, t, a, b, c, e, side);
                }
            }
        });

        /// <summary>
        /// A strand's path: from (lat, lon) on the block it steps along the surface, turning toward the flow, and
        /// lifts off toward the tip. curl turns it a little each step for a less combed look.
        /// </summary>
        static Vector3[] Walk(HairBlock d, float lat, float lon, float length, Func<Vector3, Vector3> flow, float lift, float curl, int steps = 8)
        {
            const float off = 0.004f;
            var pts = new Vector3[steps + 1];
            var n = Sphere(lat, lon);
            var p = d.centre + n * (d.R(lat, lon) + off);
            var dir = Tangent(flow(n), n);
            pts[0] = p;
            for (int s = 1; s <= steps; s++)
            {
                float f = (float)s / steps;
                dir = Tangent(Vector3.Lerp(dir, flow(n), 0.35f), n);
                dir = Quaternion.AngleAxis(curl, n) * dir;
                p += dir * (length / steps);
                n = (p - d.centre).normalized;
                LatLon(n, out float la, out float lo);
                p = d.centre + n * (d.R(la, lo) + off + lift * f * f);
                pts[s] = p;
            }
            return pts;
        }

        /// <summary>
        /// A strand as flat facets along its path: wide across, thin, tapering to a point, with a ridge on top so it
        /// catches the cel bands.
        /// </summary>
        static void Ribbon(List<Vector3> v, List<int> t, Vector3 centre, Vector3[] pts, float width, float thick)
        {
            int n = pts.Length;
            Vector3[] Section(int i)
            {
                float f = (float)i / (n - 1);
                var up = (pts[i] - centre).normalized;
                var along = (i < n - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]).normalized;
                var side = Vector3.Cross(up, along).normalized;
                float w = width * Mathf.Lerp(0.85f, 1f, Mathf.Sin(f * Mathf.PI * 0.5f + 0.3f)) * (1f - Mathf.Pow(f, 1.7f));
                float th = thick * (1f - 0.6f * f);
                var p = pts[i];
                return new[] { p - side * w, p + up * th, p + side * w, p - up * th * 0.3f };
            }
            var prev = Section(0);
            Quad(v, t, prev[0], prev[1], prev[2], prev[3], -(pts[1] - pts[0]));
            for (int i = 1; i < n; i++)
            {
                var mid = (pts[i - 1] + pts[i]) * 0.5f;
                if (i == n - 1)
                {
                    for (int k = 0; k < 4; k++) Tri(v, t, prev[k], prev[(k + 1) % 4], pts[i], (prev[k] + prev[(k + 1) % 4]) * 0.5f - pts[i - 1]);
                    break;
                }
                var cur = Section(i);
                for (int k = 0; k < 4; k++)
                {
                    int m = (k + 1) % 4;
                    Quad(v, t, prev[k], prev[m], cur[m], cur[k], (prev[k] + prev[m] + cur[k] + cur[m]) * 0.25f - mid);
                }
                prev = cur;
            }
        }

        struct StrandSpec
        {
            public string group;
            public Vector3[] path;
            public float width, thick;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>
        /// Pip's block: a round, slightly full shape. At the front it comes down over the blindfold as a fringe;
        /// at the sides and back it stops just above the band, so the blindfold reads as tied over the hair.
        /// </summary>
        static readonly HairBlock PipBlock = new HairBlock
        {
            centre = new Vector3(0f, 0.012f, -0.01f),
            radius = 0.184f,
            hem = lon => Mathf.Lerp(80f, 83f, Smooth(0.25f, 0.8f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            fullness = (lat, lon) => 1f + 0.05f * Mathf.Sin(lat * Mathf.Deg2Rad) * Mathf.Lerp(1f, 0.4f, Smooth(0.3f, 0.9f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            tooth = lon => Mathf.Lerp(7f, 11f, Smooth(0.25f, 0.8f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            teeth = 14,
        };

        // ---------------------------------------------------------------- hair: clean locks

        /// <summary>
        /// One lock of hair as clean topology: a few columns across and rows along, its vertices shared so the lock
        /// shades smooth like one painted shape, with its own edge so neighbouring locks part with a crisp line.
        /// It runs along the head's surface from one direction to another, widening from the root and narrowing to
        /// a point, with a little thickness so its edge shows.
        /// </summary>
        struct HairLockSpec
        {
            public Vector3 from, to;      // directions from the block's centre
            public float width;           // half-width at its widest, degrees across the head
            public float rootScale;       // width at the root relative to the widest
            public float ridge;           // how much the middle stands proud of the edges
            public float layer;           // radius added so overlapping locks stack instead of fighting
            public float flick;           // metres the tip lifts off the head
            public float hug;             // radius the tip settles to (0 = stays on the block)
            public float thick;           // thickness at the root
        }

        static void SharedFace(List<int> t, List<Vector3> v, int a, int b, int c, Vector3 outward)
        {
            var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, outward) < 0f) (b, c) = (c, b);
            t.Add(a); t.Add(b); t.Add(c);
        }

        static void SmoothLock(List<Vector3> v, List<int> t, HairBlock d, HairLockSpec L, int rows = 10, int cols = 4)
        {
            Vector3 A = L.from.normalized, B = L.to.normalized;
            var op = new Vector3[rows + 1, cols + 1];
            var ip = new Vector3[rows + 1, cols + 1];
            for (int i = 0; i <= rows; i++)
            {
                float f = Mathf.Pow((float)i / rows, 0.9f);
                var c = Vector3.Slerp(A, B, f).normalized;
                var along = (Vector3.Slerp(A, B, Mathf.Min(f + 0.01f, 1f)) - Vector3.Slerp(A, B, Mathf.Max(f - 0.01f, 0f))).normalized;
                var side = Vector3.Cross(c, along).normalized;
                float hw = L.width * Mathf.Deg2Rad * Mathf.Lerp(L.rootScale, 1f, Smooth(0f, 0.3f, f)) * Mathf.Pow(1f - Smooth(0.55f, 1f, f), 0.75f);
                for (int j = 0; j <= cols; j++)
                {
                    float a = 2f * j / cols - 1f;
                    var dir = (c + side * Mathf.Tan(hw * a)).normalized;
                    LatLon(dir, out float lat, out float lon);
                    float r = d.R(lat, lon) * (1f + L.layer) * (1f + L.ridge * (1f - a * a));
                    if (L.hug > 0f) r = Mathf.Lerp(r, L.hug * (1f + L.layer), Smooth(0.35f, 1f, f));
                    r += L.flick * f * f * f;
                    float thick = Mathf.Lerp(L.thick, 0.004f, f) * (0.55f + 0.45f * (1f - a * a));
                    op[i, j] = d.centre + dir * r;
                    ip[i, j] = d.centre + dir * (r - thick);
                }
            }
            // Outside and inside: shared corners, so each is one smooth surface.
            int baseO = v.Count;
            for (int i = 0; i <= rows; i++) for (int j = 0; j <= cols; j++) v.Add(op[i, j]);
            int baseI = v.Count;
            for (int i = 0; i <= rows; i++) for (int j = 0; j <= cols; j++) v.Add(ip[i, j]);
            int O(int i, int j) => baseO + i * (cols + 1) + j;
            int I(int i, int j) => baseI + i * (cols + 1) + j;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    var outward = op[i, j] + op[i + 1, j + 1] - 2f * d.centre;
                    SharedFace(t, v, O(i, j), O(i, j + 1), O(i + 1, j + 1), outward);
                    SharedFace(t, v, O(i, j), O(i + 1, j + 1), O(i + 1, j), outward);
                    SharedFace(t, v, I(i, j), I(i, j + 1), I(i + 1, j + 1), -outward);
                    SharedFace(t, v, I(i, j), I(i + 1, j + 1), I(i + 1, j), -outward);
                }
            // The edges: their own corners, so the lock's rim is a crisp line against its neighbours.
            for (int i = 0; i < rows; i++)
            {
                Quad(v, t, op[i, 0], op[i + 1, 0], ip[i + 1, 0], ip[i, 0], op[i, 0] - op[i, cols]);
                Quad(v, t, op[i, cols], op[i + 1, cols], ip[i + 1, cols], ip[i, cols], op[i, cols] - op[i, 0]);
            }
            for (int j = 0; j < cols; j++)
                Quad(v, t, op[0, j], op[0, j + 1], ip[0, j + 1], ip[0, j], op[0, j] - op[1, j]);
        }

        /// <summary>
        /// A smooth under-layer that fills the gaps between locks: a band of the block from latFrom to the hem less
        /// a margin, over the longitudes given, in two skins so it reads solid from below.
        /// </summary>
        static void SmoothCap(List<Vector3> v, List<int> t, HairBlock d, float latFrom, float hemLess, float lonFrom, float lonTo, float scale, int rows = 8, int segs = 28)
        {
            var grid = new int[rows + 1, segs + 1];
            var inner = new int[rows + 1, segs + 1];
            for (int k = 0; k <= segs; k++)
            {
                float lon = Mathf.Lerp(lonFrom, lonTo, (float)k / segs);
                float hem = d.hem(lon) - hemLess;
                for (int i = 0; i <= rows; i++)
                {
                    float lat = Mathf.Lerp(latFrom, hem, (float)i / rows);
                    var n = Sphere(lat, lon);
                    float r = d.R(lat, lon) * scale;
                    grid[i, k] = v.Count; v.Add(d.centre + n * r);
                    inner[i, k] = v.Count; v.Add(d.centre + n * (r - 0.01f));
                }
            }
            for (int k = 0; k < segs; k++)
                for (int i = 0; i < rows; i++)
                {
                    var outward = v[grid[i, k]] + v[grid[i + 1, k + 1]] - 2f * d.centre;
                    SharedFace(t, v, grid[i, k], grid[i, k + 1], grid[i + 1, k + 1], outward);
                    SharedFace(t, v, grid[i, k], grid[i + 1, k + 1], grid[i + 1, k], outward);
                    SharedFace(t, v, inner[i, k], inner[i, k + 1], inner[i + 1, k + 1], -outward);
                    SharedFace(t, v, inner[i, k], inner[i + 1, k + 1], inner[i + 1, k], -outward);
                }
        }

        /// <summary>The nape below the band: hugs the skull closely.</summary>
        static readonly HairBlock PipNapeBlock = new HairBlock
        {
            centre = new Vector3(0f, 0.012f, -0.01f),
            radius = 0.165f,
            // Longest at the middle of the nape, shorter toward the ears, and narrowing in toward the neck.
            hem = lon => Mathf.Lerp(104f, 118f, Smooth(0.45f, 0.95f, -Mathf.Cos(lon * Mathf.Deg2Rad))),
            fullness = (lat, lon) => 1f - 0.08f * Smooth(100f, 125f, lat),
            tooth = lon => 0f,
        };

        /// <summary>
        /// Pip's locks, laid out from the sketch: every upper lock grows from a whorl on the back of the crown;
        /// five chunky bangs fall over the blindfold, a lock at each temple frames the cheek, the sides and back come
        /// down to just above the band. Below the band a short layered nape flicks out a little.
        /// </summary>
        static List<(HairBlock block, HairLockSpec spec)> PipLocks(bool fringeOnly = false, float lift = 1f)
        {
            var d = PipBlock;
            var whorl = Sphere(24f, 172f);
            var list = new List<(HairBlock, HairLockSpec)>();
            var fringe = new List<(HairBlock, HairLockSpec)>();
            int n = 0;
            void Upper(float lon, float extra, float width, float flick = 0.004f, float hug = 0f, float drift = 0f, float layer = -1f, bool onFringe = false)
            {
                var tip = Sphere(d.hem(lon) + extra, lon + drift);
                (onFringe ? fringe : list).Add((d, new HairLockSpec
                {
                    from = whorl, to = tip, width = width, rootScale = 0.3f, ridge = 0.06f,
                    layer = layer >= 0f ? layer : (n++ % 3) * 0.012f, flick = flick, hug = hug, thick = 0.035f,
                }));
            }
            // Fringe parted a little to Pip's left: the bangs on each side sweep away from the part, sharp-tipped
            // and uneven, as Project Moon draws them. Two of them sit on the fringe bone so they bounce and drop.
            Upper(-50f, 12f, 11f, 0.008f, 0f, -7f);
            Upper(-28f, 21f, 13f, 0.004f, 0f, -9f, 0.02f, true);
            Upper(-6f, 16f, 12f, 0.004f, 0f, -7f);
            Upper(13f, 10f, 9f, 0.006f, 0f, -4f, 0.03f);
            Upper(31f, 18f, 12f, 0.004f, 0f, 9f, 0.02f, true);
            Upper(52f, 11f, 11f, 0.008f, 0f, 7f);
            // Temples: long locks framing the cheeks, settling close to the face.
            Upper(-70f, 31f, 10f, 0f, 0.174f, 7f);
            Upper(70f, 31f, 10f, 0f, 0.174f, -7f);
            // Sides and back: layered, alternately long and short, the tips lifting off the head so the outline is
            // jagged instead of a bowl.
            int k = 0;
            foreach (float lon in new[] { -92f, 92f, -112f, 112f, -132f, 132f, -152f, 152f, -170f, 170f })
            {
                bool longOne = (k++ / 2) % 2 == 0;
                Upper(lon, longOne ? 14f : 7f, 13f, (longOne ? 0.016f : 0.01f) * lift, 0f, lon * 0.07f);
            }
            // An upper layer at the back: shorter spikes lying over the lower ones, so the back reads layered.
            int u = 0;
            foreach (float lon in new[] { 142f, 166f, -166f, -142f, 118f, -118f })
                list.Add((d, new HairLockSpec
                {
                    from = whorl, to = Sphere(68f + (u++ % 2) * 7f, lon + (lon > 0f ? 5f : -5f)), width = 12f, rootScale = 0.35f, ridge = 0.07f,
                    layer = 0.04f, flick = 0.008f * lift * lift, hug = 0f, thick = 0.03f,
                }));

            // Nape, under the band: short locks hanging down to the collar.
            var nape = PipNapeBlock;
            int m = 0;
            foreach (float lon in new[] { 140f, 156f, 172f, 188f, 204f, 220f })
                list.Add((nape, new HairLockSpec
                {
                    from = Sphere(97f, lon), to = Sphere(nape.hem(lon) + 5f + (m % 2) * 4f, lon + (lon - 180f) * 0.1f),
                    width = 10f, rootScale = 1f, ridge = 0.03f, layer = (m++ % 2) * 0.008f, flick = 0.003f, hug = 0.148f, thick = 0.014f,
                }));
            return fringeOnly ? fringe : list;
        }

        /// <summary>
        /// Pip's messy short hair: one mass (an under-layer plus the locks, all on the head), the two loose wisps on a
        /// small bone that bounces and drops at dusk, and the strand that will not lie down on its own two-bone chain.
        /// Returns the wisps' spring.
        /// </summary>
        const string PipHairFbx = "Assets/_Prescript/Models/Hair/HairPip.fbx";

        /// <summary>A mesh from a model made in a 3D app (FBX under Assets/_Prescript/Models), found by its object name.</summary>
        static Mesh ModelMesh(string fbx, string name)
        {
            AssetDatabase.ImportAsset(fbx);
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (a is Mesh m && m.name == name) return m;
            throw new System.Exception($"No mesh {name} in {fbx}");
        }

        /// <summary>
        /// Pip as modelled in Maya (Art/Maya/build_character.py): one skinned body on the game's bone names, the blindfold
        /// its own skinned piece. The scene holds the FBX as a prefab instance, so it can be moved and scaled by hand;
        /// the hair, face images and sword attach here as separate pieces, and the names the game looks for
        /// (Torso, Head, LookPoint, the Sheath with its SheathedSword) are all there.
        /// </summary>
        /// <summary>
        /// A building or prop modelled and painted in Maya (Art/Maya/build_*.py), placed as a prefab instance so it can be
        /// moved, turned and scaled by hand. Its painted material shows the given texture; its glowing parts (lit
        /// windows, neon, bulbs) take the game's own materials of the same name.
        /// </summary>
        public static GameObject MayaProp(Transform parent, string name, string fbx, Vector3 localPos, float yaw, string paintMat, string paintPng)
        {
            AssetDatabase.ImportAsset(fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i].name.EndsWith("Paint") ? PaintedTexture(paintMat, paintPng, matte: true) : Mat(mats[i].name);
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);   // so a later import of the model keeps them
            }
            return go;
        }

        /// <summary>
        /// A character modelled in Maya (Art/Maya/build_character.py), placed as a prefab instance: one skinned body
        /// on the game's bone names with its painted texture. The caller adds hair, face, sword and the rest.
        /// </summary>
        static Body MayaBody(Transform parent, string name, string who, Vector3 localPos, float yaw)
        {
            string fbx = $"Assets/_Prescript/Models/Characters/{who}.fbx";
            AssetDatabase.ImportAsset(fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            go.name = name;
            var root = go.transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            string paint = $"M_{who}Paint";
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i].name == paint ? PaintedTexture(paint, $"Assets/_Prescript/Models/Characters/{who}_Paint.png") : PMat(mats[i].name);
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            var b = new Body { torso = root.Find("Torso") };
            b.head = b.torso.Find("Head");
            b.armL = b.torso.Find("ArmL");
            b.armR = b.torso.Find("ArmR");
            b.lookPoint = new GameObject("LookPoint").transform;
            b.lookPoint.SetParent(b.torso, false);
            b.lookPoint.position = b.head.position;
            return b;
        }

        /// <summary>
        /// The Maya skull is 14 cm, not 16 (six heads tall), so hair and face pieces drawn for 16 cm shrink with it,
        /// along with the springs' head colliders.
        /// </summary>
        static void FitHeadPieces(GameObject go, Body b)
        {
            const float headK = 14f / 16f;
            foreach (Transform piece in b.head)
            {
                piece.localPosition *= headK;
                piece.localScale *= headK;
            }
            foreach (var spring in go.GetComponentsInChildren<SpringChain>())
                for (int i = 0; i < spring.colliderBones.Length; i++)
                    if (spring.colliderBones[i] == b.head)
                    {
                        spring.colliderOffsets[i] *= headK;
                        spring.colliderRadii[i] *= headK;
                    }
        }

        /// <summary>
        /// Hangs a Maya cloak on the cloth simulation. A long cape is heavier and slower than the short capelet: it
        /// springs back less, swings longer and the air flares it less.
        /// </summary>
        static CloakSway MayaCape(GameObject go, Body b, float depth, bool longCape, Vector2 slit)
        {
            var sway = go.AddComponent<CloakSway>();
            sway.body = b.torso;
            var chains = new List<Transform>();
            for (int i = 0; i < 16; i++) chains.Add(b.torso.Find($"Cape_{i:00}"));
            sway.chains = chains.ToArray();
            sway.depth = depth;
            sway.slit = slit;
            sway.arms = new[] { b.armL, b.armR };
            sway.armRadius = 0.05f;
            sway.legRadius = 0.075f;
            if (longCape)
                (sway.stiffness, sway.damping, sway.drag, sway.flutter, sway.maxSwing, sway.maxBend, sway.maxReach, sway.maxSpeed) = (0.0018f, 0.018f, 0.03f, 0.9f, 45f, 30f, 0.5f, 3.5f);
            else
                (sway.stiffness, sway.damping, sway.drag, sway.flutter, sway.maxSwing, sway.maxBend, sway.maxReach, sway.maxSpeed) = (0.007f, 0.03f, 0.05f, 1.2f, 70f, 40f, 0.3f, 4f);
            return sway;
        }

        /// <summary>
        /// Gives a placed Maya person in an open scene the cloth cloak the builder would give them (Pip and the
        /// Proselytes the short capelet, Celine the long cape), replacing any cloth already there. False if the
        /// person has no cape bones.
        /// </summary>
        public static bool AddClothCape(GameObject go, string who)
        {
            var torso = go.transform.Find("Torso");
            if (!torso || !torso.Find("Cape_00")) return false;
            foreach (var old in go.GetComponents<CloakSway>()) Object.DestroyImmediate(old);
            var b = new Body { torso = torso, armL = torso.Find("ArmL"), armR = torso.Find("ArmR") };
            if (who == "Celine") MayaCape(go, b, 1.4f, true, new Vector2(-30f, 30f));
            else MayaCape(go, b, 0.8f, false, new Vector2(-34f, -14f));
            return true;
        }

        static void MayaCollider(GameObject go, float h)
        {
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f * h, 0f);
            col.height = 1.8f * h;
            col.radius = 0.26f;
        }

        public static Body MayaPip(Transform parent, string name, Vector3 localPos, float yaw)
        {
            const float h = 0.97f;
            var b = MayaBody(parent, name, "Pip", localPos, yaw);
            var root = b.torso.parent;
            var go = root.gameObject;
            b.hair = MessyHairRig(root, b, PaintHair(Mat("M_Rust")));
            b.face = Face(b.head, 0.165f, true);
            FitHeadPieces(go, b);
            SheathedSword(b, h);

            var wearer = go.AddComponent<BlindfoldWearer>();
            wearer.blindfold = root.Find("Blindfold_Mesh").gameObject;     // skinned to the Head bone in Maya
            wearer.eyes = b.face.eyes;
            wearer.fringe = b.head.Find("HairFringe_0");
            wearer.hair = b.hair;
            MayaCollider(go, h);
            AnimClips.Apply(go, "Pip");
            MayaCape(go, b, 0.8f, false, new Vector2(-34f, -14f));     // the cloak is cloth; the clips leave it alone
            wearer.Wear(true);
            return b;
        }

        /// <summary>
        /// A familia Proselyte, as modelled in Maya: Pip's build a little taller and broader, the plain (npc) painting,
        /// the spiky cut, the blindfold always on.
        /// </summary>
        public static Body MayaProselyte(Transform parent, string name, Vector3 localPos, float yaw, Material hair)
        {
            const float h = 1f;
            var b = MayaBody(parent, name, "Proselyte", localPos, yaw);
            var go = b.torso.parent.gameObject;
            Part("HairMass", b.head, SpikyHair(), PaintHair(hair), Vector3.zero);
            b.face = Face(b.head, 0.165f, false);
            FitHeadPieces(go, b);
            SheathedSword(b, h);
            MayaCollider(go, h);
            AnimClips.Apply(go, "Proselyte");
            MayaCape(go, b, 0.8f, false, new Vector2(-34f, -14f));     // the cloak is cloth; the clips leave it alone
            return b;
        }

        /// <summary>
        /// A Thumb Soldato, as modelled in Maya (Art/Maya/build_character.py thumb): the crimson coat on the cape's
        /// bones, the fedora on the Head bone, cropped hair painted on, the bayonet rifle grounded at the right foot.
        /// </summary>
        public static Body MayaThumb(Transform parent, string name, Vector3 localPos, float yaw, bool rifle = true)
        {
            const float h = 1.04f;
            var b = MayaBody(parent, name, "Thumb", localPos, yaw);
            var go = b.torso.parent.gameObject;
            b.face = Face(b.head, 0.165f, true);
            FitHeadPieces(go, b);
            if (rifle)
            {
                var r = Rifle("Rifle", b.armR.Find("Elbow"));
                var down = Quaternion.Euler(0f, 0f, -7f) * Vector3.down;
                r.localPosition = new Vector3(0f, -0.32f * h, 0.03f) + down * 0.7f;
                r.localRotation = Quaternion.Euler(0f, 0f, -7f);
            }
            MayaCollider(go, h);
            b.face.SetMood(FaceMood.Stern);
            AnimClips.Apply(go, "Thumb");
            return b;
        }

        /// <summary>
        /// A local, as modelled in Maya (Art/Maya/build_character.py local): a stout build in a hip-length work jacket
        /// open on a grey shirt, the jacket's skirt on the swinging bones, the short side part on top.
        /// </summary>
        public static Body MayaLocal(Transform parent, string name, Vector3 localPos, float yaw, Material hair)
        {
            const float h = 0.98f;
            var b = MayaBody(parent, name, "Local", localPos, yaw);
            var go = b.torso.parent.gameObject;
            Part("HairMass", b.head, LockHair("HairSidePart", SidePartBlock(false), SidePartLocks(false)), PaintHair(hair), Vector3.zero);
            b.face = Face(b.head, 0.165f, true);
            FitHeadPieces(go, b);
            MayaCollider(go, h);
            b.face.SetMood(FaceMood.Neutral);
            AnimClips.Apply(go, "Local");
            return b;
        }

        /// <summary>
        /// Hwan the baker, as modelled in Maya (Art/Maya/build_character.py hwan): the local's stout build in a work shirt
        /// with the sleeves rolled, the apron's skirt on the swinging bones, the baker's cap on the Head bone, short dark
        /// hair painted on under it.
        /// </summary>
        public static Body MayaHwan(Transform parent, string name, Vector3 localPos, float yaw)
        {
            const float h = 0.98f;
            var b = MayaBody(parent, name, "Hwan", localPos, yaw);
            var go = b.torso.parent.gameObject;
            b.face = Face(b.head, 0.165f, true);
            FitHeadPieces(go, b);
            MayaCollider(go, h);
            b.face.SetMood(FaceMood.Neutral);
            AnimClips.Apply(go, "Hwan");
            return b;
        }

        /// <summary>Celine, the Proxy, as modelled in Maya: the long open cape, the three-piece suit, silver hair in a low ponytail.</summary>
        public static Body MayaCeline(Transform parent, string name, Vector3 localPos, float yaw)
        {
            const float h = 1.06f;
            var b = MayaBody(parent, name, "Celine", localPos, yaw);
            var root = b.torso.parent;
            var go = root.gameObject;
            b.hair = PonytailRig(root, b, PaintHair(Mat("M_HairSilver")), h);
            b.face = Face(b.head, 0.165f, true);
            FitHeadPieces(go, b);
            SheathedSword(b, h);
            MayaCollider(go, h);
            b.face.SetMood(FaceMood.Neutral);
            AnimClips.Apply(go, "Celine");
            MayaCape(go, b, 1.4f, true, new Vector2(-30f, 30f));     // the cloak is cloth; the clips leave it alone
            return b;
        }

        internal static SpringChain MessyHairRig(Transform root, Body b, Material hair)
        {
            // Modelled in Maya (Art/Maya/build_pip_hair.py): one smooth mass, the strands painted on by the hair shader.
            Part("HairMass", b.head, ModelMesh(PipHairFbx, "HairPip_Mass"), hair, Vector3.zero);

            // The two front bangs ride their own bone, so they bounce, and drop lower over the eyes at dusk.
            var bangs = PipLocks(fringeOnly: true);
            var pivot = PipBlock.centre + Sphere(40f, 0f) * PipBlock.radius;
            var tips = Vector3.zero;
            foreach (var (_, spec) in bangs) tips += PipBlock.centre + spec.to.normalized * PipBlock.radius;
            tips /= bangs.Count;
            var fringe = Bone(b.head, "HairFringe_0", pivot);
            Bone(fringe, "HairFringe_End", tips - pivot);
            Part("Bangs", fringe, ModelMesh(PipHairFbx, "HairPip_Bangs"), hair, -pivot);

            // The strand that will not lie down: root, a bend, the tip.
            Vector3 a0 = new Vector3(0f, 0.19f, -0.06f), a1 = new Vector3(0.006f, 0.236f, -0.05f), a2 = new Vector3(0.022f, 0.258f, -0.004f);
            var s0 = Bone(b.head, "Ahoge_0", a0);
            var s1 = Bone(s0, "Ahoge_1", a1 - a0);
            Bone(s1, "Ahoge_End", a2 - a1);
            Joint(s1, 0.02f, a2 - a1);
            Part("Strand", s0, LockMesh("HairPip_Ahoge2", new List<Lock>
            {
                new Lock { root = a0, tip = a2, outHint = Vector3.back, w = 0.017f, th = 0.012f, bulge = 0.03f },
            }), hair, -a0);

            HairSpring(root, b, "AhogeSpring", 0.1f, 0.12f, 0.3f, 0.6f, 28f, s0);
            return HairSpring(root, b, "HairSpring", 0.2f, 0.25f, 0.4f, 0.4f, 12f, fringe);
        }

        // ---------------------------------------------------------------- hair: the other cuts

        /// <summary>
        /// Celine: a high hairline, everything combed back over the crown to a tie low at the nape. One swept lock
        /// falls across the forehead and two long strands frame the face, as Project Moon's officers wear it.
        /// </summary>
        static readonly HairBlock CelineBlock = new HairBlock
        {
            centre = new Vector3(0f, 0.012f, -0.01f),
            radius = 0.178f,
            hem = lon => Mathf.Lerp(50f, 108f, Smooth(0.95f, -0.9f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            fullness = (lat, lon) => 1f + 0.03f * Mathf.Sin(lat * Mathf.Deg2Rad),
            tooth = lon => 0f,
        };

        static List<(HairBlock, HairLockSpec)> CelineLocks()
        {
            var d = CelineBlock;
            var tie = Sphere(110f, 180f);
            var list = new List<(HairBlock, HairLockSpec)>();
            int n = 0;
            // Combed back: wide at the hairline, gathering to the tie.
            foreach (float lon in new[] { -18f, 18f, -48f, 48f, -78f, 78f, -104f, 104f, -132f, 132f, 0f })
                list.Add((d, new HairLockSpec
                {
                    from = Sphere(d.hem(lon) - 3f, lon), to = tie, width = 15f, rootScale = 1f, ridge = 0.05f,
                    layer = (n++ % 2) * 0.01f, flick = 0f, hug = 0f, thick = 0.03f,
                }));
            // A swept lock across the forehead, from the part to the temple.
            list.Add((d, new HairLockSpec
            {
                from = Sphere(22f, -30f), to = Sphere(74f, 58f), width = 11f, rootScale = 0.6f, ridge = 0.06f,
                layer = 0.03f, flick = 0.006f, hug = 0f, thick = 0.03f,
            }));
            // Long strands framing the face, down past the jaw.
            foreach (float side in new[] { -1f, 1f })
                list.Add((d, new HairLockSpec
                {
                    from = Sphere(48f, 46f * side), to = Sphere(124f, 66f * side), width = 7f, rootScale = 0.7f, ridge = 0.04f,
                    layer = 0.025f, flick = 0f, hug = 0.168f, thick = 0.022f,
                }));
            return list;
        }

        /// <summary>
        /// A short side-parted cut (the familia, Hwan, the locals): the part on one side, the hair swept from it
        /// across and down. With bangs it falls over the forehead (or a blindfold); without, it clears the brow.
        /// </summary>
        static HairBlock SidePartBlock(bool bangs) => new HairBlock
        {
            centre = new Vector3(0f, 0.012f, -0.01f),
            radius = 0.181f,
            hem = lon => Mathf.Lerp(bangs ? 80f : 62f, 96f, Smooth(0.9f, -0.6f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            fullness = (lat, lon) => 1f + 0.035f * Mathf.Sin(lat * Mathf.Deg2Rad),
            tooth = lon => 0f,
        };

        static List<(HairBlock, HairLockSpec)> SidePartLocks(bool bangs)
        {
            var d = SidePartBlock(bangs);
            var crown = Sphere(18f, 175f);
            var part = 38f;
            var list = new List<(HairBlock, HairLockSpec)>();
            int n = 0;
            void Lock(Vector3 from, float lon, float extra, float width, float drift, float flick)
            {
                list.Add((d, new HairLockSpec
                {
                    from = from, to = Sphere(d.hem(lon) + extra, lon + drift), width = width, rootScale = 0.45f, ridge = 0.05f,
                    layer = (n++ % 3) * 0.01f, flick = flick, hug = 0f, thick = 0.03f,
                }));
            }
            // From the part: the front sweeps across to the far side, the near side drops straight.
            var partRoot = Sphere(30f, part);
            foreach (float lon in new[] { 20f, -2f, -24f, -46f })
                Lock(partRoot, lon, bangs ? 8f : 4f, 14f, -10f, 0.004f);
            Lock(partRoot, 58f, 6f, 12f, 6f, 0.004f);
            // Sides and back from the crown, ending in short points.
            foreach (float lon in new[] { -72f, 84f, -100f, 110f, -128f, 136f, -156f, 160f, 180f })
                Lock(crown, lon, 6f + (n % 2) * 4f, 15f, lon * 0.04f, 0.006f);
            return list;
        }

        /// <summary>Slicked back (the Thumb's Capo): combed straight back from a clean hairline, tight to the head.</summary>
        static readonly HairBlock SlickBlock = new HairBlock
        {
            centre = new Vector3(0f, 0.012f, -0.01f),
            radius = 0.174f,
            hem = lon => Mathf.Lerp(54f, 102f, Smooth(0.95f, -0.9f, Mathf.Cos(lon * Mathf.Deg2Rad))),
            fullness = (lat, lon) => 1f + 0.025f * Mathf.Sin(lat * Mathf.Deg2Rad),
            tooth = lon => 0f,
        };

        static List<(HairBlock, HairLockSpec)> SlickLocks()
        {
            var d = SlickBlock;
            var list = new List<(HairBlock, HairLockSpec)>();
            int n = 0;
            foreach (float lon in new[] { -16f, 16f, -46f, 46f, -76f, 76f, 0f })
            {
                float end = lon == 0f ? 180f : 180f - lon * 0.55f;
                list.Add((d, new HairLockSpec
                {
                    from = Sphere(d.hem(lon) - 2f, lon), to = Sphere(d.hem(end) + 4f, end), width = 16f, rootScale = 1f, ridge = 0.035f,
                    layer = (n++ % 2) * 0.008f, flick = 0.004f, hug = 0f, thick = 0.025f,
                }));
            }
            return list;
        }

        /// <summary>
        /// The Proselytes' cut, after the Limbus Proselyte: black, messy and spiky, full on top, the fringe falling
        /// over the blindfold and the sides and back flaring out in points. Pip's layout with the tips lifted further.
        /// </summary>
        static Mesh SpikyHair() => Saved("HairProselyte", (v, t) =>
        {
            SmoothCap(v, t, PipBlock, 0f, 1f, -180f, 180f, 0.975f);
            SmoothCap(v, t, PipNapeBlock, 96f, 5f, 138f, 222f, 0.965f, 4, 12);
            foreach (var (block, spec) in PipLocks(false, 1.9f)) SmoothLock(v, t, block, spec);
            foreach (var (block, spec) in PipLocks(true, 1.9f)) SmoothLock(v, t, block, spec);
        });

        /// <summary>An under-layer plus locks, as one smooth mass on the head.</summary>
        static Mesh LockHair(string key, HairBlock block, List<(HairBlock, HairLockSpec)> locks) => Saved(key, (v, t) =>
        {
            SmoothCap(v, t, block, 0f, 1f, -180f, 180f, 0.975f);
            foreach (var (bl, spec) in locks) SmoothLock(v, t, bl, spec);
        });

        /// <summary>
        /// Celine's hair: swept back from the face over a high hairline, tied low at the nape in a gold band, the
        /// tail a three-bone chain that rests on the cloak and swings when she turns or runs.
        /// </summary>
        static SpringChain PonytailRig(Transform root, Body b, Material hair, float h)
        {
            Part("HairMass", b.head, LockHair("HairCeline_Combed", CelineBlock, CelineLocks()), hair, Vector3.zero);

            // The tail: tied at the nape, then lying back over the collar and down the cloak.
            Vector3[] p =
            {
                new Vector3(0f, -0.045f, -0.162f), new Vector3(0f, -0.181f, -0.264f),
                new Vector3(0f, -0.33f, -0.323f), new Vector3(0f, -0.477f, -0.353f),
            };
            var t0 = Bone(b.head, "Ponytail_0", p[0]);
            var t1 = Bone(t0, "Ponytail_1", p[1] - p[0]);
            var t2 = Bone(t1, "Ponytail_2", p[2] - p[1]);
            Bone(t2, "Ponytail_End", p[3] - p[2]);
            Joint(t1, 0.05f, p[2] - p[1]);
            Joint(t2, 0.05f, p[3] - p[2]);
            Part("Tail", t0, Tube("Ponytail_Celine", p, new[] { 0.03f, 0.05f, 0.056f, 0.052f, 0.045f, 0.034f, 0.02f, 0f }, 8, 0.78f), hair, -p[0]);
            var tie = PMat("M_GoldTrim");
            var tieRot = Quaternion.FromToRotation(Vector3.up, p[0] - p[1]).eulerAngles;
            Part("Tie", t0, Lathe(8, 1f, false, V(0f, 0.034f), V(0.024f, 0.034f)), tie, (p[0] - p[1]).normalized * 0.01f, tieRot);

            var spring = HairSpring(root, b, "PonytailSpring", 0.07f, 0.1f, 2f, 0.5f, 40f, t0);
            // Keep the tail on the cloak: spheres whose backs follow the cloak's back down the torso.
            var bones = new List<Transform> { b.head };
            var offsets = new List<Vector3> { Vector3.zero };
            var radii = new List<float> { 0.16f };
            foreach (float y in new[] { 1.5f, 1.38f, 1.25f, 1.12f })
            {
                const float R = 0.28f;
                float back = -RadiusAt(CapeProfile, y) * CapeDepth;
                bones.Add(b.torso);
                offsets.Add(new Vector3(0f, y * h, back + R - 0.02f));
                radii.Add(R);
            }
            spring.colliderBones = bones.ToArray();
            spring.colliderOffsets = offsets.ToArray();
            spring.colliderRadii = radii.ToArray();
            return spring;
        }

        /// <summary>
        /// A faceted tube along a polyline, two rings per segment, radii from root to tip (the last 0 closes it to a
        /// point). Flattened front-to-back by zScale.
        /// </summary>
        static Mesh Tube(string key, Vector3[] path, float[] radii, int sides, float zScale) => Saved(key, (v, t) =>
        {
            int n = radii.Length;
            var centres = new Vector3[n];
            var dirs = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / (n - 1) * (path.Length - 1);
                int seg = Mathf.Min((int)u, path.Length - 2);
                centres[i] = Vector3.Lerp(path[seg], path[seg + 1], u - seg);
                dirs[i] = (path[seg + 1] - path[seg]).normalized;
            }
            Vector3[] Ring(int i)
            {
                var d = dirs[i];
                var side = Vector3.Cross(d, Vector3.forward).normalized;
                var back = Vector3.Cross(side, d).normalized;
                var ring = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float a = Mathf.PI * 2f * (k + 0.5f) / sides;
                    ring[k] = centres[i] + (side * Mathf.Sin(a) + back * Mathf.Cos(a) * zScale) * radii[i];
                }
                return ring;
            }
            var prev = Ring(0);
            for (int k = 1; k < sides - 1; k++) Tri(v, t, prev[0], prev[k], prev[k + 1], -dirs[0]);
            for (int i = 1; i < n; i++)
            {
                var cur = Ring(i);
                for (int k = 0; k < sides; k++)
                {
                    int m = (k + 1) % sides;
                    Vector3 outward = (prev[k] + prev[m] + cur[k] + cur[m]) * 0.25f - (centres[i - 1] + centres[i]) * 0.5f;
                    if (radii[i] > 0f) Quad(v, t, prev[k], prev[m], cur[m], cur[k], outward);
                    else Tri(v, t, prev[k], prev[m], cur[0], outward);
                }
                prev = cur;
            }
        });

        // ---------------------------------------------------------------- people

        public enum HairStyle { Cap, MessyShort, LowPonytail, SidePart, SlickBack, Spiky }

        public class Look
        {
            public float height = 1f;
            public Material legs, shoes, top, sleeves, skin, hair;
            public bool eyes = true; // false when a blindfold covers them
            public bool bangs;       // fringe falling over the forehead (and the blindfold)
            public HairStyle hairStyle;
            public Material gloves;  // black gloves (the Index); bare hands when null
        }

        public class Body
        {
            public Transform torso, head, armL, armR, lookPoint;
            public SpringChain hair;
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
            look.hair = PaintHair(look.hair);
            look.gloves = Paint(look.gloves);
            foreach (var f in new[] { "legs", "shoes", "top", "sleeves", "skin" })
            {
                var field = typeof(Look).GetField(f);
                field.SetValue(look, Paint((Material)field.GetValue(look)));
            }
            var sleeves = look.sleeves ? look.sleeves : look.top;

            for (int s = -1; s <= 1; s += 2)
            {
                // Each leg hangs from a hip pivot so walkers can swing it (Actor).
                float hipY = 0.06f + 0.78f * h;
                var hip = new GameObject(s < 0 ? "HipL" : "HipR").transform;
                hip.SetParent(torso, false);
                hip.localPosition = new Vector3(0.1f * s, hipY, 0f);
                // Knee: a hinge at the narrow of the leg; the shin and shoe blend onto it.
                var knee = Bone(hip, "Knee", new Vector3(0f, -0.36f * h, 0f));
                Joint(knee, 0.05f, Vector3.down);
                Part(s < 0 ? "ShoeL" : "ShoeR", knee, Lathe(10, 1f, false, V(0f, 0.062f), V(0.05f, 0.064f), V(0.085f, 0.05f)), look.shoes,
                    new Vector3(0f, -hipY + 0.36f * h, 0.035f), default, new Vector3(1f, 1f, 2f));
                Part(s < 0 ? "LegL" : "LegR", hip, Lathe(10, 1f, false, Leg(h)), look.legs, new Vector3(0f, 0.06f - hipY, 0f));
            }
            Part("Hips", torso, Lathe(12, 0.72f, false, V(0f, 0.188f), V(0.08f, 0.196f), V(0.16f * h, 0.186f)), look.legs, new Vector3(0f, 0.8f * h, 0f));
            Part("Chest", torso, Lathe(12, 0.68f, false, Chest(h)), look.top, new Vector3(0f, 0.94f * h, 0f));
            Part("Shoulders", torso, Lathe(12, 0.68f, false, V(0f, 0.24f), V(0.035f, 0.225f), V(0.06f, 0.18f), V(0.08f, 0.1f)), look.top, new Vector3(0f, 1.42f * h, 0f));
            Part("Neck", torso, Lathe(8, 1f, false, V(0f, 0.06f), V(0.05f, 0.055f), V(0.1f, 0.053f)), look.skin, new Vector3(0f, 1.46f * h, 0f));

            b.head = new GameObject("Head").transform;
            b.head.SetParent(torso, false);
            b.head.localPosition = new Vector3(0f, 1.47f * h + 0.17f, 0f);
            Part("Skull", b.head, Ball(8, 12, 0.16f), look.skin, Vector3.zero, default, new Vector3(0.95f, 1.05f, 0.98f));
            if (look.hair && look.hairStyle == HairStyle.MessyShort) b.hair = MessyHairRig(root, b, look.hair);
            else if (look.hair && look.hairStyle == HairStyle.LowPonytail) b.hair = PonytailRig(root, b, look.hair, h);
            else if (look.hair && look.hairStyle == HairStyle.SidePart)
                Part("HairMass", b.head, LockHair(look.bangs ? "HairSidePart_Bangs" : "HairSidePart", SidePartBlock(look.bangs), SidePartLocks(look.bangs)), look.hair, Vector3.zero);
            else if (look.hair && look.hairStyle == HairStyle.Spiky)
                Part("HairMass", b.head, SpikyHair(), look.hair, Vector3.zero);
            else if (look.hair && look.hairStyle == HairStyle.SlickBack)
                Part("HairMass", b.head, LockHair("HairSlickBack", SlickBlock, SlickLocks()), look.hair, Vector3.zero);
            else if (look.hair)
                // Anything without a cut of its own gets the short side part: no character wears the old cap.
                Part("HairMass", b.head, LockHair(look.bangs ? "HairSidePart_Bangs" : "HairSidePart", SidePartBlock(look.bangs), SidePartLocks(look.bangs)), look.hair, Vector3.zero);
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
                Part("Upper", arm, Lathe(8, 1f, false, V(0f, 0.056f), V(0.1f * h, 0.06f), V(0.22f * h, 0.07f), V(0.3f * h, 0.072f)), sleeves, new Vector3(0f, -0.3f * h, 0f));
                var elbow = Bone(arm, "Elbow", new Vector3(0f, -0.3f * h, 0f));
                Joint(elbow, 0.04f, Vector3.down);
                Part("Fore", elbow, Lathe(8, 1f, false, V(0f, 0.046f), V(0.1f * h, 0.05f), V(0.2f * h, 0.058f), V(0.28f * h, 0.057f)), sleeves, new Vector3(0f, -0.27f * h, 0f));
                Part("Hand", elbow, Ball(5, 8, 0.062f), look.gloves ? look.gloves : look.skin, new Vector3(0f, -0.32f * h, 0.01f), default, new Vector3(0.8f, 1.15f, 0.95f));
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

        public static Vector2 V(float y, float r) => new Vector2(y, r);

        /// <summary>Ankle, calf, knee, thigh.</summary>
        static Vector2[] Leg(float h) => new[] { V(0f, 0.06f), V(0.12f * h, 0.068f), V(0.28f * h, 0.083f), V(0.42f * h, 0.076f), V(0.56f * h, 0.088f), V(0.78f * h, 0.098f) };

        /// <summary>Waist up to the chest, from the hips.</summary>
        static Vector2[] Chest(float h) => new[] { V(0f, 0.186f), V(0.12f * h, 0.18f), V(0.3f * h, 0.214f), V(0.44f * h, 0.24f), V(0.48f * h, 0.238f) };

        /// <summary>
        /// Joins every mesh part of a character into one skinned model, one submesh per material. Each part rides the
        /// transform it hung from (Torso, Head, the arms, the sheath), which become its bones, so poses still work;
        /// the cloak keeps its own swinging bones. Face images and anything under keepApart (a sword that is drawn
        /// and sheathed) stay separate. Saved as Meshes/Bodies/{id}.asset.
        /// </summary>
        static void BlendJoints(Transform root, Matrix4x4 toBody, List<Vector3> verts, List<BoneWeight> weights, Func<Transform, int> boneOf)
        {
            int Depth(Transform t) { int d = 0; for (; t; t = t.parent) d++; return d; }
            var ordered = new List<Transform>();
            foreach (var j in Joints.Keys)
                if (j && j != root && j.IsChildOf(root)) ordered.Add(j);
            ordered.Sort((x, y) => Depth(x).CompareTo(Depth(y)));
            foreach (var j in ordered)
            {
                var (blend, axisLocal) = Joints[j];
                int iJ = boneOf(j), iP = boneOf(j.parent);
                Vector3 pivot = toBody.MultiplyPoint3x4(j.position);
                Vector3 axis = toBody.MultiplyVector(j.TransformDirection(axisLocal)).normalized;
                for (int k = 0; k < verts.Count; k++)
                {
                    var w = weights[k];
                    int dom = w.weight0 >= w.weight1 ? w.boneIndex0 : w.boneIndex1;
                    if (dom != iP && dom != iJ) continue;
                    float s = Vector3.Dot(verts[k] - pivot, axis);
                    if (s <= -blend) continue;                // on the parent's side
                    if (dom == iJ && s >= blend) continue;    // already the joint's
                    float f = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-blend, blend, s));
                    weights[k] = new BoneWeight { boneIndex0 = iJ, weight0 = f, boneIndex1 = iP, weight1 = 1f - f };
                }
            }
        }

        public static SkinnedMeshRenderer MergeBody(Transform root, string id, params Transform[] keepApart)
        {
            var bodyGo = new GameObject("Model");
            bodyGo.transform.SetParent(root, false);
            var body = bodyGo.transform;
            Matrix4x4 toBody = body.worldToLocalMatrix;

            var bones = new List<Transform>();
            int BoneOf(Transform t)
            {
                int i = bones.IndexOf(t);
                if (i < 0) { bones.Add(t); i = bones.Count - 1; }
                return i;
            }
            bool Apart(Transform t)
            {
                foreach (var k in keepApart)
                    if (k && (t == k || t.IsChildOf(k))) return true;
                return t.name == "Eyes" || t.name == "Mouth";
            }

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var byMat = new Dictionary<Material, List<int>>();
            void Add(Mesh mesh, Matrix4x4 m, Material[] mats, Func<int, BoneWeight> weightOf)
            {
                int start = verts.Count;
                var nm = m.inverse.transpose;
                var mv = mesh.vertices;
                var mn = mesh.normals;
                for (int i = 0; i < mv.Length; i++)
                {
                    verts.Add(m.MultiplyPoint3x4(mv[i]));
                    normals.Add(nm.MultiplyVector(mn[i]).normalized);
                    weights.Add(weightOf(i));
                }
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var mat = mats[Mathf.Min(sub, mats.Length - 1)];
                    if (!byMat.TryGetValue(mat, out var tris)) byMat[mat] = tris = new List<int>();
                    foreach (int i in mesh.GetTriangles(sub)) tris.Add(start + i);
                }
            }

            var dead = new List<GameObject>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (Apart(mf.transform) || !mf.sharedMesh) continue;
                var r = mf.GetComponent<MeshRenderer>();
                int bone = BoneOf(mf.transform.parent);
                Add(mf.sharedMesh, toBody * mf.transform.localToWorldMatrix, r.sharedMaterials, _ => new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                dead.Add(mf.gameObject);
            }
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (Apart(smr.transform) || smr.transform == body) continue;
                var map = new int[smr.bones.Length];
                for (int i = 0; i < map.Length; i++) map[i] = BoneOf(smr.bones[i]);
                var bw = smr.sharedMesh.boneWeights;
                Add(smr.sharedMesh, toBody * smr.transform.localToWorldMatrix, smr.sharedMaterials, i => new BoneWeight
                {
                    boneIndex0 = map[bw[i].boneIndex0], weight0 = bw[i].weight0,
                    boneIndex1 = map[bw[i].boneIndex1], weight1 = bw[i].weight1,
                });
                Object.DestroyImmediate(smr);
            }
            foreach (var go in dead) Object.DestroyImmediate(go);
            BlendJoints(root, toBody, verts, weights, BoneOf);

            EnsureFolder(MeshDir + "/Bodies");
            string path = $"{MeshDir}/Bodies/{id}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = !mesh;
            if (fresh) mesh = new Mesh { name = id };
            mesh.Clear();
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            var mats = new List<Material>(byMat.Keys);
            mesh.subMeshCount = mats.Count;
            for (int i = 0; i < mats.Count; i++) mesh.SetTriangles(byMat[mats[i]], i);
            mesh.boneWeights = weights.ToArray();
            var binds = new Matrix4x4[bones.Count];
            for (int i = 0; i < bones.Count; i++) binds[i] = bones[i].worldToLocalMatrix * body.localToWorldMatrix;
            mesh.bindposes = binds;
            mesh.RecalculateBounds();
            SmoothOutlineNormals(mesh);
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);

            var skin = bodyGo.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = mats.ToArray();
            skin.bones = bones.ToArray();
            skin.quality = SkinQuality.Bone2;
            var bounds = mesh.bounds;
            bounds.Expand(0.8f);
            skin.localBounds = bounds;
            return skin;
        }

        /// <summary>
        /// Joins every mesh under root into one static mesh on root, one submesh per material, and removes the parts.
        /// For set dressing that never moves: a facade's hundred little boxes become one draw per material.
        /// Saved as Meshes/{folder}/{id}.asset.
        /// </summary>
        public static void MergeStatic(Transform root, string folder, string id)
        {
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var byMat = new Dictionary<Material, List<int>>();
            var parts = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in parts)
            {
                if (mf.transform == root || !mf.sharedMesh) continue;
                var m = toRoot * mf.transform.localToWorldMatrix;
                var nm = m.inverse.transpose;
                var mesh = mf.sharedMesh;
                var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
                int start = verts.Count;
                foreach (var v in mesh.vertices) verts.Add(m.MultiplyPoint3x4(v));
                foreach (var n in mesh.normals) normals.Add(nm.MultiplyVector(n).normalized);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var mat = mats[Mathf.Min(sub, mats.Length - 1)];
                    if (!byMat.TryGetValue(mat, out var tris)) byMat[mat] = tris = new List<int>();
                    foreach (int i in mesh.GetTriangles(sub)) tris.Add(start + i);
                }
            }
            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
            if (verts.Count == 0) return;

            EnsureFolder($"{MeshDir}/{folder}");
            string path = $"{MeshDir}/{folder}/{id}.asset";
            var merged = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = !merged;
            if (fresh) merged = new Mesh { name = id };
            merged.Clear();
            merged.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            merged.SetVertices(verts);
            merged.SetNormals(normals);
            var keys = new List<Material>(byMat.Keys);
            merged.subMeshCount = keys.Count;
            for (int i = 0; i < keys.Count; i++) merged.SetTriangles(byMat[keys[i]], i);
            merged.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(merged, path);
            else EditorUtility.SetDirty(merged);

            if (!root.TryGetComponent<MeshFilter>(out var filter)) filter = root.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = merged;
            if (!root.TryGetComponent<MeshRenderer>(out var renderer)) renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = keys.ToArray();
            GameObjectUtility.SetStaticEditorFlags(root.gameObject, (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI);
        }

        // ---------------------------------------------------------------- the Index

        /// <summary>
        /// A Proselyte over black formal clothes: a short white cloak to the elbows with a stand-up collar to the
        /// chin, edged in gold, pinned with a gold brooch; the cloak hangs on bones and sways (CloakSway). A belt
        /// with a gold buckle, gold coat buttons, a black blindfold edged in gold (build the body with eyes = false).
        /// </summary>
        public static void ProselyteCostume(Body b, float h = 1f, bool blindfold = true, CapeSpec cape = null)
        {
            Material cloak = PMat("M_Cloak"), gold = PMat("M_GoldTrim"), black = PMat("M_Formal"), belt = PMat("M_Trim");
            var t = b.torso;

            Capelet(b, cloak, h, cape);
            Part("Collar", t, Lathe(16, 1f, true, V(0f, 0.138f), V(0.012f, 0.115f), V(0.034f, 0.118f), V(0.057f, 0.124f)), cloak, new Vector3(0f, 1.478f * h, 0f));
            Part("CollarRim", t, Lathe(16, 1f, true, V(0f, 0.126f), V(0.012f, 0.128f)), gold, new Vector3(0f, 1.478f * h + 0.048f, 0f));
            // Brooch on the right breast where the collar meets the cloak: a gold disc, a black ring, a gold boss.
            var brooch = new GameObject("Brooch").transform;
            brooch.SetParent(t, false);
            brooch.localPosition = new Vector3(0.085f, 1.46f * h, 0.16f);
            brooch.localRotation = Quaternion.Euler(62f, 14f, 0f);
            Part("Disc", brooch, Lathe(10, 1f, false, V(0f, 0.032f), V(0.01f, 0.032f)), gold, Vector3.zero);
            Part("Ring", brooch, Lathe(10, 1f, false, V(0f, 0.021f), V(0.004f, 0.021f)), black, new Vector3(0f, 0.009f, 0f));
            Part("Boss", brooch, Ball(4, 8, 0.012f), gold, new Vector3(0f, 0.012f, 0f));

            // Blindfold: a black band over the eyes with a gold line above and below.
            if (blindfold)
            {
                // One group, so a character who takes it off (Pip) can keep it apart from the merged body.
                var band = Bone(b.head, "Blindfold", Vector3.zero);
                // After the reference: a wide black band from the brow to the bridge of the nose, two gold lines
                // crossing in an X over the eyes and again at the back.
                Part("Band", band, Lathe(14, 1f, false, V(0f, 0.168f), V(0.04f, 0.172f), V(0.088f, 0.166f)), black, new Vector3(0f, -0.04f, 0f), default, new Vector3(0.97f, 1f, 1f));
                foreach (float roll in new[] { -13f, 13f })
                    Part("Trim", band, Lathe(14, 1f, false, V(0f, 0.176f), V(0.009f, 0.176f)), gold, new Vector3(0f, 0.002f, 0.0f), new Vector3(0f, 0f, roll), new Vector3(0.97f, 1f, 1f));
            }

            foreach (var hip in new[] { "HipL", "HipR" })
            {
                var knee = t.Find(hip + "/Knee");
                float hipY = 0.06f + 0.78f * h;
                Part("Sole", knee, Lathe(10, 1f, false, V(0f, 0.067f), V(0.014f, 0.067f)), gold,
                    new Vector3(0f, -hipY + 0.36f * h, 0.035f), default, new Vector3(1f, 1f, 2f));
            }
            Part("Belt", t, Lathe(12, 0.74f, false, V(0f, 0.21f), V(0.05f, 0.21f)), belt, new Vector3(0f, 0.9f * h, 0f));
            Cube("Buckle", t, gold, new Vector3(0f, 0.925f * h, 0.155f), new Vector3(0.055f, 0.045f, 0.015f));
            var chest = Chest(h);
            foreach (float y in new[] { 0.985f, 1.045f })
            {
                float r = RadiusAt(chest, y * h - 0.94f * h) * Mathf.Cos(Mathf.PI / 12f) * 0.68f;
                Cube("Button", t, gold, new Vector3(0f, y * h, r + 0.006f), new Vector3(0.026f, 0.026f, 0.012f));
            }
        }

        /// <summary>Cloak rings (height, radius) from the hem, just under the elbows, up to the collar.</summary>
        static readonly Vector2[] CapeProfile =
        {
            V(1.075f, 0.5f), V(1.115f, 0.482f), V(1.16f, 0.462f), V(1.205f, 0.432f), V(1.25f, 0.42f), V(1.29f, 0.408f),
            V(1.33f, 0.396f), V(1.37f, 0.382f), V(1.41f, 0.35f), V(1.44f, 0.262f), V(1.47f, 0.22f), V(1.495f, 0.135f),
        };
        const int CapeColumns = 16;
        const float CapeDepth = 0.7f, CapeShoulder = 1.41f, CapeMid = 1.25f;
        // The skirt opens at the front under the brooch (as the reference Proselytes wear it), showing the suit: from
        // SlitFrom to SlitTo degrees, the brooch's side the wider.
        const float SlitFrom = 0f, SlitTo = 22.5f;

        /// <summary>Angle of skirt column i: the columns run round from one side of the slit to the other.</summary>
        static float CapeAngle(int i) => (SlitTo + i * (360f - (SlitTo - SlitFrom)) / CapeColumns) * Mathf.Deg2Rad;

        /// <summary>
        /// The cloak as one skinned mesh: a closed yoke on the shoulders that never moves, then a skirt split at the
        /// front, with a chain of two bones under each of its 17 edge lines so it can flare and swing. Each vertex
        /// sits on one chain, at most two bones deep.
        /// </summary>
        /// <summary>A cloak's shape: its rings, the shoulder and mid heights its bones hang from, its front opening.</summary>
        public class CapeSpec
        {
            public string key;
            public Vector2[] profile;
            public float shoulder = CapeShoulder, mid = CapeMid, slitFrom, slitTo;
            public static readonly CapeSpec Proselyte = new CapeSpec { key = "Capelet_front", profile = CapeProfile, slitFrom = SlitFrom, slitTo = SlitTo };
            /// <summary>The Proxy's: from the shoulders to the ankles, open wide at the front over the suit.</summary>
            public static readonly CapeSpec Proxy = new CapeSpec
            {
                key = "ProxyCape",
                profile = new[]
                {
                    V(0.13f, 0.46f), V(0.4f, 0.43f), V(0.68f, 0.4f), V(0.94f, 0.38f), V(1.16f, 0.385f), V(1.3f, 0.4f),
                    V(1.37f, 0.385f), V(1.41f, 0.35f), V(1.44f, 0.262f), V(1.47f, 0.22f), V(1.495f, 0.135f),
                },
                mid = 0.82f, slitFrom = -40f, slitTo = 40f,
            };
        }

        static void Capelet(Body b, Material mat, float h, CapeSpec c = null)
        {
            c ??= CapeSpec.Proselyte;
            var profile = c.profile;
            float shoulder = c.shoulder, mid = c.mid;
            float CapeAngleC(int i) => (c.slitTo + i * (360f - (c.slitTo - c.slitFrom)) / CapeColumns) * Mathf.Deg2Rad;
            var go = new GameObject("Cloak");
            go.transform.SetParent(b.torso, false);
            var root = new GameObject("CloakRoot").transform;
            root.SetParent(go.transform, false);
            root.localPosition = new Vector3(0f, 1.44f * h, 0f);

            Vector3 OnCape(float angle, float y) =>
                new Vector3(Mathf.Sin(angle) * RadiusAt(profile, y), y * h, Mathf.Cos(angle) * RadiusAt(profile, y) * CapeDepth);
            var bones = new List<Transform> { root };
            var chains = new Transform[CapeColumns + 1];
            for (int i = 0; i <= CapeColumns; i++)
            {
                float ang = CapeAngleC(i);
                Vector3 p0 = OnCape(ang, shoulder), p1 = OnCape(ang, mid), tip = OnCape(ang, profile[0].x);
                var b0 = new GameObject($"Cape{i}").transform;
                b0.SetParent(root, false);
                b0.localPosition = p0 - root.localPosition;
                var b1 = new GameObject($"Cape{i}Low").transform;
                b1.SetParent(b0, false);
                b1.localPosition = p1 - p0;
                var end = new GameObject($"Cape{i}Hem").transform;
                end.SetParent(b1, false);
                end.localPosition = tip - p1;
                bones.Add(b0);
                bones.Add(b1);
                chains[i] = b0;
            }

            var weights = new List<BoneWeight>();
            var mesh = Saved($"{c.key}_{h:0.###}", (v, t) =>
            {
                weights.Clear();
                void Face(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, BoneWeight w0, BoneWeight w1, BoneWeight w2, BoneWeight w3, Vector3 outward)
                {
                    foreach (var side in new[] { outward, -outward })
                    {
                        bool flip = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), side) < 0f;
                        int n = v.Count;
                        v.AddRange(new[] { p0, p1, p2, p3 });
                        weights.AddRange(new[] { w0, w1, w2, w3 });
                        if (flip) t.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                        else t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                    }
                }
                var rootOnly = Pair(0, 0, 0f);
                // Yoke: closed all round, on the root bone, reaching a little below the shoulder ring to hide the seam.
                float[] yoke = { 1.4f, shoulder, 1.44f, 1.47f, 1.495f };
                float step = Mathf.PI * 2f / CapeColumns;
                for (int i = 0; i < CapeColumns; i++)
                for (int k = 0; k < yoke.Length - 1; k++)
                {
                    // The front opening runs up into the yoke, ending just under the brooch.
                    float a0 = i * step, a1 = a0 + step;
                    float centre = Mathf.Repeat((a0 + a1) * 0.5f * Mathf.Rad2Deg + 180f, 360f) - 180f;
                    if (k < 2 && centre > c.slitFrom - 1f && centre < c.slitTo + 1f) continue;
                    Vector3 outward = new Vector3(Mathf.Sin(a0 + step * 0.5f), 0.4f, Mathf.Cos(a0 + step * 0.5f));
                    Face(OnCape(a0, yoke[k]), OnCape(a1, yoke[k]), OnCape(a1, yoke[k + 1]), OnCape(a0, yoke[k + 1]),
                        rootOnly, rootOnly, rootOnly, rootOnly, outward);
                }
                // Skirt: shoulder ring down to the hem, each edge line on its own chain.
                BoneWeight Skirt(int i, float y) => Pair(1 + 2 * i, 2 + 2 * i, Mathf.InverseLerp(mid + 0.04f, mid - 0.02f, y));
                for (int i = 0; i < CapeColumns; i++)
                for (int k = 0; k < profile.Length - 1 && profile[k].x < shoulder; k++)
                {
                    float y0 = profile[k].x, y1 = profile[k + 1].x, a0 = CapeAngleC(i), a1 = CapeAngleC(i + 1);
                    Vector3 outward = new Vector3(Mathf.Sin((a0 + a1) * 0.5f), 0f, Mathf.Cos((a0 + a1) * 0.5f));
                    Face(OnCape(a0, y0), OnCape(a1, y0), OnCape(a1, y1), OnCape(a0, y1),
                        Skirt(i, y0), Skirt(i + 1, y0), Skirt(i + 1, y1), Skirt(i, y1), outward);
                }
            }, m =>
            {
                m.boneWeights = weights.ToArray();
                var binds = new Matrix4x4[bones.Count];
                for (int n = 0; n < bones.Count; n++)
                    binds[n] = bones[n].worldToLocalMatrix * go.transform.localToWorldMatrix;
                m.bindposes = binds;
            });

            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterial = mat;
            skin.bones = bones.ToArray();
            skin.rootBone = root;
            skin.quality = SkinQuality.Bone2;
            skin.localBounds = new Bounds(new Vector3(0f, -0.7f, 0f), new Vector3(1.4f, 1.9f, 1.4f));

            var sway = go.AddComponent<CloakSway>();
            sway.body = b.torso;
            sway.chains = chains;
            sway.depth = CapeDepth;
            sway.arms = new[] { b.armL, b.armR };
        }

        /// <summary>Weight between two bones: t = 0 all on a, 1 all on b.</summary>
        static BoneWeight Pair(int a, int b, float t) => new BoneWeight { boneIndex0 = a, weight0 = 1f - t, boneIndex1 = b, weight1 = t };

        /// <summary>
        /// The Index longsword: a long straight blade of diamond section to a point, a gold cross guard with round
        /// ends, a two-hand grip in black with gold bands, a gold wheel pommel. Origin at the guard, blade along -y.
        /// </summary>
        /// <summary>The Proxy's long coat: a white skirt from the waist to below the knee with a gold hem and a gold
        /// edge down the front opening. Goes with a white top and the Proselyte cloak, no blindfold.</summary>
        public static void ProxyCoat(Body b, float h = 1f)
        {
            Material white = PMat("M_Cloak"), gold = PMat("M_GoldTrim");
            float waist = 0.93f * h, hem = 0.42f * h;
            Part("CoatSkirt", b.torso, Lathe(14, 0.78f, false, V(0f, 0.262f), V((waist - hem) * 0.5f, 0.238f), V(waist - hem, 0.214f)), white, new Vector3(0f, hem, 0f));
            Part("CoatHem", b.torso, Lathe(14, 0.78f, false, V(0f, 0.268f), V(0.035f, 0.264f)), gold, new Vector3(0f, hem - 0.005f, 0f));
            Cube("CoatEdge", b.torso, gold, new Vector3(0f, (waist + hem) * 0.5f, 0.2f), new Vector3(0.03f, waist - hem, 0.02f), new Vector3(-4.5f, 0f, 0f));
        }

        /// <summary>
        /// A coat open at the front, as one layer: rings (height, radius) from the hem up, wrapped round the body
        /// from fromDeg to toDeg (0 = straight ahead). outward = false gives its lining, facing in.
        /// </summary>
        public static Mesh OpenDrape(string key, float fromDeg, float toDeg, int sides, float zScale, bool outward, params Vector2[] rings) => Saved(key, (v, t) =>
        {
            Vector3 P(float deg, Vector2 ring) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * ring.y, ring.x, Mathf.Cos(deg * Mathf.Deg2Rad) * ring.y * zScale);
            for (int i = 0; i < sides; i++)
            {
                float a0 = Mathf.Lerp(fromDeg, toDeg, (float)i / sides), a1 = Mathf.Lerp(fromDeg, toDeg, (float)(i + 1) / sides);
                for (int k = 0; k < rings.Length - 1; k++)
                {
                    Vector3 p00 = P(a0, rings[k]), p10 = P(a1, rings[k]), p11 = P(a1, rings[k + 1]), p01 = P(a0, rings[k + 1]);
                    var mid = (p00 + p11) * 0.5f;
                    var axis = new Vector3(0f, mid.y, 0f);
                    Quad(v, t, p00, p10, p11, p01, outward ? mid - axis : axis - mid);
                }
            }
        });

        /// <summary>
        /// The Thumb, after the Limbus Soldato and the Ruina Capos: a dark suit over a black mandarin-collar shirt
        /// with gold buttons, a crimson overcoat worn with the sleeves on, edged and cuffed in gold, the rank badge
        /// in gold on the left breast. A Soldato's coat reaches the knee and goes with a crimson fedora; a Capo's
        /// reaches the ankle, with gold stripes on the cuffs and no hat. Wear it with look.sleeves set to crimson.
        /// </summary>
        public static void ThumbCostume(Body b, float h, bool capo)
        {
            Material crimson = PMat("M_ThumbCrimson"), gold = PMat("M_GoldTrim"), black = PMat("M_Formal");
            var t = b.torso;
            // Shirt: a black band collar and a column of gold buttons showing between the coat's fronts.
            Part("ShirtCollar", t, Lathe(12, 0.8f, false, V(0f, 0.1f), V(0.035f, 0.098f)), black, new Vector3(0f, 1.455f * h, 0f));
            foreach (float y in new[] { 1.37f, 1.3f, 1.23f, 1.16f })
                Cube("ShirtButton", t, gold, new Vector3(0f, y * h, 0.168f), new Vector3(0.02f, 0.02f, 0.01f), new Vector3(0f, 0f, 45f));
            Part("Belt", t, Lathe(12, 0.74f, false, V(0f, 0.21f), V(0.045f, 0.21f)), black, new Vector3(0f, 0.9f * h, 0f));

            // The coat: open at the front, from the hem up to the collar, with a gold edge down both fronts and
            // round the hem.
            float hem = (capo ? 0.16f : 0.5f) * h;
            var rings = new[]
            {
                V(hem, capo ? 0.33f : 0.3f), V(Mathf.Lerp(hem, 0.8f * h, 0.5f), capo ? 0.29f : 0.275f), V(0.8f * h, 0.255f), V(0.98f * h, 0.24f),
                V(1.2f * h, 0.262f), V(1.36f * h, 0.27f), V(1.42f * h, 0.245f), V(1.47f * h, 0.17f),
            };
            const float open = 24f;
            string k = capo ? "Capo" : "Soldato";
            Part("Overcoat", t, OpenDrape($"ThumbCoat_{k}_{h:0.##}", open, 360f - open, 18, 0.74f, true, rings), crimson, Vector3.zero);
            var lining = new Vector2[rings.Length];
            for (int i = 0; i < rings.Length; i++) lining[i] = V(rings[i].x, rings[i].y - 0.008f);
            Part("Lining", t, OpenDrape($"ThumbCoatLining_{k}_{h:0.##}", open, 360f - open, 18, 0.74f, false, lining), black, Vector3.zero);
            var edge = new Vector2[rings.Length];
            for (int i = 0; i < rings.Length; i++) edge[i] = V(rings[i].x, rings[i].y + 0.004f);
            Part("EdgeL", t, OpenDrape($"ThumbCoatEdgeL_{k}_{h:0.##}", open, open + 5f, 1, 0.74f, true, edge), gold, Vector3.zero);
            Part("EdgeR", t, OpenDrape($"ThumbCoatEdgeR_{k}_{h:0.##}", 355f - open, 360f - open, 1, 0.74f, true, edge), gold, Vector3.zero);
            Part("Hem", t, OpenDrape($"ThumbCoatHem_{k}_{h:0.##}", open, 360f - open, 18, 0.74f, true, V(hem, edge[0].y), V(hem + 0.03f, Mathf.Lerp(edge[0].y, edge[1].y, 0.03f / (edge[1].x - edge[0].x)))), gold, Vector3.zero);
            // Lapels turned back, crimson edged in gold.
            foreach (float sx in new[] { -1f, 1f })
            {
                Cube("Lapel", t, crimson, new Vector3(0.085f * sx, 1.36f * h, 0.168f), new Vector3(0.06f, 0.17f, 0.014f), new Vector3(0f, -18f * sx, -16f * sx));
                Cube("LapelEdge", t, gold, new Vector3(0.112f * sx, 1.36f * h, 0.172f), new Vector3(0.008f, 0.17f, 0.012f), new Vector3(0f, -18f * sx, -16f * sx));
            }
            // Badge: a gold medallion on the left breast; arrows for rank (one for a Soldato, three for a Capo).
            var badge = new GameObject("Badge").transform;
            badge.SetParent(t, false);
            badge.localPosition = new Vector3(-0.13f, 1.25f * h, 0.19f);
            badge.localRotation = Quaternion.Euler(80f, -20f, 0f);
            Part("Medal", badge, Lathe(10, 1f, false, V(0f, 0.03f), V(0.008f, 0.03f)), gold, Vector3.zero);
            for (int i = 0; i < (capo ? 3 : 1); i++)
                Cube("Arrow", badge, black, new Vector3(0f, 0.009f, -0.012f + i * 0.012f), new Vector3(0.014f, 0.004f, 0.014f), new Vector3(0f, 45f, 0f));
            // Cuffs: gold round the wrists; a Capo's carry two stripes.
            foreach (var arm in new[] { b.armL, b.armR })
            {
                var elbow = arm.Find("Elbow");
                Part("Cuff", elbow, Lathe(8, 1f, false, V(0f, 0.062f), V(0.03f, 0.062f)), crimson, new Vector3(0f, -0.27f * h, 0f));
                Part("CuffTrim", elbow, Lathe(8, 1f, false, V(0f, 0.064f), V(0.008f, 0.064f)), gold, new Vector3(0f, -0.27f * h, 0f));
                if (capo)
                    Part("CuffStripe", elbow, Lathe(8, 1f, false, V(0f, 0.064f), V(0.008f, 0.064f)), gold, new Vector3(0f, -0.245f * h, 0f));
            }
            if (capo) return;

            // The Soldato's fedora: a crimson crown pinched at the front, a gold band, a short brim.
            Part("HatBrim", b.head, Lathe(12, 1f, true, V(0f, 0.25f), V(0.014f, 0.21f), V(0.018f, 0.16f)), crimson, new Vector3(0f, 0.085f, -0.01f), new Vector3(-5f, 0f, 0f));
            Part("HatCrown", b.head, Lathe(12, 0.9f, false, V(0f, 0.168f), V(0.07f, 0.16f), V(0.105f, 0.13f), V(0.12f, 0f)), crimson, new Vector3(0f, 0.095f, -0.01f), new Vector3(-5f, 0f, 0f));
            Part("HatBand", b.head, Lathe(12, 0.9f, false, V(0f, 0.17f), V(0.025f, 0.168f)), gold, new Vector3(0f, 0.097f, -0.01f), new Vector3(-5f, 0f, 0f));
        }

        /// <summary>
        /// The Thumb's rifle with a fixed bayonet, as the Soldato carry it: a red-brown stock, a steel barrel and
        /// bands, the blade at the muzzle. Built along +y from the butt (0) to the bayonet's point (about 1.5 m).
        /// A separate piece, so it can be taken up and put down.
        /// </summary>
        public static Transform Rifle(string name, Transform parent)
        {
            Material wood = PMat("M_ThumbCrimson"), steel = PMat("M_Steel"), gold = PMat("M_GoldTrim"), black = PMat("M_Formal");
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            Cube("Butt", r, wood, new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.24f, 0.11f));
            Cube("Wrist", r, wood, new Vector3(0f, 0.32f, -0.01f), new Vector3(0.04f, 0.18f, 0.06f));
            Cube("Stock", r, wood, new Vector3(0f, 0.68f, 0f), new Vector3(0.045f, 0.56f, 0.055f));
            Cube("Receiver", r, steel, new Vector3(0f, 0.47f, 0.012f), new Vector3(0.035f, 0.14f, 0.05f));
            Part("Barrel", r, Lathe(6, 1f, false, V(0f, 0.012f), V(0.62f, 0.011f)), steel, new Vector3(0f, 0.45f, 0.022f));
            foreach (float y in new[] { 0.6f, 0.86f })
                Part("Band", r, Lathe(6, 1f, false, V(0f, 0.03f), V(0.014f, 0.03f)), gold, new Vector3(0f, y, 0.005f));
            Part("Bayonet", r, Lathe(4, 0.3f, 45f, false, V(0f, 0.016f), V(0.36f, 0.012f), V(0.42f, 0f)), steel, new Vector3(0f, 1.07f, 0.022f));
            Cube("Sling", r, black, new Vector3(0f, 0.55f, -0.045f), new Vector3(0.012f, 0.5f, 0.006f));
            return r;
        }

        /// <summary>The Proxy's gold collar, the waistcoat under the cape and gold toe caps.</summary>
        public static void ProxyCollar(Body b, float h)
        {
            Material gold = PMat("M_GoldTrim");
            var t = b.torso;
            Part("GoldCollar", t, Lathe(16, 1f, true, V(0f, 0.132f), V(0.03f, 0.13f)), gold, new Vector3(0f, 1.478f * h + 0.02f, 0f));
            // The three-piece suit's waistcoat, showing in the cape's open front: charcoal, cut low to a white shirt
            // and black tie, gold buttons down the middle.
            Material vest = PMat("M_Trim"), shirt = PMat("M_Cloak"), black = PMat("M_Formal");
            Part("Waistcoat", t, Lathe(16, 0.8f, false, V(0.9f * h, 0.212f), V(1.05f * h, 0.208f), V(1.25f * h, 0.222f), V(1.36f * h, 0.205f)), vest, Vector3.zero);
            Cube("ShirtFront", t, shirt, new Vector3(0f, 1.405f * h, 0.163f), new Vector3(0.11f, 0.13f, 0.01f));
            Cube("Tie", t, black, new Vector3(0f, 1.395f * h, 0.17f), new Vector3(0.03f, 0.13f, 0.01f));
            foreach (float sx in new[] { -1f, 1f })
                Cube("VestLapel", t, vest, new Vector3(0.045f * sx, 1.39f * h, 0.168f), new Vector3(0.055f, 0.16f, 0.012f), new Vector3(0f, 0f, -16f * sx));
            foreach (float y in new[] { 1.28f, 1.19f, 1.1f, 1.01f })
                Part("VestButton", t, Ball(2, 6, 0.012f), gold, new Vector3(0f, y * h, 0.18f));
            // Gold toe caps, as the Proxies wear them.
            foreach (var hip in new[] { "HipL", "HipR" })
            {
                var knee = t.Find(hip + "/Knee");
                if (!knee) continue;
                float hipY = 0.06f + 0.78f * h;
                Part("ToeCap", knee, Lathe(10, 1f, false, V(0f, 0.05f), V(0.035f, 0.046f), V(0.065f, 0f)), gold,
                    new Vector3(0f, -hipY + 0.36f * h, 0.128f), default, new Vector3(1.2f, 1f, 1.25f));
            }
        }

        public static Transform Longsword(string name, Transform parent)
        {
            Material gold = PMat("M_GoldTrim"), black = PMat("M_Formal"), steel = PMat("M_Steel");
            var s = new GameObject(name).transform;
            s.SetParent(parent, false);
            Part("Blade", s, Lathe(4, 0.24f, 0f, false, V(-0.96f, 0f), V(-0.87f, 0.026f), V(-0.05f, 0.03f), V(0f, 0.03f)), steel, Vector3.zero);
            Part("Ricasso", s, Lathe(8, 0.6f, false, V(-0.05f, 0.02f), V(0f, 0.026f)), gold, Vector3.zero);
            Cube("Guard", s, gold, new Vector3(0f, 0.006f, 0f), new Vector3(0.2f, 0.024f, 0.032f));
            foreach (float x in new[] { -0.105f, 0.105f })
                Part("GuardEnd", s, Ball(4, 8, 0.02f), gold, new Vector3(x, 0.006f, 0f));
            Part("Grip", s, Lathe(8, 1f, false, V(0f, 0.018f), V(0.11f, 0.02f), V(0.22f, 0.018f)), black, new Vector3(0f, 0.018f, 0f));
            foreach (float y in new[] { 0.06f, 0.128f, 0.196f })
                Part("GripBand", s, Lathe(8, 1f, false, V(0f, 0.0215f), V(0.01f, 0.0215f)), gold, new Vector3(0f, y, 0f));
            Part("Pommel", s, Lathe(10, 1f, false, V(0f, 0.022f), V(0.012f, 0.033f), V(0.03f, 0.033f), V(0.042f, 0.02f)), gold, new Vector3(0f, 0.238f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 0.55f));
            return s;
        }

        /// <summary>A long black scabbard with a gold throat, band and pointed chape, hung from the left hip with the
        /// longsword in it. Returns the sheath and the sword inside, so drawing hides that sword and shows one in hand.</summary>
        public static (Transform sheath, Transform sword) SheathedSword(Body b, float h = 1f)
        {
            Material gold = PMat("M_GoldTrim"), black = PMat("M_Formal");
            var sheath = new GameObject("Sheath").transform;
            sheath.SetParent(b.torso, false);
            // On the left hip, the hilt forward and the scabbard sloping back and away from the leg.
            sheath.localPosition = new Vector3(-0.24f, 0.86f * h, 0.09f);
            sheath.localRotation = Quaternion.Euler(64f, 14f, -4f);
            var pelvis = b.torso.Find("Pelvis");                   // a Maya body hangs it from the hips, so it rides them
            if (pelvis) sheath.SetParent(pelvis, true);
            Part("Scabbard", sheath, Lathe(8, 0.45f, false, V(-0.99f, 0.03f), V(-0.5f, 0.034f), V(-0.02f, 0.038f)), black, Vector3.zero);
            Part("Throat", sheath, Lathe(8, 0.5f, false, V(-0.075f, 0.043f), V(-0.01f, 0.043f)), gold, Vector3.zero);
            Part("Band", sheath, Lathe(8, 0.5f, false, V(-0.52f, 0.039f), V(-0.49f, 0.039f)), gold, Vector3.zero);
            Part("Chape", sheath, Lathe(4, 0.55f, 0f, false, V(-1.08f, 0f), V(-0.985f, 0.042f), V(-0.955f, 0.034f)), gold, Vector3.zero);
            Cube("Hanger", sheath, PMat("M_Trim"), new Vector3(0.03f, -0.11f, 0f), new Vector3(0.05f, 0.02f, 0.08f));
            var sword = Longsword("SheathedSword", sheath);
            return (sheath, sword);
        }

        /// <summary>Eyes and mouth as floating images just in front of the head, facing forward.</summary>
        internal static FaceDecal Face(Transform head, float radius, bool withEyes)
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
            if (faceImages.eyes != null && faceImages.eyes.Length == 6 && faceImages.eyes[0]) return faceImages;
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

            // Narrow (stern): lids pressed flat and slanting in, a hard brow above. Worried: open eyes under brows that rise inward.
            var narrow = Paint("eyes_narrow", EW, EH, (x, y) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float cx = eyeX[i], inward = i == 0 ? x - cx : cx - x;
                    float lid = 70f - inward * 0.42f;
                    if (Mathf.Abs(x - cx) < 25f && Mathf.Abs(y - (lid + 16f)) < 3.6f) return ink;
                    if (y < lid && Ellipse(x, y, cx, 60f, 17f, 20f) < 0f) return ink;
                }
                return Color.clear;
            });
            var worried = Paint("eyes_worried", EW, EH, (x, y) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float cx = eyeX[i], inward = i == 0 ? x - cx : cx - x;
                    if (Mathf.Abs(x - cx) < 22f && Mathf.Abs(y - (100f + inward * 0.38f)) < 3.4f) return ink;
                    if (Ellipse(x, y, cx + 4f, 66f, 5.5f, 5.5f) < 0f) return white;
                    if (Ellipse(x, y, cx, 58f, 15f, 23f) < 0f) return ink;
                }
                return Color.clear;
            });

            var neutral = Paint("mouth_neutral", MW, MH, (x, y) => Arc(x, y, 64f, 32f, 16f, 0f) < 3.2f ? ink : Color.clear);
            var smile = Paint("mouth_smile", MW, MH, (x, y) => Arc(x, y, 64f, 38f, 22f, -12f) < 3.4f ? ink : Color.clear);
            var openMouth = Paint("mouth_open", MW, MH, (x, y) => Ellipse(x, y, 64f, 30f, 10f, 14f) < 0f ? ink : Color.clear);
            var sad = Paint("mouth_sad", MW, MH, (x, y) => Arc(x, y, 64f, 26f, 18f, 9f) < 3.2f ? ink : Color.clear);

            faceImages = (new[] { open, wide, closed, happy, narrow, worried }, new[] { neutral, smile, openMouth, sad });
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
            // No mipmaps: the small copies drawn far away blur the thin eye and mouth strokes until they're see-through.
            importer.mipmapEnabled = false;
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
