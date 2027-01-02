
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeWatchOs
    {
        public static float _Gap() {
            return ((float)(0.2d));
        }
        public static float _Quiet() {
            return ((float)(0.6d));
        }
        public static int _Tail() {
            return 48;
        }
        public static int _Behind() {
            return 60;
        }
        public static int _Mark(bool stopped, bool run, bool ended, int help, int rank, int gifts) {
            if (!run) {
                return 0;
            }
            return (stopped ? 1 : 0) + 2 + (ended ? 4 : 0) + ((gifts & 7) << 3) + (help << 8) + (ended ? rank << 16 : 0);
        }
        public static int _Gone() {
            return 64;
        }
        public static int _LateIn(int mark, int late) {
            return (mark & 6) != 2 || late <= 0 ? mark : mark | (late > 32767 ? 32767 : late) << 16;
        }
        public static int _LateOf(int mark) {
            return (mark & 4) != 0 ? 0 : mark >> 16;
        }
        public static int _Clock(int at, int late) {
            return at > late ? at - late : at > 600 ? 1 : 0;
        }
        public static bool _Is(int mark, int bit) {
            return (mark & bit) != 0;
        }
        public static int _HelpOf(int mark) {
            return mark >> 8 & 255;
        }
        public static int _RankOf(int mark) {
            return mark >> 16;
        }
        public static int _GiftsOf(int mark) {
            return mark >> 3 & 7;
        }
        public static int _Push(int bits, bool gift) {
            return bits & 117440511 | (gift ? 16777216 : 0);
        }
        public static bool _Gifted(int push) {
            return (push & 16777216) != 0;
        }
        public static int _Held(int push) {
            return push & 235;
        }
        public static int _Join(int was, int push) {
            return was & 117440532 | push | ((push & 16776960) == 0 ? was & 16776960 : 0);
        }
        public static bool _InTail(int at, int now) {
            return now - at < OgeWatchOs._Tail();
        }
        public static int _Size(int n) {
            return 3 + n;
        }
        public static void _Put(int[] v, int i, int now, int at, int push) {
            int ab = (push & 16) == 0 ? 0 : 1 + (push >> 25 & 3);
            v[3 + i] = (now - at + 1) * 5 + ab << 24 | push & 16777199 | push >> 20 & 16;
        }
        public static int _PushOf(int[] v, int i) {
            int one = v[3 + i];
            int ab = (one >> 24 & 255) % 5;
            return one & 16777199 | (one & 16) << 20 | (ab == 0 ? 0 : 16 | ab - 1 << 25);
        }
        public static int _AtOf(int[] v, int i) {
            return v[2] + 1 - ((int)((v[3 + i] >> 24 & 255) / 5));
        }
        public static bool _Due(float since, bool owe) {
            return since > (owe ? OgeWatchOs._Gap() : OgeWatchOs._Quiet());
        }
        public static bool _StartIn(int now, float since, bool ended) {
            return ended || since >= (now < 120 ? ((float)(0.5d)) : 2.0d);
        }
        public static bool _StartLate(float waited) {
            return waited > 3.0d;
        }
        public static bool _Owes(bool owe, bool stopped, bool said, bool keys) {
            return owe || stopped != said || keys;
        }
        public static bool _Tells(int last, int now, int told) {
            return last > 0 && now > told && OgeWatchOs._InTail(last, now);
        }
        public static bool _Cheers(bool told, bool running, bool stopped) {
            return told && running && !stopped;
        }
        public static bool _Old(bool same, int tick, int heard, bool done, bool over) {
            return same && (tick < heard || done && !over);
        }
        public static int _From(int tick, bool ended) {
            int at = ended ? tick : tick - OgeWatchOs._Behind() - OgeWatchOs._Warm();
            return at > 0 ? at : 0;
        }
        public static int _Warm() {
            return 90;
        }
        public static float _Lag(int heard, float silent, int now) {
            float ahead = ((float)(silent * 60.0d - OgeWatchOs._Behind()));
            return ((float)(heard + (ahead > 0.0d ? 0.0d : ahead) - now));
        }
        public static bool _Waits(int now, int heard, float lag) {
            return now >= heard || now == 0 && lag < 0.0d;
        }
        public static int _Upto(int steps, int now, int heard, bool ended) {
            return ended || steps < heard - now ? steps : heard - now;
        }
        public static float _Rate(float lag) {
            float v = ((float)(lag / 90.0d));
            return ((float)(1.0d + (v < -0.2d ? -0.2d : v > 0.2d ? 0.2d : v)));
        }
        public static int _Chase(float lag) {
            return lag > 300.0d ? ((int)(lag)) : 0;
        }
        public static int _Jump(float lag, bool lost) {
            return lag > (lost ? 300.0d : 1800.0d) ? ((int)(lag)) : 0;
        }
        public static bool _Ends(int end, int now) {
            return end >= 0 && now >= end;
        }
        public static float _SkipMs() {
            return 4.0f;
        }
        public static bool _Rush(int left, float spent) {
            return left > 0 && spent < OgeWatchOs._SkipMs() * 0.001d;
        }
        public static int _Turn(bool held, bool stopped) {
            return held == stopped ? 0 : held ? 1 : 2;
        }
        public static int _Wait(int mode, bool heard) {
            return mode == 3 && !heard ? 2 : mode;
        }
        public static float _ScoreShare(float left, float dt, bool over) {
            return over || left < 1.0d || dt >= 0.1d ? 1.0f : ((float)(dt * 10.0d));
        }
        public static bool _Over(bool ended, int warm, bool stopped) {
            return ended || warm > 0 || stopped;
        }
        public static bool _ShareAll(float share) {
            return share >= 1.0d;
        }
        public static bool _Glides(bool scored, bool watching) {
            return scored && watching;
        }
        public static double _ScoreGlide(double real, double shown, float dt, bool over) {
            float share = OgeWatchOs._ScoreShare(((float)(real - shown)), dt, over);
            return OgeWatchOs._ShareAll(share) ? real : shown + (real - shown) * share;
        }
        public static double _ScoreSeen(double shown) {
            return System.Math.Floor(shown);
        }
        public static void _FaceFrom(double[] face, double real) {
            face[0] = real;
        }
        public static double _FaceNext(double[] face, double real, double now, bool over) {
            face[0] = OgeWatchOs._ScoreGlide(real, face[0], ((float)(now - face[1])), over);
            face[1] = now;
            return OgeWatchOs._ScoreSeen(face[0]);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
