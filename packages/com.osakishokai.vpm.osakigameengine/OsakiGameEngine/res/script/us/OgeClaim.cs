
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeClaim
    {
        public static int _Size() {
            return 5;
        }
        public static int _TimeSize() {
            return 3;
        }
        public static void _Init(int[] c, float[] t) {
            c[0] = -1;
            c[1] = -1;
            c[2] = -1;
            c[3] = 0;
            c[4] = 0;
            t[0] = 0;
            t[1] = 0;
            t[2] = -99;
        }
        public static int _Holder(int[] c) {
            return c[0];
        }
        public static int _Player(int[] c) {
            return c[1];
        }
        public static bool _Mine(int[] c) {
            return c[3] == 1;
        }
        public static bool _Claimed(int[] c) {
            return c[4] >= 2;
        }
        public static bool _Open(int[] c, int me) {
            return c[0] < 0 || c[0] == me;
        }
        public static int _Sit(int[] c, float[] t, int me, float now) {
            c[1] = me;
            c[3] = 1;
            c[4] = 1;
            t[0] = now;
            return 4;
        }
        public static bool _Seen(int[] c, float[] t, int who, bool going) {
            if (c[3] == 1 || going || !OgeClaim._Open(c, who)) return false;
            if (c[0] < 0 && c[1] >= 0 && c[1] != who && t[2] >= 0) return false;
            c[1] = who;
            return true;
        }
        public static bool _Exited(int[] c, int who, int me) {
            return c[1] == who && (c[3] == 1 || who == me || c[0] != who);
        }
        public static void _Sitter(int[] c, int who) {
            c[1] = who;
        }
        public static int _Stand(int[] c) {
            int ask = c[3] == 1 && c[4] > 0 ? 8 : 0;
            c[1] = -1;
            c[3] = 0;
            c[4] = 0;
            return ask;
        }
        public static int _Lose(int[] c) {
            c[1] = -1;
            c[3] = 0;
            c[4] = 0;
            return 8;
        }
        public static int _Wait(int[] c, float[] t, float now) {
            if (c[4] >= 2) return 1;
            if (now <= t[0] + 4) return 0;
            if (!OgeClaim._Open(c, c[1])) return 2;
            c[4] = 3;
            return 1;
        }
        public static bool _TimedOut(int answer) {
            return answer == 2;
        }
        public static int _Asked(int[] c, int who) {
            if (c[0] < 0) c[0] = who;
            return 64;
        }
        public static int _Freed(int[] c, int who) {
            if (c[0] == who) c[0] = -1;
            return 64;
        }
        public static int _Asking(float[] t, float now) {
            return now >= t[1] + 1 ? 64 : 0;
        }
        public static int _Heard(int[] c, float[] t, int who, int me, bool going, bool held, float now) {
            c[0] = who;
            t[1] = now;
            if (c[3] == 1) {
                if (c[4] >= 2) {
                    if (who == me) c[4] = 2;
                    return who == c[1] ? 0 : who < 0 ? 4 : 16;
                }
                if (who == me) c[4] = 2; else if (who >= 0) return 32;
                return 0;
            }
            int ask = 0;
            bool idle = !going;
            if (c[1] >= 0 && c[1] != who) {
                ask = 1;
                idle = true;
                c[2] = who < 0 ? c[1] : -1;
            } else if (idle && c[1] < 0 && who >= 0 && who == c[2]) c[1] = who;
            if (held && idle && (c[1] < 0 || ask == 1) && who >= 0 && who != me) ask += 2;
            if (idle && who == me) ask += 8;
            return ask;
        }
        public static int _Moved(int[] c) {
            return c[3] == 1 && c[4] > 0 ? 4 : 0;
        }
        public static int _Gone(int[] c, int who) {
            if (c[0] == who) c[0] = -1;
            return c[1] == who ? 1 : 0;
        }
        public static int _Respawn(int[] c, int me) {
            return c[3] == 0 && c[0] == me ? 8 : 0;
        }
        public static void _Reset(int[] c) {
            c[0] = -1;
        }
        public static bool _Alive(float[] t, float now) {
            return now - t[2] <= 8;
        }
        public static bool _HeardFrom(int[] c, float[] t, int who, float now) {
            if (c[3] == 1 || !OgeClaim._Open(c, who)) return false;
            if (c[0] < 0 && c[1] >= 0 && c[1] != who && OgeClaim._Alive(t, now)) return false;
            if (c[0] < 0 && c[1] != who && now - t[1] > 6) c[1] = who;
            if (c[1] == who || c[0] == who) t[2] = now;
            return true;
        }
        public static int _ClaimTick(int[] c, float[] t, bool owner, float now) {
            if (c[3] == 1 && c[4] == 3) return 4;
            bool stale = c[3] == 0 && (c[1] >= 0 || c[0] >= 0) && now - t[1] > 6;
            if (owner && (c[0] >= 0 || stale)) return 64;
            if (!OgeClaim._Alive(t, now)) t[2] = -99;
            bool alive = t[2] >= 0;
            if (stale && !alive && c[0] >= 0) {
                c[2] = c[0];
                c[0] = -1;
            }
            return (stale ? 128 : 0) + (c[3] == 0 && c[1] >= 0 && c[1] != c[0] && (c[0] >= 0 || !alive) ? 1 : 0);
        }
    }
}
