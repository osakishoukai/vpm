

using UdonSharp;
using UnityEngine;

namespace com.osakishokai.osakigameengine.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OsakiGameEngineLogger : UdonSharpBehaviour
    {
        // 部品をつながずに書く口。Android の VRChat は警告以上しか logcat に出さないので警告で出す
        public static void Warn(string msg)
        {
#if OGE_DEBUG
            Debug.LogWarning("[OGE] " + msg);
#endif
        }

        // 開発の版か。重い記録は、組み立てる前にこれを見る(購入者の手元では何も組み立てない)
        public static bool On()
        {
#if OGE_DEBUG
            return true;
#else
            return false;
#endif
        }

        // 回の記録の 1 行。時刻(0.1 秒)を足し、数の列は base64 で書く
        public static void Trace(string head, double[] v)
        {
#if OGE_DEBUG
            var bytes = new byte[v.Length * 8];
            System.Buffer.BlockCopy(v, 0, bytes, 0, bytes.Length);
            Debug.LogWarning("[OGE] rec " + head + " " + System.DateTime.Now.ToString("HH:mm:ss.f") + " ." + System.Convert.ToBase64String(bytes));
#endif
        }

        public static void Trace(string head, int[] v, int a, int an, int b, int bn)
        {
#if OGE_DEBUG
            var one = new byte[an * 4];
            var two = new byte[bn * 4];
            System.Buffer.BlockCopy(v, a * 4, one, 0, one.Length);
            System.Buffer.BlockCopy(v, b * 4, two, 0, two.Length);
            Debug.LogWarning("[OGE] rec " + head + " " + System.DateTime.Now.ToString("HH:mm:ss.f") + " ." + System.Convert.ToBase64String(one) + " ." + System.Convert.ToBase64String(two));
#endif
        }

        public void Log(string msg)
        {
#if OGE_DEBUG
            Debug.Log("[OGE] " + msg);
#endif
        }

        public void LogWarning(string msg)
        {
#if OGE_DEBUG
            Debug.LogWarning("[OGE] " + msg);
#endif
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
