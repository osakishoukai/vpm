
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
            return back > 100 ? 1.12f : back < 10 && !last ? 0.9f : 1.0f;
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
        public static bool _Far(int back) {
            return back > 360;
        }
        public static int _StateScan() {
            return 500;
        }
        public static float _StateGap(bool again) {
            return again ? 0.17f : 0.15f;
        }
        public static bool _StateLost(float age) {
            return age > 3.0f;
        }
        public static float _ScoreShare(float left, float dt, bool over) {
            return over || left < 1.0f || dt >= 0.1f ? 1.0f : dt * 10.0f;
        }
        public static bool _ShareAll(float share) {
            return share >= 1.0f;
        }
        public static float _CoreGap() {
            return 3.0f;
        }
        public static float _CoreSoon(bool body) {
            return body ? 1.0f : 0.2f;
        }
        public static float _AskGap() {
            return 1.5f;
        }
        public static float _BodyGap() {
            return 0.8f;
        }
        public static float _AgainGap() {
            return 0.15f;
        }
        public static float _ClogGap() {
            return 0.25f;
        }
    }
}
