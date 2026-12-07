// 出る器具(ソース・絞るレモン・塩・霧吹き・バーナー・醤油差し・やかん)。持てる物に付ける。触れて働くのは容器でなく、出てきた物。
// work = 出てきた物の VRC Contact Sender(道具の子の空。tag に合言葉。半径 1cm ほど)。出ている間だけ働く。食べ物の側は FoodCook のまま(ソース = Time、レモン・塩 = Count 1)
//   Use  Use を押している間 / Tilt 傾けている間(デスクトップの人は Use でも)
//   fall 0    = work の形のまま、その場で働く(バーナーの火。前に伸ばした形を書く)
//   fall 0.4  = spout から真下へ 40cm まで落ち、最初に当たった食べ物だけに効く(下の物・隣の物にはかからない。机・棚の下へも届かない)。デスクトップの人は見ている食べ物にかかる
// いつも働く器具(杵・鉄板)に、これは要らない。グラスに注ぐ・絞るのは DrinkBase。
// 通信・遅れて来た人への配り直し込み(出始め・出終わり・かかる相手が変わった時だけ送る)。FoodCook への配線はビルドと Play の時に自動
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.foodtool
{
    public enum PourWhen { Use, Tilt }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class FoodPour : UdonSharpBehaviour
    {
        [Tooltip("出る時。Use=押している間 / Tilt=傾けている間")]
        public PourWhen when = PourWhen.Use;
        [Tooltip("出てきた物(VRC Contact Sender の付いた、この道具の子)")]
        public GameObject work;
        [Tooltip("出る口。Tilt は、この物の +Y が下を向くほど傾いたと見る。空ならこの道具")]
        public Transform spout;
        [Tooltip("真下へ落ちる長さ(m)。0 = 落ちない")]
        public float fall = 0.4f;
        [Tooltip("Tilt: 立てた姿からこの角度(度)傾けると出る")]
        public float tiltDeg = 70f;

        [Header("出ている間の粒と音(ループ。空でよい)")]
        public ParticleSystem fx;
        public AudioSource sound;

        [HideInInspector] public FoodCook[] cooks;

        /// <summary>出ているか・かかっている食べ物(cooks の番号。-1 = 無し)</summary>
        [System.NonSerialized] public bool on;
        [System.NonSerialized] public int target = -1;

        private VRCPickup pickup;
        private bool inited, looping, pressed;

        void Start() { Init(); }

        private void Init()
        {
            if (inited) return;
            inited = true;
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (spout == null) spout = transform;
            if (cooks == null) cooks = new FoodCook[0];
            if (work != null) work.SetActive(false);
        }

        private bool Here() { return pickup != null && pickup.IsHeld && pickup.currentPlayer != null && pickup.currentPlayer.isLocal; }

        public override void OnPickup() { Init(); pressed = false; Loop(); }
        public override void OnPickupUseDown() { _Press(true); }
        public override void OnPickupUseUp() { _Press(false); }
        public override void OnDrop() { _Press(false); }

        /// <summary>Use を押した・離した(持っている人の手元)</summary>
        public void _Press(bool down) { Init(); pressed = down; Decide(); Loop(); }

        private void Loop()
        {
            if (looping) return;
            looping = true;
            SendCustomEventDelayedSeconds(nameof(_Tick), 0.1f);
        }

        // 持っている人の手元と、出ている間の全員
        public void _Tick()
        {
            looping = false;
            Decide();
            if (on) Place();
            if (on || Here()) Loop();
        }

        // 出すか・どれにかかるかは、持っている人だけが決める。持ったまま抜けた時は、次の持ち主が止める
        private void Decide()
        {
            bool here = Here();
            if (!here && !Networking.IsOwner(gameObject)) return;
            VRCPlayerApi me = Networking.LocalPlayer;
            bool desk = me != null && !me.IsUserInVR();
            bool want = here && ((pressed && (when == PourWhen.Use || desk)) || (when == PourWhen.Tilt && Vector3.Angle(spout.up, Vector3.up) > tiltDeg));
            int to = want && fall > 0f ? Under(me, desk) : -1;
            if (want == on && to == target) return;
            SyncPour(want, to);
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncPour), want, to);
        }

        private int Under(VRCPlayerApi me, bool desk)
        {
            RaycastHit hit;
            float best = fall;
            if (Physics.Raycast(spout.position, Vector3.down, out hit, fall, (1 << 0) | (1 << 11) | (1 << 17), QueryTriggerInteraction.Ignore)) best = hit.distance + 0.01f;
            int to = -1;
            for (int i = 0; i < cooks.Length; i++)
            {
                if (cooks[i] == null || !cooks[i].gameObject.activeInHierarchy) continue;
                float d = cooks[i]._Below(spout.position);
                if (d < 0f || d >= best) continue;
                best = d; to = i;
            }
            if (to >= 0 || !desk) return to;
            best = 999f;
            for (int i = 0; i < cooks.Length; i++)
            {
                if (cooks[i] == null || !cooks[i].gameObject.activeInHierarchy || !cooks[i]._Looked(me)) continue;
                float d = Vector3.Distance(cooks[i]._Center(), me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position);
                if (d >= best) continue;
                best = d; to = i;
            }
            return to;
        }

        // 出てきた物を、かかっている食べ物の上に置く
        private void Place()
        {
            if (work == null || fall <= 0f || target < 0 || target >= cooks.Length || cooks[target] == null) return;
            float d = cooks[target]._Below(spout.position);
            work.transform.position = d >= 0f ? spout.position + Vector3.down * (d + 0.003f) : cooks[target]._Center();
        }

        [NetworkCallable(20)]
        public void SyncPour(bool v, int to)
        {
            Init();
            bool again = to != target;
            on = v; target = to;
            if (work != null)
            {
                // 相手が変わったら、いったん切ってから次の食べ物で働かせる
                if (again && work.activeSelf) work.SetActive(false);
                Place();
                bool act = on && (fall <= 0f || target >= 0);
                if (work.activeSelf != act) work.SetActive(act);
            }
            if (fx != null && fx.isEmitting != on) { if (on) fx.Play(); else fx.Stop(); }
            if (sound != null && sound.isPlaying != on) { if (on) sound.Play(); else sound.Stop(); }
            if (on) Loop();
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す)。場所は StickTo が戻す</summary>
        public void _ToRest() { if (on && Networking.IsOwner(gameObject)) _Press(false); }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player != null && !player.isLocal) SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync() { if (on && Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncPour), on, target); }
    }
}
