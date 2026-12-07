// 調理される物(食べ物)。「調理器具とは、触れた物にイベントを起こすもの」。変わる物・覚える物は全部こちらで、器具の側に U# は要らない。
// 器具: 働く所(杵の頭・包丁の刃・菜箸の先・布巾の面)に VRC Contact Sender を置き、Collision Tags に合言葉(「杵」など)を書く。形は働く所だけ(柄は含めない)。1 つの道具に複数置いてよい
//       出てきた物で働く器具(ソース・絞るレモン・塩・バーナー・醤油差し)は、その Sender を FoodPour が出し入れする
//       載せる器具(鉄板・フライパン・七輪)は StickBase だけでよい。載っている間は、その合言葉の器具に触れていると数える
// 付ける所: StickTo の付いた食べ物 / FoodSpot の付いた器(臼・ボウル。中身が満の間だけ進み、満でなくなると最初の段へ) / どちらも無い物(乾杯だけ)
// 段 = { どの器具が tool / 測り方 by / どれだけ amount }。looks は段より 1 つ多い(最初 = 生)。amount は前の段からの量
//   Count 回数: 触れた回数。杵・包丁・フライ返し・焼き石。hitSpeed より遅いと数えない
//   Time  時間: 触れていた秒。鉄板・七輪・オーブン。tool を空にすると、どこでも進む
//   Move  動き: 触れている間に器具が動いた道のり(m)。菜箸で混ぜる・(載っている)フライパンを振る(体から見て。歩いて運ぶだけでは進まない)
//   onlyOn: その段は、この器具にも同時に触れている間だけ進む(薄焼き卵 = 菜箸の Move・onlyOn フライパン)
// 例: ステーキ = 鉄板 Time 20, 鉄板 Time 30(生・焼けた・焦げた) / ホットケーキ = 鉄板 Time, フライ返し Count 1(flip), 鉄板 Time
//     乾杯 = tool「コップ」だけ書き、by・amount は空(音と粒だけ。コップの側にも Sender「コップ」を付ける)
//     味 = branch(枝分かれ): tool きなこ・醤油、looks = 無し・きなこ・醤油。焼け具合とは別に持つので、食べ物の子の空に、もう 1 つ付ける
// 替わる: 最後の段が済むと自分は消え、becomes(startGone の StickTo)の隠れている物から becomeCount 個がその場に出る。足りなければ替わらない。器の中身を別の FoodSpot の満に替えるなら becomeSpot
// 数えるのは、人が持っている器具・食べ物(箸・トングでつまんだ物も)だけ。机の上で触れ合っている物は数えない。デスクトップの人は、器具を持って食べ物を見て Use 1 回 = 1 回(Move は useAmount)
// 当たりの範囲は見た目の箱。変えるなら、この物に VRC Contact Receiver を付けて形を書く(鍋底だけ など)。片付け・食べた後の補充で最初に戻る。通信・遅れて来た人への配り直し込み
using UdonSharp;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.vpm.audiopool;
using com.osakishokai.vpm.stick;

namespace com.osakishokai.vpm.foodtool
{
    public enum CookBy { Count, Time, Move }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class FoodCook : UdonSharpBehaviour
    {
        [Tooltip("段ごと: どの器具が(Contact Sender の tag か、載っている StickBase の合言葉)。空 = どこでも(Time だけ)")]
        public string[] tool = new string[] { "鉄板", "鉄板" };
        [Tooltip("段ごと: 測り方。Count=回数 / Time=秒 / Move=器具が動いた m")]
        public CookBy[] by = new CookBy[] { CookBy.Time, CookBy.Time };
        [Tooltip("段ごと: どれだけ(前の段から)。空なら段は無く、音と粒だけ(乾杯)")]
        public float[] amount = new float[] { 20f, 30f };
        [Tooltip("段ごと: この器具にも同時に触れている間だけ進む。空でよい")]
        public string[] onlyOn;
        [Tooltip("段ごとの見た目(段より 1 つ多い。最初 = 生)")]
        public GameObject[] looks;
        [Tooltip("段ごと: その段になる時に、跳ねてひっくり返る")]
        public bool[] flip;
        [Tooltip("枝分かれ(味): 段の順でなく、触れた器具の段へ直に行く")]
        public bool branch;
        [Tooltip("Count: これより遅い当たりは数えない(m/s)。乾杯 0、杵 1 など")]
        public float hitSpeed = 0f;
        [Tooltip("Move: デスクトップの人の Use 1 回で進む量(m)")]
        public float useAmount = 0.4f;
        [Tooltip("この段から、手で持てる・トングでつまめる(0 = 最初から。液の卵は 1)")]
        public int holdFrom = 0;

