
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeMenu
    {
        public static void _Reset(int[] s, bool logo, bool bgm, bool se, int delay) {
            for (int i = 0; i < 34; i++) s[i] = 0;
            s[3] = -1;
            s[14] = (bgm ? 2 : 0) | (se ? 4 : 0);
            s[23] = -1;
            s[25] = delay;
            s[31] = logo ? 2400 : 0;
        }
        public static void _Own(int[] s, int mask) {
            s[14] = (s[14] & ~62812160) | (mask << 12);
        }
        public static bool _Naming(int[] s, int id) {
            return s[0] == 5 && id == 7;
        }
        public static bool _IsOwn(int[] s, int id) {
            return id >= 5 && id <= 7 && s[0] == 2 && (s[26] & (1 << id)) != 0;
        }
        public static bool _HasPhoto(int[] s) {
            return (s[14] & 131072) == 0;
        }
        public static int _At(int[] s, int n) {
            int cards = s[8];
            for (int i = 0; i < 8; i++) {
                int id = cards & 15;
                if (id == 15) break;
                if (n == 0) return id;
                n--;
                cards = cards >> 4;
            }
            for (int k = 5; k < 7; k++) if (OgeMenu._IsOwn(s, k)) {
                if (n == 0) return k;
                n--;
            }
            return -1;
        }
        public static float _Logo(int[] s, int ms, bool press) {
            int left = s[31] - ms;
            if (left <= 0 || press && left <= 2000) left = 0;
            s[31] = left;
            if (s[0] == 3 && s[6] > 0) {
                s[6] = s[6] + (ms > 50 ? 50 : ms);
                if (s[6] > 4500) {
                    s[6] = 0;
                    s[14] = s[14] | 4194304;
                }
            } else if (s[6] > 0 && ms > 0) s[6] = ((s[6] - 1 + ms) % 1200) + 1;
            return ((float)(left > 2000 ? (2400 - left) / 400.0d : 1.0d));
        }
        public static void _Clock(int[] s, bool down, int ms, int delay) {
            int step = ms > 50 ? 50 : ms;
            s[24] = s[24] > step ? s[24] - step : 0;
            s[25] = down ? 0 : s[25] + step < delay ? s[25] + step : delay;
            if ((s[7] & 261632) != 0) {
                int age = (s[7] >> 18) + (step > 16 ? step >> 4 : 1);
                s[7] = age > 63 ? s[7] & 511 : (s[7] & 262143) | (age << 18);
            }
        }
        public static void _Learn(int[] s, int did) {
            int fresh = did & ~s[7] & 511;
            if (s[9] != 1 || fresh == 0) return;
            int age = s[7] >> 18;
            s[7] = (s[7] & 262143) | fresh | (fresh << 9) | ((age > 12 ? 12 : age) << 18);
        }
        public static int _Did(int keys) {
            int ab = ((keys & 33554432) != 0 ? 32 : 0) | ((keys & 67108864) != 0 ? 64 : 0);
            return (keys & 3) | ((keys & 32) != 0 ? 4 : 0) | ((keys & 128) != 0 ? 8 : 0) | ((keys & 4) != 0 ? 16 : 0) | ((keys & 16) == 0 ? 0 : ab != 0 ? ab : 96);
        }
        public static int _PointAct(int[] s, int act) {
            int got = OgePlay._PointAct(act, OgeMenu._CanTick(s));
            if (got == 1 || got == 4) OgeMenu._Learn(s, 256);
            return got;
        }
        public static void _Calm(int[] s, int ms, bool down) {
            bool late = (s[32] >> 10) > 7940;
            s[32] = OgeMenu._HushStep(s[32], ms, down);
            if (late && s[32] == 0) s[24] = 0; else if (down) OgeMenu._Hold(s);
        }
        public static void _Hold(int[] s) {
            if (s[9] == 3 && s[11] == 0 && s[24] < 600) s[24] = 600;
        }
        public static int _HushStart() {
            return 1024;
        }
        public static int _HushStep(int h, int ms, bool down) {
            if (h == 0) return 0;
            int step = ms > 50 ? 50 : ms;
            int age = (h >> 10) + step;
            int quiet = down ? 0 : (h & 1023) + step;
            return quiet >= 400 || age > 8000 ? 0 : (age << 10) | quiet;
        }
        public static int _HushTouch(int h) {
            return (h >> 10) << 10;
        }
        public static bool _Tap(int[] s) {
            if (s[32] == 0) return false;
            s[32] = OgeMenu._HushTouch(s[32]);
            return true;
        }
        public static bool _Deaf(int[] s) {
            if (OgeMenu._Tap(s)) return true;
            if (s[9] == 3 && s[11] == 0) {
                s[32] = OgeMenu._HushStart();
                OgeMenu._Hold(s);
            }
            return false;
        }
        public static void _Lay(int[] s, int stage, float elapsed, float protect, bool ready, bool canLeave, bool logs, bool credits, bool cursor, bool aim, int named, int more) {
            bool own = named < 0;
            if ((s[14] & 131072) != 0) logs = false;
            int phase = stage == 0 ? 0 : stage == 3 ? 3 : s[13] != 0 ? 2 : 1;
            if (phase != s[23]) {
                s[10] = 0;
                s[11] = 0;
                s[23] = phase;
                s[32] = phase == 3 && own ? OgeMenu._HushStart() : 0;
                if (phase != 2) s[13] = 0;
            }
            if (phase == 3 && s[11] == 0 && elapsed < protect) s[24] = 1000;
            if (phase == 3 ? s[32] == 0 && elapsed >= protect && (s[24] == 0 || elapsed >= ((float)((double)(protect) + 7))) : ready || phase == 0) s[11] = 1;
            bool armed = phase == 2 || s[11] != 0;
            int view = !own ? named : s[10] != 0 ? s[10] : phase == 0 ? (armed ? 2 : 0) : phase == 1 ? 3 : phase == 2 ? 4 : 6;
            int flags = (s[14] & -8388610) | (armed ? 8 : 0) | (canLeave ? 0 : 16) | (logs ? 32 : 0) | (credits ? 64 : 0) | more;
            if (own && canLeave) flags = flags | 1;
            if (phase == 0) flags = flags | 512; else flags = flags & ~50331648;
            int cards = 15;
            int preferred = -1;
            if (view == 1) {
                if ((flags & 32) != 0) cards = (cards << 4) | 11;
                cards = (cards << 4) | 10;
            }
            if (view == 2) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                if ((flags & 32) != 0) cards = (cards << 4) | 11;
                if ((flags & 64) != 0) cards = (cards << 4) | 4;
                cards = (cards << 4) | 3;
                cards = (cards << 4) | 2;
                cards = (cards << 4) | 0;
            }
            if (view == 4) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                cards = (cards << 4) | 2;
                cards = (cards << 4) | 3;
                cards = (cards << 4) | 8;
                cards = (cards << 4) | 0;
            }
            if (view == 31) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                cards = (cards << 4) | 2;
                cards = (cards << 4) | 0;
            }
            if (view == 6) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                if ((flags & 32) == 0) cards = (cards << 4) | 8;
                if ((flags & 32) != 0) cards = (cards << 4) | 0;
                if ((flags & 32) != 0) cards = (cards << 4) | 11;
                cards = (cards << 4) | 7;
            }
            if (view == 7) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                cards = (cards << 4) | 2;
            }
            if (view == 9) {
                cards = (cards << 4) | 10;
            }
            if (view == 5) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
                if ((flags & 16777216) != 0) cards = (cards << 4) | 9;
                cards = (cards << 4) | 3;
                if ((flags & 33554432) != 0) cards = (cards << 4) | 8;
                if ((flags & 1) == 0) cards = (cards << 4) | 7;
                cards = (cards << 4) | 6;
                if ((flags & 2097152) == 0) cards = (cards << 4) | 5;
            }
            if (view == 5) preferred = 3;
            if (view == 11) {
                cards = (cards << 4) | 0;
                if ((flags & 1024) != 0) cards = (cards << 4) | 1;
                if ((flags & 2048) != 0) cards = (cards << 4) | 2;
            }
            if (view == 8) {
                cards = (cards << 4) | 10;
            }
            if (view == 10) {
                if ((flags & 1) != 0) cards = (cards << 4) | 1;
            }
            if (view == 6 && !armed) cards = (flags & 1) != 0 ? 241 : 15;
            if (view != s[0] || cards != s[8]) {
                int first = cards & 15;
                if (first == 15) first = -1;
                s[3] = -1;
                s[12] = cards == 15 || view == 6 && aim ? -1 : preferred >= 0 ? preferred : first;
                if (s[6] > 0 && (view != 3 || s[0] != 3)) s[6] = 1;
                s[29]++;
            }
            int focus = (s[14] & 134217728) == 0 && own && view != 10 && (view != 6 || armed) ? s[12] : -1;
            s[0] = view;
            s[1] = flags;
            s[2] = focus;
            s[6] = focus >= 0 || own && view == 3 && (s[14] & 12582912) == 0 ? (s[6] > 0 ? s[6] : 1) : 0;
            int seen = 0;
            int rest = cards;
            for (int n = 0; n < 8; n++) {
                int id = rest & 15;
                if (id == 15) break;
                seen = seen | (1 << id);
                rest = rest >> 4;
            }
            if (view == 2) seen = seen | (((flags >> 12) & 7) << 5);
            s[26] = seen;
            s[8] = cards;
            s[9] = phase;
            s[28] = own && cursor && view != 3 ? 1 : 0;
        }
        public static void _Enter(int[] s, int delay) {
            s[10] = 0;
            s[13] = 0;
            s[15] = 0;
            s[23] = -1;
            s[24] = delay;
            s[25] = 0;
            s[31] = 0;
        }
        public static bool _CanTick(int[] s) {
            return s[13] == 0 && s[10] == 0;
        }
        public static int _Input(int[] s, bool jump, bool a, bool b) {
            return s[9] == 1 && s[10] == 0 ? (jump ? 4 : a || b ? 16 : 0) : 0;
        }
        public static bool _Window(int[] s) {
            return s[10] != 0;
        }
        public static bool _List(int[] s) {
            return s[0] == 8;
        }
        public static int _ViewName(int[] s) {
            return s[0] == 7 ? s[9] == 2 ? 4 : 2 : s[0];
        }
        public static void _PhotoView(int[] s, int view) {
            s[10] = view == 1 ? 8 : view == 2 ? 9 : 0;
        }
        public static bool _PhotoClosed(int[] s, int delay) {
            s[10] = 0;
            if (s[9] != 3) return false;
            s[24] = delay > 400 ? delay : 400;
            s[25] = 0;
            s[11] = 0;
            return true;
        }
        public static int _Key(int[] s, int key) {
            return s[10] == 0 ? key : 0;
        }
        public static int _Mask(int[] s, int keys, bool canExit) {
            if (s[13] != 0 || s[10] != 0) return 0;
            OgeMenu._Learn(s, OgeMenu._Did(keys));
            return s[9] == 3 && (!canExit || s[32] != 0) ? 0 : keys;
        }
        public static bool _NameOk(int push) {
            return (push & 48) != 0;
        }
        public static bool _NameNo(int push) {
            return (push & 192) != 0;
        }
        public static int _CardHit(float[] cards, int n, float x, float y) {
            for (int i = 0; i < n; i++) {
                int r = i * 6;
                if ((double)(cards[r + 1]) == -2) return ((int)(cards[r]));
                float w = ((float)((double)(cards[r + 4]) / 2));
                float h = ((float)((double)(cards[r + 5]) / 2));
                if (x >= (double)(cards[r + 2]) - w && x <= (double)(cards[r + 2]) + w && y >= (double)(cards[r + 3]) - h && y <= (double)(cards[r + 3]) + h) return ((int)(cards[r]));
            }
            return -2;
        }
        public static int _Point(int select) {
            return select == 1 ? 0 : select == 2 ? 7 : select == 0 ? -1 : -2;
        }
        public static bool _Guide(int[] s) {
            return s[0] == 7;
        }
        public static bool _Show(int[] s) {
            return s[8] != 15;
        }
        public static bool _Title(int[] s) {
            return s[9] == 0;
        }
        public static bool _CanEnlarge(int[] s, bool guide) {
            return !guide && OgeMenu._Title(s);
        }
        public static bool _FullInPlay(int[] s, bool grows, bool full) {
            return full || (grows && !OgeMenu._Title(s));
        }
        public static int _Takes(int[] s, int uses, bool pointing) {
            if (s[0] == 3) return (uses & (pointing ? 112 : 127)) | 128;
            if (s[8] == 15) return 0;
            return s[0] == 2 && (s[14] & 1) != 0 ? 111 : 15;
        }
        public static int _TakesAs(int takes) {
            if ((takes & 128) == 0) return takes & 96;
            return 1 | ((takes & 15) != 0 ? 2 : 4);
        }
        public static bool _CardResult(int[] s) {
            return s[9] == 3 && s[11] != 0;
        }
        public static int _NextFocus(int[] s, int dir) {
            if (s[30] == -2 || s[9] == 3 && s[11] == 0) return -1;
            int current = s[12];
            int first = -1;
            int prev = -1;
            bool forward = dir == 2 || dir == 4;
            for (int i = 0; i < 10; i++) {
                int id = OgeMenu._At(s, i);
                if (id < 0) break;
                if (first < 0) first = id;
                if (dir == 0) return first;
                if (forward && prev == current && prev >= 0) return id;
                if (!forward && id == current && prev >= 0) return prev;
                prev = id;
            }
            if (first < 0) return -1;
            return !forward && current == first ? prev : first;
        }
        public static void _Hand(int[] s, bool key, bool tap) {
            if (s[8] == 15) return;
            if (key) s[14] = s[14] & -134217729; else if (tap && (s[14] & 268435456) == 0) s[14] = s[14] | 134217728;
        }
        public static bool _Focus(int[] s, int id) {
            s[14] = (s[14] | 268435456) & -134217729;
            return OgeMenu._Choose(s, id);
        }
        public static bool _PointMove(int[] s, int id, int row) {
            bool moved = OgeMenu._List(s) ? id >= 0 && id != row : OgeMenu._Focus(s, id);
            if (moved) OgeMenu._SoundMove(s);
            return moved;
        }
        public static bool _FocusOwn(int[] s, bool own, int id) {
            return own && OgeMenu._Has(s, id) && OgeMenu._Focus(s, id);
        }
        public static bool _Choose(int[] s, int id) {
            if (id < 0 || id >= 15 || id == 7 && OgeMenu._IsOwn(s, 7) || (s[26] & (1 << id)) == 0 || s[12] == id) return false;
            s[12] = id;
            if (s[6] > 0) s[6] = 1;
            return true;
        }
        public static int _Target(int[] s, int point, int dir, bool confirm, bool back, bool interrupt, bool canLeave) {
            int v = s[0];
            if (v == 10 && point == 1 && (s[26] & 2) != 0) return 1;
            if (v == 10) return confirm || back || interrupt || point >= 0 || dir != 0 ? -4 : -1;
            if (point >= 0) return point;
            if (point == -2) return -1;
            if (v == 9) return interrupt ? -4 : -1;
            if (v == 8) return back || interrupt ? -4 : -1;
            if (s[10] != 0 && (back || interrupt)) return -4;
            int leaveId = -1;
            int backId = -1;
            if (v == 4) backId = 8;
            if (v == 2) leaveId = 1;
            if (v == 4) leaveId = 1;
            if (v == 31) leaveId = 1;
            if (v == 6) leaveId = 1;
            if (v == 7) leaveId = 1;
            if (v == 5) leaveId = 1;
            if (v == 10) leaveId = 1;
            if (interrupt) return canLeave && (s[9] == 0 || s[9] == 3) ? leaveId : -3;
            if (s[2] < 0) return -1;
            if (back && backId >= 0) return backId;
            if (confirm) return s[2];
            return -1;
        }
        public static int _Cue(int[] s) {
            int c = s[33];
            s[33] = 0;
            return c;
        }
        public static bool _CueMoved(int cue) {
            return cue == 1;
        }
        public static bool _CueDecided(int cue) {
            return cue == 2;
        }
        public static bool _CardOpen(int[] s) {
            return s[0] == 9;
        }
        public static int _CueSound(int cue, bool own, bool se) {
            return !own || !se ? -1 : cue == 1 ? 50 : cue == 2 ? 51 : -1;
        }
        public static void _SoundMove(int[] s) {
            if (s[33] < 1) s[33] = 1;
        }
        public static void _NameClosed(int[] s) {
            s[33] = 2;
        }
        public static void _Move(int[] s, int dir, int action) {
            if (dir != 0 && OgeMenu._Choose(s, OgeMenu._NextFocus(s, dir)) && action != 11) OgeMenu._SoundMove(s);
        }
        public static int _ListAction(int[] s, int cur, int dir, bool confirm, int point, int count) {
            int next = cur;
            if (dir != 0) {
                bool back = dir == 1 || dir == 3;
                if (next == 10) next = back ? (count > 0 ? count - 1 : 10) : (count > 0 ? 0 : 10); else if (next < 0 || next >= count) next = count > 0 ? 0 : 10; else if (back) next = next > 0 ? next - 1 : 10; else next = next + 1 < count ? next + 1 : 10;
                if (next != cur && s[33] < 1) s[33] = 1;
            }
            if (point >= 0) next = point;
            s[30] = next;
            if (!confirm) return 0;
            if (next == 10) return 17;
            if (next >= 0 && next < count) return 8;
            return 0;
        }
        public static int _ListPress(int[] s, int cur, int dir, bool confirm, int point, int count) {
            int act = OgeMenu._ListAction(s, cur, dir, confirm, point, count);
            int row = s[30];
            int op = act != 0 ? OgeMenu._Apply(s, row, act, true, 0, 0, 0) : 0;
            return op | (row + 1) << 8;
        }
        public static int _Apply(int[] s, int card, int action, bool valid, int help, int delay, int grace) {
            s[3] = -1;
            int v = s[0];
            int op = 0;
            s[30] = -1;
            if (card >= 0 && !valid && !OgeMenu._IsOwn(s, card)) return 16;
            if (card == -4 || action == 17) {
                if (v == 10 && s[15] <= grace) return 16;
                s[10] = 0;
                s[15] = 0;
                op = v == 9 ? 9 : v == 8 ? 19 : 12;
            } else if (action == 18) {
                s[30] = card;
                op = 10;
            } else if (action == 10 || action == 11) {
                s[14] = (s[14] & -2) | (action == 11 ? 1 : 0);
                if (card != -1) s[12] = s[8] & 15;
                return 10;
            } else if (action == 22) {
                s[30] = -2;
                OgeMenu._SoundMove(s);
                return 10;
            } else if (action == 15 && valid) op = 6; else if (action == 23) {
                s[10] = 0;
                s[30] = card;
                op = 10;
            } else if (action >= 32) {
                s[10] = action - 32;
                op = 12;
            } else if (action == 2 || action == 4) {
                s[27] = help;
                op = action == 2 ? 1 : 2;
            } else if (action == 5) {
                s[13] = 1;
                op = 3;
            } else if (action == 6) {
                s[13] = 0;
                op = 4;
            } else if (action == 7) op = 5; else if (action == 3) {
                s[10] = 7;
                op = 12;
            } else if (action == 12) {
                s[10] = 5;
                op = 12;
            } else if (action == 13 || action == 14) {
                s[14] = s[14] ^ (action == 13 ? 2 : 4);
                op = 11;
            } else if (action == 16) {
                s[10] = 10;
                s[15] = 1;
                op = 12;
            } else if (action == 8 || action == 9) {
                op = action == 8 ? 7 : 8;
                s[10] = action == 8 ? 9 : 8;
                if (action == 8) s[30] = v == 8 ? card : 0;
            } else if (action == 19) op = 13; else if (action == 20) op = 14; else if (action == 21) {
                s[10] = 0;
                op = 15;
            }
            if (op >= 1 && op <= 6) {
                s[14] = s[14] & -2;
                s[10] = 0;
                s[15] = 0;
                if (op == 5) {
                    s[13] = 0;
                    s[24] = delay;
                    s[25] = 0;
                    s[11] = 0;
                }
            }
            if (op > 0) s[33] = 2;
            return op;
        }
        public static int _Ask(int[] s, int point, int dir, bool confirm, bool b, bool interrupt, bool canLeave) {
            if (OgeMenu._Deaf(s)) return -9;
            if (s[9] == 0 && s[24] > 0 && (confirm || point >= 0)) return -9;
            return OgeMenu._Target(s, point, dir, confirm, b, interrupt, canLeave);
        }
        public static bool _Listed(int[] s, int card) {
            return OgeMenu._List(s) && card != -4;
        }
        public static int _CardPress(int[] s, int id, bool own, int count) {
            int got = OgeMenu._List(s) ? OgeMenu._AnswerList(s, -1, 0, true, id, count) : OgeMenu._Apply(s, id, OgeMenu._Action(s, id), OgePlay._MenuHas(s[8], id), 0, 0, 0);
            return (got & 255) == 7 && !own ? got + 11 : got;
        }
        public static int _AnswerList(int[] s, int row, int dir, bool confirm, int card, int count) {
            return OgeMenu._ListPress(s, row, dir, confirm || card >= 0, card, count);
        }
        public static int _Answer(int[] s, int card, int dir, int action, int help) {
            int op = OgeMenu._Apply(s, card, action, OgePlay._MenuHas(s[8], card), help, OgePlay._Delay(), OgePlay._CreditsGrace());
            OgeMenu._Move(s, dir, action);
            return op;
        }
        public static int _View(int[] s) {
            return s[0];
        }
        public static int _Stage(int[] s) {
            return s[9];
        }
        public static int _Cards(int[] s) {
            return s[26];
        }
        public static int _Stamp(int[] s) {
            return s[29];
        }
        public static int _Level(int[] s) {
            return s[27];
        }
        public static int _Picked(int[] s) {
            return s[30];
        }
        public static bool _Bgm(int[] s) {
            return (s[14] & 2) != 0;
        }
        public static bool _Se(int[] s) {
            return (s[14] & 4) != 0;
        }
        public static bool _Rested(int[] s) {
            return OgePlay._Ready(s[24], s[25]);
        }
        public static bool _Has(int[] s, int id) {
            return OgePlay._MenuHas(s[8], id) || OgeMenu._IsOwn(s, id);
        }
        public static void _Ray(int[] s, int ray) {
            if (ray >= 0) {
                s[2] = ray;
                s[6] = 1;
            } else if (ray == -1) s[6] = 0;
        }
        public static int _OwnerMenu(int[] s) {
            return s[9] == 1 ? 0 : 1;
        }
        public static bool _Paused(int[] s) {
            return s[13] != 0;
        }
        public static bool _CreditsOn(int[] s) {
            return s[15] > 0;
        }
        public static void _CreditTick(int[] s, int length) {
            if (s[15] == 0) return;
            s[15]++;
            if (s[15] > length) {
                s[15] = 0;
                s[10] = 0;
            }
        }
        public static float _Music(int stage, bool on, float level) {
            return ((float)(!on ? 0 : (stage == 1 || stage == 2 ? 0.4d : 0.25d) * level));
        }
        public static float _SongCut(float duck) {
            return duck < 0 ? 0 : duck > 1 ? 1 : duck;
        }
        public static double _SongGain(bool cut, float duck, double gain) {
            return cut ? 1 - (double)(OgeMenu._SongCut(duck)) : gain;
        }
        public static bool _SongRuns(int[] s) {
            return s[13] == 0;
        }
        public static int _OnScreen(int[] s, float photo, float menu, float loading, float self, float other, float kind, float credits) {
            bool title = OgeMenu._Title(s);
            int open = (photo != 0 ? 1 : 0) | (menu == 7 || loading > 0.5d || !title ? 2 : 0) | (kind > 2.5d || kind < 0.5d && (double)(self) + other >= 0.5d ? 4 : 0) | (credits > 0.5d ? 8 : 0);
            return open | (title ? 0 : 16);
        }
        public static bool _DustShows(double until, double now, bool wanted) {
            return until > now && wanted;
        }
        public static bool _AwayBreaks(int[] s, bool away, int mode) {
            return away && OgePlay._Running(mode) && !OgeMenu._Title(s) && !OgeMenu._Paused(s);
        }
        public static bool _KeepsOnLeave(int[] s) {
            return !OgeMenu._Title(s);
        }
        public static float _SongWant(float place, float volume, float duck) {
            float to = ((float)((double)(place) * volume * (1 - (double)(OgeMenu._SongCut(duck)))));
            return to > 1 ? 1 : to;
        }
        public static float _SongStep(float now, float want, float dt, bool fall) {
            float step = ((float)((fall ? dt + 0.3d : dt) / 1.2d));
            if (now < want) return ((float)((double)(now) + step < want ? (double)(now) + step : want));
            return ((float)((double)(now) - step > want ? (double)(now) - step : want));
        }
        public static int _SongNext(int now, int want, bool ready, float level) {
            if (want == now || !ready) return now;
            return !OgeMenu._SongOff(level) ? now : want;
        }
        public static bool _SongOff(float level) {
            return level < 0.005d;
        }
        public static bool _SongTop(int stage, float level, bool turn, int cue, int last) {
            if (cue >= 0) return cue != last;
            return turn && stage != 0 && OgeMenu._SongOff(level);
        }
        public static bool _SoundFirst() {
            return true;
        }
        public static bool _Sound(bool bgm, bool se) {
            return bgm || se;
        }
        public static bool _SoundFlip(bool bgm, bool se) {
            return !OgeMenu._Sound(bgm, se);
        }
        public static int _Action(int[] s, int id) {
            if (id == -3) return s[9] == 2 ? 6 : s[9] == 1 ? 5 : 0;
            if (id < 0 || id >= 15 || (s[26] & (1 << id)) == 0) return 0;
            if (id >= 5 && id <= 7 && s[0] == 2) return 18;
            if (s[0] == 1) {
                if (id == 10) return 21;
                if (id == 11) return 9;
            }
            if (s[0] == 2) {
                if (id == 0) return 2;
                if (id == 2) return 3;
                if (id == 3) return 12;
                if (id == 4) return 16;
                if (id == 11) return 9;
                if (id == 1) return 15;
            }
            if (s[0] == 4) {
                if (id == 0) return 6;
                if (id == 8) return 7;
                if (id == 3) return 12;
                if (id == 2) return 3;
                if (id == 1) return 15;
            }
            if (s[0] == 31) {
                if (id == 0) return 12;
                if (id == 2) return 23;
                if (id == 1) return 15;
            }
            if (s[0] == 6) {
                if (id == 7) return 4;
                if (id == 11) return 8;
                if (id == 0) return 7;
                if (id == 8) return 7;
                if (id == 1) return 15;
            }
            if (s[0] == 7) {
                if (id == 2) return 17;
                if (id == 1) return 15;
            }
            if (s[0] == 9) {
                if (id == 10) return 17;
            }
            if (s[0] == 5) {
                if (id == 5) return 13;
                if (id == 6) return 14;
                if (id == 7) return 18;
                if (id == 8) return 18;
                if (id == 3) return 17;
                if (id == 9) return 63;
                if (id == 1) return 15;
            }
            if (s[0] == 11) {
                if (id == 2) return 3;
                if (id == 1) return 20;
                if (id == 0) return 19;
            }
            if (s[0] == 8) {
                if (id == 10) return 17;
            }
            if (s[0] == 10) {
                if (id == 1) return 15;
            }
            return 0;
        }
        public static float _Shift(int[] s, int id) {
            double dy = 0;
            if (s[0] == 5 && id == 6 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 7 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 3 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 3 && (s[1] & 1) != 0) dy += -62;
            return ((float)(dy));
        }
        public static int _CardRectsSize() {
            return 72;
        }
        public static int _CardRects(int[] s, int count, float[] to) {
            int n = 0;
            if (s[0] == 8) {
                for (int i = 0; i < count && i < 10; i++) {
                    OgeMenu._CardRow(to, n, i, -1, 480, ((float)(184.5d + i * 29)), 616, 27);
                    n++;
                }
            }
            if (s[0] == 1) {
                if ((s[26] & 1024) != 0) {
                    OgeMenu._CardRow(to, n, 10, OgeMenu._Order(s, 10), 480, 334, 260, 68);
                    n++;
                }
                if ((s[26] & 2048) != 0) {
                    OgeMenu._CardRow(to, n, 11, OgeMenu._Order(s, 11), 75, ((float)(510.67d)), 126, 45);
                    n++;
                }
            }
            if (s[0] == 2) {
                if ((s[26] & 1) != 0) {
                    OgeMenu._CardRow(to, n, 0, OgeMenu._Order(s, 0), 480, 334, 260, 56);
                    n++;
                }
                if ((s[26] & 4) != 0) {
                    OgeMenu._CardRow(to, n, 2, OgeMenu._Order(s, 2), 65, ((float)(510.67d)), 106, 45);
                    n++;
                }
                if ((s[26] & 8) != 0) {
                    OgeMenu._CardRow(to, n, 3, OgeMenu._Order(s, 3), 176, ((float)(510.67d)), 100, 45);
                    n++;
                }
                if ((s[26] & 16) != 0) {
                    OgeMenu._CardRow(to, n, 4, OgeMenu._Order(s, 4), 307, ((float)(510.67d)), 146, 45);
                    n++;
                }
                if ((s[26] & 2048) != 0) {
                    OgeMenu._CardRow(to, n, 11, OgeMenu._Order(s, 11), 451, ((float)(510.67d)), 126, 45);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 814, ((float)(510.67d)), 268, 45);
                    n++;
                }
                if ((s[26] & 32) != 0) {
                    OgeMenu._CardRow(to, n, 5, OgeMenu._Order(s, 5), 112, 64, 208, 40);
                    n++;
                }
                if ((s[26] & 64) != 0) {
                    OgeMenu._CardRow(to, n, 6, OgeMenu._Order(s, 6), 848, 64, 208, 40);
                    n++;
                }
                if ((s[26] & 128) != 0) {
                    OgeMenu._CardRow(to, n, 7, OgeMenu._Order(s, 7), 480, 385, 300, 40);
                    n++;
                }
            }
            if (s[0] == 4) {
                if ((s[26] & 1) != 0) {
                    OgeMenu._CardRow(to, n, 0, OgeMenu._Order(s, 0), 480, 216, 256, 48);
                    n++;
                }
                if ((s[26] & 256) != 0) {
                    OgeMenu._CardRow(to, n, 8, OgeMenu._Order(s, 8), 480, 278, 256, 48);
                    n++;
                }
                if ((s[26] & 8) != 0) {
                    OgeMenu._CardRow(to, n, 3, OgeMenu._Order(s, 3), 480, 340, 256, 48);
                    n++;
                }
                if ((s[26] & 4) != 0) {
                    OgeMenu._CardRow(to, n, 2, OgeMenu._Order(s, 2), 480, 402, 256, 48);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 836, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 31) {
                if ((s[26] & 1) != 0) {
                    OgeMenu._CardRow(to, n, 0, OgeMenu._Order(s, 0), 370, 350, 190, 56);
                    n++;
                }
                if ((s[26] & 4) != 0) {
                    OgeMenu._CardRow(to, n, 2, OgeMenu._Order(s, 2), 590, 350, 190, 56);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 836, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 6) {
                if ((s[26] & 128) != 0) {
                    OgeMenu._CardRow(to, n, 7, OgeMenu._Order(s, 7), 75, ((float)(510.67d)), 126, 45);
                    n++;
                }
                if ((s[26] & 2048) != 0) {
                    OgeMenu._CardRow(to, n, 11, OgeMenu._Order(s, 11), 209, ((float)(510.67d)), 126, 45);
                    n++;
                }
                if ((s[26] & 1) != 0) {
                    OgeMenu._CardRow(to, n, 0, OgeMenu._Order(s, 0), 353, ((float)(510.67d)), 146, 45);
                    n++;
                }
                if ((s[26] & 256) != 0) {
                    OgeMenu._CardRow(to, n, 8, OgeMenu._Order(s, 8), 219, ((float)(510.67d)), 146, 45);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 814, ((float)(510.67d)), 268, 45);
                    n++;
                }
            }
            if (s[0] == 7) {
                if ((s[26] & 4) != 0) {
                    OgeMenu._CardRow(to, n, 2, OgeMenu._Order(s, 2), 124, ((float)(510.67d)), 156, 45);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 836, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 9) {
                if ((s[26] & 1024) != 0) {
                    OgeMenu._CardRow(to, n, 10, OgeMenu._Order(s, 10), 904, ((float)(510.67d)), 88, 45);
                    n++;
                }
            }
            if (s[0] == 5) {
                if ((s[26] & 32) != 0) {
                    OgeMenu._CardRow(to, n, 5, OgeMenu._Order(s, 5), 480, 216, 256, 48);
                    n++;
                }
                if ((s[26] & 64) != 0) {
                    OgeMenu._CardRow(to, n, 6, OgeMenu._Order(s, 6), 480, ((float)(278 + (double)(OgeMenu._Shift(s, 6)))), 256, 48);
                    n++;
                }
                if ((s[26] & 128) != 0) {
                    OgeMenu._CardRow(to, n, 7, OgeMenu._Order(s, 7), 480, ((float)(340 + (double)(OgeMenu._Shift(s, 7)))), 256, 48);
                    n++;
                }
                if ((s[26] & 256) != 0) {
                    OgeMenu._CardRow(to, n, 8, OgeMenu._Order(s, 8), 172, 216, 208, 48);
                    n++;
                }
                if ((s[26] & 8) != 0) {
                    OgeMenu._CardRow(to, n, 3, OgeMenu._Order(s, 3), 480, ((float)(402 + (double)(OgeMenu._Shift(s, 3)))), 256, 48);
                    n++;
                }
                if ((s[26] & 512) != 0) {
                    OgeMenu._CardRow(to, n, 9, OgeMenu._Order(s, 9), 172, 402, 208, 48);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 836, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 11) {
                if ((s[26] & 4) != 0) {
                    OgeMenu._CardRow(to, n, 2, OgeMenu._Order(s, 2), 708, ((float)(510.67d)), 88, 45);
                    n++;
                }
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 806, ((float)(510.67d)), 92, 45);
                    n++;
                }
                if ((s[26] & 1) != 0) {
                    OgeMenu._CardRow(to, n, 0, OgeMenu._Order(s, 0), 904, ((float)(510.67d)), 88, 45);
                    n++;
                }
            }
            if (s[0] == 8) {
                if ((s[26] & 1024) != 0) {
                    OgeMenu._CardRow(to, n, 10, OgeMenu._Order(s, 10), 124, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 10) {
                if ((s[26] & 2) != 0) {
                    OgeMenu._CardRow(to, n, 1, OgeMenu._Order(s, 1), 836, ((float)(510.67d)), 156, 45);
                    n++;
                }
            }
            if (s[0] == 10) {
                OgeMenu._CardRow(to, n, 0, -2, 0, 0, 0, 0);
                n++;
            }
            return n;
        }
        public static void _CardRow(float[] to, int n, int id, int order, float cx, float cy, float w, float h) {
            int at = n * 6;
            to[at] = id;
            to[at + 1] = order;
            to[at + 2] = cx;
            to[at + 3] = cy;
            to[at + 4] = w;
            to[at + 5] = h;
        }
        public static int _Order(int[] s, int id) {
            if (id == 1 && (s[1] & 1) != 0) return 6;
            for (int k = 0; k < 6; k++) if (OgeMenu._At(s, k) == id) return k;
            return -1;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
