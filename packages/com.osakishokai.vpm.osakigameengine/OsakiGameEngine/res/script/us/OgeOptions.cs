using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
namespace com.osakishokai.osakigameengine.us
{
    // 本人だけの設定・画面の置き方(土台の OgeLocalOptions の口)。ゲームごとに違うのは記録の名前だけで、作品の <クラス>Options(雛形 options.cs.txt から生成)が答える
    public abstract class OgeOptions : OgeLocalOptions
    {
        [HideInInspector] public OgePort port;
        protected override OgeGame Game(){return port;}
        // 記録の名前は作品ごと(PlayerData)。助けを使った回は残さない(規則が best を書き換えない)
        protected override string ScoreKey(bool alternate){return Key()+(alternate?".Assist":".Best");}
        protected abstract string Key(); // 作品の記録の頭
        // 得点のほかに残す数(宣言 web.storage)の名前と、_StartGet の中の番号。無い作品は null のまま
        protected virtual string[] KeepKeys(){return null;}
        protected virtual int[] KeepAt(){return null;}
        [System.NonSerialized] public int credits; // クレジットの行の数。Port がつなぐ時に書く
        protected override int BestScore(bool alternate){return (int)OgePlay._BestOf(alternate,port._Kept()[0]);}
        protected override void ImportScores(int regular,int alternate){
            var v=port._Kept();
            if(keepKeys==null){keepKeys=KeepKeys();if(keepKeys!=null){keepAt=KeepAt();saved=new double[keepKeys.Length];}}
            if(keepKeys!=null){
                // 同じゲームの別の台で増えた分を拾うため、毎回読み直す。まだ書いていない変化(今の回で得た物)がある欄はそのまま
                var p=Networking.LocalPlayer;
                for(int i=0;i<keepKeys.Length;i++){
                    if(!OgePlay._Reload(kept,v[keepAt[i]],saved[i]))continue;
                    double d=0;
                    if(PlayerData.TryGetDouble(p,keepKeys[i],out d))v[keepAt[i]]=d;
                    saved[i]=v[keepAt[i]];
                }
                kept=true;
            }
            v[0]=OgePlay._BestMerge(regular,v[0]);
            port._Keep(v);
        }
        // 得点のほかに残す数(宣言 web.storage。Web と同じ物)。最後の値をそのまま残す
        private bool kept;
        private string[] keepKeys;
        private int[] keepAt;
        private double[] saved;
        public void _WriteKeep(){
            if(!kept||!port.own)return;
            var v=port._Kept();
            for(int i=0;i<keepKeys.Length;i++)if(v[keepAt[i]]!=saved[i]){saved[i]=v[keepAt[i]];PlayerData.SetDouble(keepKeys[i],saved[i]);}
        }
        [HideInInspector] public GameObject hintObj;
        [HideInInspector] public RectTransform marker;
        [HideInInspector] public RectTransform[] targets;
        [HideInInspector] public RectTransform photoBtn;
        [HideInInspector] public GameObject invitation;
        private int layoutVersion=-1;
        private CanvasGroup alphaTargets,alphaInvitation,alphaHint;
        private Transform alphaTargetsSrc,alphaInvitationSrc,alphaHintSrc;
        [System.NonSerialized] public bool cursorActive;
        [System.NonSerialized] public Vector2 cursorPos;
        private Transform phonePad;
        private Vector2 exitSpot;
        private Vector3 barHome;
        private bool away,full,manual;
        private Vector3 previousSeat;
        private Transform desktopWindow;
        private void ReturnSeat(){
            if(away){port.deck.chair.stationEnterPlayerLocation.localPosition=previousSeat;away=false;}
        }
        public void _Near(){
            if(device!=2||!port.own||port.deck==null||!port.deck.mine)return;
            ReturnSeat();manual=true;full=false;layoutVersion=-1;
            port._RefreshUi();
        }
        public void _Enlarge(){
            if(device!=2||!mobilePlatform||!port.own||!port.deck.mine||phonePad==null||!OgeMenu._CanEnlarge(port.os,guide.activeSelf))return;
            manual=false;
            if(!away){
                var head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                var direction=phonePad.forward;
                float depth=Vector3.Dot(phonePad.position-head.position,direction);
                float retreat=2.40f-depth;

                if(retreat>.05f&&retreat<2.4f&&!Physics.SphereCast(head.position,.115f,-direction,out RaycastHit obstacle,retreat+.10f,2049,QueryTriggerInteraction.Ignore)){
                    var chair=port.deck.chair.stationEnterPlayerLocation;
                    previousSeat=chair.localPosition;chair.position-=direction*retreat;
                    away=true;
                }else full=true;
            }else full=true;
            layoutVersion=-1;port._RefreshUi();
        }
        private void CloseDisplay(){
            if(port!=null&&port.deck!=null)port.deck._HideView();
        }
        private void SetAlpha(Transform tr,float a,bool ray){
            if(tr==null)return;
            var cg=tr.GetComponent<CanvasGroup>();
            if(cg!=null&&(cg.alpha!=a||cg.blocksRaycasts!=ray)){cg.alpha=a;cg.blocksRaycasts=ray;}
        }
        // 毎コマ同じ透明化を繰り返す所は CanvasGroup を覚えて、変わった時だけ当てる
        private CanvasGroup AlphaGroup(CanvasGroup cg,Transform src,Transform tr){
            if(tr==null)return null;
            if(cg==null||src!=tr)cg=tr.GetComponent<CanvasGroup>();
            return cg;
        }
        private void ApplyAlpha(CanvasGroup cg,float a,bool ray){
            if(cg!=null&&(cg.alpha!=a||cg.blocksRaycasts!=ray)){cg.alpha=a;cg.blocksRaycasts=ray;}
        }
        private void SetDisplay(){
            var host=port.deck;
            var s=port.os;
            // VR のトリガーとデスクトップは画面上の点を直接 OS に渡す。
            if(targets!=null)for(int i=0;i<targets.Length;i++){
                if(targets[i]!=null)targets[i].gameObject.SetActive(false);
            }
            if(photoBtn!=null)photoBtn.gameObject.SetActive(false);
            if(marker!=null)marker.gameObject.SetActive(false);
            if(guide!=null){
                guide.SetActive(OgeMenu._Guide(s));
                OgeBus.PlaceGameRect(guide.GetComponent<RectTransform>(),host.transform.parent,OgeUiLayout.UiRect(7,9,_Kind()));
                SetAlpha(guide.transform,0f,false);
            }
            full=OgeMenu._FullInPlay(s,device==2,full);
            PhoneKeys();
            desktopWindow=host._Present(device,mobilePlatform,host.mine&&!host.probeOpen,device==2&&(manual||!full),null);
            cursorActive=desktopWindow!=null&&device==0;
            if(desktopWindow==null)return;
            // デスクトップは _Hit で当てる。旧 Canvas の別の矩形は使わない。
            foreach(string name in new string[]{"Cursor","Back","MouseCursor","ExitGuide","Pointer"}){
                var old=desktopWindow.Find(name);
                if(old!=null)old.gameObject.SetActive(false);
            }
        }
        public void _DesktopPoint(Vector2 pos,bool inside,bool moved,bool clicked){
            if(device!=0||!PlayingHere()||desktopWindow==null||!desktopWindow.gameObject.activeInHierarchy)return;
            cursorPos=new Vector2((pos.x+OgeBus.GameWidth)*.5f,(OgeBus.GameHeight-pos.y)*.5f);
            int id=port._Hit(cursorPos.x,cursorPos.y);
            if(inside&&moved)port._MenuFocus(id);
            if(inside&&clicked)port._Card(id);
            else if(moved)port._RefreshUi();
        }
        private int alphaLayout=-2;
        // 戻り値は device|(controller?4:0)。呼び手が options の欄を外部読みし直さないため
        // 1 コマの口へ渡す、この台に在る物(_OsKoma の on・dev・hop)
        public int _Has(){return 1|(credits>0?2:0)|(guide!=null&&guide.activeSelf?4:0)|(cursorActive&&_Kind()==0?8:0)|(device==1?64:0);}
        public int _Kind(){return device==0&&controller?3:device;}
        public int _WriteUi(Color[] row,int scene,float elapsed,bool join){
            int boardState=_BoardState();
            bool seated=port._MenuScene(scene,elapsed,join,guide!=null&&guide.activeSelf,cursorActive&&_Kind()==0,device==1,credits>0,_WatchFlags(boardState),(boardState&1)!=0);
            if(!seated)_SyncSurfaces();
            var s=port.os;
            if(port.own&&layoutVersion!=s[29]){
                layoutVersion=s[29];
                SetDisplay();
            }
            OgePanel.WriteMenuRows(row,s,_Kind(),vrJump,cursorPos.x,cursorPos.y);
            WriteNotice(row);
            // 旧 Canvas の透明化は配置が変わった時だけ当てる
            if(alphaLayout!=layoutVersion){
                alphaLayout=layoutVersion;
                if(targets!=null&&targets.Length>0){alphaTargets=AlphaGroup(alphaTargets,alphaTargetsSrc,targets[0].parent);alphaTargetsSrc=targets[0].parent;ApplyAlpha(alphaTargets,0f,false);}
                if(invitation!=null){alphaInvitation=AlphaGroup(alphaInvitation,alphaInvitationSrc,invitation.transform);alphaInvitationSrc=invitation.transform;ApplyAlpha(alphaInvitation,0f,false);}
                if(hintObj!=null){alphaHint=AlphaGroup(alphaHint,alphaHintSrc,hintObj.transform);alphaHintSrc=hintObj.transform;ApplyAlpha(alphaHint,0f,false);}
            }
            return device|(controller?4:0);
        }
        protected override void DeviceChanged(bool changed){
            if(changed){CloseDisplay();ReturnSeat();manual=false;full=device==2;}
            layoutVersion=-1;
        }
        protected override void DeviceOpened(){manual=false;full=device==2;}
        protected override void MethodChanged(){
            if(port!=null&&port.own&&port.deck!=null&&port.deck.mine)
                port._RefreshUi();
            else _PadOff();
        }
        public void _PadOff(){
            if(phonePad!=null){OgeHall._Wide(port.os,0);bar.transform.localPosition=barHome;phonePad.gameObject.SetActive(false);port.deck._StickOff();port.deck._PadDrop();shown=0;}
        }

