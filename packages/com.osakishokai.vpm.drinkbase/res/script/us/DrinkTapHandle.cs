using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkTapHandle : UdonSharpBehaviour
    {
        public DrinkTap tap;
        [Tooltip("泡の取っ手(奥へ倒す)")]
        public bool foam;

        public override void Interact() { if (tap != null) tap.Press(foam); }
    }
}
