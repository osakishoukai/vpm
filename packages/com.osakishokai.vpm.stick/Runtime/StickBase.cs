// くっつかれる物(お盆・皿・弁当箱)。物の根に付けて合言葉を書くだけ。範囲と面の高さは、空(0)ならビルドと Play の時に見た目から測る。
// 座標は、この Transform から見た m(拡大縮小は掛けない)。+Y が面の表。
using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.stick
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class StickBase : UdonSharpBehaviour
    {
        [Tooltip("合言葉。StickTo の合言葉がこれと同じ物だけがくっつく(例: お盆)")]
        public string aikotoba = "お盆";
        [Tooltip("載る範囲の中心(X・Z)と、面の高さ(Y)。half が 0 なら自動で測る")]
        public Vector3 surface;
        [Tooltip("載る範囲の半分の大きさ(X・Z)。0 なら見た目から自動で測る")]
        public Vector2 half;
        [Tooltip("丸い物(丸盆・丸皿)")]
        public bool round;
        [Tooltip("面のこの高さ(m)までで放した物が吸着する(相対位置を維持する物は 5cm まで)")]
        public float above = 0.30f;
        [Tooltip("面のこの深さ(m)までめり込んで放した物もくっつく")]
        public float below = 0.08f;

        [Tooltip("呼ばれた時だけ(StickTo._Grab)くっつく。トング・箸の先。手で放した物は付かない")]
        public bool onCall;

        [Tooltip("物がくっついた時に _OnStick を呼ぶ U#(置いた人の手元だけ。物は stuck)。空でよい")]
        public UdonSharpBehaviour onStick;
        [System.NonSerialized] public StickTo stuck;

        [HideInInspector] public int index = -1;
    }
}