        public void _OwnerOff(){
            _WriteKeep(); // 台を離れる前に書く(題で使った物を、次に座る別の台が古い値で上書きしないように)
            CloseDisplay();ReturnSeat();manual=false;full=false;layoutVersion=-1;cursorActive=false;
            if(hintObj!=null)hintObj.SetActive(false);
            _PadOff();
        }
        protected override void Arrange(){layoutVersion=-1;port._RefreshUi();}
        public void _Swap(){layoutVersion=-1;} // 指して選ぶ場面が替わった。次に書く時に台と板を置き直す
        private int shown; // 今出している物(OgeEntry._EntryShow)
        private void PhoneKeys(){
            if(phonePad==null){
                phonePad=port.deck.transform.parent.Find("PhonePad");
                if(phonePad!=null)barHome=bar.transform.localPosition;
            }
            if(phonePad==null)return;
            if(device!=2||!port.deck.mine||port.deck.probeOpen){_PadOff();return;}
            int show=OgeEntry._EntryShow(port._Takes(),true);
            int takes=OgeMenu._TakesAs(show),wide=OgeHall._WideKeys(port.os,manual,full,mobilePlatform,away);
            bool live=(takes&1)!=0;
            if(!live)port.deck._StickOff();
            if(show!=shown){shown=show;port.deck._PadDrop();}
            phonePad.Find("Focus").gameObject.SetActive((wide&1)!=0);
            phonePad.Find("Near").gameObject.SetActive((wide&2)!=0);
            OgeHall._Wide(port.os,wide);
            phonePad.Find("Float").gameObject.SetActive((takes&2)!=0);
            foreach(string name in new string[]{"Jump","Pause","Burst","Second"}){var key=phonePad.Find(name);if(key!=null)key.gameObject.SetActive(live);}
            var codeB=phonePad.Find("CodeB");if(codeB!=null)codeB.gameObject.SetActive((takes&64)!=0);
            var codeA=phonePad.Find("CodeA");if(codeA!=null)codeA.gameObject.SetActive((takes&32)!=0);
            _PlaceInputs(phonePad);
            // 指して選ぶ場面のスマホは、絵そのものを触る。スティックは出さない
            var plate=phonePad.Find("Point");
            if(plate!=null)plate.gameObject.SetActive((takes&4)!=0);
            phonePad.gameObject.SetActive(true);
        }
        protected override void ShowGuide(bool headset){if(port!=null)port._RefreshUi();}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
