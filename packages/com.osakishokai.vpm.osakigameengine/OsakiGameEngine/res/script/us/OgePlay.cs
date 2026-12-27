
namespace com.osakishokai.osakigameengine.us
{
    public static class OgePlay
    {
        public static float _Protect() {
            return ((float)(4.25d));
        }
        public static float _FrameCap(bool title) {
            return ((float)(title ? 0.033333335d : 0.25d));
        }
        public static int _Steps(float debt) {
            int n = ((int)((double)(debt) * 60));
            return n < 0 ? 0 : n > 8 ? 8 : n;
        }
        public static float _DebtLeft(float debt, int steps) {
            float left = ((float)(debt - ((float)(steps / 60.0d))));
            return left > 0.25d ? ((float)(0.25d)) : left < 0 ? 0 : left;
        }
        public static float _IdleDt() {
            return ((float)(0.016666668d));
        }
        public static int _Seed(int clock) {
            int s = clock % 2147483646 + 1;
            return s % 65537 > 65534 ? s - 2 : s;
        }
        public static int _SeedFirst() {
            return 1729;
        }
        public static bool _Idle(float elapsed, bool held) {
            return (double)(elapsed) > (held ? 10 : 5);
        }
        public static bool _Watch(int mode, bool live) {
            return mode == 1 && live;
        }
        public static bool _WatchBoard(bool board, bool pointing, int mode, bool live) {
            return board && !pointing && OgePlay._Watch(mode, live);
        }
        public static int _Delay() {
            return 150;
        }
        public static bool _Ready(int delay, int quiet) {
            return delay == 0 && quiet >= OgePlay._Delay();
        }
        public static bool _Open(bool ready, float elapsed, float protect) {
            return ready && elapsed >= protect;
        }
        public static int _AB(bool a, bool b) {
            return (a ? 33554432 : 0) | (b ? 67108864 : 0);
        }
        public static int _PointAct(int act, bool live) {
            return live || act == 3 ? act : act == 2 ? 3 : -1;
        }
        public static int _RumbleGap(double sec) {
            return ((int)((sec > 9 ? 9 : sec) * 1000 + 0.5d));
        }
        public static double _SongLevel(double at, double gain, double level) {
            double v = at < 0 ? 0 : level * gain;
            return v > 1 ? 1 : v;
        }
        public static bool _SongFar(float now, float at, bool loose) {
            float off = ((float)(now - at));
            return !loose || (off < 0 ? -off : off) >= ((float)(0.4d));
        }
        public static double _SongSeek(double now, double at, double length) {
            double off = now > at ? now - at : at - now;
            return at >= 0 && at < length && off > 0.05d && length - off > 0.05d ? at : -1;
        }
        public static int _FxMax() {
            return 8;
        }
        public static bool _FxSame(float now, double started) {
            return now - started < ((float)(0.06d));
        }
        public static float _FxGain(int others) {
            return ((float)(1.0d / System.Math.Sqrt(others + 1.0d)));
        }
        public static int _FxOldest(float now, double[] started, double[] ends, int slots) {
            int slot = -1;
            float least = 0;
            for (int i = 0; i < slots; i++) {
                if (ends[i] <= now) continue;
                float len = ((float)(ends[i] - started[i]));
                float left = ((float)((ends[i] - now) / (len > ((float)(0.01d)) ? len : ((float)(0.01d)))));
                if (slot < 0 || left < least) {
                    slot = i;
                    least = left;
                }
            }
            return slot;
        }
        public static bool _Title(int mode) {
            return mode == 0;
        }
        public static bool _Game(int mode) {
            return mode == 1;
        }
        public static bool _AtTitle(int scene) {
            return scene == 0;
        }
        public static bool _Running(int scene) {
            return scene == 2;
        }
        public static int _SnapBacklog(int tier) {
            return tier >= 3 ? 240 : 0;
        }
        public static bool _Flows(bool title, bool stopped) {
            return !title && !stopped;
        }
        public static bool _Aim(bool pointer, bool own, bool pointed, bool running, bool stopped) {
            return pointer && own && pointed && running && !stopped;
        }
        public static bool _JoinOpen(int scene, int peer, bool vacant) {
            return OgePlay._AtTitle(scene) && peer < 0 && vacant;
        }
        public static float _ExitMenu(bool own, float ownerMenu, int scene) {
            return own ? ownerMenu : OgePlay._AtTitle(scene) ? -1.0f : 0.0f;
        }
        public static bool _Ended(int scene) {
            return scene == 3;
        }
        public static bool _CodeOn(int scene, int cmd) {
            return scene == 0 && cmd > 0;
        }
        public static bool _CodeTap(int scene, int cmd) {
            return scene == 0 && cmd >= 8;
        }
        public static double _BestKept(double n) {
            return n >= 2147483647.0 ? 2147483647.0 : n > 0.0d ? System.Math.Floor(n) : 0.0d;
        }
        public static double _BestOf(bool assist, double best) {
            return assist ? 0.0d : OgePlay._BestKept(best);
        }
        public static double _BestMerge(double saved, double now) {
            double a = OgePlay._BestKept(saved);
            double b = OgePlay._BestKept(now);
            return a > b ? a : b;
        }
        public static bool _Reload(bool read, double now, double saved) {
            return !read || now == saved;
        }
        public static double _KeptRead(double n, bool best) {
            double v = n - n == 0.0d ? n : 0.0d;
            return best ? OgePlay._BestKept(v) : v;
        }
        public static bool _KeptOld(bool missing, bool hasOld) {
            return missing && hasOld;
        }
        public static bool _PointGone(int act) {
            return act == 3;
        }
        public static bool _Paused(int mode) {
            return mode == 2;
        }
        public static bool _Menu(int mode) {
            return mode != 1;
        }
        public static bool _MenuHas(int cards, int id) {
            for (int i = 0; i < 8; i++) {
                if ((cards & 15) == 15) break;
                if ((cards & 15) == id) return true;
                cards = cards >> 4;
            }
            return false;
        }
        public static bool _Retry(int mode, bool ready) {
            return mode == 3 && ready;
        }
        public static int _Primary(int mode) {
            return mode == 3 ? 0 : mode == 2 ? 2 : 1;
        }
        public static bool _HomeOk(bool mine, bool seated, bool away) {
            return mine && seated && !away;
        }
        public static int _HomeJob(int i) {
            return i < 4 ? 1 << i : 0;
        }
        public static bool _DecideOk(int mode, bool mine, bool away) {
            return mine && mode != 1 && !away;
        }
        public static bool _JumpOk(int mode, bool seated, bool game) {
            return seated && (mode != 2 || game);
        }
        public static bool _PanelOn(bool reach, bool mine, bool seated, bool away, bool ray) {
            return reach && (!mine || seated && !away && ray);
        }
        public static bool _PressOk(bool mine, bool seated, bool away) {
            return !mine || seated && !away;
        }
        public static bool _ClickOn(int mode, bool mine, bool seated, bool away) {
            return mine && seated && !away && mode != 1;
        }
        public static bool _AimMoved(float x, float y) {
            return ((float)(((float)(x * x)) + ((float)(y * y)))) > 4;
        }
        public static bool _ByRay(bool pointing, bool point, int focus) {
            return pointing || point || focus >= 0;
        }
        public static bool _Stirred(int tap, int way) {
            return (tap & 240) != 0 || way != 0;
        }
        public static bool _RayYield(int tap, int way) {
            return (tap & 255) != 0 || way != 0;
        }
        public static bool _Playing(int mode) {
            return mode != 0;
        }
        public static bool _Cheer(int stage, bool paused) {
            return stage == 2 && !paused;
        }
        public static bool _Send(bool sent, bool sameRound) {
            return !sent || !sameRound;
        }
        public static bool _Offer(int waiting, int donors, bool duplicate, int capacity, int limit) {
            return waiting < capacity && donors < limit && !duplicate;
        }
        public static bool _Deliver(int waiting, int frame, int next, bool room) {
            return waiting > 0 && frame >= next && room;
        }
        public static bool _Room(int count, int limit) {
            return count < limit;
        }
        public static double _GiftX(double x, double lo, double hi) {
            return x < lo ? lo : x > hi ? hi : x;
        }
        public static int _CreditsGrace() {
            return 12;
        }
        public static int _CreditsLength(int height) {
            return ((int)(((height + 540) * 4 + 2) / 3));
        }
        public static bool _RumbleOk(bool mine, bool title, bool paused, bool away) {
            return mine && !title && !paused && !away;
        }
        public static int _RumbleSide(int[] r, int kind, int side, int was) {
            return kind > r[0] ? side : was;
        }
        public static int _RumbleCount(int kind) {
            return kind == 2 ? 6 : kind == 4 ? 3 : 1;
        }
        public static int _RumblePeriod(int kind) {
            return kind == 1 ? 40 : kind == 2 ? 100 : kind == 3 ? 120 : 140;
        }
        public static int _RumbleOn(int kind) {
            return kind == 1 ? 40 : kind == 2 ? 100 : kind == 3 ? 120 : 90;
        }
        public static int _RumbleForce(int kind, int at) {
            return kind == 1 ? 35 : kind == 2 ? 15 + at * 9 : kind == 3 ? 80 : 100;
        }
        public static int _RumbleFine(int kind) {
            return kind == 1 ? 80 : kind == 2 ? 60 : kind == 3 ? 20 : 35;
        }
        public static int _RumbleLong(int kind) {
            return OgePlay._RumbleCount(kind) * OgePlay._RumblePeriod(kind);
        }
        public static int _RumbleStep(int[] r, int kind, int ms, bool ok) {
            r[3] = ms > 3750 ? 0 : System.Math.Max(0, r[3] - ms * 2);
            if (!ok || ms > 250) {
                int was = r[0];
                r[0] = 0;
                r[1] = 0;
                r[2] = 0;
                return was > 0 ? -1 : 0;
            }
            if (r[0] > 0) {
                r[1] = r[1] + ms;
                if (r[1] >= OgePlay._RumbleLong(r[0])) r[0] = 0;
            }
            if (kind > r[0] && kind <= 4 && r[3] + OgePlay._RumbleLong(kind) * 5 <= (kind < 3 ? 4500 : 7500)) {
                r[0] = kind;
                r[1] = 0;
                r[2] = 0;
                r[3] = r[3] + OgePlay._RumbleLong(kind) * 5;
            }
            if (r[0] == 0 || r[1] < r[2] * OgePlay._RumblePeriod(r[0])) return 0;
            r[2] = ((int)(r[1] / OgePlay._RumblePeriod(r[0]))) + 1;
            return OgePlay._RumbleOn(r[0]);
        }
    }
}
