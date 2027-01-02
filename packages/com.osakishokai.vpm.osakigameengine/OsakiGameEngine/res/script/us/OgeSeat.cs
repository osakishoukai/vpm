using UdonSharp;
using VRC.SDKBase;
namespace com.osakishokai.osakigameengine.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeSeat : UdonSharpBehaviour
    {
        public OgeDeck cabinet;
        public override void OnStationEntered(VRCPlayerApi player){cabinet._Seated(player,gameObject);}
        public override void OnStationExited(VRCPlayerApi player){cabinet._Left(player,gameObject);}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
