
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class IceDrinkReset : UdonSharpBehaviour
    {
        public DrinkVessel[] glasses;
        [Tooltip("押した時にすること: 0 = 全部戻す、1 = 全部に氷を入れる、2 = 全部に飲み物を入れる(試験で全部の器を一度に見る)")]
        public int action;
        [Tooltip("元の場所へ戻す物(瓶・スコップ。各持ち主が戻す)")]
        public UdonSharpBehaviour[] respawn;
        public AudioSource clickSource;
        public DrinkBaseLogger logger;

        public void Net_IceAll()
        {
            if (glasses == null) return;
            for (int i = 0; i < glasses.Length; i++) if (glasses[i] != null) glasses[i].LocalIce();
            if (logger != null) logger.Log("ice all n=" + glasses.Length);
        }

        public void Net_FillAll()
        {
            if (glasses == null) return;
            for (int i = 0; i < glasses.Length; i++) if (glasses[i] != null) glasses[i].Net_Fill();
            if (logger != null) logger.Log("fill all n=" + glasses.Length);
        }

        public override void Interact()
        {
            if (clickSource != null) clickSource.Play();
            if (glasses == null) return;
            if (action == 1 || action == 2)
            {

                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, action == 1 ? nameof(Net_IceAll) : nameof(Net_FillAll));
                return;
            }
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(Net_ResetAll));
        }

        public void Net_ResetAll()
        {
            for (int i = 0; i < glasses.Length; i++) if (glasses[i] != null) glasses[i].Net_Reset();
            if (respawn != null)
                for (int i = 0; i < respawn.Length; i++)
                    if (respawn[i] != null) respawn[i].SendCustomEvent("Net_Respawn");
            if (logger != null) logger.Log("reset all=" + glasses.Length);
        }
    }
}
