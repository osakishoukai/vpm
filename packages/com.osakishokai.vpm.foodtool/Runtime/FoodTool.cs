// すくう・つまむ・食べる道具(お玉・しゃもじ・トング・箸・レンゲ・フォーク)。持てる物に付ける。
// 先に載せる物(loads)は道具の子なので、動かしても外れない。FoodSpot への配線はビルドと Play の時に自動。
// 欄は 2 つ: くっつける時 get(さわる / Use)・付いている時の Use use(はなす / たべる / 他の物にくっつける)。組み合わせは自由
//   お玉・しゃもじ: Touch・Give。鍋に触れるとすくい、器に触れるか Use で盛る。届く器が無ければ付いたまま
//   トング:         Use・Release・腕 armA/armB。Use でつまみ、もう一度 Use で放す(器の上なら盛る。器の外なら、道具の子の一口は消え、本物は手で放したのと同じ)
//   箸・レンゲ・スプーン・フォーク: Touch・Eat。触れると食べ物がくっつき、Use で食べる(音・粒、縮みながら消える)
// 混ぜるだけの菜箸は FoodTool にしない(FoodCook の頭)
// StickTo に Keep「トング」を書いた本物の持てる物(パンなど)は、トングの Use でつまみ、もう一度 Use で、手で放した時と同じにくっつく。
// Keep「箸」を書いた本物は、箸に触れるとくっつき、Use で食べる。
// 取れる所に先が来ると、手が小さく震えて Use の字が変わる。デスクトップは deskReach まで届く(Use だけ)。
// 食べるのは Use した時だけ(口に近づけても食べない)。減らない所(FoodSpot.infinite)からは、食べる道具では取らない。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.vpm.audiopool;
using com.osakishokai.vpm.stick;

namespace com.osakishokai.vpm.foodtool
{
    public enum FoodGet { Touch, Use }
    public enum FoodUse { Release, Eat, Give }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class FoodTool : UdonSharpBehaviour
    {
        [Tooltip("つまむ・すくう点")]
        public Transform tip;
        [Tooltip("先に載る一口の見た目(道具の子。1 つだけ出る)")]
        public GameObject[] loads;
        [Tooltip("loads と同じ順の食べ物の名前(FoodSpot.kinds と同じ言葉)")]
        public string[] loadNames;
        [Tooltip("loads と同じ順: 食べた後に残る物の名前(春巻き → 半分の春巻き)。空なら無くなる")]
        public string[] afterEat;
        [Tooltip("くっつける時。Touch=さわる(お玉・しゃもじ・箸・レンゲ) / Use=Use でつまむ(トング)")]
        public FoodGet get = FoodGet.Touch;
        [Tooltip("付いている時の Use。Release=はなす(トング) / Eat=たべる(箸・レンゲ・フォーク) / Give=他の物にくっつける(お玉・しゃもじ)")]
        public FoodUse use = FoodUse.Eat;
        [Tooltip("先からこの距離(m)以内なら取れる・盛れる")]
        public float reach = 0.045f;
        [Tooltip("デスクトップの人が Use した時に届く距離(m)")]
        public float deskReach = 0.6f;

        [Tooltip("この合言葉を StickTo に持つ本物の持てる物を付ける。空なら、トング=「トング」・食べる道具=「箸」・お玉=付けない")]
        public string gripWord = "";

        [Header("トングの腕(Y 軸で開閉。A は +、B は -。0 で閉じ)")]
        public Transform armA;
        public Transform armB;
        public float armOpenDeg = 14f;
        public float armHoldDeg = 6f;

        [Header("音と粒(空でよい)")]
        public AudioPool audioPool;
        public AudioClip takeClip;
        public AudioClip putClip;
        public AudioClip eatClip;
        [Tooltip("loads と同じ順: 食べた時の音を変える物(麺はすする音)。空の所は eatClip")]
        public AudioClip[] eatClips;
        public ParticleSystem eatFx;

        [HideInInspector] public FoodSpot[] spots;
        [HideInInspector] public StickTo[] grips;
        [HideInInspector] public StickBase gripBase;

        /// <summary>先に載っている物の番号(loads)。-1 = 空、-2 = 本物(StickTo)をつまんでいる</summary>
        [System.NonSerialized] public int load = -1;

        private VRCPickup pickup;
        private bool eats, touch;
        private bool inited, looping, armed = true, near;
        private FoodSpot found;
        private StickTo foundGrip, grip;
        private float gripAt;
        private int eating = -1;
        private float eatAt;
        private Vector3 eatScale;
        private int foundPiece;

        void Start() { _Init(); }

