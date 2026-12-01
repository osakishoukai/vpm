using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class DrinkPotLid : UdonSharpBehaviour
    {
        [Tooltip("閉じた場所からの水平の距離(m)がこれより近い所で放すと、閉じる")]
        public float snapRadius = 0.14f;
        [Tooltip("閉じた場所よりこの高さ(m)まで上で放しても、閉じる")]
        public float snapHeight = 0.30f;

        private Vector3 homePos;
        private Quaternion homeRot;

        private void Start()
        {
            homePos = transform.position;
            homeRot = transform.rotation;
        }

        public override void OnDrop()
        {

            SendCustomEventDelayedFrames(nameof(_Settle), 1);
        }

        public void _Settle()
        {
            if (!Networking.IsOwner(gameObject)) return;
            VRCPickup pu = (VRCPickup)GetComponent(typeof(VRCPickup));
            if (pu != null && pu.IsHeld) return;
            Vector3 d = transform.position - homePos;
            float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            if (flat < snapRadius && d.y > -0.10f && d.y < snapHeight) transform.SetPositionAndRotation(homePos, homeRot);
            else transform.rotation = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0f);
        }
    }
}
