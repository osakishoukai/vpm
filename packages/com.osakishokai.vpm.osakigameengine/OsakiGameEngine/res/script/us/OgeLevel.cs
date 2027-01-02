
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeLevel
    {
        public static int _Size() {
            return 16;
        }
        public static void _Init(float[] a, float music, float voice) {
            for (int i = 0; i < 16; i++) a[i] = 0;
            a[0] = music;
            a[1] = voice;
            a[2] = 1;
            a[3] = 1;
        }
        public static float _Slide(float at) {
            return ((float)(at * ((float)(0.4d))));
        }
        public static void _Set(float[] a, float rate, bool bgm, bool se, float music, float effect) {
            a[0] = ((float)(rate * music));
            a[1] = effect;
            a[2] = bgm ? 1 : 0;
            a[3] = se ? 1 : 0;
        }
        public static void _Target(float[] a, float target) {
            a[5] = target;
        }
        public static void _Cut(float[] a) {
            a[4] = 0;
            a[5] = 0;
        }
        public static int _Step(float[] a, float dt) {
            float step = ((float)(dt / ((float)(0.3d))));
            float gain = a[4];
            float target = a[5];
            if (gain < target) gain = System.Math.Min(target, ((float)(gain + step))); else if (gain > target) gain = System.Math.Max(target, ((float)(gain - step)));
            a[4] = gain;
            if (gain > 0) return 2;
            return target <= 0 ? 1 : 0;
        }
        public static bool _Stops(int step) {
            return step == 1;
        }
        public static bool _Sounds(int step) {
            return step == 2;
        }
        public static bool _Plays(int go) {
            return go == 1;
        }
        public static bool _Wakes(int go) {
            return go == 2;
        }
        public static int _Resume(float[] a, bool playing) {
            if (a[6] == 0 || playing) return 0;
            if (a[7] == 0) return 2;
            a[7] = 0;
            return 1;
        }
        public static void _SongPlayed(float[] a) {
            a[7] = 0;
        }
        public static bool _Start(float[] a) {
            a[6] = 1;
            if (a[4] > 0) {
                a[7] = 0;
                return true;
            }
            a[7] = 1;
            return false;
        }
        public static bool _Continue(float[] a) {
            a[6] = 1;
            return a[4] > 0;
        }
        public static void _Halt(float[] a) {
            a[6] = 0;
        }
        public static void _Song(float[] a, float level) {
            a[8] = 1;
            a[9] = level;
            a[12] = 0;
            a[13] = 0;
            a[14] = 0;
            a[15] = 1;
        }
        public static int _SongTurn(float[] a, int stage, int want, bool ready, float volume, float duck, int cue, float dt) {
            if (stage == 0) {
                duck = 0;
            }
            int was = ((int)(a[12]));
            int now = OgeMenu._SongNext(was, want, ready, a[9]);
            int go = now == was ? 0 : 2;
            if (now == want) {
                if (OgeMenu._SongTop(stage, a[9], now != was, cue, ((int)(a[13])))) go = 1;
                a[13] = cue;
                a[15] = volume;
            }
            a[12] = now;
            float to = now != want && ready ? 0 : OgeMenu._SongWant(OgeLevel._Place(a), a[15], duck);
            a[9] = OgeMenu._SongStep(a[9], to, dt, duck > a[14]);
            a[14] = duck;
            return go;
        }
        public static int _SongFlags(bool other, int go) {
            return (other ? 1 : 0) | (go == 1 ? 16 : 0);
        }
        public static int _SongId(float[] a) {
            return ((int)(a[12]));
        }
        public static void _SongAt(float[] a, double at, double gain) {
            a[10] = at < 0 ? 2 : 1;
            a[11] = ((float)(gain));
        }
        public static float _Place(float[] a) {
            return a[2] == 0 ? 0 : a[0];
        }
        public static float _Music(float[] a) {
            float song = a[8] == 0 ? OgeLevel._Place(a) : a[9];
            if (a[10] != 0) song = ((float)(OgePlay._SongLevel(a[10] == 2 ? -1 : 0, a[11], song)));
            return ((float)(song * a[4]));
        }
        public static float _Effect(float[] a, float slot) {
            return ((float)(((float)(a[1] * a[4])) * slot));
        }
        public static float _Gain(float[] a) {
            return a[4];
        }
        public static float _Goal(float[] a) {
            return a[5];
        }
        public static bool _Bgm(float[] a) {
            return a[2] != 0;
        }
        public static bool _Se(float[] a) {
            return a[3] != 0;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
