using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    // 本人だけの封筒。VRCPlayerObject なので 1 人に 1 つでき、持ち主はその人(SetOwner は要らない)。
    // 判定役が「この人の物」の持ち主(Owner)へ送れば、その人の端末にだけ手札が届く。
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class OgeBoardSeat : UdonSharpBehaviour
    {
        public OgeBoard board;

        public void _Send(int version,int seat,int[] bits)
        {
            SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Envelope),version,seat,bits);
        }

        [NetworkCallable(12)]
        public void Envelope(int version,int seat,int[] bits)
        {
            if(!NetworkCalling.InNetworkCall||!Networking.IsOwner(gameObject)||bits==null||bits.Length!=9)return;
            board._Envelope(NetworkCalling.CallingPlayer,version,seat,bits);
        }
    }
}
