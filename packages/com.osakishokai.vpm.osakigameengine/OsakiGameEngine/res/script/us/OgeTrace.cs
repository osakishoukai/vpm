
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeTrace
    {
        public static int _Size() {
            return 328;
        }
        public static int _Inputs() {
            return 8;
        }
        public static int _Events() {
            return 136;
        }
        public static void _Open(int[] t, int now) {
            for (int i = 0; i < 8; i++) t[i] = 0;
            t[4] = now;
        }
        public static void _Bits(int[] t, int bits) {
            int n = t[1];
            int one = OgeTrace._Pack(bits);
            t[0] = t[0] + 1;
            if (n > 0 && OgeTrace._Same(t[7 + n], one)) {
                t[7 + n] = t[7 + n] + 33554432;
                return;
            }
            OgeTrace._Raw(t, one);
        }
        public static int _Pack(int bits) {
            int ab = bits >> 25 & 3;
            return (bits & 33554431) | ((bits & 16) != 0 && ab != 0 ? 60 + ab << 25 : 0);
        }
        public static bool _Same(int last, int one) {
            return last >= 0 && (last & 33554431) == one && (last >> 25) < ((last & 16) != 0 ? 60 : 63);
        }
        public static int _Long(int v) {
            int n = v >> 25 & 63;
            return (v & 16) != 0 && n > 60 ? 1 : n + 1;
        }
        public static int _Keys(int v) {
            int n = v >> 25 & 63;
            return (v & 33554431) | ((v & 16) != 0 && n > 60 ? n - 60 << 25 : 0);
        }
        public static void _Raw(int[] t, int v) {
            if (t[1] >= 128) {
                t[5] = t[5] + 1;
                return;
            }
            t[8 + t[1]] = v;
            t[1] = t[1] + 1;
        }
        public static void _Point(int[] t, int x, int y, int act, bool touch) {
            OgeTrace._Raw(t, -1 - ((touch ? 1 : 0) + act * 2 + OgeTrace._Fit(x) * 8 + OgeTrace._Fit(y) * 131072));
        }
        public static int _Fit(int v) {
            return v < -4096 ? 0 : v > 12287 ? 16383 : v + 4096;
        }
        public static int _Tag(int[] t, int kind, int id) {
            return ((t[0] & 262143) << 14) | ((id + 1 & 511) << 5) | (kind << 4);
        }
        public static void _Heard(int[] t, int tag, int end, int more) {
            if (tag == 0) return;
            if (t[2] >= 96) {
                t[5] = t[5] + 1;
                return;
            }
            t[136 + t[2] * 2] = (tag & -16) | end;
            t[137 + t[2] * 2] = more;
            t[2] = t[2] + 1;
        }
        public static int _Said(bool mute, float volume) {
            return mute || volume < ((float)(0.001f)) ? 8 : 0;
        }
        public static int _Played(int slot, float volume) {
            return slot + ((int)(volume * 100 + 0.5f)) * 16;
        }
        public static int _Taken(int by, int age) {
            return (by >> 5 & 511) + age * 512;
        }
        public static bool _Stalled(int gap) {
            return gap > 500;
        }
        public static bool _Due(int[] t, int now) {
            return t[1] >= 112 || t[2] >= 60 || (t[1] + t[2] > 0 && now - t[4] >= 10000);
        }
        public static void _Next(int[] t, int now) {
            t[1] = 0;
            t[2] = 0;
            t[3] = t[0];
            t[4] = now;
            t[6] = t[6] + 1;
        }
        public static int _Sum(int[] v, int n) {
            int sum = 0;
            for (int i = 0; i < n; i++) sum = (sum & 16777215) * 31 + v[i] & 1073741823;
            return sum;
        }
    }
}
