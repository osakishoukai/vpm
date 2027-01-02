

using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDK3.Rendering;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class AvatarRecorder : UdonSharpBehaviour
    {
        [Header("席と虚空")]
        public VRCStation station;
        [Tooltip("撮影場所の希望位置。全台の席より10m以上下で、ほかの撮影と重ならない位置に自動調整する")]
        public Vector3 farOffset = new Vector3(0f, -10f, 0f);
        [Tooltip("撮影場所を探すときの上下間隔(m、最小8)")]
        public float slotPitch = 8f;
        // OgeRecordingSlots がビルド・Play 用の写しに書く。0 は未割り当て。
        [HideInInspector] public int slot;
        [HideInInspector] public Vector3 studioCenter;

        [Header("撮影")]
        [Tooltip("向きごとのカメラ(dirYaw と同じ順。0 = 右向き)。同じ瞬間の姿勢を全部の向きから撮る")]
        public Camera[] cams;
        [Tooltip("撮る向き(体のまわりの角度。0 = 右向き / 180 = 左向き / 270 = 前向き / 90 = 後ろ向き)。左右は反転せず両方撮る")]
        public float[] dirYaw = { 0f, 180f, 270f, 90f };
        [Tooltip("撮影の間ずっと録る人を写し続ける小さなカメラ(席の子)。ほかの人のアバターは、どのカメラにも写っていないと姿勢の更新が間引かれる")]
        public Camera keepCam;
        public RenderTexture atlas;
        public int cols = 12;
        public int rows = 10;
        [Tooltip("1コマに写す縦の長さの目安(m)")]
        public float viewHeight = 2.64f;
        [Tooltip("体の高さ(頭から足元×1.2)に対する1コマの縦幅の倍率。耳や尻尾が切れない余白")]
        public float fitMargin = 2.2f;
        [Tooltip("足元を置く高さ(コマの下からの割合)")]
        public float groundFrac = 0.20f;
        [Tooltip("足の骨から靴底までの目安(体の高さに対する割合)")]
        public float soleFrac = 0.0f;
        public float camDistance = 4f;
        public float pitchDeg = 12f;
        [Tooltip("録る人の端末で自分のアバターを写す層(-1 = カメラ設定)。他人の層は常に除く")]
        public int localMask = -1;
        [Tooltip("コマを、カメラを1フレームだけ有効にして描く(false = Camera.Render を直接呼ぶ)。調べ: 直接呼ぶと録る人の端末の自分のアバター(MirrorReflection の写し)が約0.5m下にずれて写る")]
        public bool renderByEnable = true;

        [Tooltip("撮影の明るさを部屋の暗さから切り離す。撮影中だけ点く")]
        public Light photoLight;
        [Tooltip("露出計。録画の RGB・α と当たり表には書き戻さない。台ごとに 1 組")]
        public RenderTexture photoBins;
        public RenderTexture photoMeter;
        public Material photoBinsMat;
        public Material photoMeterMat;

        private void MeterPhoto()
        {
            if (atlas == null || photoMeter == null || photoBinsMat == null || photoMeterMat == null) return;
            if (photoBins == null && binsTemplate != null) photoBins = new RenderTexture(binsTemplate);
            if (photoBins == null) return;
            VRCGraphics.Blit(atlas, photoBins, photoBinsMat);
            VRCGraphics.Blit(photoBins, photoMeter, photoMeterMat);
            photoBins.Release(); photoBins = null;
            if (plateMeter == null && meterTemplate != null) plateMeter = new RenderTexture(meterTemplate);
            if (plateMeter != null) VRCGraphics.Blit(photoMeter, plateMeter);
        }

        private bool photoQueued;
        private bool owned;
        // 撮影の板は台ごとに1枚。1コマの画素は CellPixels(PC 512・Quest 384。台の多いワールドは下げる)。
        // 深度なしで撮ると前後関係が描画順任せになり、髪や服の重なりが崩れて暗く見える
        // (実測: 同じ192pxで平均輝度150.4→深度あり156.2)。撮る時だけ色+16bit深度の
        // 撮影板(shotTex)へ cam.targetTexture で撮り、描き終わったら表示の板(atlas・色だけ)
        // へ写して撮影板を Release する。表示の板に深度を持ち続けない
        // (撮影中だけ、1回の停止で撮る分の小さい撮影板が台ごとに増える。512 で 56MiB・384 で 32MiB。
        //  3台同時撮影で混ざらないよう撮影板は共用にせず台ごとに持つ)。
        // 色と深度を別の板から SetTargetBuffers で組む形は Quest(GLES3)で板が真っ白に
        // なったので使わない。
        // 板の実体(VRAM)は最初に撮る/写す時まで作られない。空き台は板を持たない。
        // Coverage/Packed/Bins/Keep は使う時だけ複製し、使い終わったら Release する。
        // 撮った姿は台ごとではなく人ごとに持つ: 各台の板+予備1枚が置き場で、上限は台数+1枚。
        // 同じ人が別の台に座ったら板を写して使い、撮り直し(ローディング)を挟まない。
        [HideInInspector] public AvatarRecorder[] peers;
        private RenderTexture coverageTemplate, packedTemplate, binsTemplate, meterTemplate, keepTemplate;
        private int platePid, platePoseKey, plateSession;
        private float plateUse, plateFoot0, plateFoot1;
        private byte[] plateHit;
        private int plateHitCols, plateHitRows, plateHitCount;
        private RenderTexture plateMeter;
        // 撮影中だけの色+深度の板。描き終わったコマは atlas へ写してから次へ進む。
        // 1回の停止で撮る分だけを横に並べる。1画素を4か所で見る(1か所だと、アバターが自分で持つ1画素より細い輪郭が、縁と髪に黒い点々で残る)。
        private const int ShotSlots = 8; // 向きは4つまで+立ち姿の時の宙返りの予備4つ
        private float[] shotTo = new float[ShotSlots]; // 並び → 表のマス。-1 は空き
        private RenderTexture shotTex;
        private bool shotPending;
        // 予備の板(slot が一番小さい台が持つ)
        private RenderTexture spareTex, spareMeter;
        private int sparePid, sparePoseKey, spareSession;
        private float spareUse, spareFoot0, spareFoot1;
        private byte[] spareHit;
        private int spareHitCols, spareHitRows, spareHitCount;

        // 1 コマの画素。主人公(高さ 160)のマスは 1920x1080 の画面で 554 画素に出る。引き伸ばすと荒いので、画面に出る大きさで撮る。
        // 板は 台数+予備1 枚を持ち続ける(1 枚 512:64MiB 384:36MiB 256:16MiB)。全部で PC 200MiB・Quest 110MiB を超えるワールドは 1 段ずつ下げる。下は 256
        private int CellPixels()
        {
            bool small = OgeExit.IsMobilePlatform();
            int n = small ? 384 : 512, room = small ? 110 : 200, held = (peers != null ? Mathf.Max(1, peers.Length) : 1) + 1;
            while (n > 256 && held * (n / 128) * (n / 128) * 4 > room) n -= 128;
            return n;
        }

        public void _Own()
        {
            if (owned) return;
            owned = true;
            coverageTemplate = hitCoverage; hitCoverage = null;
            packedTemplate = hitPacked; hitPacked = null;
            binsTemplate = photoBins; photoBins = null;
            meterTemplate = photoMeter;
            if (photoMeter != null) photoMeter = new RenderTexture(photoMeter);
            if (keepCam != null) { keepTemplate = keepCam.targetTexture; keepCam.targetTexture = null; }
            int cell = CellPixels();
            atlas = new RenderTexture(Mathf.Max(1, cols) * cell, Mathf.Max(1, rows) * cell, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            if (cams != null) for (int i = 0; i < cams.Length; i++) if (cams[i] != null) cams[i].targetTexture = atlas;
            atlas.Release();
        }

        // 撮影板を用意する。
        private RenderTexture ShotTex()
        {
            if (shotTex == null)
            {
                int cell = atlas.width / cols;
                shotTex = new RenderTexture(cell * ShotSlots, cell, 16,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                shotTex.filterMode = FilterMode.Point;
                shotTex.wrapMode = TextureWrapMode.Clamp;
                shotTex.antiAliasing = 4;
            }
            return shotTex;
        }

        // 描き終わった撮影板を表示の板へ写す。renderByEnable の描画は PostLateUpdate の後に
        // 起きるので、写すのは次の PostLateUpdate(CamsOff の後)。撮ったマスだけを書く。
        private void FlushShot()
        {
            if (!shotPending || shotTex == null || atlas == null || hitCoverageMat == null) return;
            shotPending = false;
            hitCoverageMat.SetFloatArray("_Slot", shotTo);
            hitCoverageMat.SetVector("_Grid", new Vector4(cols, rows, ShotSlots, 0f));
            hitCoverageMat.SetFloat("_Soft", shotSoft);
            VRCGraphics.Blit(shotTex, atlas, hitCoverageMat, 2);
            if (headShot) AskHead();
        }

        private void ReleaseShot()
        {
            shotPending = false;
            headShot = false;
            if (shotTex != null) { shotTex.Release(); shotTex = null; }
            if (headTex != null) { headTex.Release(); headTex = null; }
        }

        // 撮るポーズの組の印。組が違う台どうしでは使い回さない。
        public int _PoseKey()
        {
            int h = cols * 131 + rows;
            if (motionName != null) for (int i = 0; i < motionName.Length; i++)
            {
                string n = motionName[i];
                if (n != null) for (int j = 0; j < n.Length; j++) h = h * 31 + n[j];
                h = h * 31 + (frames != null && i < frames.Length ? frames[i] : 0);
                h = h * 31 + (orbit != null && i < orbit.Length && orbit[i] ? 1 : 0);
            }
            if (dirYaw != null) for (int i = 0; i < dirYaw.Length; i++) h = h * 31 + (int)dirYaw[i];
            if (HasViews()) for (int i = 0; i < viewYaw.Length; i++)
                h = ((h * 31 + (int)viewYaw[i]) * 31 + (int)viewPitch[i]) * 31 + (int)viewRoll[i] * 7 + viewCell[i];
            if (faceName != null) for (int i = 0; i < faceName.Length; i++)
                for (int j = 0; j < faceName[i].Length; j++) h = h * 31 + faceName[i][j];
            if (lookName != null) for (int i = 0; i < lookName.Length; i++)
                for (int j = 0; j < lookName[i].Length; j++) h = h * 31 + lookName[i][j];
            if (HasViews()) for (int i = 0; i < startAt.Length; i++) h = h * 31 + (int)(startAt[i] * 1000f) + (int)(interval[i] * 1000f) * 7;
            return h;
        }

        private AvatarRecorder SpareOwner()
        {
            AvatarRecorder best = this;
            if (peers != null) for (int i = 0; i < peers.Length; i++)
                if (peers[i] != null && (best.slot <= 0 || (peers[i].slot > 0 && peers[i].slot < best.slot))) best = peers[i];
            return best;
        }

        private void ApplyPlate(int pid, int session, byte[] hit, int hc, int hr, int hn, float f0, float f1)
        {
            capPid = pid; capSession = session;
            footU0 = f0; footU1 = f1;
            if (hit != null)
            {
                if (hitBits == null || hitBits.Length != hit.Length) hitBits = new byte[hit.Length];
                for (int i = 0; i < hit.Length; i++) hitBits[i] = hit[i];
                hitCols = hc; hitRows = hr; hitCount = hn; hitPid = pid; hitSession = session;
            }
            else { InvalidateHits(); hitQueued = true; }
        }

        // 移した写真の明るさの板。無ければ前の人の物を残さず、移した写真から測り直す
        private void TakeMeter(RenderTexture from)
        {
            plateMeter = from;
            if (from == null) photoQueued = true;
            else if (photoMeter != null) VRCGraphics.Blit(from, photoMeter);
        }

        // 人の板があればこの台へ写して使う。撮り直し不要なら true。
        public bool _TryCached(int pid)
        {
            if (pid <= 0 || atlas == null) return false;
            int key = _PoseKey();
            if (platePid == pid && platePoseKey == key && plateSession != 0)
            {
                plateUse = Time.time;
                ApplyPlate(pid, plateSession, plateHit, plateHitCols, plateHitRows, plateHitCount, plateFoot0, plateFoot1);
                return true;
            }
            if (peers != null) for (int i = 0; i < peers.Length; i++)
            {
                AvatarRecorder q = peers[i];
                if (q == null || q == this || q.platePid != pid || q.platePoseKey != key || q.plateSession == 0) continue;
                EvacuatePlate(false); // この台の前の人の写真を、上書きする前に予備へ
                VRCGraphics.Blit(q.atlas, atlas);
                TakeMeter(q.plateMeter);
                platePid = pid; platePoseKey = key; plateSession = q.plateSession; plateUse = Time.time;
                plateFoot0 = q.plateFoot0; plateFoot1 = q.plateFoot1;
                plateHit = q.plateHit; plateHitCols = q.plateHitCols; plateHitRows = q.plateHitRows; plateHitCount = q.plateHitCount;
                ApplyPlate(pid, plateSession, plateHit, plateHitCols, plateHitRows, plateHitCount, plateFoot0, plateFoot1);
                q.platePid = 0; q.plateSession = 0; q.plateHit = null; q.plateMeter = null;
                Log("CACHE hit " + Whose(pid) + " from slot=" + q.slot);
                return true;
            }
            AvatarRecorder so = SpareOwner();
            if (so.sparePid == pid && so.sparePoseKey == key && so.spareSession != 0 && so.spareTex != null)
            {
                RenderTexture from = so.spareTex, light = so.spareMeter;
                int was = so.spareSession, hc = so.spareHitCols, hr = so.spareHitRows, hn = so.spareHitCount;
                float f0 = so.spareFoot0, f1 = so.spareFoot1;
                byte[] hit = so.spareHit;
                bool swap = platePid > 0 && plateSession != 0; // この台の前の人と、予備の人を入れ替える
                so.sparePid = 0; so.spareSession = 0; so.spareHit = null; so.spareMeter = null;
                if (swap) { so.spareTex = null; EvacuatePlate(true); }
                VRCGraphics.Blit(from, atlas);
                TakeMeter(light);
                if (swap) from.Release();
                platePid = pid; platePoseKey = key; plateSession = was; plateUse = Time.time;
                plateFoot0 = f0; plateFoot1 = f1;
                plateHit = hit; plateHitCols = hc; plateHitRows = hr; plateHitCount = hn;
                ApplyPlate(pid, plateSession, plateHit, plateHitCols, plateHitRows, plateHitCount, plateFoot0, plateFoot1);
                Log("CACHE hit " + Whose(pid) + " from spare");
                return true;
            }
            return false;
        }

        // 撮り始める前に、今の板の人を予備へ退避する(予備が古い人なら上書き=追い出し)。
        private void EvacuatePlate(bool must)
        {
            if (platePid <= 0 || plateSession == 0) { platePid = 0; plateSession = 0; return; }
            AvatarRecorder so = SpareOwner();
            if (must || so.sparePid == 0 || so.spareUse <= plateUse)
            {
                if (so.spareTex == null)
                {
                    so.spareTex = new RenderTexture(atlas.width, atlas.height, 0,
                        RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    so.spareTex.filterMode = FilterMode.Point;
                    so.spareTex.wrapMode = TextureWrapMode.Clamp;
                }
                VRCGraphics.Blit(atlas, so.spareTex);
                so.sparePid = platePid; so.sparePoseKey = platePoseKey; so.spareSession = plateSession;
                so.spareUse = plateUse; so.spareFoot0 = plateFoot0; so.spareFoot1 = plateFoot1;
                so.spareHit = plateHit; so.spareHitCols = plateHitCols; so.spareHitRows = plateHitRows; so.spareHitCount = plateHitCount;
                so.spareMeter = plateMeter;
            }
            platePid = 0; plateSession = 0; plateHit = null; plateMeter = null;
        }

        // 今の撮影が使えない。同じ人の前の写真が残っていれば戻す(回の番号が違うので、本人には撮れたと知らせない)
        private bool Restore(int pid)
        {
            if (plateSession == session || plateSession == capSession) { platePid = 0; plateSession = 0; plateHit = null; plateMeter = null; }
            if (!_TryCached(pid)) return false;
            Log("RESTORE " + Whose(pid) + " session=" + capSession);
            return true;
        }

        private void StorePlate()
        {
            platePid = recPid; platePoseKey = _PoseKey(); plateSession = capSession; plateUse = Time.time;
            plateFoot0 = footU0; plateFoot1 = footU1;
        }

        public void _InvalidateCached(int pid)
        {
            if (peers != null) for (int i = 0; i < peers.Length; i++)
            {
                AvatarRecorder q = peers[i];
                if (q != null && q.platePid == pid) { q.platePid = 0; q.plateSession = 0; q.plateHit = null; }
            }
            if (platePid == pid) { platePid = 0; plateSession = 0; plateHit = null; }
            AvatarRecorder so = SpareOwner();
            if (so.sparePid == pid) { so.sparePid = 0; so.spareSession = 0; so.spareHit = null; }
        }

        public override void OnAvatarChanged(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player)) return;
            _InvalidateCached(player.playerId);
            if (blankPid == player.playerId) { blankPid = -1; blankTwice = false; }
        }

        private Vector3 FarPos()
        {
            return studioCenter - trackForward * (travelTotal * 0.5f);
        }

        private void OnDisable()
        {
            CamsOff();
        }

        [Header("当たり判定 (録画が終わった次のフレームに、この端末だけで作る)")]
        public RenderTexture hitCoverage;
        public RenderTexture hitPacked;
        public Material hitCoverageMat;
        public Material hitPackMat;
        private byte[] hitBits;
        private int hitCols, hitRows, hitCount;
        private int hitSession, hitPid;
        private int readSession, readPid, readCols, readRows;
        private bool hitPending, hitQueued;
        private int hitTries;
        private float hitStart;
        private int hitStartFrame;
        [System.NonSerialized] public float hitReadMs, hitSubmitMs, hitCopyMs;
        [System.NonSerialized] public int hitFrames;
        [System.NonSerialized] public int hitError;

        public bool HitReady()
        {
            return hitSession != 0 && hitSession == capSession && hitPid == capPid
                && hitCols == cols && hitRows == rows && hitBits != null;
        }

        // 65 行目(64)は、縦の合計
        private void ReadRows(int cell,int from,int[] target)
        {
            int start=HitOffset(cell);
            if(start<0||cols!=8||rows!=8)return;
            for(int j=from;j<65;j++){
                int p=start+(j==64?64:63-j)*256;
                int dest=cell*130+j*2;
                target[dest]=hitBits[p]|(hitBits[p+4]<<8)|(hitBits[p+8]<<16)|(hitBits[p+12]<<24);
                target[dest+1]=hitBits[p+16]|(hitBits[p+20]<<8)|(hitBits[p+24]<<16)|(hitBits[p+28]<<24);
            }
        }

        private int HitOffset(int cell)
        {
            if (!HitReady() || cell < 0 || cell >= hitCount) return -1;
            return ((rows - 1 - cell / cols) * 65 * cols + cell % cols) * 32 + 3;
        }

        // 写真(撮った体の 1 枚目)の足の裏の高さ。上から 0〜1、見つからなければ 0
        private const int FootTry = 16; // 足の幅を調べる点の数
        public float _FootLine()
        {
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < FootTry; x++)
                    if (HitPoint(0, Mathf.Lerp(footU0, footU1, (x + .5f) / FootTry), (y + .5f) / 64f)) return 1f - y / 64f;
            return 0f;
        }
        public bool HitPoint(int cell, float u, float v)
        {
            if (!(u >= 0f && u < 1f && v >= 0f && v < 1f)) return false;
            int start = HitOffset(cell);
            if (start < 0) return false;
            int x = (int)(u * 64f), y = (int)(v * 64f);
            return (hitBits[start + y * cols * 32 + (x >> 3) * 4] & (1 << (x & 7))) != 0;
        }

        // 絵から当たりの点を作る板(OgeAtlasBody が使い、使い終えたら手放す)。アバターの写しの板を作るのは、このファイルだけ
        public RenderTexture _Plate(int w, int h)
        {
            RenderTexture t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            t.filterMode = FilterMode.Point;
            return t;
        }

        private void InvalidateHits()
        {
            hitSession = 0;
            hitQueued = false;
            readSession = 0;
            hitError = 0;
            hitTries = 0;
        }

        private void ReadHits()
        {
            hitQueued = false;
            hitSession = 0; // 読み直す間は、前の印を使わせない(絵と印がずれる)
            if (capSession == 0) return;
            if (hitCoverage == null && coverageTemplate != null) { hitCoverage = new RenderTexture(coverageTemplate); hitCoverage.filterMode = FilterMode.Point; }
            if (hitPacked == null && packedTemplate != null) { hitPacked = new RenderTexture(packedTemplate); hitPacked.filterMode = FilterMode.Point; }
            if (atlas == null || hitCoverage == null || hitPacked == null || hitCoverageMat == null || hitPackMat == null
                || cols <= 0 || rows <= 0 || hitCoverage.width != cols * 64 || hitCoverage.height != rows * 64
                || hitPacked.width != cols * 8 || hitPacked.height != rows * 65)
            {
                hitError = 1; NoPhoto(capPid, "当たり表の設定が合わない"); return;
            }
            hitStart = Time.realtimeSinceStartup;
            hitStartFrame = Time.frameCount;
            readSession = capSession;
            readPid = capPid;
            readCols = cols;
            readRows = rows;
            hitPending = true;
            int size = hitPacked.width * hitPacked.height * 4;
            if (hitBits == null || hitBits.Length != size) hitBits = new byte[size];
            // 1 点に当たる画素を全部見る
            hitCoverageMat.SetVector("_StepUV", new Vector4(1f / atlas.width, 1f / atlas.height, atlas.width / (cols * 64), 0f));
            VRCGraphics.Blit(atlas, hitCoverage, hitCoverageMat, 0);
            VRCGraphics.Blit(hitCoverage, hitPacked, hitPackMat);
            VRCAsyncGPUReadback.Request(hitPacked, 0, TextureFormat.RGBA32, (IUdonEventReceiver)this);
            hitSubmitMs = (Time.realtimeSinceStartup - hitStart) * 1000f;
        }

        public override void OnAsyncGpuReadbackComplete(VRCAsyncGPUReadbackRequest request)
        {
            if (request.width == 1) { HeadRead(request); return; }
            if (!hitPending) return;
            hitPending = false;
            if (readSession == 0 || readSession != capSession || readPid != capPid || cols != readCols || rows != readRows) return;
            float now = Time.realtimeSinceStartup;
            hitFrames = Time.frameCount - hitStartFrame;
            if (request.hasError || request.width != cols * 8 || request.height != rows * 65 || !request.TryGetData(hitBits, 0))
            {
                HitFail();
                return;
            }
            hitCols = cols;
            hitRows = rows;
            hitCount = 0;
            for (int k = 0; k < frames.Length; k++) for (int d = 0; d < DirsOf(k) && !IsFace(k); d++) // 顔は体の後ろのマス。当たりの形には使わない
                hitCount += HasViews() ? 1 + (frames[k] - 1) / viewEvery[viewFirst[k] + d] : frames[k];
            hitCount = Mathf.Min(hitCount, cols * rows);
            hitPid = readPid;
            hitSession = readSession;
            if (platePid == readPid && plateSession == readSession)
            {
                plateHit = new byte[hitBits.Length];
                for (int i = 0; i < hitBits.Length; i++) plateHit[i] = hitBits[i];
                plateHitCols = hitCols; plateHitRows = hitRows; plateHitCount = hitCount;
            }
            if (hitCoverage != null) { hitCoverage.Release(); hitCoverage = null; }
            if (hitPacked != null) { hitPacked.Release(); hitPacked = null; }
            hitCopyMs = (Time.realtimeSinceStartup - now) * 1000f;
            hitReadMs = (Time.realtimeSinceStartup - hitStart) * 1000f;
            Log("HIT session=" + hitSession + " frames=" + hitFrames + " readMs=" + hitReadMs.ToString("F2")
                + " submitMs=" + hitSubmitMs.ToString("F2") + " copyMs=" + hitCopyMs.ToString("F2"));
            // 体が写っているマス。表の65行目(縦の合計)だけを見る
            int[] mark = new int[OgeBodyOs._Form()];
            got = new bool[cols * rows];
            int blank = 0;
            for (int c = 0; c < hitCount; c++)
            {
                ReadRows(c, 64, mark);
                got[c] = (mark[c * 130 + 128] | mark[c * 130 + 129]) != 0;
                if (!got[c]) blank++;
            }
            if (blank == 0 || refilled)
            {
                if (trouble == "") KeepResult(readPid, "写真" + (filledCells > 0 ? " 埋め=" + filledCells : "") + _Pace());
                return;
            }
            refilled = true;
            if (OgeBodyOs._Blank(mark, hitCount))
            {
                // 座り直せば撮り直す。何度撮っても空になるアバターで毎回待たせないよう、人ごとに1回だけ。
                NoPhoto(readPid, "空の写真" + _Pace());
                AvatarRecorder so = SpareOwner();
                if (capSession == 0) { so.blankTwice = so.blankPid == readPid; so.blankPid = readPid; }
                return;
            }
            // 何も写っていないマスが一部だけなら、写っているマスで埋めて、表を作り直す
            Refill();
            Log("FILL 空のマス " + blank + " を埋めた session=" + readSession);
            ReadAgain();
        }

        // 読み戻しの失敗。1 度だけ読み直し、だめなら写真を使わない
        private void HitFail()
        {
            hitError = 2;
            if (hitCoverage != null) { hitCoverage.Release(); hitCoverage = null; }
            if (hitPacked != null) { hitPacked.Release(); hitPacked = null; }
            if (++hitTries < 2) { hitQueued = true; return; }
            NoPhoto(readPid, "写真の読み戻しの失敗");
        }

        private int blankPid = -1; // 体が 1 つも写らなかった人(SpareOwner が全部の台の分を持つ)
        private bool blankTwice;   // 撮り直しても写らなかった。姿を替えるまで、もう撮らない

        // 板の絵が替わった。明るさと印を読み直す
        private void ReadAgain() { hitTries = 0; hitSession = 0; photoQueued = true; hitQueued = true; }

        // ---- 使える写真が無い(撮れない・読み戻せない・何も写っていない・途中で失敗)。前の写真も無ければ、「写真なし」にして終わる ----
        // 代役の絵はゲームの材質が持っている。どの絵を主人公にするかは出口(OgePort.Hero)が決める。当たりの形は、その絵から OgeAtlasBody が作る。
        private void NoPhoto(int pid, string why)
        {
            Trouble(why);
            if (!Restore(pid)) DropPlate(pid);
        }
        // まだ撮影か読み戻しの途中か
        public bool _Working() { return rPhase != 0 || hitQueued || hitPending; }

        // ---- 撮れなかったマスを、同じ本人の撮れたマスで埋める ----
        // 1か所の撮り損ねで全体を代役にしない。全体が代役になるのは1枚も撮れていない時だけ。
        // 板は撮り始めに消してあるので、埋める元はこの回に撮った本人のマスだけ(前の人の写真は混ざらない)。
        private bool[] got;      // この回に撮れたマス
        private bool refilled, feetSet;
        [HideInInspector] public int filledCells;

        // そのマスを撮る向き
        private float CellYaw(int k, int d, int i)
        {
            return orbit[k] ? i * 360f / frames[k] : HasViews() ? viewYaw[viewFirst[k] + d] : dirYaw[d];
        }

        private int CellsIn(int k, int d) { return HasViews() ? 1 + (frames[k] - 1) / viewEvery[viewFirst[k] + d] : frames[k]; }

        // 埋め方の表(マス → 写す元のマス)。元の選び方: 同じ動きの同じ向き(近いコマ)→ 同じ動きの別の向き
        // → 別の動きの同じ向き → 別の動きの近い向き。丸まり(Tuck)は立った姿が無い時だけ。返りは表。埋めた数は filledCells
        private float[] FillTable()
        {
            float[] from = new float[128];
            for (int c = 0; c < from.Length; c++) from[c] = c;
            filledCells = 0;
            if (!refilled) FillFaces(from); // 読み戻しの後は、もう埋めてある
            for (int k = 0; k < frames.Length; k++) for (int d = 0; d < DirsOf(k) && !IsFace(k); d++) for (int i = 0; i < CellsIn(k, d); i++)
            {
                int c = CellOf(k, d, 0) + i;
                if (c >= got.Length || got[c]) continue;
                float yaw = CellYaw(k, d, i), best = 1e9f;
                int src = -1;
                for (int k2 = 0; k2 < frames.Length; k2++) for (int d2 = 0; d2 < DirsOf(k2) && !IsFace(k2); d2++) for (int i2 = 0; i2 < CellsIn(k2, d2); i2++)
                {
                    int c2 = CellOf(k2, d2, 0) + i2;
                    if (c2 >= got.Length || !got[c2]) continue;
                    float turn = Mathf.Abs(Mathf.DeltaAngle(yaw, CellYaw(k2, d2, i2)));
                    float score = k2 == k
                        ? (d2 == d ? Mathf.Abs(i2 - i) : 1000f + turn + Mathf.Abs(i2 - i))
                        : (IsTuck(k2) ? 4000f : 2000f) + turn * 2f + i2 * .01f;
                    if (score < best) { best = score; src = c2; }
                }
                if (src < 0) continue;
                from[c] = src;
                filledCells++;
            }
            return from;
        }

        // 撮れなかった表情は、撮れた表情(初めの方の物 = ふつうの顔)で埋める。顔は 2×2 マス
        private void FillFaces(float[] from)
        {
            int k = frames.Length - 1;
            if (!IsFace(k)) return;
            int src = 0;
            while (src < frames[k] && !faceGot[src]) src++;
            if (src == frames[k]) return;
            for (int j = 0; j < frames[k]; j++)
            {
                if (faceGot[j]) continue;
                int a = CellOf(k, 0, j), b = CellOf(k, 0, src);
                from[a] = b; from[a + 1] = b + 1; from[a + cols] = b + cols; from[a + cols + 1] = b + cols + 1;
                filledCells += 4;
            }
        }

        // 顔を宣言したゲームで、顔が 1 つも撮れていない(体は撮れていても、よその顔を混ぜず、全体を代役にする)
        private bool NoFace()
        {
            int k = frames.Length - 1;
            if (!IsFace(k)) return false;
            for (int j = 0; j < frames[k]; j++) if (faceGot[j]) return false;
            return true;
        }

        // 写し(source)の撮れたマスを、表の通りに表示の板へ写す
        private void Fill(Texture source)
        {
            float[] from = FillTable();
            if (filledCells == 0) return;
            hitCoverageMat.SetFloatArray("_From", from);
            hitCoverageMat.SetVector("_Grid", new Vector4(cols, rows, 0f, 0f));
            VRCGraphics.Blit(source, atlas, hitCoverageMat, 1);
        }

        // 今の板の写しを元に埋める
        private void Refill()
        {
            RenderTexture copy = new RenderTexture(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            copy.filterMode = FilterMode.Point;
            VRCGraphics.Blit(atlas, copy);
            Fill(copy);
            copy.Release();
        }

        // 靴の底を、絵の約束の高さ(マスの上から .816)に合わせる。撮る時の枠は足の骨に付くので、骨から靴の底までの分だけ、絵がずれている。
        // 立った絵(0 番のマス。撮り損ねた時は、ほかの立ったコマで埋まっている)で 1 回測り(AvrcCoverage.shader の 3 番)、
        // 丸まりと顔のほかの全部のマスを同じ画素の数だけ縦へ動かす(4 番)。大きい板は作らず、撮影板に 8 マスずつ写して戻す
        private void Ground()
        {
            bool seen = false;
            for (int d = 0; d < DirsOf(0); d++) for (int i = 0; i < CellsIn(0, d); i++) if (got[CellOf(0, d, 0) + i]) seen = true;
            if (!seen || (airborne != null && airborne.Length > 0 && airborne[0])) return;
            bool[] stand = new bool[128];
            for (int k = 0; k < frames.Length; k++) for (int d = 0; d < DirsOf(k) && !IsFace(k) && !IsTuck(k); d++) for (int i = 0; i < CellsIn(k, d); i++)
                stand[CellOf(k, d, 0) + i] = true;
            RenderTexture lift = new RenderTexture(1, 1, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            hitCoverageMat.SetVector("_Grid", new Vector4(cols, rows, ShotSlots, 0f));
            hitCoverageMat.SetVector("_Sole", new Vector4(footU0, footU1, atlas.width / cols, 0f));
            VRCGraphics.Blit(atlas, lift, hitCoverageMat, 3);
            hitCoverageMat.SetTexture("_Lift", lift);
            int n = 0;
            for (int c = 0; c < stand.Length; c++)
            {
                if (stand[c]) shotTo[n++] = c;
                if (n < ShotSlots && (c < stand.Length - 1 || n == 0)) continue;
                while (n < ShotSlots) shotTo[n++] = -1f;
                n = 0;
                hitCoverageMat.SetFloatArray("_Slot", shotTo);
                VRCGraphics.Blit(atlas, ShotTex(), hitCoverageMat, 4);
                shotPending = true;
                FlushShot();
            }
            lift.Release();
        }

        // Quest はログを取り出しにくいので、本人の最後の撮影の結果を PlayerData に1行だけ残し、次の入室でログに出す。
        private const string PastKey = "OGE_PHOTO";
        [System.NonSerialized] public string past = "";
        private bool dataReady;
        private void KeepResult(int pid, string line)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (!dataReady || !Utilities.IsValid(me) || pid != me.playerId) return;
            PlayerData.SetString(PastKey, line + " 機種=" + (OgeExit.IsMobilePlatform() ? "Android" : "PC") + (OgeExit.IsLocalVr() ? " VR" : ""));
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player)) return;
            if (player.isLocal) dataReady = true;
            string line = "";
            // 台が何台あっても代表の1台だけが出す。
            if (SpareOwner() != this || listener == null || !PlayerData.TryGetString(player, PastKey, out line)) return;
            past = player.playerId + ": " + line;
            listener.SendCustomEvent("_OnRecPast");
        }

        // 端末の速さと合わせ方。理由の行と、撮れた時の行の両方に付ける。
        public string _Pace()
        {
            return " 基準="+(calibrated?"あり":"なし")+" 周="+(lap+1)+" 最長コマ="+Mathf.RoundToInt(longest*1000f)+"ms 合図="+cueAngle.ToString("F0")+"度/"+cueAt.ToString("F2")+"秒 遅れ="+delayMs+"ms ずれ直し="+readings+"回/最大"+Mathf.RoundToInt(shifted*1000f)+"ms"+missWhy;
        }

        private void DropPlate(int pid)
        {
            capSession = 0; capPid = -1;
            InvalidateHits();
            _InvalidateCached(pid);
        }

        // 写真が無い(代役になりうる)理由。1回の撮影で最初の1つだけを listener に知らせる(ログを出すのは listener)。
        [System.NonSerialized] public string trouble = "";
        private void Trouble(string why)
        {
            if (trouble != "") return;
            trouble = why;
            KeepResult(recPid, "代役 " + why);
            if (listener != null) listener.SendCustomEvent("_OnRecTrouble");
        }

        [Header("撮る動き(番号順)")]
        public string[] motionName = { "Idle", "Walk", "Dash", "Jump", "Spin", "Punch", "PunchL" };
        public int[] frames = { 4, 8, 6, 8, 8, 1, 1 };
        public float[] startAt = { 0.15f, 0f, 0f, 0.10f, 0.6f, 0.15f, 0.15f };
        public float[] interval = { 0.25f, 0.1666667f, 0.1277773f, 0.125f, 0.06f, 0.04f, 0.04f };
        [Tooltip("繰り返す動きの1周(秒)。撮り損ねたコマを次の周で撮る。0 = 繰り返さない")]
        public float[] loopLen = { 2.5f, 1.3333334f, 0.7666637f, 2.5f, 0f, 0f, 0f };
        [Tooltip("体のまわりをカメラが回って撮る(横回転のスピン)")]
        public bool[] orbit = { false, false, false, false, true, false, false };
        [Tooltip("空中の動き(足元が浮く動き。立ちの腰〜足元基準を使って見切れを防ぐ)")]
        public bool[] airborne = { false, false, false, true, true, false, false };

        // 根幹(録画)に足した理由: 向き・見下ろす角度・傾きが動きごとに違うゲームは、撮るカメラの置き方でしか出せない。
        [HideInInspector] public int[] viewFirst;
        [HideInInspector] public int[] viewCount;
        [HideInInspector] public float[] viewYaw;
        [HideInInspector] public float[] viewPitch;
        [HideInInspector] public float[] viewRoll;
        [HideInInspector] public int[] viewCell;
        [HideInInspector] public int[] viewEvery;
        // 顔の大写し(宣言の faces)。最後の動き "Face" の 1 コマ = 1 つの表情 = 2×2 マス。宣言しないゲームは空で、撮り方も時間も変わらない。
        // 表情そのもの(MMD のモーフと首の傾き)は Timeline のアニメが作る。モーフの無いアバターは、ふつうの顔のまま撮れる
        [HideInInspector] public string[] faceName;
        [HideInInspector] public string[] lookName; // 動きごとの体の表情(同じ写真を使い回せるかを見分けるだけ)
        private bool[] faceGot = new bool[0];
        private bool faceSized;
        private float faceHalf;
        private Vector3 faceFromHead;
        // 頭のまわり(耳・帽子・髪)が顔の枠からはみ出すかを、顔より前の停止点で、撮影板の空いた 1 枠(一番後ろ)に広く写して測る。
        // はみ出す体だけ、枠の下の端(胸)を動かさずに枠を広げる。FaceWide 倍まで。それでも余る分は、上と左右の縁をなだらかに消す。はみ出さない体は、何も変わらない
        private const float FaceWide = 1.6f;
        private float faceNeed;   // 要る枠の大きさ(今の枠の何倍か)。1 = はみ出さない、0 = まだ測っていない
        private bool headShot;    // 撮影板の一番後ろの枠に、測るための絵が在る
        private int headAsk;      // 測った答えを待っている撮影の番号
        private RenderTexture headTex;
        private float shotSoft;   // 今の撮影板を表へ写す時に消す縁の幅(枠の幅に対して)
        [Tooltip("ジャンプを撮る間、体ごと上げ下げする高さ(m)。跳んだ時のように尻尾や髪が揺れて写る(0 = 動かさない)")]
        public float jumpLift = 0.35f;
        [Tooltip("ジャンプを撮る間の上げ下げ1回の秒")]
        public float jumpLiftTime = 1.0f;
        [Tooltip("回って撮る動き(スピン)の間、席ごと体を回す速さ(回/秒)。尻尾や髪が遠心力で外へ振れて写る(0 = 回さない)。本人の視界の案内は回る間も消さない")]
        public float spinRev = 2f;
        [Tooltip("スピンの番号に切り替わってから回し始めるまでの秒(録る人の端末が暗転しきる間・回る前の体の向きを測る間)")]
        public float spinWait = 0.2f;

        [Header("待ちの上限(秒)")]
        public float maxTotal = 30f;

        [Header("その他")]
        public bool recordOnSit = true;
        [Tooltip("撮り終えたら _OnRecEnd を送る相手(全端末。無くてよい)")]
        public UdonSharpBehaviour listener;
        [Tooltip("録る人が撮り終えてから、席を戻すまでの秒")]
        public float finishDelay = 0f;
        public OsakiGameEngineLogger logger;
        // 既存の出口との互換。予備も本人の実画素で充填するので代役への切替要求は出さない。
        [System.NonSerialized] public bool missedTuck;
        [HideInInspector] public int phase;
        [HideInInspector] public int recPid = -1;
        [HideInInspector] public int session;
        [HideInInspector] public int shotCells;
        [HideInInspector] public int lateCells;
        [HideInInspector] public int retryCells;
        [HideInInspector] public int blindCells;
        [HideInInspector] public float lastRecSeconds;
        [HideInInspector] public int delayMs = -1;
        [HideInInspector] public int capSession;
        [HideInInspector] public int capPid = -1;
        [HideInInspector] public bool lastOk;
        [HideInInspector] public float footU0 = 0.4f;
        [HideInInspector] public float footU1 = 0.6f;
        private int[] cellOf;
        private float fitHeight, baseHipAboveFoot;
        private bool baseFootValid, seated;
        private int mask;
        private Vector3 origin, tuckPivot;
        private Vector3[] plantAt;
        private bool[] planted;
        private Quaternion originRot;
        private int spinK = -1;
        private float spinRef;
        private bool spinRefOk;
        private const float Ramp = .2f;

        // 左右の手のひらを前腕に対して曲げる。両端を本人の骨で測り、間の6段階ずつで34の停止点を区別。
        public const float ReferenceAt = 1f;
        private const float FirstAt = 1.4f;
        public int _Stops(int k) { return IsTuck(k) ? 4 : frames[k]; }
        private float Period(int k) { return IsTuck(k) ? .45f : .23f; }
        public float _TimeAt(int k,int j)
        {
            float t = FirstAt;
            for(int i=0;i<k;i++) t += _Stops(i)*Period(i);
            return j==0 ? t : t+j*Period(k);
        }
        public HumanBodyBones _Limb(int i)
        {
            return (HumanBodyBones)(i<4?(int)HumanBodyBones.LeftUpperArm+i:(int)HumanBodyBones.LeftUpperLeg+i-4);
        }
        [HideInInspector] public Vector3[] directions;
        [HideInInspector] public int rPhase;
        private int seatSv, pose, stepInPose, number, still, holds, tuckCount;
        // 時計は Time.time から作り、手首の番号が読めるたびに体のアニメへ合わせ直す。
        // 引っかかりの間に体のアニメが止まるか進むかは端末で違うので、時刻だけでは決めない。
        private float rBegin, clock, length, zero, firstZero, codeAge, codeDt, shifted;
        private int readings, seatNumber;
        // 実機4体の手首最大誤差0.60°、マス間11.2°。四肢は実機最大12.71°、茜16.32°。
        private const float CodeLimit = 2f, LimbLimit = 22f, StillLimit = 1f;
        // 1コマがこれより長い端末は、静止をコマの数でなく経過時間で確かめる。速い端末の撮り方は変えない。
        private const float SlowFrame = .05f;
        // Timeline.anim は1周(length)で頭へ戻る。撮り損ねがある時だけもう1周回り、欠けた停止点だけを撮る。
        // 1周目の合図を逃すと2周目から撮り始めるので、時間の上限(maxTotal)は4周分(約41秒)まで広げる。普段は約11秒で終わる。
        private const int Laps = 3;
        private int lap, lapShots, refs;
        private bool[] done;
        private bool gone;
        private float endAt, longest, wantEnd; // wantEnd = 2 周目から先で、まだ撮りたい最後の停止点が終わる時刻(周の頭から)
        private string missWhy="";
        private bool exposed, sampled, calibrated, firstRef, referenceReady;
        private Quaternion lowL,lowR,highL,highR,prevL,prevR;
        private Vector3[] previous = new Vector3[8];
        private float codeError, poseError, motionError;
        // 合図(両手首の同時反転)を探した跡。いちばん大きく動いた時の角度と時刻を、撮影の結果に付ける。
        private int lowStill;
        private float cueAngle, cueAt;
        private Camera[] copies;
        // 自分を撮っている間だけ。始まる前と終わった後の pose は、前の撮影やほかの人の物
        public int _LoadingPose() { return (phase != 1 && phase != 2) || recPid != Networking.LocalPlayer.playerId ? 0 : lap > 0 ? frames.Length - 1 : pose; }
        private Vector3 trackForward;
        private float[] travelBefore;
        private float[] travelSpeed;
        private float travelTotal;

        private bool MovesForward(int k)
        {
            string n = motionName[k];
            return n == "Run" || n == "Walk" || n == "Dash";
        }

        // 生成時と既存の台の起動時で共用。実移動は一度だけなので、遅れたコマを静止後の次周へ送らない。
        public void _MotionTiming()
        {
            for (int k = 0; k < frames.Length; k++)
            {
                string n = motionName[k];
                if (n == "Jump")
                {
                    float duration = Mathf.Max(0.1f, jumpLiftTime);
                    startAt[k] = duration * 0.15f;
                    interval[k] = duration * 0.75f / Mathf.Max(1, frames[k] - 1);
                    loopLen[k] = 0f;
                }
                else if (MovesForward(k))
                {
                    startAt[k] = Ramp;
                    loopLen[k] = 0f;
                }
            }
        }

        // 速度の積分。助走 → 足運び1周に2回の強弱 → 最終コマの速度から減速。
        private float Stride(int k, float t)
        {
            if (t <= 0f) return 0f;
            if (t < Ramp) return t * t / (2f * Ramp);
            float span = (frames[k] - 1) * interval[k];
            float u = Mathf.Min(t - Ramp, span);
            float w = 4f * Mathf.PI / Mathf.Max(0.01f, frames[k] * interval[k]);
            float d = Ramp * 0.5f + u + 0.25f * (1f - Mathf.Cos(w * u)) / w;
            float brake = Mathf.Clamp(t - Ramp - span, 0f, Ramp);
            return d + (1f + 0.25f * Mathf.Sin(w * u)) * brake * (1f - brake / (2f * Ramp));
        }

        private void PrepareTrack()
        {
            _MotionTiming();
            trackForward = Vector3.ProjectOnPlane(originRot * Vector3.forward, Vector3.up).normalized;
            travelBefore = new float[frames.Length];
            travelSpeed = new float[frames.Length];
            travelTotal = 0f;
            int moving = 0;
            for (int k = 0; k < frames.Length; k++) if (MovesForward(k)) moving++;
            for (int k = 0; k < frames.Length; k++)
            {
                travelBefore[k] = travelTotal;
                if (!MovesForward(k)) continue;
                // 複数の移動動作を含む台でも撮影中心から前後35cm以内。
                float distance = (motionName[k] == "Walk" ? 0.45f : 0.70f) / moving;
                travelSpeed[k] = distance / Stride(k, 2f * Ramp + (frames[k] - 1) * interval[k]);
                travelTotal += distance;
            }
        }

        private Vector3 TrackPosition(int k, float t)
        {
            float d = travelBefore[k];
            if (travelSpeed[k] > 0f) d += travelSpeed[k] * Stride(k, t);
            float y = 0f;
            if (motionName[k] == "Jump")
            {
                float duration = Mathf.Max(0.1f, jumpLiftTime);
                if (t > 0f && t < duration) y = Mathf.Sin(t / duration * Mathf.PI) * Mathf.Clamp(jumpLift, 0f, 0.35f);
            }
            return FarPos() + trackForward * d + Vector3.up * y;
        }

        void Start()
        {
            _Own();
            // 商品側に保存済みの撮影席にも反映。プレイ用の席には触れない。
            station.PlayerMobility = VRCStation.Mobility.ImmobilizeForVehicle;
            origin = station.transform.position;
            originRot = station.transform.rotation;
            PrepareTrack();
            maxTotal = Mathf.Max(maxTotal, 4f * _TimeAt(frames.Length, 0));
            mask = cams[0].cullingMask;
            BuildCells();
            for (int i = 0; i < orbit.Length; i++) if (orbit[i]) { spinK = i; break; }
        }

        private bool HasViews() { return viewCount != null && viewCount.Length > 0; }

        public int DirsOf(int k) { return HasViews() ? viewCount[k] : orbit[k] ? 1 : dirYaw.Length; }

        public int CellOf(int k, int d, int j)
        {
            if (cellOf == null || cellOf.Length != frames.Length) BuildCells();
            if (IsFace(k)) return viewCell[viewFirst[k]] + (j & 3) * 2 + (j >> 2) * 2 * cols;
            if (HasViews()) return viewCell[viewFirst[k] + d] + j / viewEvery[viewFirst[k] + d];
            if (orbit[k]) d = 0;
            return cellOf[k] + d * frames[k] + j;
        }

        private void BuildCells()
        {
            int n = frames.Length;
            cellOf = new int[n];

            int c = 0;
            for (int i = 0; i < n; i++) { cellOf[i] = c; c += frames[i] * DirsOf(i); }
            if (c > cols * rows) Log("WARN cells=" + c + " > " + (cols * rows));
        }

        // ログに人の番号は書かない
        private string Whose(int pid) { VRCPlayerApi me = Networking.LocalPlayer; return Utilities.IsValid(me) && me.playerId == pid ? "自分" : "人"; }
        private void Log(string s) { if (logger != null) logger.Log(s); }

        private static int ServerMs() { return Networking.GetServerTimeInMilliseconds(); }

        public override void OnStationEntered(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            seatSv = ServerMs();
            seated = true;
            if (recordOnSit) Record(true);
        }

        public override void OnStationExited(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player)) return;
            if (!player.isLocal)
            {
                // 見る側: 本人が撮り終えて席を離れた。撮り直しの途中でも、もう写す体が無い。
                if (phase == 0 || player.playerId != recPid) return;
                gone = true;
                if (lap > 0 && phase != 4) EndTake();
                return;
            }
            seated = false;
            if (rPhase != 0) { Log("ABORT exited"); FinishRec(false); }
        }

        public void Record(bool keep)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (!Utilities.IsValid(me) || !seated || rPhase != 0) return;
            rBegin = Time.time;
            rPhase = 1;
            lastOk = false;
            // 本人の写真が残っていれば撮らない。見る側の写真も捨てさせないよう、送る前に決める。
            if (keep && _TryCached(me.playerId)) { Log("CACHE skip"); FinishRec(true); return; }
            AvatarRecorder so = SpareOwner();
            if (so.blankTwice && so.blankPid == me.playerId) { DropPlate(me.playerId); FinishRec(false); return; } // 撮っても写らない姿。待たせずに代役で始める
            if (slot <= 0) { NoTake("撮影場所が無い"); return; }
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(NetBegin), Random.Range(1, 1 << 30), seatSv);
        }

        // 撮影が始まらなかった。撮り損ねた時と同じ所(phase 4)から続ける
        private void NoTake(string why)
        {
            ReleaseShot();
            trouble = "";
            session = Random.Range(1, 1 << 30); recPid = Networking.LocalPlayer.playerId;
            zero = Time.time; lap = 0; endAt = 0f; refilled = false; phase = 4;
            capSession = 0;
            NoPhoto(recPid, why);
        }

        private float MinFootY(VRCPlayerApi p, float fallbackY)
        {
            Vector3 lf = p.GetBonePosition(HumanBodyBones.LeftFoot);
            Vector3 rf = p.GetBonePosition(HumanBodyBones.RightFoot);
            Vector3 lt = p.GetBonePosition(HumanBodyBones.LeftToes);
            Vector3 rt = p.GetBonePosition(HumanBodyBones.RightToes);
            float y = 1e9f;
            if (lf != Vector3.zero) y = Mathf.Min(y, lf.y);
            if (rf != Vector3.zero) y = Mathf.Min(y, rf.y);
            if (lt != Vector3.zero) y = Mathf.Min(y, lt.y);
            if (rt != Vector3.zero) y = Mathf.Min(y, rt.y);
            return y < 1e8f ? y : fallbackY;
        }

        [NetworkCallable(4)]
        public void NetBegin(int s, int sv)
        {
            VRCPlayerApi c = NetworkCalling.CallingPlayer;
            int lag = ServerMs()-sv;
            // 着席の引っかかりで基準(1秒)に間に合わなくても、2周目で全部撮れるので 9 秒まで受ける。
            if (!Utilities.IsValid(c) || slot<=0 || lag < -250 || lag > 9000 ||
                (phase!=0 && (session==s || (phase!=4 && recPid!=c.playerId && !c.isLocal)))) return; // 2 人が同時に座った時も、自分の端末では自分を撮る
            ReleaseShot();
            // 同じ人の撮り直しなら、前の写真を予備へ取っておく(撮り損ねたら Restore で戻す)。ほかの所に残る古い写真は使わせない。
            bool again = platePid == c.playerId && plateSession != 0;
            if (!again) _InvalidateCached(c.playerId);
            EvacuatePlate(again);
            session=s; recPid=c.playerId;
            zero=firstZero=Time.time-lag*.001f;
            if(rPhase==0) rBegin=zero;
            delayMs=0; readings=0; shifted=0f; seatNumber=-1; codeAge=0f; codeDt=0f;
            length=_TimeAt(frames.Length,0);
            pose=0; stepInPose=0; number=0; still=0; holds=0; tuckCount=0;
            exposed=false; sampled=false; calibrated=false; firstRef=false;referenceReady=false;
            spinRefOk=false; baseFootValid=false;
            lowStill=0; cueAngle=0f; cueAt=0f;
            lap=0; lapShots=0; refs=0; gone=false; endAt=length; longest=0f; trouble=""; missWhy="";
            got=new bool[cols*rows]; faceGot=new bool[frames[frames.Length-1]]; faceSized=false; faceNeed=0f; headAsk=0; refilled=false; feetSet=false; filledCells=0; footU0=.4f; footU1=.6f;
            codeError=0f; poseError=0f; motionError=0f;
            int stops=0; for(int i=0;i<frames.Length;i++) stops+=_Stops(i);
            done=new bool[stops]; planted=new bool[frames.Length]; plantAt=new Vector3[frames.Length];
            tuckPivot=Vector3.zero;
            capSession=0; capPid=-1;
            shotCells=0; lateCells=0; retryCells=0; blindCells=0;
            phase=1;
            GoFar(true);
            ClearAtlas();
            // 板とカメラは撮り始める前に作る。最初の1枚の途中で作ると、その引っかかりで次の停止点を逃す。
            ShotTex();
            MakeCopies();
            Log("FOLLOW begin "+Whose(recPid)+" session="+s+" lag="+lag);
        }

        public void _Abort()
        {
            if (rPhase!=0) FinishRec(false);
        }

        // 上限を過ぎても終わらない(読み戻しの返事が来ない等)。撮影をやめ、前の写真か代役で始められるようにする
        public void _GiveUp()
        {
            _Abort();
            hitPending=false; capSession=session;
            NoPhoto(Networking.LocalPlayer.playerId,"撮影が終わらない"+_Pace());
        }

        public void _Respawn()
        {
            seated=false;
            _Abort();
            var me=Networking.LocalPlayer;
            if (phase!=0 && Utilities.IsValid(me) && recPid!=me.playerId) return; // ほかの人の撮影は続ける
            if (phase!=0) Close(); // 中止の知らせが返るのを待たずに、この端末は片付ける
            else CamsOff();
        }

        private void FinishRec(bool ok)
        {
            lastOk=ok;
            lastRecSeconds=Time.time-rBegin;
            rPhase=0;
            Log("REC end ok="+ok+" seconds="+lastRecSeconds.ToString("F2"));
            if (!ok && phase!=0) SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetAbort),session);
            else Close();
        }

        [NetworkCallable(4)]
        public void NetAbort(int s)
        {
            var p=NetworkCalling.CallingPlayer;
            if (Utilities.IsValid(p) && p.playerId==recPid && s==session && phase!=0) Close();
        }

        private void Close()
        {
            phase=0;
            GoFar(false);
            ReleaseShot();
            if (listener!=null) listener.SendCustomEvent("_OnRecEnd");
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player)) return;
            _InvalidateCached(player.playerId);
            if (player.playerId==recPid && phase!=0) Close();
        }

        private void GoFar(bool on)
        {
            if (!on) CamsOff();
            if (keepCam != null)
            {
                if (on && keepCam.targetTexture == null && keepTemplate != null)
                    keepCam.targetTexture = new RenderTexture(keepTemplate);
                keepCam.enabled = on;
                if (!on && keepCam.targetTexture != null)
                {
                    keepCam.targetTexture.Release();
                    keepCam.targetTexture = null;
                }
            }
            if (on)
            {
                station.transform.SetPositionAndRotation(FarPos(), originRot);
                if (keepCam != null) ConfigureKeep(recPid == Networking.LocalPlayer.playerId);
            }
            else station.transform.SetPositionAndRotation(origin, originRot);
        }

        private int CameraMask(bool local)
        {
            // 他端末では全員が Player。同じ層の人は撮影場所で分離する。
            return local ? (localMask < 0 ? mask : localMask) & ~(1 << 9) : mask & (1 << 9);
        }

        private void ConfigureKeep(bool local)
        {
            keepCam.cullingMask = CameraMask(local);
            keepCam.orthographic = true;
            keepCam.aspect = 1f;
            keepCam.orthographicSize = 2.5f;
            keepCam.nearClipPlane = 0.5f;
            keepCam.farClipPlane = 6f;
            AimKeep();
        }

        private void AimKeep()
        {
            // 子の localPosition のままだと台の拡大率がカメラの距離にも掛かる。
            Transform st = station.transform;
            Vector3 right = Quaternion.Euler(0f, st.eulerAngles.y, 0f) * Vector3.right;
            keepCam.transform.SetPositionAndRotation(st.position + right * 3f + Vector3.up * 0.8f,
                Quaternion.LookRotation(-right, Vector3.up));
        }

        private void CamsOff()
        {
            if (photoLight != null && photoLight.enabled) photoLight.enabled = false;
            if (copies != null) for (int i=0;i<copies.Length;i++) if (copies[i] != null) copies[i].enabled=false; // 片付けの時は、写しのカメラが先に消えている事が在る
            if (cams == null) return;
            for (int i = 0; i < cams.Length; i++) if (cams[i] != null && cams[i].enabled) cams[i].enabled = false;
        }

        public void ClearAtlas()
        {
            InvalidateHits();photoQueued=false;
            Camera cam = cams != null && cams.Length > 0 ? cams[0] : null;
            if (cam == null || atlas == null) return;
            cam.targetTexture = atlas;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.cullingMask = 0;
            cam.Render();
            cam.cullingMask = mask;
        }

        // 時刻は席と候補番号にだけ使う。サーバー時計の桁あふれをまたげるよう差を先に取る。
        void Update()
        {
            // 上限は本人も見る側も同じ。
            if(phase!=4 && (rPhase!=0 || phase!=0) && Time.time-rBegin>maxTotal)
            {
                // 始まりの知らせが届かなかった。届いていれば、1枚でも撮れた所で終える(残りは埋めて使う)
                if(rPhase!=0 && (phase==0 || recPid!=Networking.LocalPlayer.playerId)) NoTake("撮影の時間切れ"+_Pace());
                else { CountMiss(); EndTake(); endAt=clock; }
                return;
            }
            if(phase==0) return;
            clock=Time.time-zero-lap*length;
            if(phase==4)
            {
                if(clock>=endAt+.50f+finishDelay)
                {
                    // 本人は、印を読み終える(2 回失敗する)まで待つ。形が無いまま席へ戻さない。取っておける写真が撮れた時だけ ok
                    if(rPhase!=0){ if(!hitQueued && !hitPending) FinishRec(plateSession==session); }
                    // 見る側は本人が席を離れるまで待つ(本人が2周目の間に席を戻すと、撮影中の体が台の前に見える)。
                    else if(gone || clock>=Mathf.Max(endAt,length)+length+2f) Close();
                    else ReleaseShot();
                }
                return;
            }
            if(lap>0 && lateCells==0){ EndTake(); return; }
            // 撮りたい所を全部過ぎ、次の周へも行かないなら、残りを待たずに終える(どうしても撮れない姿の在る体が、毎回 1 周分待たされない)
            if(lap>0 && clock>=wantEnd+.5f && LastLap()){ CountMiss(); EndTake(); return; }
            if(!calibrated)
            {
                // 着席からアニメが始まるまでの遅れは端末で違う。時刻で決めず、アニメが1周する間は合図を待つ。
                // 手首が動いている(アニメは来ている)なら、もう1周待つ。
                if(clock<length+3f || (cueAngle>8f && clock<length*2f+3f)) return;
                CountMiss();
                EndTake();
                return;
            }
            while(pose<frames.Length && clock>=_TimeAt(pose,stepInPose+1))
            {
                if(!exposed && lap==0)
                {
                    // 最初に外れた所の値(後の周で撮れることもある)。手足が大きく違えば体がアニメどおりに動いていない、小さければ間に合わなかった。
                    if(missWhy=="") missWhy=" 最初の外れ="+number+"(手首"+codeError.ToString("F1")+" 手足"+poseError.ToString("F1")+" 動き"+motionError.ToString("F1")+" 静止"+still+")";
                }
                number++;stepInPose++;
                if(stepInPose>=_Stops(pose)){pose++;stepInPose=0;}
                ReadyStop();
            }
            if(pose>=frames.Length)
            {
                CountMiss();
                if(lateCells==0){ EndTake(); return; }
                // 時計が体より先へ進んでいることがある。次の周の頭は合図だけなので、最後の停止点がまだ見えていないか少し待つ。
                if(clock<length+.5f) return;
                // この周で1つも増えなければ、もう1周しても撮れない。
                if(LastLap()){ EndTake(); return; }
                lap++; lapShots=shotCells;
                Log("LAP "+lap+" miss="+lateCells+" longest="+longest.ToString("F3"));
                clock-=length;
                pose=0;stepInPose=0;number=0;
                ReadyStop();
            }
            float t=clock-_TimeAt(pose,0);
            seatNumber=number;
            // 抽出した元クリップの時刻に沿って席も進める。
            float source=startAt[pose]+(t-.14f)*interval[pose]/Period(pose);
            Vector3 pos=TrackPosition(pose,source);
            Quaternion turn=originRot;
            if(IsTuck(pose))
            {
                float u=Mathf.Clamp01((t-stepInPose*Period(pose))/.19f);
                if(u<1f) seatNumber=-1;
                turn=originRot*Quaternion.AngleAxis(-90f*(stepInPose+u*u*(3f-2f*u)),Vector3.right);
                pos+=originRot*tuckPivot-turn*tuckPivot;
            }
            else if(pose==spinK && spinRev>0f && source>spinWait && source<SpinEnd())
                turn=Quaternion.AngleAxis(-360f*spinRev*(source-spinWait),Vector3.up)*originRot;
            station.transform.SetPositionAndRotation(pos,turn);
        }

        // 次の停止点の用意。2周目は、撮れている所と(1つでも撮れていれば)Tuck を飛ばす。
        private void ReadyStop()
        {
            sampled=false;still=0;
            exposed=pose<frames.Length && (done[number] || (lap>0 && IsTuck(pose) && tuckCount>0));
            if(lap>0) wantEnd=WantEnd();
        }

        private bool LastLap() { return lap+1>=Laps || gone || (lap>0 && shotCells==lapShots); }

        private float WantEnd()
        {
            float end=0f;
            int n=0;
            for(int k=0;k<frames.Length;k++) for(int j=0;j<_Stops(k);j++,n++)
                if(!done[n] && (!IsTuck(k) || tuckCount==0)) end=_TimeAt(k,j+1);
            return end;
        }

        private void CountMiss()
        {
            lateCells=0;blindCells=0;
            int n=0;
            for(int k=0;k<frames.Length;k++) for(int j=0;j<_Stops(k);j++,n++)
                if(!done[n]){ if(IsTuck(k)) blindCells++; else lateCells++; }
        }

        // 手首から停止点の番号を読む。どの段にも合わない(合図の間・動いている途中)なら -1。
        private int ReadCode(Quaternion l,Quaternion r)
        {
            int a=Mathf.RoundToInt((Quaternion.Angle(lowL,l)/Mathf.Max(1f,Quaternion.Angle(lowL,highL))-.25f)*10f);
            int b=Mathf.RoundToInt((Quaternion.Angle(lowR,r)/Mathf.Max(1f,Quaternion.Angle(lowR,highR))-.25f)*10f);
            int n=b*6+a;
            if(a<0 || a>5 || b<0 || n>=done.Length) return -1;
            return Quaternion.Angle(l,Quaternion.Slerp(lowL,highL,.25f+.1f*a))<CodeLimit
                && Quaternion.Angle(r,Quaternion.Slerp(lowR,highR,.25f+.1f*b))<CodeLimit ? n : -1;
        }

        // 見えている番号 n に時計を合わせる。番号が変わったコマから今までの長さ(codeAge)で、停止点の中の位置も決まる。
        private void Follow(int n)
        {
            int k=0,j=n;
            while(j>=_Stops(k)){ j-=_Stops(k); k++; }
            float from=_TimeAt(k,j);
            float last=from+Period(k)-.001f;
            float a=Mathf.Min(from+codeAge,last),b=Mathf.Min(from+codeAge+codeDt,last);
            // 周の境目をまたぐずれは、近い方の周とみなす。
            float at=clock;
            if(at-from>length*.5f && lap+1<Laps){ lap++; lapShots=shotCells; at-=length; CountMiss(); }
            else if(from-at>length*.5f && lap>0){ lap--; at+=length; }
            float to=Mathf.Clamp(at,a,b);
            if(to!=at)
            {
                if(Mathf.Abs(to-at)>Mathf.Abs(shifted)) shifted=to-at;
                if(Mathf.Abs(to-at)>.1f) readings++;
                zero+=at-to;
                delayMs=Mathf.RoundToInt((zero-firstZero)*1000f);
            }
            clock=to;
            if(n==number) return;
            number=n; pose=k; stepInPose=j;
            ReadyStop();
        }

        private void EndTake()
        {
            phase=4;
            endAt=lap==0?length:clock;
            capSession=session;capPid=recPid;
            if(shotCells>0 && !NoFace() && hitCoverageMat!=null)
            {
                // 最後に撮ったコマも撮影板には描けている。表示の板へ写してから、撮れなかったマスを埋める
                FlushShot();
                if(lateCells>0) Refill();
                Ground();
                if(filledCells>0) Log("FILL 撮り損ね "+lateCells+"か所 → "+filledCells+"マスを撮れたマスで埋めた session="+session);
                StorePlate();
                ReadAgain();
            }
            else NoPhoto(recPid,Missed());
            Log("FOLLOW end session="+session+" shot="+shotCells+" tuck="+tuckCount+" miss="+lateCells+" wait="+holds+" lag="+delayMs+" lap="+lap+" longest="+longest.ToString("F3"));
        }

        private string Missed()
        {
            string list="";
            int n=0;
            for(int k=0;k<frames.Length;k++) for(int j=0;j<_Stops(k);j++,n++)
                if(!done[n] && !IsTuck(k)) list+=" "+n;
            return "撮り損ね "+lateCells+"か所(番号"+list+")"+_Pace();
        }

        public override void PostLateUpdate()
        {
            if(phase!=0 && keepCam!=null) AimKeep();
            if(renderByEnable) CamsOff();
            FlushShot();
            if(photoQueued){photoQueued=false;MeterPhoto();}
            if(hitQueued && !hitPending) ReadHits();
            if(phase==0 || phase==4) return;
            float dt=Time.deltaTime;
            if(dt>longest) longest=dt;
            bool slow=dt>SlowFrame;
            var p=VRCPlayerApi.GetPlayerById(recPid);
            if(!Utilities.IsValid(p))return;
            Quaternion l=Quaternion.Inverse(p.GetBoneRotation(HumanBodyBones.LeftLowerArm))*p.GetBoneRotation(HumanBodyBones.LeftHand);
            Quaternion r=Quaternion.Inverse(p.GetBoneRotation(HumanBodyBones.RightLowerArm))*p.GetBoneRotation(HumanBodyBones.RightHand);
            float dl=Quaternion.Angle(l,prevL),dr=Quaternion.Angle(r,prevR);
            float delta=Mathf.Max(dl,dr);
            if(!calibrated && referenceReady && Mathf.Min(dl,dr)>cueAngle){cueAngle=Mathf.Min(dl,dr);cueAt=clock;}
            // 前の姿勢で止まっていて、左右が同じだけ動いた時だけを合図とみなす。いつ来てもよい。
            // 基準を決めたのに半分も撮れていない時は、混ざった姿勢を基準にしたかもしれないので、次の合図で1度だけ決め直し、全部撮り直す。
            if((!calibrated || (refs<2 && shotCells*2<done.Length)) && referenceReady && lowStill>=(slow?1:3) && Mathf.Abs(dl-dr)<=10f && dl>90f && dr>90f)
            {
                // 着席直後はまだ IK から混ざっている。両手首が同時に反転する直前が基準。
                lowL=prevL;lowR=prevR;firstRef=true;still=0;
                if(calibrated)
                {
                    calibrated=false;lap=0;lapShots=0;shotCells=0;tuckCount=0;baseFootValid=false;spinRefOk=false;missWhy="";
                    done=new bool[done.Length];planted=new bool[frames.Length];
                    got=new bool[got.Length];faceGot=new bool[faceGot.Length];faceSized=false;feetSet=false;
                }
                // 反転は前のコマとの間のどこか。長いコマでは真ん中とみなす(遅れを1コマ→半コマに)。
                clock=ReferenceAt+(slow?dt*.5f:0f);
                zero=Time.time-clock;
                delayMs=Mathf.RoundToInt((zero-firstZero)*1000f);
                pose=0;stepInPose=0;number=0;
            }
            lowStill=referenceReady && delta<=StillLimit?lowStill+1:0;
            codeAge+=dt;
            if(delta>StillLimit){codeAge=0f;codeDt=dt;}
            // 最初に読めた値だけでは反転と判定しない。次のコマへの最大変化は84°。
            referenceReady=true;
            prevL=l;prevR=r;
            if(calibrated)
            {
                int n=ReadCode(l,r);
                if(n>=0) Follow(n);
                if(pose>=frames.Length) return;
            }
            // 撮った後も長いコマでは姿勢を覚えておき、次の停止点の最初のコマから見比べられるようにする。
            if(exposed){ if(slow) CheckPose(p,IsTuck(pose)); return; }
            if(!calibrated)
            {
                if(!firstRef)return;
                if(clock>2.5f){firstRef=false;return;}
                if(delta>StillLimit){still=0;return;}
                if(++still<(slow?1:3))return;
                float a=Quaternion.Angle(lowL,l),b=Quaternion.Angle(lowR,r);
                if(a<90f || b<90f || Mathf.Abs(a-b)>10f)return;
                highL=l;highR=r;calibrated=true;refs++;still=0;phase=2;
                ReadyStop();
                float height=p.GetBonePosition(HumanBodyBones.Head).y-MinFootY(p,station.transform.position.y);
                fitHeight=Mathf.Max(.1f,height*1.2f);
                Log("REF high t="+clock+" lag="+delayMs+" L="+a+" R="+b+" fit="+fitHeight);
                return;
            }
            float t=clock-_TimeAt(pose,stepInPose);
            bool tuck=IsTuck(pose);
            // 遅い端末は毎コマ見比べる。席を回す Tuck だけは、回り終わる前を静止に数えない。
            if(t<(tuck?.20f:.025f) && (tuck || !slow)){ if(slow)CheckPose(p,tuck); return; }
            if(pose==spinK && !spinRefOk){spinRef=HipYaw(p)-originRot.eulerAngles.y;spinRefOk=true;}
            codeError=Mathf.Max(Quaternion.Angle(l,Quaternion.Slerp(lowL,highL,.25f+.1f*(number%6))),
                                Quaternion.Angle(r,Quaternion.Slerp(lowR,highR,.25f+.1f*(number/6))));
            // 合わせ直した直後は、席がまだ前の停止点の所にある。席が追いついてから撮る。
            bool ok=CheckPose(p,tuck) && codeError<CodeLimit && seatNumber==number;
            if(ok && delta<StillLimit && motionError<StillLimit)still++;else still=0;
            if(!slow && t<(tuck?.32f:.125f))return;
            // 長いコマでは、前のコマから姿勢が同じ=1コマ分の時間(50ms 超)止まっていた、で足りる。
            if(!ok || still<(slow?1:2))
            {
                if(!sampled){holds++;sampled=true;}
                return;
            }
            exposed=true;
            done[number]=true;
            if(lap>0 && !tuck)lateCells--;
            if(pose==0)tuckPivot=Quaternion.Inverse(originRot)*(p.GetBonePosition(HumanBodyBones.Hips)-station.transform.position);
            Shoot(p,pose,tuck?stepInPose%2:stepInPose);
            if(tuck)tuckCount++;
            Log("CELL n="+number+" c="+CellOf(pose,tuck?stepInPose/2:0,tuck?stepInPose%2:stepInPose)
                +" pose="+pose+" j="+stepInPose+" t="+t.ToString("F3")+" code="+codeError.ToString("F2")
                +" dir="+poseError.ToString("F2")+" motion="+motionError.ToString("F2")+" wait="+sampled);
        }

        private bool CheckPose(VRCPlayerApi p,bool tuck)
        {
            if(directions==null || directions.Length<(number+1)*8)return false;
            Quaternion inv=Quaternion.Inverse(station.transform.rotation);
            poseError=0;motionError=0;
            for(int i=0;i<8;i++)
            {
                HumanBodyBones b=_Limb(i);
                Vector3 a=p.GetBonePosition(b),end=p.GetBonePosition((HumanBodyBones)((int)b+2));
                if(a==Vector3.zero || end==Vector3.zero || (end-a).sqrMagnitude<.000001f)return false;
                Vector3 v=inv*(end-a).normalized;
                if(!(v.sqrMagnitude>.99f) || !(directions[number*8+i].sqrMagnitude>.99f))return false;
                poseError=Mathf.Max(poseError,Vector3.Angle(directions[number*8+i],v));
                motionError=Mathf.Max(motionError,Vector3.Angle(previous[i],v));
                previous[i]=v;
            }
            return poseError<LimbLimit && (!tuck || (Vector3.Dot(previous[4],previous[6])<0 && Vector3.Dot(previous[5],previous[7])<0));
        }

        public float SpinEnd()
        {
            if (spinK < 0 || spinRev <= 0f) return 0f;
            float need = startAt[spinK] + (frames[spinK] - 1) * interval[spinK] + 0.15f - spinWait;
            return spinWait + Mathf.Ceil(Mathf.Max(0.1f, need) * spinRev) / spinRev;
        }

        private static float HipYaw(VRCPlayerApi p)
        {
            Vector3 f = p.GetBoneRotation(HumanBodyBones.Hips) * Vector3.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        private void MeasureFeet(VRCPlayerApi p, Camera cam)
        {
            float u0 = 1f, u1 = 0f;
            for (int i = 0; i < 4; i++)
            {
                HumanBodyBones b = i == 0 ? HumanBodyBones.LeftFoot : (i == 1 ? HumanBodyBones.RightFoot : (i == 2 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes));
                Vector3 w = p.GetBonePosition(b);
                if (w == Vector3.zero) continue;
                float u = cam.WorldToViewportPoint(w).x;
                u0 = Mathf.Min(u0, u);
                u1 = Mathf.Max(u1, u);
            }
            if (u1 < u0) { u0 = 0.4f; u1 = 0.6f; }
            footU0 = Mathf.Clamp01(u0 - 0.03f);
            footU1 = Mathf.Clamp01(u1 + 0.03f);
            Log("FEET u=" + footU0.ToString("F3") + "-" + footU1.ToString("F3"));
        }

        private bool IsPlanted(int k)
        {
            if (motionName == null || k >= motionName.Length) return false;
            string n = motionName[k];
            return n == "Idle" || n == "Punch" || n == "PunchL";
        }

        private bool IsTuck(int k)
        {
            return motionName != null && k < motionName.Length && motionName[k] == "Tuck";
        }

        private bool IsFace(int k) { return motionName != null && k < motionName.Length && motionName[k] == "Face"; }

        // 顔の枠。大きさ = 頭の骨から目までの高さの 2.8 倍(上下それぞれ)。中心は目の少し上。初めに撮る表情で 1 回だけ測り、あとは頭の骨に付けて動かす(表情で大きさが変わらない)
        private void AimFace(VRCPlayerApi p, float fh, float foot)
        {
            if (faceSized) return;
            faceSized = true;
            Vector3 head = p.GetBonePosition(HumanBodyBones.Head);
            Vector3 l = p.GetBonePosition(HumanBodyBones.LeftEye), r = p.GetBonePosition(HumanBodyBones.RightEye);
            float up = l != Vector3.zero && r != Vector3.zero ? (l.y + r.y) * 0.5f - head.y : 0f;
            // 目の骨が無い・頭の骨と同じ所にある体は、VRChat の目の高さ(作者が目の間に置く)から
            if (up < fh * 0.02f || up > fh * 0.35f) up = foot + p.GetAvatarEyeHeightAsMeters() - head.y;
            up = Mathf.Clamp(up, fh * 0.04f, fh * 0.17f);
            faceHalf = up * 2.8f;
            faceFromHead = Vector3.up * (up + faceHalf * 0.12f);
            Log("FACE eye=" + (up / fh).ToString("F3") + " half=" + faceHalf.ToString("F3") + " need=" + faceNeed.ToString("F2"));
        }

        // 顔の枠を wide 倍にする。下の端は動かさない
        private void WidenFace(float wide)
        {
            faceFromHead += Vector3.up * (faceHalf * (wide - 1f));
            faceHalf *= wide;
        }

        // 頭のまわりを、顔の枠の 2 倍の広さで、撮影板の一番後ろの枠に写す(表へは写さない)
        private void ShootHead(VRCPlayerApi p, float fh, float foot, int layer)
        {
            int w = viewFirst[frames.Length - 1];
            AimFace(p, fh, foot);
            WidenFace(2f);
            faceSized = false; // 本番の枠は、顔を撮る時に測り直す
            Camera cam = copies[4];
            AimShot(cam, p.GetBonePosition(HumanBodyBones.Head) + faceFromHead, station.transform.rotation, viewYaw[w], viewPitch[w], viewRoll[w], faceHalf, 3f);
            cam.cullingMask = layer;
            cam.targetTexture = ShotTex();
            cam.allowMSAA = true;
            cam.rect = new Rect((ShotSlots - 1f) / ShotSlots, 0f, 1f / ShotSlots, 1f);
            headShot = true;
            if (renderByEnable) cam.enabled = true;
            else cam.Render();
        }

        // 写した絵から、要る枠の大きさを 1 画素に書き(AvrcCoverage.shader の 5 番)、読み戻す
        private void AskHead()
        {
            headShot = false;
            if (headTex == null) headTex = new RenderTexture(1, 1, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            VRCGraphics.Blit(shotTex, headTex, hitCoverageMat, 5);
            headAsk = session;
            VRCAsyncGPUReadback.Request(headTex, 0, TextureFormat.RGBA32, (IUdonEventReceiver)this);
        }

        private void HeadRead(VRCAsyncGPUReadbackRequest request)
        {
            if (headAsk != session) return; // 前の撮影の答え
            headAsk = 0;
            byte[] one = new byte[4];
            if (request.hasError || !request.TryGetData(one, 0)) return; // 次の停止点で、もう一度測る
            faceNeed = Mathf.Max(1f, one[0] / 64f);
        }

        private void MakeCopies()
        {
            if(copies!=null || cams==null || cams.Length<2)return;
            copies=new Camera[5]; // 5 つ目は、顔の枠を測るため
            for(int i=0;i<5;i++)copies[i]=Instantiate(cams[i/2%2].gameObject).GetComponent<Camera>();
        }

        private void Shoot(VRCPlayerApi p, int k, int j)
        {
            float fh = fitHeight > 0.05f ? fitHeight : (viewHeight / Mathf.Max(0.5f, fitMargin));
            bool isTuck = IsTuck(k);
            float ortho = fh * 0.5f * fitMargin; // 姿勢で大きさを変えない。丸まりは中心合わせのみ
            Transform st = station.transform;
            Vector3 hips = p.GetBonePosition(HumanBodyBones.Hips);
            float curFootY = MinFootY(p, st.position.y);
            float sole = fh * soleFrac;
            bool isAir = airborne != null && k < airborne.Length && airborne[k];
            float anchorY;
            if (!isAir)
            {
                anchorY = curFootY - sole;
                if (!baseFootValid)
                {
                    baseHipAboveFoot = hips != Vector3.zero ? Mathf.Max(0.2f, hips.y - curFootY) : fh * 0.45f;
                    baseFootValid = true;
                }
            }
            else
            {
                if (hips != Vector3.zero && baseFootValid)
                    anchorY = Mathf.Min(curFootY, hips.y - baseHipAboveFoot) - sole;
                else
                    anchorY = curFootY - sole;
            }
            Vector3 foot = (hips != Vector3.zero)
                ? new Vector3(hips.x, anchorY, hips.z)
                : new Vector3(st.position.x, anchorY, st.position.z);
            if (!isAir && !orbit[k] && IsPlanted(k))
            {
                if (!planted[k]) { plantAt[k] = foot; planted[k] = true; if (j == 0) Log("PLANT pose=" + k + " x=" + foot.x.ToString("F3") + " z=" + foot.z.ToString("F3")); }
                foot = new Vector3(plantAt[k].x, anchorY, plantAt[k].z);
            }
            Vector3 target = foot + Vector3.up * (ortho * (1f - 2f * groundFrac));
            if (isTuck && hips != Vector3.zero)
            {
                Vector3 head = p.GetBonePosition(HumanBodyBones.Head);
                target = head != Vector3.zero ? (hips + head) * 0.5f : hips;
            }
            int nd = DirsOf(k);
            bool isFace = IsFace(k);
            if (isFace)
            {
                if (!faceSized)
                {
                    AimFace(p, fh, curFootY);
                    if (faceNeed > 1f) WidenFace(Mathf.Min(faceNeed, FaceWide));
                }
                target = p.GetBonePosition(HumanBodyBones.Head) + faceFromHead;
                ortho = faceHalf;
                faceGot[j] = true;
            }

            Quaternion baseRot = st.rotation;
            if (orbit[k] && spinRev > 0f && spinRefOk)
            {
                float by = HipYaw(p) - spinRef;
                baseRot = Quaternion.Euler(0f, by, 0f);
                if (j == 0 || j == frames[k] - 1) Log("SPINYAW j=" + j + " body=" + Mathf.DeltaAngle(0f, by).ToString("F1") + " seat=" + Mathf.DeltaAngle(0f, st.rotation.eulerAngles.y).ToString("F1"));
            }
            int layer = CameraMask(p.isLocal);
            if(photoLight!=null)photoLight.enabled=true;

            // 最初の立ち姿で予備の4枠も埋める。最初に確認できたTuckで4枠とも更新し、
            // 以後は止まるごとに右0・右1・左0・左1を更新。表示と当たり表は同じ実画素を読む。
            bool seedIdle=k==0 && j==0 && tuckCount==0 && frames.Length>1 && IsTuck(1);
            bool seedTuck=isTuck && tuckCount==0;
            int count=seedIdle?nd+4:seedTuck||isFace?4:isTuck?1:nd; // 顔は 2×2 マスを、4 つのカメラで 1 マスずつ撮る
            if(seedIdle || seedTuck || isFace)MakeCopies();
            for(int i=0;i<ShotSlots;i++)shotTo[i]=-1f;
            // 広げて収まった体は、表情で首を傾けた時に縁へ触れる分だけ。収まらない体は、広く消す
            shotSoft=!isFace||faceNeed<=1f?0f:faceNeed<=FaceWide?.05f:.14f;
            if(!isFace && !isTuck && !isAir && !orbit[k] && faceNeed==0f && headAsk==0 && count<ShotSlots && HasViews() && IsFace(frames.Length-1))ShootHead(p,fh,curFootY,layer);
            for (int i=0;i<count;i++)
            {
                bool copy=(seedIdle && i>=nd)||seedTuck;
                int id=seedIdle?i-nd:i;
                int d=copy?id/2:isTuck?stepInPose/2:isFace?0:i;
                // 何コマおきかで撮る向きは、当たらない停止点では撮らない
                if(!copy && HasViews() && j % viewEvery[viewFirst[k]+d] != 0) continue;
                Camera cam=copy||isFace?copies[id]:cams[d];
                int c=copy?CellOf(1,d,id%2):CellOf(k,d,j)+(isFace?i%2+i/2*cols:0);
                // 宣言のあるゲームの向きは下の viewYaw。dirYaw(2 つ)を 3 つ目の向きで読まない
                float deg = orbit[k] ? j * 360f / frames[k] : HasViews() ? 0f : dirYaw[d];
                float down = Mathf.Clamp(pitchDeg, -12f, 12f), lean = 0f;
                if (HasViews())
                {
                    int w = viewFirst[copy ? 1 : k] + d;
                    deg = viewYaw[w]; down = viewPitch[w]; lean = viewRoll[w];
                }
                AimShot(cam, target, baseRot, deg, down, lean, isFace ? ortho * .5f : ortho, isFace ? 3f : 1.8f);
                if (isFace) cam.transform.position += cam.transform.rotation * new Vector3((i % 2 - .5f) * ortho, (.5f - i / 2) * ortho, 0f);
                cam.cullingMask = layer;
                cam.targetTexture = ShotTex();
                cam.allowMSAA = true;
                cam.rect = new Rect((float)i / ShotSlots, 0f, 1f / ShotSlots, 1f);
                shotTo[i] = c;
                // 足の幅は0番のマスで測る。0番が撮れない時のために、最初の立った姿でも測っておく
                if (c == 0 || (!feetSet && !isAir && !isTuck && !isFace)) { MeasureFeet(p, cam); feetSet = true; }
                if (c < got.Length && !isFace) got[c] = true;
                if (renderByEnable) cam.enabled = true;
                else cam.Render();
            }
            shotPending = true;
            if(!renderByEnable){ FlushShot(); if(photoLight!=null)photoLight.enabled=false; }
            shotCells++;
        }

        private void AimShot(Camera cam, Vector3 target, Quaternion rot, float deg, float pitch, float lean, float ortho, float high)
        {
            // 骨が移動に遅れた時も、追跡先をこの席の近くに限る。範囲の検算は record-isolation。
            Vector3 seat = station.transform.position;
            Vector3 delta = Quaternion.Inverse(rot) * (target - seat);
            target = seat + rot * (Vector3.ClampMagnitude(new Vector3(delta.x, 0f, delta.z), 0.75f)
                + Vector3.up * Mathf.Clamp(delta.y, -0.35f, high));
            // 席と一緒にカメラも回す。写真自体は正立させ、画面での回転はゲームに任せる。
            Vector3 side = rot * Quaternion.Euler(0f, deg, 0f) * Vector3.right;
            Vector3 up = rot * Vector3.up;
            // どの角度・傾きでも、写る範囲は席から水平 4.4m・上下 5.4m の中(隣の撮影席は 8m 先)
            pitch = Mathf.Clamp(pitch, -60f, 60f);
            Vector3 lookDir = (-side - up * Mathf.Tan(pitch * Mathf.Deg2Rad)).normalized;
            float distance = Mathf.Max(2.05f, camDistance);
            Quaternion look = Quaternion.LookRotation(lookDir, up);
            if (lean != 0f) look = look * Quaternion.AngleAxis(lean, Vector3.forward);
            cam.transform.SetPositionAndRotation(target - lookDir * distance, look);
            cam.orthographic = true;
            cam.aspect = 1f;
            cam.orthographicSize = Mathf.Clamp(ortho, 0.01f, 1.8f);
            cam.nearClipPlane = distance - 2f;
            cam.farClipPlane = distance + 2f;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
