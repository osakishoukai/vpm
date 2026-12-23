using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using TMPro;
namespace com.osakishokai.osakigameengine.us
{

    // 最小サイズ・最小+床の下は D-097 で消した: VRChat のメニューが見えずリスポーンできない。地下300m は声が届かないので消した: D-080・D-097)、全員に同じモード(持ち主が決めてイベントで配る、途中参加も同じ)。
    // 台(OgeDeck)は名前 AnchorName で見つけて _Mode() を読む(0.25 秒ごと)。シーンに無ければ、上の席がある台は筐体の上、無い台は床の下(OgeDeck.HideMode)。
    // 同期は家の規約どおり SendCustomNetworkEvent + [NetworkCallable] だけ(同期変数は使わない)。
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class OgeHideMode : UdonSharpBehaviour
    {
        public const string AnchorName="__Ozaq_OGE_HideMode_1";
        public const int Floor=1,Top=3;
        private int mode=Floor;
        private bool sendPending;
        public TextMeshPro label;
        private void Start(){gameObject.name=AnchorName;Show();}
        public int _Mode(){return mode==Top?Top:Floor;}
        public override void Interact(){
            // 決めるのは持ち主だけ。持ち主でなければ持ち主へ頼む(持ち主を奪わない)。
            if(Networking.IsOwner(gameObject)){mode=_Mode()==Top?Floor:Top;Show();Broadcast();}
            else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetHideAsk));
        }
        [NetworkCallable(5)]
        public void NetHideAsk(){
            if(!Networking.IsOwner(gameObject))return;
            mode=_Mode()==Top?Floor:Top;Show();Broadcast();
        }
        [NetworkCallable(5)]
        public void NetHideMode(int m){
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(from,gameObject))return;
            if(m!=Floor&&m!=Top)return;
            mode=m;Show();
        }
        // 途中参加: 持ち主が今の値を送り直す(イベントは過去分が届かない)。
        public override void OnPlayerJoined(VRCPlayerApi p){
            if(Utilities.IsValid(p)&&!p.isLocal&&Networking.IsOwner(gameObject))
                SendCustomEventDelayedSeconds(nameof(_ResyncHide),2.5f);
        }
        public void _ResyncHide(){if(Networking.IsOwner(gameObject))Broadcast();}
        // 持ち主が替わったら、新しい持ち主が自分の持っている値を配り直す(古い値を残さない)。
        public override void OnOwnershipTransferred(VRCPlayerApi p){
            if(Utilities.IsValid(p)&&p.isLocal)Broadcast();
        }
        private void Broadcast(){
            if(Networking.IsClogged){
                if(!sendPending){sendPending=true;SendCustomEventDelayedSeconds(nameof(_RetryHide),0.25f);}
                return;
            }
            sendPending=false;
            SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetHideMode),_Mode());
        }
        public void _RetryHide(){sendPending=false;if(Networking.IsOwner(gameObject))Broadcast();}
        public static string Name(int m){
            if(m==Top)return "3 筐体の上に座る";
            return "1 床の下 約2m";
        }
        private void Show(){if(label!=null)label.text="[開発用] 体の置き方\n"+Name(_Mode())+"\n(押すと次へ)";}
    }
}
