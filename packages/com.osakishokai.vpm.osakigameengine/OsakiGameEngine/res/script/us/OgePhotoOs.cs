
namespace com.osakishokai.osakigameengine.us
{
    public static class OgePhotoOs
    {
        public static bool _Result(int[] s, int stage, double score, int rank, double best, double alternate, int record, int help) {
            if (stage != 3) {
                s[16] = 0;
                return false;
            }
            if (s[16] != 0) return false;
            s[16] = 1;
            int bg = rank + 2;
            if (bg < 0) bg = 0;
            if (bg > 7) bg = 7;
            double v = OgePhotoOs._Score(score);
            double b = OgePhotoOs._Score(help != 0 ? alternate : best);
            s[17] = ((int)(OgePhotoOs._High(v)));
            s[18] = ((int)(OgePhotoOs._High(b)));
            s[19] = ((int)(OgePhotoOs._Low(v)));
            s[20] = ((int)(OgePhotoOs._Low(b)));
            int marks = (record != 0 ? 1 : 0) | (help != 0 ? 2 : 0) | (bg << 2);
            s[21] = (rank & 255) | (marks << 8);
            s[22]++;
            return true;
        }
        public static double _High(double v) {
            return System.Math.Floor(v / 1000000.0d);
        }
        public static double _Low(double v) {
            return v - System.Math.Floor(v / 1000000.0d) * 1000000.0d;
        }
        public static double _Join(double high, double low) {
            return high * 1000000.0d + low;
        }
        public static double _PhotoScore(int[] s) {
            return OgePhotoOs._Join(s[17], s[19]);
        }
        public static double _PhotoBest(int[] s) {
            return OgePhotoOs._Join(s[18], s[20]);
        }
        public static int _PhotoMark(int[] s) {
            return s[21];
        }
        public static int _LogFind(int[] ids, int count, int id) {
            if (id == 0) return -1;
            for (int i = 0; i < count; i++) if (ids[i] == id) return i;
            return -1;
        }
        public static int _LogNo(int[] nos, int count, int asked) {
            int next = count > 0 ? nos[0] + 1 : 1;
            return asked > next ? asked : next;
        }
        public static int _LogPlace(int[] ids, int[] nos, int count, int id, int no) {
            int old = OgePhotoOs._LogFind(ids, count, id);
            if (old >= 0 && nos[old] == no) return -1;
            int at = 0;
            for (int i = 0; i < count; i++) {
                if (i == old) continue;
                if (!(nos[i] > no || (nos[i] == no && ids[i] > id))) break;
                at++;
            }
            return at;
        }
        public static int _Logs() {
            return 10;
        }
        public static int _Stats() {
            return 6;
        }
        public static int _NameCut() {
            return 18;
        }
        public static int _NameRow() {
            return 20;
        }
        public static int _Stat(int v) {
            return v < 0 ? 0 : v > 16777215 ? 16777215 : v;
        }
        public static int _Day(int year, int month, int day) {
            return (year % 100) * 10000 + month * 100 + day;
        }
        public static int _Clock(int hour, int minute) {
            return hour * 100 + minute;
        }
        public static int _Meta(int rank, int marks) {
            return (rank & 255) | (marks << 8);
        }
        public static void _Pack(float[] to, int view, int count, int focus, int pressed, int card, double[] score, double[] best, int[] meta, int[] day, int[] time, int[] statN, int[] stats, int[] name) {
            for (int i = 0; i < 328; i++) to[i] = 0;
            to[0] = ((float)(view));
            to[1] = ((float)(count));
            to[2] = ((float)(focus));
            to[3] = ((float)(pressed));
            if (card >= 0 && card < count) {
                to[4] = ((float)(OgePhotoOs._Low(score[card])));
                to[5] = ((float)(OgePhotoOs._Low(best[card])));
                to[6] = ((float)(meta[card] & 255));
                to[7] = ((float)((meta[card] >> 8) & 1023));
                to[8] = ((float)(day[card]));
                to[9] = ((float)(time[card]));
                to[10] = ((float)(statN[card]));
                for (int k = 0; k < 6; k++) to[12 + k] = ((float)(OgePhotoOs._Stat(stats[card * 6 + k])));
                to[18] = ((float)(OgePhotoOs._High(score[card])));
                to[19] = ((float)(OgePhotoOs._High(best[card])));
                for (int k = 0; k < 20; k++) to[20 + k] = ((float)(name[card * 20 + k]));
            }
            for (int r = 0; r < count; r++) {
                int b = 48 + r * 28;
                to[b] = ((float)(OgePhotoOs._Low(score[r])));
                to[b + 1] = ((float)(meta[r] & 255));
                to[b + 2] = ((float)((meta[r] >> 8) & 1023));
                to[b + 3] = ((float)(day[r]));
                to[b + 4] = ((float)(time[r]));
                to[b + 5] = ((float)(OgePhotoOs._High(score[r])));
                for (int k = 0; k < 20; k++) to[b + 8 + k] = ((float)(name[r * 20 + k]));
            }
        }
        public static int _First(int count) {
            return count > 0 ? 0 : -1;
        }
        public static int _WinSize() {
            return 5;
        }
        public static void _WinSet(int[] w, bool card, bool list, int at, int focus, int pressed) {
            w[0] = card ? 2 : list ? 1 : 0;
            w[1] = at;
            w[2] = focus;
            w[3] = pressed;
            w[4] = 0;
        }
        public static int _View(int[] w) {
            return w[0];
        }
        public static int _Card(int[] w) {
            return w[1];
        }
        public static int _Focus(int[] w) {
            return w[2];
        }
        public static int _Pressed(int[] w) {
            return w[3];
        }
        public static bool _Shut(int[] w) {
            return w[0] == 0;
        }
        public static bool _InList(int[] w) {
            return w[0] == 1;
        }
        public static bool _OnCard(int[] w) {
            return w[0] == 2;
        }
        public static void _SetFocus(int[] w, int focus) {
            w[2] = focus;
        }
        public static bool _AskOpen(int[] w, int count) {
            return OgePhotoOs._Win(w, count, 1, 0);
        }
        public static bool _AskTab(int[] w, int count) {
            return OgePhotoOs._Win(w, count, 2, 0);
        }
        public static bool _AskClose(int[] w) {
            return OgePhotoOs._Win(w, 0, 3, 0);
        }
        public static bool _AskShow(int[] w, int count, int index) {
            return OgePhotoOs._Win(w, count, 4, index);
        }
        public static bool _AskHide(int[] w) {
            return OgePhotoOs._Win(w, 0, 5, 0);
        }
        public static bool _Win(int[] w, int count, int ask, int index) {
            int view = w[0];
            int next = 0;
            if (ask == 1 || ask == 2 && view != 2) {
                w[2] = OgePhotoOs._First(count);
                if (w[2] < 0) return false;
                next = ask == 2 && view == 1 ? 0 : 1;
            } else if (ask == 3) {
                if (view != 1) return false;
            } else if (ask == 4) {
                if (index < 0 || index >= count) return false;
                w[1] = index;
                next = 2;
            } else if (ask == 5) {
                if (view != 2) return false;
            } else return false;
            w[0] = next;
            w[3] = -1;
            return true;
        }
        public static bool _Point(int[] w, int id, int press) {
            if (w[0] != 1) return false;
            w[4] = id >= 0 && id != w[2] ? 1 : 0;
            if (id >= 0) w[2] = id;
            w[3] = press;
            return true;
        }
        public static bool _Moved(int[] w) {
            return w[4] == 1;
        }
        public static bool _BandHidden(int[] w) {
            return w[0] == 2;
        }
        public static bool _GuideHidden(int[] w) {
            return w[0] == 2;
        }
        public static bool _SpeakerShown(int[] w, bool mine) {
            return w[0] != 2 && !mine;
        }
        public static bool _CardGone(bool shown, int at) {
            return shown && at < 0;
        }
        public static bool _CardCame(bool shown, int at) {
            return !shown && at >= 0;
        }
        public static bool _Blank(int c) {
            return c >= 9 && c <= 13 || c == 32 || c == 160 || c == 5760 || c >= 8192 && c <= 8202 || c == 8232 || c == 8233 || c == 8239 || c == 8287 || c == 12288 || c == 65279;
        }
        public static int _NameTidy(int[] codes, int n) {
            int m = 0;
            bool broke = false;
            for (int i = 0; i < n; i++) {
                int c = codes[i];
                bool line = c == 10 || c == 13;
                bool again = line && broke;
                broke = line;
                if (again || m == 0 && OgePhotoOs._Blank(c) || m >= OgePhotoOs._NameCut()) continue;
                codes[m] = line ? 32 : c;
                m++;
            }
            if (m > 0 && codes[m - 1] >= 55296 && codes[m - 1] <= 56319) m--;
            for (int i = m - 1; i >= 0; i--) {
                if (!OgePhotoOs._Blank(codes[i])) break;
                m--;
            }
            return m;
        }
        public static int _NoName(int i) {
            if (i == 0) return 80;
            if (i == 1) return 76;
            if (i == 2) return 65;
            if (i == 3) return 89;
            if (i == 4) return 69;
            if (i == 5) return 82;
            return 0;
        }
        public static int _LogKeep(int n) {
            return n > OgePhotoOs._Logs() ? OgePhotoOs._Logs() : n;
        }
        public static double _Score(double v) {
            return v > 0.0d ? System.Math.Floor(v) : 0.0d;
        }
        public static int _Rank(double rank, int ranks) {
            double r = System.Math.Floor(rank);
            if (r > ranks - 1) r = ranks - 1;
            return r > 0.0d ? ((int)(r)) : 0;
        }
        public static int _Pick(int focus, int count) {
            if (focus == 10) return 2;
            if (focus >= 0 && focus < count) return 1;
            return 0;
        }
        public static bool _PickCloses(int act) {
            return act == 2;
        }
        public static bool _PickOpens(int act) {
            return act == 1;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
