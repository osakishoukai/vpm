
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeHall
    {
        public static float _Distance(float screen, float tablet) {
            return tablet < 2.0f && tablet < screen ? tablet : screen;
        }
        public static float _Full(float range) {
            return ((float)(range / 3.0f));
        }
        public static float _Hush(float range) {
            return ((float)(range * 0.5f));
        }
        public static float _Back(float range) {
            return ((float)(range * ((float)(0.7f))));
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
                if (second < 0 || diff >= ((float)(0.3f))) g1 = 1.0f; else {
                    float a = ((float)(((float)(1.0f - ((float)(diff / ((float)(0.3f)))))) * ((float)(0.7853982f))));
                    float q = ((float)(a * a));
                    float tail = ((float)(1.0f - ((float)(q / 72.0f))));
                    tail = ((float)(1.0f - ((float)(((float)(q / 42.0f)) * tail))));
                    tail = ((float)(1.0f - ((float)(((float)(q / 20.0f)) * tail))));
                    tail = ((float)(1.0f - ((float)(((float)(q / 6.0f)) * tail))));
                    g2 = ((float)(a * tail));
                    g1 = ((float)(System.Math.Sqrt(((float)(1.0f - ((float)(g2 * g2)))))));
                }
            }
            if (second >= 0 && g2 > 0.0f && gain[second] <= ((float)(0.001f))) {
                for (int i = 0; i < n; i++) {
                    if (i != first && i != second && (flag[i] & 1) != 0 && gain[i] > ((float)(0.02f))) {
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
                    if (g2 > 0.0f) {
                        float share = ((float)(((float)(all * g1)) / ((float)(g1 + g2))));
                        int k = ((int)(share));
                        float rest = ((float)(share - k));
                        if (rest > 0.5f || (rest == 0.5f && k % 2 == 1)) k++;
                        slots[i] = k < 1 ? 1 : k > all - 1 ? all - 1 : k;
                    } else slots[i] = all;
                } else if (i == second && g2 > 0.0f) {
                    target[i] = g2;
                    slots[i] = OgePlay._FxMax() - slots[first];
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
    }
}
