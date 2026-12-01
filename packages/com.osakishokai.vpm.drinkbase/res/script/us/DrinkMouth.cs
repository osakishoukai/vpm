using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkMouth : UdonSharpBehaviour
    {
        public DrinkVessel vessel;

        private void OnParticleCollision(GameObject other)
        {
            if (vessel == null || other == null) return;
            DrinkPourer p = other.GetComponent<DrinkPourer>();
            if (p == null || p == vessel.pourPourer) return;
            vessel.ReceivePourHeat(p.drinkId, p.rate * Time.deltaTime, p.topOnly, p.HeatOf());
        }
    }
}
