
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeEntry
    {
        public static int _EntrySize() {
            return 9;
        }
        public static void _EntrySee(int[] p, int raw, bool point) {
            p[7] = p[7] & raw;
            int now = raw & ~p[7];
            int was = p[1];
            p[1] = now;
            p[0] = p[0] | now & ~was & 255;
            int grip = now >> 8 & 3;
            if (grip != 0) {
                p[5] = p[5] | grip | (grip == 3 ? 4 : 0) | (point ? 8 : 0);
                return;
            }
            if (p[5] != 0 && (p[5] & 12) == 0 && !point) p[0] = p[0] | (p[5] & 3) << 5;
            p[5] = 0;
            p[6] = 0;
        }
        public static void _EntryDrop(int[] p, int bits) {
            p[7] = p[7] | p[1] & bits;
            p[0] = p[0] & ~bits;
            p[1] = p[1] & ~bits;
            if ((bits & 768) != 0) {
                p[5] = 0;
                p[6] = 0;
            }
            if ((bits & 15) != 0) {
                p[3] = 0;
                p[4] = 0;
                p[8] = 0;
            }
        }
        public static int _EntryPush(int[] p, float x, float y, float lookX, float lookY) {
            int again = p[0] & p[2];
            int sent = (p[1] & 255 | p[0]) & ~again;
            p[0] = again;
            p[2] = sent;
            int keys = sent & 15;
            int way = keys | OgeEntry._StickBits(x, y);
            if ((way & 3) == 3) way = way & 12;
            if ((way & 12) == 12) way = way & 3;
            float fx = (way & 3) == 0 && (keys & 3) != 0 ? 0 : (way & keys & 1) != 0 ? -1 : (way & keys & 2) != 0 ? 1 : x;
            float fy = (way & 12) == 0 && (keys & 12) != 0 ? 0 : (way & keys & 4) != 0 ? 1 : (way & keys & 8) != 0 ? -1 : y;
            float size = OgeEntry._EntryRound(fx, fy);
            p[3] = OgeEntry._StickCode(((float)(fx / size)), ((float)(fy / size)), p[3]);
            p[4] = OgeEntry._StickCode(lookX, lookY, p[4]);
            bool lift = (way & keys & 4) != 0;
            p[8] = (p[1] & 1024) != 0 ? 0 : lift || (way & 12) != 0 ? OgeEntry._StickJump(lift ? 0 : fx, lift ? 1 : fy, p[8]) : 0;
            int grip = p[1] >> 8 & 3;
            if (grip == 3 && p[6] < 40) p[6] = p[6] + 1;
            return sent & 240 | way | (p[3] != 0 ? p[3] : p[4]) << 8 | (grip == 3 && p[6] >= 40 ? 128 : 0) | ((grip == 1 || grip == 2) && (p[5] & 12) == 0 ? 2048 : 0) | p[8] << 12 | (grip == 1 && (p[5] & 8) == 0 ? 16384 : 0);
        }
        public static int _EntryShow(int takes, bool phone) {
            if (!phone) return 0;
            return takes & 240 | ((takes & 15) == 0 ? 0 : (takes & 128) != 0 ? 1 : 2);
        }
        public static bool _EntryFlick(int[] p, int show, float x, float y) {
            int way = (show & 2) == 0 ? 0 : OgeEntry._Swipe(x, y);
            if (way == 0) return false;
            p[0] = p[0] | (way == 1 ? 4 : way == 2 ? 8 : way == 3 ? 1 : 2);
            return true;
        }
        public static int _EntryGrip(bool down, bool both, bool point, bool ok) {
            if (point) return both ? 3 : 1;
            return down && ok ? (both ? 12 : 8) : 0;
        }
        public static bool _EntryClick(bool click, bool trigger, bool other) {
            return click && !trigger && !other;
        }
        public static bool _EntryKnob(float[] cards, int n, int knob, float[] at) {
            for (int i = 0; i < n; i++) {
                int r = i * 6;
                if (knob < 0 || (double)(cards[r + 1]) != knob) continue;
                for (int k = 0; k < 4; k++) at[k] = cards[r + 2 + k];
                return true;
            }
            return false;
        }
        public static float _EntryRound(float x, float y) {
            float size = ((float)(System.Math.Sqrt((double)(((float)(((float)(x * x)) + ((float)(y * y))))))));
            return size > 1 ? size : 1;
        }
        public static int _StickBits(float x, float y) {
            return (x < -0.25d ? 1 : x > 0.25d ? 2 : 0) | (y > 0.25d ? 4 : y < -0.25d ? 8 : 0);
        }
        public static int _StickJump(float x, float y, int was) {
            float ax = x < 0 ? -x : x;
            bool up = was == 0 ? y > ((float)(0.7d)) && y > (double)(ax) * ((float)(1.7d)) : y > ((float)(0.5d)) && y > ax;
            return up ? 1 : 0;
        }
        public static int _StickCode(float x, float y, int was) {
            float ax = x < 0 ? -x : x;
            float ay = y < 0 ? -y : y;
            float far = ax > ay ? ax : ay;
            float off = ((float)(ax > ay ? (double)(ax) - ay : (double)(ay) - ax));
            if (far < ((float)(0.36d))) return 0;
            if (far < ((float)(0.6d)) || off < ((float)(0.12d))) return was;
            return ax > ay ? (x < 0 ? 3 : 4) : (y > 0 ? 1 : 2);
        }
        public static int _Swipe(double x, double y) {
            double a = System.Math.Abs(x);
            double b = System.Math.Abs(y);
            return a < 24 && b < 24 ? 0 : b > a ? (y < 0 ? 1 : 2) : (x < 0 ? 3 : 4);
        }
        public static double _PullFull(double width) {
            return System.Math.Min(102.0d, System.Math.Max(37.0d, width * 0.16d));
        }
        public static int _Stick8(double x, double y) {
            double l = x * x + y * y;
            if (l < 0.0144d) return 0;
            int k = x * x > l * 0.1464d ? (x < 0.0d ? 1 : 2) : 0;
            return y * y > l * 0.1464d ? k | (y < 0.0d ? 4 : 8) : k;
        }
        public static double _PadScale(double w, double h, double boardW, double boardH, double marginX, double wideY, double tallY) {
            double s = System.Math.Min(w * marginX / boardW, h * (w >= h ? wideY : tallY) / boardH);
            if (w < h) s = System.Math.Max(s, System.Math.Min(w / 1000.0d * 1080.0d / boardH, (h * 0.48d - w * 0.28125d) / (boardH * 0.72d)));
            return System.Math.Max(s, System.Math.Min(0.2858d * 1080.0d / boardH, h * 0.98d / boardH));
        }
        public static double _PadBand(double boardW, double declared, double offset) {
            return (boardW - declared) / 2.0d + offset;
        }
        public static double _PadWidth(double w, double h, double aspect) {
            return System.Math.Min(h * aspect, w);
        }
        public static double _PadFrom(double left, double l) {
            return left < 1.0d ? l * 0.37d : System.Math.Max(0.0d, left - l);
        }
        public static double _PadTo(double w, double right, double r) {
            return System.Math.Min(w, right + r);
        }
        public static double _PadDrop(double h, double board, double tall) {
            double top = (h - board) / 2.0d;
            return System.Math.Max(0.0d, System.Math.Min(h * 0.98d - top - board, (h + tall) / 2.0d - top));
        }
        public static double _PadClear(double dx, double dy, double w, double h, double size) {
            return System.Math.Abs(dx) < w + size * 0.2d && System.Math.Abs(dy) < h + size * 0.2d ? 0.6d : 1.0d;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.7.1
