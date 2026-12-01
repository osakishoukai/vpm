using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkIceMaker : UdonSharpBehaviour
    {
        [Tooltip("器を置く所(出し口の真下)")]
        public Transform cupPoint;
        [Tooltip("この半径(m)の内の器に入れる")]
        public float reach = 0.08f;
        [Tooltip("1回で入る量(器いっぱい = 1)")]
        public float amount = 1f;
        [Tooltip("氷の種類(0 = 角氷、1 = クラッシュアイス)")]
        public int kind;
        public AudioSource clickSource;
        public DrinkBaseLogger logger;

        public override void Interact()
        {
            if (clickSource != null) clickSource.Play();
            if (cupPoint == null) return;
            Vector3 p = cupPoint.position;
            Collider[] cols = Physics.OverlapSphere(p, reach, -1, QueryTriggerInteraction.Collide);
            DrinkVessel best = null; float bestD = 1e9f;
            if (cols != null)
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null) continue;
                    DrinkVessel g = cols[i].GetComponentInParent<DrinkVessel>();
                    if (g == null || !g.AcceptsIce()) continue;
                    Vector3 d = g.transform.position - p;
                    float dd = d.x * d.x + d.z * d.z;
                    if (dd < bestD) { bestD = dd; best = g; }
                }
            if (best == null) return;
            best.AddIce(kind, amount);
            if (logger != null) logger.Log("ice maker kind=" + kind + " glass=" + best.name);
        }
    }
}
