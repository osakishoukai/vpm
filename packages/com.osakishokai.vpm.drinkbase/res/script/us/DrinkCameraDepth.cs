// ワールドの中のカメラ(RenderTexture に写す物)に深度を出させる。VRChat では深度の光があってもこのカメラには深度が出ず、液が空に写る。
// ビルドと Play の時に DrinkDepthLightProcessor が付ける(手で付けない)。
using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class DrinkCameraDepth : UdonSharpBehaviour
    {
        public Camera cam;

        // 足し算(|)にしない。U# は enum の | を真偽値で返し、VRChat で落ちる
        void Start() { if (cam != null) cam.depthTextureMode = DepthTextureMode.Depth; }
    }
}
