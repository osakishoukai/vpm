using UnityEngine;
using UdonSharp;

namespace com.osakishokai.osakigameengine.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeWorldMute : UdonSharpBehaviour
    {
        public AudioSource speaker;
        [System.NonSerialized] public int listeners;
        private bool original;
        public void _Take()
        {
            if(!speaker)return;
            if(listeners++==0)original=speaker.mute;
            if(!speaker.mute)speaker.mute=true;
        }

        private void LateUpdate()
        {
            if(listeners>0)Hold();
        }
        // 消している間に誰かが消音を解いた(プレイヤーが鳴らし始めた・別の版の台の消音係が先に返した)なら、返す時は鳴らす。
        // 初めに見た消音をそのまま戻すと、ワールドの曲が消えたままになる
        private void Hold()
        {
            if(!speaker || speaker.mute)return;
            original=false;
            speaker.mute=true;
        }
        public void _GiveBack()
        {
            if(listeners<=0)return;
            Hold();
            if(--listeners==0 && speaker)speaker.mute=original;
        }
        private void OnDisable()
        {
            if(listeners>0 && speaker){Hold();speaker.mute=original;}
        }
        private void OnEnable()
        {
            if(listeners>0 && speaker){original=speaker.mute;speaker.mute=true;}
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
