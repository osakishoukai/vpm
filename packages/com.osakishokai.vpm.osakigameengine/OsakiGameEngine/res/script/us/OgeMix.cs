
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeMix
    {
        public static int _Size() {
            return 544;
        }
        public static int _LenSize() {
            return 416;
        }
        public static float _FadeTime() {
            return ((float)(0.04d));
        }
        public static int _Add(int[] m, float[] len, int sound, int rank, float length, float level, int mark) {
            int n = m[0];
            if (n >= 128) return -1;
            m[0] = n + 1;
            len[n] = length;
            len[128 + n] = level;
            len[256 + n] = 1;
            int k = 8 + n * 4;
            m[k] = sound;
            m[k + 1] = rank;
            m[k + 2] = n;
            m[k + 3] = mark;
            return n;
        }
        public static void _Tune(float[] len, int ticket, int volume, int pitch) {
            float rate = ((float)((pitch < 25 ? 25 : pitch > 300 ? 300 : pitch) / 100.0d));
            len[ticket] = ((float)(len[ticket] / rate));
            len[128 + ticket] = ((float)((double)(len[128 + ticket]) * (volume < 0 ? 0 : volume > 100 ? 100 : volume) / 100.0d));
            len[256 + ticket] = rate;
        }
        public static int _Pick(int[] m, float[] len, double[] from, double[] to, int at, float now, int room) {
            int k = 8 + at * 4;
            int sound = m[k];
            int slot = -1;
            int soon = -1;
            int busy = 0;
            bool same = false;
            m[1] = m[k + 2];
            m[4] = m[k + 3];
            m[5] = 0;
            m[7] = 0;
            for (int i = 0; i < 8; i++) {
                if (m[536 + i] == 1) {
                    if (soon < 0) soon = i;
                    continue;
                }
                if (to[i] <= now) {
                    if (slot < 0) slot = i;
                    continue;
                }
                busy++;
                float off = ((float)(len[384 + i] - len[256 + m[1]]));
                if (m[520 + i * 2] == sound && off < ((float)(0.05d)) && off > ((float)(-0.05d)) && OgePlay._FxSame(now, from[i])) same = true;
            }
            if (same) {
                m[3] = 5;
                return -1;
            }
            if (busy < room) {
                if (slot < 0) {
                    slot = soon;
                    m[536 + slot] = 2;
                }
            } else {
                slot = OgeMix._Yield(m, len, from, to, now);
                if (slot < 0) {
                    m[3] = 6;
                    return -1;
                }
                busy--;
                OgeMix._Lost(m, from, slot, now);
                if (m[536 + slot] != 2) {
                    m[536 + slot] = 2;
                    len[392 + slot] = now;
                }
            }
            m[2] = busy;
            m[3] = 0;
            m[520 + slot * 2] = sound;
            m[521 + slot * 2] = m[k + 3];
            len[384 + slot] = len[256 + m[1]];
            from[slot] = m[536 + slot] == 2 ? (double)(len[392 + slot]) + OgeMix._FadeTime() : now;
            to[slot] = from[slot] + len[m[1]];
            len[(m[536 + slot] == 2 ? 408 : 400) + slot] = OgeMix._Gain(m, len);
            return slot;
        }
        public static int _Yield(int[] m, float[] len, double[] from, double[] to, float now) {
            int slot = -1;
            float least = 0;
            for (int i = 0; i < 8; i++) {
                if (to[i] <= now) continue;
                float all = ((float)(to[i] - from[i]));
                float left = ((float)((to[i] - now) / (all > ((float)(0.01d)) ? all : ((float)(0.01d)))));
                left = ((float)(left * len[(m[536 + i] == 2 ? 408 : 400) + i]));
                if (slot < 0 || left < least) {
                    slot = i;
                    least = left;
                }
            }
            return slot;
        }
        public static bool _Waits(int[] m, int slot) {
            return m[536 + slot] == 2;
        }
        public static int _Due(int[] m, float[] len, float now) {
            for (int i = 0; i < 8; i++) {
                int how = m[536 + i];
                if (how == 0 || (double)(now) - len[392 + i] < OgeMix._FadeTime()) continue;
                m[536 + i] = 0;
                m[7] = how - 1;
                if (how == 2) len[400 + i] = len[408 + i];
                return i;
            }
            return -1;
        }
        public static bool _Next(int[] m) {
            return m[7] == 1;
        }
        public static float _Level(int[] m, float[] len, int slot, float now) {
            if (m[536 + slot] == 0) return len[400 + slot];
            float left = ((float)(1 - ((double)(now) - len[392 + slot]) / OgeMix._FadeTime()));
            return left > 0 ? ((float)(len[400 + slot] * left)) : 0;
        }
        public static float _Gain(int[] m, float[] len) {
            return ((float)(len[128 + m[1]] * OgePlay._FxGain(m[2])));
        }
        public static void _Clear(int[] m) {
            m[0] = 0;
        }
        public static int _AskSize() {
            return 24;
        }
        public static int _HowSize() {
            return 16;
        }
        public static int _NoteSize() {
            return 820;
        }
        public static void _Frame(int[] m, float[] len, double[] from, double[] to, int[] ask, float[] how, int[] note, float[] loud, float now, int room) {
            bool on = OgeLevel._Se(loud);
            bool open = on && room > 0 && OgeLevel._Goal(loud) > 0;
            note[0] = 0;
            for (int i = 0; i < 8; i++) ask[i] = 0;
            for (int s = OgeMix._Trim(m, len, from, to, now, open ? room : 0); s >= 0; s = OgeMix._Trim(m, len, from, to, now, open ? room : 0)) OgeMix._Tell(note, m[5], 10, OgeTrace._Taken(0, m[6]));
            for (int s = OgeMix._Due(m, len, now); s >= 0; s = OgeMix._Due(m, len, now)) {
                ask[s] = 1;
                if (OgeMix._Next(m)) OgeMix._Say(m, len, ask, how, s);
            }
            for (int i = 0; i < m[0]; i++) {
                if (!open) {
                    OgeMix._Tell(note, m[11 + i * 4], on ? 4 : 7, 0);
                    continue;
                }
                int slot = OgeMix._Pick(m, len, from, to, i, now, room);
                if (slot < 0) {
                    OgeMix._Tell(note, m[4], m[3], 0);
                    continue;
                }
                float level = OgeLevel._Effect(loud, OgeMix._Gain(m, len));
                if (m[7] != 0) OgeMix._Tell(note, m[5], 10, OgeTrace._Taken(m[4], m[6]));
                OgeMix._Tell(note, m[4], OgeTrace._Said(false, level), OgeTrace._Played(slot, level));
                if (!OgeMix._Waits(m, slot)) OgeMix._Say(m, len, ask, how, slot);
            }
            OgeMix._Clear(m);
            for (int i = 0; i < 8; i++) how[i] = on ? OgeLevel._Effect(loud, OgeMix._Level(m, len, i, now)) : 0;
        }
        public static void _Say(int[] m, float[] len, int[] ask, float[] how, int slot) {
            ask[slot] = ask[slot] | 2;
            ask[8 + slot] = m[520 + slot * 2];
            ask[16 + slot] = m[521 + slot * 2];
            how[8 + slot] = len[384 + slot];
        }
        public static void _Tell(int[] note, int mark, int end, int more) {
            if (mark == 0) return;
            int k = 1 + note[0] * 3;
            note[k] = mark;
            note[k + 1] = end;
            note[k + 2] = more;
            note[0] = note[0] + 1;
        }
        public static void _Quiet(int[] m, double[] to, int[] note) {
            note[0] = 0;
            for (int i = 0; i < m[0]; i++) OgeMix._Tell(note, m[11 + i * 4], 4, 0);
            OgeMix._Clear(m);
            for (int i = 0; i < 8; i++) OgeMix._Free(m, to, i);
        }
        public static void _Lost(int[] m, double[] from, int slot, float now) {
            m[5] = m[521 + slot * 2];
            m[7] = 1;
            m[6] = ((int)((now - from[slot]) * 100));
        }
        public static int _Trim(int[] m, float[] len, double[] from, double[] to, float now, int room) {
            int busy = 0;
            for (int i = 0; i < 8; i++) if (to[i] > now) busy++;
            m[5] = 0;
            if (busy <= room) return -1;
            int slot = OgeMix._Yield(m, len, from, to, now);
            if (slot >= 0) {
                OgeMix._Lost(m, from, slot, now);
                if (m[536 + slot] == 0) len[392 + slot] = now;
                OgeMix._Free(m, to, slot);
                m[536 + slot] = 1;
            }
            return slot;
        }
        public static void _Free(int[] m, double[] to, int slot) {
            to[slot] = 0;
            m[520 + slot * 2] = 0;
            m[521 + slot * 2] = 0;
            m[536 + slot] = 0;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
