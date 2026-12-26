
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
        public static int _MaxSteps() {
            return 8;
        }
        public static int _Steps(float debt) {
            int n = ((int)(debt * 60));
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
        public static bool _Idle(float elapsed, bool held) {
            return elapsed > (held ? 10 : 5);
        }
        public static bool _Watch(int mode, bool live) {
            return mode == 1 && live;
        }
        public static bool _ReturnTitle(int mode, bool guide) {
            return mode == 2 && !guide;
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
        public static int _Mask(int axis, bool jump, bool held, bool action) {
            return axis | (jump ? 4 : 0) | (held ? 8 : 0) | (action ? 16 : 0);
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
        public static int _StickBits(float x, float y) {
            return (x < -0.25d ? 1 : x > 0.25d ? 2 : 0) | (y > 0.25d ? 4 : y < -0.25d ? 8 : 0);
        }
        public static int _StickJump(float x, float y, int was, bool live) {
            float ax = x < 0 ? -x : x;
            bool up = was == 0 ? y > ((float)(0.7d)) && y > ax * ((float)(1.7d)) : y > ((float)(0.5d)) && y > ax;
            if (!up) return 0;
            return live && was != 2 ? 1 : 2;
        }
        public static int _StickCode(float x, float y, int was) {
            float ax = x < 0 ? -x : x;
            float ay = y < 0 ? -y : y;
            float far = ax > ay ? ax : ay;
            float off = ax > ay ? ax - ay : ay - ax;
            if (far < ((float)(0.36d))) return 0;
            if (far < ((float)(0.6d)) || off < ((float)(0.12d))) return was;
            return ax > ay ? (x < 0 ? 3 : 4) : (y > 0 ? 1 : 2);
        }
        public static double _SongLevel(double at, double gain, double level) {
            double v = at < 0 ? 0 : level * gain;
            return v > 1 ? 1 : v;
        }
        public static double _SongSeek(double now, double at, double length) {
            double off = now > at ? now - at : at - now;
            return at >= 0 && at < length && off > 0.05d && length - off > 0.05d ? at : -1;
        }
        public static int _FxMax() {
            return 8;
        }
        public static bool _FxSame(float now, float started) {
            return now - started < ((float)(0.06d));
        }
        public static float _FxGain(int others) {
            return ((float)(1.0d / System.Math.Sqrt(others + 1.0d)));
        }
        public static int _FxOldest(float now, float[] started, float[] ends, int slots) {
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
        public static int _TiltBits(double x, double y) {
            double l = System.Math.Sqrt(x * x + y * y);
            double k = l <= 0.0954d ? 0 : l >= 1 ? 1 / l : (l - 0.0954d) / 0.9046d / l;
            x = x * k;
            y = y * k;
            int a = ((int)(x * 120 + (x < 0 ? -0.5d : 0.5d)));
            int b = ((int)(y * 120 + (y < 0 ? -0.5d : 0.5d)));
            a = a < -120 ? -120 : a > 120 ? 120 : a;
            b = b < -120 ? -120 : b > 120 ? 120 : b;
            return (a & 255) << 8 | (b & 255) << 16;
        }
        public static bool _HeldUse(double picked, double used) {
            return picked >= 0.13d && used >= 0.2d;
        }
        public static bool _HeldTell(double age, bool moved) {
            return age >= 1.15d || (moved && age >= 0.1d);
        }
        public static bool _HeldSay(double age) {
            return age >= 1;
        }
        public static bool _HeldHeard(double age) {
            return age < 3;
        }
        public static double _HeldEase(bool watching, double dt) {
            double q = dt * (watching ? 16 : 36);
            return 1 - 1 / (1 + q + q * q / 2 + q * q * q / 6);
        }
        public static bool _HeldAway(double far) {
            return far > 3.2d;
        }
        public static double _TiltLean(double deg) {
            return deg / 19.0d;
        }
        public static double _TiltAngle(double u, double up, double v) {
            double l = System.Math.Sqrt(u * u + v * v);
            if (l < 0.000001d) return 0;
            if (up <= 0) return 90 * u / l;
            double q = l * l;
            return u * (1 + q / 6 + q * q * 0.075d) * 57.29578d;
        }
        public static int _TiltHold(int hold, int hand, bool down, bool latch) {
            if (!down) return !latch && hold == hand ? 0 : hold;
            return latch && hold == hand ? 0 : hand;
        }
        public static bool _TiltKeep(double free) {
            return free < 0.25d;
        }
        public static double _TiltBase(double now, double other, bool held, double free) {
            if (!held && !OgePlay._TiltKeep(free)) return 0;
            double l = System.Math.Sqrt(now * now + other * other);
            return l > 19 ? now * 19 / l : now;
        }
        public static double _TiltNext(double now, double aim, bool held, double free, double dt) {
            if (!held && OgePlay._TiltKeep(free)) return now;
            double q = dt * 36;
            return now + ((held ? aim : 0) - now) * (1 - 1 / (1 + q + q * q / 2 + q * q * q / 6));
        }
        public static int _TiltStep(int s, int held, int pressed) {
            int prev = s & 15;
            int fresh = pressed | (held & (15 - prev));
            int next = held;
            for (int i = 0; i < 4; i++) {
                int n = (s >> (4 + i * 4)) & 15;
                n = n > 0 ? n - 1 : 0;
                if (fresh != 0 && prev == 0) n = 0;
                if (((fresh >> i) & 1) != 0) n = 5; else if (((prev >> i) & 1) != 0 && ((held >> i) & 1) == 0 && held != 0) n = 0;
                next = next | n << (4 + i * 4);
            }
            return next;
        }
        public static int _TiltDirs(int s) {
            if ((s & 15) != 0) return s & 15;
            return ((s & 240) != 0 ? 1 : 0) | ((s & 3840) != 0 ? 2 : 0) | ((s & 61440) != 0 ? 4 : 0) | ((s & 983040) != 0 ? 8 : 0);
        }
        public static double _TiltX(int dirs) {
            return ((dirs & 2) != 0 ? 1 : 0) - ((dirs & 1) != 0 ? 1 : 0);
        }
        public static double _TiltY(int dirs) {
            return ((dirs & 8) != 0 ? 1 : 0) - ((dirs & 4) != 0 ? 1 : 0);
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
        public static bool _StickLeapt(int now, int was) {
            return now == 1 && was != 1;
        }
        public static bool _PointGone(int act) {
            return act == 3;
        }
        public static bool _PrimaryHome(int id) {
            return id == 0;
        }
        public static bool _PrimaryResume(int id) {
            return id == 2;
        }
        public static bool _Paused(int mode) {
            return mode == 2;
        }
        public static bool _Menu(int mode) {
            return mode != 1;
        }
        public static int _MenuFocus(int cards, bool seat, int current, int dir) {
            int first = cards & 15;
            if (first == 15) return -1;
            if (dir == 0) return first;
            int prev = -1;
            bool forward = dir == 2 || dir == 4;
            for (int i = 0; i < 8; i++) {
                int id = cards & 15;
                if (id == 15) {
                    if (!seat) break;
                    id = 1;
                }
                if (forward && prev == current && prev >= 0) return id;
                if (!forward && id == current && prev >= 0) return prev;
                prev = id;
                if ((cards & 15) == 15) break;
                cards = cards >> 4;
            }
            return !forward && current == first ? prev : first;
        }
        public static bool _MenuHas(int cards, int id) {
            for (int i = 0; i < 8; i++) {
                if ((cards & 15) == 15) break;
                if ((cards & 15) == id) return true;
                cards = cards >> 4;
            }
            return false;
        }
        public static int _TapAction(int mode, bool wanted) {
            return mode == 1 ? 1 : mode == 0 && wanted ? 2 : 0;
        }
        public static bool _Burst(int mode, bool wanted) {
            return mode == 1 || mode == 0 && wanted;
        }
        public static bool _Retry(int mode, bool ready) {
            return mode == 3 && ready;
        }
        public static int _Primary(int mode) {
            return mode == 3 ? 0 : mode == 2 ? 2 : 1;
        }
        public static bool _Code(int mode, bool active) {
            return mode == 0 && active;
        }
        public static bool _PadJump(bool code) {
            return !code;
        }
        public static bool _Action(int mode, bool pressed) {
            return mode == 1 && pressed;
        }
        public static int _Direction(int mode, int changed, int look) {
            return changed == 0 && mode != 1 ? look : changed;
        }
        public static bool _Secret(bool tap, bool ui, int select) {
            return tap && !ui && select == 0;
        }
        public static int _InputKey(int help, int key) {
            return help >= 0 ? 0 : key;
        }
        public static bool _CloseGuide(bool interrupt, bool b, bool pointing, bool jump, bool a) {
            return interrupt || b || (!pointing && (jump || a));
        }
        public static bool _Interrupt(int mode, bool pressed, bool latched) {
            return pressed && (mode == 1 || !latched);
        }
        public static int _Key(int direction, bool a) {
            return direction != 0 ? direction : a ? 6 : 0;
        }
        public static bool _Go(int mode, bool code, int select, bool ui, bool confirm, bool jump) {
            return !code && (select == 1 || mode != 3 && !ui && (confirm || mode == 0 && jump));
        }
        public static int _Help(int mode, bool code, int select, bool ui, bool go, bool jump, int direction) {
            if (code || mode != 0 || ui || (!go && select != 3)) return -1;
            return select == 3 || jump && direction == 2 ? 1 : 0;
        }
        public static bool _Block(int mode, bool ui) {
            return ui && mode != 1;
        }
        public static bool _Leave(int mode, bool interrupt) {
            return interrupt && (mode == 0 || mode == 3);
        }
        public static bool _Navigate(int mode, bool ui, int select) {
            return mode != 1 && !ui && select == 0;
        }
        public static bool _Back(int mode, bool b) {
            return b && mode == 2;
        }
        public static bool _Confirm(bool code, bool confirm) {
            return !code && confirm;
        }
        public static bool _Guide(bool bar, bool ownerUi, int stage, bool paused) {
            return bar || ownerUi && (stage == 0 || paused);
        }
        public static bool _WorldMute(bool bgm, bool owner, bool visitor, bool halted, int hear) {
            return bgm && (owner || visitor && !halted && hear > 0);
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
        public static int _Next(int frame, int gap) {
            return frame + gap;
        }
        public static bool _Room(int count, int limit) {
            return count < limit;
        }
        public static bool _GiftBit(int buttons, int bit) {
            return (buttons & bit) != 0;
        }
        public static double _GiftX(double x, double lo, double hi) {
            return x < lo ? lo : x > hi ? hi : x;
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
        public static bool _CreditsOpen(int mode, bool pressed, int t) {
            return mode == 0 && pressed && t < 0;
        }
        public static int _CreditsStep(int t) {
            return t < 0 ? t : t + 1;
        }
        public static int _CreditsGrace() {
            return 12;
        }
        public static int _CreditsLength(int height) {
            return ((int)(((height + 540) * 4 + 2) / 3));
        }
        public static bool _CreditsClose(int t, bool any, int length) {
            return t >= 0 && (any && t >= 12 || t >= length);
        }
        public static float _CreditsScroll(int t) {
            return ((float)(((float)(t)) * ((float)(0.75d))));
        }
        public static bool _RumbleOk(bool mine, bool title, bool paused, bool away) {
            return mine && !title && !paused && !away;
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
        public static bool _RumbleHand(int side, int hand) {
            return side == 0 || side == hand;
        }
        public static int _RumblePhone(int on, int force) {
            return System.Math.Max(20, ((int)(on * force / 100)));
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
        public static float _SeatGap(int tries, int mode) {
            if (tries >= (mode == 0 ? 4 : mode == 3 ? 0 : 1)) return 0;
            return ((float)(tries < 1 ? 0.25d : tries < 2 ? 0.5d : 1.0d));
        }
        public static int _SeatAgain(int tries, int was, int mode) {
            return mode != 0 || was == 0 ? tries : tries < 4 ? 0 : 3;
        }
        public static int _BodyAt(float dist, float scale) {
            return dist < ((float)(0.1d + ((float)(0.3d)) * scale)) ? 1 : 2;
        }
        public static bool _BodyAsk(int away) {
            return away >= 2 && (away - 2) % 8 == 0;
        }
        public static bool _EyeMoved(float now, float seat) {
            return System.Math.Abs(now - seat) > 0.005d;
        }
        public static int _EyeAgain(float now, float back, int times) {
            return System.Math.Abs(now - back) <= 0.005d ? times + 1 : 1;
        }
        public static bool _EyeGiveUp(int times) {
            return times > 3;
        }
        public static bool _BodyRedo(bool asked, int times, int mode) {
            return asked && times < 2 && OgePlay._Title(mode);
        }
    }
}
