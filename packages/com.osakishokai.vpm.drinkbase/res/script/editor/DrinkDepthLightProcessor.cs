using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.osakishokai.vpm.drinkbase.editor
{
    // 液のシェーダーは深度テクスチャで器と切り分ける。VRChat は影つきのリアルタイム平行光が無いと深度を出さず、VR で中身が空に見えた。
    // Set prefab だけ置いたワールドでも抜けないよう、ビルドと Play の写しに IceDrink.prefab と同じ IceDrink_DepthLight を1つ足す。
    public sealed class DrinkDepthLightProcessor : IProcessSceneWithReport
    {
        const string LiquidShader = "Osaki/VPM/DrinkBase/Drink";
        public int callbackOrder => 0;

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
            if (!liquid || depth) return;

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
