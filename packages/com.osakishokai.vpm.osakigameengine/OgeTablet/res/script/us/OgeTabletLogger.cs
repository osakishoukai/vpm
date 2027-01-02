

using UdonSharp;
using UnityEngine;

namespace com.osakishokai.ogetablet.us
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeTabletLogger : UdonSharpBehaviour
    {
        public void Log(string msg)
        {
#if OGTB_DEBUG
            Debug.Log("[OGTB] " + msg);
#endif
        }

        public void LogWarning(string msg)
        {
#if OGTB_DEBUG
            Debug.LogWarning("[OGTB] " + msg);
#endif
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