        [Header("替わる(空なら替わらない)")]
        [Tooltip("最後の段が済むと出る物(startGone を入れた StickTo)。多めに置くと何度でも替わる")]
        public StickTo[] becomes;
        [Tooltip("1 度に出る数")]
        public int becomeCount = 1;
        [Tooltip("最後の段が済むと満になる FoodSpot(ボウルの材料 → 生地)")]
        public FoodSpot becomeSpot;

        [Header("音と粒(空でよい)")]
        [Tooltip("火に掛かっている・混ぜている間だけ鳴る音(ループ)")]
        public AudioSource sound;
        public AudioPool audioPool;
        [Tooltip("Count で当たるたびの音(ぺったん・ジュッ・ちーん)")]
        public AudioClip hitClip;
        public ParticleSystem hitFx;
        [Tooltip("段が変わった時に _OnCook を呼ぶ U#(全員の手元で)")]
        public UdonSharpBehaviour onStage;

        [HideInInspector] public StickTo item;
        [HideInInspector] public FoodSpot spot;
        [HideInInspector] public VRCPickup pickup;
        // 器具の働く所と合言葉の組
        [HideInInspector] public VRCContactSender[] marks;
        [HideInInspector] public string[] markWords;
        [HideInInspector] public VRCPickup[] markPickups;
        [HideInInspector] public StickTo[] markItems;
        [HideInInspector] public bool[] markPours;   // FoodPour の出てきた物(デスクトップの Use は FoodPour が受ける)

        /// <summary>今の段(0 = 最初)</summary>
        [System.NonSerialized] public int stage;
        [System.NonSerialized] public float heat;

        private int n, row = -1;
        private bool inited;
        private bool[] inside;
        private float lastAt, sentAt, pend, hitAt = -1f;
        private int pendRow;
        private int was = -1;     // 前の見回りで触れていた段(Time)
        private int source = -1;  // 測っている物(Move。0 = 載っている器具、1〜 = marks)
        private Vector3 lastPos;

        void Start()
        {
            Init();
            Show();
            lastAt = Time.time;
            if (n > 0) SendCustomEventDelayedSeconds(nameof(_Tick), Random.Range(0.1f, 0.4f));
        }

        private void Init()
        {
            if (inited) return;
            inited = true;
            n = amount == null ? 0 : amount.Length;
            if (marks == null) marks = new VRCContactSender[0];
            inside = new bool[marks.Length];
            if (markPours == null || markPours.Length != marks.Length) markPours = new bool[marks.Length];
        }

        private bool Mine() { return item != null ? item._Mine() : Networking.IsOwner(gameObject); }

        // 今、調理できる物か(食べて消えた・飛んでいる・器が満でない、は出来ない)
        private bool Ready()
        {
            if (item != null && (item.hub == null || item.riding == StickTo.Gone || item.riding == StickTo.Fly)) return false;
            return spot == null || spot._Full();
        }

        private bool Riding(string word) { return item != null && item.riding >= 0 && item.hub.bases[item.riding].aikotoba == word; }

        private bool Alive(int i) { return marks[i] != null && marks[i].gameObject.activeInHierarchy; }

        private bool Touching(string word)
        {
            if (Riding(word)) return true;
            for (int i = 0; i < marks.Length; i++)
            {
                if (!inside[i]) continue;
                if (!Alive(i)) { inside[i] = false; continue; }   // 消えた器具からは Exit が来ないことがある
                if (markWords[i] == word) return true;
            }
            return false;
        }

        private bool On(int s) { return onlyOn == null || s >= onlyOn.Length || string.IsNullOrEmpty(onlyOn[s]) || Touching(onlyOn[s]); }

        private bool Here(VRCPickup p) { return p != null && p.IsHeld && p.currentPlayer != null && p.currentPlayer.isLocal; }

        // この物を自分が持っているか(箸・トング・盆に付いていて、それを持っている時も)
        private bool HeldHere()
        {
            VRCPickup p = pickup;
            StickTo it = item;
            for (int d = 0; d < 8; d++)
            {
                if (Here(p)) return true;
                if (it == null || it.riding < 0) return false;
                StickHub h = it.hub;
                int b = it.riding, c = h.baseItem[b];
                p = h.basePickup[b];
                it = c < 0 ? null : h.items[c];
            }
            return false;
        }

