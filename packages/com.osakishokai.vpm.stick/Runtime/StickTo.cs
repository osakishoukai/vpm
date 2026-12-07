// くっつく物(コップ・皿・おかず・お盆)。持てる物(VRC_Pickup・kinematic)に足す。
// くっつき方(how)と合言葉(aikotoba)の組を上から順に試し、最初に届いた所へくっつく。どこにも届かなければ放した所のまま。
//   Normal  法線方向に吸着: 放した所の真下(相手の面の法線)へ下ろす。面の上のどこに載るかは放した所のまま(縁から出る分だけ内へ)
//   Gravity 重力方向に吸着: 真下の机・床へ下ろす(合言葉なし。Default・Environment・層17 の当たり)。お盆はこれ
//   Keep    相対位置を維持: 放した時の、相手から見た位置・向きをそのまま保つ(弁当のおかず・皿の料理)
//   Follow  放した人に付いて来る: 放した時の相対位置のまま、少し遅れてふんわり(合言葉なし。Gravity の後に書く)。デスクトップの人は G で真下へ下ろす
//   Fixed   固定座標: 相手の真ん中に決まった形で載る(カップ→ソーサー用。お盆・弁当箱には使わない)。相手 1 つに 1 個まで
// 例: カップ = Fixed「ソーサー」→ Normal「お盆」→ Gravity / ソーサー・皿・コップ = Normal「お盆」→ Gravity(既定) / お盆 = Gravity(手を離しても付いて来るお盆は Gravity → Follow)
//     パン = Normal「お盆」+ Keep「トング」(トングでつまめる。机には吸着しない) / おかず・料理 = Keep「弁当箱」「皿」
// 身に着ける物(wear): 持って Use で、45cm 以内の一番近い人の骨(頭・左右の手・胸。自分でも他の人でも)に、その時の相対位置のまま付く。
//   外すのは、誰かが掴む・着けられた人がリスポーンする・抜ける(元の場所へ戻る)。Follow と wear は VRCObjectSync の無い物だけ
// 宙に浮いたままの物は floatSeconds で片付き、投げ捨てた物も片付く(どちらも載っている物ごと)。
// くっつくと「コトッ」と鳴る(全員に、その場所から)。
// VRCObjectSync は要らない(ぱん「くっつくコンポーネントあるならvrcobjectsyncいらないでしょ」)。親(無し・StickBase・人の手)と、親から見た位置・向きを、
//   変わった時だけイベントで送る。決めるのは最後に触った人(抜けたら master)。VRCObjectSync が付いた物では、それに任せて載せ替えだけを送る。
//   VRCObjectSync の無い物を他の U# から動かす時は _MoveTo・元へ戻す時は _Respawn を呼ぶ(transform を直に書いても他の人に伝わらない)
// くっついた物は相手と一緒に動く(料理 → 皿 → お盆 の重ねも)。通信・遅れて来た人への配り直し込み。番号と配線はビルドと Play の時に自動(StickSceneStep)。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.stick
{
    public enum StickHow { Normal, Gravity, Keep, Fixed, Follow }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class StickTo : UdonSharpBehaviour
    {
        [Tooltip("くっつき方。上から順に試す。Normal=法線方向に吸着 / Gravity=重力方向に吸着(お盆→机) / Keep=相対位置を維持 / Fixed=固定座標(カップ→ソーサー) / Follow=放した人に付いて来る")]
        public StickHow[] how = new StickHow[] { StickHow.Normal, StickHow.Gravity };
        [Tooltip("くっつかれる物(StickBase)の合言葉。how と同じ順。Gravity の所は空でよい")]
        public string[] aikotoba = new string[] { "お盆", "" };
        [Tooltip("吸着する時に立てる(水平の向きだけ残す)。寝かせて置く物(レンゲ・箸)は外す=放した角度のまま下ろす")]
        public bool stand = true;
        [Tooltip("重力方向: 底からこの深さ(m)までの面に下りる")]
        public float reach = 0.30f;
        [Tooltip("重力方向: 下りる先の層。既定 = Default・Environment・Walkthrough(17)")]
        public LayerMask surfaceMask = (1 << 0) | (1 << 11) | (1 << 17);
        [Tooltip("くっついた時の音。空なら「コトッ」")]
        public AudioClip sound;
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("食べて消えた後、この秒数で元の場所へ戻る(0 = 片付けの _Respawn まで戻らない)")]
        public float refillSeconds = 0f;
        [Tooltip("宙に浮いたままこの秒数で、載っている物ごと元の場所へ片付く(0 = 片付けない)。机に置いた物・くっついた物・持っている物は片付けない")]
        public float floatSeconds = 180f;
        [Tooltip("投げ捨てると片付く(飛んで消え、載っている物ごと元の場所へ)")]
        public bool toss = true;
        [Tooltip("投げた時の音。空なら「ボヨヨン」")]
        public AudioClip tossSound;
        [Tooltip("身に着ける物。持って Use で近くの人の骨に付く(投げ捨ては無し・オートホールドは Yes のまま)")]
        public bool wear;
        [Tooltip("Follow: 追いつく速さ(0 = ぴったり)")]
        public float followSpeed = 6f;
        [Tooltip("片付いた時に _OnTidy を呼ぶ U#(器の中身を空に戻すなど)。空でよい")]
        public UdonSharpBehaviour[] onTidy;
        [Tooltip("最初から載っている相手(レンゲの載ったお盆など)。空でよい")]
        public StickBase startOn;
        [Tooltip("最初は隠れている(FoodCook の becomes で出て来る物)。食べる・片付けると、また隠れる")]
        public bool startGone;

        [HideInInspector] public StickHub hub;
        [HideInInspector] public int index = -1;
        [HideInInspector] public Vector3 boxCenter;
        [HideInInspector] public Vector3 boxHalf;

        /// <summary>今の親。0〜 = StickBase の番号、-1 = 無し(宙に浮いている。ridePos・rideRot は world)、-2 = 食べて消えた、-3 = 机に置いてある、-4 = 投げられて飛んでいる、-100 以下 = 人(HandCode)</summary>
        [System.NonSerialized] public int riding = -1;
        [System.NonSerialized] public Vector3 ridePos;
        [System.NonSerialized] public Quaternion rideRot = Quaternion.identity;

        /// <summary>手でもトングでも取れない(FoodCook の、まだ液の卵など)。_Lock で変える</summary>
        [System.NonSerialized] public bool locked;

        public const int Gone = -2, Desk = -3, Fly = -4;

        private VRCPickup pickup;
        private VRCObjectSync objectSync;
        private bool inited;
        private bool changed;
        private int actor = -1;      // 最後に触った人(VRCObjectSync の無い物)
        private float actedAt = -100f;
        private bool quiet;          // 取られて手から外れた。置かない
        private bool holding;        // 手元の見回りが回っている
        private Vector3 scale0, easePos;
        private Quaternion homeRot, easeRot;
        private float shrinkAt = -1f;
        private Vector3 homePos, startPos;
        private Quaternion startRot = Quaternion.identity;

        // hub が始まる時に呼ぶ
        public void _Init()
        {
            if (inited || hub == null) return;
            inited = true;
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            objectSync = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            homePos = transform.position;
            homeRot = transform.rotation;
            scale0 = transform.localScale;
            if (startGone && !changed) Apply(Gone, homePos, homeRot);
            if (startGone || startOn == null || startOn.index < 0) return;
            Transform b = startOn.transform;
            Quaternion inv = Quaternion.Inverse(b.rotation);
            startPos = inv * (transform.position - b.position);
            startRot = inv * transform.rotation;
            if (!changed && !_IsHeld()) Apply(startOn.index, startPos, startRot);
        }

        /// <summary>誰かが手に持っているか</summary>
        public bool _IsHeld() { return (riding <= -100 && Side() < Follower) || (pickup != null && pickup.IsHeld); }

        /// <summary>この人の手にあるか</summary>
        public bool _HeldHere() { return pickup != null && pickup.IsHeld && pickup.currentPlayer != null && pickup.currentPlayer.isLocal; }

        /// <summary>この物の今の状態を決めるのは自分か</summary>
        public bool _Mine()
        {
            if (objectSync != null) return Networking.IsOwner(gameObject);
            VRCPlayerApi a = actor < 0 ? null : VRCPlayerApi.GetPlayerById(actor);
            return Utilities.IsValid(a) ? a.isLocal : Networking.IsMaster;
        }

        private void Act()
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me != null) actor = me.playerId;
            actedAt = Time.time;
        }

        public override void OnPickup()
        {
            _Init();
            quiet = false;
            heldAt = Time.time;
            if (toss && !swinging)
            {
                if (swing == null) { swing = new Vector3[N]; swingAt = new float[N]; }
                swingN = 0; swinging = true;
                SendCustomEventDelayedFrames(nameof(_Swing), 1);
            }
            if (objectSync != null)
            {
                if (riding != -1) _Send(-1, transform.position, transform.rotation);
                return;
            }
            Act();
            SendHand();
            if (holding) return;
            holding = true;
            SendCustomEventDelayedSeconds(nameof(_HoldTick), 0.2f);
        }

        // ---- 人を親にする(VRCObjectSync の無い物)。playerId と 16 通りの場所。4=付いて来る 5〜8=身に着けた(頭・左手・右手・胸)。0=左手 1=右手 2=体(骨の無いアバター) 3=頭(デスクトップ。持った物は手でなく視線に付く)
        private const int Follower = 4, Worn = 5;
        private int Side() { return (-riding - 100) % 16; }
        private HumanBodyBones WornBone(int side) { return side == 5 ? HumanBodyBones.Head : side == 6 ? HumanBodyBones.LeftHand : side == 7 ? HumanBodyBones.RightHand : HumanBodyBones.Chest; }

        /// <summary>その人が身に着けているか</summary>
        public bool _WornBy(int playerId) { return riding <= -100 && Side() >= Worn && (-riding - 100) / 16 == playerId; }
        /// <summary>その人に付いて来ているか</summary>
        public bool _Follows(int playerId) { return riding <= -100 && Side() == Follower && (-riding - 100) / 16 == playerId; }

        public override void OnPickupUseDown() { if (wear) _Wear(); }

        /// <summary>身に着ける: 近くの全員の骨から、45cm 以内で一番近い物へ(持っている手は除く)。持っている人の手元で呼ぶ</summary>
        public void _Wear()
        {
            _Init();
            VRCPlayerApi me = Networking.LocalPlayer;
            if (hub == null || objectSync != null || me == null) return;
            VRCPlayerApi[] all = VRCPlayerApi.GetPlayers(new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()]);
            Vector3 at = transform.position + transform.rotation * boxCenter;
            int hand = !_HeldHere() ? -1 : pickup.currentHand == VRC_Pickup.PickupHand.Left ? 6 : 7;
            float best = 0.45f;
            int code = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (!Utilities.IsValid(all[i])) continue;
                for (int s = Worn; s <= 8; s++)
                {
                    if (all[i].isLocal && s == hand) continue;
                    Vector3 b = all[i].GetBonePosition(WornBone(s));
                    float d = Vector3.Distance(b, at);
                    if (b == Vector3.zero || d >= best) continue;
                    best = d; code = HandCode(all[i].playerId, s);
                }
            }
            if (code == 0) return;
            _Hand(code);
            Quaternion inv = Quaternion.Inverse(handRot);
            Vector3 p = inv * (transform.position - handPos);
            Quaternion r = inv * transform.rotation;
            if (_HeldHere()) { quiet = true; pickup.Drop(); }
            Act();
            _Send(code, p, r);
            Koto();
        }

        /// <summary>Follow で付いて来ている物を、真下の机・床へ下ろす(デスクトップの G。hub が呼ぶ)</summary>
        public void _PutDown()
        {
            Act();
            if (_Fall(1.5f)) Landed();
        }

        private int HandCode(int playerId, int side) { return -(100 + playerId * 16 + side); }

        /// <summary>手の親の位置・向きを handPos・handRot へ。その人がいなければ false</summary>
        [System.NonSerialized] public Vector3 handPos;
        [System.NonSerialized] public Quaternion handRot;
        public bool _Hand(int code)
        {
            int k = -code - 100;
            VRCPlayerApi p = VRCPlayerApi.GetPlayerById(k / 16);
            if (!Utilities.IsValid(p)) return false;
            int side = k % 16;
            if (side == Follower)
            {
                handPos = p.GetPosition(); handRot = Quaternion.Euler(0f, p.GetRotation().eulerAngles.y, 0f);
                return true;
            }
            if (side != 2)
            {
                HumanBodyBones b = side >= Worn ? WornBone(side) : side == 0 ? HumanBodyBones.LeftHand : side == 1 ? HumanBodyBones.RightHand : HumanBodyBones.Head;
                handPos = p.GetBonePosition(b);
                handRot = p.GetBoneRotation(b);
                if (handPos != Vector3.zero) return true;
                VRCPlayerApi.TrackingData d = p.GetTrackingData(side == 0 || side == 6 ? VRCPlayerApi.TrackingDataType.LeftHand : side == 1 || side == 7 ? VRCPlayerApi.TrackingDataType.RightHand : VRCPlayerApi.TrackingDataType.Head);
                handPos = d.position; handRot = d.rotation;
                return true;
            }
            handPos = p.GetPosition(); handRot = p.GetRotation();
            return true;
        }

        private void SendHand()
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null) return;
            int side = !me.IsUserInVR() ? 3 : pickup != null && pickup.currentHand == VRC_Pickup.PickupHand.Left ? 0 : 1;
            if (me.GetBonePosition(side == 0 ? HumanBodyBones.LeftHand : side == 1 ? HumanBodyBones.RightHand : HumanBodyBones.Head) == Vector3.zero) side = 2;
            int code = HandCode(me.playerId, side);
            _Hand(code);
            Quaternion inv = Quaternion.Inverse(handRot);
            Vector3 p = inv * (transform.position - handPos);
            Quaternion r = inv * transform.rotation;
            // 手の中の位置が変わっていなければ送らない
            if (riding == code && (p - ridePos).sqrMagnitude < 0.0001f && Quaternion.Angle(r, rideRot) < 4f) return;
            _Send(code, p, r);
        }

        // 持っている間、手の中の位置が変わったら(引き寄せ・持ち替え・デスクトップの回転)送り直す
        public void _HoldTick()
        {
            if (!_HeldHere() || !_Mine()) { holding = false; return; }
            SendHand();
            SendCustomEventDelayedSeconds(nameof(_HoldTick), 0.2f);
        }

        public override void OnDrop()
        {
            if (quiet || !_Mine()) return;
            if (toss && swing != null)
            {
                Vector3 v = SwingVelocity();
                if (v.magnitude >= TossSpeed)
                {
                    SendCustomNetworkEvent(NetworkEventTarget.All, nameof(SyncToss), transform.position, transform.rotation, v);
                    return;
                }
            }
            // 放した直後の 1 フレームは VRChat が手の位置を書くので、次のフレームで置く
            SendCustomEventDelayedFrames(nameof(_Place), 1);
        }

        /// <summary>今の位置・向きで、くっつく先を探して置く(他の U# から呼んでもよい。持ち主の手元だけで動く)</summary>
        public void _Place()
        {
            _Init();
            if (hub == null || !_Mine() || (pickup != null && pickup.IsHeld) || riding == Gone || riding == Fly) return;
            for (int i = 0; i < how.Length; i++)
            {
                if (how[i] == StickHow.Gravity)
                {
                    if (!_Fall(reach)) continue;
                    Landed();
                    return;
                }
                if (how[i] == StickHow.Follow)
                {
                    VRCPlayerApi me = Networking.LocalPlayer;
                    if (orphan || objectSync != null || me == null) continue;
                    int code = HandCode(me.playerId, Follower);
                    _Hand(code);
                    Quaternion up = _Upright(transform.rotation, Vector3.up), hi = Quaternion.Inverse(handRot);
                    _Send(code, hi * (transform.position + transform.rotation * boxCenter - up * boxCenter - handPos), hi * up);
                    return;
                }
                string word = aikotoba != null && i < aikotoba.Length ? aikotoba[i] : "";
                if (string.IsNullOrEmpty(word)) continue;
                int b = hub._Find(this, word, how[i]);
                if (b < 0) continue;
                _Send(b, hub.foundPos, hub.foundRot);
                Koto();
                StickBase on = hub.bases[b];
                if (on.onStick != null) { on.stuck = this; on.onStick.SendCustomEvent("_OnStick"); }
                return;
            }
            // どこにも届かない: 放した所のまま(トングから放した時は先から離す)
            if (objectSync == null || riding != -1) _Send(-1, transform.position, transform.rotation);
        }

        private void Landed()
        {
            if (landed >= 0)
            {
                // 動く台(ワゴン)に下りた: 下りた所のまま付いて行く
                Transform t = hub.bases[landed].transform;
                Quaternion inv = Quaternion.Inverse(t.rotation);
                _Send(landed, inv * (transform.position - t.position), inv * transform.rotation);
            }
            else _Send(Desk, transform.position, transform.rotation);
            Koto();
        }

        /// <summary>今ここで放したら、くっつく相手(机も)があるか。動かさない</summary>
        public bool _Reaches()
        {
            _Init();
            if (hub == null) return false;
            for (int i = 0; i < how.Length; i++)
            {
                if (how[i] == StickHow.Follow) continue;
                if (how[i] == StickHow.Gravity)
                {
                    Vector3 p = transform.position;
                    Quaternion r = transform.rotation;
                    bool ok = _Fall(reach);
                    transform.SetPositionAndRotation(p, r);
                    if (ok) return true;
                }
                else if (aikotoba != null && i < aikotoba.Length && !string.IsNullOrEmpty(aikotoba[i]) && hub._Find(this, aikotoba[i], how[i]) >= 0) return true;
            }
            return false;
        }

        /// <summary>手でもトングでも取れなくする・戻す(各自の手元で呼ぶ)</summary>
        public void _Lock(bool on)
        {
            _Init();
            locked = on;
            if (pickup != null && riding != Gone) pickup.pickupable = !on;
        }

        /// <summary>その位置・向きへ動かして、置いてある事にする(片付け・料理の仕掛けから。1 人の手元で呼ぶ)</summary>
        public void _MoveTo(Vector3 pos, Quaternion rot)
        {
            _Init();
            if (objectSync != null && !Networking.IsOwner(gameObject)) return;
            if (_HeldHere()) { quiet = true; pickup.Drop(); }
            Act();
            transform.SetPositionAndRotation(pos, rot);
            _Send(Desk, pos, rot);
        }

        /// <summary>元の場所(最初から載っていた物はその相手)へ戻す。食べて消えた物も戻る(片付けのボタンから。1 人の手元で呼ぶ)</summary>
        public void _Respawn()
        {
            _Init();
            if (objectSync != null && !Networking.IsOwner(gameObject)) { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestRespawn)); return; }
            if (startGone) { Act(); _Send(Gone, transform.position, transform.rotation); return; }
            _MoveTo(homePos, homeRot);
            Tidied();
            if (startOn != null && startOn.index >= 0 && _Mine()) _Send(startOn.index, startPos, startRot);
        }

        private void Tidied()
        {
            if (onTidy != null) for (int i = 0; i < onTidy.Length; i++) if (onTidy[i] != null) onTidy[i].SendCustomEvent("_OnTidy");
        }

        /// <summary>隠れている物(startGone・食べた後)をそこへ出し、手で放した時と同じにくっつく先を探す。1 人の手元で呼ぶ</summary>
        public void _Appear(Vector3 pos, Quaternion rot)
        {
            _Init();
            if (hub == null || riding != Gone || (objectSync != null && !Networking.IsOwner(gameObject))) return;
            Act();
            transform.SetPositionAndRotation(pos, rot);
            _Send(-1, pos, rot);
            Tidied();
            _Place();
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す。もう元の場所なら何もしない)</summary>
        public void _ToRest()
        {
            _Init();
            if (hub == null || !_Mine()) return;
            if (startGone) { if (riding != Gone) _Respawn(); return; }
            bool on = startOn != null && startOn.index >= 0;
            bool home = !_IsHeld() && (on ? riding == startOn.index && (ridePos - startPos).sqrMagnitude < 0.000001f && Quaternion.Angle(rideRot, startRot) < 1f
                : (riding == -1 || riding == Desk) && (transform.position - homePos).sqrMagnitude < 0.000001f && Quaternion.Angle(transform.rotation, homeRot) < 1f);
            if (!home) _Respawn();
        }

        [NetworkCallable(10)]
        public void RequestRespawn() { if (Networking.IsOwner(gameObject)) _Respawn(); }

        /// <summary>食べる: 縮んで消える。refillSeconds で戻る。誰の手元からでも呼べる</summary>
        public void _Eat()
        {
            _Init();
            if (objectSync != null && !Networking.IsOwner(gameObject)) { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestEat)); return; }
            Act();
            RequestEat();
        }

        [NetworkCallable(20)]
        public void RequestEat()
        {
            _Init();
            if (!_Mine() || riding == Gone) return;
            _Send(Gone, transform.position, transform.rotation);
        }

        private float restAt;
        private Vector3 restPos;
        /// <summary>浮いた物の片付けの見回り(hub が 5 秒ごとに呼ぶ)</summary>
        public void _Tidy()
        {
            Vector3 p = transform.position;
            if (_IsHeld() || riding != -1 || (p - restPos).sqrMagnitude > 0.0001f || (p - homePos).sqrMagnitude < 0.0001f)
            {
                restPos = p; restAt = Time.time;
                return;
            }
            if (Time.time - restAt >= floatSeconds && _Mine()) hub._TidyTree(index);
        }

        // ---- 投げ捨て。測るのは、手から物へ向かって 25cm 先の点の、体から見た速さ(小さい物もお盆と同じ振り方で投げられる)
        private const float TossSpeed = 2.5f, TossLook = 0.2f, TossSpan = 0.05f, FlySeconds = 2.5f;
        private const int N = 40;
        private Vector3[] swing;
        private float[] swingAt;
        private int swingN;
        private bool swinging;
        private float heldAt, flyAt;
        private Vector3 flyVel, flyPos;
        private Quaternion flyRot;

        public void _Swing()
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null || !_HeldHere()) { swinging = false; return; }
            SendCustomEventDelayedFrames(nameof(_Swing), 1);
            Vector3 hand = me.GetTrackingData(pickup.currentHand == VRC_Pickup.PickupHand.Left ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand).position;
            Vector3 d = transform.position + transform.rotation * boxCenter - hand;
            if (d.magnitude < 0.25f) d = d.normalized * 0.25f;
            swing[swingN % N] = Quaternion.Inverse(me.GetRotation()) * (hand + d - me.GetPosition());
            swingAt[swingN % N] = Time.time;
            swingN++;
        }

        // 放す前 0.2 秒で一番速かった所の速さ(world の向き)
        private Vector3 SwingVelocity()
        {
            Vector3 best = Vector3.zero;
            for (int a = swingN - 1; a > 0 && a > swingN - N; a--)
            {
                float ta = swingAt[a % N];
                if (Time.time - ta > TossLook) break;
                for (int b = a - 1; b >= 0 && b > swingN - N; b--)
                {
                    float dt = ta - swingAt[b % N];
                    if (swingAt[b % N] - heldAt < 0.4f) break;   // 取った直後は、物が手へ寄る動きを数えない
                    if (dt < TossSpan) continue;
                    Vector3 v = (swing[a % N] - swing[b % N]) / dt;
                    if (v.sqrMagnitude > best.sqrMagnitude) best = v;
                    break;
                }
            }
            return Networking.LocalPlayer.GetRotation() * best;
        }

        [NetworkCallable(10)]
        public void SyncToss(Vector3 p, Quaternion r, Vector3 v)
        {
            _Init();
            VRCPlayerApi from = NetworkCalling.CallingPlayer;
            if (Utilities.IsValid(from))
            {
                if (!from.isLocal && _HeldHere()) return;
                actor = from.playerId;
            }
            Apply(Fly, p, r);
            changed = true;
            flyAt = Time.time; flyVel = v; flyPos = p; flyRot = r;
            if (hub != null) hub._Koto(tossSound != null ? tossSound : hub.boyon, volume, p);
            _FlyTick();
        }

        // 何にも当たらず、重力で落ちて、2.5 秒で片付く
        public void _FlyTick()
        {
            if (riding != Fly) return;
            float t = Time.time - flyAt;
            if (t > FlySeconds)
            {
                if (_Mine()) hub._TidyTree(index);
                else if (t < FlySeconds + 5f) SendCustomEventDelayedSeconds(nameof(_FlyTick), 1f);
                return;
            }
            SendCustomEventDelayedFrames(nameof(_FlyTick), 1);
            if (objectSync != null && !Networking.IsOwner(gameObject)) return;
            transform.SetPositionAndRotation(flyPos + flyVel * t + Vector3.down * (4.9f * t * t), Quaternion.Euler(150f * t, 260f * t, 90f * t) * flyRot);
        }

        private float goneAt;
        public void _Refill()
        {
            if (riding == Gone && Time.time - goneAt > refillSeconds - 0.5f && _Mine()) _Respawn();
        }

        // 0.2 秒で縮む
        public void _Shrink()
        {
            if (riding != Gone) return;
            float k = shrinkAt < 0f ? 0f : 1f - (Time.time - shrinkAt) / 0.2f;
            transform.localScale = scale0 * Mathf.Max(k, 0.0001f);
            if (k > 0f) SendCustomEventDelayedFrames(nameof(_Shrink), 1);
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

        /// <summary>その合言葉を持っているか</summary>
        public bool _Knows(string word)
        {
            return !string.IsNullOrEmpty(word) && aikotoba != null && System.Array.IndexOf(aikotoba, word) >= 0;
        }

        /// <summary>外からの「くっつけ」: 合言葉の合う相手(StickBase の番号 b。トング・箸の先)へ、今の向きのまま付く。離れていれば、物の一番近い所が相手の点に来るまで寄せる。誰の手元からでも呼べる</summary>
        public void _Grab(int b)
        {
            if (hub == null || b < 0 || b >= hub.bases.Length || !_Knows(hub.bases[b].aikotoba)) return;
            Transform t = hub.bases[b].transform;
            Quaternion inv = Quaternion.Inverse(t.rotation);
            Vector3 l = Quaternion.Inverse(transform.rotation) * (t.position - transform.position) - boxCenter;
            Vector3 gap = l - new Vector3(Mathf.Clamp(l.x, -boxHalf.x, boxHalf.x), Mathf.Clamp(l.y, -boxHalf.y, boxHalf.y), Mathf.Clamp(l.z, -boxHalf.z, boxHalf.z));
            Vector3 p = inv * (transform.position + transform.rotation * gap - t.position);
            Quaternion r = inv * transform.rotation;
            if (objectSync == null) Act();
            if (_Mine()) RequestGrab(b, p, r);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestGrab), b, p, r);
        }

        [NetworkCallable(20)]
        public void RequestGrab(int b, Vector3 p, Quaternion r)
        {
            _Init();
            if (_Mine() && !_IsHeld() && b >= 0 && riding != Gone && !locked) _Send(b, p, r);
        }

        /// <summary>トング・箸の先 b から放す。手で放した時と同じ順でくっつく先を探す。誰の手元からでも呼べる</summary>
        public void _Release(int b)
        {
            if (_Mine()) RequestRelease(b, transform.position, transform.rotation);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestRelease), b, transform.position, transform.rotation);
        }

        [NetworkCallable(20)]
        public void RequestRelease(int b, Vector3 pos, Quaternion rot)
        {
            _Init();
            if (!_Mine() || _IsHeld() || riding != b) return;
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

        private int landed;
        private bool orphan;
        // 重心(見た目の箱の真ん中)の 5cm 上から真下へ(ぱん「シンプルに重心からでいい」)。届く深さは立てた姿の底から
        private bool _Fall(float deep)
        {
            landed = -1;
            Quaternion r = _Upright(transform.rotation, Vector3.up);
            Vector3 center = transform.position + transform.rotation * boxCenter;
            Vector3 from = center + Vector3.up * 0.05f;
            float left = 0.05f + (r * boxCenter).y - _Lowest(r, Vector3.up) + deep;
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
            StickBase on = hit.collider.GetComponentInParent<StickBase>();
            if (on != null && on.index >= 0 && !on.onCall && !hub._Loops(index, on.index)) landed = on.index;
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

        [NetworkCallable(30)]
        public void SyncRide(int b, Vector3 p, Quaternion r)
        {
            _Init();
            VRCPlayerApi from = NetworkCalling.CallingPlayer;
            if (objectSync == null && Utilities.IsValid(from))
            {
                if (_HeldHere())
                {
                    // 同時に取った: 番号の小さい人の物。それ以外は後から取った人の物なので手を放す
                    VRCPlayerApi me = Networking.LocalPlayer;
                    if (Time.time - actedAt < 1f && me != null && me.playerId < from.playerId) { _Send(riding, ridePos, rideRot); return; }
                    quiet = true;
                    pickup.Drop();
                }
                actor = from.playerId;
            }
            if (Apply(b, p, r)) changed = true;
        }

        private bool Apply(int b, Vector3 p, Quaternion r)
        {
            if (hub == null || b >= hub.bases.Length) return false;
            if (b >= 0 && hub._Loops(index, b)) return false;
            // 手の中の位置の直しは、いきなり飛ばさずに寄せる
            if (riding != b || b > -100) { easePos = p; easeRot = r; }
            int old = riding;
            riding = b; ridePos = p; rideRot = r;
            if (b == Gone)
            {
                if (old != Gone)
                {
                    goneAt = Time.time;
                    shrinkAt = changed || old != -1 || Time.timeSinceLevelLoad > 15f ? Time.time : -1f;
                    if (_HeldHere()) { quiet = true; pickup.Drop(); }
                    if (pickup != null) pickup.pickupable = false;
                    _Shrink();
                    if (refillSeconds > 0f) SendCustomEventDelayedSeconds(nameof(_Refill), refillSeconds);
                }
            }
            else if (old == Gone)
            {
                transform.localScale = scale0;
                if (pickup != null) pickup.pickupable = !locked;
            }
            hub._SetRide(index, b >= 0 || b <= -100);
            if (b < 0 && b > -100 && objectSync == null && !_HeldHere()) transform.SetPositionAndRotation(p, r);
            return true;
        }

        /// <summary>手の親に合わせて置く(hub が毎フレーム呼ぶ)。持っている本人は VRChat に任せる</summary>
        public void _FollowHand()
        {
            if (_HeldHere()) return;
            if (!_Hand(riding))
            {
                // 持ったまま抜けた: その場に残す。身に着けた物・付いて来る物は元の場所へ
                bool body = Side() >= Follower;
                Apply(-1, transform.position, transform.rotation);
                if (!_Mine()) return;
                if (body) { hub._TidyTree(index); return; }
                orphan = true;
                _Place();
                orphan = false;
                return;
            }
            if (Side() == Follower)
            {
                float f = followSpeed <= 0f ? 1f : 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, handPos + handRot * ridePos, f), Quaternion.Slerp(transform.rotation, handRot * rideRot, f));
                return;
            }
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            easePos = Vector3.Lerp(easePos, ridePos, k);
            easeRot = Quaternion.Slerp(easeRot, rideRot, k);
            transform.SetPositionAndRotation(handPos + handRot * easePos, handRot * easeRot);
        }

        /// <summary>他の仕掛け(片付けのボタンの Respawn など)が動かした時に hub が呼ぶ。元の場所へ戻ったなら最初の相手に載せ直す</summary>
        public void _Moved()
        {
            if (startOn != null && startOn.index >= 0 && (transform.position - homePos).sqrMagnitude < 0.0004f) _Send(startOn.index, startPos, startRot);
            else _Send(-1, transform.position, transform.rotation);
        }

        /// <summary>遅れて来た人へ配り直す(hub が呼ぶ。最初のままの物は配らない)</summary>
        public void _LateSync()
        {
            if (changed && _Mine()) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncRide), riding, ridePos, rideRot);
        }

#if UNITY_EDITOR && !COMPILER_UDONSHARP
        // 部品を足した時: 共通の音(出荷物に一緒に入るよう、欄に入れる)
        void Reset()
        {
            sound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Osaki/Common/Stick/Koto.wav");
            tossSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Osaki/Common/Stick/Boyon.wav");
        }
#endif
    }
}
