// 放すと真下の面へピタッと下りて、立てて置かれる(コップ・瓶・パン・小物)。KomugiNoShippo から(ぱん官能 KomugiNoShippo #72)。
// 付け方: OsakiPickupSetup.SetupPickup で作った持てる物(VRC_Pickup・VRCObjectSync・kinematic・層 13)に、このコンポーネントを足すだけ。
// 動き: 放した人(Owner)の手元で、物の底から真下へ reach m 以内の面を探し、見つかればその 2mm 上へ置いて向きを水平の回転だけにする。
//       位置は VRCObjectSync が全員へ配る(この部品は通信しない)。面が無ければ放した所に浮いたまま(kinematic のまま)。
// 面: Default・Environment・Walkthrough(17) のトリガーでないコライダー。人を止めたくない机・棚は、天板に合わせた
//     見えない BoxCollider を層 17(Walkthrough)で置く(人はすり抜け、物だけ載る)。
// 寝かせて置く物(煙草・ペン等)には付けない(必ず立てる)。
// 自分の子のコライダー(盆の上の床など)は面にしない(飛ばしてその下を探す)。
// ギミックリセット(vpm.reset)では、持ち主の手元で手から離して VRCObjectSync の初めの位置へ戻す(_ToRest)。
//   同じ物に _ToRest を持つ大崎商会の U# が他にあれば、そちらが戻す(リセットはこの部品を呼ばない)。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;

namespace com.osakishokai.vpm.settledrop
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class OsakiSettleDrop : UdonSharpBehaviour
    {
        [Tooltip("放した時の底から、この深さ(m)までの面に下りる")]
        public float reach = 0.30f;
        [Tooltip("下りる先にする層。既定 = Default・Environment・Walkthrough(17)")]
        public LayerMask surfaceMask = (1 << 0) | (1 << 11) | (1 << 17);

        private const float Gap = 0.002f;
        private float bottom;

        void Start()
        {
            // 置かれた姿(立てた姿)の、Transform の位置から見た見た目の底の深さ。pivot が底なら 0
            // 形のある物だけ見る(注ぐ粒の ParticleSystemRenderer は止まっていると bounds が原点の 0 になり、底を世界の y=0 と取り違える)
            float minY = transform.position.y;
            MeshRenderer[] ms = GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].enabled) minY = Mathf.Min(minY, ms[i].bounds.min.y);
            SkinnedMeshRenderer[] ss = GetComponentsInChildren<SkinnedMeshRenderer>();
            for (int i = 0; i < ss.Length; i++) if (ss[i] != null && ss[i].enabled) minY = Mathf.Min(minY, ss[i].bounds.min.y);
            bottom = transform.position.y - minY;
        }

        public override void OnDrop()
        {
            // 放した直後の 1 フレームは VRChat が手の位置を書くので、次のフレームで置く
            SendCustomEventDelayedFrames(nameof(_Settle), 1);
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)。持ち主だけが戻す</summary>
        public void _ToRest()
        {
            if (!Networking.IsOwner(gameObject)) return;
            VRCPickup pu = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pu != null && pu.IsHeld) pu.Drop();
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }

        public void _Settle()
        {
            if (!Networking.IsOwner(gameObject)) return;
            VRCPickup pu = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pu != null && pu.IsHeld) return;
            Vector3 foot = transform.position + Vector3.down * bottom;
            Vector3 from = foot + Vector3.up * 0.05f;
            float left = reach + 0.05f;
            RaycastHit hit;
            // 自分の子のコライダー(盆・皿の上に物が載る床など)に当たったら、その少し下から探し直す
            for (int i = 0; ; i++)
            {
                if (i >= 8 || left <= 0f) return;
                if (!Physics.Raycast(from, Vector3.down, out hit, left, surfaceMask, QueryTriggerInteraction.Ignore)) return;
                if (!hit.collider.transform.IsChildOf(transform)) break;
                float step = hit.distance + 0.001f;
                from += Vector3.down * step;
                left -= step;
            }
            // 面からわずかに浮かせて置く。底がちょうど面に重なると、両面で描く器(DrinkBase のグラス・瓶)の底が卓とちらつく(kaizen #2505)
            transform.SetPositionAndRotation(hit.point + Vector3.up * (bottom + Gap), Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0f));
        }
    }
}
