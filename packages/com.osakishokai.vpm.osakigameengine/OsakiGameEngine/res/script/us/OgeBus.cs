using UdonSharp;
using UnityEngine;

namespace com.osakishokai.osakigameengine.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeBus : UdonSharpBehaviour
    {
        public const float TitleSafe = 0.08f;
        // 画面の四角の定義(OGE 1か所。Editor・ランタイムの全置き方がここを基準にする)。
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
        // 遊びの座標の広さは OS の宣言。ここは作品の組んだ物が読む名前だけ
        public const float GameWidth = OgeUiLayout.Width, GameHeight = OgeUiLayout.Height;
        public const float GameUnitM = ScreenW / GameWidth;
        // 観る人の釦の列を、立体の画面のどこに置くか(m)。並びと大きさは OS の OgeUiLayout(960×540)。ここは長さを直すだけ
        public const float ControlsBtnH = OgeUiLayout.WatchSpeakerH * GameUnitM;
        public const float ControlsY = ScreenCenterY + (GameHeight * 0.5f - OgeUiLayout.WatchSpeakerY) * GameUnitM, ControlsZ = ScreenZ + PlayCanvasOffsetZ;
        public const float SpeakerW = OgeUiLayout.WatchSpeakerW * GameUnitM, SpeakerX = (OgeUiLayout.WatchSpeakerX - GameWidth * 0.5f) * GameUnitM;
        public const float CheerBtnW = OgeUiLayout.WatchCheerW * GameUnitM, CheerBtnX = (OgeUiLayout.WatchCheerX - GameWidth * 0.5f) * GameUnitM;
        public const float GuideBtnW = OgeUiLayout.WatchGuideW * GameUnitM, GuideBtnX = (OgeUiLayout.WatchGuideX - GameWidth * 0.5f) * GameUnitM;
        public const float ControlsFromRight = ScreenHalfW - SpeakerX - SpeakerW * 0.5f, ControlsRightEdge = CheerBtnX + CheerBtnW * 0.5f;
        public const float ControlsGap = SpeakerX - SpeakerW * 0.5f - ControlsRightEdge;
        // スマホの板の押し口の番号と、prefab の中の物の名前。名前は探すための札で、押した時に何が起きるかは、OS がその番号に並べた札(OgeMenu._Order)が決める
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
        // 曲・効果音の入り切りの入れ物。始めの値(OgeMenu._SoundFirst)と替えた値は OS が決め、台を開く時と替えた時に書かれる
        [System.NonSerialized] public bool bgm, se;
        public AvatarRecorder recorder;
        [System.NonSerialized] public OgeDeck soundDeck;
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
