using UdonSharp;
using UnityEngine;

namespace com.osakishokai.osakigameengine.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeBus : UdonSharpBehaviour
    {
        public const float TitleSafe = 0.08f;
        // 画面の四角の定義。
        public const float ScreenCenterY = 1.315f;
        public const float ScreenW = 1.44f, ScreenH = 0.81f;
        public const float ScreenHalfW = 0.72f, ScreenHalfH = 0.405f;
        public const float ScreenZ = -0.012f;
        public const float ScreenPixelScale = 0.00075f; // ScreenW / 1920f
        public const float SeatZ = -1.185f;
        public const float PlaySeatY = 0.45f;
        // 全ボタン共通の標準レイ距離: 着席時の目の位置(0, ScreenCenterY, SeatZ)から画面内で最も遠いボタン端(948, 533.17)までの実距離
        // sqrt((ScreenZ - SeatZ)^2 + (468 * GameUnitM)^2 + (263.17 * GameUnitM)^2) = 1.423m に少しの余裕(+0.227m)を足した 1.65m(筐体ローカル座標)。
        public const float RayMaxDist = 1.65f;
        // 画面の四角に対する標準 UI の相対位置(m / Canvas mm。画面の中心・半幅・半高から決める。決まり14)
        public const float PlayCanvasOffsetZ = -0.002f;
        public const float ExitHintOffsetX = 0.403f, ExitHintOffsetY = -0.306f, ExitHintOffsetZ = -0.010f;
        public const float ExitHintGameOffsetX = 0.398f, ExitHintGameOffsetY = -0.302f, ExitHintGameOffsetZ = -0.025f;
        public const float ConsoleOffsetY = 0.165f, ConsoleOffsetZ = -0.006f;
        // 観戦者の右下操作帯(音の札・応援する・遊び方): 画面の四角(ScreenHalfW/ScreenHalfH)に対する 1 か所の定義(決まり14)。
        // 画面上段(y=0..85)はスコア・残り時間・HP 等のゲームの領分。音の札は下段右端へ置き、その左に応援する・遊び方を並べる。
        // 既定(ゲームが下の帯 _ControlsBand を言わない時)は下端から 39mm(札の中心)。帯を言うゲームは帯の中へ: 地面の線から ControlsLineGap、画面の縁から ControlsRimGap 空け、
        // 札が帯より高ければ ControlsMinScale まで縮める(OgeLocalOptions.LayoutControls。決まり14)。
        public const float ControlsFromBottom = 0.039f;
        public const float ControlsLineGap = 0.003f, ControlsRimGap = 0.010f, ControlsMinScale = 0.8f;
        public const float ControlsOffsetY = -ScreenHalfH + ControlsFromBottom;
        public const float ControlsY = ScreenCenterY + ControlsOffsetY;
        public const float ControlsOffsetZ = PlayCanvasOffsetZ;
        public const float ControlsZ = ScreenZ + ControlsOffsetZ;
        public const float ControlsFromRight = 0.055f;
        public const float ControlsGap = 0.024f;
        public const float ControlsBtnH = 0.054f;
        public const float SpeakerW = 0.130f;
        public const float SpeakerH = ControlsBtnH;
        public const float SpeakerOffsetZ = PlayCanvasOffsetZ;
        public const float SpeakerX = ScreenHalfW - ControlsFromRight - SpeakerW * 0.5f;
        public const float SpeakerY = ControlsY;
        public const float SpeakerZ = ScreenZ + SpeakerOffsetZ;
        public const float ControlsRightEdge = ScreenHalfW - ControlsFromRight - SpeakerW - ControlsGap;
        public const float CheerBtnW = 0.202f;
        public const float GuideBtnW = 0.176f;
        public const float ControlsPadX = 0.036f;
        public const float ControlsCharW = 0.034f;
        public const float CheerBtnX = (ControlsRightEdge - CheerBtnW * 0.5f) * 1000f;
        public const float GuideVisitorX = (ControlsRightEdge - CheerBtnW - ControlsGap - GuideBtnW * 0.5f) * 1000f;
        public const float GuideOwnerX = -180f;
        public const float GameWidth = 960f, GameHeight = 540f;
        public const float GameUnitM = ScreenW / GameWidth;

        public static string PhoneInput(int channel)
        {
            if (channel == 0) return "Start";
            if (channel == 1) return "Home";
            if (channel == 2) return "_Guide";
            if (channel == 3) return "_Settings";
            if (channel == 4) return "_Music";
            if (channel == 5) return "_Effect";
            if (channel == 6) return "Leave";
            return "";
        }
        public const float ControlsBandY0 = 486f, ControlsBandY1 = 540f;
        public static Vector4 UiLeaveRect(int view, int dev)
        {
            if (view == 2 || view == 6)
            {
                if (dev == 2) return new Vector4(836f,510.67f,156f,45f);
                if (dev == 1) return new Vector4(814f,510.67f,268f,45f);
                if (dev == 3) return new Vector4(824f,510.67f,196f,45f);
                return new Vector4(824f,510.67f,196f,45f);
            }
            return new Vector4(836f,510.67f,156f,45f);
        }
        public static Vector4 UiRect(int view, int btnId, int dev)
        {
            if (btnId == 1 && (view == 2 || view == 4 || view == 5 || view == 6 || view == 7 || view == 10 || view == 31)) return UiLeaveRect(view, dev);
            if (view == 1 && btnId == 10) return new Vector4(480f,334f,260f,68f);
            if (view == 2 && btnId == 0) return new Vector4(480f,334f,260f,56f);
            if (view == 2 && btnId == 2) return new Vector4(65f,510.67f,106f,45f);
            if (view == 2 && btnId == 3) return new Vector4(176f,510.67f,100f,45f);
            if (view == 2 && btnId == 11) return new Vector4(451f,510.67f,126f,45f);
            if (view == 2 && btnId == 4) return new Vector4(307f,510.67f,146f,45f);
            if (view == 4 && btnId == 0) return new Vector4(480f,216f,256f,48f);
            if (view == 4 && btnId == 8) return new Vector4(480f,278f,256f,48f);
            if (view == 4 && btnId == 3) return new Vector4(480f,340f,256f,48f);
            if (view == 4 && btnId == 2) return new Vector4(480f,402f,256f,48f);
            if (view == 5 && btnId == 5) return new Vector4(480f,216f,256f,48f);
            if (view == 5 && btnId == 6) return new Vector4(480f,278f,256f,48f);
            if (view == 5 && btnId == 7) return new Vector4(480f,340f,256f,48f);
            if (view == 5 && btnId == 8) return new Vector4(172f,216f,208f,48f);
            if (view == 5 && btnId == 9) return new Vector4(172f,402f,208f,48f);
            if (view == 5 && btnId == 3) return new Vector4(480f,402f,256f,48f);
            if (view == 31 && btnId == 0) return new Vector4(370f,350f,190f,56f);
            if (view == 31 && btnId == 2) return new Vector4(590f,350f,190f,56f);
            if (view == 6 && btnId == 7) return new Vector4(75f,510.67f,126f,45f);
            if (view == 6 && btnId == 11) return new Vector4(209f,510.67f,126f,45f);
            if (view == 6 && btnId == 0) return new Vector4(353f,510.67f,146f,45f);
            if (view == 6 && btnId == 8) return new Vector4(219f,510.67f,146f,45f);
            if (view == 7 && btnId == 2) return new Vector4(124f,510.67f,156f,45f);
            if (view == 7 && btnId == 9) return new Vector4(480f,300f,640f,342f);
            if (view == 9 && btnId == 10) return new Vector4(904f,510.67f,88f,45f);
            if (view == 11 && btnId == 0) return new Vector4(904f,510.67f,88f,45f);
            if (view == 11 && btnId == 1) return new Vector4(806f,510.67f,92f,45f);
            if (view == 11 && btnId == 2) return new Vector4(708f,510.67f,88f,45f);
            if (view == 8 && btnId == 10) return new Vector4(124f,510.67f,156f,45f);
            if (view == 2 && btnId == 8) return new Vector4(116f,262f,200f,48f);
            if (view == 2 && btnId == 9) return new Vector4(116f,318f,200f,48f);
            if (view == 2 && btnId == 5) return new Vector4(112f,64f,208f,40f);
            if (view == 2 && btnId == 6) return new Vector4(848f,64f,208f,40f);
            if (view == 2 && btnId == 7) return new Vector4(480f,385f,300f,40f);
            return Vector4.zero;
        }
        // ゲーム座標 (960x540 の中心 x,y と幅 w,高 h) を、画面の四角(ScreenCenterY/ScreenW/ScreenH)と同じ場所の RectTransform へ置く。
        public static void PlaceGameRect(RectTransform rt, Transform screenRoot, Vector4 r)
        {
            if (rt == null || screenRoot == null || r.z <= 0f || r.w <= 0f) return;
            Vector3 world = screenRoot.TransformPoint(new Vector3((r.x - GameWidth * 0.5f) * GameUnitM, ScreenCenterY + (GameHeight * 0.5f - r.y) * GameUnitM, ScreenZ + PlayCanvasOffsetZ));
            Vector3 local = rt.parent.InverseTransformPoint(world);
            if (rt.parent.GetComponent<Canvas>() != null) local.z = 0f;
            rt.localPosition = local;
            rt.sizeDelta = new Vector2(r.z * GameUnitM * 1000f, r.w * GameUnitM * 1000f);
        }
        // ゲーム座標をスマホ用 2304x1080 Canvas 上の同じ場所へ置く。
        public static void PlacePhoneRect(RectTransform rt, Vector4 r)
        {
            if (rt == null || r.z <= 0f || r.w <= 0f) return;
            Vector2 spot = new Vector2((192f + r.x * 2f) / 2304f, 1f - r.y / GameHeight);
            rt.anchorMin = spot;
            rt.anchorMax = spot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(r.z * 2f, r.w * 2f);
        }
        // ゲーム座標と同じ場所・大きさの BoxCollider を置く(空席 PLAY の着席当たり判定など)。
        public static void PlaceScreenCollider(BoxCollider box, Transform screenRoot, Vector4 r, float localZ, float depth)
        {
            if (box == null || screenRoot == null || r.z <= 0f || r.w <= 0f) return;
            box.size = new Vector3(r.z * GameUnitM, r.w * GameUnitM, depth);
            Vector3 world = screenRoot.TransformPoint(new Vector3((r.x - GameWidth * 0.5f) * GameUnitM, ScreenCenterY + (GameHeight * 0.5f - r.y) * GameUnitM, localZ));
            box.center = box.transform.InverseTransformPoint(world);
        }
        public Renderer screen;
        [System.NonSerialized] public float zoom = 0.8f;
        [System.NonSerialized] public float height;
        [System.NonSerialized] public bool bgm = true;
        [System.NonSerialized] public bool se = true;
        public AvatarRecorder recorder;
        [System.NonSerialized] public OgeDeck soundDeck;
    }
}
