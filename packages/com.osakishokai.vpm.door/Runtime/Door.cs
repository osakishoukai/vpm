// 扉。板ごとに、閉じた姿と開いた姿を 1 対持ち、その間を動かすだけ。
//   片開き = 板 1 枚、両開き = 2 枚、互い違いの引き戸・折れ戸 = 枚数を足す。蝶番か引き戸か・押すか引くかは、閉と開の差で決まる(欄は無い)
//   位置・角度は板の親から見た値(localPosition・localEulerAngles)。panels と同じ順に並べる
// 手動: この物に当たり(Trigger でよい。体を止めない)を付けると Interact で開け閉めし、全員に同じに見える。勝手には戻らない
// 自動: area の中に人が居る間だけ、定常(restOpen)と逆の姿になる。各自の手元で見るので通信しない
// 体を止める当たりは既定で無し。block に入れた Collider は、閉じ切っている時だけ効く
// 音: source に AudioSource、openClip・closeClip に音。部品を足した時に、音源と、UT の共通の扉の音(あれば)が入る
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.door
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class Door : UdonSharpBehaviour
    {
        [Tooltip("扉の板")]
        public Transform[] panels;
        public Vector3[] closedPos;
        public Vector3[] closedEuler;
        public Vector3[] openPos;
        public Vector3[] openEuler;
        [Tooltip("板の原点から蝶番までのずれ(向きは板の軸、長さは板の親の単位)。空・0 でも動く")]
        public Vector3[] hinge;
        [Tooltip("定常状態。外す = 閉、入れる = 開。ワールドに入った時はこの姿")]
        public bool restOpen;
        [Tooltip("自動(人が近づくと動く)")]
        public bool automatic;
        [Tooltip("自動: 人を見る範囲(この物から見た半分の大きさ m。足元の位置で見る)")]
        public Vector3 area = new Vector3(1.2f, 1.5f, 1.5f);
        [Tooltip("閉じ切っている時だけ体を止める当たり。空 = 通り抜けられる")]
        public Collider[] block;
        [Tooltip("開け閉めの秒数")]
        public float seconds = 0.6f;
        public AudioSource source;
        public AudioClip openClip;
        public AudioClip closeClip;

        private bool inited, open, moving;
        private float t;

        void Start()
        {
            Init();
            if (!automatic) return;
            DisableInteractive = true;
            SendCustomEventDelayedSeconds(nameof(_Look), Random.Range(0.5f, 1f));
        }

        private void Init()
        {
            if (inited) return;
            inited = true;
            open = restOpen;
            t = open ? 1f : 0f;
            Pose();
        }

        public override void Interact() { _Toggle(); }

        public bool _IsOpen() { return open; }
        /// <summary>開け閉めする(誰の手元からでも)</summary>
        public void _Toggle() { _SetOpen(!open); }
        /// <summary>定常状態に戻す(リセットボタンから)</summary>
        public void _ResetDoor() { _SetOpen(restOpen); }
        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す)</summary>
        public void _ToRest() { if (!automatic) RequestOpen(restOpen); }
        public void _SetOpen(bool want)
        {
            if (!automatic) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestOpen), want);
        }

        [NetworkCallable(10)]
        public void RequestOpen(bool want)
        {
            Init();
            if (Networking.IsOwner(gameObject) && want != open) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(SyncOpen), want, true);
        }

        [NetworkCallable(10)]
        public void SyncOpen(bool o, bool sound)
        {
            Init();
            if (o == open) return;
            open = o;
            AudioClip c = o ? openClip : closeClip;
            if (sound && source != null && c != null) source.PlayOneShot(c);
            if (moving) return;
            moving = true;
            _Step();
        }

        public void _Step()
        {
            float to = open ? 1f : 0f;
            t = Mathf.MoveTowards(t, to, seconds <= 0f ? 1f : Time.deltaTime / seconds);
            Pose();
            moving = t != to;
            if (moving) SendCustomEventDelayedFrames(nameof(_Step), 1);
        }

        private void Pose()
        {
            float e = t * t * (3f - 2f * t);
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                Quaternion r0 = Quaternion.Euler(closedEuler[i]), r1 = Quaternion.Euler(openEuler[i]), r = Quaternion.Slerp(r0, r1, e);
                Vector3 h = hinge != null && i < hinge.Length ? hinge[i] : Vector3.zero;
                panels[i].localPosition = Vector3.Lerp(closedPos[i] + r0 * h, openPos[i] + r1 * h, e) - r * h;
                panels[i].localRotation = r;
            }
            if (block != null) for (int i = 0; i < block.Length; i++) if (block[i] != null) block[i].enabled = t <= 0f;
        }

        // 自動: 範囲に人が居るか
        public void _Look()
        {
            SendCustomEventDelayedSeconds(nameof(_Look), 0.25f);
            VRCPlayerApi[] all = VRCPlayerApi.GetPlayers(new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()]);
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            bool near = false;
            for (int i = 0; i < all.Length && !near; i++)
            {
                if (!Utilities.IsValid(all[i])) continue;
                Vector3 d = inv * (all[i].GetPosition() - transform.position);
                near = Mathf.Abs(d.x) < area.x && Mathf.Abs(d.y) < area.y && Mathf.Abs(d.z) < area.z;
            }
            SyncOpen(near != restOpen, true);
        }

        // 遅れて来た人へ: 定常と違う時だけ
        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (automatic || player == null || player.isLocal || open == restOpen || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync()
        {
            if (open != restOpen && Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncOpen), open, false);
        }

#if UNITY_EDITOR && !COMPILER_UDONSHARP
        // 部品を足した時: 音源と、共通の扉の音
        void Reset()
        {
            source = GetComponent<AudioSource>();
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false; source.spatialBlend = 1f; source.dopplerLevel = 0f; source.volume = 0.6f;
                source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 1f; source.maxDistance = 10f;
                var v = gameObject.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
                v.EnableSpatialization = true; v.UseAudioSourceVolumeCurve = true; v.Gain = 0f; v.Near = 0f; v.Far = 10f; v.VolumetricRadius = 0f;
            }
            openClip = closeClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Osaki/Common/Door/DoorOpen.mp3");
        }
#endif
    }
}
