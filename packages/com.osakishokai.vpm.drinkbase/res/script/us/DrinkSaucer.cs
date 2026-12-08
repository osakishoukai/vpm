using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.drinkbase.us
{
    // 皿を動かす物(お盆の StickHub = 10000)の後に、載ったカップを動かす
    [DefaultExecutionOrder(10010)]
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkSaucer : UdonSharpBehaviour
    {
        [Tooltip("カップの根を置く高さ(この物の空間)")]
        public float seatY;
        [Tooltip("この半径(m。水平)の内で放したカップが載る")]
        public float reach = 0.07f;

        [System.NonSerialized] public DrinkVessel rider;
        private Vector3 rideLp;
        private Quaternion rideLr = Quaternion.identity;

        public Vector3 SeatPoint() { return transform.TransformPoint(new Vector3(0f, seatY, 0f)); }

        public bool Accepts(Vector3 worldPos, DrinkVessel v)
        {
            if (rider != null && rider != v) return false;
            Vector3 l = transform.InverseTransformPoint(worldPos);
            return l.x * l.x + l.z * l.z <= reach * reach && l.y >= -0.04f && l.y <= 0.12f;
        }

        public void Seat(DrinkVessel v, float yaw)
        {
            if (v == null) return;
            rider = v;
            rideLp = new Vector3(0f, seatY, 0f);
            rideLr = Quaternion.Euler(0f, yaw, 0f);
            Follow();
        }

        public void Unseat(DrinkVessel v)
        {
            if (rider == v) rider = null;
        }

        public override void PostLateUpdate()
        {
            if (rider == null) return;
            if (rider.IsHeld()) return;
            Follow();
        }

        private void Follow()
        {
            Transform t = rider.transform;
            Vector3 p = transform.TransformPoint(rideLp);
            Quaternion r = transform.rotation * rideLr;
            if ((t.position - p).sqrMagnitude > 1e-10f || Quaternion.Angle(t.rotation, r) > 0.01f) t.SetPositionAndRotation(p, r);
        }

        public void RequestRespawn()
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Net_Respawn));
        }

        /// <summary>定常状態に戻す(全員の手元で呼ばれる。vpm.reset から)</summary>
        public void _ToRest() { Net_Respawn(); }

        public void Net_Respawn()
        {
            if (!Networking.IsOwner(gameObject)) return;
            VRCPickup pk = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pk != null && pk.IsHeld) pk.Drop();
            VRCObjectSync os = (VRCObjectSync)GetComponent(typeof(VRCObjectSync));
            if (os != null) os.Respawn();
        }
    }
}
