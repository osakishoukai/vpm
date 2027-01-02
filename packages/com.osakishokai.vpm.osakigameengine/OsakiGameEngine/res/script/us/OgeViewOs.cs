
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeViewOs
    {
        public static float _CalcHz(bool focus, int n) {
            return focus ? 60.0f : ((float)(15.01d));
        }
        public static float _PaintHz(bool focus, int tier, int n) {
            return focus ? 0.0f : ((float)(15.01d));
        }
        public static bool _ClaimNeeded(bool focus) {
            return !focus;
        }
        public static float _ClaimWaitMin() {
            return ((float)(0.066d));
        }
        public static bool _SnapDue(int tier, float now, float nextPaint) {
            return tier >= 1 && tier <= 2 && now >= nextPaint;
        }
        public static int _PlannedCap(bool focus, bool urgent, int planned) {
            return focus || urgent ? planned : (planned > 1 ? 1 : planned);
        }
        public static bool _Seen(float dist, float dot) {
            return dist <= 4.0d || (dist <= 10.0d && dot > 0.05d);
        }
        public static float _Weight(float dot, float dist) {
            return ((float)(dot * 8.0d - dist));
        }
        public static bool _TabletSeen(float td, float tdot) {
            return td < 2.0d && td > 0.001d && tdot > 0.05d;
        }
        public static bool _Look(bool covered, float dist, float dot, float td, float tdot) {
            return !covered && (OgeViewOs._Seen(dist, dot) || OgeViewOs._TabletSeen(td, tdot));
        }
        public static float _LookWeight(bool covered, float dist, float dot, float td, float tdot) {
            if (covered) return -999.0f;
            float screen = OgeViewOs._Weight(dot, dist);
            float tablet = td > 0.001d && td < 2.0d ? OgeViewOs._Weight(tdot, td) : -999.0f;
            return tablet > screen ? tablet : screen;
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
        public static int _ThinEvery(bool mine, int tier, bool empty, float dist) {
            return mine ? 1 : (tier == 0 ? 63 : (dist > 3.0d ? 7 : (empty ? 3 : 1)));
        }
        public static bool _Doze(bool busy, int tier, int beat) {
            return !busy && tier == 0 && (beat & 7) != 0;
        }
        public static bool _ThinDue(int frame, int turn, int every) {
            return ((frame + turn) & every) == 0;
        }
        public static bool _ClaimAllow(int claims, float used, float est, bool urgent, float wait) {
            if (wait >= 0.066d) return true;
            return !(claims > 0 && (double)(used) + est > (urgent ? 2.0d : 1.0d));
        }
        public static float _ChoosePeriod() {
            return 0.125f;
        }
        public static float _IdleNextAt(bool own, int tier, float now, float phase) {
            if (own || tier >= 2) return now;
            float far = ((float)(1.0d / 12.0d));
            return ((float)((((int)((double)(now) / far + phase)) + 1.0d - phase) * far));
        }
        public static bool _IdleDue(float now, float at) {
            return now >= at;
        }
        public static bool _PaintDue(bool focus, float now, float next) {
            return focus || now >= next;
        }
        public static float _PaintNext(float now, float hz) {
            return hz > 0.0d ? ((float)(now + ((float)(1.0d / hz)))) : now;
        }
        public static float _IdleCap(bool own, float frameCap) {
            return own ? frameCap : ((float)(0.133d));
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
