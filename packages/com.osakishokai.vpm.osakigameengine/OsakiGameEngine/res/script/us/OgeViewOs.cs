
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeViewOs
    {
        public static float _EstStep(int n) {
            return ((float)(0.08f + ((float)(n)) * 0.0142f));
        }
        public static float _CalcHz(bool focus, int n) {
            return focus ? 60.0f : 15.01f;
        }
        public static bool _Notice(float age) {
            return age < 3.5f;
        }
        public static float _PaintHz(bool focus, int tier, int n) {
            return focus ? 0.0f : 15.01f;
        }
        public static bool _ClaimNeeded(bool focus) {
            return !focus;
        }
        public static float _ClaimEst(int n, int planned) {
            return ((float)((0.26f + ((float)(n)) * 0.019f) * ((float)(planned))));
        }
        public static float _ClaimWaitMin() {
            return 0.066f;
        }
        public static float _SnapEst(int n) {
            return ((float)(0.13f + ((float)(n)) * 0.0047f));
        }
        public static int _SnapBacklog(int tier) {
            return tier >= 3 ? 240 : 0;
        }
        public static bool _SnapDue(int tier, float now, float nextPaint) {
            return tier >= 1 && tier <= 2 && now >= nextPaint;
        }
        public static int _PlannedCap(bool focus, bool urgent, int planned) {
            return focus || urgent ? planned : (planned > 1 ? 1 : planned);
        }
        public static bool _Seen(float dist, float dot) {
            return dist <= 4.0f || (dist <= 10.0f && dot > 0.05f);
        }
        public static float _Weight(float dot, float dist) {
            return ((float)(dot * 8.0f - dist));
        }
        public static bool _TabletSeen(float td, float tdot) {
            return td < 2.0f && td > 0.001f && tdot > 0.05f;
        }
        public static int _TierOf(bool mine, bool seen, int rank) {
            return mine ? 3 : (!seen ? 0 : (rank == 0 ? 4 : (rank < 2 ? 2 : 1)));
        }
        public static bool _Front(int tier) {
            return tier >= 3;
        }
        public static bool _Best(int tier) {
            return tier >= 4;
        }
        public static bool _ClaimAllow(int claims, float used, float est, bool urgent, float wait) {
            if (wait >= 0.066f) return true;
            return !(claims > 0 && used + est > (urgent ? 2.0f : 1.0f));
        }
        public static float _ChoosePeriod() {
            return 0.125f;
        }
        public static float _IdleNextAt(bool own, int tier, float now, float phase) {
            if (own || tier >= 2) return now;
            float far = ((float)(1.0f / 12.0f));
            return ((float)((((int)(now / far + phase)) + 1.0f - phase) * far));
        }
        public static float _IdleCap(bool own, float frameCap) {
            return own ? frameCap : 0.133f;
        }
    }
}
