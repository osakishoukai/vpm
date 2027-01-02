
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeCheer
    {
        public static int _CheerSize() {
            return 43;
        }
        public static void _CheerClear(int[] q) {
            q[0] = 0;
            q[1] = 0;
            q[2] = 0;
        }
        public static bool _CheerOffer(int[] q, int who) {
            int donors = q[0];
            int waiting = q[1];
            bool duplicate = false;
            for (int i = 0; i < donors; i++) if (q[3 + i] == who) duplicate = true;
            if (!OgePlay._Offer(waiting, donors, duplicate, 8, 32)) return false;
            q[3 + donors] = who;
            q[35 + waiting] = who;
            q[0] = donors + 1;
            q[1] = waiting + 1;
            return true;
        }
        public static int _CheerTake(int[] q, int frame, bool room) {
            int waiting = q[1];
            if (!OgePlay._Deliver(waiting, frame, q[2], room)) return -1;
            int who = q[35];
            waiting--;
            for (int j = 0; j < waiting; j++) q[35 + j] = q[36 + j];
            q[1] = waiting;
            return who;
        }
        public static void _CheerLanded(int[] q, int frame) {
            q[2] = frame + 360;
        }
        public static bool _CheerSend(bool allow, bool own, bool samePeer, bool sameRun) {
            return allow && !own && samePeer && sameRun;
        }
        public static bool _Notice(float age) {
            return age < 3.5d;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
