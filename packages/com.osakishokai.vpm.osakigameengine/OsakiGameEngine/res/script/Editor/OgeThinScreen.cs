using System;
using UnityEngine;
using UnityEngine.Rendering;
using com.osakishokai.osakigameengine.us;
using Object=UnityEngine.Object;

namespace com.osakishokai.osakigameengine.editor
{
    // 端末の画面の板(OgeBoardWindow.ThinOn)を Screen の子に置く。PC では消えたまま。子なので、台を動かしても拡大縮小しても画面とぴったり重なる
    public static class OgeThinScreen
    {
        public static void Apply(Transform screen,Material mat)
        {
            if(!screen||!mat)throw new Exception("Screen missing");
            var old=screen.Find("Thin");if(old)Object.DestroyImmediate(old.gameObject);
            var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name="Thin";
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(screen,false);
            var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var eye=new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(g.transform,false);eye.transform.localPosition=Vector3.back*.05f;
            eye.enabled=false;eye.orthographic=true;eye.orthographicSize=OgeBus.ScreenHalfH;eye.aspect=16f/9f;
            eye.nearClipPlane=.001f;eye.farClipPlane=1f;
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
            eye.cullingMask=1<<OgeBoardWindow.ThinLayer;
            eye.stereoTargetEye=StereoTargetEyeMask.None;
            eye.useOcclusionCulling=eye.allowHDR=eye.allowMSAA=false;
            g.SetActive(false);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
