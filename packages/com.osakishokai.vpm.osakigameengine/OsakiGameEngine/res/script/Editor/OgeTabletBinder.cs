using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharp;
using UdonSharpEditor;
using com.osakishokai.osakigameengine.us;
using com.osakishokai.ogetablet.us;

namespace com.osakishokai.osakigameengine.editor
{
    // 観戦タブレットは筐体と別 prefab(何枚でも置ける)。「映す筐体」(OgeTablet.source)が空なら、
    // 一番近い筐体の画面につなぐ。置くだけで動くよう、シーンの保存時と Play の開始時に埋める
    [InitializeOnLoad]
    public static class OgeTabletBinder
    {
        static OgeTabletBinder()
        {
            EditorSceneManager.sceneSaving += (scene, path) => Bind(scene);
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.ExitingEditMode)
                    for (int i = 0; i < EditorSceneManager.sceneCount; i++) Bind(EditorSceneManager.GetSceneAt(i));
            };
        }

        [MenuItem("Tools/Osaki/OGE/タブレットの映す筐体を自動でつなぐ")]
        static void Menu()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) Bind(EditorSceneManager.GetSceneAt(i));
        }

        public static int Bind(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlaying) return 0;
            var buses = new System.Collections.Generic.List<OgeBus>();
            var tablets = new System.Collections.Generic.List<OgeTablet>();
            foreach (var root in scene.GetRootGameObjects())
            {
                buses.AddRange(root.GetComponentsInChildren<OgeBus>(true));
                tablets.AddRange(root.GetComponentsInChildren<OgeTablet>(true));
            }
            int n = 0;
            foreach (var tab in tablets)
            {
                if (tab.source != null) continue;
                MeshRenderer best = null;
                float bestD = float.MaxValue;
                foreach (var bus in buses)
                {
                    var mr = bus.screen as MeshRenderer;
                    if (mr == null) continue;
                    float d = (mr.transform.position - tab.transform.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = mr; }
                }
                if (best == null) continue;
                tab.source = best;
                UdonSharpEditorUtility.CopyProxyToUdon(tab);
                EditorUtility.SetDirty(tab);
                EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(tab));
                n++;
            }
            return n;
        }
    }
}
