// StickTo をまとめて動かす物。ビルドと Play の時に StickSceneStep が 1 つ作る(手で置かない)。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace com.osakishokai.vpm.stick
{
    // ワゴンなど、他の U# が PostLateUpdate で動かす台の後に動かす
    [DefaultExecutionOrder(10000)]
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class StickHub : UdonSharpBehaviour
    {
        public StickBase[] bases;
        public StickTo[] items;
        [Tooltip("その StickBase が載っている持てる物(StickTo)の番号。動かない物は -1")]
        public int[] baseItem;
        [Tooltip("その StickBase が付いている持てる物(トングの先など)。無ければ空")]
        public VRC.SDK3.Components.VRCPickup[] basePickup;

        public AudioSource[] speakers;
        public AudioClip koto;
        public AudioClip boyon;

        [System.NonSerialized] public Vector3 foundPos;
        [System.NonSerialized] public Quaternion foundRot;

        private const float KeepAbove = 0.05f;
        private int[] riders;
        private int count;
        private bool[] on;
        private int[] doneAt;
        private Vector3[] lastPut;
        private float[] ownedSince;
        private int tick;
        private bool inited;
        private int[] floaters;

        void Start()
        {
            Init();
            int nf = 0;
            int[] f = new int[items.Length];
            for (int i = 0; i < items.Length; i++) if (items[i] != null) { items[i]._Init(); if (items[i].floatSeconds > 0f) { f[nf] = i; nf++; } }
            // 片付けの見回りは floatSeconds のある物だけ(全部 0 の置き場が何千個あっても 5 秒ごとの輪が重くならない)
            floaters = new int[nf];
            System.Array.Copy(f, floaters, nf);
            if (nf > 0) SendCustomEventDelayedSeconds(nameof(_TidyTick), 5f);
        }

        /// <summary>物 item と、その上に載っている物を全部、元の場所へ戻す</summary>
        public void _TidyTree(int item)
        {
            int[] list = new int[count + 1];
            int n = 0;
            for (int k = 0; k < count; k++)
            {
                int b = items[riders[k]].riding;
                if (b >= 0 && riders[k] != item && _Loops(item, b)) { list[n] = riders[k]; n++; }
            }
            list[n] = item;
            for (int k = 0; k <= n; k++) items[list[k]]._Respawn();
        }

        public void _TidyTick()
        {
            SendCustomEventDelayedSeconds(nameof(_TidyTick), 5f);
            for (int k = 0; k < floaters.Length; k++) items[floaters[k]]._Tidy();
        }

        // 遅れて来た人へ: 4 秒後から約 4 秒かけて、動いた物を順に配り直す。動いたかは配る時に見る(入った時に決めると、その人の読み込み中の最初の 1 回が届かない)
        private int late = -1;
        private bool lateAgain;
        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player != null && !player.isLocal) SendCustomEventDelayedSeconds(nameof(_LateStart), 4f);
        }

        public void _LateStart()
        {
            if (late >= 0) { lateAgain = true; return; }
            late = 0;
            _LateTick();
        }

        public void _LateTick()
        {
            for (int k = items.Length / 40; k >= 0 && late < items.Length; k--, late++) if (items[late] != null) items[late]._LateSync();
            if (late >= items.Length)
            {
                late = lateAgain ? 0 : -1;
                lateAgain = false;
                if (late < 0) return;
            }
            SendCustomEventDelayedSeconds(nameof(_LateTick), 0.1f);
        }

        // リスポーンした人の体に着いている物を外す(本人の手元で。手に持った物・付いて来るお盆はそのまま)
        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            for (int i = 0; i < items.Length; i++) if (items[i] != null && items[i]._WornBy(player.playerId)) _TidyTree(i);
        }

        // デスクトップの G: 自分に付いて来ている物を下ろす(持っている物の G は VRChat が放す)
        private void PutKey()
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null || me.IsUserInVR()) return;
            for (int i = 0; i < items.Length; i++) if (items[i] != null && items[i]._Follows(me.playerId)) items[i]._PutDown();
        }

        private void Init()
        {
            if (inited) return;
            inited = true;
            int n = items.Length;
            riders = new int[n]; on = new bool[n]; doneAt = new int[n]; lastPut = new Vector3[n]; ownedSince = new float[n];
        }

        /// <summary>物 item が相手 b に載ると輪になるか(自分に載っている物に載る)</summary>
        public bool _Loops(int item, int b)
        {
            for (int d = 0; d < 16 && b >= 0; d++)
            {
                int c = baseItem[b];
                if (c < 0) return false;
                if (c == item) return true;
                b = items[c].riding;
            }
            return b >= 0;
        }

        /// <summary>今の位置の item がくっつく相手の番号(-1=無い)。相手から見た置き場は foundPos・foundRot</summary>
        public int _Find(StickTo item, string word, StickHow how)
        {
            Init();
            bool keep = how == StickHow.Keep;
            bool fix = how == StickHow.Fixed;
            Transform t = item.transform;
            Vector3 pos = t.position;
            Quaternion rot = t.rotation;
            Vector3 center = pos + rot * item.boxCenter;
            int best = -1;
            float bestD = 999f;
            for (int i = 0; i < bases.Length; i++)
            {
                StickBase b = bases[i];
                if (b == null || b.onCall || b.aikotoba != word || !b.gameObject.activeInHierarchy || _Loops(item.index, i)) continue;
                if (fix && _Taken(i, item.index)) continue;
                Transform bt = b.transform;
                Quaternion inv = Quaternion.Inverse(bt.rotation);
                Vector3 c = inv * (center - bt.position) - b.surface;
                Vector2 h = b.half;
                if (b.round) { float u = c.x / h.x, v = c.z / h.y; if (u * u + v * v > 1f) continue; }
                else if (Mathf.Abs(c.x) > h.x || Mathf.Abs(c.z) > h.y) continue;
                Quaternion r = inv * rot;
                Vector3 lp = inv * (pos - bt.position);
                float y = lp.y + item._Lowest(r, Vector3.up) - b.surface.y;
                if (y < -b.below || y > (keep ? Mathf.Min(KeepAbove, b.above) : b.above)) continue;
                float d = Mathf.Abs(y);
                if (d >= bestD) continue;
                bestD = d; best = i;
                if (keep) { foundPos = lp; foundRot = r; continue; }
                foundRot = item._Upright(r, Vector3.up);
                if (fix) { c.x = 0f; c.z = 0f; }
                // 縁から出る分だけ内へ。相手より大きい物は、中心が半分より外へ出ない所まで(真ん中へは寄せない)
                float w = new Vector2(item.boxHalf.x, item.boxHalf.z).magnitude * 0.7f;
                float mx = Mathf.Max(h.x - w, h.x * 0.5f), mz = Mathf.Max(h.y - w, h.y * 0.5f);
                if (b.round)
                {
                    float q = Mathf.Sqrt((c.x / mx) * (c.x / mx) + (c.z / mz) * (c.z / mz));
                    if (q > 1f) { c.x /= q; c.z /= q; }
                }
                else { c.x = Mathf.Clamp(c.x, -mx, mx); c.z = Mathf.Clamp(c.z, -mz, mz); }
                Vector3 off = foundRot * item.boxCenter;
                foundPos = new Vector3(b.surface.x + c.x - off.x, b.surface.y - item._Lowest(foundRot, Vector3.up), b.surface.z + c.z - off.z);
            }
            return best;
        }

        // 相手 b に、自分以外の物がもう載っているか
        public bool _Taken(int b, int self)
        {
            for (int k = 0; k < count; k++) if (riders[k] != self && items[riders[k]].riding == b) return true;
            return false;
        }

        private int nextSpeaker;
        public void _Koto(AudioClip clip, float volume, Vector3 at)
        {
            if (clip == null) clip = koto;
            if (clip == null || speakers == null || speakers.Length == 0 || volume <= 0f) return;
            AudioSource s = speakers[nextSpeaker];
            nextSpeaker = (nextSpeaker + 1) % speakers.Length;
            if (s == null) return;
            s.transform.position = at;
            s.pitch = Random.Range(0.95f, 1.06f);
            s.PlayOneShot(clip, volume);
        }

        public void _SetRide(int i, bool ride)
        {
            Init();
            if (i < 0 || i >= on.Length) return;
            if (ride && !on[i]) { riders[count] = i; count++; }
            else if (!ride && on[i])
                for (int k = 0; k < count; k++) if (riders[k] == i) { count--; riders[k] = riders[count]; break; }
            on[i] = ride;
            if (ride) { ownedSince[i] = Time.time; if (items[i].riding >= 0) Put(i); }
        }

        private void Put(int i)
        {
            StickTo it = items[i];
            Transform b = bases[it.riding].transform;
            it.transform.SetPositionAndRotation(b.position + b.rotation * it.ridePos, b.rotation * it.rideRot);
            lastPut[i] = it.transform.position;
        }

        // 手・アバターの動きが決まった後に動かす。下に敷かれた物から先に
        public override void PostLateUpdate()
        {
            if (count == 0) return;
            if (Input.GetKeyDown(KeyCode.G)) PutKey();
            tick++;
            for (int k = count - 1; k >= 0; k--)
            {
                if (k >= count) continue;
                int i = riders[k];
                for (int guard = 0; guard < 16 && doneAt[i] != tick; guard++)
                {
                    // 一番下のまだの物まで降りて置き、元の物まで繰り返す
                    int low = i;
                    for (int d = 0; d < 16; d++)
                    {
                        if (items[low].riding < 0) break;   // 人の手が親
                        int c = baseItem[items[low].riding];
                        if (c < 0 || !on[c] || doneAt[c] == tick) break;
                        low = c;
                    }
                    doneAt[low] = tick;
                    Step(low);
                    if (!on[i]) break;
                }
            }
        }

        private void Step(int i)
        {
            StickTo it = items[i];
            if (it == null) return;
            if (it.riding <= -100) { it._FollowHand(); return; }
            if (it._IsHeld()) return;
            // 持ち主の手元で、自分が置いた所から 5cm 以上動いていたら、他の仕掛け(Respawn 等)が動かした。持ち主になって 1 秒は見ない(同期の遅れと区別する)
            if (!it._Mine()) ownedSince[i] = Time.time;
            else if (Time.time - ownedSince[i] > 1f && (it.transform.position - lastPut[i]).sqrMagnitude > 0.0025f)
            {
                it._Moved();
                return;
            }
            Put(i);
        }
    }
}
