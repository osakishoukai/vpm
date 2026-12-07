// Common の煙・炎の材質(OsakiSmoke・OsakiPuffSmoke・OsakiMatchFlame)は Legacy Shaders/Particles で、
// ソフトパーティクルが効く画質では VRChat の鏡(深度の無い鏡のカメラ)に映らない。材質は出荷済みで書き換えられないので、
// ビルド・Play のシーンの写しで、同じ見た目の Particles/Standard Unlit(ソフトパーティクル無し・両面)の写しに差し替える。
// 材質は GUID で探し、プロジェクトに無ければ何もしない。元の材質・シーン・プレハブは触らない。
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using com.osakishokai.vpm.build;

namespace com.osakishokai.vpm.smoking.editor
{
    public sealed class OsakiSmokeMirrorStep : ICommonSceneStep
    {
        static readonly string[] Guids =
        {
            "c73d5b4758f29dd478ccc0a7ec0faf15", // Common/Smoking/Particle/OsakiSmoke.mat
            "0882e8e5d43d5724299e2eb157e2c753", // Common/Smoking/Particle/OsakiPuffSmoke.mat
            "a6b2d1a581699854aa80983c0ed863e5", // Common/Smoking/Particle/OsakiMatchFlame.mat
        };

        public int Phase => CommonPhase.Pool + 100;   // ParticlePool が煙・炎を生んだ後

        public void PrepareBuild() { }
        public void PreparePlay() { }
        public void BeginPlay() { }
        public void EndPlay() { }

        public void ProcessScene(Scene scene, CommonSceneMode mode)
        {
            if (mode == CommonSceneMode.Manual) return;
            var shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) return;
            var swap = new Dictionary<Material, Material>();
            foreach (var g in Guids)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m != null && m.shader != null && m.shader.name.StartsWith("Legacy Shaders/Particles/")) swap[m] = Convert(m, shader);
            }
            if (swap.Count == 0) return;
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool hit = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] && swap.TryGetValue(mats[i], out var c)) { mats[i] = c; hit = true; }
                    if (r.trailMaterial && swap.TryGetValue(r.trailMaterial, out var t)) { r.trailMaterial = t; hit = true; }
                    if (hit) { r.sharedMaterials = mats; n++; }
                }
            if (n > 0) Debug.Log($"[OsakiSmoking] 煙・炎を鏡に映る材質(Particles/Standard Unlit)に差し替えた: {n} 個");
        }

        // Legacy の Particles は 2×_TintColor×テクスチャ×頂点色。Standard Unlit は _Color×テクスチャ×頂点色なので _Color = 2×_TintColor
        static Material Convert(Material src, Shader shader)
        {
            bool add = src.shader.name.Contains("Additive");
            var m = new Material(shader) { name = src.name + "_Mirror" };
            m.SetTexture("_MainTex", src.GetTexture("_MainTex"));
            m.SetTextureScale("_MainTex", src.GetTextureScale("_MainTex"));
            m.SetTextureOffset("_MainTex", src.GetTextureOffset("_MainTex"));
            var tint = src.HasProperty("_TintColor") ? src.GetColor("_TintColor") : new Color(0.5f, 0.5f, 0.5f, 0.5f);
            m.SetColor("_Color", tint * 2f);
            m.SetFloat("_Mode", add ? 4f : 2f);   // 4 = Additive, 2 = Fade
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.SetFloat("_CameraFadingEnabled", 0f);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_SOFTPARTICLES_ON");
            m.DisableKeyword("_FADING_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }
    }
}
#endif
