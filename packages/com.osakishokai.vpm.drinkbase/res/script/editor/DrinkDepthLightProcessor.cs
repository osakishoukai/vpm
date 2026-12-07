using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.drinkbase.us;

namespace com.osakishokai.vpm.drinkbase.editor
{
    // 液のシェーダーは深度テクスチャで器と切り分ける。VRChat は影つきのリアルタイム平行光が無いと深度を出さず、VR で中身が空に見えた。
    // Set prefab だけ置いたワールドでも抜けないよう、ビルドと Play の写しに IceDrink.prefab と同じ IceDrink_DepthLight を1つ足す。
    // ワールドの中のカメラ(RenderTexture に写す物)には、光があっても VRChat で深度が出ず液が空に写るので、ビルドの時に DrinkCameraDepth を付ける。
    public sealed class DrinkDepthLightProcessor : IProcessSceneWithReport
    {
        const string LiquidShader = "Osaki/VPM/DrinkBase/Drink";
        public int callbackOrder => -110;   // U# を足すので UdonSharp の処理(0)より前

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!scene.IsValid()) return;
            bool liquid = false, depth = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!liquid)
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material m in r.sharedMaterials)
                            if (m != null && m.shader != null && m.shader.name == LiquidShader) { liquid = true; break; }
                        if (liquid) break;
                    }
                if (!depth)
                    foreach (Light l in root.GetComponentsInChildren<Light>(false))
                        if (l.enabled && l.gameObject.activeInHierarchy && l.type == LightType.Directional && l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked) { depth = true; break; }
            }
            if (!liquid) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Camera c in root.GetComponentsInChildren<Camera>(true))
                    {
                        if (c.targetTexture == null || c.GetComponent<DrinkCameraDepth>() != null) continue;
                        DrinkCameraDepth d0 = c.gameObject.AddUdonSharpComponent<DrinkCameraDepth>();
                        d0.cam = c;
                        UdonSharpEditorUtility.CopyProxyToUdon(d0);
                        Debug.Log("[DRNK-BUILD] カメラ " + c.name + " に深度を出させる(液が空に写るため。scene=" + scene.name + ")");
                    }
            if (depth) return;

            var go = new GameObject("IceDrink_DepthLight");
            SceneManager.MoveGameObjectToScene(go, scene);
            Light d = go.AddComponent<Light>();
            d.type = LightType.Directional;
            d.lightmapBakeType = LightmapBakeType.Realtime;
            d.shadows = LightShadows.Hard;
            d.intensity = 0.001f;
            d.cullingMask = 1 << 31;
            Debug.Log("[DRNK-BUILD] 深度を出す光 IceDrink_DepthLight を足した(液はあるが影つきのリアルタイム平行光が無い。scene=" + scene.name + ")");
        }
    }
}
