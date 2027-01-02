
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeTake
    {
        public static int _Size() {
            return 108;
        }
        public static bool _Photo(int[] k) {
            return k[4] != 0;
        }
        public static int _Waiting(int[] k) {
            return k[0];
        }
        public static int _Joined(int[] k, int who, bool hasGame, bool mine, bool sitting, bool capture, bool title, bool vr) {
            if (!hasGame || (!mine && k[2] == 0 && k[3] == 0)) return 0;
            for (int i = 0; i < k[0]; i++) if (k[8 + i] == who) return 0;
            if (k[0] == 0) k[3] = k[2];
            if (k[0] < 100) {
                k[8 + k[0]] = who;
                k[0] = k[0] + 1;
            } else k[3] = 0;
            k[2] = 0;
            if (!mine) return 0;
            if (sitting && !capture && title && !vr) return 3;
            return 1;
        }
        public static void _Left(int[] k, int who) {
            for (int i = 0; i < k[0]; i++) {
                if (k[8 + i] != who) continue;
                if (i < k[1]) k[1] = k[1] - 1;
                k[0] = k[0] - 1;
                for (int j = i; j < k[0]; j++) k[8 + j] = k[9 + j];
                if (k[0] == 0) {
                    k[2] = k[3] != 0 && k[5] == 0 ? 1 : 0;
                    k[3] = 0;
                }
                break;
            }
        }
        public static bool _Changed(int[] k, bool ownGame, bool sitting, bool title, bool vr) {
            k[2] = 0;
            k[3] = 0;
            if (!ownGame) return false;
            k[5] = 1;
            return sitting && title && !vr;
        }
        public static bool _Enter(int[] k, bool hit, bool has, bool wanted) {
            k[4] = k[0] == 0 && (hit || (k[2] != 0 && has)) ? 1 : 0;
            return k[4] == 0 && wanted;
        }
        public static void _Began(int[] k) {
            k[1] = k[0];
            k[3] = 0;
        }
        public static bool _Ended(int[] k, bool took) {
            k[4] = took ? 1 : 0;
            if (took) {
                k[0] = k[0] - k[1];
                for (int i = 0; i < k[0]; i++) k[8 + i] = k[8 + i + k[1]];
            }
            k[1] = 0;
            k[3] = took && k[5] == 0 && k[0] > 0 ? 1 : 0;
            k[2] = took && k[5] == 0 && k[0] == 0 ? 1 : 0;
            return took;
        }
        public static bool _AtTitle(int[] k, bool ready, bool vr) {
            return ready && (k[5] != 0 || (k[4] != 0 && k[0] > 0)) && !vr;
        }
        public static bool _Want(int[] k, bool ready, bool title, bool vr, bool idle) {
            return ready && title && !vr && idle && (k[5] != 0 || (k[0] > 0 && k[4] != 0));
        }
        public static bool _Later(int[] k, float[] t, float now, bool want) {
            return want && now < OgeTake._Next(k, t);
        }
        public static bool _TakeDue(int[] k, float[] t, float now, bool want) {
            if (!want || now < OgeTake._Next(k, t)) return false;
            t[0] = ((float)(now + ((float)(5.0d))));
            k[5] = 0;
            k[2] = 0;
            return true;
        }
        public static float _Next(int[] k, float[] t) {
            return k[5] != 0 ? t[0] : ((float)(t[0] + ((float)(55.0d))));
        }
        public static float _Wait(int[] k, float[] t, float now) {
            float left = ((float)(OgeTake._Next(k, t) - now));
            return left > ((float)(0.5d)) ? left : ((float)(0.5d));
        }
        public static void _Release(int[] k, bool mine, bool session) {
            if (!mine || k[5] != 0) k[3] = 0;
            k[2] = k[4] != 0 && session && k[5] == 0 && k[0] == 0 ? 1 : 0;
            k[1] = 0;
            k[4] = 0;
            k[5] = 0;
        }
        public static bool _Over(float now, float began, float limit) {
            return now > ((float)(((float)(began + limit)) + ((float)(8.0d))));
        }
        public static bool _Stalled(float now, float began, bool idle, bool ok) {
            return now > ((float)(began + ((float)(2.0d)))) && idle && !ok;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
