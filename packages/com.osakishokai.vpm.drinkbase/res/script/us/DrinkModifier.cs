using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.drinkbase.us
{
    // 器に付いた後は PostLateUpdate で付いて行く。器を動かす物(手・DrinkSaucer・StickHub)より後に動かす
    [DefaultExecutionOrder(10020)]
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkModifier : UdonSharpBehaviour
    {
        [Tooltip("DrinkTable の飲み物の番号")]
        public int drinkId;
        [Tooltip("器の口に入ったと見なす点(袋・粉の出口)")]
        public Transform tip;
        [Tooltip("tip のまわりのこの半径で器の口を探す(m)")]
        public float radius = 0.03f;
        [Tooltip("浸す秒数(0 = すぐ変わる。ティーバッグは入れている間に濃くなる)")]
        public float steepSeconds = 0f;
        [Tooltip("使ったら消える(スティック)。消えたら respawnSeconds 後に元の場所へ戻る")]
        public bool consume = false;
        public float respawnSeconds = 3f;
        [Tooltip("消える時に隠す見た目")]
        public GameObject visual;
        [Tooltip("器の口の層")]
        public int mouthLayer = 17;

        [Header("包装(ティーバッグ)")]
        [Tooltip("包装の見た目(Use で外れる)。無ければ初めから開いている")]
        public Renderer wrapped;
        [Tooltip("包装を外した姿(バッグ・糸・タグ)")]
        public GameObject openLook;
        public AudioSource audioSource;
        public AudioClip openClip;

        [Header("器に付く(ティーバッグ)")]
        [Tooltip("液の入った器に当てると手を離れて器に付く")]
        public bool sticks;
        [Tooltip("付いた時の、液面から見たこの物の原点の位置(m)")]
        public Vector3 stickOffset = new Vector3(0f, 0.085f, 0f);
        [Tooltip("付いた時の傾き(度。糸が縁へ寄る)")]
        public float stickLean = 18f;

        private DrinkVessel last;
        private DrinkVessel stuck;
        private Vector3 homePos;
        private Quaternion homeRot;
        private bool hidden;
        private float hiddenAt;
        private Vector3 lastSeenPos;
        private bool isOpen;
        private VRCPickup pickup;
        private VRCObjectSync objectSync;
        private float lastStickTry = -10f;
        private bool homeKinematic, homeGravity;
        private bool usedOnce;
        private bool waitLeave;
        private Collider solid;
        // 遅刻者: 持ち主の Net_Stick が器の位置(ObjectSync・器の再送)より先に着くと器が見つからない。覚えてやり直す(#1260)
        private Vector3 pendingAt;
        private int pendingTries;

        private void Start()
        {
            homePos = transform.position; homeRot = transform.rotation;
            if (tip == null) tip = transform;
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            objectSync = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));

            Rigidbody rb = (Rigidbody)GetComponent(typeof(Rigidbody));
            if (rb != null) { homeKinematic = rb.isKinematic; homeGravity = rb.useGravity; }

            Collider c = (Collider)GetComponent(typeof(Collider));
            if (c != null && !c.isTrigger) solid = c;
            isOpen = wrapped == null;
            ShowOpen();
        }

        private void ShowOpen()
        {
            if (wrapped != null) wrapped.enabled = !isOpen;
            if (openLook != null && openLook.activeSelf != isOpen) openLook.SetActive(isOpen);
            if (pickup != null && wrapped != null) pickup.UseText = isOpen ? "" : "包装を開ける";
        }

        public override void OnPickupUseDown()
        {

            if (isOpen) { if (usedOnce) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Respawn)); return; }
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Open));
        }

        public void Net_Open()
        {
            if (isOpen) return;
            isOpen = true;
            ShowOpen();
            if (audioSource != null && openClip != null) audioSource.PlayOneShot(openClip);
        }

        public override void OnPickup()
        {
            if (solid != null) solid.isTrigger = true;

            if (stuck != null) { waitLeave = true; SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Unstick)); }
        }

        public override void OnDrop()
        {
            if (solid != null) solid.isTrigger = false;
            waitLeave = false;
        }

        public void RemoveFromVessel()
        {
            if (stuck == null) return;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Respawn));
        }

        public void Net_Unstick()
        {
            pendingTries = 0;
            if (stuck == null) return;
            if (stuck.bag == this) stuck.bag = null;
            stuck = null; last = null;
            if (Networking.IsOwner(gameObject) && objectSync != null) { objectSync.SetKinematic(homeKinematic); objectSync.SetGravity(homeGravity); }
        }

        [NetworkCallable]
        public void Net_Stick(Vector3 at)
        {
            DrinkVessel v = VesselNear(at, 0.1f);
            if (v == null)
            {
                // 持ち主でない手元では、器がまだ同期前の場所にいることがある。0.5 秒おきに 15 秒まで探し直す
                if (Networking.IsOwner(gameObject)) return;
                bool idle = pendingTries <= 0;
                pendingAt = at; pendingTries = 30;
                if (idle) SendCustomEventDelayedSeconds(nameof(_RetryStick), 0.5f);
                return;
            }
            pendingTries = 0;
            stuck = v; last = v;
            usedOnce = true;
            v.bag = this;
            if (!isOpen) { isOpen = true; ShowOpen(); }
            v.ApplyModifier(drinkId, steepSeconds > 0f);
            if (Networking.IsOwner(gameObject) && objectSync != null) { objectSync.SetKinematic(true); objectSync.SetGravity(false); }
        }

        public void _RetryStick()
        {
            if (pendingTries <= 0) return;
            if (stuck != null) { pendingTries = 0; return; }
            pendingTries--;
            DrinkVessel v = VesselNear(pendingAt, 0.1f);
            if (v != null) { Net_Stick(v.mouth != null ? v.mouth.position : v.transform.position); return; }
            if (pendingTries > 0) SendCustomEventDelayedSeconds(nameof(_RetryStick), 0.5f);
        }

        private void Update()
        {
            if (hidden)
            {
                if (Time.time - hiddenAt > respawnSeconds)
                {
                    hidden = false;
                    transform.SetPositionAndRotation(homePos, homeRot);
                    if (visual != null) visual.SetActive(true);
                }
                return;
            }
            if (stuck != null)
            {
                if (steepSeconds > 0f) stuck.Steep(Time.deltaTime / steepSeconds);
                return;
            }
            if (!isOpen) return;

            Vector3 p = transform.position;
            bool still = p == lastSeenPos;
            lastSeenPos = p;
            if (still && last == null) return;
            DrinkVessel v = FindVessel();
            if (sticks)
            {
                if (waitLeave) { if (v == null) waitLeave = false; return; }

                if (v == null || pickup == null || !pickup.IsHeld || pickup.currentPlayer == null || !pickup.currentPlayer.isLocal) return;
                if (v.GetVolume() <= 0.03f || Time.time - lastStickTry < 0.5f) return;
                lastStickTry = Time.time;
                pickup.Drop();
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Stick), v.mouth != null ? v.mouth.position : v.transform.position);
                return;
            }
            if (v == null) { last = null; return; }
            if (v != last)
            {
                last = v;
                v.ApplyModifier(drinkId, steepSeconds > 0f);
                if (consume)
                {
                    hidden = true; hiddenAt = Time.time;
                    if (visual != null) visual.SetActive(false);
                    if (pickup != null) pickup.Drop();
                    return;
                }
            }
            if (steepSeconds > 0f) v.Steep(Time.deltaTime / steepSeconds);
        }

        // Update で動かすと、持った器はその後に手へ動くので、歩くと 1 コマ分(数 cm)器からずれて見えた
        public override void PostLateUpdate()
        {
            if (stuck == null) return;
            Quaternion r = stuck.BagRotation() * Quaternion.Euler(0f, 0f, stickLean);
            transform.SetPositionAndRotation(stuck.BagPoint() + r * stickOffset, r);
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Respawn(); }

        public void Net_Respawn()
        {
            if (pickup != null && pickup.IsHeld) pickup.Drop();
            if (stuck != null && stuck.bag == this) stuck.bag = null;
            stuck = null;
            pendingTries = 0;
            if (objectSync != null)
            {
                if (Networking.IsOwner(gameObject)) { objectSync.SetKinematic(homeKinematic); objectSync.SetGravity(homeGravity); objectSync.Respawn(); }
            }
            else transform.SetPositionAndRotation(homePos, homeRot);
            hidden = false; last = null;
            usedOnce = false;
            isOpen = wrapped == null;
            ShowOpen();
            if (visual != null) visual.SetActive(true);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal || !Networking.IsOwner(gameObject)) return;
            if (stuck == null && (wrapped == null || !isOpen)) return;
            SendCustomEventDelayedSeconds(nameof(_Resend), 3f + Random.Range(0f, 2f));
        }

        public void _Resend()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (stuck != null) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Stick), stuck.mouth != null ? stuck.mouth.position : stuck.transform.position);
            else if (wrapped != null && isOpen) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Open));
        }

        private DrinkVessel FindVessel() { return VesselNear(tip.position, radius); }

        private DrinkVessel VesselNear(Vector3 at, float r)
        {
            Collider[] hits = Physics.OverlapSphere(at, r, 1 << mouthLayer, QueryTriggerInteraction.Collide);
            if (hits == null) return null;
            DrinkVessel best = null;
            float bd = 1e9f;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                DrinkMouth m = hits[i].GetComponent<DrinkMouth>();
                if (m == null || m.vessel == null) continue;
                float d = (hits[i].transform.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = m.vessel; }
            }
            return best;
        }
    }
}
