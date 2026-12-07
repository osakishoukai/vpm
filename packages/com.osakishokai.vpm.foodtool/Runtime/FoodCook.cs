// 焼ける食べ物。StickTo の付いた食べ物に足す。鉄板・フライパンの側は StickBase(合言葉「鉄板」など)だけ。
// 鉄板に載っている間だけ進み、取ると止まり、戻すと続きから。片付け・食べた後の補充で生に戻る。
//   Time  時間(秒)。ステーキ・餅: steps = 20, 50 / looks = 生, 焼けた, 焦げた
//   Shake フライパンを振った道のり(m。体から見て。歩いて運ぶだけでは進まない)。チャーハン・チキンライス
//   Stir  鉄板の上で、混ぜる道具(菜箸)の先が食べ物の中を動いた道のり(m)。薄焼き卵
// 混ぜる道具は、持てる物の先の空に StickBase(合言葉 = stirWord)を付けるだけ。デスクトップの人は Use 1 回で useAmount 進む(Shake = フライパンを持って / Stir = 食べ物を見て)
// 同じ形で フライヤー・網・オーブン・蒸し器・冷蔵庫(冷える)も作れる。通信・遅れて来た人への配り直し込み。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.vpm.stick;

namespace com.osakishokai.vpm.foodtool
{
    public enum CookBy { Time, Shake, Stir }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class FoodCook : UdonSharpBehaviour
    {
        [Tooltip("この合言葉の StickBase に載っている間だけ進む")]
        public string on = "鉄板";
        [Tooltip("進み方。Time=時間 / Shake=フライパンを振る / Stir=菜箸で混ぜる")]
        public CookBy by = CookBy.Time;
        [Tooltip("次の段になる所(最初からの合計。Time は秒、Shake・Stir は m)。焦げの要らない物は短くする")]
        public float[] steps = new float[] { 20f, 50f };
        [Tooltip("段ごとの見た目(steps より 1 つ多い。最初 = 生)")]
        public GameObject[] looks;
        [Tooltip("Stir: 混ぜる道具の先の合言葉")]
        public string stirWord = "菜箸";
        [Tooltip("デスクトップの人の Use 1 回で進む量(m)")]
        public float useAmount = 0.4f;
        [Tooltip("この段から、手で持てる・トングでつまめる(0 = 最初から。液の卵は 1)")]
        public int holdFrom = 0;
        [Tooltip("載っている間だけ鳴る音(ループ)。空でよい")]
        public AudioSource sound;
        [Tooltip("段が変わった時に _OnCook を呼ぶ U#(全員の手元で)。空でよい")]
        public UdonSharpBehaviour onStage;

        [HideInInspector] public StickTo item;
        [HideInInspector] public Transform[] tips;
        [HideInInspector] public VRCPickup[] tipPickups;

        /// <summary>今の段(0 = 生)</summary>
        [System.NonSerialized] public int stage;
        [System.NonSerialized] public float heat;

        private float lastAt, sentAt, pend;
        private bool was;        // 前の見回りでも載っていた
        private int source = -1; // 測っている物(0 = フライパン、1〜 = 混ぜる道具)
        private bool ready;      // デスクトップの Use で進められる(前の見回りで持っていた)
        private Vector3 lastPos;

        void Start()
        {
            if (item == null) return;
            Show();
            SendCustomEventDelayedSeconds(nameof(_Tick), Random.Range(0.1f, 0.4f));
        }

        // 載っている鉄板の番号(-1 = 載っていない)
        private int Pan()
        {
            if (item.hub == null || item.riding < 0) return -1;
            return item.hub.bases[item.riding].aikotoba == on ? item.riding : -1;
        }

