// ビルドと Play の時に、場面の StickBase・StickTo へ番号を振り、大きさを測り、StickHub を 1 つ作ってつなぐ(手の登録は無し)。
using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;
using com.osakishokai.vpm.build;

namespace com.osakishokai.vpm.stick.editor
{
    public sealed class StickSceneStep : ICommonSceneStep
    {
        public int Phase => 150;   // ShadowPickup が本物を作った後
        public void PrepareBuild() { }
        public void PreparePlay() { }
        public void BeginPlay() { }
        public void EndPlay() { }

        public void ProcessScene(Scene scene, CommonSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects().OrderBy(g => g.transform.GetSiblingIndex()).ToArray();
            var items = roots.SelectMany(g => g.GetComponentsInChildren<StickTo>(true)).ToList();
            if (items.Count == 0 || items.Any(i => i.hub != null)) return;
            foreach (var it in items) Unnest(it);
            var bases = roots.SelectMany(g => g.GetComponentsInChildren<StickBase>(true)).ToList();

            var go = new GameObject("__StickHub");
            go.SetActive(false);
            SceneManager.MoveGameObjectToScene(go, scene);
            var hub = go.AddUdonSharpComponent<StickHub>();
            hub.bases = bases.ToArray();
            hub.items = items.ToArray();
            hub.baseItem = bases.Select(b => items.IndexOf(b.GetComponentInParent<StickTo>(true))).ToArray();
            hub.basePickup = bases.Select(b => b.GetComponentInParent<VRCPickup>(true)).ToArray();
            hub.koto = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Osaki/Common/Stick/Koto.wav");
            hub.boyon = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Osaki/Common/Stick/Boyon.wav");
            hub.speakers = Enumerable.Range(0, 4).Select(k => Speaker(go.transform)).ToArray();
            for (int i = 0; i < bases.Count; i++)
            {
                bases[i].index = i;
                if (bases[i].half.x <= 0f || bases[i].half.y <= 0f) FitBase(bases[i]);
                UdonSharpEditorUtility.CopyProxyToUdon(bases[i]);
            }
            for (int i = 0; i < items.Count; i++)
            {
                items[i].index = i;
                items[i].hub = hub;
                FitItem(items[i]);
                if (items[i].wear) items[i].toss = false;   // Use で使う物
                // 投げられる物のオートホールドは旧仕様(VR では off、デスクトップでは on。ぱん)。version 1.0 の時だけ使える
                var pu = items[i].GetComponent<VRCPickup>();
                if (pu != null && items[i].toss && pu.AutoHold != VRC.SDKBase.VRC_Pickup.AutoHoldMode.No) OldAutoHold(pu);
                UdonSharpEditorUtility.CopyProxyToUdon(items[i]);
            }
            UdonSharpEditorUtility.CopyProxyToUdon(hub);
            go.SetActive(true);
            Debug.Log("[STICK-BUILD] くっつく物 " + items.Count + "・くっつかれる物 " + bases.Count + " をつないだ (scene=" + scene.name + ")");

            var words = new HashSet<string>(bases.Select(b => b.aikotoba));
            foreach (var it in items)
                for (int k = 0; k < it.how.Length; k++)
                    if (it.how[k] != StickHow.Gravity && it.how[k] != StickHow.Follow && (it.aikotoba == null || k >= it.aikotoba.Length || !words.Contains(it.aikotoba[k])))
                        Debug.LogWarning("[STICK-BUILD] " + it.name + " の合言葉「" + (it.aikotoba != null && k < it.aikotoba.Length ? it.aikotoba[k] : "") + "」を名乗る StickBase が無い", it);
        }

        // 持てる物の子に入れた持てる物(お盆の下にコップを入れた prefab)は、一番外の物の隣へ出し、載った形で始める。
        // 子のままだと、机に置いた後もお盆と一緒に動き、載せて速く動かすと「他の仕掛けが動かした」と見て外れる
        static void Unnest(StickTo it)
        {
            StickTo near = null, top = null;
            bool shown = true, seen = true;
            for (var p = it.transform.parent; p != null; p = p.parent)
            {
                var s = p.GetComponent<StickTo>();
                if (s != null) { near = near ?? s; top = s; seen = shown; }
                shown &= p.gameObject.activeSelf;
            }
            if (top == null || !seen) return;   // 隠してある親の下の物は、出すと見えてしまう
            if (it.startOn == null && !it.startGone)
            {
                var on = it.transform.parent.GetComponentInParent<StickBase>(true);
                if (on == null || on.GetComponentInParent<StickTo>(true) != near)
                {
                    on = near.gameObject.AddUdonSharpComponent<StickBase>();   // 載せる所の無い物(鍋の蓋): 手で取るまで一緒に動くだけ
                    on.aikotoba = ""; on.onCall = true; on.half = Vector2.one * 0.01f;
                }
                it.startOn = on;
            }
            it.transform.SetParent(top.transform.parent, true);
        }

        static void OldAutoHold(VRCPickup pu)
        {
            var f = typeof(VRCPickup).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).FirstOrDefault(x => x.FieldType.IsEnum && System.Enum.GetNames(x.FieldType).Contains("Version_1_0"));
            if (f == null) return;
            f.SetValue(pu, System.Enum.Parse(f.FieldType, "Version_1_0"));
            pu.AutoHold = VRC.SDKBase.VRC_Pickup.AutoHoldMode.Sometimes;
        }

        static AudioSource Speaker(Transform parent)
        {
            var g = new GameObject("Speaker");
            g.transform.SetParent(parent, false);
            var a = g.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 0.5f; a.maxDistance = 8f;
            var v = g.AddComponent<VRCSpatialAudioSource>();
            v.EnableSpatialization = true; v.UseAudioSourceVolumeCurve = true; v.Gain = 0f; v.Near = 0f; v.Far = 8f; v.VolumetricRadius = 0f;
            return a;
        }

