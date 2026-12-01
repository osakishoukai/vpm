using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkSoupPot : UdonSharpBehaviour
    {
        [Tooltip("DrinkTable の飲み物の番号")]
        public int drinkId;
        [Tooltip("蓋(持てる物)。初めの場所 = 閉じた場所")]
        public Transform lid;
        [Tooltip("蓋が閉じた場所からこの距離(m)より離れたら、開いていると見る")]
        public float openDistance = 0.06f;

        private Vector3 lidHome;
        private bool started;

        private void Start() { Init(); }

        private void Init()
        {
            if (started) return;
            started = true;
            if (lid != null) lidHome = transform.InverseTransformPoint(lid.position);
        }

        public bool IsOpen()
        {
            Init();
            if (lid == null) return true;
            return (transform.InverseTransformPoint(lid.position) - lidHome).magnitude * transform.lossyScale.y > openDistance;
        }

        public void Net_Respawn()
        {
            if (lid == null || !Networking.IsOwner(lid.gameObject)) return;
            VRCPickup pk = (VRCPickup)lid.GetComponent(typeof(VRCPickup));
            if (pk != null && pk.IsHeld) pk.Drop();
            VRCObjectSync os = (VRCObjectSync)lid.GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }
    }
}
