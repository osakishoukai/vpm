
namespace com.osakishokai.osakigameengine.us
{
    public static class OgePress
    {
        public static int _PressSize() {
            return 4;
        }
        public static int _PressTimes() {
            return 2;
        }
        public static void _PressClear(int[] p, float[] t) {
            for (int i = 0; i < 4; i++) p[i] = 0;
            t[0] = 0;
            t[1] = 0;
        }
        public static float _PressLean(float lean, bool plus, bool minus) {
            float v = ((float)((double)(((float)((double)(lean) + (plus ? 1 : 0)))) - (minus ? 1 : 0)));
            return (double)(v) < -1 ? -1 : v > 1 ? 1 : v;
        }
        public static int _PressHold(int[] p, float[] t, int raw, float sec, int device) {
            float step = System.Math.Min(OgePlay._FrameCap(false), sec);
            float chord = (raw & 3) == 3 ? ((float)(t[0] + step)) : 0;
            if (device == 2) chord = (raw & 32) != 0 ? ((float)(t[1] + step)) : 0;
            t[1] = chord;
            int got = ((raw & 4096) != 0 || (raw & 65536) != 0 && (raw & 262144) != 0 || (raw & 524288) != 0 ? 1 : 0) | (chord >= ((float)(1.25d)) ? 2 : 0);
            if (got == 0 && (raw & 3) == 0) {
                chord = 0;
                p[3] = 0;
            }
            t[0] = chord;
            return got;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