        // 見た目の頂点を、root から見た m(拡大縮小は掛けない)で集める。中に入れ子の別の StickTo(載せてある物)は数えない
        static List<Vector3[]> Tris(Component root)
        {
            var list = new List<Vector3[]>();
            var self = root.GetComponentInParent<StickTo>(true);
            Quaternion inv = Quaternion.Inverse(root.transform.rotation);
            foreach (var r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || r.GetComponentInParent<StickTo>(true) != self) continue;
                Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null;   // ?. は Unity の偽の null に効かず、MeshFilter の無い物(文字の Number 等)で落ちる
                if (m == null) continue;
                Vector3 L(Vector3 v) => inv * (r.transform.TransformPoint(v) - root.transform.position);
                // Read/Write の無い FBX は、VRChat のビルドの中では読めない(InvalidOperationException)。読める写しを作って読む
                // (箱で代えると、へこんだ盆の面が縁の高さになる。OsakiGlassSmoothStep と同じ手)
                Mesh src = m;
                if (!m.isReadable)
                {
                    src = Object.Instantiate(m);
                    var so = new SerializedObject(src);
                    so.FindProperty("m_IsReadable").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                Vector3[] vs; int[] ts;
                try
                {
                using (var arr = Mesh.AcquireReadOnlyMeshData(src))
                {
                    var d = arr[0];
                    if (d.vertexCount == 0 || !d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Position)) { vs = BoxCorners(m.bounds).Select(L).ToArray(); ts = BoxTris; }
                    else
                    {
                        using (var nv = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp)) { d.GetVertices(nv); vs = nv.Select(L).ToArray(); }
                        var idx = new List<int>();
                        for (int k = 0; k < d.subMeshCount; k++)
                        {
                            var sm = d.GetSubMesh(k);
                            if (sm.topology != MeshTopology.Triangles) continue;
                            using (var ni = new NativeArray<int>(sm.indexCount, Allocator.Temp)) { d.GetIndices(ni, k); idx.AddRange(ni); }
                        }
                        ts = idx.ToArray();
                    }
                }
                }
                catch (System.InvalidOperationException e)
                {
                    // 同じ Unity で上げた直後のビルドなどで、写しの頂点が読めない事がある。その物だけ箱で代える
                    Debug.LogWarning("[STICK-BUILD] " + r.name + " の頂点を読めず、箱で測った: " + e.Message, r);
                    vs = BoxCorners(m.bounds).Select(L).ToArray(); ts = BoxTris;
                }
                finally { if (src != m) Object.DestroyImmediate(src); }
                for (int i = 0; i + 2 < ts.Length; i += 3) list.Add(new[] { vs[ts[i]], vs[ts[i + 1]], vs[ts[i + 2]] });
            }
            return list;
        }

        static Vector3[] BoxCorners(Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            return Enumerable.Range(0, 8).Select(i => c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))).ToArray();
        }
        static readonly int[] BoxTris = { 0,1,3, 0,3,2, 4,6,7, 4,7,5, 0,4,5, 0,5,1, 2,3,7, 2,7,6, 0,2,6, 0,6,4, 1,5,7, 1,7,3 };

        static bool Box(List<Vector3[]> tris, out Bounds b)
        {
            b = new Bounds();
            if (tris.Count == 0) return false;
            b = new Bounds(tris[0][0], Vector3.zero);
            foreach (var t in tris) foreach (var v in t) b.Encapsulate(v);
            return true;
        }

        public static void FitItem(StickTo it)
        {
            if (!Box(Tris(it), out Bounds b)) return;
            it.boxCenter = b.center;
            it.boxHalf = b.extents;
        }

        // 範囲 = 見た目の広がり。面 = 真ん中あたりを上から見た一番上の面(縁の立ち上がりでなく、載る所)
        public static void FitBase(StickBase s)
        {
            var tris = Tris(s);
            if (!Box(tris, out Bounds b)) { Debug.LogWarning("[STICK-BUILD] " + s.name + " に見た目が無く、載る範囲を測れない(half を書く)", s); return; }
            var hs = new List<float>();
            foreach (float u in new[] { -0.3f, 0f, 0.3f }) foreach (float v in new[] { -0.3f, 0f, 0.3f })
            {
                float x = b.center.x + u * b.extents.x + 0.00013f, z = b.center.z + v * b.extents.z + 0.00017f, top = float.MinValue;
                foreach (var t in tris)
                {
                    float d = (t[1].z - t[2].z) * (t[0].x - t[2].x) + (t[2].x - t[1].x) * (t[0].z - t[2].z);
                    if (Mathf.Abs(d) < 1e-12f) continue;
                    float p = ((t[1].z - t[2].z) * (x - t[2].x) + (t[2].x - t[1].x) * (z - t[2].z)) / d;
                    float q = ((t[2].z - t[0].z) * (x - t[2].x) + (t[0].x - t[2].x) * (z - t[2].z)) / d;
                    if (p < 0f || q < 0f || p + q > 1f) continue;
                    top = Mathf.Max(top, p * t[0].y + q * t[1].y + (1f - p - q) * t[2].y);
                }
                if (top > float.MinValue) hs.Add(top);
            }
            hs.Sort();
            s.surface = new Vector3(b.center.x, hs.Count > 0 ? hs[hs.Count / 2] : b.max.y, b.center.z);
            s.half = new Vector2(Mathf.Max(b.extents.x, 0.01f), Mathf.Max(b.extents.z, 0.01f));
        }
    }
}
