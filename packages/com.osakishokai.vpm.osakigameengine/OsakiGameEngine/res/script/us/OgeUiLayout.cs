
using UnityEngine;
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeUiLayout
    {
        public const float Width = 960f, Height = 540f;
        public const float ControlsBandY0 = 486f, ControlsBandY1 = 540f;
        public const float WatchSpeakerX = 880f, WatchSpeakerY = 514f, WatchSpeakerW = 86.667f, WatchSpeakerH = 36f;
        public const float WatchCheerX = 753.333f, WatchCheerY = 514f, WatchCheerW = 134.667f, WatchCheerH = 36f;
        public const float WatchGuideX = 611.333f, WatchGuideY = 514f, WatchGuideW = 117.333f, WatchGuideH = 36f;
        public static Vector4 UiLeaveRect(int view, int dev)
        {
            if (view == 2 || view == 6)
            {
                return new Vector4(814f,510.67f,268f,45f);
            }
            return new Vector4(836f,510.67f,156f,45f);
        }
        public static Vector4 UiRect(int view, int btnId, int dev)
        {
            if (btnId == 1 && (view == 2 || view == 4 || view == 5 || view == 6 || view == 7 || view == 10 || view == 31)) return UiLeaveRect(view, dev);
            if (view == 1 && btnId == 10) return new Vector4(480f,334f,260f,68f);
            if (view == 1 && btnId == 11) return new Vector4(75f,510.67f,126f,45f);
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
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
