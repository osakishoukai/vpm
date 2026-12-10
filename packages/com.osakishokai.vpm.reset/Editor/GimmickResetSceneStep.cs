// ビルドと Play の時に、場面の大崎商会の U# から _ToRest を持つ物を集めて GimmickReset につなぐ(手の登録は無し)。
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.build;

namespace com.osakishokai.vpm.reset.editor
{
    public sealed class GimmickResetSceneStep : ICommonSceneStep
    {
        public int Phase => 300;   // 本物を作る・まとめる部品が全部済んだ後
        public void PrepareBuild() { }
        public void PreparePlay() { }
        public void BeginPlay() { }
        public void EndPlay() { }

        static bool Rests(UdonSharpBehaviour u)
        {
            if (u == null) return false;
            string ns = u.GetType().Namespace ?? "";
            return ns.StartsWith("com.osakishokai.") && !ns.Contains(".lightplayer") && !ns.Contains(".hellopen") && u.GetType().GetMethod("_ToRest", System.Type.EmptyTypes) != null;
        }

        public void ProcessScene(Scene scene, CommonSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            var roots = scene.GetRootGameObjects();
            var resets = roots.SelectMany(g => g.GetComponentsInChildren<GimmickReset>(true)).ToArray();
            if (resets.Length == 0) return;
            var all = roots.SelectMany(g => g.GetComponentsInChildren<UdonSharpBehaviour>(true)).Where(Rests).ToArray();
            // 置き落ち(OsakiSettleDrop)の戻し(手から離して初めの位置へ)は、同じ物に戻す U# が他に無い時だけ。他があれば、そちらの戻し方(StickTo の置き場など)に任せる
            all = all.Where(u => u.GetType().Name != "OsakiSettleDrop" || !all.Any(o => o != u && o.gameObject == u.gameObject)).ToArray();
            foreach (var r in resets)
            {
                r.targets = all.Where(u => r.exclude == null || !r.exclude.Any(x => x != null && u.transform.IsChildOf(x.transform))).ToArray();
                UdonSharpEditorUtility.CopyProxyToUdon(r);
                Debug.Log("[RESET-BUILD] " + r.name + " が戻す物 " + r.targets.Length + " (scene=" + scene.name + ")", r);
            }
        }
    }
}
