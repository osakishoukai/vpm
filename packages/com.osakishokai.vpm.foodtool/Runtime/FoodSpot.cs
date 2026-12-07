// 食べ物のある所(鍋・ジャー・バット・皿・丼・椀)。FoodTool がここから取り、ここへ盛る。
//   鍋・ジャー・バット: infinite(取っても減らない)。pieces は空でよい(kinds に 1 つ名前を書く)
//   皿・丼: pieces に一口ずつの見た目を並べ、kinds に同じ順で食べ物の名前(FoodTool.loadNames と同じ言葉)。accepts で道具から盛れる
//   丼のご飯・汁のように段で減る物: stages(pieces[0]=残り1 … 最後=満。今の段だけを出す)
// 本物の持てる物(StickTo)に食べ物の名前を合言葉として書くと(卵 = Normal「卵」)、accepts の器の上で放した時に消えて、同じ名前の所が埋まる。卵・牛乳・粉 → ボウル
// 通信・遅れて来た人への配り直し込み。状態を決めるのは持ち主だけ。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.vpm.stick;

namespace com.osakishokai.vpm.foodtool
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class FoodSpot : UdonSharpBehaviour
    {
        [Tooltip("食べ物の名前。pieces と同じ順(FoodTool.loadNames と同じ言葉)。infinite で pieces が空なら 1 つ目だけ使う")]
        public string[] kinds;
        [Tooltip("一口ずつの見た目(30 個まで)。メッシュの真ん中がつまむ点")]
        public GameObject[] pieces;
        [Tooltip("取っても減らない(鍋・ジャー・バット)")]
        public bool infinite;
        [Tooltip("道具から盛れる(皿・丼・椀)")]
        public bool accepts;
        [Tooltip("最初から全部ある(外すと空から)")]
        public bool startFull = true;
        [Tooltip("段で減る(pieces[0]=残り1 … 最後=満。今の段だけを出す)。kinds は 1 つ目だけ使う")]
        public bool stages;
        [Tooltip("段の物: 1 杯で増える段(0 = 1 杯で満。1 = 1 段ずつ。おしるこ・大盛り)")]
        public int perScoop = 0;
        [Tooltip("盛った物を、道具の先にあった位置・向きのまま置く(外すと pieces の元の場所)")]
        public bool freePlace = true;
        [Tooltip("すくう・盛る所の中心。空ならこの物の位置")]
        public Transform mouth;
        [Tooltip("すくう・盛る所の広さ(m。半径)")]
        public float radius = 0.08f;

        [HideInInspector] public StickBase[] drops;

        [System.NonSerialized] public int mask;

        private Vector3[] pos, pos0;
        private Quaternion[] rot, rot0;
        private Renderer[] rends;
        private int n;
        private bool inited, changed;

        void Start() { _Init(); }

        public void _Init()
        {
            if (inited) return;
            inited = true;
            n = pieces == null ? 0 : Mathf.Min(pieces.Length, 30);
            pos = new Vector3[n]; rot = new Quaternion[n]; pos0 = new Vector3[n]; rot0 = new Quaternion[n]; rends = new Renderer[n];
            for (int i = 0; i < n; i++)
            {
                if (pieces[i] == null) continue;
                pos[i] = pos0[i] = pieces[i].transform.localPosition;
                rot[i] = rot0[i] = pieces[i].transform.localRotation;
                rends[i] = pieces[i].GetComponentInChildren<Renderer>(true);
            }
            mask = startFull ? (1 << n) - 1 : 0;
            Show();
        }

        public string _Kind(int i)
        {
            if (kinds == null || kinds.Length == 0) return "";
            if (stages || n == 0) return kinds[0];
            return i >= 0 && i < kinds.Length ? kinds[i] : "";
        }

        public Vector3 _Mouth() { return mouth != null ? mouth.position : transform.position; }

        private int Top()
        {
            for (int i = n - 1; i >= 0; i--) if ((mask & (1 << i)) != 0) return i;
            return -1;
        }

        /// <summary>at から reach 以内で取れる一口の番号(-1=無い)。距離は foundDistance</summary>
        [System.NonSerialized] public float foundDistance;
        public int _FindTake(Vector3 at, float reach, string[] names)
        {
            _Init();
            foundDistance = 999f;
            if (n == 0 || stages)
            {
                int top = n == 0 ? 0 : Top();
                if (top < 0 || (n == 0 && !infinite) || System.Array.IndexOf(names, _Kind(top)) < 0) return -1;
                float d = Mathf.Max(0f, Vector3.Distance(at, _Mouth()) - radius);
                if (d > reach) return -1;
                foundDistance = d;
                return top;
            }
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) == 0 || pieces[i] == null || System.Array.IndexOf(names, _Kind(i)) < 0) continue;
                float d = Vector3.Distance(at, rends[i] != null ? rends[i].bounds.center : pieces[i].transform.position);
                if (d > reach || d >= foundDistance) continue;
                foundDistance = d; best = i;
            }
            return best;
        }

        /// <summary>at で食べ物 kind を盛れる空きの番号(-1=盛れない)</summary>
        public int _FindPut(Vector3 at, float reach, string kind)
        {
            _Init();
            foundDistance = 999f;
            if (!accepts) return -1;
            float d = Mathf.Max(0f, Vector3.Distance(at, _Mouth()) - radius);
            if (d > reach) return -1;
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) != 0 || _Kind(i) != kind) continue;
                foundDistance = d;
                return i;
            }
            return -1;
        }

        /// <summary>段の物の一番上を 1 段取る(椀を Use で飲む等、作品の側から)。取った番号(-1=空)</summary>
        public int _TakeTop()
        {
            _Init();
            int i = Top();
            if (i >= 0) _Take(i);
            return i;
        }

        public void _Take(int i)
        {
            if (infinite) return;
            if (Networking.IsOwner(gameObject)) RequestTake(i);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestTake), i);
        }

        [NetworkCallable(20)]
        public void RequestTake(int i)
        {
            _Init();
            if (!Networking.IsOwner(gameObject) || infinite || i < 0 || i >= n || (mask & (1 << i)) == 0) return;
            mask &= ~(1 << i);
            Commit();
        }

        public void _Put(int i, Vector3 worldPos, Quaternion worldRot)
        {
            _Init();
            if (i < 0 || i >= n || pieces[i] == null) return;
            Vector3 lp = pos0[i];
            Quaternion lr = rot0[i];
            if (freePlace && !stages)
            {
                Transform p = pieces[i].transform.parent;
                lp = p.InverseTransformPoint(worldPos);
                lr = Quaternion.Inverse(p.rotation) * worldRot;
            }
            if (Networking.IsOwner(gameObject)) RequestPut(i, lp, lr);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestPut), i, lp, lr);
        }

        [NetworkCallable(20)]
        public void RequestPut(int i, Vector3 lp, Quaternion lr)
        {
            _Init();
            if (!Networking.IsOwner(gameObject) || !accepts || i < 0 || i >= n) return;
            if (stages) mask = (1 << (perScoop <= 0 ? n : Mathf.Min(n, Top() + 1 + perScoop))) - 1;
            else
            {
                // 同時に盛られて埋まっていたら、同じ食べ物の別の空きへ
                if ((mask & (1 << i)) != 0)
                {
                    string k = _Kind(i);
                    for (i = 0; i < n; i++) if ((mask & (1 << i)) == 0 && _Kind(i) == k) break;
                    if (i >= n) return;
                }
                mask |= 1 << i;
                pos[i] = lp; rot[i] = lr;
            }
            Commit();
        }

        /// <summary>全部埋まっているか(infinite はいつも)</summary>
        public bool _Full()
        {
            _Init();
            return infinite || (n > 0 && (stages ? Top() == n - 1 : mask == (1 << n) - 1));
        }

        /// <summary>満にする・空にする(誰の手元からでも呼べる)</summary>
        public void _Fill(bool full)
        {
            if (Networking.IsOwner(gameObject)) RequestFill(full);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestFill), full);
        }

        [NetworkCallable(10)]
        public void RequestFill(bool full)
        {
            _Init();
            if (!Networking.IsOwner(gameObject) || infinite) return;
            mask = full ? (1 << n) - 1 : 0;
            for (int i = 0; i < n; i++) { pos[i] = pos0[i]; rot[i] = rot0[i]; }
            Commit();
        }

        // 本物の材料が、この器の上で放された(放した人の手元)
        public void _OnStick()
        {
            for (int k = 0; k < drops.Length; k++)
            {
                StickTo it = drops[k] == null ? null : drops[k].stuck;
                if (it == null) continue;
                drops[k].stuck = null;
                int i = _FindPut(_Mouth(), 1f, drops[k].aikotoba);
                if (i < 0) continue;
                _Put(i, it.transform.position, it.transform.rotation);
                it._Eat();
            }
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。持ち主だけが戻す)</summary>
        public void _ToRest() { if (changed) _ResetSpot(); }

        /// <summary>片付け・作り直し(持ち主の手元で呼ぶ): 最初の状態に戻す</summary>
        public void _ResetSpot()
        {
            _Init();
            if (!Networking.IsOwner(gameObject)) return;
            mask = startFull ? (1 << n) - 1 : 0;
            for (int i = 0; i < n; i++) { pos[i] = pos0[i]; rot[i] = rot0[i]; }
            Commit();
        }

        /// <summary>器(StickTo)が片付いた: 中身も最初の状態へ(誰の手元からでも呼べる)</summary>
        public void _OnTidy() { SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestReset)); }

        [NetworkCallable(10)]
        public void RequestReset() { _ResetSpot(); }

        private void Commit()
        {
            changed = true;
            Show();
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncState), mask, pos, rot);
        }

        [NetworkCallable(20)]
        public void SyncState(int m, Vector3[] p, Quaternion[] r)
        {
            _Init();
            if (p == null || r == null || p.Length != n || r.Length != n) return;
            mask = m; pos = p; rot = r;
            changed = true;
            Show();
        }

        private void Show()
        {
            int top = stages ? Top() : -1;
            for (int i = 0; i < n; i++)
            {
                if (pieces[i] == null) continue;
                bool on = stages ? i == top : (mask & (1 << i)) != 0;
                if (on) { pieces[i].transform.localPosition = pos[i]; pieces[i].transform.localRotation = rot[i]; }
                if (pieces[i].activeSelf != on) pieces[i].SetActive(on);
            }
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (!changed || player == null || player.isLocal || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_LateSync), Random.Range(4f, 8f));
        }

        public void _LateSync()
        {
            if (Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(SyncState), mask, pos, rot);
        }
    }
}
