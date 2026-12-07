// くっつく物(コップ・皿・おかず・お盆)。OsakiPickupSetup.SetupPickup で作った持てる物(VRC_Pickup・VRCObjectSync・kinematic)に足す。
// くっつき方(how)と合言葉(aikotoba)の組を上から順に試し、最初に届いた所へくっつく。どこにも届かなければ放した所のまま。
//   Normal  法線方向に吸着: 放した所の真下(相手の面の法線)へ下ろす。面の上のどこに載るかは放した所のまま(縁から出る分だけ内へ)
//   Gravity 重力方向に吸着: 真下の机・床へ下ろす(合言葉なし。Default・Environment・層17 の当たり)。お盆はこれ
//   Keep    相対位置を維持: 放した時の、相手から見た位置・向きをそのまま保つ(弁当のおかず・皿の料理)
//   Fixed   固定座標: 相手の真ん中に決まった形で載る(カップ→ソーサー用。お盆・弁当箱には使わない)。相手 1 つに 1 個まで
// 例: カップ = Fixed「ソーサー」→ Normal「お盆」→ Gravity / ソーサー・皿・コップ = Normal「お盆」→ Gravity(既定) / お盆 = Gravity
//     パン = Normal「お盆」だけ(机には吸着しない) / おかず・料理 = Keep「弁当箱」「皿」
// くっつくと「コトッ」と鳴る(全員に、その場所から)。
// くっついた物は相手と一緒に動く(料理 → 皿 → お盆 の重ねも)。通信・遅れて来た人への配り直し込み。番号と配線はビルドと Play の時に自動(StickSceneStep)。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.stick
{
    public enum StickHow { Normal, Gravity, Keep, Fixed }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class StickTo : UdonSharpBehaviour
    {
        [Tooltip("くっつき方。上から順に試す。Normal=法線方向に吸着 / Gravity=重力方向に吸着(お盆→机) / Keep=相対位置を維持 / Fixed=固定座標(カップ→ソーサー)")]
        public StickHow[] how = new StickHow[] { StickHow.Normal, StickHow.Gravity };
        [Tooltip("くっつかれる物(StickBase)の合言葉。how と同じ順。Gravity の所は空でよい")]
        public string[] aikotoba = new string[] { "お盆", "" };
        [Tooltip("吸着する時に立てる(水平の向きだけ残す)。寝かせて置く物(レンゲ・箸)は外す=放した角度のまま下ろす")]
        public bool stand = true;
        [Tooltip("重力方向: 底からこの深さ(m)までの面に下りる")]
        public float reach = 0.30f;
        [Tooltip("重力方向: 下りる先の層。既定 = Default・Environment・Walkthrough(17)")]
        public LayerMask surfaceMask = (1 << 0) | (1 << 11) | (1 << 17);
        [Tooltip("トング・箸(FoodTool)でつまめる")]
        public bool tongs;
        [Tooltip("くっついた時の音。空なら「コトッ」")]
        public AudioClip sound;
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("最初から載っている相手(レンゲの載ったお盆など)。空でよい")]
        public StickBase startOn;

        [HideInInspector] public StickHub hub;
        [HideInInspector] public int index = -1;
        [HideInInspector] public Vector3 boxCenter;
        [HideInInspector] public Vector3 boxHalf;

        /// <summary>今くっついている StickBase の番号。-1 = どこにも付いていない</summary>
        [System.NonSerialized] public int riding = -1;
        [System.NonSerialized] public Vector3 ridePos;
        [System.NonSerialized] public Quaternion rideRot = Quaternion.identity;

        private VRCPickup pickup;
        private bool inited;
        private bool changed;
        private Vector3 homePos, startPos;
        private Quaternion startRot = Quaternion.identity;

        // hub が始まる時に呼ぶ
        public void _Init()
        {
            if (inited || hub == null) return;
            inited = true;
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            homePos = transform.position;
            if (startOn == null || startOn.index < 0) return;
            Transform b = startOn.transform;
            Quaternion inv = Quaternion.Inverse(b.rotation);
            startPos = inv * (transform.position - b.position);
            startRot = inv * transform.rotation;
            if (!changed && !_IsHeld()) Apply(startOn.index, startPos, startRot);
        }

        public bool _IsHeld() { return pickup != null && pickup.IsHeld; }

        public override void OnPickup()
        {
            _Init();
            if (riding >= 0) _Send(-1, Vector3.zero, Quaternion.identity);
        }

        public override void OnDrop()
        {
            // 放した直後の 1 フレームは VRChat が手の位置を書くので、次のフレームで置く
            SendCustomEventDelayedFrames(nameof(_Place), 1);
        }

        /// <summary>今の位置・向きで、くっつく先を探して置く(他の U# から呼んでもよい。持ち主の手元だけで動く)</summary>
        public void _Place()
        {
            _Init();
            if (hub == null || !Networking.IsOwner(gameObject) || _IsHeld()) return;
            for (int i = 0; i < how.Length; i++)
            {
                if (how[i] == StickHow.Gravity)
                {
                    if (!_Fall()) continue;
                    if (riding >= 0) _Send(-1, Vector3.zero, Quaternion.identity);
                    Koto();
                    return;
                }
                string word = aikotoba != null && i < aikotoba.Length ? aikotoba[i] : "";
                if (string.IsNullOrEmpty(word)) continue;
                int b = hub._Find(this, word, how[i]);
                if (b < 0) continue;
                _Send(b, hub.foundPos, hub.foundRot);
                Koto();
                return;
            }
            // どこにも届かない: 放した所のまま(トングから放した時は先から離す)
            if (riding >= 0) _Send(-1, Vector3.zero, Quaternion.identity);
        }

        private void Koto()
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(PlayKoto), transform.position);
        }

        [NetworkCallable(20)]
        public void PlayKoto(Vector3 at)
        {
            if (hub != null) hub._Koto(sound, volume, at);
        }

        /// <summary>トング・箸の先(StickBase の番号 b)へ、今の相対位置のまま付ける。誰の手元からでも呼べる</summary>
        public void _Grab(int b)
        {
            if (hub == null || b < 0 || b >= hub.bases.Length) return;
            Transform t = hub.bases[b].transform;
            Quaternion inv = Quaternion.Inverse(t.rotation);
            Vector3 p = inv * (transform.position - t.position);
            Quaternion r = inv * transform.rotation;
            if (Networking.IsOwner(gameObject)) RequestGrab(b, p, r);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestGrab), b, p, r);
        }

        [NetworkCallable(20)]
        public void RequestGrab(int b, Vector3 p, Quaternion r)
        {
            _Init();
            if (Networking.IsOwner(gameObject) && !_IsHeld() && b >= 0) _Send(b, p, r);
        }

        /// <summary>トング・箸の先 b から放す。手で放した時と同じ順でくっつく先を探す。誰の手元からでも呼べる</summary>
        public void _Release(int b)
        {
            if (Networking.IsOwner(gameObject)) RequestRelease(b, transform.position, transform.rotation);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestRelease), b, transform.position, transform.rotation);
        }

        [NetworkCallable(20)]
        public void RequestRelease(int b, Vector3 pos, Quaternion rot)
        {
            _Init();
            if (!Networking.IsOwner(gameObject) || _IsHeld() || riding != b) return;
            transform.SetPositionAndRotation(pos, rot);
            _Place();
        }

        /// <summary>向き r の時の、位置から法線 n の方向に測った一番低い所(負の値)</summary>
        public float _Lowest(Quaternion r, Vector3 n)
        {
            return Vector3.Dot(r * boxCenter, n)
                - Mathf.Abs(Vector3.Dot(r * Vector3.right, n)) * boxHalf.x
                - Mathf.Abs(Vector3.Dot(r * Vector3.up, n)) * boxHalf.y
                - Mathf.Abs(Vector3.Dot(r * Vector3.forward, n)) * boxHalf.z;
        }

        /// <summary>up に対して立てた向き(水平の向きだけ残す)。stand が外れていれば元のまま</summary>
        public Quaternion _Upright(Quaternion r, Vector3 up)
        {
            if (!stand) return r;
            Vector3 f = Vector3.ProjectOnPlane(r * Vector3.forward, up);
            if (f.sqrMagnitude < 0.01f) f = Vector3.Cross(r * Vector3.right, up);
            return Quaternion.LookRotation(f, up);
        }

        private bool _Fall()
        {
            Quaternion r = _Upright(transform.rotation, Vector3.up);
            Vector3 center = transform.position + transform.rotation * boxCenter;
            float foot = transform.position.y + _Lowest(transform.rotation, Vector3.up);
            Vector3 from = new Vector3(center.x, foot + 0.05f, center.z);
            float left = reach + 0.05f;
            RaycastHit hit;
            // 自分の子の当たり(盆の上の床など)は飛ばして、その下を探す
            for (int i = 0; ; i++)
            {
                if (i >= 8 || left <= 0f) return false;
                if (!Physics.Raycast(from, Vector3.down, out hit, left, surfaceMask, QueryTriggerInteraction.Ignore)) return false;
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform)) break;
                float step = hit.distance + 0.001f;
                from += Vector3.down * step;
                left -= step;
            }
            Vector3 p = center - r * boxCenter;
            p.y = hit.point.y - _Lowest(r, Vector3.up);
            transform.SetPositionAndRotation(p, r);
            return true;
        }

        private void _Send(int b, Vector3 p, Quaternion r)
        {
            if (!Apply(b, p, r)) return;
            changed = true;
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncRide), b, p, r);
        }

        [NetworkCallable(20)]
        public void SyncRide(int b, Vector3 p, Quaternion r)
        {
            _Init();
            if (Apply(b, p, r)) changed = true;
        }

        private bool Apply(int b, Vector3 p, Quaternion r)
        {
            if (hub == null || b < -1 || b >= hub.bases.Length) return false;
            if (b >= 0 && hub._Loops(index, b)) return false;
            riding = b; ridePos = p; rideRot = r;
            hub._SetRide(index, b >= 0);
            return true;
        }

        /// <summary>他の仕掛け(片付けのボタンの Respawn など)が動かした時に hub が呼ぶ。元の場所へ戻ったなら最初の相手に載せ直す</summary>
        public void _Moved()
        {
            if (startOn != null && startOn.index >= 0 && (transform.position - homePos).sqrMagnitude < 0.0004f) _Send(startOn.index, startPos, startRot);
            else _Send(-1, Vector3.zero, Quaternion.identity);
        }

        // 遅れて来た人へ: 物の持ち主が数秒後に配り直す(最初のままの物は配らない)
        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (!changed || player == null || player.isLocal || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync()
        {
            if (Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncRide), riding, ridePos, rideRot);
        }
    }
}
