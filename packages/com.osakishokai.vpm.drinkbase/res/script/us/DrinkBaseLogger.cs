

using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkBaseLogger : UdonSharpBehaviour
    {
        public void Log(string msg)
        {
#if DRNK_DEBUG
            Debug.Log("[DRNK] " + msg);
#endif
        }

        public void LogWarning(string msg)
        {
#if DRNK_DEBUG
            Debug.LogWarning("[DRNK] " + msg);
#endif
        }
    }
}
