
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeWatchOs
    {
        public static bool _Skip(bool on, int back) {
            return on ? back > 48 : back > 150;
        }
        public static float _SkipMs() {
            return 4.0f;
        }
        public static bool _Go(bool rolling, int back, bool last) {
            return rolling || back >= 44 || last;
        }
        public static float _Rate(int back, bool last) {
            return back > 100 ? ((float)(1.12d)) : back < 10 && !last ? ((float)(0.9d)) : 1.0f;
        }
        public static float _Gap(bool live) {
            return live ? 0.5f : 2.0f;
        }
        public static bool _GoNear(bool rolling, int back, bool last) {
            return rolling || back >= 36 || last;
        }
        public static float _GapNear(bool live) {
            return live ? 0.125f : 2.0f;
        }
        public static int _Plan(bool skipping, bool rolling, bool near, int back, int lag, bool last) {
            if (OgeWatchOs._Far(back - lag)) return 1;
            if (OgeWatchOs._Skip(skipping, back)) return 2;
            if (back == 0) return 4;
            return (near ? OgeWatchOs._GoNear(rolling, back, last) : OgeWatchOs._Go(rolling, back, last)) ? 0 : 8;
        }
        public static int _Caught(int back) {
            return back == 0 ? 4 : 0;
        }
        public static bool _Rushing(int back, bool running) {
            return running && OgeWatchOs._Skip(true, back);
        }
        public static bool _More(int done, int steps, bool running, int back) {
            return done < steps && (!running || back > 0);
        }
        public static bool _Far(int back) {
            return back > 360;
        }
        public static int _StateScan() {
            return 500;
        }
        public static float _StateGap(bool again) {
            return again ? ((float)(0.17d)) : ((float)(0.15d));
        }
        public static bool _StateLost(float age) {
            return age > 3.0d;
        }
        public static float _ScoreShare(float left, float dt, bool over) {
            return over || left < 1.0d || dt >= 0.1d ? 1.0f : ((float)(dt * 10.0d));
        }
        public static bool _Over(bool ended, bool skipping, bool stopped) {
            return ended || skipping || stopped;
        }
        public static int _Mark(bool stopped, bool run, bool ended, bool whole) {
            return (stopped ? 1 : 0) + (run ? 2 : 0) + (ended ? 4 : 0) + (whole ? 8 : 0);
        }
        public static int _Turn(bool held, bool stopped) {
            return held == stopped ? 0 : held ? 1 : 2;
        }
        public static bool _Cheers(bool told, bool running, bool stopped) {
            return told && running && !stopped;
        }
        public static bool _Rush(int back, bool running, float spent) {
            return OgeWatchOs._Rushing(back, running) && spent < OgeWatchOs._SkipMs() * 0.001d;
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
        public static float _CoreGap() {
            return 3.0f;
        }
        public static float _CoreSoon(bool body) {
            return body ? 1.0f : ((float)(0.2d));
        }
        public static float _AskGap() {
            return 1.5f;
        }
        public static float _BodyGap() {
            return ((float)(0.8d));
        }
        public static float _AgainGap() {
            return ((float)(0.15d));
        }
        public static float _ClogGap() {
            return 0.25f;
        }
        public static int _Chunk() {
            return 160;
        }
        public static int _Parts(int size) {
            return ((int)((size + 159) / 160));
        }
        public static int _All(int size) {
            return (1 << OgeWatchOs._Parts(size)) - 1;
        }
        public static bool _Fits(int part, int size, int count) {
            return size > 0 && size <= 2004 && part >= 0 && part < OgeWatchOs._Parts(size) && count == (part + 1 < OgeWatchOs._Parts(size) ? 160 : size - part * 160);
        }
        public static int _Flag(int id) {
            return id << 4;
        }
        public static int _FlagId(int flag) {
            return (flag >> 4) & 268435455;
        }
    }
}
