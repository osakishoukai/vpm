
#include "UnityCG.cginc"
#include "OgeCameraJack.cginc"
struct InVertex{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 k:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Stage{float4 vertex:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
Stage vert(InVertex v){
    Stage o=(Stage)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
#ifdef OGE_DEPTH_POST
    if(int(v.k.x)!=0||ogeJackActive()){o.vertex=float4(2.,2.,2.,1.);return o;}
    o.vertex=UnityObjectToClipPos(float3(v.uv.x-.5,.5-v.uv.y,0.));
#else
    if(int(v.k.x)!=0||!ogeJackActive()){o.vertex=float4(2.,2.,2.,1.);return o;}
    o.vertex=ogeJackClip(v.uv);
#endif
    return o;
}
float4 frag(Stage i):SV_Target { return float4(0.,0.,0.,1.); }
// com.osakishokai.vpm.osakigameengine 1.8.15
