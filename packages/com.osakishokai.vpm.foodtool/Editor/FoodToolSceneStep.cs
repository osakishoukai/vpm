// ビルドと Play の時に、場面の FoodTool へ、扱える食べ物のある FoodSpot をつなぐ(手の登録は無し)。
using System.Linq;
using UdonSharpEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Dynamics;
using VRC.SDK3.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using com.osakishokai.vpm.build;
using com.osakishokai.vpm.stick;
using com.osakishokai.vpm.stick.editor;

namespace com.osakishokai.vpm.foodtool.editor
{
    public sealed class FoodToolSceneStep : ICommonSceneStep
    {
        public int Phase => 149;   // ShadowPickup(100)が本物を作った後、StickSceneStep(150)の前(トングの先の StickBase に番号を振らせる)
        public void PrepareBuild() { }
        public void PreparePlay() { }
        public void BeginPlay() { }
        public void EndPlay() { }

        // 調理される物: 自分の StickTo・FoodSpot と、器具の働く所(tag の合う VRCContactSender)をつなぎ、触れる範囲の Receiver を作る
        static void Cooks(GameObject[] roots, FoodCook[] cooks, FoodPour[] pours)
        {
            var senders = roots.SelectMany(g => g.GetComponentsInChildren<VRCContactSender>(true)).ToArray();
            var words = new System.Collections.Generic.HashSet<string>(roots.SelectMany(g => g.GetComponentsInChildren<StickBase>(true)).Select(b => b.aikotoba).Concat(senders.SelectMany(x => x.collisionTags)));
            foreach (var c in cooks)
            {
                c.item = c.GetComponentInParent<StickTo>(true);
                c.spot = c.GetComponent<FoodSpot>();
                c.pickup = c.GetComponentInParent<VRCPickup>(true);
                c.tool = c.tool ?? new string[0];
                int n = c.amount == null ? 0 : c.amount.Length;
                if (c.tool.Length < n || (n > 0 && (c.by == null || c.by.Length < n))) { Debug.LogError("[FOODTOOL-BUILD] " + c.name + " の FoodCook の tool・by が amount より短い", c); c.amount = new float[0]; }
                if (c.item != null) Tidy(c.item, c);
                var root = c.pickup != null ? c.pickup.transform : c.transform;   // 自分に付いた Sender(コップどうしの乾杯)は数えない
                var use = c.tool.Concat(c.onlyOn ?? new string[0]).Where(w => !string.IsNullOrEmpty(w)).Distinct().ToArray();
                foreach (var w in use.Where(w => !words.Contains(w))) Debug.LogWarning("[FOODTOOL-BUILD] " + c.name + " の器具「" + w + "」(Contact Sender の tag か StickBase の合言葉)が無い", c);
                var pairs = senders.Where(x => !x.transform.IsChildOf(root)).SelectMany(x => use.Where(x.collisionTags.Contains).Select(w => (x, w))).ToArray();
                c.marks = pairs.Select(q => q.x).ToArray();
                c.markWords = pairs.Select(q => q.w).ToArray();
                c.markPickups = pairs.Select(q => q.x.GetComponentInParent<VRCPickup>(true)).ToArray();
                c.markItems = pairs.Select(q => q.x.GetComponentInParent<StickTo>(true)).ToArray();
                c.markPours = pairs.Select(q => pours.Any(o => o.work != null && q.x.transform.IsChildOf(o.work.transform))).ToArray();
                if (pairs.Length > 0) Receiver(c, use);
                UdonSharpEditorUtility.CopyProxyToUdon(c);
            }
        }

