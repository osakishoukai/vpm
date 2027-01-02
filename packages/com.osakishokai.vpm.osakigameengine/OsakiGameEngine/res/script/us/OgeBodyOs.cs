
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeBodyOs
    {
        public static int _Form() {
            return 8320;
        }
        public static int _FootRow(float line) {
            int y = ((int)(line * 64.0d + 0.5d));
            return y < 33 || y > 64 ? 52 : y;
        }
        public static float _FootOf(int[] m) {
            int y = 64;
            for (int i = 0; i < 64 && (m[y * 2 - 2] | m[y * 2 - 1]) == 0; i++) {
                y = y - 1;
            }
            return ((float)(OgeBodyOs._FootRow(((float)(y / 64.0d))) / 64.0d));
        }
        public static int _Low(int v) {
            int n = 0;
            if ((v & 65535) == 0) {
                n = 16;
                v = v >> 16;
            }
            if ((v & 255) == 0) {
                n = n + 8;
                v = v >> 8;
            }
            if ((v & 15) == 0) {
                n = n + 4;
                v = v >> 4;
            }
            if ((v & 3) == 0) {
                n = n + 2;
                v = v >> 2;
            }
            return (v & 1) == 0 ? n + 1 : n;
        }
        public static int _Left(int a, int b) {
            return a > 31 ? 0 : (-1 << a) & (b > 30 ? -1 : -1 ^ (-1 << (b + 1)));
        }
        public static int _Right(int a, int b) {
            return b < 32 ? 0 : (a < 32 ? -1 : -1 << (a - 32)) & (b > 62 ? -1 : -1 ^ (-1 << (b - 31)));
        }
        public static bool _Blank(int[] m, int cells) {
            for (int c = 0; c < cells; c++) {
                if ((m[c * 130 + 128] | m[c * 130 + 129]) != 0) {
                    return false;
                }
            }
            return true;
        }
        public static void _Fit(int[] m, int z) {
            int left = -1;
            int right = -1;
            int x0 = OgeBodyOs._First(m[z + 128], m[z + 129]);
            int x1 = OgeBodyOs._Last(m[z + 128], m[z + 129]);
            if (x1 - x0 >= 48) {
                left = -256;
                right = 16777215;
            }
            int a = 0;
            int b = 0;
            int y0 = 64;
            int y1 = -1;
            for (int y = 0; y < 64; y++) {
                int i = z + y * 2;
                if (left != -1) {
                    m[i] = m[i] & left;
                    m[i + 1] = m[i + 1] & right;
                }
                if ((m[i] | m[i + 1]) != 0) {
                    a = a | m[i];
                    b = b | m[i + 1];
                    if (y0 == 64) {
                        y0 = y;
                    }
                    y1 = y;
                }
            }
            x0 = OgeBodyOs._First(a, b);
            x1 = OgeBodyOs._Last(a, b);
            if (y1 < 0 || x1 - x0 < 7 || y1 - y0 < 15) {
                int mid = y1 < 0 ? 32 : (x0 + x1 + 1) >> 1;
                if (y1 < 0) {
                    y1 = 51;
                }
                if (y1 < 15) {
                    y1 = 15;
                }
                mid = mid < 4 ? 4 : mid > 60 ? 60 : mid;
                left = OgeBodyOs._Left(mid - 4, mid + 3);
                right = OgeBodyOs._Right(mid - 4, mid + 3);
                for (int y = y1 - 15; y <= y1; y++) {
                    m[z + y * 2] = m[z + y * 2] | left;
                    m[z + y * 2 + 1] = m[z + y * 2 + 1] | right;
                }
                a = a | left;
                b = b | right;
            }
            m[z + 128] = a;
            m[z + 129] = b;
        }
        public static int _First(int a, int b) {
            return a != 0 ? OgeBodyOs._Low(a) : b != 0 ? 32 + OgeBodyOs._Low(b) : 64;
        }
        public static int _Last(int a, int b) {
            return b != 0 ? 32 + OgeBodyOs._High(b) : a != 0 ? OgeBodyOs._High(a) : -1;
        }
        public static int _High(int v) {
            if (v < 0) {
                return 31;
            }
            int n = 0;
            if (v > 65535) {
                n = 16;
                v = v >> 16;
            }
            if (v > 255) {
                n = n + 8;
                v = v >> 8;
            }
            if (v > 15) {
                n = n + 4;
                v = v >> 4;
            }
            if (v > 3) {
                n = n + 2;
                v = v >> 2;
            }
            return v > 1 ? n + 1 : n;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
