
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeTrace
    {
        public static int _Size() {
            return 328;
        }
        public static int _Runs() {
            return 10;
        }
        public static bool _StallLong(double ms) {
            return ms >= 100.0d;
        }
        public static bool _StallLine(int listed, bool bare, int ms) {
            return !(listed >= 12 || bare && ms < 300);
        }
        public static int _StallSize() {
            return 4;
        }
        public static void _StallOpen(int[] s) {
            OgeTrace._StallClear(s);
            s[3] = 0;
        }
        public static void _StallClear(int[] s) {
            s[0] = 0;
            s[1] = 0;
            s[2] = 0;
        }
        public static bool _StallAny(int[] s) {
            return s[0] > 0;
        }
        public static void _StallAdd(int[] s, int ms) {
            s[0] = s[0] + 1;
            s[1] = s[1] + ms;
            if (ms > s[2]) s[2] = ms;
        }
        public static bool _Stall(int[] s, bool bare, int ms) {
            if (OgeTrace._StallLine(s[3], bare, ms)) {
                s[3] = s[3] + 1;
                return true;
            }
            OgeTrace._StallAdd(s, ms);
            return false;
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
        public static int _Gift(int bits) {
            return bits | 16777216;
        }
        public static bool _Gifted(int bits) {
            return (bits & 16777216) != 0;
        }
        public static int _Plain(int bits) {
            return bits & ~16777216;
        }
        public static void _Raw(int[] t, int v) {
            if (t[1] >= 128) {
                t[5] = t[5] + 1;
                return;
            }
            t[8 + t[1]] = v;
            t[1] = t[1] + 1;
        }
        public static void _Point(int[] t, int x, int y, int act) {
            OgeTrace._Raw(t, -1 - (act * 2 + OgeTrace._Fit(x) * 8 + OgeTrace._Fit(y) * 131072));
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
            return mute || volume < ((float)(0.001d)) ? 8 : 0;
        }
        public static int _Played(int slot, float volume) {
            return slot + ((int)((double)(volume) * 100 + 0.5d)) * 16;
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
        public static int _Field(int row, int i) {
            if (row == 0) return i < 4 ? i + 1 : i == 4 ? 1 : i < 10 ? i : 0;
            if (row == 1) return i == 0 ? 1 : i < 10 ? i + 9 : i == 10 ? 8 : i < 13 ? i + 8 : 0;
            if (row == 2) return i == 0 ? 1 : i == 1 ? 39 : i == 2 ? 12 : i == 3 ? 8 : i < 7 ? i + 17 : 0;
            if (row == 3) return i == 0 ? 1 : i == 1 ? 39 : i == 2 ? 37 : i == 3 ? 8 : i < 12 ? i + 21 : 0;
            if (row == 4 || row == 5) return i == 0 ? 1 : i == 1 ? 39 : i == 2 ? 12 : i == 3 ? 8 : i < 7 ? i + 29 : i == 7 ? 13 : i == 8 ? 36 : 0;
            return i == 0 ? 1 : i == 1 ? 12 : i == 2 ? 8 : i == 3 ? 38 : 0;
        }
        public static int _Cut(int[] t, int gap, int now) {
            if (OgeTrace._Stalled(gap)) return 1;
            return OgeTrace._Due(t, now) ? 2 : 0;
        }
        public static bool _Urgent(int cut) {
            return cut != 2;
        }
        public static int _Since(int now, int begun, int ms) {
            int at = now - begun - ms;
            return at < 0 ? 0 : at;
        }
        public static int _FaultLength() {
            return 200;
        }
        public static int _NameCount() {
            return 12;
        }
        public static int _RowHead(int row) {
            return row == 0 ? 66 : row == 1 ? 67 : row == 6 ? 88 : 75;
        }
        public static int _RowName(int row, int i) {
            if (row == 2) {
                if (i == 0) return 35336;
            }
            if (row == 3) {
                if (i == 0) return 25903;
                if (i == 1) return 24230;
            }
            if (row == 4) {
                if (i == 0) return 24453;
            }
            if (row == 5) {
                if (i == 0) return 22266;
            }
            return 0;
        }
        public static int _WhyName(int why, int i) {
            if (why == 1) {
                if (i == 0) return 27490;
                if (i == 1) return 12414;
                if (i == 2) return 12387;
                if (i == 3) return 12390;
                if (i == 4) return 12356;
                if (i == 5) return 12383;
            }
            if (why == 2) {
                if (i == 0) return 45;
            }
            if (why == 3) {
                if (i == 0) return 38560;
                if (i == 1) return 12375;
                if (i == 2) return 12383;
            }
            if (why == 4) {
                if (i == 0) return 38281;
                if (i == 1) return 12376;
                if (i == 2) return 12383;
            }
            if (why == 5) {
                if (i == 0) return 27425;
                if (i == 1) return 12398;
                if (i == 2) return 22238;
            }
            if (why == 6) {
                if (i == 0) return 32080;
                if (i == 1) return 26524;
            }
            if (why == 7) {
                if (i == 0) return 38988;
                if (i == 1) return 12408;
            }
            return 0;
        }
        public static bool _Later(int row) {
            return row >= 2 && row <= 5;
        }
        public static int _CutGap(int why, int gap) {
            return why == 1 ? gap : 0;
        }
        public static int _CutRow(int[] s, int i) {
            if (OgeTrace._StallAny(s)) return i == 0 ? 2 : i == 1 ? 1 : 0;
            return i == 0 ? 1 : 0;
        }
        public static bool _ResultOnce(int[] t) {
            if (t[7] != 0) return false;
            t[7] = 1;
            return true;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