        static void Receiver(FoodCook c, string[] words)
        {
            var r = c.GetComponent<VRCContactReceiver>();
            if (r == null)
            {
                r = c.gameObject.AddComponent<VRCContactReceiver>();
                Transform t = c.transform;
                Vector3 k = t.lossyScale;
                k = new Vector3(Mathf.Max(1e-4f, Mathf.Abs(k.x)), Mathf.Max(1e-4f, Mathf.Abs(k.y)), Mathf.Max(1e-4f, Mathf.Abs(k.z)));
                if (c.spot != null)
                {
                    r.shapeType = ContactBase.ShapeType.Sphere;
                    r.radius = c.spot.radius / Mathf.Max(k.x, Mathf.Max(k.y, k.z));
                    r.position = t.InverseTransformPoint(c.spot._Mouth());
                }
                else
                {
                    // 見た目の箱(StickTo があればその箱)
                    Transform o = c.item != null ? c.item.transform : t;
                    Vector3 center, half;
                    if (c.item != null) { StickSceneStep.FitItem(c.item); center = c.item.boxCenter; half = c.item.boxHalf; }
                    else
                    {
                        Quaternion inv = Quaternion.Inverse(t.rotation);
                        var ps = c.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).SelectMany(m => Enumerable.Range(0, 8).Select(i =>
                            inv * (m.transform.TransformPoint(m.sharedMesh.bounds.center + Vector3.Scale(m.sharedMesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - t.position))).ToArray();
                        if (ps.Length == 0) { Debug.LogWarning("[FOODTOOL-BUILD] " + c.name + " に見た目が無く、触れる範囲を測れない(VRC Contact Receiver を付ける)", c); return; }
                        var b = new Bounds(ps[0], Vector3.zero);
                        foreach (var v in ps) b.Encapsulate(v);
                        center = b.center; half = b.extents;
                    }
                    half += Vector3.one * 0.005f;
                    r.shapeType = ContactBase.ShapeType.Box;
                    r.size = new Vector3(2f * half.x / k.x, 2f * half.y / k.y, 2f * half.z / k.z);
                    r.position = t.InverseTransformPoint(o.position + o.rotation * center);
                    r.rotation = Quaternion.Inverse(t.rotation) * o.rotation;
                }
            }
            r.contentTypes = DynamicsUsageFlags.World;   // アバターの Sender には反応しない
            r.collisionTags = words.Take(16).ToList();
            if (Application.isPlaying) { r.UpdateContentTypes(r.contentTypes); r.UpdateCollisionTags(words.Take(16).ToArray()); r.ApplyConfigurationChanges(); }
        }

        static void Tidy(StickTo st, UdonSharp.UdonSharpBehaviour u)
        {
            if (st.onTidy == null || !st.onTidy.Contains(u)) st.onTidy = (st.onTidy ?? new UdonSharp.UdonSharpBehaviour[0]).Append(u).ToArray();
        }

        // 食べ物のある所: 片付けと、本物の材料を放す所(食べ物の名前を合言葉に持つ StickTo があれば)
        static void Spots(FoodSpot[] spots, StickTo[] sticks)
        {
            foreach (var s in spots)
            {
                var st = s.GetComponentInParent<StickTo>(true);
                if (st != null) Tidy(st, s);
                if (s.drops != null && s.drops.Length > 0) continue;
                var kinds = s.accepts && s.kinds != null ? s.kinds.Where(k => sticks.Any(x => x != st && x._Knows(k))).Distinct() : new string[0];
                s.drops = kinds.Select(k =>
                {
                    var g = new GameObject("__Drop " + k);
                    g.transform.SetParent(s.transform, false);
                    g.transform.position = s._Mouth();
                    var b = g.AddUdonSharpComponent<StickBase>();
                    b.aikotoba = k; b.round = true; b.half = Vector2.one * s.radius; b.onStick = s;
                    UdonSharpEditorUtility.CopyProxyToUdon(b);
                    return b;
                }).ToArray();
                UdonSharpEditorUtility.CopyProxyToUdon(s);
            }
        }

        public void ProcessScene(Scene scene, CommonSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects();
            var tools = roots.SelectMany(g => g.GetComponentsInChildren<FoodTool>(true)).ToArray();
            var cooks = roots.SelectMany(g => g.GetComponentsInChildren<FoodCook>(true)).ToArray();
            var spots = roots.SelectMany(g => g.GetComponentsInChildren<FoodSpot>(true)).ToArray();
            var sticks = roots.SelectMany(g => g.GetComponentsInChildren<StickTo>(true)).ToArray();
            if (spots.Length > 0) Spots(spots, sticks);
            var pours = roots.SelectMany(g => g.GetComponentsInChildren<FoodPour>(true)).ToArray();
            if (cooks.Length > 0) Cooks(roots, cooks, pours);
            foreach (var o in pours)
            {
                var self = o.GetComponent<StickTo>();
                if (self != null && o.when == PourWhen.Use) self.toss = false;   // Use で使う道具(下と同じ)
                if (o.work == null || o.work == o.gameObject) { Debug.LogError("[FOODTOOL-BUILD] " + o.name + " の FoodPour の work(Contact Sender の付いた子)が無い", o); o.work = null; }
                o.cooks = cooks.Where(c => (c.item != null || c.spot != null) && !c.transform.IsChildOf(o.transform)).ToArray();
                UdonSharpEditorUtility.CopyProxyToUdon(o);
            }
            if (tools.Length == 0) return;
            foreach (var t in tools)
            {
                // Use で使う道具は投げ捨てにしない(オートホールドも Yes のまま)
                var self = t.GetComponent<StickTo>();
                if (self != null) self.toss = false;
                if (string.IsNullOrEmpty(t.gripWord)) t.gripWord = t.use == FoodUse.Eat ? "箸" : t.get == FoodGet.Touch ? "" : "トング";
                var grips = sticks.Where(s => s._Knows(t.gripWord)).ToArray();
                if (t.tip != null && grips.Length > 0 && t.gripBase == null)
                {
                    t.gripBase = t.tip.gameObject.AddUdonSharpComponent<StickBase>();
                    t.gripBase.aikotoba = t.gripWord;
                    t.gripBase.onCall = true;
                    t.gripBase.half = Vector2.one * 0.01f;
                    UdonSharpEditorUtility.CopyProxyToUdon(t.gripBase);
                    t.grips = grips;
                }
                t.loads = t.loads ?? new GameObject[0];
                t.loadNames = t.loadNames ?? new string[0];
                if (t.loads.Length != t.loadNames.Length) Debug.LogError("[FOODTOOL-BUILD] " + t.name + " の loads と loadNames の数が違う", t);
                t.spots = spots.Where(s => s.kinds != null && s.kinds.Any(k => t.loadNames.Contains(k))).ToArray();
                if (t.spots.Length == 0 && t.gripBase == null) Debug.LogWarning("[FOODTOOL-BUILD] " + t.name + " が取れる FoodSpot が無い(loadNames と kinds の言葉が合わない)", t);
                UdonSharpEditorUtility.CopyProxyToUdon(t);
            }
            Debug.Log("[FOODTOOL-BUILD] 道具 " + tools.Length + "・食べ物のある所 " + spots.Length + " をつないだ (scene=" + scene.name + ")");
        }
    }
}
