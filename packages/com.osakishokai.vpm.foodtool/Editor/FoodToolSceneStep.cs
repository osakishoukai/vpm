// ビルドと Play の時に、場面の FoodTool へ、扱える食べ物のある FoodSpot をつなぐ(手の登録は無し)。
using System.Linq;
using UdonSharpEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.build;
using com.osakishokai.vpm.stick;

namespace com.osakishokai.vpm.foodtool.editor
{
    public sealed class FoodToolSceneStep : ICommonSceneStep
    {
        public int Phase => 149;   // ShadowPickup(100)が本物を作った後、StickSceneStep(150)の前(トングの先の StickBase に番号を振らせる)
        public void PrepareBuild() { }
        public void PreparePlay() { }
        public void BeginPlay() { }
        public void EndPlay() { }

        public void ProcessScene(Scene scene, CommonSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects();
            var tools = roots.SelectMany(g => g.GetComponentsInChildren<FoodTool>(true)).ToArray();
            if (tools.Length == 0) return;
            var spots = roots.SelectMany(g => g.GetComponentsInChildren<FoodSpot>(true)).ToArray();
            var sticks = roots.SelectMany(g => g.GetComponentsInChildren<StickTo>(true)).ToArray();
            foreach (var s in spots)
            {
                var st = s.GetComponentInParent<StickTo>(true);
                if (st != null && (st.onTidy == null || !st.onTidy.Contains(s))) st.onTidy = (st.onTidy ?? new UdonSharp.UdonSharpBehaviour[0]).Append(s).ToArray();
            }
            foreach (var t in tools)
            {
                // Use で使う道具は投げ捨てにしない(オートホールドも Yes のまま)
                var self = t.GetComponent<StickTo>();
                if (self != null) self.toss = false;
                if (string.IsNullOrEmpty(t.gripWord)) t.gripWord = t.eats ? "箸" : t.touch ? "" : "トング";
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
