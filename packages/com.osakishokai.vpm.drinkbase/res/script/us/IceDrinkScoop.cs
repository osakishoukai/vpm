

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon.Common.Interfaces;
using VRC.SDK3.UdonNetworkCalling;

namespace com.osakishokai.vpm.drinkbase.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class IceDrinkScoop : UdonSharpBehaviour
    {
        [Header("参照")]
        [Tooltip("スコップの先(すくう・落とす所)")]
        public Transform tip;
        [Tooltip("すくった角氷の見た目")]
        public GameObject cubesShow;
        [Tooltip("すくったクラッシュアイスの見た目")]
        public GameObject crushedShow;
        [Tooltip("氷の粉(落とした時・すくった時に少し)")]
        public ParticleSystem snow;
        public AudioSource audioSource;
        public AudioClip scoopClip;
        public DrinkVessel[] glasses;
        public DrinkBaseLogger logger;

        [Header("氷の器")]
        [Tooltip("器の氷の中心")]
        public Transform[] sources;
        [Tooltip("器の氷の半分の寸法(ワールド。中心のまわりの箱)")]
        public Vector3[] sourceHalf;
        [Tooltip("器の氷の種類(0 = 角氷、1 = クラッシュアイス)")]
        public int[] sourceKind;

        [Header("量")]
        [Tooltip("1回で入る量(グラスいっぱい = 1)")]
        public float amountPerScoop = 1f;
        [Tooltip("始まりにすくってある氷(-1 = 空)")]
        public int initialLoaded = 0;
        [Tooltip("スコップの上向き(ローカル。置いた時のワールドの上)")]
        public Vector3 upLocal = Vector3.up;
        [Tooltip("この角度(度)より傾けたら氷が落ちる")]
        public float dumpAngle = 115f;
        [Tooltip("この角度(度)より上を向いている時だけ掬える")]
        public float scoopMaxAngle = 70f;
        [Tooltip("落とした後、真下のグラスを探す球の半径(m)")]
        public float dropRadius = 0.05f;
        [Tooltip("落とした後、真下のグラスを探し続ける秒数(粉が落ちる間)")]
        public float dropScanTime = 1.2f;

        private int loaded = -1;
        private int shownLoaded = -2;
        private VRCPickup pickup;
        private int pendingKind = -1;
        private float pendingTime;

        private void Start()
        {
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            loaded = initialLoaded;
            Show(false);
        }

        private void Update()
        {
            if (shownLoaded != loaded) Show(true);
            if (pendingKind >= 0 && Networking.IsOwner(gameObject) && tip != null)
            {
                if (Time.time - pendingTime > dropScanTime) pendingKind = -1;
                else ScanGlass(tip.position);
            }
            if (!Networking.IsOwner(gameObject) || pickup == null || !pickup.IsHeld || tip == null) return;
            float tilt = Vector3.Angle(transform.TransformDirection(upLocal), Vector3.up);
            if (loaded < 0)
            {

                int k = tilt < scoopMaxAngle ? SourceAt(tip.position) : -1;
                if (k >= 0) { loaded = k; Show(true); SendLoaded(); if (logger != null) logger.Log("scoop load=" + k); }
            }
            else if (tilt > dumpAngle) Dump();
        }

        public override void OnPickupUseDown()
        {
            if (loaded >= 0) Dump();
        }

        private int SourceAt(Vector3 p)
        {
            if (sources == null) return -1;
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] == null) continue;
                Vector3 d = p - sources[i].position, h = sourceHalf[i];
                if (Mathf.Abs(d.x) < h.x && Mathf.Abs(d.y) < h.y && Mathf.Abs(d.z) < h.z) return sourceKind[i];
            }
            return -1;
        }

        private void Dump()
        {
            pendingKind = loaded;
            pendingTime = Time.time;
            loaded = -1;
            Show(true);
            SendLoaded();
            if (logger != null) logger.Log("scoop dump kind=" + pendingKind);
            if (tip != null) ScanGlass(tip.position);
        }

        private void ScanGlass(Vector3 p)
        {
            DrinkVessel best = null;
            float bestD = 1e9f;
            RaycastHit[] hits = Physics.SphereCastAll(p, dropRadius, Vector3.down, 1.5f, -1, QueryTriggerInteraction.Collide);
            if (hits != null)
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider == null) continue;
                    DrinkVessel g = hits[i].collider.GetComponentInParent<DrinkVessel>();
                    float d = HorizDist(g, p);
                    if (d < bestD) { bestD = d; best = g; }
                }
            Collider[] cols = Physics.OverlapSphere(p, dropRadius, -1, QueryTriggerInteraction.Collide);
            if (cols != null)
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null) continue;
                    DrinkVessel g = cols[i].GetComponentInParent<DrinkVessel>();
                    float d = HorizDist(g, p);
                    if (d < bestD) { bestD = d; best = g; }
                }
            if (best == null) return;
            best.AddIce(pendingKind, amountPerScoop);
            if (logger != null) logger.Log("scoop ice in kind=" + pendingKind + " glass=" + best.name);
            pendingKind = -1;
        }

        private float HorizDist(DrinkVessel g, Vector3 p)
        {
            if (g == null || !g.AcceptsIce()) return 1e9f;
            Vector3 d = g.transform.position - p;
            return d.x * d.x + d.z * d.z;
        }

        private void SendLoaded()
        {
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Loaded), loaded);
        }

        [NetworkCallable(10)]
        public void Net_Loaded(int k)
        {
            if (Networking.IsOwner(gameObject)) return;
            loaded = k;
            if (shownLoaded != loaded) Show(true);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_Resend), 3f + Random.Range(0f, 2f));
        }

        public void _Resend()
        {
            if (Networking.IsOwner(gameObject)) SendLoaded();
        }

        public void RequestRespawn()
        {
            if (Networking.IsOwner(gameObject)) Net_Respawn();
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(Net_Respawn));
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Respawn(); }

        public void Net_Respawn()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (pickup != null && pickup.IsHeld) pickup.Drop();
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }

        private void Show(bool fx)
        {
            int prev = shownLoaded;
            shownLoaded = loaded;
            if (cubesShow != null) cubesShow.SetActive(loaded == 0);
            if (crushedShow != null) crushedShow.SetActive(loaded == 1);
            if (!fx || prev < -1) return;
            if (loaded >= 0 && prev < 0)
            {
                if (audioSource != null && scoopClip != null) audioSource.PlayOneShot(scoopClip, 0.7f);
                if (snow != null) { snow.transform.position = tip.position; snow.Emit(8); }
            }
            else if (loaded < 0 && prev >= 0)
            {
                if (snow != null) { snow.transform.position = tip.position; snow.Emit(30); }
            }
        }
    }
}
