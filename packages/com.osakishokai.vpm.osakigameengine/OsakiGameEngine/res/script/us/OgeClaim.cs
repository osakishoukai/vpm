
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeClaim
    {
        public static int _Size() {
            return 8;
        }
        public static int _TimeSize() {
            return 5;
        }
        public static void _Init(int[] c, float[] t) {
            c[0] = -1;
            c[1] = -1;
            c[2] = -1;
            c[3] = 0;
            c[4] = 0;
            c[5] = 0;
            c[6] = 0;
            c[7] = 0;
            t[0] = 0;
            t[1] = 0;
            t[2] = -99;
            t[3] = -99;
            t[4] = -99;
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
        public static int _Sit(int[] c, float[] t, int me, float now, int stamp) {
            c[1] = me;
            c[2] = -1;
            c[3] = 1;
            c[4] = 1;
            c[6] = stamp;
            c[7] = 0;
            t[0] = now;
            t[2] = -99;
            return 4;
        }
        public static int _Stamp(int[] c) {
            return c[6];
        }
        public static bool _Seen(int[] c, float[] t, int who, bool going) {
            if (c[3] == 1 || going || !OgeClaim._Open(c, who)) return false;
            if (c[0] < 0 && c[1] >= 0 && c[1] != who && t[2] >= 0) return false;
            c[1] = who;
            return true;
        }
        public static bool _Exited(int[] c, float[] t, int who, int me, float now) {
            return c[1] == who && (c[3] == 1 || who == me || (c[0] != who && !OgeClaim._Alive(t, now)));
        }
        public static bool _Stood(int[] c, float[] t, int who, int stamp, float now) {
            if (c[3] == 1) {
                if (c[2] == who) c[2] = -1;
                return false;
            }
            if (c[1] == who && c[7] != 0 && c[7] > stamp) return false;
            if (c[0] == who) c[0] = -1;
            if (c[1] != who) return false;
            c[2] = who;
            c[7] = stamp;
            t[2] = -99;
            t[4] = now;
            return true;
        }
        public static void _Sitter(int[] c, int who) {
            c[1] = who;
        }
        public static int _Stand(int[] c) {
            int ask = c[3] == 1 && c[4] > 0 ? 8 : 0;
            if (ask != 0) {
                c[5] = 1;
                c[7] = 0;
                if (c[0] == c[1]) c[0] = -1;
            }
            c[1] = -1;
            c[3] = 0;
            c[4] = 0;
            return ask;
        }
        public static int _Lose(int[] c) {
            c[5] = 1;
            c[7] = 0;
            c[1] = -1;
            c[3] = 0;
            c[4] = 0;
            return 8;
        }
        public static bool _MayShoot(int[] c, float[] t, float now) {
            return c[4] >= 2 || now >= t[0] + 0.4d;
        }
        public static int _Wait(int[] c, float[] t, float now) {
            if (c[4] >= 2) return 1;
            if (now <= (double)(t[0]) + 4) return 0;
            if (!OgeClaim._Open(c, c[1]) || OgeClaim._Second(c, t, now)) return 2;
            c[4] = 3;
            return 1;
        }
        public static bool _Second(int[] c, float[] t, float now) {
            if (c[2] < 0 || (double)(now) - t[2] > 8 || t[2] < (double)(t[0]) + 1) return false;
            return c[7] < c[6] || (c[7] == c[6] && c[2] < c[1]);
        }
        public static int _Rival(int[] c, float[] t, int who, int stamp, float now) {
            if (c[3] != 1 || who == c[1]) return 0;
            if (c[2] != who && c[2] >= 0 && (double)(now) - t[2] <= 8 && c[7] <= stamp) return 0;
            if (c[2] != who) t[4] = now;
            c[2] = who;
            c[7] = stamp;
            t[2] = now;
            return c[4] == 3 && OgeClaim._Second(c, t, now) ? 16 : 0;
        }
        public static bool _TimedOut(int answer) {
            return answer == 2;
        }
        public static int _Asked(int[] c, float[] t, int who, int me, float now) {
            int seen = c[3] == 0 && c[1] >= 0 && OgeClaim._Alive(t, now) ? c[1] : -1;
            if (c[0] < 0 && seen < 0 && who == me && now < (double)(t[3]) + 1) return 256;
            if (c[0] < 0) c[0] = seen >= 0 ? seen : who; else if (c[0] != who && c[0] != me && !OgeClaim._Alive(t, now)) c[0] = who;
            if (c[0] == who && c[3] == 0) t[2] = now;
            return 64;
        }
        public static int _Freed(int[] c, float[] t, int who, int stamp, float now) {
            return 64 + (OgeClaim._Stood(c, t, who, stamp, now) ? 1 : 0);
        }
        public static int _Asking(float[] t, float now) {
            return now >= (double)(t[1]) + 1 ? 64 : 0;
        }
        public static int _Heard(int[] c, float[] t, int who, int me, bool going, float now) {
            c[0] = who;
            t[1] = now;
            bool old = who == me && c[5] == 1;
            if (who != me) c[5] = 0;
            if (c[3] == 1) {
                if (c[4] >= 2) {
                    if (who == me) c[4] = 2;
                    if (c[4] == 3 && who >= 0 && who != me && (c[2] != who || (double)(now) - t[2] > 8)) return 0;
                    return who == c[1] ? 0 : who < 0 ? 4 : 16;
                }
                if (who == me) {
                    if (!old) c[4] = 2;
                } else if (who >= 0) return 32;
                return 0;
            }
            int ask = 0;
            bool idle = !going;
            if (c[1] >= 0 && c[1] != who) {
                if (!OgeClaim._Alive(t, now)) {
                    ask = 1;
                    idle = true;
                    c[2] = who < 0 ? c[1] : -1;
                    c[7] = 0;
                    t[4] = now;
                }
            } else if (idle && c[1] < 0 && who >= 0 && who == c[2]) c[1] = who;
            if (idle && who == me) ask += 8;
            return ask;
        }
        public static int _Moved(int[] c, float[] t, bool owner, float now) {
            if (owner) t[3] = now;
            return c[3] == 1 && c[4] > 0 ? 4 : 0;
        }
        public static int _Gone(int[] c, int who) {
            if (c[0] == who) c[0] = -1;
            if (c[2] == who) c[2] = -1;
            return c[1] == who ? 1 : 0;
        }
        public static int _Respawn(int[] c, int me) {
            return c[3] == 0 && c[0] == me ? 8 : 0;
        }
        public static void _Reset(int[] c) {
            c[0] = -1;
        }
        public static bool _Alive(float[] t, float now) {
            return (double)(now) - t[2] <= 8;
        }
        public static bool _There(float seat, float studio) {
            return seat < 1.5d || studio < 1.5d;
        }
        public static bool _Beside(float seat, float studio) {
            return seat < 3 || studio < 1.5d;
        }
        public static void _HereFrom(int[] c, float[] t, int who, int stamp, float now) {
            if (c[1] < 0 && c[2] == who && c[7] != 0) {
                if (stamp <= c[7]) return;
                if (OgeClaim._Open(c, who)) c[1] = who;
            }
            OgeClaim._HeardFrom(c, t, who, now);
            if (c[1] == who) c[7] = stamp;
        }
        public static bool _HeardFrom(int[] c, float[] t, int who, float now) {
            if (c[3] == 1) {
                if (c[4] == 1) OgeClaim._Rival(c, t, who, c[6] - 1, now); else if (c[2] == who) t[2] = now;
                return false;
            }
            if (c[1] != who) {
                if (!OgeClaim._Open(c, who)) return false;
                if (c[0] < 0) {
                    if (c[1] >= 0 && OgeClaim._Alive(t, now)) return false;
                    bool old = (double)(now) - t[4] > 6 && (double)(now) - t[2] > 8;
                    if ((double)(now) - t[1] <= 6 && (c[2] != who || (double)(now) - t[4] < 1.5d || old)) {
                        if (c[2] != who) c[7] = 0;
                        if (c[2] != who || old) {
                            c[2] = who;
                            t[4] = now;
                        }
                        return true;
                    }
                }
                c[1] = who;
            }
            t[2] = now;
            return true;
        }
        public static int _ClaimTick(int[] c, float[] t, bool owner, float now) {
            if (c[3] == 1 && (c[4] == 3 || (c[4] == 1 && now > (double)(t[0]) + 4))) return 4;
            bool stale = c[3] == 0 && (c[1] >= 0 || c[0] >= 0) && (double)(now) - t[1] > 6;
            if (!OgeClaim._Alive(t, now)) t[2] = -99;
            bool alive = t[2] >= 0;
            if (owner) {
                if (c[0] < 0 && c[1] >= 0 && alive) c[0] = c[1];
            } else if (stale && !alive && c[0] >= 0) {
                c[2] = c[0];
                c[7] = 0;
                t[4] = now;
                c[0] = -1;
            }
            int gone = c[3] == 0 && c[1] >= 0 && c[1] != c[0] && !alive ? 1 : 0;
            return gone + (owner ? (c[0] >= 0 ? 64 : 0) : stale ? 128 : 0);
        }
        public static float _SeatGap(int tries, int mode) {
            if (tries >= (mode == 0 ? 4 : mode == 3 ? 0 : 1)) return 0;
            return ((float)(tries < 1 ? 0.25d : tries < 2 ? 0.5d : 1.0d));
        }
        public static int _SeatAgain(int tries, int was, int mode) {
            return mode != 0 || was == 0 ? tries : tries < 4 ? 0 : 3;
        }
        public static int _BodyAt(float dist, float scale) {
            return dist < ((float)(0.1d + (double)(((float)(0.3d))) * scale)) ? 1 : 2;
        }
        public static bool _BodySight(bool drawn, float dist, float dot) {
            return drawn && dist <= 4.0d && dot > 0.9d;
        }
        public static int _BodySeen(int times, bool seen) {
            return !seen ? 0 : times < 9 ? times + 1 : 9;
        }
        public static bool _BodySure(int times) {
            return times >= 9;
        }
        public static bool _BodyAsk(int away) {
            return away >= 2 && (away - 2) % 8 == 0;
        }
        public static bool _BodyRedo(bool asked, int times, int mode) {
            return asked && times < 2 && OgePlay._Title(mode);
        }
        public static bool _EyeMoved(float now, float seat) {
            return System.Math.Abs((double)(now) - seat) > 0.005d;
        }
        public static int _EyeAgain(float now, float back, int times) {
            return System.Math.Abs((double)(now) - back) <= 0.005d ? times + 1 : 1;
        }
        public static bool _EyeGiveUp(int times) {
            return times > 3;
        }
        public static bool _ShootLeave(int got) {
            return got != 0;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
