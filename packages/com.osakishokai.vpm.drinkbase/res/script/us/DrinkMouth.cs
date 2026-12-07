using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkMouth : UdonSharpBehaviour
    {
        public DrinkVessel vessel;

        // 注ぐ滴(粒の衝突)はトリガーをすり抜け、ひしゃく等は層 17 の口だけを探す。口の作りが違っていても注げるようにそろえる
        private void Start()
        {
            gameObject.layer = 17;
            Collider[] cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null) cols[i].isTrigger = false;
        }

        private void OnParticleCollision(GameObject other)
        {
            if (vessel == null || other == null) return;
            DrinkPourer p = other.GetComponent<DrinkPourer>();
            if (p == null || p == vessel.pourPourer) return;
            vessel.ReceivePourHeat(p.drinkId, p.rate * Time.deltaTime, p.topOnly, p.HeatOf());
        }
    }
}