        public void _Tick()
        {
            int b = Pan();
            if (sound != null && sound.isPlaying != (b >= 0)) { if (b >= 0) sound.Play(); else sound.Stop(); }
            int src = -1;
            ready = false;
            if (b >= 0 && stage < steps.Length)
            {
                float dt = Time.time - lastAt;
                if (by == CookBy.Time) { if (was) heat += dt; }
                else src = Measure(b, dt);
                int s = stage;
                while (s < steps.Length && heat >= steps[s]) s++;
                if (s != stage && item._Mine()) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(SyncCook), s, heat);
            }
            was = b >= 0;
            source = src;
            lastAt = Time.time;
            if (pend > 0f && Time.time - sentAt > 0.3f) Push(0f);
            if (src >= 0) SendCustomEventDelayedFrames(nameof(_Tick), 2);
            else SendCustomEventDelayedSeconds(nameof(_Tick), 0.2f);
        }

        // フライパン・菜箸を持っている人の手元で、動いた道のりを測る
        private int Measure(int b, float dt)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null) return -1;
            Transform pan = item.hub.bases[b].transform;
            int src = -1;
            float slow = 0.4f;   // これより遅い動きは数えない(m/s)
            Vector3 p = Vector3.zero;
            if (by == CookBy.Shake)
            {
                int c = item.hub.baseItem[b];
                if (c < 0 || !item.hub.items[c]._HeldHere()) return -1;
                src = 0;
                ready = true;
                p = Quaternion.Inverse(me.GetRotation()) * (pan.position - me.GetPosition());
            }
            else
            {
                slow = 0.05f;
                for (int i = 0; i < tips.Length; i++)
                {
                    VRCPickup u = tipPickups[i];
                    if (tips[i] == null || u == null || !u.IsHeld || u.currentPlayer == null || !u.currentPlayer.isLocal) continue;
                    ready = true;
                    Transform t = item.transform;
                    Vector3 l = Quaternion.Inverse(t.rotation) * (tips[i].position - t.position) - item.boxCenter;
                    Vector3 h = item.boxHalf + Vector3.one * 0.015f;
                    if (Mathf.Abs(l.x) > h.x || Mathf.Abs(l.y) > h.y || Mathf.Abs(l.z) > h.z) continue;
                    src = i + 1;
                    p = Quaternion.Inverse(pan.rotation) * (tips[i].position - pan.position);
                    break;
                }
                if (src < 0) return -1;
            }
            float d = Vector3.Distance(p, lastPos);
            if (src == source && dt > 0f && d / dt >= slow) pend += d;
            lastPos = p;
            return src;
        }

        private void Push(float more)
        {
            sentAt = Time.time;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(AddHeat), pend + more);
            pend = 0f;
        }

        // デスクトップの人は先を動かしにくいので、Use 1 回で一定の分だけ進める
        public override void InputUse(bool value, UdonInputEventArgs args)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (!value || !ready || me == null || me.IsUserInVR() || Pan() < 0) return;
            if (by == CookBy.Stir)
            {
                // 食べ物を見ている時だけ
                VRCPlayerApi.TrackingData h = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                Vector3 to = item.transform.position + item.transform.rotation * item.boxCenter - h.position;
                if (to.magnitude > 2f || Vector3.Cross(h.rotation * Vector3.forward, to).magnitude > item.boxHalf.magnitude + 0.05f) return;
            }
            Push(useAmount);
        }

        [NetworkCallable(10)]
        public void AddHeat(float v) { if (v > 0f && v < 10f && stage < steps.Length) heat += v; }

        [NetworkCallable(10)]
        public void SyncCook(int s, float h)
        {
            if (item == null || s < 0 || s > steps.Length) return;
            heat = h;
            if (s == stage) return;
            stage = s;
            Show();
            if (onStage != null) onStage.SendCustomEvent("_OnCook");
        }

        /// <summary>食べ物(StickTo)が片付いた: 生に戻す(誰の手元からでも呼べる)</summary>
        public void _OnTidy() { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(SyncCook), 0, 0f); }

        private void Show()
        {
            if (looks != null) for (int i = 0; i < looks.Length; i++) if (looks[i] != null) looks[i].SetActive(i == Mathf.Min(stage, looks.Length - 1));
            if (holdFrom > 0) item._Lock(stage < holdFrom);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (heat <= 0f || player == null || player.isLocal || !item._Mine()) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync() { if (item._Mine()) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncCook), stage, heat); }
    }
}
