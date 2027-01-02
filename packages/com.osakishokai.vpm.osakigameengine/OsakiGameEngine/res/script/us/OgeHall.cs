
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeHall
    {
        public static float _Distance(float screen, float tablet) {
            return tablet < 2.0d && tablet < screen ? tablet : screen;
        }
        public static float _Full(float range) {
            return ((float)(range / 3.0d));
        }
        public static float _Hush(float range) {
            return ((float)(range * 0.5d));
        }
        public static float _Back(float range) {
            return ((float)(range * ((float)(0.7d))));
        }
        public static int _Hear(bool sounding, float dist, float range, int was) {
            if (sounding && dist < (was > 0 ? OgeHall._Back(range) : OgeHall._Hush(range))) return 2;
            return was > 0 ? was - 1 : 0;
        }
        public static void _Choose(int n, float[] dist, int[] flag, float[] gain, float[] target, int[] slots) {
            int first = -1;
            int second = -1;
            int mine = -1;
            float d1 = 9999.0f;
            float d2 = 9999.0f;
            for (int i = 0; i < n; i++) {
                if ((flag[i] & 3) != 3) continue;
                if ((flag[i] & 4) != 0) {
                    mine = i;
                    continue;
                }
                if ((flag[i] & 8) == 0) continue;
                float far = dist[i];
                if (far < d1) {
                    second = first;
                    d2 = d1;
                    first = i;
                    d1 = far;
                } else if (far < d2) {
                    second = i;
                    d2 = far;
                }
            }
            float g1 = 0.0f;
            float g2 = 0.0f;
            if (mine >= 0) {
                first = mine;
                second = -1;
                g1 = 1.0f;
            } else if (first >= 0) {
                float diff = ((float)(d2 - d1));
                if (second < 0 || diff >= ((float)(0.3d))) g1 = 1.0f; else {
                    float a = ((float)(((float)(1.0d - ((float)(diff / ((float)(0.3d)))))) * ((float)(0.7853982d))));
                    float q = ((float)(a * a));
                    float tail = ((float)(1.0d - ((float)(q / 72.0d))));
                    tail = ((float)(1.0d - ((float)(((float)(q / 42.0d)) * tail))));
                    tail = ((float)(1.0d - ((float)(((float)(q / 20.0d)) * tail))));
                    tail = ((float)(1.0d - ((float)(((float)(q / 6.0d)) * tail))));
                    g2 = ((float)(a * tail));
                    g1 = ((float)(System.Math.Sqrt((double)(((float)(1.0d - ((float)(g2 * g2))))))));
                }
            }
            if (second >= 0 && g2 > 0.0d && gain[second] <= ((float)(0.001d))) {
                for (int i = 0; i < n; i++) {
                    if (i != first && i != second && (flag[i] & 1) != 0 && gain[i] > ((float)(0.02d))) {
                        g2 = 0.0f;
                        break;
                    }
                }
            }
            for (int i = 0; i < n; i++) {
                if ((flag[i] & 1) == 0) continue;
                if (i == first) {
                    target[i] = g1;
                    int all = OgePlay._FxMax();
                    if (g2 > 0.0d) {
                        float share = ((float)(((float)(all * (double)(g1))) / ((float)(g1 + g2))));
                        int k = ((int)(share));
                        float rest = ((float)((double)(share) - k));
                        if (rest > 0.5d || (rest == 0.5d && k % 2 == 1)) k++;
                        slots[i] = k < 1 ? 1 : k > all - 1 ? all - 1 : k;
                        slots[second] = all - slots[i];
                    } else slots[i] = all;
                } else if (i == second && g2 > 0.0d) {
                    target[i] = g2;
                } else {
                    target[i] = 0.0f;
                    slots[i] = 0;
                }
            }
        }
        public static int _Rank(int n, float[] weight, int[] flag, int at) {
            int rank = 0;
            if ((flag[at] & 20) != 16) return rank;
            for (int j = 0; j < n; j++) {
                if (j != at && (flag[j] & 21) == 17 && weight[j] > weight[at]) rank++;
            }
            return rank;
        }
        public static bool _WorldMute(bool bgm, bool owner, bool visitor, bool halted, int hear) {
            return bgm && (owner || visitor && !halted && hear > 0);
        }
        public static int _Watch(bool visitor, bool cheer, bool sound, bool unsent) {
            return 67108864 | (visitor ? 2048 : 0) | (visitor && cheer ? 1024 : 0) | (sound ? 128 : 0) | (unsent ? 256 : 0);
        }
        public static int _Surface(int[] s, int channel) {
            int id = s[0] == 1 && channel == 4 ? 10 : s[0] == 7 && channel == 2 ? 2 : s[0] == 11 && channel >= 0 && channel < 3 ? channel : -1;
            return id >= 0 && (s[26] & (1 << id)) != 0 ? id : -1;
        }
        public static int _WatchOp(int[] s) {
            return s[0] == 7 ? 17 : 3;
        }
        public static bool _Restart(bool visitor, bool halted, bool bgm, bool playing) {
            return visitor && !halted && bgm && !playing;
        }
        public static int _WideKeys(int[] s, bool manual, bool full, bool wide, bool away) {
            if (!OgeMenu._Title(s) || OgeMenu._Window(s) || full && !manual) return 0;
            return (wide ? 1 : 0) | (away ? 2 : 0);
        }
        public static void _Wide(int[] s, int mask) {
            s[14] = (s[14] & ~98304) | (mask << 15);
            if (s[0] == 2) s[26] = (s[26] & ~768) | (mask << 8);
        }
        public static int _WatchOver(int board, int watch) {
            return (board & 2) != 0 ? -2 : (board & 4) != 0 ? -3 : watch;
        }
        public static int _Turn(bool owner, bool mine, int peer, int id, int session, int run, int stage, int mode, bool halted, bool paused) {
            if (owner == mine && peer == id && session == run && stage == mode && halted == paused) return 0;
            return stage != mode || peer != id || session != run ? 3 : 1;
        }
        public static bool _Visitor(bool mine, int id) {
            return !mine && id >= 0;
        }
        public static bool _BarShown(bool visitor, bool photo) {
            return visitor && !photo;
        }
        public static bool _SpeakerHidden(bool owner, bool photo) {
            return owner || photo;
        }
        public static int _WatchAct(int op, bool sent, bool sameRound) {
            if (op == 19) return 1;
            if (op == 3 || op == 17) return 2;
            return op == 20 && OgePlay._Send(sent, sameRound) ? 4 : 0;
        }
        public static void _SceneFor(int[] s, bool seated, int stage, float elapsed, float protect, bool ready, bool join, bool logs, bool credits, bool book, bool cursor, bool beam, int watch) {
            if (seated) OgeMenu._Lay(s, stage, elapsed, protect, ready, true, logs, credits, cursor, beam, -1, 0); else OgeHall._Scene(s, stage, elapsed, protect, ready, true, join, logs, credits, book, cursor, beam, watch);
        }
        public static void _Scene(int[] s, int stage, float elapsed, float protect, bool ready, bool seat, bool join, bool logs, bool credits, bool book, bool cursor, bool beam, int watch) {
            int view = watch < 0 ? (watch == -2 ? 9 : watch == -3 ? 8 : 0) : book ? 7 : join ? 1 : watch != 0 ? 11 : 0;
            OgeMenu._Lay(s, stage, elapsed, protect, ready, seat, logs, credits, cursor, beam, view, watch < 0 ? 0 : watch);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
