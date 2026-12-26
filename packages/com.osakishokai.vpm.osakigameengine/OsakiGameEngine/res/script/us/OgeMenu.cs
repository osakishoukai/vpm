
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
        public static void _Wide(int[] s, int mask) {
            s[14] = (s[14] & ~98304) | (mask << 15);
            if (s[0] == 2) s[26] = (s[26] & ~768) | (mask << 8);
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
            return ((float)(left < 400 ? left / 400.0f : left > 2000 ? (2400 - left) / 400.0f : 1.0f));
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
            return (keys & 3) | ((keys & 32) != 0 ? 4 : 0) | ((keys & 128) != 0 ? 8 : 0) | ((keys & 4) != 0 ? 16 : 0) | ((keys & 16) == 0 ? 0 : ab != 0 ? ab : 96) | ((keys & 16776960) != 0 ? 128 : 0);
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
        public static void _Scene(int[] s, int stage, float elapsed, float protect, bool ready, bool owner, bool seat, bool join, int dev, int jump, bool logs, bool credits, bool book, bool cursor, int watch) {
            if ((s[14] & 131072) != 0) logs = false;
            int phase = stage == 0 ? 0 : stage == 3 ? 3 : s[13] != 0 ? 2 : 1;
            if (phase != s[23]) {
                s[10] = 0;
                s[11] = 0;
                s[23] = phase;
                s[32] = phase == 3 && owner ? OgeMenu._HushStart() : 0;
                if (phase != 2) s[13] = 0;
            }
            if (phase == 3 && s[11] == 0 && elapsed < protect) s[24] = 1000;
            if (phase == 3 ? s[32] == 0 && elapsed >= protect && (s[24] == 0 || elapsed >= ((float)(protect + 7))) : ready || phase == 0) s[11] = 1;
            bool armed = phase == 2 || s[11] != 0;
            int view = !owner ? (book ? 7 : join ? 1 : 0) : s[10] != 0 ? s[10] : phase == 0 ? (armed ? 2 : 0) : phase == 1 ? 3 : phase == 2 ? 4 : 6;
            if (!owner && watch < 0) {
                view = watch == -2 ? 9 : watch == -3 ? 8 : 0;
                watch = 0;
            }
            if (!owner && view == 0 && watch != 0) view = 11;
            int flags = (s[14] & -8388610) | (armed ? 8 : 0) | (seat ? 0 : 16) | (logs ? 32 : 0) | (credits ? 64 : 0) | watch;
            if (owner && seat) flags = flags | 1;
            if (phase == 0) flags = flags | 512; else flags = flags & ~50331648;
            int cards = 15;
            int preferred = -1;
            if (view == 1) {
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
            if (view != s[0] || cards != s[8] || dev != s[4]) {
                int first = cards & 15;
                if (first == 15) first = -1;
                s[3] = -1;
                s[12] = cards == 15 || view == 6 && dev == 1 && jump != 2 ? -1 : preferred >= 0 ? preferred : first;
                if (s[6] > 0 && (view != 3 || s[0] != 3)) s[6] = 1;
                s[29]++;
            }
            int focus = dev != 2 && owner && view != 10 && (view != 6 || armed) ? s[12] : -1;
            s[0] = view;
            s[1] = flags & 16777215;
            s[2] = focus;
            s[4] = dev;
            s[5] = jump;
            s[6] = focus >= 0 || owner && view == 3 && (s[14] & 12582912) == 0 ? (s[6] > 0 ? s[6] : 1) : 0;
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
            s[28] = owner && cursor && dev == 0 && view != 3 ? 1 : 0;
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
        public static bool _PhotoClosed(int[] s, int delay) {
            s[10] = 0;
            if (s[9] != 3) return false;
            s[24] = delay > 400 ? delay : 400;
            s[25] = 0;
            s[11] = 0;
            return true;
        }
        public static bool _Armed(int[] s, float elapsed, float protect) {
            return s[11] != 0 && elapsed >= protect;
        }
        public static int _Key(int[] s, int key) {
            return s[10] == 0 ? key : 0;
        }
        public static int _Mask(int[] s, int keys, bool canExit) {
            if (s[13] != 0 || s[10] != 0) return 0;
            OgeMenu._Learn(s, OgeMenu._Did(keys));
            return s[9] == 3 && (!canExit || s[32] != 0) ? 0 : keys;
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
        public static bool _Touch(int[] s) {
            return s[4] == 2 && s[0] == 3;
        }
        public static bool _Swipes(int[] s) {
            return s[4] == 2 && s[0] == 2;
        }
        public static bool _Code(int[] s) {
            return OgeMenu._Swipes(s) && (s[14] & 1) != 0;
        }
        public static bool _Title(int[] s) {
            return s[9] == 0;
        }
        public static int _Takes(int[] s, int uses, bool pointing) {
            if (s[0] == 3) return (uses & (pointing ? 112 : 127)) | 128;
            if (s[8] == 15) return 0;
            return s[0] == 2 && (s[14] & 1) != 0 ? 111 : 15;
        }
        public static bool _CardResult(int[] s) {
            return s[9] == 3 && s[11] != 0;
        }
        public static int _Watch(bool visitor, bool cheer, bool sound, bool unsent) {
            return 67108864 | (visitor ? 2048 : 0) | (visitor && cheer ? 1024 : 0) | (sound ? 128 : 0) | (unsent ? 256 : 0);
        }
        public static int _Channel(int device, int point) {
            if (device != 2) return -1;
            return point == 0 ? 0 : point == 8 ? 1 : point >= 16 ? point - 16 : -1;
        }
        public static int _Slot(int[] s, int slot) {
            int leave = (s[1] & 1) != 0 ? 1 : -1;
            if (slot == 6) return (s[26] & 2) != 0 ? leave : -1;
            int id = OgeMenu._At(s, slot);
            return id == leave ? -1 : id;
        }
        public static bool _Inside(float x, float y, float cx, float cy, float w, float h) {
            return w > 0 && h > 0 && x >= cx - w * 0.5f && x <= cx + w * 0.5f && y >= cy - h * 0.5f && y <= cy + h * 0.5f;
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
        public static bool _Focus(int[] s, int id) {
            if (id < 0 || id >= 15 || id == 7 && OgeMenu._IsOwn(s, 7) || (s[26] & (1 << id)) == 0 || s[12] == id) return false;
            s[12] = id;
            if (s[6] > 0) s[6] = 1;
            return true;
        }
        public static int _Target(int[] s, int point, int dir, bool confirm, bool back, bool interrupt, bool seat) {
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
            if (interrupt) return seat && (s[9] == 0 || s[9] == 3) ? leaveId : -3;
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
        public static int _WatchOp(int[] s) {
            return s[0] == 7 ? 17 : 3;
        }
        public static int _CueSound(int cue) {
            return cue == 1 ? 50 : cue == 2 ? 51 : -1;
        }
        public static void _SoundMove(int[] s) {
            if (s[33] < 1) s[33] = 1;
        }
        public static void _Move(int[] s, int dir, int action) {
            if (dir != 0 && OgeMenu._Focus(s, OgeMenu._NextFocus(s, dir)) && action != 11) OgeMenu._SoundMove(s);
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
            bool decided = false;
            s[30] = -1;
            if (card >= 0 && !valid && !OgeMenu._IsOwn(s, card)) return 16;
            if (card == -4 || action == 17) {
                if (v == 10 && s[15] <= grace) return 16;
                s[10] = 0;
                s[15] = 0;
                op = v == 8 || v == 9 ? 9 : 12;
            } else if (action == 18) {
                s[30] = card;
                op = 10;
                decided = true;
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
                decided = true;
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
            if (op > 0 && op != 10 && op != 16) decided = true;
            if (decided) s[33] = 2;
            return op;
        }
        public static int _Ask(int[] s, int point, int dir, bool confirm, bool b, bool interrupt, bool seat) {
            if (OgeMenu._Deaf(s)) return -9;
            if (s[9] == 0 && s[24] > 0 && (confirm || point >= 0)) return -9;
            return OgeMenu._Target(s, point, dir, confirm, b, interrupt, seat);
        }
        public static int _Door(int[] s, int point) {
            int channel = OgeMenu._Channel(s[4], point);
            return channel >= 0 ? OgeMenu._Slot(s, channel) : point;
        }
        public static bool _Listed(int[] s, int card) {
            return OgeMenu._List(s) && card != -4;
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
        public static int _Device(int[] s) {
            return s[4];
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
        public static void _CreditTick(int[] s, int length) {
            if (s[15] == 0) return;
            s[15]++;
            if (s[15] > length) {
                s[15] = 0;
                s[10] = 0;
            }
        }
        public static float _Music(int stage, bool on, float level) {
            return ((float)(!on ? 0 : (stage == 1 || stage == 2 ? 0.4f : 0.25f) * level));
        }
        public static float _SongCut(float duck) {
            return duck < 0 ? 0 : duck > 1 ? 1 : duck;
        }
        public static float _SongWant(float place, float volume, float duck) {
            float to = ((float)(place * volume * (1 - OgeMenu._SongCut(duck))));
            return to > 1 ? 1 : to;
        }
        public static float _SongStep(float now, float want, float dt, bool fall) {
            float step = ((float)((fall ? dt + 0.3f : dt) / 1.2f));
            if (now < want) return ((float)(now + step < want ? now + step : want));
            return ((float)(now - step > want ? now - step : want));
        }
        public static int _SongNext(int now, int want, bool ready, bool solo, float level) {
            if (want == now || !ready) return now;
            return solo && !OgeMenu._SongOff(level) ? now : want;
        }
        public static bool _SongOff(float level) {
            return level < 0.005f;
        }
        public static bool _SongTop(int stage, float level, bool turn, int cue, int last) {
            if (cue >= 0) return cue != last;
            return turn && stage != 0 && OgeMenu._SongOff(level);
        }
        public static bool _Sound(bool bgm, bool se) {
            return bgm || se;
        }
        public static bool _Restart(bool visitor, bool halted, bool bgm, bool playing) {
            return visitor && !halted && bgm && !playing;
        }
        public static int _Surface(int[] s, int channel) {
            if (s[0] == 1 && channel == 4 && (s[26] & 1024) != 0) return 10;
            if (s[0] == 7 && channel == 2 && (s[26] & 4) != 0) return 2;
            if (s[0] == 11 && channel == 2 && (s[26] & 4) != 0) return 2;
            if (s[0] == 11 && channel == 1 && (s[26] & 2) != 0) return 1;
            if (s[0] == 11 && channel == 0 && (s[26] & 1) != 0) return 0;
            return -1;
        }
        public static int _Action(int[] s, int id) {
            if (id == -3) return s[9] == 2 ? 6 : s[9] == 1 ? 5 : 0;
            if (id < 0 || id >= 15 || (s[26] & (1 << id)) == 0) return 0;
            if (id >= 5 && id <= 7 && s[0] == 2) return 18;
            if (s[0] == 1) {
                if (id == 10) return 21;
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
            float dy = 0;
            if (s[0] == 5 && id == 6 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 7 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 3 && (s[1] & 2097152) != 0) dy += -62;
            if (s[0] == 5 && id == 3 && (s[1] & 1) != 0) dy += -62;
            return dy;
        }
        public static int _Hit(int[] s, float x, float y, int count) {
            if (s[0] == 8) {
                for (int i = 0; i < count; i++) {
                    if (x >= 172 && x <= 788 && y >= 184.5f + i * 29 - 13.5f && y <= 184.5f + i * 29 + 13.5f) return i;
                }
            }
            if (s[0] == 1) {
                if ((s[26] & 1024) != 0 && (x >= 350 && x <= 610 && y >= 334 - 34 && y <= 334 + 34)) return 10;
            }
            if (s[0] == 2) {
                if ((s[26] & 1) != 0 && (x >= 350 && x <= 610 && y >= 334 - 28 && y <= 334 + 28)) return 0;
                if ((s[26] & 4) != 0 && (x >= 12 && x <= 118 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 2;
                if ((s[26] & 8) != 0 && (x >= 126 && x <= 226 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 3;
                if ((s[26] & 16) != 0 && (x >= 234 && x <= 380 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 4;
                if ((s[26] & 2048) != 0 && (x >= 388 && x <= 514 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 11;
                if ((s[26] & 2) != 0 && ((s[4] == 0 && x >= 726 && x <= 922 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 1 && x >= 680 && x <= 948 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 2 && x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 3 && x >= 726 && x <= 922 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f))) return 1;
                if ((s[26] & 32) != 0 && (x >= 8 && x <= 216 && y >= 64 - 20 && y <= 64 + 20)) return 5;
                if ((s[26] & 64) != 0 && (x >= 744 && x <= 952 && y >= 64 - 20 && y <= 64 + 20)) return 6;
                if ((s[26] & 128) != 0 && (x >= 330 && x <= 630 && y >= 385 - 20 && y <= 385 + 20)) return 7;
            }
            if (s[0] == 4) {
                if ((s[26] & 1) != 0 && (x >= 352 && x <= 608 && y >= 216 - 24 && y <= 216 + 24)) return 0;
                if ((s[26] & 256) != 0 && (x >= 352 && x <= 608 && y >= 278 - 24 && y <= 278 + 24)) return 8;
                if ((s[26] & 8) != 0 && (x >= 352 && x <= 608 && y >= 340 - 24 && y <= 340 + 24)) return 3;
                if ((s[26] & 4) != 0 && (x >= 352 && x <= 608 && y >= 402 - 24 && y <= 402 + 24)) return 2;
                if ((s[26] & 2) != 0 && (x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
            }
            if (s[0] == 31) {
                if ((s[26] & 1) != 0 && (x >= 275 && x <= 465 && y >= 350 - 28 && y <= 350 + 28)) return 0;
                if ((s[26] & 4) != 0 && (x >= 495 && x <= 685 && y >= 350 - 28 && y <= 350 + 28)) return 2;
                if ((s[26] & 2) != 0 && (x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
            }
            if (s[0] == 6) {
                if ((s[26] & 128) != 0 && (x >= 12 && x <= 138 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 7;
                if ((s[26] & 2048) != 0 && (x >= 146 && x <= 272 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 11;
                if ((s[26] & 1) != 0 && (x >= 280 && x <= 426 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 0;
                if ((s[26] & 256) != 0 && (x >= 146 && x <= 292 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 8;
                if ((s[26] & 2) != 0 && ((s[4] == 0 && x >= 726 && x <= 922 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 1 && x >= 680 && x <= 948 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 2 && x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f) || (s[4] == 3 && x >= 726 && x <= 922 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f))) return 1;
            }
            if (s[0] == 7) {
                if ((s[26] & 4) != 0 && (x >= 46 && x <= 202 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 2;
                if ((s[26] & 2) != 0 && (x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
            }
            if (s[0] == 9) {
                if ((s[26] & 1024) != 0 && (x >= 860 && x <= 948 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 10;
            }
            if (s[0] == 5) {
                if ((s[26] & 32) != 0 && (x >= 352 && x <= 608 && y >= 216 - 24 && y <= 216 + 24)) return 5;
                if ((s[26] & 64) != 0 && (x >= 352 && x <= 608 && y - OgeMenu._Shift(s, 6) >= 278 - 24 && y - OgeMenu._Shift(s, 6) <= 278 + 24)) return 6;
                if ((s[26] & 128) != 0 && (x >= 352 && x <= 608 && y - OgeMenu._Shift(s, 7) >= 340 - 24 && y - OgeMenu._Shift(s, 7) <= 340 + 24)) return 7;
                if ((s[26] & 256) != 0 && (x >= 68 && x <= 276 && y >= 216 - 24 && y <= 216 + 24)) return 8;
                if ((s[26] & 8) != 0 && (x >= 352 && x <= 608 && y - OgeMenu._Shift(s, 3) >= 402 - 24 && y - OgeMenu._Shift(s, 3) <= 402 + 24)) return 3;
                if ((s[26] & 512) != 0 && (x >= 68 && x <= 276 && y >= 402 - 24 && y <= 402 + 24)) return 9;
                if ((s[26] & 2) != 0 && (x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
            }
            if (s[0] == 11) {
                if ((s[26] & 4) != 0 && (x >= 664 && x <= 752 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 2;
                if ((s[26] & 2) != 0 && (x >= 760 && x <= 852 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
                if ((s[26] & 1) != 0 && (x >= 860 && x <= 948 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 0;
            }
            if (s[0] == 8) {
                if ((s[26] & 1024) != 0 && (x >= 46 && x <= 202 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 10;
            }
            if (s[0] == 10) {
                if ((s[26] & 2) != 0 && (x >= 758 && x <= 914 && y >= 510.67f - 22.5f && y <= 510.67f + 22.5f)) return 1;
            }
            if (s[0] == 10) return 0;
            return -2;
        }
    }
}
