using System.Linq;

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.editor
{
    public enum IceKind { Cubes, Crushed, None }

    public class DrinkPreset
    {
        public string Name;
        public Vector3 Sigma; public float Scat;
        public bool TwoLayer; public Vector3 SigmaB; public float ScatB; public float GradLo, GradHi;
        public float Wall, Space;
        public IceKind Ice;
        public bool Hot;
        public bool MixIn;
        public bool Foam;
        public bool Art;
        public bool NoBottle;
        public Texture2D Label;
    }

    public static class IceDrinkBuilder
    {

        public const float RL = 0.93f, R = RL + 0.025f, H = 3.0f, BASE = 0.25f, LEVEL = 2.3f;
        public const float WorldScale = 0.04f;

        public const string Root = "Assets/Osaki/DrinkBase/res";
        public const string GenDir = Root + "/Generated";

        public static readonly DrinkPreset Cola = new DrinkPreset { Name = "Cola", Sigma = new Vector3(0.9f, 1.9f, 3.6f), Scat = 0f, Wall = 0.25f, Space = 0.10f, Ice = IceKind.Cubes };
        public static readonly DrinkPreset Highball = new DrinkPreset { Name = "Highball", Sigma = new Vector3(0.10f, 0.17f, 0.50f), Scat = 0.12f, Wall = 0.55f, Space = 0.30f, Ice = IceKind.Cubes };
        public static readonly DrinkPreset Soda = new DrinkPreset { Name = "Soda", Sigma = new Vector3(0.015f, 0.015f, 0.02f), Scat = 0.28f, Wall = 0.85f, Space = 0.55f, Ice = IceKind.Cubes };
        public static readonly DrinkPreset Berry = new DrinkPreset { Name = "BerrySoda", Sigma = new Vector3(0.03f, 0.5f, 0.32f), Scat = 0.14f, TwoLayer = true, SigmaB = new Vector3(0.35f, 4.5f, 2.8f), ScatB = 0.02f, GradLo = 0.32f, GradHi = 0.48f, Wall = 0.7f, Space = 0.5f, Ice = IceKind.Crushed };
        public static readonly DrinkPreset[] Builtin = { Cola, Highball, Soda, Berry };
        public const string RecipeDir = Root + "/Recipes";

        public static DrinkPreset[] All
        {
            get
            {
                var list = new List<IceDrinkRecipe>();
                foreach (var g in AssetDatabase.FindAssets("t:IceDrinkRecipe", new[] { RecipeDir }))
                {
                    var r = AssetDatabase.LoadAssetAtPath<IceDrinkRecipe>(AssetDatabase.GUIDToAssetPath(g));
                    if (r) list.Add(r);
                }
                if (list.Count == 0) return Builtin;
                list.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.name, b.name));
                return list.ConvertAll(r => r.ToPreset()).ToArray();
            }
        }

        [MenuItem("Tools/DrinkBase/Make Recipes From Presets")]
        public static void MakeRecipes()
        {
            Directory.CreateDirectory(RecipeDir);
            for (int i = 0; i < Builtin.Length; i++)
            {
                string path = $"{RecipeDir}/{Builtin[i].Name}.asset";
                if (AssetDatabase.LoadAssetAtPath<IceDrinkRecipe>(path)) continue;
                var r = ScriptableObject.CreateInstance<IceDrinkRecipe>();
                r.FromPreset(Builtin[i]);
                r.order = i * 10;
                AssetDatabase.CreateAsset(r, path);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/DrinkBase/Cola")] static void MCola() => Select(Create(Cola, false));
        [MenuItem("Tools/DrinkBase/Highball")] static void MHighball() => Select(Create(Highball, false));
        [MenuItem("Tools/DrinkBase/Soda")] static void MSoda() => Select(Create(Soda, false));
        [MenuItem("Tools/DrinkBase/BerrySoda")] static void MBerry() => Select(Create(Berry, false));

        static void Select(GameObject go) { Selection.activeGameObject = go; Undo.RegisterCreatedObjectUndo(go, "IceDrink"); }

        public static GameObject Create(DrinkPreset p, bool transmit)
        {
            Directory.CreateDirectory(GenDir);
            var mesh = GetMesh(p.Ice);
            var mat = GetMaterial(p, transmit);
            var go = new GameObject("IceDrink_" + p.Name);
            go.transform.localScale = Vector3.one * WorldScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go;
        }

        public static Material GetMaterial(DrinkPreset p, bool transmit)
        {

            string path = $"{GenDir}/IceDrink_{p.Name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Osaki/VPM/DrinkBase/Drink");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            mat.SetFloat("_Level", LEVEL);
            mat.SetVector("_Sigma", p.Sigma);
            mat.SetFloat("_Scat", p.Scat);
            mat.SetFloat("_TwoLayer", p.TwoLayer ? 1 : 0);
            mat.SetVector("_SigmaB", p.TwoLayer ? p.SigmaB : p.Sigma);
            mat.SetFloat("_ScatB", p.TwoLayer ? p.ScatB : p.Scat);
            mat.SetFloat("_GradLo", p.GradLo);
            mat.SetFloat("_GradHi", p.GradHi);
            mat.SetFloat("_WallBubbles", p.Wall * 0.6f);
            mat.SetFloat("_SpaceBubbles", p.Space);
            mat.SetFloat("_IceBubbles", 1);
            mat.SetFloat("_IceLook", 2);

            mat.SetFloat("_IceCubes", p.Ice == IceKind.Cubes ? 1 : 0);
            mat.SetFloat("_IceCrushed", p.Ice == IceKind.Crushed ? 1 : 0);
            mat.SetFloat("_IceStack", 1);

            mat.SetTexture("_IceFaceTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Texture/IceFace.png")); mat.SetTexture("_ArtTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Texture/DRNK_SurfaceAtlas.png"));
            mat.SetFloat("_Radius", RL);
            mat.SetFloat("_Bottom", BASE);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        public static Mesh GetIceSet(string name, IceKind ice, List<(Vector3 c, Quaternion q, Vector3 size)> pieces)
        {
            Directory.CreateDirectory(GenDir);
            string path = $"{GenDir}/IceSet_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            new MeshMaker().BuildSet(mesh, ice, pieces);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        public static Mesh GetIceFill(string name, List<Vector2> prof, float bottom, float top, Glass glass)
        {
            Directory.CreateDirectory(GenDir);
            string path = $"{GenDir}/IceSet_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            new MeshMaker().BuildFill(mesh, prof, bottom, top, glass);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        public class Glass { public Vector3[] v, n; public int[] tri; }

        public static Mesh GetBottleLiquid(string name, Vector3[] v, int[] tri, int bubbles, Glass glass, float iceK = 0f, System.Func<float, float> iceR = null, float iceLevel = 0f)
        {
            Directory.CreateDirectory(GenDir);
            string path = $"{GenDir}/Bottle_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            new MeshMaker().BuildBottle(mesh, v, tri, bubbles, glass, iceK, iceR, iceLevel);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        /// <summary>今ある器・瓶のメッシュの壁の泡・氷の泡を、手本のグラスと同じ密度で作り直す(商品が自分の器から作ったメッシュにも使える)</summary>
        public static void RefreshBubbles(Mesh mesh)
        {
            new MeshMaker().Refresh(mesh);
            EditorUtility.SetDirty(mesh);
        }

        public static Material GetBottleMaterial(DrinkPreset p, float radius, float level, float[] prof, float profTop, string key = null)
        {
            string path = $"{GenDir}/Bottle_{key ?? p.Name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            var sh = Shader.Find("Osaki/VPM/DrinkBase/Drink");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.CopyPropertiesFromMaterial(GetMaterial(p, false));
            mat.shader = sh;
            mat.SetFloat("_Radius", radius);
            mat.SetFloat("_Bottom", 0);
            mat.SetFloat("_Level", level);

            mat.SetVector("_ProfA", new Vector4(prof[0], prof[1], prof[2], prof[3]));
            mat.SetVector("_ProfB", new Vector4(prof[4], prof[5], prof[6], prof[7]));
            mat.SetVector("_ProfC", new Vector4(prof[8], prof[9], prof[10], prof[11]));
            mat.SetVector("_ProfD", new Vector4(prof[12], prof[13], prof[14], prof[15]));
            mat.SetFloat("_ProfTop", profTop);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        public static Material GetIceHeapMaterial()
        {
            string path = $"{GenDir}/IceHeap.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Osaki/VPM/DrinkBase/Drink");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            mat.SetFloat("_Level", 100);
            mat.SetFloat("_Empty", 1);
            mat.SetFloat("_IceMelt", 0);
            mat.SetVector("_Sigma", Soda.Sigma);
            mat.SetFloat("_Scat", Soda.Scat);
            mat.SetVector("_SigmaB", Soda.Sigma);
            mat.SetFloat("_ScatB", Soda.Scat);
            mat.SetFloat("_WallBubbles", 0);
            mat.SetFloat("_SpaceBubbles", 0);
            mat.SetFloat("_IceBubbles", 0);
            mat.SetFloat("_IceLook", 2);
            mat.SetTexture("_IceFaceTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Texture/IceFace.png")); mat.SetTexture("_ArtTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Texture/DRNK_SurfaceAtlas.png"));
            mat.SetFloat("_Radius", 1000);
            mat.SetFloat("_Bottom", -1000);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        public static Mesh GetMesh(IceKind ice)
        {
            string path = $"{GenDir}/IceDrink_{ice}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            new MeshMaker().Build(mesh, ice);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }
    }

    class MeshMaker
    {
        const int LIQUID = 0, ICE = 1, BUBBLE = 2, GLASS = 3;
        readonly List<Vector3> pos = new List<Vector3>(), nrm = new List<Vector3>();
        readonly List<Vector4> uv0 = new List<Vector4>(), uv1 = new List<Vector4>(), uv2 = new List<Vector4>(), uv3 = new List<Vector4>();
        readonly List<int> tri = new List<int>();

        long seed = 12345;
        float Rnd() { seed = seed * 16807 % 2147483647; return (seed - 1) / 2147483646f; }

        int V(Vector3 p, Vector3 n, Vector4 a0, Vector4 a1, Vector4 a2 = default, Vector4 a3 = default)
        {
            pos.Add(p); nrm.Add(n); uv0.Add(a0); uv1.Add(a1); uv2.Add(a2); uv3.Add(a3);
            return pos.Count - 1;
        }

        void Tri(int a, int b, int c, Vector3 outward)
        {
            var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
            if (Vector3.Dot(n, outward) >= 0) { tri.Add(a); tri.Add(b); tri.Add(c); }
            else { tri.Add(a); tri.Add(c); tri.Add(b); }
        }

        public void Build(Mesh mesh, IceKind ice)
        {
            float RL = IceDrinkBuilder.RL, R = IceDrinkBuilder.R, H = IceDrinkBuilder.H, BASE = IceDrinkBuilder.BASE;

            Prism(16, RL / Mathf.Cos(Mathf.PI / 16), BASE, H, new Vector4(LIQUID, 0, 0, 0), true, true);

            Prism(48, R, 0, H, new Vector4(GLASS, 0, 0, 0), false, false);
            Torus(R - 0.015f, 0.022f, H, 48, 10, new Vector4(GLASS, 2, 0, 0));

            Disc(48, R, 0, Vector3.down, new Vector4(GLASS, 1, 0, 0));
            Disc(48, RL, BASE, Vector3.up, new Vector4(GLASS, 1, 0, 0));

            if (ice != IceKind.None) { FillIce(y => RL, BASE, IceDrinkBuilder.LEVEL); RankIce(); }

            WallBubbles(3000);
            SpaceBubbles(1200);

            IceBubbles();

            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetUVs(2, uv2); mesh.SetUVs(3, uv3);
            mesh.SetTriangles(tri, 0);

            mesh.bounds = new Bounds(new Vector3(0, H / 2 + 0.05f, 0), new Vector3(R * 2 + 0.2f, H + 0.1f, R * 2 + 0.2f));
        }

        public void BuildSet(Mesh mesh, IceKind ice, List<(Vector3 c, Quaternion q, Vector3 size)> pieces)
        {
            int n = 0;
            var lo = Vector3.one * 1e9f; var hi = -lo;
            foreach (var pc in pieces)
            {
                if (ice != IceKind.Crushed) { Box(pc.c, pc.q, pc.size, -0.05f, n++ * 1.7f, 0); }
                else
                {

                    var h = pc.size * 0.5f;
                    var placed = new List<(Vector3 c, float r)>();
                    int want = Mathf.Clamp(Mathf.RoundToInt(pc.size.x * pc.size.y * pc.size.z / 0.045f), 1, 40);
                    for (int t = 0; t < want * 300 && placed.Count < want; t++)
                    {
                        float sz = Mathf.Min(0.25f + Rnd() * 0.15f, Mathf.Min(pc.size.x, Mathf.Min(pc.size.y, pc.size.z)));
                        float br = sz * 0.6f;
                        var lp = new Vector3((Rnd() * 2 - 1) * Mathf.Max(h.x - br, 0), (Rnd() * 2 - 1) * Mathf.Max(h.y - br, 0), (Rnd() * 2 - 1) * Mathf.Max(h.z - br, 0));
                        bool hit = false;
                        foreach (var p in placed) if ((p.c - lp).sqrMagnitude < (p.r + br) * (p.r + br)) { hit = true; break; }
                        if (hit) continue;
                        placed.Add((lp, br));
                        Box(pc.c + pc.q * lp, pc.q * Quaternion.Euler(Rnd() * 360, Rnd() * 360, Rnd() * 360), Vector3.one * sz, -0.05f, n++ * 0.31f, 1);
                    }
                }
                lo = Vector3.Min(lo, pc.c); hi = Vector3.Max(hi, pc.c);
            }
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetUVs(2, uv2); mesh.SetUVs(3, uv3);
            mesh.SetTriangles(tri, 0);
            mesh.bounds = new Bounds((lo + hi) * 0.5f, hi - lo + Vector3.one * 2);
        }

        void AddGlass(IceDrinkBuilder.Glass g)
        {
            if (g == null) return;
            int b0 = pos.Count;
            for (int i = 0; i < g.v.Length; i++) V(g.v[i], g.n[i], Vector4.zero, new Vector4(GLASS, 0, 0, 0));
            foreach (var t in g.tri) tri.Add(b0 + t);
        }

        public void BuildBottle(Mesh mesh, Vector3[] v, int[] tri, int bubbles, IceDrinkBuilder.Glass glass, float iceK = 0f, System.Func<float, float> iceR = null, float iceLevel = 0f)
        {

            var acc = new Vector3[v.Length];
            for (int k = 0; k + 2 < tri.Length; k += 3)
            {
                var fn = Vector3.Cross(v[tri[k + 1]] - v[tri[k]], v[tri[k + 2]] - v[tri[k]]);
                acc[tri[k]] += fn; acc[tri[k + 1]] += fn; acc[tri[k + 2]] += fn;
            }
            for (int i = 0; i < v.Length; i++) V(v[i], acc[i].sqrMagnitude > 1e-20f ? acc[i].normalized : Vector3.up, Vector4.zero, new Vector4(LIQUID, 0, 0, 0));
            foreach (var t in tri) this.tri.Add(t);
            if (iceK > 0f && iceR != null) { FillIce(iceR, 0f, iceLevel); RankIce(); }
            else if (iceK > 0f)
            {

                int i0 = pos.Count;
                Cubes(); Crushed(); RankIce();
                var B = new Vector3(0, IceDrinkBuilder.BASE, 0);
                for (int i = i0; i < pos.Count; i++)
                {
                    pos[i] = (pos[i] - B) * iceK;
                    var a1 = uv1[i]; uv1[i] = new Vector4(a1.x, a1.y * iceK, a1.z * iceK, a1.w * iceK);
                    var a2 = uv2[i]; var c = (new Vector3(a2.x, a2.y, a2.z) - B) * iceK; uv2[i] = new Vector4(c.x, c.y, c.z, a2.w * iceK);
                }
                for (int bi = 0; bi < boxes.Count; bi++)
                {
                    var bx = boxes[bi];
                    boxes[bi] = ((bx.c - B) * iceK, bx.q, bx.h * iceK, bx.d0 * iceK, bx.crushed, bx.v0, bx.v1);
                }
            }
            SpaceBubbles(bubbles);
            if (bubbles > 0) WallBubblesOnMesh(v, tri);
            IceBubbles();
            AddGlass(glass);
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetUVs(2, uv2); mesh.SetUVs(3, uv3);
            mesh.SetTriangles(this.tri, 0);
            mesh.RecalculateBounds();
            var b = mesh.bounds; float minY = b.min.y; b.Expand(0.5f); b.min = new Vector3(b.min.x, minY, b.min.z); mesh.bounds = b;
        }

        public void BuildFill(Mesh mesh, List<Vector2> prof, float bottom, float top, IceDrinkBuilder.Glass glass)
        {
            float R(float y)
            {
                if (y <= prof[0].x) return prof[0].y;
                for (int i = 1; i < prof.Count; i++)
                    if (y <= prof[i].x) return Mathf.Lerp(prof[i - 1].y, prof[i].y, (y - prof[i - 1].x) / Mathf.Max(prof[i].x - prof[i - 1].x, 1e-4f));
                return prof[prof.Count - 1].y;
            }

            const float step = 0.3f;
            int n = 0;
            for (float y = bottom + 0.15f; y < top; y += step * 0.85f)
            {
                float rr = R(y);
                for (float x = -rr; x <= rr; x += step)
                    for (float z = -rr; z <= rr; z += step)
                    {
                        float sz = 0.25f + Rnd() * 0.15f;
                        var c = new Vector3(x + (Rnd() - 0.5f) * step * 0.6f, y + (Rnd() - 0.5f) * step * 0.4f, z + (Rnd() - 0.5f) * step * 0.6f);
                        float d = new Vector2(c.x, c.z).magnitude;
                        if (d + sz * 0.45f > R(c.y)) continue;
                        float t = d / Mathf.Max(R(c.y), 1e-3f);
                        if (c.y > top - 0.25f * t * t) continue;
                        if (c.y < bottom + sz * 0.45f) c.y = bottom + sz * 0.45f;
                        Box(c, Quaternion.Euler(Rnd() * 360, Rnd() * 360, Rnd() * 360), Vector3.one * sz, -0.05f, n++ * 0.31f, 1);
                    }
            }
            AddGlass(glass);
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetUVs(2, uv2); mesh.SetUVs(3, uv3);
            mesh.SetTriangles(tri, 0);
            float rm = 0; foreach (var q in prof) rm = Mathf.Max(rm, q.y);
            mesh.bounds = new Bounds(new Vector3(0, (bottom + top) / 2, 0), new Vector3(rm * 2 + 1, top - bottom + 1, rm * 2 + 1));
        }

        void Prism(int n, float r, float y0, float y1, Vector4 part, bool capTop, bool capBottom)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                int b0 = V(d0 * r + Vector3.up * y0, d0, Vector4.zero, part);
                int b1 = V(d1 * r + Vector3.up * y0, d1, Vector4.zero, part);
                int t1 = V(d1 * r + Vector3.up * y1, d1, Vector4.zero, part);
                int t0 = V(d0 * r + Vector3.up * y1, d0, Vector4.zero, part);
                var mid = (d0 + d1).normalized;
                Tri(b0, t0, t1, mid); Tri(b0, t1, b1, mid);
                if (capTop)
                {
                    int c = V(Vector3.up * y1, Vector3.up, Vector4.zero, part);
                    int p0 = V(d0 * r + Vector3.up * y1, Vector3.up, Vector4.zero, part), p1 = V(d1 * r + Vector3.up * y1, Vector3.up, Vector4.zero, part);
                    Tri(c, p0, p1, Vector3.up);
                }
                if (capBottom)
                {
                    int c = V(Vector3.up * y0, Vector3.down, Vector4.zero, part);
                    int p0 = V(d0 * r + Vector3.up * y0, Vector3.down, Vector4.zero, part), p1 = V(d1 * r + Vector3.up * y0, Vector3.down, Vector4.zero, part);
                    Tri(c, p0, p1, Vector3.down);
                }
            }
        }

        void Disc(int n, float r, float y, Vector3 normal, Vector4 part)
        {
            int c = V(Vector3.up * y, normal, Vector4.zero, part);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                int p0 = V(new Vector3(Mathf.Cos(a0) * r, y, Mathf.Sin(a0) * r), normal, Vector4.zero, part);
                int p1 = V(new Vector3(Mathf.Cos(a1) * r, y, Mathf.Sin(a1) * r), normal, Vector4.zero, part);
                Tri(c, p0, p1, normal);
            }
        }

        void Torus(float r, float tube, float y, int n, int m, Vector4 part)
        {
            int start = pos.Count;
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                {
                    float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI * 2 / m;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var nn = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    V(d * r + Vector3.up * y + nn * tube, nn, Vector4.zero, part);
                }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    int a = start + i * (m + 1) + j, b = a + m + 1;
                    var o = nrm[a] + nrm[b + 1];
                    Tri(a, b, b + 1, o); Tri(a, b + 1, a + 1, o);
                }
        }

        void Box(Vector3 c, Quaternion q, Vector3 size, float d0, float seedBase, float crushed = 0)
        {
            int v0 = pos.Count;
            BevelBox(c, q, size, d0, seedBase, crushed);
            boxes.Add((c, q, size * 0.5f, d0, crushed, v0, pos.Count));
            boxRank.Add(0);
        }

        readonly List<(Vector3 c, Quaternion q, Vector3 h, float d0, float crushed, int v0, int v1)> boxes = new List<(Vector3, Quaternion, Vector3, float, float, int, int)>();
        readonly List<float> boxRank = new List<float>();

        void RankIce()
        {
            for (int kind = 0; kind < 2; kind++)
            {
                var ids = new List<int>();
                for (int i = 0; i < boxes.Count; i++) if ((boxes[i].crushed > 0.5f ? 1 : 0) == kind) ids.Add(i);
                ids.Sort((a, b) => boxes[a].c.y.CompareTo(boxes[b].c.y));
                for (int r = 0; r < ids.Count; r++)
                {
                    float rank = (r + 0.5f) / ids.Count;
                    var b = boxes[ids[r]];
                    boxRank[ids[r]] = rank;
                    for (int v = b.v0; v < b.v1; v++) { var a = uv0[v]; a.y = rank; uv0[v] = a; }
                }
            }
        }

        // 氷の泡は手本のグラス(Build)も器・瓶(BuildBottle・RefreshBubbles)もここ1つ。別の数え方を作らない
        void IceBubbles()
        {
            float perArea = 160f * 7f / Mathf.Max(7, boxes.Count(b => b.crushed < 0.5f));
            for (int bi = 0; bi < boxes.Count; bi++)
            {
                var b = boxes[bi];
                var h = b.h;
                float area = 8 * (h.x * h.y + h.y * h.z + h.z * h.x);
                int n = Mathf.Max(1, Mathf.RoundToInt(area * perArea));
                for (int i = 0; i < n; i++)
                {
                    int ax = Mathf.Min(2, (int)(Rnd() * 3));
                    float sg = Rnd() < 0.5f ? -1 : 1;
                    int u = (ax + 1) % 3, v = (ax + 2) % 3;
                    Vector3 lp = Vector3.zero;
                    lp[ax] = sg * (h[ax] + 0.006f);
                    lp[u] = (Rnd() * 2 - 1) * h[u] * 0.8f;
                    lp[v] = (Rnd() * 2 - 1) * h[v] * 0.8f;

                    Bubble(b.c + b.q * lp, 2 + b.crushed + boxRank[bi] * 0.49f, 0.016f + Mathf.Pow(Rnd(), 2.5f) * 0.05f, b.c, b.d0);
                }
            }
        }

        void BevelBox(Vector3 c, Quaternion q, Vector3 size, float d0, float seedBase, float crushed)
        {
            var h = size * 0.5f;
            float b = Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.24f;
            var a1 = new Vector4(ICE, h.x, h.y, h.z);
            var a2 = new Vector4(c.x, c.y, c.z, d0);
            var a3 = new Vector4(q.x, q.y, q.z, q.w);

            var vid = new int[8, 3];
            for (int ci = 0; ci < 8; ci++)
            {
                var s = new Vector3((ci & 1) != 0 ? 1 : -1, (ci & 2) != 0 ? 1 : -1, (ci & 4) != 0 ? 1 : -1);
                for (int ax = 0; ax < 3; ax++)
                {
                    Vector3 lp = Vector3.zero;
                    for (int k = 0; k < 3; k++) lp[k] = k == ax ? s[k] * h[k] : s[k] * (h[k] - b);
                    vid[ci, ax] = V(c + q * lp, q * lp.normalized, new Vector4(0.5f, 0.5f, seedBase + ax * 0.137f, crushed), a1, a2, a3);
                }
            }
            System.Func<int, Vector3> ctr = ci => c + q * new Vector3((ci & 1) != 0 ? 1 : -1, (ci & 2) != 0 ? 1 : -1, (ci & 4) != 0 ? 1 : -1);

            for (int ax = 0; ax < 3; ax++)
                for (int sg = 0; sg < 2; sg++)
                {
                    int u = (ax + 1) % 3, v = (ax + 2) % 3;
                    int[] cs = new int[4];
                    int[,] uv = { { 0, 0 }, { 1, 0 }, { 1, 1 }, { 0, 1 } };
                    for (int k = 0; k < 4; k++) cs[k] = (sg << ax) | (uv[k, 0] << u) | (uv[k, 1] << v);
                    Vector3 o = Vector3.zero; o[ax] = sg == 1 ? 1 : -1; o = q * o;
                    Tri(vid[cs[0], ax], vid[cs[1], ax], vid[cs[2], ax], o); Tri(vid[cs[0], ax], vid[cs[2], ax], vid[cs[3], ax], o);
                }

            for (int t = 0; t < 3; t++)
            {
                int pa = (t + 1) % 3, pb = (t + 2) % 3;
                for (int sa = 0; sa < 2; sa++)
                    for (int sb = 0; sb < 2; sb++)
                    {
                        int c0 = (sa << pa) | (sb << pb), c1 = c0 | (1 << t);
                        Vector3 o = Vector3.zero; o[pa] = sa == 1 ? 1 : -1; o[pb] = sb == 1 ? 1 : -1; o = q * o;
                        Tri(vid[c0, pa], vid[c1, pa], vid[c1, pb], o); Tri(vid[c0, pa], vid[c1, pb], vid[c0, pb], o);
                    }
            }

            for (int ci = 0; ci < 8; ci++) Tri(vid[ci, 0], vid[ci, 1], vid[ci, 2], ctr(ci) - c);
        }

        void BoxSharp(Vector3 c, Quaternion q, Vector3 size, float d0, float seedBase, float crushed = 0)
        {
            var h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                int ax = f / 2; float sg = f % 2 == 0 ? 1 : -1;
                Vector3 n = Vector3.zero; n[ax] = sg;
                int u = (ax + 1) % 3, v = (ax + 2) % 3;
                var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
                var idx = new int[4];
                var nw = q * n;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 lp = Vector3.zero;
                    lp[ax] = sg * h[ax]; lp[u] = corners[k].x * h[u]; lp[v] = corners[k].y * h[v];
                    idx[k] = V(c + q * lp, nw, new Vector4(corners[k].x * 0.5f + 0.5f, corners[k].y * 0.5f + 0.5f, seedBase + f * 0.137f, crushed),
                        new Vector4(ICE, h.x, h.y, h.z), new Vector4(c.x, c.y, c.z, d0), new Vector4(q.x, q.y, q.z, q.w));
                }
                Tri(idx[0], idx[1], idx[2], nw); Tri(idx[0], idx[2], idx[3], nw);
            }
        }

        static float D0(float y) => Mathf.Max(Mathf.Min(0.3f, IceDrinkBuilder.LEVEL - y), -0.05f);

        void FillIce(System.Func<float, float> R, float bottom, float level)
        {
            float rSum = 0; int n = 0;
            for (float y = bottom + 0.1f; y <= level; y += 0.05f) { rSum += R(y); n++; }
            float rAvg = rSum / Mathf.Max(n, 1);

            float s = Mathf.Min(0.50f, Mathf.Max(rAvg * 0.55f, (rAvg - 0.02f) / 0.66f));
            Pack(R, bottom, level, s, 0.06f, 0, 900, 120);
            Pack(R, bottom, level, s * 0.42f, 0.35f, 1, 3000, 260);
        }

        void Pack(System.Func<float, float> R, float bottom, float level, float s, float vary, float crushed, int tries, int max)
        {
            var placed = new List<(Vector3 c, float r)>();
            for (int t = 0; t < tries && placed.Count < max; t++)
            {
                float sz = s * (1f - vary + Rnd() * vary * 2f);
                float half = sz * 0.5f, reach = sz * (crushed > 0.5f ? 0.86f : 0.66f);

                int cols = crushed > 0.5f ? 1 : 24;
                bool ok = false; Vector3 best = Vector3.zero;
                for (int col = 0; col < cols; col++)
                {
                    float a = Rnd() * Mathf.PI * 2, rr = Mathf.Sqrt(Rnd());
                    for (float yy = bottom + half + 0.01f; yy <= level - sz * 0.1f; yy += sz * 0.12f)
                    {
                        if (ok && yy >= best.y) break;
                        float rw0 = Mathf.Min(R(yy - half), Mathf.Min(R(yy), R(yy + half))) - reach - 0.015f;
                        if (rw0 < 0) continue;
                        var c0 = new Vector3(Mathf.Cos(a) * rr * rw0, yy, Mathf.Sin(a) * rr * rw0);
                        bool hit0 = false;
                        foreach (var p in placed) if ((p.c - c0).sqrMagnitude < (p.r + half * 0.95f) * (p.r + half * 0.95f)) { hit0 = true; break; }
                        if (hit0) continue;
                        ok = true; best = c0;
                        break;
                    }
                }
                for (float y = best.y; ok; )
                {
                    var c = best;
                    placed.Add((c, half * 0.95f));
                    var q = crushed > 0.5f ? Quaternion.Euler(Rnd() * 360, Rnd() * 360, Rnd() * 360)
                                           : Quaternion.Euler((Rnd() - 0.5f) * 50f, Rnd() * 360f, (Rnd() - 0.5f) * 50f);
                    var size = crushed > 0.5f ? Vector3.one * sz : new Vector3(sz, sz * (0.92f + Rnd() * 0.1f), sz * (0.95f + Rnd() * 0.08f));
                    Box(c, q, size, Mathf.Clamp(level - y, -0.05f, 0.3f), placed.Count * (crushed > 0.5f ? 0.31f : 1.7f), crushed);
                    break;
                }
                if (!ok) continue;
            }
        }

        void Cubes()
        {

            float[,] ICE = {
                { 0.30f, -0.22f, 0.40f, 0.3f, 0.5f, 0.1f, 0.58f, 0.50f, 0.55f },
                { -0.38f, -0.30f, 0.25f, 0.6f, 0.2f, 0.4f, 0.52f, 0.55f, 0.50f },
                { 0.05f, -0.20f, -0.42f, 0.1f, 0.9f, 0.3f, 0.60f, 0.50f, 0.55f },
                { 0.40f, -0.85f, -0.20f, 0.8f, 0.3f, 0.6f, 0.50f, 0.52f, 0.50f },
                { -0.30f, -0.95f, -0.25f, 0.2f, 0.7f, 0.9f, 0.55f, 0.50f, 0.52f },
                { 0.00f, -1.00f, 0.40f, 0.5f, 0.1f, 0.2f, 0.52f, 0.50f, 0.55f },
                { 0.10f, -1.60f, -0.05f, 0.3f, 0.4f, 0.7f, 0.55f, 0.50f, 0.50f },
            };
            for (int i = 0; i < ICE.GetLength(0); i++)
            {
                float y = Mathf.Max(IceDrinkBuilder.BASE + 0.32f, IceDrinkBuilder.LEVEL + ICE[i, 1]);
                var c = new Vector3(ICE[i, 0], y, ICE[i, 2]);
                var q = Quaternion.Euler(ICE[i, 3] * Mathf.Rad2Deg, ICE[i, 4] * Mathf.Rad2Deg, ICE[i, 5] * Mathf.Rad2Deg);
                Box(c, q, new Vector3(ICE[i, 6], ICE[i, 7], ICE[i, 8]), D0(y), i * 1.7f);
            }
        }

        void Crushed()
        {
            float RL = IceDrinkBuilder.RL, BASE = IceDrinkBuilder.BASE, LEVEL = IceDrinkBuilder.LEVEL;
            for (int i = 0; i < 300; i++)
            {
                float sz = 0.05f + Mathf.Pow(Rnd(), 2.4f) * 0.46f;
                float w = sz * (0.6f + Rnd() * 0.8f), h = sz * (0.5f + Rnd() * 0.8f), d = sz * (0.6f + Rnd() * 0.8f);
                w = h = d = sz;
                float a = Rnd() * Mathf.PI * 2, r = Mathf.Pow(Rnd(), 0.35f), f = Mathf.Pow(Rnd(), 0.7f);
                float rx = Rnd() * 3, ry = Rnd() * 3, rz = Rnd() * 3;
                float rr = r * (RL - 0.03f);
                float br0 = 0.5f * Mathf.Sqrt(w * w + h * h + d * d);
                float k = Mathf.Min(1, (RL - 0.01f - rr) / (0.8f * br0));
                if (k < 0.25f) continue;
                w *= k; h *= k; d *= k;
                float br = br0 * k;
                float lo = BASE + br + 0.01f, hi = LEVEL - br - 0.01f;
                if (hi <= lo) continue;
                var c = new Vector3(Mathf.Cos(a) * rr, lo + f * (hi - lo), Mathf.Sin(a) * rr);
                Box(c, Quaternion.Euler(rx * Mathf.Rad2Deg, ry * Mathf.Rad2Deg, rz * Mathf.Rad2Deg), new Vector3(w, h, d), D0(c.y), i * 0.31f, 1);
            }
        }

        void Bubble(Vector3 c, float kind, float sizeOverride = -1, Vector3 iceC = default, float iceD0 = 0)
        {
            float rank = Rnd(), size = 0.012f + Mathf.Pow(Rnd(), 3) * 0.04f, rot = Rnd() * Mathf.PI, asp = 0.85f + Rnd() * 0.3f, sd = Rnd() * 100;
            if (sizeOverride > 0) size = sizeOverride;
            var a1 = new Vector4(BUBBLE, rank, size, sd);
            var a2 = new Vector4(c.x, c.y, c.z, iceD0);
            var a3 = new Vector4(kind, iceC.x, iceC.y, iceC.z);
            int i0 = V(c, Vector3.up, new Vector4(-1, -1, rot, asp), a1, a2, a3);
            int i1 = V(c, Vector3.up, new Vector4(1, -1, rot, asp), a1, a2, a3);
            int i2 = V(c, Vector3.up, new Vector4(1, 1, rot, asp), a1, a2, a3);
            int i3 = V(c, Vector3.up, new Vector4(-1, 1, rot, asp), a1, a2, a3);
            tri.Add(i0); tri.Add(i2); tri.Add(i1); tri.Add(i0); tri.Add(i3); tri.Add(i2);
        }

        void WallBubbles(int n)
        {
            float RL = IceDrinkBuilder.RL, BASE = IceDrinkBuilder.BASE;
            for (int i = 0; i < n; i++)
            {
                float a = Rnd() * Mathf.PI * 2, y = BASE + 0.01f + Rnd() * (2.98f - BASE - 0.02f);
                Bubble(new Vector3(Mathf.Cos(a) * (RL - 0.01f), y, Mathf.Sin(a) * (RL - 0.01f)), 0);
            }
        }

        void SpaceBubbles(int n)
        {
            float RL = IceDrinkBuilder.RL;
            for (int i = 0; i < n; i++)
            {
                float a = Rnd() * Mathf.PI * 2, r = Mathf.Sqrt(Rnd()) * (RL - 0.05f);
                Bubble(new Vector3(Mathf.Cos(a) * r, Rnd(), Mathf.Sin(a) * r), 1);
            }
        }

        void WallBubblesOnMesh(Vector3[] v, int[] tri)
        {
            var tris = new List<(int a, int b, int c, float cum)>();
            float total = 0f, minY = 1e9f;
            for (int i = 0; i < v.Length; i++) if (v[i].y < minY) minY = v[i].y;
            for (int k = 0; k + 2 < tri.Length; k += 3)
            {
                int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                var cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                float area = cross.magnitude * 0.5f;
                if (area < 1e-6f) continue;
                var n = cross / (area * 2f);
                if (Mathf.Abs(n.y) > 0.98f) continue;
                total += area;
                tris.Add((a, b, c, total));
            }
            if (tris.Count == 0 || total < 1e-5f) return;
            // 面積あたりの数は手本のグラス(半径 RL の筒に WallBubbles(3000))と同じ
            float perArea = 3000f / (Mathf.PI * 2f * IceDrinkBuilder.RL * (2.98f - IceDrinkBuilder.BASE));
            int count = Mathf.Clamp(Mathf.RoundToInt(total * perArea), 300, 6000);
            for (int i = 0; i < count; i++)
            {
                float target = Rnd() * total;
                int lo = 0, hi = tris.Count - 1;
                while (lo < hi) { int mid = (lo + hi) >> 1; if (tris[mid].cum < target) lo = mid + 1; else hi = mid; }
                var t = tris[lo];
                float r1 = Rnd(), r2 = Rnd();
                if (r1 + r2 > 1f) { r1 = 1f - r1; r2 = 1f - r2; }
                var p = v[t.a] + (v[t.b] - v[t.a]) * r1 + (v[t.c] - v[t.a]) * r2;
                if (p.y < minY + 0.04f) p.y = minY + 0.04f;
                var rad = new Vector3(p.x, 0f, p.z);
                float rm = rad.magnitude;
                if (rm > 0.02f) p -= rad * (0.01f / rm);
                Bubble(p, 0);
            }
        }

        // 今あるメッシュの液・氷・ガラスはそのままに、壁の泡と氷の泡だけ作り直す(外形も変えない)
        public void Refresh(Mesh mesh)
        {
            var p = mesh.vertices; var nn = mesh.normals; var t0 = mesh.triangles;
            var a0 = new List<Vector4>(); var a1 = new List<Vector4>(); var a2 = new List<Vector4>(); var a3 = new List<Vector4>();
            mesh.GetUVs(0, a0); mesh.GetUVs(1, a1); mesh.GetUVs(2, a2); mesh.GetUVs(3, a3);
            var map = new int[p.Length];
            var liqV = new List<Vector3>(); var liqMap = new int[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                int part = Mathf.RoundToInt(a1[i].x);
                map[i] = -1; liqMap[i] = -1;
                if (part == BUBBLE && (a3[i].x < 0.5f || a3[i].x > 1.5f)) continue;
                map[i] = V(p[i], nn[i], a0[i], a1[i], a2[i], a3[i]);
                if (part == LIQUID) { liqMap[i] = liqV.Count; liqV.Add(p[i]); }
                if (part != ICE) continue;
                if (boxes.Count > 0 && i > 0 && Mathf.RoundToInt(a1[i - 1].x) == ICE && a2[i - 1] == a2[i] && a3[i - 1] == a3[i])
                {
                    var b = boxes[boxes.Count - 1]; b.v1 = pos.Count; boxes[boxes.Count - 1] = b;
                    continue;
                }
                boxes.Add((a2[i], new Quaternion(a3[i].x, a3[i].y, a3[i].z, a3[i].w), new Vector3(a1[i].y, a1[i].z, a1[i].w), a2[i].w, a0[i].w, pos.Count - 1, pos.Count));
                boxRank.Add(a0[i].y);
            }
            var liqT = new List<int>();
            for (int k = 0; k + 2 < t0.Length; k += 3)
            {
                if (map[t0[k]] < 0) continue;
                for (int c = 0; c < 3; c++) tri.Add(map[t0[k + c]]);
                if (liqMap[t0[k]] >= 0) for (int c = 0; c < 3; c++) liqT.Add(liqMap[t0[k + c]]);
            }
            WallBubblesOnMesh(liqV.ToArray(), liqT.ToArray());
            IceBubbles();
            var bounds = mesh.bounds;
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos); mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetUVs(2, uv2); mesh.SetUVs(3, uv3);
            mesh.SetTriangles(tri, 0);
            mesh.bounds = bounds;
        }
    }
}
