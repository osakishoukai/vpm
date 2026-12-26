using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon.Common.Interfaces;
using VRC.SDK3.UdonNetworkCalling;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkBottle : UdonSharpBehaviour
    {
        [Header("参照")]
        [Tooltip("注ぎ口(瓶の口の中心)")]
        public Transform mouth;
        [Tooltip("滴の粒子(注いでいる間だけ出す。DrinkPourer を付ける)")]
        public ParticleSystem stream;
        [Tooltip("注ぐ音(繰り返し)")]
        public AudioSource pourSource;
        [Tooltip("キャップ(注いでいる間は外す)")]
        public GameObject cap;
        [Tooltip("一度注いだらキャップを戻さない(ビールの王冠は外したら戻せない)。元の場所へ戻すと付く")]
        public bool capStaysOff;
        private bool opened;
        public DrinkBaseLogger logger;
        [Tooltip("瓶の中の液(DrinkBase のマテリアル。輪郭 _ProfA..D・_ProfTop・_Level を読む)")]
        public Renderer liquid;

        [Header("乾杯")]
        [Tooltip("瓶どうしをぶつけた時の音を鳴らす音源(器とぶつけた時は器が鳴らす)")]
        public AudioSource toastSource;
        public AudioClip toastClip;
        [Tooltip("この相対速度(m/s)より遅く触れた時は鳴らさない")]
        public float toastMinSpeed = 0.08f;
        [Tooltip("ぶつけても乾杯の音を鳴らさない(ペットボトル。相手が器・瓶でも鳴らさない)")]
        public bool noClink;
        private Vector3 lastPos, lastVel;
        private float lastToast = -10f;

        [Header("減る瓶(ペットボトル)")]
        [Tooltip("注ぐ・飲むと中身が減る(切ると、いくら注いでも減らない瓶)。元の場所へ戻すと満杯に戻る")]
        public bool finite;
        [Tooltip("一番速く注いでいる時に、1 秒で減る量(瓶いっぱい = 1)。逆さにしても、これより速くは減らない")]
        public float maxFlow = 0.12f;
        [Tooltip("持って Use で飲む 1 口の量(瓶いっぱい = 1)")]
        public float sipAmount = 0.1f;
        public AudioClip sipClip;
        [Tooltip("持って Use を長押しすると満杯に戻す秒数(ピッチャーと同じ)。0 = 長押しで戻さない")]
        public float refillSeconds = 2.5f;
        [Tooltip("長押しの間だけ出す輪(持っている人にだけ見える)")]
        public GameObject refillGauge;
        public UnityEngine.UI.Image refillFill;
        private bool charging;
        private float chargeT;
        private float fill = 1f, fullVolume, solvedFill = -1f, capOffUntil;
        private bool capPending;

        [Header("口に当てて飲む")]
        [Tooltip("瓶の口が、誰かの目の位置か頭の真ん中からこの距離(m。身長 1.6m 相当)より近い間は、滴を出さずに飲んでいる扱いにする")]
        public float drinkDistance = 0.28f;
        [Tooltip("この角度(度。立てた所から)より傾けていれば飲める")]
        public float drinkAngle = 45f;
        private bool drinking;

        private bool drinkSync;
        private float drinkSentAt = -10f;
        private float lastGulp = -10f;
        private VRCPickup pickupC;
        private VRCPlayerApi[] players;
        private int playerN;
        private float playersAt = -10f;

        [Header("傾き")]
        [Tooltip("瓶の上向き(瓶のローカル。立てて置いた時のワールドの上)")]
        public Vector3 upLocal = Vector3.up;
        [Tooltip("この角度(度。立てた所から)を超えたら注ぎ始める")]
        public float startAngle = 95f;
        [Tooltip("この角度で一番速く注ぐ")]
        public float fullAngle = 150f;

        [Header("揺れ")]
        [Tooltip("水面の揺れの速さ(rad/s)")]
        public float sloshOmega = 16f;
        [Tooltip("水面の揺れの減衰(0=減らない 1=臨界)")]
        public float sloshDamping = 0.12f;
        private Vector3 sVel, sAcc, tilt, tiltV;
        private bool sloshing;

        private float flow;
        private bool emitting;
        private ParticleSystemRenderer streamRenderer;

        private const int Slabs = 32;
        private float[] profR;
        private float profTop, liqLevel, liqVolume, solvedK;
        private Vector3 solvedUp = Vector3.zero;
        private MaterialPropertyBlock liqMpb;

        private void Start()
        {
            lastPos = transform.position;
            pickupC = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (stream != null) { var em = stream.emission; em.enabled = false; streamRenderer = stream.GetComponent<ParticleSystemRenderer>(); }
            if (pourSource != null) { pourSource.loop = true; pourSource.volume = 0f; }
            if (liquid != null && liquid.sharedMaterial != null)
            {
                Material m = liquid.sharedMaterial;
                Vector4 a = m.GetVector("_ProfA"), b = m.GetVector("_ProfB"), c = m.GetVector("_ProfC"), d = m.GetVector("_ProfD");
                profR = new float[] { a.x, a.y, a.z, a.w, b.x, b.y, b.z, b.w, c.x, c.y, c.z, c.w, d.x, d.y, d.z, d.w };
                profTop = m.GetFloat("_ProfTop");
                liqLevel = m.GetFloat("_Level");
                float rise = m.GetFloat("_Rise");
                if (rise > 0f && m.GetFloat("_SpaceBubbles") > 0f)
                    HistDt = Mathf.Clamp((liqLevel - m.GetFloat("_Bottom")) / (rise * 0.6f) * 1.05f / (HistN - 2), 0.1f, 3f);
                liqMpb = new MaterialPropertyBlock();
                if (profTop > 0f) { liqVolume = VolumeBelow(Vector3.up, 0f); fullVolume = liqVolume; }
                else profR = null;
            }
        }

        private float RadiusAt(float y)
        {
            float t = Mathf.Clamp01(y / profTop) * 15f;
            int i = Mathf.Min((int)t, 14);
            return Mathf.Lerp(profR[i], profR[i + 1], t - i);
        }

        private float VolumeBelow(Vector3 u, float k)
        {
            float h = Mathf.Sqrt(u.x * u.x + u.z * u.z), dy = profTop / Slabs, v = 0f;
            for (int s = 0; s < Slabs; s++)
            {
                float y = (s + 0.5f) * dy, r = RadiusAt(y);
                float lim = k - (y - liqLevel) * u.y;
                float f;
                if (h < 1e-4f) f = lim > 0f ? 1f : 0f;
                else
                {
                    float t = Mathf.Clamp(lim / h / Mathf.Max(r, 1e-5f), -1f, 1f);
                    f = (t * Mathf.Sqrt(1f - t * t) + Mathf.Asin(t)) / Mathf.PI + 0.5f;
                }
                v += r * r * f * dy;
            }
            return v;
        }

        private void SolveLiquid()
        {
            if (profR == null || liquid == null) return;
            Vector3 u = liquid.transform.InverseTransformDirection((Vector3.up + tilt).normalized).normalized;
            if (Vector3.Dot(u, solvedUp) > 0.99995f && solvedFill == fill) return;
            solvedUp = u;
            solvedFill = fill;
            liqVolume = fullVolume * Mathf.Max(fill, 0.0005f);
            float lo = -3f * profTop, hi = 3f * profTop;
            for (int it = 0; it < 18; it++)
            {
                float mid = (lo + hi) * 0.5f;
                if (VolumeBelow(u, mid) < liqVolume) lo = mid; else hi = mid;
            }
            solvedK = (lo + hi) * 0.5f;
            liquid.GetPropertyBlock(liqMpb);
            liqMpb.SetFloat("_SurfOff", solvedK);
            liqMpb.SetVector("_UpLocal", new Vector4(u.x, u.y, u.z, 1f));
            liqMpb.SetFloat("_Empty", fill <= 0f ? 1f : 0f);
            liquid.SetPropertyBlock(liqMpb);
        }

        private const int HistN = 32;

        private float HistDt;
        private Vector4[] upHist;
        private float histClock, histUntil;

        private void PushUpHistory()
        {
            if (liquid == null || liqMpb == null || HistDt <= 0f) return;
            Vector3 u = liquid.transform.InverseTransformDirection(Vector3.up).normalized;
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
            liquid.GetPropertyBlock(liqMpb);
            liqMpb.SetVectorArray("_UpHist", upHist);
            liqMpb.SetVector("_UpHistP", new Vector4(1f, histClock / HistDt, HistDt, 0f));
            liquid.SetPropertyBlock(liqMpb);
        }

        private Quaternion lastRot;
        private bool wake = true;
        private bool asleep;
        private int sleepWait;

        // 動かした加速度で水面を傾けるばね(DrinkVessel.StepSlosh と同じ式)。持っていない人にも、同期で動く瓶の動きから同じに揺れる
        private void StepSlosh(Vector3 vel, float rdt)
        {
            float dt = Mathf.Min(rdt, 0.05f);
            Vector3 prevS = sVel;
            float k = 1f - Mathf.Exp(-dt / 0.03f);
            sVel = Vector3.Lerp(sVel, vel, k);
            sAcc = Vector3.Lerp(sAcc, (sVel - prevS) / dt, k);
            Vector3 target = Vector3.ClampMagnitude(new Vector3(sAcc.x, 0f, sAcc.z) / 9.81f, 0.5f);
            tiltV += (sloshOmega * sloshOmega * (target - tilt) - 2f * sloshDamping * sloshOmega * tiltV) * dt;
            tilt += tiltV * dt;
            if (tilt.magnitude > 0.4f) { tilt = tilt.normalized * 0.4f; tiltV *= 0.5f; }
            sloshing = tilt.sqrMagnitude > 1e-7f || tiltV.sqrMagnitude > 1e-6f || sVel.sqrMagnitude > 1e-8f || sAcc.sqrMagnitude > 1e-6f;
            if (!sloshing) { tilt = Vector3.zero; tiltV = Vector3.zero; sVel = Vector3.zero; sAcc = Vector3.zero; }
        }

        public override void OnPickup() { wake = true; }

        private void Update()
        {
            if (asleep)
            {
                if (!wake)
                {
                    if (--sleepWait > 0) return;
                    sleepWait = 5;
                    if (transform.position == lastPos && transform.rotation == lastRot) return;
                    wake = true;
                }
                // 寝ていた間の移動を1フレーム分の速さと数えないよう、起きた所から数え直す
                asleep = false;
                if (transform.rotation != lastRot) histUntil = Time.time + HistN * HistDt + 0.5f;
                lastPos = transform.position;
                lastRot = transform.rotation;
                lastVel = Vector3.zero;
            }
            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;

            if (rot != lastRot) histUntil = Time.time + HistN * HistDt + 0.5f;
            if (!wake && !sloshing && !capPending && !charging && !drinking && !drinkSync && flow <= 0f && !emitting && pos == lastPos && rot == lastRot && Time.time > histUntil
                && (pourSource == null || (pourSource.volume <= 0.001f && !pourSource.isPlaying)))
            {
                asleep = true;
                sleepWait = Random.Range(1, 6);   // 瓶ごとに見るフレームを散らす
                lastVel = Vector3.zero;
                return;
            }
            wake = false;
            lastRot = rot;
            bool moved = pos != lastPos;
            float rdt = Mathf.Max(Time.deltaTime, 1e-3f);
            lastVel = (pos - lastPos) / rdt;
            lastPos = pos;
            StepSlosh(lastVel, rdt);
            if (moved && nearN > 0) ClinkStep();
            if (charging) ChargeStep();
            SolveLiquid();
            PushUpHistory();
            Vector3 up = transform.TransformDirection(upLocal).normalized;
            float ang = Vector3.Angle(up, Vector3.up);

            bool wasDrinking = drinking;
            drinking = false;
            bool mine = Networking.IsOwner(gameObject);
            if (!mine) drinking = drinkSync && (!finite || fill > 0f);
            else if (ang > drinkAngle - (wasDrinking ? 10f : 0f) && mouth != null && (!finite || fill > 0f))
            {
                if (players == null) players = new VRCPlayerApi[90];
                if (Time.time - playersAt > 1f) { playersAt = Time.time; VRCPlayerApi.GetPlayers(players); playerN = Mathf.Min(VRCPlayerApi.GetPlayerCount(), players.Length); }
                Vector3 mpos = mouth.position;
                float lim = drinkDistance + (wasDrinking ? 0.06f : 0f);
                for (int pi = 0; pi < playerN && !drinking; pi++)
                {
                    VRCPlayerApi pl = players[pi];
                    if (pl == null || !pl.IsValid()) continue;
                    Vector3 fp = pl.GetPosition();
                    if ((fp - mpos).sqrMagnitude > 9f) continue;
                    float eh = pl.GetAvatarEyeHeightAsMeters();
                    float hk = Mathf.Clamp(eh / 1.6f, 0.3f, 3f);

                    Vector3 dx = mpos - fp; float hy = dx.y; dx.y = 0f;
                    if (dx.magnitude < (0.26f + (wasDrinking ? 0.06f : 0f)) * hk && hy > eh * 0.72f && hy < eh * 1.15f) { drinking = true; break; }
                    if ((mpos - pl.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position).magnitude < lim * hk) { drinking = true; break; }
                    Vector3 hb = pl.GetBonePosition(HumanBodyBones.Head);
                    if (hb.sqrMagnitude > 1e-6f && (mpos - (hb + Vector3.up * 0.07f * hk)).magnitude < lim * hk) drinking = true;
                }
            }

            if (mine && drinking != drinkSync && Time.time - drinkSentAt > 0.2f)
            {
                drinkSync = drinking;
                drinkSentAt = Time.time;
                SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Drink), drinking);
            }
            if (drinking)
            {
                if (finite) fill = Mathf.Max(0f, fill - maxFlow * 0.6f * Time.deltaTime);
                if (toastSource != null && sipClip != null && Time.time - lastGulp > 1.0f) { lastGulp = Time.time; toastSource.PlayOneShot(sipClip, 0.7f); }
            }
            float target = Mathf.Clamp01((ang - startAngle) / Mathf.Max(fullAngle - startAngle, 1f));
            if (ang > startAngle) target = Mathf.Max(target, 0.25f);
            if (drinking || (finite && fill <= 0f)) target = 0f;
            if (drinking) flow = 0f;
            flow = Mathf.MoveTowards(flow, target, Time.deltaTime * 4f);

            if (finite && flow > 0.01f) fill = Mathf.Max(0f, fill - maxFlow * flow * Time.deltaTime);

            if (stream != null)
            {
                bool on = flow > 0.01f;
                if (on != emitting)
                {
                    emitting = on;
                    var em = stream.emission;
                    em.enabled = on;
                    if (on && streamRenderer != null && !streamRenderer.enabled) streamRenderer.enabled = true;
                    if (on) stream.Play(); else stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                if (mouth != null) stream.transform.SetPositionAndRotation(mouth.position, Quaternion.LookRotation(Vector3.down, up));
            }
            if (flow > 0.01f) opened = true;
            if (drinking) opened = true;
            bool capOn = flow <= 0.01f && !drinking && !(capStaysOff && opened) && Time.time > capOffUntil;
            if (cap != null && cap.activeSelf != capOn) cap.SetActive(capOn);
            if (capPending && Time.time > capOffUntil) capPending = false;

            if (pourSource != null)
            {
                float vol = Mathf.Lerp(0.25f, 0.8f, flow) * (flow > 0.01f ? 1f : 0f);
                pourSource.volume = Mathf.MoveTowards(pourSource.volume, vol, Time.deltaTime * 3f);
                if (pourSource.volume > 0.001f && !pourSource.isPlaying) { pourSource.time = Random.Range(0f, 0.5f); pourSource.Play(); }
                else if (pourSource.volume <= 0.001f && pourSource.isPlaying) pourSource.Stop();
            }
        }

        public Vector3 GetVelocity() { return asleep ? Vector3.zero : lastVel; }

        [NetworkCallable(10)]
        public void Net_Drink(bool on)
        {
            if (Networking.IsOwner(gameObject)) return;
            drinkSync = on;
            wake = true;
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null || player.isLocal || !drinkSync || !Networking.IsOwner(gameObject)) return;
            SendCustomEventDelayedSeconds(nameof(_SendDrink), 3f + Random.Range(0f, 2f));
        }

        public void _SendDrink()
        {
            if (!Networking.IsOwner(gameObject) || !drinkSync) return;
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Net_Drink), drinkSync);
        }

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

        // 触れている瓶は Enter/Exit で覚え、自分が動いた時だけ Update から当たりを見る(OnTriggerStay は重ねて置くと重い)
        private Collider[] near = new Collider[8];
        private int nearN;

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || nearN >= near.Length) return;
            for (int i = 0; i < nearN; i++) if (near[i] == other) return;
            DrinkBottle b = other.GetComponent<DrinkBottle>();
            if (b == null || b == this) return;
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
        public Vector3 TouchBottom() { return liquid != null ? liquid.transform.position : transform.position; }
        public Vector3 TouchTop() { return liquid != null ? liquid.transform.TransformPoint(new Vector3(0f, profTop, 0f)) : transform.position; }

        public float TouchRadiusAt(Vector3 p)
        {
            if (profR == null || liquid == null) return -1f;
            Transform t = liquid.transform;
            Vector3 l = t.InverseTransformPoint(p);
            float sc = t.lossyScale.y, m = TouchTol / Mathf.Max(sc, 1e-4f);
            if (l.y < -m || l.y > profTop + m) return -1f;
            return RadiusAt(Mathf.Clamp(l.y, 0f, profTop)) * sc + 0.003f;
        }

        private void Touch(Collider other)
        {
            if (toastClip == null || toastSource == null || noClink) return;
            Transform ot = other.transform;
            DrinkBottle b = other.GetComponent<DrinkBottle>();
            if (b == null || b == this || b.noClink) return;
            Vector3 a0 = TouchBottom(), a1 = TouchTop(), b0 = b.TouchBottom(), b1 = b.TouchTop();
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
                float ra = TouchRadiusAt(pa), rb = b.TouchRadiusAt(pb);
                hit = ra >= 0f && rb >= 0f && gap <= ra + rb + TouchTol;
                for (int k = 0; k < 2 && !hit; k++)
                {
                    Vector3 e = k == 0 ? a1 : a0;
                    float er = TouchRadiusAt(e);
                    if (er < 0f) continue;
                    Vector3 p = RimPoint(e, d1, er, b0, d2, E);
                    float orad = b.TouchRadiusAt(p);
                    hit = orad >= 0f && DistToSeg(p, b0, d2, E) <= orad + TouchTol;
                }
                for (int k = 0; k < 2 && !hit; k++)
                {
                    Vector3 e = k == 0 ? b1 : b0;
                    float er = b.TouchRadiusAt(e);
                    if (er < 0f) continue;
                    Vector3 p = RimPoint(e, d2, er, a0, d1, A);
                    float mrad = TouchRadiusAt(p);
                    hit = mrad >= 0f && DistToSeg(p, a0, d1, A) <= mrad + TouchTol;
                }
            }
            if (!hit) { if (ot == touchT) touchOn = false; return; }
            if (touchOn && ot == touchT) return;
            touchOn = true; touchT = ot;
            float rel = (lastVel - b.GetVelocity()).magnitude;
            if (rel < toastMinSpeed || Time.time - lastToast < 0.2f) return;
            lastToast = Time.time;
            toastSource.PlayOneShot(toastClip, Mathf.Lerp(0.3f, 0.7f, Mathf.Clamp01(rel / 1.2f)));
        }

        public override void OnPickupUseDown()
        {
            if (!finite) return;
            if (fill > 0f) SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Sip));

            if (refillSeconds > 0f) { charging = true; chargeT = 0f; wake = true; }
        }

        public override void OnPickupUseUp() { StopCharge(); }
        public override void OnDrop() { StopCharge(); }

        private void StopCharge()
        {
            charging = false; chargeT = 0f;
            if (refillGauge != null && refillGauge.activeSelf) refillGauge.SetActive(false);
        }

        private void ChargeStep()
        {
            VRCPickup pk = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pk == null || !pk.IsHeld) { StopCharge(); return; }
            chargeT += Time.deltaTime;
            float f = Mathf.Clamp01((chargeT - 0.4f) / Mathf.Max(refillSeconds - 0.4f, 0.1f));
            if (refillGauge != null && chargeT > 0.4f)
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
                SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Refill));
            }
        }

        public void Net_Refill() { fill = 1f; wake = true; }

        public void Net_Sip()
        {
            if (fill <= 0f) return;
            fill = Mathf.Max(0f, fill - sipAmount);
            wake = true;
            capOffUntil = Time.time + 1.2f;
            capPending = true;
            if (toastSource != null && sipClip != null) toastSource.PlayOneShot(sipClip, 0.8f);
        }

        public void RequestRespawn()
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Respawn));
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Respawn(); }

        public void Net_Respawn()
        {
            opened = false;
            wake = true;
            fill = 1f;
            if (!Networking.IsOwner(gameObject)) return;
            VRCPickup pk = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pk != null && pk.IsHeld) pk.Drop();
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }
    }
}