        // 器具 i と食べ物の触れ合いを数えるのは自分か。器具を持つ人、器具が置いてあれば食べ物を持つ人
        private bool Counts(int i)
        {
            if (Here(markPickups[i])) return true;
            if ((markPickups[i] != null && markPickups[i].IsHeld) || (markItems[i] != null && markItems[i]._IsHeld())) return false;
            return HeldHere();
        }

        // 合言葉 w の器具が 1 回当たった時に進む段。n = 音だけ、-1 = 何も起きない
        private int HitRow(string w)
        {
            if (n > 0 && !branch && stage < n) return by[stage] == CookBy.Count && tool[stage] == w && On(stage) ? stage : -1;
            for (int s = 0; s < tool.Length; s++)
            {
                if (tool[s] != w || (s < n && by[s] != CookBy.Count)) continue;
                return branch && s < n && s != stage - 1 && On(s) ? s : n;
            }
            return -1;
        }

        public override void OnContactEnter(ContactEnterInfo info)
        {
            Init();
            ContactSenderProxy from = info.contactSender;
            if (!from.isValid) return;
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i] == null || from != marks[i]) continue;
                inside[i] = true;
                if (Time.time - hitAt < 0.12f || !Ready()) continue;
                int s = HitRow(markWords[i]);
                if (s < 0 || info.enterVelocity.magnitude < hitSpeed || !Counts(i)) continue;
                hitAt = Time.time;
                if (Here(markPickups[i])) markPickups[i].PlayHaptics();
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Hit), s);
            }
        }

        public override void OnContactExit(ContactExitInfo info)
        {
            Init();
            ContactSenderProxy from = info.contactSender;
            for (int i = 0; i < marks.Length; i++)
            {
                if (!Alive(i)) inside[i] = false;
                else if (from.isValid && from == marks[i]) inside[i] = false;
            }
        }

        [NetworkCallable(20)]
        public void Hit(int s)
        {
            Init();
            if (audioPool != null && hitClip != null) audioPool.PlayPitched(hitClip, transform, true, Random.Range(0.95f, 1.07f));
            if (hitFx != null) hitFx.Play();
            Add(s, 1f);
        }

        [NetworkCallable(10)]
        public void AddHeat(int s, float v)
        {
            Init();
            if (v > 0f && v < 10f) Add(s, v);
        }

        private void Add(int s, float v)
        {
            if (s < 0 || s >= n || (!branch && s != stage)) return;
            if (branch && row != s) { row = s; heat = 0f; }
            heat += v;
            // 次の段へ行くかは、持ち主だけが決める
            if (heat < amount[s] - 0.0001f || !Mine() || !Ready()) return;
            if (!branch && s == n - 1 && (becomeSpot != null || (becomes != null && becomes.Length > 0))) Become();
            else Set(s + 1, 0f);
        }

        private void Set(int s, float h)
        {
            SyncCook(s, h);
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncCook), s, h);
        }

        private void Become()
        {
            int need = becomes == null || becomes.Length == 0 ? 0 : Mathf.Max(1, becomeCount);
            StickTo[] got = new StickTo[need];
            int k = 0;
            for (int i = 0; i < (need > 0 ? becomes.Length : 0) && k < need; i++)
                if (becomes[i] != null && becomes[i] != item && becomes[i].riding == StickTo.Gone) { got[k] = becomes[i]; k++; }
            if (k < need) return;
            Vector3 at = transform.position, half = Vector3.zero;
            Quaternion rot = transform.rotation;
            if (spot != null)
            {
                at = spot._Mouth(); half = Vector3.right * (spot.radius * 0.5f);
                rot = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
                spot._Fill(false);
                Set(0, 0f);
            }
            else if (item != null)
            {
                rot = item.transform.rotation;
                at = item.transform.position + rot * item.boxCenter; half = item.boxHalf;
                heat = 0f;
                item._Eat();   // 最初の段へは、次に出て来る時に戻る
            }
            else Set(0, 0f);
            if (becomeSpot != null) becomeSpot._Fill(true);
            // 長い方の向きに並べる
            Vector3 along = half.x >= half.y && half.x >= half.z ? Vector3.right * half.x : half.z >= half.y ? Vector3.forward * half.z : Vector3.up * half.y;
            for (k = 0; k < need; k++) got[k]._Appear(at + rot * (along * ((2f * k + 1f) / need - 1f) - got[k].boxCenter), rot);
        }

        public void _Tick()
        {
            float dt = Time.time - lastAt;
            lastAt = Time.time;
            bool ok = Ready();
            if (spot != null && !ok && (stage > 0 || heat > 0f) && Mine()) Set(0, 0f);
            if (sound != null)
            {
                bool play = ok && Sounding();
                if (sound.isPlaying != play) { if (play) sound.Play(); else sound.Stop(); }
            }
            int src = -1, touch = -1;
            int s = !ok ? -1 : branch ? BranchRow() : stage < n ? stage : -1;
            if (s >= 0 && by[s] != CookBy.Count && On(s))
            {
                if (by[s] == CookBy.Move) src = Measure(s, dt);
                else if (string.IsNullOrEmpty(tool[s]) || Touching(tool[s]))
                {
                    touch = s;
                    if (was == s) Add(s, dt);
                }
            }
            was = touch;
            source = src;
            if (pend > 0f && Time.time - sentAt > 0.3f)
            {
                sentAt = Time.time;
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(AddHeat), pendRow, pend);
                pend = 0f;
            }
            if (src >= 0) SendCustomEventDelayedFrames(nameof(_Tick), 2);
            else SendCustomEventDelayedSeconds(nameof(_Tick), 0.2f);
        }

        private int BranchRow()
        {
            for (int s = 0; s < n; s++) if (s != stage - 1 && by[s] != CookBy.Count && Touching(tool[s])) return s;
            return -1;
        }

        // 火に掛かっている(今か次の、回数でない段の器具に触れている)
        private bool Sounding()
        {
            int k = branch ? n : stage;
            while (k < n && by[k] == CookBy.Count) k++;
            if (k >= n)
            {
                k = n - 1;
                while (k >= 0 && by[k] == CookBy.Count) k--;
            }
            if (k < 0) return false;
            string w = onlyOn != null && k < onlyOn.Length && !string.IsNullOrEmpty(onlyOn[k]) ? onlyOn[k] : tool[k];
            return string.IsNullOrEmpty(w) || Touching(w);
        }

        // 載っている器具(フライパン)を自分が持っているか
        private bool PanHere(int s)
        {
            if (!Riding(tool[s])) return false;
            int b = item.riding, c = item.hub.baseItem[b];
            return Here(item.hub.basePickup[b]) || (c >= 0 && item.hub.items[c]._HeldHere());
        }

        // 器具を持っている人の手元で、動いた道のりを測る
        private int Measure(int s, float dt)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null) return -1;
            int src = -1;
            float slow = 0.05f;   // これより遅い動きは数えない(m/s)
            Vector3 p = Vector3.zero;
            if (PanHere(s))
            {
                src = 0;
                slow = 0.4f;
                p = Quaternion.Inverse(me.GetRotation()) * (item.hub.bases[item.riding].transform.position - me.GetPosition());
            }
            else
                for (int i = 0; i < marks.Length && src < 0; i++)
                {
                    if (!inside[i] || markWords[i] != tool[s] || !Alive(i) || !Counts(i)) continue;
                    src = i + 1;
                    p = Quaternion.Inverse(transform.rotation) * (marks[i].transform.TransformPoint(marks[i].position) - transform.position);
                }
            if (src < 0) return -1;
            float d = Vector3.Distance(p, lastPos);
            if (src == source && dt > 0f && d / dt >= slow)
            {
                if (pendRow != s) { pendRow = s; pend = 0f; }
                pend += d;
            }
            lastPos = p;
            return src;
        }

        // デスクトップの人は先を動かしにくいので、器具を持って食べ物を見て Use
        public override void InputUse(bool value, UdonInputEventArgs args)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (!value || n == 0 || me == null || me.IsUserInVR() || !Ready()) return;
            if (!branch) { if (stage < n) DeskUse(me, stage); return; }
            for (int s = 0; s < n; s++) if (s != stage - 1 && DeskUse(me, s)) return;
        }

        private bool DeskUse(VRCPlayerApi me, int s)
        {
            if (by[s] == CookBy.Time || !On(s)) return false;
            bool use = by[s] == CookBy.Move && PanHere(s);
            for (int i = 0; i < marks.Length && !use; i++) use = !markPours[i] && markWords[i] == tool[s] && Here(markPickups[i]) && _Looked(me);
            if (!use) return false;
            if (by[s] == CookBy.Move) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(AddHeat), s, useAmount);
            else SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Hit), s);
            return true;
        }

        public Vector3 _Center() { return spot != null ? spot._Mouth() : item != null ? item.transform.position + item.transform.rotation * item.boxCenter : transform.position; }

        /// <summary>from から真下へ落ちた物が、この食べ物に当たるまでの長さ(-1 = 当たらない)</summary>
        public float _Below(Vector3 from)
        {
            if (spot != null)
            {
                Vector3 m = from - spot._Mouth();
                return m.y < -0.03f || new Vector2(m.x, m.z).magnitude > spot.radius ? -1f : Mathf.Max(0f, m.y);
            }
            if (item == null || item.riding == StickTo.Gone || item.riding == StickTo.Fly) return -1f;
            // 見た目の箱と、真下への線
            Quaternion inv = Quaternion.Inverse(item.transform.rotation);
            Vector3 o = inv * (from - item.transform.position) - item.boxCenter, d = inv * Vector3.down, h = item.boxHalf;
            float near = 0f, far = 999f;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(d[k]) < 0.0001f) { if (Mathf.Abs(o[k]) > h[k]) return -1f; continue; }
                float a = (-h[k] - o[k]) / d[k], b = (h[k] - o[k]) / d[k];
                near = Mathf.Max(near, Mathf.Min(a, b));
                far = Mathf.Min(far, Mathf.Max(a, b));
            }
            return near > far ? -1f : near;
        }

        /// <summary>デスクトップの人が見ているか(2m 以内)</summary>
        public bool _Looked(VRCPlayerApi me)
        {
            VRCPlayerApi.TrackingData h = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 to = _Center() - h.position;
            float r = spot != null ? spot.radius : item != null ? item.boxHalf.magnitude : 0.05f;
            Vector3 f = h.rotation * Vector3.forward;
            return to.magnitude < 2f && Vector3.Dot(f, to) > 0f && Vector3.Cross(f, to).magnitude < r + 0.02f;
        }

        [NetworkCallable(10)]
        public void SyncCook(int s, float h)
        {
            Init();
            if (s < 0 || s > n) return;
            heat = h;
            if (s == stage) return;
            bool up = s > stage;
            stage = s;
            Show();
            if (up && flip != null && s <= flip.Length && flip[s - 1] && looks != null && s < looks.Length && looks[s] != null) Turn(looks[s].transform);
            if (onStage != null) onStage.SendCustomEvent("_OnCook");
        }

        // 跳ねて半回転。新しい見た目を裏返しから始める
        private Transform turning;
        private Vector3 turnPos;
        private Quaternion turnRot;
        private float turnAt;
        private void Turn(Transform t)
        {
            if (turning != null) return;
            turning = t; turnPos = t.localPosition; turnRot = t.localRotation; turnAt = Time.time;
            _TurnTick();
        }

        public void _TurnTick()
        {
            if (turning == null) return;
            float k = Mathf.Clamp01((Time.time - turnAt) / 0.4f);
            turning.localPosition = turnPos;
            turning.localRotation = turnRot;
            if (k >= 1f) { turning = null; return; }
            turning.position += Vector3.up * (0.48f * k * (1f - k));
            turning.rotation = Quaternion.AngleAxis(180f * (1f - k), transform.right) * turning.rotation;
            SendCustomEventDelayedFrames(nameof(_TurnTick), 1);
        }

        /// <summary>食べ物(StickTo)が片付いた・出て来た: 最初の段に戻す(誰の手元からでも呼べる)</summary>
        public void _OnTidy() { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(SyncCook), 0, 0f); }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す)</summary>
        public void _ToRest() { if ((stage > 0 || heat > 0f) && Mine()) Set(0, 0f); }

        private void Show()
        {
            if (looks != null) for (int i = 0; i < looks.Length; i++) if (looks[i] != null) looks[i].SetActive(i == Mathf.Min(stage, looks.Length - 1));
            if (holdFrom > 0 && item != null) item._Lock(stage < holdFrom);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (n == 0 || player == null || player.isLocal) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync() { if ((stage > 0 || heat > 0f) && Mine()) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncCook), stage, heat); }
    }
}
