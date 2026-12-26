using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon.Common.Interfaces;
using VRC.SDK3.UdonNetworkCalling;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkVessel : UdonSharpBehaviour
    {
        [Header("参照")]
        public Renderer drinkRenderer;
        public DrinkTable table;
        [Tooltip("器の口(DrinkMouth の付いた見えない板。液面へ動かす)")]
        public Transform mouth;
        public VRCPickup pickup;
        public VRCObjectSync objectSync;
        public AudioSource audioSource;
        [Tooltip("乾杯の音だけを鳴らす音源(液量で高さを変えるので、他の音と分ける)")]
        public AudioSource toastSource;
        public DrinkBaseLogger logger;

        [Header("音")]
        public AudioClip[] clinkClips;
        public AudioClip gulpClip;
        public AudioClip fizzClip;
        [Tooltip("炭酸の音を鳴らす(飲んだ時・揺らした時のシュワー)")]
        public bool carbonated = true;
        [Tooltip("氷入り(振るとカランと鳴る)")]
        public bool hasIce = true;
        [Tooltip("揺らした時のシュワー(短い音)")]
        public AudioClip shakeFizzClip;
        [Tooltip("反転がこの回数たまったら鳴る(2 = 行って戻って行く)")]
        public float fizzShakeReversals = 2f;
        [Tooltip("揺らした時のシュワーの間隔の最短(秒)")]
        public float fizzShakeInterval = 2f;
        public AudioClip iceInClip;
        [Tooltip("器同士がぶつかった時の音")]
        public AudioClip toastClip;
        [Tooltip("この相対速度(m/s)より遅く触れた時は鳴らさない")]
        public float toastMinSpeed = 0.08f;
        [Tooltip("ぶつけた時に乾杯の音を鳴らす器(ガラス・陶器)。紙コップは切る。相手が切っていても鳴らさない")]
        public bool clinks = true;

        [Header("受け皿")]
        [Tooltip("初めとリセットの時に載っている受け皿(ソーサー・茶托)。無ければ空")]
        public DrinkSaucer homeSaucer;
        [HideInInspector] public DrinkSaucer[] saucers;   // ワールドの全部のソーサー。ビルドと Play で DrinkSaucerProcessor が入れる
        [HideInInspector] public MeshFilter liquidFilter;   // 空の器を器の面だけで描くための差し替え先。ビルドと Play で DrinkBareMeshProcessor が入れる
        [HideInInspector] public Mesh fullMesh;
        [HideInInspector] public Mesh bareMesh;
        [System.NonSerialized] public DrinkSaucer seat;

        [System.NonSerialized] public DrinkModifier bag;
        private float homeYaw;

        [Header("器(メッシュの空間)")]
        [Tooltip("液が入れる高さの上限 = 縁")]
        public float rimY = 3.0f;

        [Header("飲む")]
        [Tooltip("Use 1回で飲む量(満杯 = 1)")]
        public float sipAmount = 0.2f;
        [Tooltip("飲む速さ(満杯 = 1 / 秒)")]
        public float sipRate = 0.3f;
        // 飲む・注ぐ時に泡が減る割合(1 で液と同じ割合。小さいほど泡が後に残る)
        private const float FoamLoss = 0.55f;

        [Header("振る・混ぜる")]
        [Tooltip("器の加速度(なめらかにした物。m/s²)がこれを超えたら氷が鳴る・2層が混ざる")]
        public float shakeAccel = 7f;
        public float clinkInterval = 0.13f;
        [Tooltip("一番下の氷の中心の高さ(メッシュの空間。角氷・クラッシュアイス)。液面がこれより下がると氷は全部縮んで消えるので、振っても鳴らさない")]
        public float cubesLowY = 0.70f, crushedLowY = 0.31f;
        [Tooltip("満杯の氷を入れた時に上がる液の量(器いっぱい = 1)")]
        public float iceDisplace = 0.3f;
        [Tooltip("氷の量 0, 1/8 … 1 の時の、見える氷の山の上の高さ(液の空間)。液が多いと山を液面まで浮かせる")]
        public float[] iceTops;
        [Tooltip("角氷の辺(液の空間)。浮いた氷が液面から出る分を決める")]
        public float iceCube = 0.5f;
        [Tooltip("2層が混ざる振りの強さ(加速度 m/s²)。氷が鳴る shakeAccel より強く振らないと混ざらない")]
        public float mixAccel = 14f;
        [Tooltip("振っている間、上の層がこの割合 / 秒で下へ混ざる")]
        public float mixSpeed = 0.6f;
        [Tooltip("回す(液を渦にする)速さ(rad/s)がこれを超えたら混ざる")]
        public float mixSwirl = 8f;

        [Header("始まり")]
        [Tooltip("始まり・リセットで空にする(切ると、startId の飲み物で満杯)")]
        public bool resetToEmpty = true;
        public int startId = 0;

        [Header("注ぎ口(急須・ティーポット・ミルク入れ。無ければ傾けた分はこぼれるだけ)")]
        [Tooltip("注ぐ滴。DrinkPourer が付いている")]
        public ParticleSystem pourStream;
        public DrinkPourer pourPourer;
        [Tooltip("注ぎ口の先")]
        public Transform spout;
        [Tooltip("注ぐ速さ(器いっぱい = 1 / 秒)")]
        public float pourFlow = 0.35f;
        [Tooltip("傾けた時、入っていられる量より多い分(これから出ていく分)を、どれだけ器の中に描くか(0 = 描かない、1 = 全部描く)")]
        public float pourShow = 0.3f;
        public AudioSource pourSource;
        private float lastPourTime = -10f;
        [Tooltip("湯気(温かい飲み物が入っている間だけ出す)")]
        public ParticleSystem steam;
        private bool steamOn;
        [Tooltip("注ぎ口の湯気(温かい物を注いでいる間だけ出す)")]
        public ParticleSystem pourSteam;
        private bool pourSteamOn;
        private float iceBubblesBase;
        [Tooltip("この角度(度)までの傾きではこぼれない(持って歩く時の手の傾き)。注ぎ口のある器には効かない")]
        public float spillFree = 14f;
        [Tooltip("注いでも減らない(中の見えない温かい物のポット)")]
        public bool endless;
        [Tooltip("減らない器が、どれだけ入っている器として注ぐか(器いっぱい = 1。小さいほど深く傾けないと出ない)")]
        public float endlessPour = 0.55f;
        [Tooltip("持って Use を長押しすると満杯に戻す(注ぐ器)")]
        public bool refillable;
        [Tooltip("長押しの秒数")]
        public float refillSeconds = 2.5f;
        [Tooltip("長押しの間だけ出す輪(持っている人にだけ見える)")]
        public GameObject refillGauge;
        [Tooltip("輪の満ちる部分(Image の fillAmount)")]
        public UnityEngine.UI.Image refillFill;
        [Header("茶葉(急須)")]
        [Tooltip("茶缶(DrinkTeaCaddy)を振りかけると、出るお茶が缶のお茶に変わる")]
        public bool takesLeaves;
        [Tooltip("茶葉を入れている間だけ外れる蓋。無ければ空")]
        public GameObject leafLid;
        private DrinkTeaCaddy leafFrom;
        private bool charging;
        private float chargeT;
        private bool pourOn;

        private const int LMax = 4;
        private float[] vL = new float[4];
        private int[] idL = new int[] { -1, -1, -1, -1 };
        private Vector3[] sigL = new Vector3[4];
        private float[] scatL = new float[4], wallL = new float[4], spaceL = new float[4];
        private int nL;
        private Vector4[] lsig = new Vector4[4];
        private float iceCubes, iceCrushed;

        private float heat;

        private int sipSeq, heardSipSeq;
        private float sipLeft;
        private bool gotState;
        private float lastIceSe = -10f;

        private float visVol = 1f, iceTop = 1f, lastVis = 1f, shownVolume = -1f;
        private bool grewSinceShown, iceChanged, resetChanged;
        private float radius = 0.93f, bottom = 0.25f, level = 2.3f;
        private MaterialPropertyBlock mpb;
        private bool dirtyVisual = true;

        private Vector3 lastPos, lastVel;
        private Quaternion lastRot;
        private float lastClink = -10f, lastDrinkSe = -10f, lastToast = -10f;

        [Header("揺れ")]
        [Tooltip("水面の揺れの速さ(rad/s)")]
        public float sloshOmega = 16f;
        [Tooltip("水面の揺れの減衰(0=減らない 1=臨界)")]
        public float sloshDamping = 0.12f;
        private Vector3 sVel, sAcc;
        private Vector3 tilt, tiltV;
        private float swirl, iceOmega, swirlRel;
        private float sAng;
        private float lastShakeFizz = -10f;
        private float shakeRev, shakePeak, lastPeakTime = -10f;
        private Vector3 lastPeakDir;
        private bool mixing;

        private void Start()
        {
            mpb = new MaterialPropertyBlock();
            if (drinkRenderer != null)
            {
                Material m = drinkRenderer.sharedMaterial;
                radius = m.GetFloat("_Radius");
                bottom = m.GetFloat("_Bottom");
                level = m.GetFloat("_Level");
                iceBubblesBase = m.GetFloat("_IceBubbles");

                float top = m.GetFloat("_ProfTop");
                if (top > bottom)
                {
                    Vector4 a = m.GetVector("_ProfA"), b = m.GetVector("_ProfB"), c = m.GetVector("_ProfC"), d = m.GetVector("_ProfD");
                    profR = new float[] { a.x, a.y, a.z, a.w, b.x, b.y, b.z, b.w, c.x, c.y, c.z, c.w, d.x, d.y, d.z, d.w };
                    profTop = top;
                    rimR = RadiusAt(rimY);
                    float mx = 0f;
                    for (int i = 0; i < 16; i++) mx = Mathf.Max(mx, profR[i]);
                    radius = mx;
                    profLevelVol = 0f;
                    float dy = (level - bottom) / ProfSlabs;
                    for (int k = 0; k < ProfSlabs; k++) { float r = RadiusAt(bottom + (k + 0.5f) * dy); profLevelVol += r * r * dy; }
                }
                else rimR = radius;
            }
            InitState();
            if (homeSaucer != null)
            {
                homeYaw = (Quaternion.Inverse(homeSaucer.transform.rotation) * transform.rotation).eulerAngles.y;
                SeatOn(homeSaucer, homeYaw);
            }
            lastPos = transform.position;
            lastRot = transform.rotation;
            ApplyVisual();
        }

        private void InitState()
        {
            ClearLayers(); iceCubes = 0f; iceCrushed = 0f; heat = 0f;
            if (!resetToEmpty && table != null && table.Has(startId))
            {
                heat = table.HotOf(startId) ? 1f : 0f;

                int un = table.UnderOf(startId);
                if (un >= 0 && table.Has(un)) { float f = table.underFrac[startId]; Push(un, f); Push(startId, 1f - f); }
                else Push(startId, 1f);
            }
            visVol = Volume();
            resetChanged = true;
            dirtyVisual = true;
        }

        private float Volume() { float t = 0f; for (int k = 0; k < nL; k++) t += vL[k]; return t; }
        private float IceAmount() { return iceCubes + iceCrushed; }
        private int TopId() { return nL > 0 ? idL[nL - 1] : -1; }

        private float SpaceSum() { float t = 0f; for (int k = 0; k < nL; k++) t += spaceL[k] * vL[k]; return t; }

        private void ClearLayers()
        {
            for (int k = 0; k < LMax; k++) { vL[k] = 0f; idL[k] = -1; }
            nL = 0;
        }

        private void SetLayerAt(int k, int id)
        {
            Vector3 s = Vector3.zero; float sc = 0f, w = 0f, sp = 0f;
            if (table != null && table.Has(id)) { s = table.sigma[id]; sc = table.scat[id]; w = table.wall[id]; sp = table.space[id]; }
            idL[k] = id; sigL[k] = s; scatL[k] = sc; wallL[k] = w; spaceL[k] = sp;
        }

        private void Push(int id, float a)
        {
            if (nL >= LMax) return;
            SetLayerAt(nL, id); vL[nL] = a; nL++;
        }

        private void MixInto(int k, int id, float a)
        {
            if (table == null || !table.Has(id)) return;
            float w = a / Mathf.Max(vL[k] + a, 1e-5f);
            sigL[k] = Vector3.Lerp(sigL[k], table.sigma[id], w);
            scatL[k] = Mathf.Lerp(scatL[k], table.scat[id], w);
            wallL[k] = Mathf.Lerp(wallL[k], table.wall[id], w);
            spaceL[k] = Mathf.Lerp(spaceL[k], table.space[id], w);
            vL[k] += a;
        }

        private void OnParticleCollision(GameObject other)
        {
            if (other == null) return;
            DrinkPourer p = other.GetComponent<DrinkPourer>();
            if (p != null) ReceiveStream(p);
        }

        public void ReceiveStream(DrinkPourer p)
        {
            // 滴は全員の手元で当たるので、氷も手元で入れる(送らない)
            if (p.ice && Volume() <= 1e-4f && IceAmount() <= 0.01f && AcceptsIce() && table != null && table.Has(p.drinkId)) LocalIce();
            ReceivePourHeat(p.drinkId, p.rate * Time.deltaTime, p.topOnly, p.HeatOf());
        }

        private int lastPourFrame = -1, lastPourId = -1;

        private int pendingId = -1, pendingFrom = -1;
        private float brew = 1f;
        [Tooltip("甘さ: 溶けたシロップの量(器の満杯 = 1)。飲むと同じ割合で減る")]
        [HideInInspector] public float sweet;

        public void ApplyModifier(int id, bool steep)
        {
            if (table == null || !table.Has(id)) return;
            if (Volume() <= 1e-4f) { pendingId = id; pendingFrom = -1; brew = steep ? 0f : 1f; return; }
            bool same = true;
            for (int k = 0; k < nL; k++) if (idL[k] != id) same = false;
            if (same) return;
            pendingId = -1;
            float tot = Volume();
            ClearLayers();
            Push(id, tot);
            brew = steep ? 0f : 1f;
            dirtyVisual = true;
        }

        public bool IsOnly(int id)
        {
            for (int k = 0; k < nL; k++) if (idL[k] != id) return false;
            return nL > 0;
        }

        /// <summary>茶葉を振りかけられた(全員の手元)。中身のお茶が変わる。温かさは変わらない</summary>
        [NetworkCallable(10)]
        public void Net_Leaves(int id)
        {
            if (!takesLeaves) return;
            ApplyModifier(id, false);
            if (logger != null) logger.Log("vessel=" + name + " leaves id=" + id);
        }

        public void OpenForLeaves(DrinkTeaCaddy c) { leafFrom = c; if (leafLid != null) leafLid.SetActive(false); }
        public void CloseForLeaves(DrinkTeaCaddy c) { if (leafFrom != c) return; leafFrom = null; if (leafLid != null) leafLid.SetActive(true); }

        // 器に付いたティーバッグの場所: 立てた時の水面の高さの、器の軸の上(器を傾けても揺らしても器からずれない)
        private float bagVol = -1f, bagY;
        public Vector3 BagPoint()
        {
            if (drinkRenderer == null) return transform.position;
            if (bagVol != visVol) { bagVol = visVol; bagY = visVol > 1e-4f ? Mathf.Clamp(SolvePlane(visVol, Vector3.up), bottom, rimY) : bottom; }
            return drinkRenderer.transform.TransformPoint(new Vector3(0f, bagY, 0f));
        }
        public Quaternion BagRotation() { return drinkRenderer != null ? drinkRenderer.transform.rotation : transform.rotation; }

        public void Steep(float d)
        {
            if (brew >= 1f || Volume() <= 1e-4f) return;
            brew = Mathf.Min(1f, brew + d);
            dirtyVisual = true;
        }

        public void ReceivePour(int id, float amount, bool topOnly) { ReceivePourHeat(id, amount, topOnly, -1f); }

        public void ReceivePourHeat(int id, float amount, bool topOnly, float h)
        {
            if (table == null || !table.Has(id) || amount <= 0f) return;
            if (h < 0f) h = table.HotOf(id) ? 1f : 0f;

            if (IceAmount() > 0.01f) h = 0f;
            if (drinkRenderer != null && drinkRenderer.transform.up.y < 0.45f) return;
            // 先に入れた粉: 空の器に注ぎ始めた液は、同じ液を注ぎ足す間も全部その飲み物になる。飲み干したら終わり
            if (pendingId >= 0 && Volume() <= 1e-4f) { if (pendingFrom >= 0) pendingId = -1; else pendingFrom = id; }
            if (pendingId >= 0 && id == pendingFrom && (Volume() <= 1e-4f || TopId() == pendingId)) { id = pendingId; topOnly = false; }
            if (Time.frameCount == lastPourFrame && id == lastPourId) return;
            lastPourFrame = Time.frameCount; lastPourId = id;
            float v = Volume();

            float cap = table.FoamOf(id) ? RimVolume() : 1f;
            float a = Mathf.Clamp(amount, 0f, Mathf.Max(0f, cap - v));
            if (a <= 0f) return;
            heat = v > 1e-4f ? (heat * v + h * a) / (v + a) : h;

            if (table.MixInOf(id) && v > 1e-4f)
            {
                vL[0] += a; sweet += a;
                grewSinceShown = true; dirtyVisual = true;
                return;
            }
            int u = table.UnderOf(id);
            if (!topOnly && u >= 0 && table.Has(u))
            {

                float la = a * table.underFrac[id];
                AddPart(u, la, true);
                AddPart(id, a - la, false);
            }
            else AddPart(id, a, false);
            grewSinceShown = true;
            dirtyVisual = true;
        }

        private void AddPart(int id, float a, bool sinks)
        {
            if (a <= 0f) return;
            if (nL == 0 || Volume() <= 1e-4f) { ClearLayers(); Push(id, a); return; }

            if (sinks) for (int k = 0; k < nL; k++) if (idL[k] == id) { vL[k] += a; return; }
            int t = nL - 1;
            if (idL[t] == id) { vL[t] += a; return; }

            if (nL < LMax) { Push(id, a); return; }
            MixInto(t, id, a);
        }

        private void Remove(float d)
        {
            if (endless) return;
            float before = Volume();
            if (before > 1e-5f) sweet *= Mathf.Clamp01((before - d) / before);

            // 泡(ビール)は後に残る: 下の液から減り、泡は割合より少なく(FoamLoss 倍)減る。液が無くなってから泡が減る
            int t = nL - 1;
            if (t > 0 && table != null && table.FoamOf(idL[t]))
            {
                float liq = 0f;
                for (int k = 0; k < t; k++) liq += vL[k];
                float f = Mathf.Min(vL[t], Mathf.Max(d * FoamLoss * vL[t] / (vL[t] + liq), d - liq));
                vL[t] -= f; d -= f; t--;
            }
            for (int k = t; k >= 0 && d > 0f; k--)
            {
                float u = Mathf.Min(vL[k], d);
                vL[k] -= u; d -= u;
            }
            for (int k = nL - 1; k >= 0; k--) if (vL[k] <= 1e-4f) DropLayer(k);
            if (nL == 0) { iceCubes = 0f; iceCrushed = 0f; sweet = 0f; heat = 0f; }
        }

        private void DropLayer(int k)
        {
            for (int i = k; i < nL - 1; i++)
            {
                vL[i] = vL[i + 1]; idL[i] = idL[i + 1]; sigL[i] = sigL[i + 1];
                scatL[i] = scatL[i + 1]; wallL[i] = wallL[i + 1]; spaceL[i] = spaceL[i + 1];
            }
            nL--;
            vL[nL] = 0f; idL[nL] = -1;
        }

        private void MixDown(float m)
        {

            if (nL < 2) return;
            int t = nL - 1, b = nL - 2;
            m = Mathf.Min(m, vL[t]);
            if (m <= 0f) return;
            float w = m / Mathf.Max(vL[b] + m, 1e-5f);
            sigL[b] = Vector3.Lerp(sigL[b], sigL[t], w);
            scatL[b] = Mathf.Lerp(scatL[b], scatL[t], w);
            wallL[b] = Mathf.Lerp(wallL[b], wallL[t], w);
            spaceL[b] = Mathf.Lerp(spaceL[b], spaceL[t], w);
            vL[b] += m; vL[t] -= m;
            if (vL[t] <= 0.01f)
            {
                vL[b] += vL[t]; vL[t] = 0f; idL[t] = -1; nL--;
                if (nL == 1 && Networking.IsOwner(gameObject)) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Mixed));
            }
            dirtyVisual = true;
        }

        public void Net_Mixed()
        {
            for (int i = 0; i < LMax && nL > 1; i++) MixDown(vL[nL - 1] + 1f);
        }

        private bool Carbonated()
        {
            float v = Volume();
            if (!carbonated || v <= 0f) return false;
            return SpaceSum() / v > 0.05f;
        }

        public bool AcceptsIce()
        {
            return hasIce && drinkRenderer != null && drinkRenderer.transform.up.y >= 0.6f && IceAmount() < 0.99f;
        }

        public void AddIce(int kind, float amount)
        {
            if (IceAmount() >= 0.99f) return;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_AddIce), kind, amount);
        }

        [NetworkCallable]
        public void Net_AddIce(int kind, float amount)
        {
            float before = IceAmount();
            if (kind == 0) iceCubes = Mathf.Min(1f - iceCrushed, iceCubes + amount);
            else iceCrushed = Mathf.Min(1f - iceCubes, iceCrushed + amount);
            float added = IceAmount() - before;
            if (added <= 1e-4f) return;

            heat = 0f;
            dirtyVisual = true;
            float v = Volume();
            if (v > 0f)
            {
                float up = Mathf.Max(0f, Mathf.Min(1f, v + iceDisplace * added * Mathf.Clamp01(v * 1.5f)) - v);
                if (nL > 0) vL[nL - 1] += up;
                grewSinceShown = true;
            }
            iceChanged = true;
            PlayIceIn();
            dirtyVisual = true;
        }

        private bool IceSeen()
        {
            if (IceAmount() <= 0.01f || visVol <= 0f) return false;
            float low = 99f;
            if (iceCubes > 0.01f) low = Mathf.Min(low, cubesLowY);
            if (iceCrushed > 0.01f) low = Mathf.Min(low, crushedLowY);
            return bottom + (level - bottom) * iceTop + 0.06f > low;
        }

        private void PlayIceIn()
        {
            if (audioSource == null || iceInClip == null || Time.time - lastIceSe < 0.8f) return;
            lastIceSe = Time.time;
            audioSource.PlayOneShot(iceInClip, 0.8f);
        }

        public float SurfaceWorldY()
        {
            if (drinkRenderer == null) return transform.position.y;
            return drinkRenderer.transform.TransformPoint(new Vector3(0f, SurfaceLocalY(), 0f)).y;
        }

        private float SurfaceLocalY()
        {
            Vector3 u = UpLocal();
            if (visVol > 1e-4f && u.y > 0.02f) return SolvePlane(visVol, u) / u.y;
            return bottom;
        }

        private float AreaRight(float x0, float r)
        {
            if (x0 <= -r) return Mathf.PI * r * r;
            if (x0 >= r) return 0f;
            return r * r * Mathf.Acos(x0 / r) - x0 * Mathf.Sqrt(r * r - x0 * x0);
        }

        private const int ProfSlabs = 32;
        private float[] profR;
        private float profTop, profLevelVol, rimR;

        private float RadiusAt(float y)
        {
            float t = Mathf.Clamp01((y - bottom) / (profTop - bottom)) * 15f;
            int i = Mathf.Min((int)t, 14);
            return Mathf.Lerp(profR[i], profR[i + 1], t - i);
        }

        private float ProfVolumeBelow(float d, Vector3 u)
        {
            float h = Mathf.Sqrt(u.x * u.x + u.z * u.z), dy = (rimY - bottom) / ProfSlabs, v = 0f;
            for (int k = 0; k < ProfSlabs; k++)
            {
                float y = bottom + (k + 0.5f) * dy, r = RadiusAt(y);
                float lim = d - u.y * y, f;
                if (h < 1e-4f) f = lim > 0f ? 1f : 0f;
                else
                {
                    float t = Mathf.Clamp(lim / h / Mathf.Max(r, 1e-5f), -1f, 1f);
                    f = (t * Mathf.Sqrt(1f - t * t) + Mathf.Asin(t)) / Mathf.PI + 0.5f;
                }
                v += r * r * f * dy;
            }
            return v / Mathf.Max(profLevelVol, 1e-6f);
        }

        private float VolumeBelow(float d, Vector3 u)
        {
            if (profR != null) return ProfVolumeBelow(d, u);
            float sinT = Mathf.Sqrt(u.x * u.x + u.z * u.z);
            if (u.y > 0.05f)
            {
                float s = d / u.y, rise = radius * sinT / u.y;
                if (s - rise >= bottom && s + rise <= rimY) return (s - bottom) / (level - bottom);
            }
            const int n = 16;
            float dy = (rimY - bottom) / n;
            float vol = 0f;
            for (int k = 0; k < n; k++)
            {
                float y = bottom + (k + 0.5f) * dy;
                float area;
                if (sinT < 1e-4f) area = u.y * y < d ? Mathf.PI * radius * radius : 0f;
                else area = AreaRight(-(d - u.y * y) / sinT, radius);
                vol += area * dy;
            }
            return vol / (Mathf.PI * radius * radius * (level - bottom));
        }

        private Vector3 UpLocal()
        {
            Transform t = drinkRenderer != null ? drinkRenderer.transform : transform;
            return t.InverseTransformDirection((Vector3.up + tilt).normalized).normalized;
        }

        private float KeepNow(Vector3 u)
        {
            if (u.y < 0.02f) return 0f;
            float sinT = Mathf.Sqrt(u.x * u.x + u.z * u.z);
            return VolumeBelow(u.y * rimY - rimR * sinT, u);
        }

        private float SolvePlane(float v, Vector3 u)
        {
            float sinT = Mathf.Sqrt(u.x * u.x + u.z * u.z);
            float lo = Mathf.Min(u.y * bottom, u.y * rimY) - radius * sinT;
            float hi = Mathf.Max(u.y * bottom, u.y * rimY) + radius * sinT;
            for (int i = 0; i < 12; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (VolumeBelow(mid, u) < v) lo = mid; else hi = mid;
            }
            return (lo + hi) * 0.5f;
        }

        private bool asleep;

        private const int HistN = 32;

        private float HistDt = 1f;
        private bool hasSpace, histInit;
        private Vector4[] upHist;
        private float histClock, histUntil;

        private void PushUpHistory()
        {
            if (drinkRenderer == null || mpb == null) return;
            if (!histInit)
            {
                histInit = true;
                Material hm = drinkRenderer.sharedMaterial;
                float rise = hm != null ? hm.GetFloat("_Rise") : 0f;
                if (rise > 0f) HistDt = Mathf.Clamp((level - bottom) / (rise * 0.6f) * 1.05f / (HistN - 2), 0.1f, 3f);
            }
            Vector3 u = drinkRenderer.transform.InverseTransformDirection(Vector3.up).normalized;
            if (upHist == null)
            {
                upHist = new Vector4[HistN];
                for (int i = 0; i < HistN; i++) upHist[i] = u;
            }
            histClock += Time.deltaTime;
            int guard = 0;
            while (histClock >= HistDt && guard < HistN)
            {
                histClock -= HistDt;
                guard++;
                for (int i = HistN - 1; i >= 1; i--) upHist[i] = upHist[i - 1];
            }
            if (histClock >= HistDt) histClock = 0f;
            upHist[0] = u;
            drinkRenderer.GetPropertyBlock(mpb);
            mpb.SetVectorArray("_UpHist", upHist);
            mpb.SetVector("_UpHistP", new Vector4(1f, histClock / HistDt, HistDt, 0f));
            drinkRenderer.SetPropertyBlock(mpb);
        }

        private bool placeMouth = true;

        private void Update()
        {
            if (asleep)
            {
                if (!dirtyVisual && !charging && sipLeft <= 0f && Volume() == shownVolume
                    && transform.position == lastPos && transform.rotation == lastRot)
                {
                    return;
                }
                asleep = false;
            }
            bool moved = transform.position != lastPos || transform.rotation != lastRot;
            float rdt = Mathf.Max(Time.deltaTime, 1e-3f);
            float dt = Mathf.Min(rdt, 0.05f);

            Vector3 vel = moved ? (transform.position - lastPos) / rdt : Vector3.zero;
            Vector3 prevS = sVel;
            float k = 1f - Mathf.Exp(-dt / 0.03f);
            sVel = Vector3.Lerp(sVel, vel, k);
            sAcc = Vector3.Lerp(sAcc, (sVel - prevS) / dt, k);
            float axial = 0f;
            sAng = Mathf.Lerp(sAng, moved ? Quaternion.Angle(lastRot, transform.rotation) / rdt : 0f, 1f - Mathf.Exp(-dt / 0.05f));
            if (moved)
            {
                Quaternion dq = transform.rotation * Quaternion.Inverse(lastRot);
                float a; Vector3 ax;
                dq.ToAngleAxis(out a, out ax);
                if (a > 180f) a -= 360f;
                Transform gt = drinkRenderer != null ? drinkRenderer.transform : transform;
                axial = a * Mathf.Deg2Rad * Vector3.Dot(ax, gt.up) / rdt;
            }
            lastVel = vel;
            lastPos = transform.position;
            lastRot = transform.rotation;
            if (moved && hasSpace) histUntil = Time.time + HistN * HistDt + 0.5f;

            StepSlosh(dt, axial);
            if (charging) ChargeStep();

            if (moved)
            {
                if (pickup != null && pickup.IsHeld) ShakeCheck();
                if (nearN > 0) ClinkStep();
                if (Volume() > 0f && pourStream == null) SpillStep();
                dirtyVisual = true;
            }

            if (pourStream != null) { if (Volume() > 0f) SpillStep(); PourVisual(); }

            if (steam != null)
            {
                bool want = Volume() > 0.03f && heat > 0.5f;
                if (want != steamOn)
                {
                    steamOn = want;
                    var em = steam.emission; em.enabled = want;
                    if (want) steam.Play(); else steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (nL > 1 && (sAcc.magnitude > mixAccel || Mathf.Abs(swirlRel) > mixSwirl))
                MixDown(vL[nL - 1] * Mathf.Min(1f, mixSpeed * dt) + 0.002f);

            if (sipLeft > 0f && Volume() > 0f)
            {
                float d = Mathf.Min(sipLeft, sipRate * Time.deltaTime);
                sipLeft -= d;
                Remove(d);
                dirtyVisual = true;
            }
            if (Volume() <= 0f) sipLeft = 0f;

            if (dirtyVisual || Volume() != shownVolume) { ApplyVisual(); placeMouth = true; }
            if (moved) placeMouth = true;
            if (placeMouth) { placeMouth = false; PlaceMouth(); }

            if (Time.time <= histUntil + 0.2f) PushUpHistory();

            if (!moved && !charging && sipLeft <= 0f && !dirtyVisual && Time.time > histUntil + 0.2f
                && tilt == Vector3.zero && tiltV == Vector3.zero
                && sVel.sqrMagnitude < 1e-6f && sAcc.sqrMagnitude < 1e-4f && sAng < 1e-2f
                && (pourStream == null || (!pourOn && (pourSource == null || pourSource.volume <= 0.001f))))
            {
                asleep = true;
                sVel = Vector3.zero; sAcc = Vector3.zero; sAng = 0f;
            }
        }

        private Collider mouthCol;
        private BoxCollider mouthBox;
        public override void OnDrop()
        {
            SendCustomEventDelayedFrames(nameof(_TrySeat), 2);
            if (mouth == null) return;
            if (mouthCol == null) mouthCol = mouth.GetComponent<Collider>();
            if (mouthCol != null) mouthCol.enabled = false;
            SendCustomEventDelayedFrames(nameof(_MouthOn), 5);
        }

        public override void OnPickup()
        {
            if (seat != null) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Unseat));
        }

        public bool IsHeld() { return pickup != null && pickup.IsHeld; }

        private void SeatOn(DrinkSaucer s, float yaw)
        {
            if (seat != null && seat != s) seat.Unseat(this);
            seat = s;
            if (s != null) s.Seat(this, yaw);
        }

        private DrinkSaucer FindSaucer(Vector3 p, float r, bool check)
        {
            Collider[] cs = Physics.OverlapSphere(p, r, 1 << 13, QueryTriggerInteraction.Collide);
            DrinkSaucer best = null;
            float bd = 1e9f;
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] == null) continue;
                DrinkSaucer s = cs[i].GetComponent<DrinkSaucer>();
                if (s == null) continue;
                if (check && !s.Accepts(p, this)) continue;
                float d = (s.SeatPoint() - p).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public void _TrySeat()
        {
            if (!Networking.IsOwner(gameObject) || IsHeld()) return;
            DrinkSaucer s = FindSaucer(transform.position, 0.09f, true);
            if (s == null) return;
            float yaw = (Quaternion.Inverse(s.transform.rotation) * transform.rotation).eulerAngles.y;
            SendSeat(NetworkEventTarget.All, s, yaw);
        }

        // 動いているソーサー(歩いて運ぶトレーの上)は人ごとに位置が違うので、番号で伝える。番号の無い物だけ位置で探す
        private void SendSeat(NetworkEventTarget to, DrinkSaucer s, float yaw)
        {
            int n = saucers != null ? saucers.Length - 1 : -1;
            while (n >= 0 && saucers[n] != s) n--;
            if (n >= 0) SendCustomNetworkEvent(to, nameof(Net_SeatIndex), n, yaw);
            else SendCustomNetworkEvent(to, nameof(Net_Seat), s.transform.position, yaw);
        }

        [NetworkCallable]
        public void Net_SeatIndex(int n, float yaw)
        {
            if (saucers == null || n < 0 || n >= saucers.Length || saucers[n] == null) return;
            SeatOn(saucers[n], yaw);
        }

        [NetworkCallable]
        public void Net_Seat(Vector3 at, float yaw)
        {
            DrinkSaucer s = FindSaucer(at, 0.03f, false);
            if (s == null) return;
            SeatOn(s, yaw);
        }

        public void Net_Unseat()
        {
            if (seat != null) seat.Unseat(this);
            seat = null;
        }
        public void _MouthOn() { if (mouthCol != null) mouthCol.enabled = true; }

        private void PlaceMouth()
        {
            if (mouth == null || drinkRenderer == null) return;
            Transform t = drinkRenderer.transform;
            float y = Mathf.Clamp(SurfaceLocalY(), bottom, rimY);
            Vector3 p = t.TransformPoint(new Vector3(0f, y, 0f));
            if ((mouth.position - p).sqrMagnitude > 1e-8f) mouth.position = p;

            if (mouthBox == null) mouthBox = (BoxCollider)mouth.GetComponent(typeof(BoxCollider));
            if (mouthBox == null) return;
            float h = Mathf.Max(rimY - y, 0f);
            Vector3 s = mouthBox.size;
            if (Mathf.Abs(s.y - (h + 0.05f)) > 1e-4f)
            {
                mouthBox.size = new Vector3(s.x, h + 0.05f, s.z);
                mouthBox.center = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        private void StepSlosh(float dt, float axial)
        {
            Vector3 target = Vector3.ClampMagnitude(new Vector3(sAcc.x, 0f, sAcc.z) / 9.81f, 0.5f);
            Vector3 prevTilt = tilt;
            tiltV += (sloshOmega * sloshOmega * (target - tilt) - 2f * sloshDamping * sloshOmega * tiltV) * dt;
            tilt += tiltV * dt;
            if (tilt.magnitude > 0.4f) { tilt = tilt.normalized * 0.4f; tiltV *= 0.5f; }

            Transform gt = drinkRenderer != null ? drinkRenderer.transform : transform;
            iceOmega += Vector3.Dot(Vector3.Cross(prevTilt, tilt), gt.up) * 8f;
            iceOmega += (axial - iceOmega) * (1f - Mathf.Exp(-1.5f * dt));
            iceOmega = Mathf.Clamp(iceOmega, axial - 6f, axial + 6f);
            swirlRel = iceOmega - axial;

            if (visVol <= 0f) { iceOmega = axial; swirlRel = 0f; }

            swirl = Mathf.Repeat(swirl - swirlRel * dt, Mathf.PI * 2f);

            bool active = tilt.sqrMagnitude > 1e-7f || tiltV.sqrMagnitude > 1e-6f || Mathf.Abs(swirlRel) > 1e-3f;
            if (active) dirtyVisual = true;
            else { tilt = Vector3.zero; tiltV = Vector3.zero; iceOmega = axial; swirlRel = 0f; }
        }

        private void ShakeCheck()
        {
            float acc = sAcc.magnitude;
            if (hasIce && IceSeen() && (acc > shakeAccel || sAng > 700f) && Time.time - lastClink > clinkInterval)
            {
                lastClink = Time.time;
                PlayClink(Mathf.Clamp01(Mathf.Max(acc / (shakeAccel * 3f), sAng / 2000f)));
            }

            if (Carbonated() && Volume() > 0.05f)
            {
                shakeRev *= Mathf.Exp(-1.2f * Mathf.Min(Time.deltaTime, 0.05f));
                if (acc > shakeAccel)
                {
                    Vector3 dir = sAcc / acc;
                    bool fresh = Time.time - lastPeakTime > 0.6f || lastPeakDir.sqrMagnitude < 0.5f;
                    if (!fresh && Vector3.Dot(dir, lastPeakDir) < -0.3f)
                    {
                        shakeRev += 1f;
                        shakePeak = Mathf.Max(shakePeak, acc);
                        lastPeakDir = dir;
                    }
                    else if (fresh) { lastPeakDir = dir; shakePeak = acc; }
                    lastPeakTime = Time.time;
                }
                if (shakeRev >= fizzShakeReversals - 0.05f && Time.time - lastShakeFizz > fizzShakeInterval)
                {
                    lastShakeFizz = Time.time;
                    AudioClip c = shakeFizzClip != null ? shakeFizzClip : fizzClip;
                    if (audioSource != null && c != null) audioSource.PlayOneShot(c, Mathf.Lerp(0.2f, 0.5f, Mathf.Clamp01((shakePeak - shakeAccel) / (shakeAccel * 4f))));
                    shakeRev = 0f; shakePeak = 0f;
                }
            }
        }

        private Vector3 SpillUp()
        {
            Transform t = drinkRenderer != null ? drinkRenderer.transform : transform;
            Vector3 u = t.InverseTransformDirection(Vector3.up).normalized;
            if (pourStream != null) return u;
            float h = Mathf.Sqrt(u.x * u.x + u.z * u.z);
            if (h < 1e-5f) return u;
            float free = spillFree * Mathf.Deg2Rad;
            float ang = Mathf.Atan2(h, u.y);
            float a2 = ang <= free ? 0f : (ang - free) * (Mathf.PI * 0.5f) / Mathf.Max(Mathf.PI * 0.5f - free, 1e-3f);
            float s = Mathf.Sin(a2);
            return new Vector3(u.x / h * s, Mathf.Cos(a2), u.z / h * s);
        }

        private void SpillStep()
        {
            float keep = KeepNow(SpillUp());
            float v = Volume();

            if ((endless ? Mathf.Min(v, endlessPour) : v) <= keep) return;
            if (pourStream == null) { Remove(v - keep); return; }

            int id = TopId();

            if (pourPourer != null) { pourPourer.Paint(id); pourPourer.heat = heat; }
            Remove(Mathf.Min(v - keep, pourFlow * Time.deltaTime));
            lastPourTime = Time.time;
        }

        private void PourVisual()
        {
            bool on = Time.time - lastPourTime < 0.12f;

            if (spout != null && pourStream.transform.parent != spout) pourStream.transform.SetPositionAndRotation(spout.position, Quaternion.LookRotation(Vector3.down, transform.forward));
            if (on != pourOn)
            {
                pourOn = on;
                var em = pourStream.emission; em.enabled = on;
                var pr = pourStream.GetComponent<ParticleSystemRenderer>();
                if (on && pr != null && !pr.enabled) pr.enabled = true;
                if (on) pourStream.Play(); else pourStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (pourSteam != null)
            {
                bool hot = on && heat > 0.5f;
                if (hot != pourSteamOn)
                {
                    pourSteamOn = hot;
                    var se = pourSteam.emission; se.enabled = hot;
                    if (hot) pourSteam.Play(); else pourSteam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            if (pourSource != null)
            {
                pourSource.volume = Mathf.MoveTowards(pourSource.volume, on ? 0.6f : 0f, Time.deltaTime * 3f);
                if (pourSource.volume > 0.001f && !pourSource.isPlaying) pourSource.Play();
                else if (pourSource.volume <= 0.001f && pourSource.isPlaying) pourSource.Stop();
            }
        }

        public override void OnPickupUseDown()
        {
            if (bag != null) { bag.RemoveFromVessel(); return; }
            if (refillable) { charging = true; chargeT = 0f; return; }
            if (Volume() <= 0f) return;
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Sip));
        }

        public override void OnPickupUseUp() { StopCharge(); }

        private void StopCharge()
        {
            charging = false; chargeT = 0f;
            if (refillGauge != null && refillGauge.activeSelf) refillGauge.SetActive(false);
        }

        private void ChargeStep()
        {
            if (pickup == null || !pickup.IsHeld) { StopCharge(); return; }
            chargeT += Time.deltaTime;
            float f = Mathf.Clamp01(chargeT / Mathf.Max(refillSeconds, 0.1f));
            if (refillGauge != null)
            {
                if (!refillGauge.activeSelf) refillGauge.SetActive(true);
                VRCPlayerApi lp = Networking.LocalPlayer;
                if (lp != null)
                {
                    Vector3 head = lp.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                    Vector3 d = refillGauge.transform.position - head;
                    if (d.sqrMagnitude > 1e-6f) refillGauge.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
                }
            }
            if (refillFill != null) refillFill.fillAmount = f;
            if (f >= 1f)
            {
                StopCharge();
                RequestFill();
            }
        }

        public void RequestFill() { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Fill)); }

        public void Net_Fill()
        {
            if (table == null || !table.Has(startId)) return;
            sipLeft = 0f; pendingId = -1; brew = 1f;
            ClearLayers();
            heat = table.HotOf(startId) ? 1f : 0f;
            int un = table.UnderOf(startId);
            if (un >= 0 && table.Has(un)) { float f = table.underFrac[startId]; Push(un, f); Push(startId, (table.FoamOf(startId) ? Mathf.Max(1f, RimVolume()) : 1f) - f); }
            else Push(startId, 1f);
            grewSinceShown = true;
            dirtyVisual = true;
            if (logger != null) logger.Log("vessel=" + name + " fill id=" + startId);
        }

        public void LocalIce()
        {
            if (!hasIce || IceAmount() >= 0.99f) return;
            Net_AddIce(0, 1f);
        }

        [NetworkCallable(10)]
        public void Net_Sip()
        {
            if (Volume() <= 0f) return;
            sipLeft = Mathf.Min(Volume(), sipLeft + sipAmount);
            sipSeq++;
            PlayDrinkSe();
            if (logger != null) logger.Log("vessel=" + name + " sip vol=" + Volume().ToString("F3"));
        }

        private const float DrinkSeInterval = 1.8f;

        private void PlayDrinkSe()
        {
            if (audioSource == null || Time.time - lastDrinkSe < DrinkSeInterval) return;
            lastDrinkSe = Time.time;
            if (gulpClip != null) audioSource.PlayOneShot(gulpClip, 0.6f);
            if (Carbonated() && fizzClip != null) audioSource.PlayOneShot(fizzClip, 0.6f);
        }

        private void PlayClink(float loud)
        {
            if (audioSource == null || clinkClips == null || clinkClips.Length == 0) return;
            AudioClip c = clinkClips[Random.Range(0, clinkClips.Length)];
            if (c != null) audioSource.PlayOneShot(c, Mathf.Lerp(0.35f, 1f, loud));
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_SendState), 3f + Random.Range(0f, 2f));
        }

        public void _SendState()
        {
            if (!Networking.IsOwner(gameObject)) return;
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_State),
                new Vector4(vL[0], vL[1], vL[2], vL[3]), new Vector4(idL[0], idL[1], idL[2], idL[3]), new Vector3(iceCubes, iceCrushed, heat));
            if (seat != null) SendSeat(NetworkEventTarget.Others, seat, (Quaternion.Inverse(seat.transform.rotation) * transform.rotation).eulerAngles.y);
            else if (homeSaucer != null) SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Unseat));
        }

        [NetworkCallable(10)]
        public void Net_State(Vector4 a, Vector4 ids, Vector3 misc)
        {
            if (Networking.IsOwner(gameObject) || gotState) return;
            gotState = true;

            ClearLayers();
            for (int k = 0; k < LMax; k++)
            {
                int id = Mathf.RoundToInt(ids[k]);
                if (id < 0 || a[k] <= 0f) break;
                Push(id, a[k]);
            }
            iceCubes = misc.x; iceCrushed = misc.y; heat = misc.z;
            grewSinceShown = true;
            iceChanged = true;
            dirtyVisual = true;
        }

        public void RequestReset()
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Reset));
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Reset(); }

        public void Net_Reset()
        {
            sipLeft = 0f;
            StopCharge();
            InitState();
            if (homeSaucer != null) SeatOn(homeSaucer, homeYaw);
            else if (seat != null) Net_Unseat();
            if (Networking.IsOwner(gameObject))
            {
                if (pickup != null && pickup.IsHeld) pickup.Drop();
                if (objectSync != null) objectSync.Respawn();
            }
            if (logger != null) logger.Log("vessel=" + name + " reset");
        }

        private void ApplyVisual()
        {
            dirtyVisual = false;
            float volume = Volume();
            shownVolume = volume;
            if (drinkRenderer == null) return;

            if (resetChanged) { resetChanged = false; visVol = volume; lastVis = visVol; iceTop = 1f; }
            if (endless) grewSinceShown = true;
            if (grewSinceShown) { grewSinceShown = false; visVol = Mathf.Max(visVol, volume); }
            visVol = Mathf.Min(visVol, volume);
            Vector3 u = UpLocal();

            bool upside = u.y < (pourStream != null ? -0.6f : 0.02f);
            if (upside && pourStream == null) visVol = 0f;
            if (visVol <= 1e-4f)
            {
                visVol = 0f;
                if (volume > 0f && !endless) { ClearLayers(); iceCubes = 0f; iceCrushed = 0f; shownVolume = 0f; }
            }

            bool empty = visVol <= 0f || (upside && pourStream == null);
            float surfOff = 0f;
            if (iceChanged) { iceChanged = false; iceTop = 1f; }
            if (visVol < lastVis) iceTop -= lastVis - visVol;
            iceTop = Mathf.Max(iceTop, visVol);
            lastVis = visVol;
            float drink = 0f;
            if (!empty)
            {

                float drawVol = visVol;

                if (pourStream != null)
                {
                    float kp = KeepNow(u);
                    if (drawVol > kp) drawVol = kp + (drawVol - kp) * pourShow;
                }
                if (pourStream == null && spillFree > 0f) drawVol = Mathf.Min(visVol, Mathf.Max(KeepNow(u) * 0.995f, 0.02f));
                if (pourStream != null && u.y < 0.35f)
                {

                    surfOff = SolvePlane(drawVol, u) - level * u.y;
                }
                else
                {
                    float s = SolvePlane(drawVol, u) / u.y;
                    drink = 1f - (s - bottom) / (level - bottom);
                }
            }

            float vLo = nL > 0 ? vL[0] : 0f, vUp = nL > 1 ? vL[1] : 0f;
            bool many = nL >= 3;
            bool two = !many && vUp > 0.005f && vLo > 0.005f;
            float v = Mathf.Max(Volume(), 1e-5f);
            float bnd = Mathf.Clamp01(vLo / v * visVol);
            drinkRenderer.GetPropertyBlock(mpb);
            mpb.SetFloat("_Drink", drink);
            mpb.SetFloat("_SurfOff", surfOff);
            mpb.SetFloat("_Density", Mathf.Lerp(0.08f, 1f, brew));
            mpb.SetFloat("_Empty", empty ? 1f : 0f);
            mpb.SetFloat("_IceMelt", 1f - iceTop);
            mpb.SetFloat("_IceStatic", empty ? 1f : 0f);
            mpb.SetFloat("_IceFloatMelt", 1f - visVol);
            mpb.SetFloat("_IceCubes", iceCubes);
            mpb.SetFloat("_IceLift", empty ? 0f : IceLift());
            mpb.SetFloat("_IceCrushed", iceCrushed);
            if (many)
            {

                float cum = 0f;
                Vector4 bn = new Vector4(2f, 2f, 2f, 0f);
                for (int k = 0; k < LMax; k++)
                {
                    lsig[k] = k < nL ? new Vector4(sigL[k].x, sigL[k].y, sigL[k].z, scatL[k]) : Vector4.zero;
                    if (k < nL - 1) { cum += vL[k]; bn[k] = Mathf.Clamp01(cum / v * visVol); }
                }
                int t = nL - 1;
                float topB = bn[t - 1];
                mpb.SetVectorArray("_LSig", lsig);
                mpb.SetVector("_LBnd", bn);
                mpb.SetFloat("_LCount", nL);

                mpb.SetVector("_Sigma", sigL[t]); mpb.SetFloat("_Scat", scatL[t]);
                mpb.SetVector("_SigmaB", sigL[t - 1]); mpb.SetFloat("_ScatB", scatL[t - 1]);
                mpb.SetFloat("_TwoLayer", 1f);
                mpb.SetFloat("_Foam", table != null && table.FoamOf(idL[t]) ? 1f : 0f);
                mpb.SetFloat("_GradLo", Mathf.Max(0f, topB - 0.03f)); mpb.SetFloat("_GradHi", topB + 0.03f);
            }
            else if (two)
            {
                mpb.SetVector("_Sigma", sigL[1]); mpb.SetFloat("_Scat", scatL[1]);
                mpb.SetVector("_SigmaB", sigL[0]); mpb.SetFloat("_ScatB", scatL[0]);
                mpb.SetFloat("_TwoLayer", 1f);
                mpb.SetFloat("_Foam", table != null && table.FoamOf(idL[1]) ? 1f : 0f);
                mpb.SetFloat("_GradLo", Mathf.Max(0f, bnd - 0.03f)); mpb.SetFloat("_GradHi", bnd + 0.03f);
                mpb.SetFloat("_LCount", 0f);
            }
            else
            {
                int one = vUp > vLo ? 1 : 0;
                Vector3 s1 = sigL[one]; float c1 = scatL[one];
                mpb.SetVector("_Sigma", s1); mpb.SetFloat("_Scat", c1);
                mpb.SetVector("_SigmaB", s1); mpb.SetFloat("_ScatB", c1);
                // 泡だけが残った時も泡として描く(境を底より下に置いた 2 層)
                bool foamOnly = !empty && table != null && table.FoamOf(idL[one]);
                mpb.SetFloat("_TwoLayer", foamOnly ? 1f : 0f);
                mpb.SetFloat("_Foam", foamOnly ? 1f : 0f);
                if (foamOnly) { mpb.SetFloat("_GradLo", -0.12f); mpb.SetFloat("_GradHi", -0.06f); }
                mpb.SetFloat("_LCount", 0f);
            }
            mpb.SetFloat("_Art", table != null ? table.SurfOf(TopId()) : 0f);

            float maxSig = 0f, scatSum = 0f, wallSum = 0f, spaceSum = 0f;
            for (int k = 0; k < nL; k++)
            {
                maxSig += Mathf.Max(sigL[k].x, Mathf.Max(sigL[k].y, sigL[k].z)) * vL[k];
                scatSum += scatL[k] * vL[k]; wallSum += wallL[k] * vL[k]; spaceSum += spaceL[k] * vL[k];
            }
            float avgScat = scatSum / v;
            mpb.SetFloat("_IceClear", avgScat <= 0.3f ? Mathf.Clamp01(1f - maxSig / v / 0.15f) : 0f);
            mpb.SetFloat("_IceBubbles", iceBubblesBase * Mathf.Clamp01(spaceSum / v / 0.1f));
            mpb.SetFloat("_WallBubbles", wallSum / v);
            mpb.SetFloat("_SpaceBubbles", spaceSum / v);
            hasSpace = !empty && spaceSum / v > 0.001f;
            mpb.SetVector("_UpLocal", new Vector4(u.x, u.y, u.z, 1f));
            mpb.SetFloat("_IceSwirl", swirl);
            float bob = empty ? 0f : -Mathf.Min(tilt.magnitude, 0.4f) * 0.3f;
            mpb.SetVector("_IceSlosh", new Vector4(0f, 0f, bob, 0f));
            drinkRenderer.SetPropertyBlock(mpb);
            if (liquidFilter != null && fullMesh != null && bareMesh != null)
            {
                Mesh want = empty && iceCubes <= 0f && iceCrushed <= 0f ? bareMesh : fullMesh;
                if (liquidFilter.sharedMesh != want) liquidFilter.sharedMesh = want;
            }
        }

        private float RimVolume()
        {
            if (profR != null) return ProfVolumeBelow(rimY * 0.985f, Vector3.up);
            return (rimY * 0.985f - bottom) / Mathf.Max(level - bottom, 1e-4f);
        }

        private float IceLift()
        {
            float amt = Mathf.Clamp01(IceAmount());
            if (amt <= 0.01f || iceTops == null || iceTops.Length < 2 || visVol <= 0f) return 0f;
            float t = amt * (iceTops.Length - 1);
            int i = Mathf.Min((int)t, iceTops.Length - 2);
            float top = Mathf.Lerp(iceTops[i], iceTops[i + 1], t - i);
            float s = SolvePlane(visVol, Vector3.up);
            float lift = s + iceCube * 0.25f - top;
            float full = iceTops[iceTops.Length - 1];
            return Mathf.Clamp(lift, 0f, Mathf.Max(0f, full + iceCube * 0.25f - top));
        }

        public float GetVolume() { return Volume(); }
        public Vector3 GetVelocity() { return lastVel; }

        private const float TouchTol = 0.004f;
        private Transform touchT;
        private bool touchOn;

        private Vector3 RimPoint(Vector3 c, Vector3 axis, float rad, Vector3 s0, Vector3 sd, float sLen2)
        {
            Vector3 q = s0 + sd * Mathf.Clamp01(Vector3.Dot(c - s0, sd) / Mathf.Max(sLen2, 1e-9f));
            Vector3 n = axis.normalized;
            Vector3 v = q - c;
            v -= n * Vector3.Dot(v, n);
            if (v.sqrMagnitude < 1e-10f) return c;
            return c + v.normalized * rad;
        }

        private float DistToSeg(Vector3 p, Vector3 s0, Vector3 sd, float sLen2)
        {
            return (s0 + sd * Mathf.Clamp01(Vector3.Dot(p - s0, sd) / Mathf.Max(sLen2, 1e-9f)) - p).magnitude;
        }

        // 触れている器は Enter/Exit で覚え、自分が動いた時だけ Update から当たりを見る。
        // OnTriggerStay は重なった組ごと・物理ステップごとに Udon を呼び、器を重ねて置いた場面で 4fps に落ちた
        private Collider[] near = new Collider[8];
        private int nearN;

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || nearN >= near.Length) return;
            for (int i = 0; i < nearN; i++) if (near[i] == other) return;
            DrinkVessel g = other.GetComponent<DrinkVessel>();
            if (g == this || (g == null && other.GetComponent<DrinkBottle>() == null)) return;
            near[nearN] = other; nearN++;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null) return;
            if (other.transform == touchT) touchOn = false;
            for (int i = 0; i < nearN; i++) if (near[i] == other) { RemoveNear(i); return; }
        }

        private void RemoveNear(int i) { nearN--; near[i] = near[nearN]; near[nearN] = null; }
        private void OnDisable() { nearN = 0; touchOn = false; }

        private void ClinkStep()
        {
            for (int i = nearN - 1; i >= 0; i--)
            {
                Collider c = near[i];
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) { RemoveNear(i); continue; }
                Touch(c);
            }
        }
        public Vector3 TouchBottom() { Transform t = drinkRenderer != null ? drinkRenderer.transform : transform; return t.TransformPoint(new Vector3(0f, bottom, 0f)); }
        public Vector3 TouchTop() { Transform t = drinkRenderer != null ? drinkRenderer.transform : transform; return t.TransformPoint(new Vector3(0f, rimY, 0f)); }

        public float TouchRadiusAt(Vector3 p)
        {
            Transform t = drinkRenderer != null ? drinkRenderer.transform : transform;
            Vector3 l = t.InverseTransformPoint(p);
            float sc = t.lossyScale.y, m = TouchTol / Mathf.Max(sc, 1e-4f);
            if (l.y < bottom - m || l.y > rimY + m) return -1f;
            return (profR != null ? RadiusAt(Mathf.Clamp(l.y, bottom, rimY)) : radius) * sc + 0.003f;
        }

        private void Touch(Collider other)
        {
            if (toastClip == null || audioSource == null || !clinks) return;
            Transform ot = other.transform;

            Vector3 ov, b0, b1;
            DrinkVessel g = other.GetComponent<DrinkVessel>();
            DrinkBottle b = null;
            if (g != null)
            {
                if (g == this || !g.clinks) return;
                ov = g.GetVelocity(); b0 = g.TouchBottom(); b1 = g.TouchTop();
            }
            else
            {
                b = other.GetComponent<DrinkBottle>();
                if (b == null || b.noClink) return;
                ov = b.GetVelocity(); b0 = b.TouchBottom(); b1 = b.TouchTop();
            }
            Vector3 a0 = TouchBottom(), a1 = TouchTop();
            Vector3 d1 = a1 - a0, d2 = b1 - b0, rr = a0 - b0;
            float A = Vector3.Dot(d1, d1), E = Vector3.Dot(d2, d2), F = Vector3.Dot(d2, rr), C = Vector3.Dot(d1, rr), B = Vector3.Dot(d1, d2);
            if (A < 1e-9f || E < 1e-9f) return;
            float den = A * E - B * B;
            float sA = den > 1e-9f ? Mathf.Clamp01((B * F - C * E) / den) : 0f;
            float tB = (B * sA + F) / E;
            if (tB < 0f) { tB = 0f; sA = Mathf.Clamp01(-C / A); }
            else if (tB > 1f) { tB = 1f; sA = Mathf.Clamp01((B - C) / A); }
            Vector3 pa = a0 + d1 * sA, pb = b0 + d2 * tB;
            float gap = (pa - pb).magnitude;
            bool hit = false;
            if (gap < 0.3f)
            {
                float ra = TouchRadiusAt(pa), rb = g != null ? g.TouchRadiusAt(pb) : b.TouchRadiusAt(pb);
                hit = ra >= 0f && rb >= 0f && gap <= ra + rb + TouchTol;

                for (int k = 0; k < 2 && !hit; k++)
                {
                    Vector3 e = k == 0 ? a1 : a0;
                    float er = TouchRadiusAt(e);
                    if (er < 0f) continue;
                    Vector3 p = RimPoint(e, d1, er, b0, d2, E);
                    float orad = g != null ? g.TouchRadiusAt(p) : b.TouchRadiusAt(p);
                    hit = orad >= 0f && DistToSeg(p, b0, d2, E) <= orad + TouchTol;
                }
                for (int k = 0; k < 2 && !hit; k++)
                {
                    Vector3 e = k == 0 ? b1 : b0;
                    float er = g != null ? g.TouchRadiusAt(e) : b.TouchRadiusAt(e);
                    if (er < 0f) continue;
                    Vector3 p = RimPoint(e, d2, er, a0, d1, A);
                    float mrad = TouchRadiusAt(p);
                    hit = mrad >= 0f && DistToSeg(p, a0, d1, A) <= mrad + TouchTol;
                }
            }
            if (!hit) { if (ot == touchT) touchOn = false; return; }
            if (touchOn && ot == touchT) return;
            touchOn = true; touchT = ot;
            float rel = (lastVel - ov).magnitude;
            if (rel < toastMinSpeed || Time.time - lastToast < 0.2f) return;
            lastToast = Time.time;
            float loud = Mathf.Lerp(0.3f, 0.7f, Mathf.Clamp01(rel / 1.2f));
            AudioSource src = toastSource != null ? toastSource : audioSource;
            float hh = 0.745f * visVol, hh2 = hh * hh;
            if (toastSource != null) toastSource.pitch = 1f / Mathf.Sqrt(1f + 3f * hh2 * hh2);
            src.PlayOneShot(toastClip, loud);
        }    }
}
