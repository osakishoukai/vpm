using UdonSharp;
using UnityEngine;

namespace com.osakishokai.osakigameengine.us
{
    // 記念撮影を閉じる道は閉じるボタン -> OS の _PointPress の 1 本だけ。
    // 以前はここに Interact があり、デスクトップでは画面のどこを押しても閉じた。
    // prefab の参照を壊さないため部品だけ残し、押す口は持たない。
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgePhotoDismiss : UdonSharpBehaviour
    {
        public OgePhotoBoard board;
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.12