        public void _Init()
        {
            if (inited) return;
            inited = true;
            eats = use == FoodUse.Eat;
            touch = get == FoodGet.Touch;
            pickup = (VRCPickup)GetComponent(typeof(VRCPickup));
            Apply(load);
        }

        private bool Apply(int v)
        {
            if (v < -2 || v >= loads.Length) return false;
            load = v;
            // 食べている物は縮みきってから次を出す
            if (eating < 0) for (int i = 0; i < loads.Length; i++) if (loads[i] != null && loads[i].activeSelf != (i == v)) loads[i].SetActive(i == v);
            ShowHand();
            return true;
        }

        private void ShowHand()
        {
            bool held = pickup != null && pickup.IsHeld;
            float deg = load != -1 ? armHoldDeg : held ? armOpenDeg : 0f;
            if (armA != null) armA.localRotation = Quaternion.Euler(0f, deg, 0f);
            if (armB != null) armB.localRotation = Quaternion.Euler(0f, -deg, 0f);
            if (pickup != null) pickup.UseText = load == -2 ? (eats ? "食べる" : use == FoodUse.Give ? "置く" : "はなす") : load < 0 ? (near ? (touch ? "すくえる" : "つまめる") : (touch ? "すくう" : "つまむ")) : eats ? "食べる" : near || use == FoodUse.Give ? "盛る" : "はなす";
        }

        private bool Desktop()
        {
            VRCPlayerApi p = Networking.LocalPlayer;
            return p != null && !p.IsUserInVR();
        }

        // 取れる所・盛れる所を探す(一番近い物)
        private bool Find(float r)
        {
            found = null; foundGrip = null;
            if (tip == null || spots == null || (load != -1 && eats)) return false;
            Vector3 at = tip.position;
            float best = 999f;
            for (int k = 0; k < spots.Length; k++)
            {
                FoodSpot s = spots[k];
                if (s == null || !s.gameObject.activeInHierarchy) continue;
                int i;
                if (load >= 0) i = s._FindPut(at, r, loadNames[load]);
                else
                {
                    if (eats && s.infinite) continue;
                    if (touch && !eats && s.accepts) continue;   // お玉は、盛った器からすくい返さない
                    i = s._FindTake(at, r, loadNames);
                }
                if (i < 0 || s.foundDistance >= best) continue;
                best = s.foundDistance; found = s; foundPiece = i;
            }
            if (load == -1 && gripBase != null && grips != null)
                for (int k = 0; k < grips.Length; k++)
                {
                    StickTo g = grips[k];
                    if (g == null || !g.gameObject.activeInHierarchy || g.riding == StickTo.Gone || g.locked || g._IsHeld() || g.transform == transform) continue;
                    // 先から物の箱までの距離
                    Vector3 l = Quaternion.Inverse(g.transform.rotation) * (at - g.transform.position) - g.boxCenter;
                    Vector3 h = g.boxHalf;
                    float d = new Vector3(Mathf.Max(0f, Mathf.Abs(l.x) - h.x), Mathf.Max(0f, Mathf.Abs(l.y) - h.y), Mathf.Max(0f, Mathf.Abs(l.z) - h.z)).magnitude;
                    if (d > r || d >= best) continue;
                    best = d; foundGrip = g; found = null;
                }
            return found != null || foundGrip != null;
        }

        private bool Act()
        {
            armed = false;
            if (foundGrip != null)
            {
                grip = foundGrip;
                gripAt = Time.time;
                grip._Grab(gripBase.index);
                Set(-2, 1);
                return true;
            }
            if (found == null) return false;
            if (load >= 0)
            {
                Transform t = loads[load] != null ? loads[load].transform : tip;
                found._Put(foundPiece, t.position, t.rotation);
                Set(-1, 2);
                return true;
            }
            int v = System.Array.IndexOf(loadNames, found._Kind(foundPiece));
            if (v < 0) return false;
            found._Take(foundPiece);
            Set(v, 1);
            return true;
        }

        public override void OnPickupUseDown() { _Use(); }

