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
            if(listeners>0 && speaker && !speaker.mute)speaker.mute=true;
        }
        public void _GiveBack()
        {
            if(listeners<=0)return;
            if(--listeners==0 && speaker)speaker.mute=original;
        }
        private void OnDisable()
        {
            if(listeners>0 && speaker)speaker.mute=original;
        }
        private void OnEnable()
        {
            if(listeners>0 && speaker)speaker.mute=true;
        }
    }
}
