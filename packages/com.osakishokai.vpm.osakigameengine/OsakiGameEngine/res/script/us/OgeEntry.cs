
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeEntry
    {
        public static int _EntrySize() {
            return 9;
        }
        public static void _EntrySee(int[] p, int raw, bool point) {
            p[7] = p[7] & raw;
            int now = raw & ~p[7];
            int was = p[1];
            p[1] = now;
            p[0] = p[0] | now & ~was & 255;
            int grip = now >> 8 & 3;
            if (grip != 0) {
                p[5] = p[5] | grip | (grip == 3 ? 4 : 0) | (point ? 8 : 0);
                return;
            }
            if (p[5] != 0 && (p[5] & 12) == 0 && !point) p[0] = p[0] | (p[5] & 3) << 5;
            p[5] = 0;
            p[6] = 0;
        }
        public static void _EntryDrop(int[] p, int bits) {
            p[7] = p[7] | p[1] & bits;
            p[0] = p[0] & ~bits;
            p[1] = p[1] & ~bits;
            if ((bits & 768) != 0) {
                p[5] = 0;
                p[6] = 0;
            }
            if ((bits & 15) != 0) {
                p[3] = 0;
                p[4] = 0;
                p[8] = 0;
            }
        }
        public static int _EntryPush(int[] p, float x, float y, float lookX, float lookY) {
            int again = p[0] & p[2];
            int sent = (p[1] & 255 | p[0]) & ~again;
            p[0] = again;
            p[2] = sent;
            int keys = sent & 15;
            int way = keys | OgePlay._StickBits(x, y);
            if ((way & 3) == 3) way = way & 12;
            if ((way & 12) == 12) way = way & 3;
            float fx = (way & 3) == 0 && (keys & 3) != 0 ? 0 : (way & keys & 1) != 0 ? -1 : (way & keys & 2) != 0 ? 1 : x;
            float fy = (way & 12) == 0 && (keys & 12) != 0 ? 0 : (way & keys & 4) != 0 ? 1 : (way & keys & 8) != 0 ? -1 : y;
            float size = OgeEntry._EntryRound(fx, fy);
            p[3] = OgePlay._StickCode(((float)(fx / size)), ((float)(fy / size)), p[3]);
            p[4] = OgePlay._StickCode(lookX, lookY, p[4]);
            bool lift = (way & keys & 4) != 0;
            p[8] = (p[1] & 1024) != 0 ? 0 : lift || (way & 12) != 0 ? OgePlay._StickJump(lift ? 0 : fx, lift ? 1 : fy, p[8], true) : 0;
            int grip = p[1] >> 8 & 3;
            if (grip == 3 && p[6] < 40) p[6] = p[6] + 1;
            return sent & 240 | way | (p[3] != 0 ? p[3] : p[4]) << 8 | (grip == 3 && p[6] >= 40 ? 128 : 0) | ((grip == 1 || grip == 2) && (p[5] & 12) == 0 ? 2048 : 0) | p[8] << 12;
        }
        public static int _EntryShow(int takes, bool phone) {
            if (!phone) return 0;
            return takes & 240 | ((takes & 15) == 0 ? 0 : (takes & 128) != 0 ? 1 : 2);
        }
        public static bool _EntryFlick(int[] p, int show, float x, float y) {
            int way = (show & 2) == 0 ? 0 : OgePlay._Swipe(x, y);
            if (way == 0) return false;
            p[0] = p[0] | (way == 1 ? 4 : way == 2 ? 8 : way == 3 ? 1 : 2);
            return true;
        }
        public static float _EntryRound(float x, float y) {
            float size = ((float)(System.Math.Sqrt(((float)(((float)(x * x)) + ((float)(y * y)))))));
            return size > 1 ? size : 1;
        }
    }
}
