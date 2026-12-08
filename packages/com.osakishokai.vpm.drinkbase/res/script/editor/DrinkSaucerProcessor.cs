using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.drinkbase.us;

namespace com.osakishokai.vpm.drinkbase.editor
{
    // 器がどのソーサーに載ったかを番号で伝えられるよう、ビルドと Play の写しの全部の器に、同じ順のソーサーの一覧を入れる
    public sealed class DrinkSaucerProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => -110;   // ShadowPickup の写し(-120)の後、UdonSharp の処理(0)より前

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!scene.IsValid()) return;
            var saucers = new List<DrinkSaucer>();
            foreach (GameObject root in scene.GetRootGameObjects()) saucers.AddRange(root.GetComponentsInChildren<DrinkSaucer>(true));
            if (saucers.Count == 0) return;
            DrinkSaucer[] all = saucers.ToArray();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (DrinkVessel v in root.GetComponentsInChildren<DrinkVessel>(true))
                {
                    v.saucers = all;
                    UdonSharpEditorUtility.CopyProxyToUdon(v);
                }
            Debug.Log("[DRNK-BUILD] ソーサー " + all.Length + " 枚の一覧を器に入れた(scene=" + scene.name + ")");
        }
    }
}
