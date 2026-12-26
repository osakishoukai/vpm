
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeBodyOs
    {
        public static int _Work() {
            return 40;
        }
        public static int _Form() {
            return 8320;
        }
        public static int _Room() {
            return 2004;
        }
        public static int _Chunk() {
            return 160;
        }
        public static int _Parts(int size) {
            return ((int)((size + 159) / 160));
        }
        public static int _All(int size) {
            return (1 << OgeBodyOs._Parts(size)) - 1;
        }
        public static bool _Fits(int part, int size, int count) {
            return size > 0 && size <= 2004 && part >= 0 && part < OgeBodyOs._Parts(size) && count == (part + 1 < OgeBodyOs._Parts(size) ? 160 : size - part * 160);
        }
        public static int _Flag(int id) {
            return id << 4;
        }
        public static int _FlagId(int flag) {
            return (flag >> 4) & 268435455;
        }
        public static int _FootRow(float line) {
            int y = ((int)(line * 64.0f + 0.5f));
            return y < 33 || y > 64 ? 52 : y;
        }
        public static float _Foot(int[] d) {
            return ((float)(((d[0] >> 7) & 127) / 64.0f));
        }
        public static int _Cells(int[] d) {
            int n = d[0] & 127;
            return n > 64 ? 64 : n;
        }
        public static void _Put(int[] w, int[] d, int v, int n) {
            int i = w[0] >> 5;
            int s = w[0] & 31;
            d[i] = s == 0 ? v : (d[i] & (-1 ^ (-1 << s))) | (v << s);
            if (s + n > 32) {
                d[i + 1] = v >> (32 - s);
            }
            w[0] = w[0] + n;
        }
        public static int _Get(int[] w, int[] d, int size, int n) {
            int i = w[0] >> 5;
            int s = w[0] & 31;
            w[0] = w[0] + n;
            if (i >= size) {
                return 0;
            }
            int v = d[i] >> s;
            if (s > 0) {
                v = v & (-1 ^ (-1 << (32 - s)));
            }
            if (s + n > 32 && i + 1 < size) {
                v = v | (d[i + 1] << (32 - s));
            }
            return v & (-1 ^ (-1 << n));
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
        public static void _PackStart(int[] w, int[] d, int cells, int footRow) {
            d[0] = cells | (footRow << 7);
            w[0] = 32;
            w[1] = 0;
        }
        public static bool _PackCell(int[] w, int[] m, int[] d) {
            if (w[1] >= OgeBodyOs._Cells(d)) {
                return true;
            }
            int z = w[1] * 130;
            int from = w[0];
            OgeBodyOs._Fit(m, z);
            for (int level = 0; level < 4; level++) {
                w[0] = from;
                w[3] = 0;
                for (int y = 0; y < 64; y++) {
                    OgeBodyOs._PackRow(w, m, d, z + y * 2, level);
                }
                if (w[0] - from <= 1000) {
                    break;
                }
            }
            w[1] = w[1] + 1;
            return w[1] >= OgeBodyOs._Cells(d);
        }
        public static int _Size(int[] w) {
            return (w[0] + 31) >> 5;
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
            }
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
        public static void _PackRow(int[] w, int[] m, int[] d, int i, int level) {
            int a = m[i];
            int b = m[i + 1];
            if (level == 3) {
                int pair = (i % 130) % 4 == 0 ? i + 2 : i - 2;
                a = a | m[pair];
                b = b | m[pair + 1];
            }
            int n = 0;
            int t = a ^ (a << 1);
            for (int half = 0; half < 2; half++) {
                for (int c = 0; t != 0; c++) {
                    int e = half * 32 + OgeBodyOs._Low(t);
                    t = t & (t - 1);
                    if (n >= 16) {
                        w[3 + n] = e;
                    } else {
                        w[4 + n] = e;
                        n = n + 1;
                    }
                }
                t = b ^ ((b << 1) | (a < 0 ? 1 : 0));
            }
            if (n % 2 == 1) {
                w[4 + n] = 64;
                n = n + 1;
            } else if (b < 0) {
                w[3 + n] = 64;
            }
            int most = level == 0 ? 14 : level == 1 ? 8 : level == 2 ? 4 : 2;
            for (int c = 0; n > most; c++) {
                int at = 1;
                for (int k = 3; k < n - 1; k += 2) {
                    if (w[5 + k] - w[4 + k] < w[5 + at] - w[4 + at]) {
                        at = k;
                    }
                }
                for (int k = at; k < n - 2; k++) {
                    w[4 + k] = w[6 + k];
                }
                n = n - 2;
            }
            w[2] = n;
            int cost = 1;
            bool still = n == w[3];
            if (still) {
                for (int k = 0; k < n; k++) {
                    int v = w[4 + k] - w[20 + k];
                    cost = cost + (v == 0 ? 1 : v == 1 || v == -1 ? 3 : v > -6 && v < 6 ? 6 : 9);
                }
                if (cost == n + 1) {
                    OgeBodyOs._Put(w, d, 0, cost);
                    return;
                }
            }
            if (still && cost <= 4 + n * 6) {
                OgeBodyOs._Put(w, d, 0, 1);
                for (int k = 0; k < n; k++) {
                    int v = w[4 + k] - w[20 + k];
                    if (v == 0) {
                        OgeBodyOs._Put(w, d, 0, 1);
                    } else if (v == 1 || v == -1) {
                        OgeBodyOs._Put(w, d, v > 0 ? 1 : 5, 3);
                    } else if (v > -6 && v < 6) {
                        OgeBodyOs._Put(w, d, 3 + (v > 0 ? 0 : 8) + ((v > 0 ? v : 0 - v) - 2) * 16, 6);
                    } else {
                        OgeBodyOs._Put(w, d, 7 + (w[4 + k] - k % 2) * 8, 9);
                    }
                }
            } else {
                OgeBodyOs._Put(w, d, 1 + n, 4);
                for (int k = 0; k < n; k++) {
                    OgeBodyOs._Put(w, d, w[4 + k] - k % 2, 6);
                }
            }
            w[3] = n;
            for (int k = 0; k < n; k++) {
                w[20 + k] = w[4 + k];
            }
        }
        public static int _Id(int[] d, int size) {
            int a = size;
            int b = 1;
            for (int i = 0; i < size; i++) {
                a = (a * 101 + (d[i] & 65535)) % 16381;
                b = (b * 113 + ((d[i] >> 16) & 65535)) % 16369;
            }
            return a * 16384 + b + 1;
        }
        public static void _OpenStart(int[] w) {
            w[0] = 32;
            w[1] = 0;
        }
        public static bool _OpenCell(int[] w, int[] d, int size, int[] m) {
            if (w[1] >= OgeBodyOs._Cells(d)) {
                return true;
            }
            int z = w[1] * 130;
            int n = 0;
            int a = 0;
            int b = 0;
            int allA = 0;
            int allB = 0;
            for (int y = 0; y < 64; y++) {
                bool moved = false;
                if (OgeBodyOs._Get(w, d, size, 1) != 0) {
                    n = OgeBodyOs._Get(w, d, size, 3) * 2;
                    if (n > 14) {
                        n = 14;
                    }
                    for (int k = 0; k < n; k++) {
                        w[20 + k] = OgeBodyOs._Get(w, d, size, 6) + k % 2;
                    }
                    moved = true;
                } else {
                    for (int k = 0; k < n; k++) {
                        if (OgeBodyOs._Get(w, d, size, 1) == 0) {
                            continue;
                        }
                        moved = true;
                        if (OgeBodyOs._Get(w, d, size, 1) == 0) {
                            w[20 + k] = w[20 + k] + (OgeBodyOs._Get(w, d, size, 1) == 0 ? 1 : -1);
                        } else if (OgeBodyOs._Get(w, d, size, 1) == 0) {
                            int v = OgeBodyOs._Get(w, d, size, 3);
                            w[20 + k] = w[20 + k] + ((v & 1) == 0 ? 2 + (v >> 1) : -2 - (v >> 1));
                        } else {
                            w[20 + k] = OgeBodyOs._Get(w, d, size, 6) + k % 2;
                        }
                    }
                }
                if (moved) {
                    a = 0;
                    b = 0;
                    for (int k = 0; k < n; k += 2) {
                        int p = w[20 + k];
                        int q = w[21 + k] - 1;
                        if (p < 0 || q > 63 || p > q) {
                            continue;
                        }
                        a = a | OgeBodyOs._Left(p, q);
                        b = b | OgeBodyOs._Right(p, q);
                    }
                    allA = allA | a;
                    allB = allB | b;
                }
                m[z + y * 2] = a;
                m[z + y * 2 + 1] = b;
            }
            m[z + 128] = allA;
            m[z + 129] = allB;
            w[1] = w[1] + 1;
            return w[1] >= OgeBodyOs._Cells(d);
        }
    }
}