        /// <summary>Use: 食べる / つまむ・すくう / 盛る・放す</summary>
        public void _Use()
        {
            _Init();
            if (!Networking.IsOwner(gameObject)) return;
            if (load >= 0 && eats)
            {
                armed = false;
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(PlayEat), load);
                string next = afterEat != null && load < afterEat.Length ? afterEat[load] : "";
                Set(string.IsNullOrEmpty(next) ? -1 : System.Array.IndexOf(loadNames, next), 0);
                return;
            }
            if (load == -2 && eats)
            {
                armed = false;
                FindGrip();
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(PlayEat), -1);
                if (grip != null) grip._Eat();
                grip = null;
                Set(-1, 0);
                return;
            }
            if (load == -2) { FindGrip(); if (use != FoodUse.Give || grip == null || grip._Reaches()) LetGo(); return; }
            if (Find(Desktop() ? deskReach : reach)) Act();
            else if (load >= 0 && use != FoodUse.Give) Set(-1, 2);
        }

        // 先に付いている本物。grip はつまんだ人の手元だけの値なので、別の人が持った道具では、先に載っている物から探す
        private bool FindGrip()
        {
            if (grip != null && (Time.time - gripAt <= 2f || grip.riding == gripBase.index)) return true;
            grip = null;
            if (gripBase == null || grips == null) return false;
            for (int k = 0; k < grips.Length && grip == null; k++) if (grips[k] != null && grips[k].riding == gripBase.index) grip = grips[k];
            return grip != null;
        }

        private void LetGo()
        {
            FindGrip();
            if (grip != null) grip._Release(gripBase.index);
            grip = null;
            Set(-1, 0);
        }

        public override void OnPickup()
        {
            _Init();
            ShowHand();
            if (looping) return;
            looping = true;
            SendCustomEventDelayedSeconds(nameof(_Tick), 0.1f);
        }

        public override void OnDrop()
        {
            near = false;
            if (load == -2 && Networking.IsOwner(gameObject)) LetGo();
            ShowHand();
        }

        // 持っている人の手元だけ
        public void _Tick()
        {
            if (pickup == null || !pickup.IsHeld || !Networking.IsOwner(gameObject)) { looping = false; return; }
            SendCustomEventDelayedSeconds(nameof(_Tick), 0.1f);
            _Step();
        }

        /// <summary>1 歩: 先の届く所を見て、触れただけで働く道具は働く</summary>
        public void _Step()
        {
            if (load == -2)
            {
                // つまんだ物を誰かが手で取った
                if (!FindGrip()) Set(-1, 0);
                return;
            }
            bool hit = Find(reach);
            if (hit && touch && armed) { Act(); hit = false; }
            // すくった・盛った・食べた後は、いったん離れるまで次をしない
            else if (!hit) armed = true;
            if (hit == near) return;
            near = hit;
            if (near && !touch && pickup != null) pickup.PlayHaptics();
            ShowHand();
        }

        private void Set(int v, int sound)
        {
            if (!Apply(v)) return;
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncLoad), v, sound);
            PlaySound(sound);
        }

        [NetworkCallable(20)]
        public void SyncLoad(int v, int sound)
        {
            _Init();
            if (Apply(v)) PlaySound(sound);
        }

        private void PlaySound(int s)
        {
            AudioClip c = s == 1 ? takeClip : s == 2 ? putClip : null;
            if (audioPool != null && c != null) audioPool.PlayPitched(c, tip != null ? tip : transform, true, Random.Range(0.95f, 1.07f));
        }

        [NetworkCallable(20)]
        public void PlayEat(int v)
        {
            AudioClip c = eatClips != null && v >= 0 && v < eatClips.Length && eatClips[v] != null ? eatClips[v] : eatClip;
            Transform at = tip != null ? tip : transform;
            if (audioPool != null && c != null) audioPool.PlayPitched(c, at, true, Random.Range(0.95f, 1.07f));
            if (v >= 0 && v < loads.Length && loads[v] != null)
            {
                EndEat();
                eating = v; eatAt = Time.time; eatScale = loads[v].transform.localScale;
                loads[v].SetActive(true);
                _EatTick();
            }
            if (eatFx != null) { eatFx.transform.position = at.position; eatFx.Play(); }
        }

        private void EndEat()
        {
            if (eating < 0) return;
            loads[eating].transform.localScale = eatScale;
            eating = -1;
            Apply(load);
        }

        // 食べた一口が 0.2 秒で縮んで消える
        public void _EatTick()
        {
            if (eating < 0) return;
            float k = 1f - (Time.time - eatAt) / 0.2f;
            if (k <= 0f) { EndEat(); return; }
            loads[eating].transform.localScale = eatScale * k;
            SendCustomEventDelayedFrames(nameof(_EatTick), 1);
        }

        /// <summary>片付け(持ち主の手元で呼ぶ): 先の物を捨てる</summary>
        public void _ResetTool()
        {
            _Init();
            if (!Networking.IsOwner(gameObject)) return;
            if (load == -2) LetGo();
            else if (load >= 0) Set(-1, 0);
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す)。StickTo の付いた道具の場所は StickTo が戻す</summary>
        public void _ToRest()
        {
            _ResetTool();
            if (!Networking.IsOwner(gameObject) || GetComponent<StickTo>() != null) return;
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (pickup != null && pickup.IsHeld) pickup.Drop();
            if (os != null) os.Respawn();
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync()
        {
            if (load != -1 && Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncLoad), load, 0);
        }
    }
}
