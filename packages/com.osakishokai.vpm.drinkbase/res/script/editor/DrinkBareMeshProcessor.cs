using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.drinkbase.us;

namespace com.osakishokai.vpm.drinkbase.editor
{
    // 空の器は器の面だけで描けるよう、液のメッシュから器の面だけの写しを作って器に入れる
    public sealed class DrinkBareMeshProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => -110;   // ShadowPickup の写し(-120)の後、UdonSharp の処理(0)より前

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!scene.IsValid()) return;
            var made = new Dictionary<Mesh, Mesh>();
            int vessels = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (DrinkVessel v in root.GetComponentsInChildren<DrinkVessel>(true))
                {
                    if (v.drinkRenderer == null) continue;
                    MeshFilter filter = v.drinkRenderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null) continue;
                    Mesh full = filter.sharedMesh;
                    if (!full.isReadable || full.subMeshCount != 1) continue;
                    Material[] mats = v.drinkRenderer.sharedMaterials;
                    if (mats == null || mats.Length == 0) continue;
                    bool drinkOnly = true;
                    foreach (Material m in mats)
                        if (m == null || m.shader == null || m.shader.name != "Osaki/VPM/DrinkBase/Drink") { drinkOnly = false; break; }
                    if (!drinkOnly) continue;
                    if (!made.TryGetValue(full, out Mesh bare))
                    {
                        bare = Bare(full);
                        if (bare == null) continue;
                        made[full] = bare;
                    }
                    v.liquidFilter = filter;
                    v.fullMesh = full;
                    v.bareMesh = bare;
                    UdonSharpEditorUtility.CopyProxyToUdon(v);
                    vessels++;
                }
            if (vessels > 0)
                Debug.Log("[DRNK-BUILD] 空の器の形 " + made.Count + " 種を器 " + vessels + " 個に入れた(scene=" + scene.name + ")");
        }

        // 液のメッシュから器の面(IceDrinkCore.cginc の PART_GLASS = uv1.x を丸めて 3)だけを抜く。
        // 器の頂点シェーダーが読むのは位置・法線・uv1.xy だけ。面が無ければ三角0の空メッシュ
        static Mesh Bare(Mesh m)
        {
            var u = new List<Vector4>();
            m.GetUVs(1, u);
            if (u.Count != m.vertexCount) return null;
            int[] t = m.triangles;
            Vector3[] v = m.vertices;
            Vector3[] n = m.normals;
            var map = new Dictionary<int, int>();
            var pv = new List<Vector3>();
            var pn = new List<Vector3>();
            var pu = new List<Vector2>();
            var pt = new List<int>();
            for (int i = 0; i < t.Length; i++)
            {
                int q = t[i];
                if (Mathf.RoundToInt(u[q].x) != 3) continue;
                if (!map.TryGetValue(q, out int w))
                {
                    map[q] = w = pv.Count;
                    pv.Add(v[q]);
                    pn.Add(n != null && q < n.Length ? n[q] : Vector3.up);
                    pu.Add(new Vector2(u[q].x, u[q].y));
                }
                pt.Add(w);
            }
            var o = new Mesh();
            o.name = m.name + "_Bare";
            if (pt.Count > 0)
            {
                o.indexFormat = pv.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                o.SetVertices(pv);
                o.SetNormals(pn);
                o.SetUVs(1, pu);
                o.SetTriangles(pt, 0);
            }
            o.bounds = m.bounds;   // 透ける物の並び順が変わらないよう、広さは元のまま
            return o;
        }
    }
}
