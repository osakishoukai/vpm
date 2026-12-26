using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)] // ネットワークイベント(NetAsk・NetHolder・NetFree)を送受するため None は不可(VRChat 公式: None では SendCustomNetworkEvent が働かない)
    public class OgeDeck : OgeTouchBoard
    {

        // 差し込んだゲーム(土台の口 OgeGame)。
        [HideInInspector,UnityEngine.Serialization.FormerlySerializedAs("star")] public OgeGame game;
        // 記念撮影と直近結果のログ(OGE 標準)。
        [HideInInspector] public OgePhotoBoard photoBoard;
        private OgeLocalOptions opts;
        private bool held;
        public void _Transition(){if(game!=null)OgeMenu._Enter(game.os,OgePlay._Delay());}
        public void _ApplyScene(int value,bool show){
            topRetry=OgePlay._SeatAgain(topRetry,mode,value);
            mode=value;
            if(menu.activeSelf!=show)menu.SetActive(show);
        }
        public OgeBus bus;
        public AvatarRecorder rec;
        public AvrcLoading loading;
        private int shownPose;
        public VRCStation station;
        public BoxCollider entry;
        public VRCStation chair;
        // 体の隠し方のモードごとの席。[0]=床の下(chair と同じ) [1]=使わない [2..]=筐体の上に座る。

        // 目の高さは 0.2m より下げない。
        public VRCStation[] chairs;
        // 筐体の上に座る時の腰の骨の行き先。
        public Transform topSpot;

        [HideInInspector] public Vector3[] topSpots=new Vector3[0];
        [HideInInspector] public Vector3 topEdge;
        public const int TopFirst=2;
        // 帯の幅(隣の帯と 1.25 倍)と、座る点を決める目の高さ。
        public const float TopStep=1.25f,TopEye=.2236f;
        // 座った本人の端末だけ: 今の帯・測り直しの回数・次に測る時刻。帯は同じアバターの間は覚えておく。
        private int topBin=-1,topTries;
        private int topWait;
        private int topRetry; // 天板へ動かない体を座り直させた回数(続けて動かなかった数。動いた・新しく座った・アバターか体の大きさが替わったら 0 から。題へ戻ったら _SeatAgain)
        private int bodyWas,bodyAway,bodyTimes; // 見える体の置き場(0 = 読めない)・天板に居ない回数・頼まれて座り直した回数
        private bool bodyAsked;
        private float topFitAt,topLastEye;
        private OgeHideMode hide;
        private float nextHide,hideSearch;
        private int hideApplied,seatMode=1;
        private bool reseat;
        private int HideMode(){
            if(!Utilities.IsValid(hide)&&Time.unscaledTime>=hideSearch){
                hideSearch=Time.unscaledTime+2f;
                var g=GameObject.Find(OgeHideMode.AnchorName);
                if(g!=null)hide=g.GetComponent<OgeHideMode>();
            }
            if(Utilities.IsValid(hide))return hide._Mode();
            return TopCount()>0?OgeHideMode.Top:OgeHideMode.Floor;
        }
        private int TopCount(){return chairs==null||topSpot==null?0:Mathf.Max(0,chairs.Length-TopFirst);}
        // 初めに座る帯は下から 4 つめ(h=0.64)。いちばん脚の長い帯は、席の並びの頭に足した
        private int TopBin(){return Mathf.Clamp(topBin<0?TopCount()-4:topBin,0,Mathf.Max(0,TopCount()-1));}
        private Vector3 TopGoal(){
            int i=TopBin();
            return topSpots!=null&&i<topSpots.Length?transform.parent.TransformPoint(topSpots[i]):topSpot.position;
        }
        private int ChairIndex(int m){
            if(m==OgeHideMode.Top&&TopCount()>0)return TopFirst+TopBin();
            return 0;
        }
        private VRCStation Chair(int m){
            int i=ChairIndex(m);
            if(chairs==null||chairs.Length<=i||chairs[i]==null)return chair;
            return chairs[i];
        }
        // モードが変わった(全員の端末)。座っている本人は、席を替えて座り直す(視点は席のまま。タイトルへは戻さない)。
        public void _HideModeChanged(){
            int m=hideApplied;
            if(!mine||!sitting||capture||changing||leaving||recapturing)return;
            if(Chair(m)==Chair(seatMode)){seatMode=m;return;}
            topTries=0;topRetry=0;
            Away();
            SendCustomEventDelayedFrames(nameof(_Sit),2);
        }
        // 手に持つ盤(宣言 held のあるゲームだけ。無ければ null で、下の口は何もしない)
        [HideInInspector] public OgeHeld board;
        private bool standing; // 盤を握って、座らずに遊んでいる
        public bool _Standing(){return mine&&standing;}
        public bool _AtSeat(){return occupied!=null||expected!=null;}
        // 握った人が遊ぶ人になる。席・体の撮影・目の高さは使わない。持ち主の決め方は座る時と同じ(NetAsk)
        public void _HeldEnter()
        {
            var p=Networking.LocalPlayer;
            if(game==null||mine||expected!=null||leaving||!Utilities.IsValid(p))return;
            if(player>=0&&player!=p.playerId||!OgeClaim._Open(claim,p.playerId))return;
            if(photoBoard!=null){
                if(photoBoard._IsShowing())photoBoard._DismissCard();
                photoBoard._CloseList();
            }
            standing=true;sitting=false;recapturing=false;cushion.enabled=false;
            Ask(OgeClaim._Sit(claim,claimT,p.playerId,Time.time),0);
            photo=rec._TryCached(player)||(cached&&rec.capPid==player&&rec.capSession!=0);
            SendCustomEventDelayedFrames(nameof(_HeldReady),1);
        }
        public void _HeldReady()
        {
            if(!mine||!standing||sitting)return;
            if(!claimed){WaitClaim(nameof(_HeldReady));return;}
            sitting=true;pointing=true;
            SeatMark(true);
            exitHint.SetActive(true);
            game._Claim();game._Publish();
            _Menu();
        }
        // Use: 遊びの間は休み。題は始める、休みは続き、結果はもう一度(どの札かは OgePlay が決める)
        public void _HeldUse()
        {
            if(!_Standing()||!sitting)return;
            if(OgePlay._Game(mode))touchMenu=true;
            else if(OgePlay._Primary(mode)==0)_Retry();
            else _Point();
        }
        public void _HeldGrip(bool on){if(opts!=null)opts._Holding(on);}
        public void _HeldDrop(){if(_Standing()&&sitting&&OgePlay._Game(mode))touchMenu=true;}
        public BoxCollider cushion;
        public Transform handle;
        public Transform jumpKey;
        public Transform confirmKey;
        public Transform backKey;
        private bool changing;
        [System.NonSerialized] public bool sitting;
        private bool leaving;
        private bool recapturing;
        private bool recapturePending;
        // 先頭から recordingCount 人だけが今回の NetBegin に間に合った。離席しても未受取の人は残す。
        private int[] waitingIds=new int[100];
        private int waitingCount;
        private int recordingCount;
        private bool cachedBeforeJoin;
        private float nextRecaptureAt;
        private float keyUntil;
        private float confirmUntil;
        public GameObject menu;
        public AudioSource music;
        public AudioSource voice;
        public int[] levels = {1,1,1,1,1};
        [System.NonSerialized] public int mode;
        [System.NonSerialized] public int best;
        [System.NonSerialized] public bool mine;
        [System.NonSerialized] public bool probeOpen;
        [System.NonSerialized] public bool photo;
        [System.NonSerialized] public float axisX;
        [System.NonSerialized] public float axisY;
        [System.NonSerialized] public int select;
        [System.NonSerialized] public bool actionA;
        [System.NonSerialized] public bool actionB;
        private float horizontal;
        private float vertical;
        private float lookX,lookY;
        private bool triggerA;
        private bool triggerB;
        private bool jump;
        // 押しのまとめは OgePress。配列の中身と番号の意味もそこ
        private int[] press=new int[OgePress._PressSize()];
        private int[] enter=new int[OgeEntry._EntrySize()]; // 押しの入口(OgeEntry)の状態
        private float[] pressT=new float[OgePress._PressTimes()];
        private float forget;
        private bool capture;
        private bool cached;
        private float beganCapture;
        // 1つの筐体は同時に1人。持ち主(Owner)が先に届いた1人を holder にし、全員へ知らせる。
        // 負けた人は座らず外へ出る。撮影は持ち主になってから始める(録画の部品を2人で取り合わない)。
        // 札の決まりは OgeClaim。始まりの値は _Init と同じ(Start の前に知らせが来ても空席に見える)
        private int[] claim={-1,-1,-1,0,0};
        private float[] claimT=new float[OgeClaim._TimeSize()];
        private int player{get{return OgeClaim._Player(claim);}}
        private bool claimed{get{return OgeClaim._Claimed(claim);}}
        // 席の持ち主(playerId)。出口がイベントの送り主を確かめるのに使う。
        public int _Holder(){return OgeClaim._Holder(claim);}
        // 見る端末: 遊ぶ人(who)の便りが届くたびに出口が呼ぶ。真なら、その人を見てよい
        public bool _HeardFrom(int who){
            int was=player;
            bool ok=OgeClaim._HeardFrom(claim,claimT,who,Time.time);
            if(player!=was&&rec!=null)rec._TryCached(player);
            return ok;
        }
        // 札の頼み(足し算の印)を小さい番号から順にする。送ると自分にもすぐ届いてここへ戻る事があるので、4 から先は 1 つだけ
        private void Ask(int ask,int who){
            Mine();
            if((ask&1)!=0)Release();
            if((ask&2)!=0){OgeClaim._Sitter(claim,who);if(rec!=null)rec._TryCached(who);}
            if((ask&4)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetAsk));
            else if((ask&8)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree));
            else if((ask&16)!=0)_LeaveSeat();
            else if((ask&32)!=0)_Busy();
            else if((ask&64)!=0)_ShareHolder();
            else if((ask&128)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetCheckSeat));
        }
        // mine はほかの部品も読むので、札の写しとして残す。書くのはここだけ
        private void Mine(){mine=OgeClaim._Mine(claim);}
        private float seatDeadline,nextSeatCheck;
        private GameObject occupied;
        private VRCStation expected,localSeat;
        private bool pointing;
        private bool touchMenu,touchBurst,touchA;
        private bool desktopClick,desktopAimValid;
        private Vector2 desktopAim;
        private float desktopYaw,desktopPitch;
        // 画面端で即座に飽和させ、画面外まで振った直後でも逆方向へ動かした最初のフレームから戻す。
        public Vector2 _StepDesktopAim(Vector3 origin,Vector3 dir){
            float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            float pitch=Mathf.Asin(Mathf.Clamp(dir.y,-1f,1f))*Mathf.Rad2Deg;
            if(!desktopAimValid){
                desktopYaw=yaw;desktopPitch=pitch;
                Vector2 init=Vector2.zero;
                if(dir.z>.05f){
                    float dist=(OgeBus.ScreenZ-origin.z)/dir.z;
                    if(dist>0f&&dist<5f){
                        Vector3 hit=origin+dir*dist;
                        init=new Vector2(
                            Mathf.Clamp(hit.x/OgeBus.ScreenPixelScale,-960f,960f),
                            Mathf.Clamp((hit.y-OgeBus.ScreenCenterY)/OgeBus.ScreenPixelScale,-540f,540f));
                    }
                }
                return init;
            }
            float dYaw=Mathf.Abs(pitch)>88f?0f:Mathf.DeltaAngle(desktopYaw,yaw);
            float dPitch=pitch-desktopPitch;
            desktopYaw=yaw;desktopPitch=pitch;
            return new Vector2(
                Mathf.Clamp(desktopAim.x+dYaw*30f,-960f,960f),
                Mathf.Clamp(desktopAim.y+dPitch*30f,-540f,540f));
        }
        protected override bool PhoneGame(){return game!=null&&mine&&sitting&&OgePlay._Game(mode)&&opts.device==2;}
        protected override void BoardJump(){jump=true;}
        protected override void BoardLost(){touchMenu=true;}
        protected override void BoardDevice(int inputCode){if(opts!=null)opts._Method(inputCode);}
        protected override void BoardPoint(){}
        protected override void BoardCover(){if(Utilities.IsValid(audioHub))audioHub._ChooseView();}
        public void _TouchAssist(){
            if(game!=null&&mine&&OgePlay._Title(mode)&&!capture&&opts.device==2){PickKey("Auto");select=3;pointing=false;}
        }
        public void _TouchMenu(){if(game!=null&&mine&&(OgePlay._Game(mode)||capture)&&opts.device==2)touchMenu=true;}
        // A と B を別に使うゲームの、スマホの 2 つ目のボタン(A)。今までのボタン(_TouchBurst)は B になる
        public void _TouchA(){if(game!=null&&mine&&OgePlay._Game(mode)&&game._ABWanted()&&opts.device==2)touchA=true;}
        public void _TouchBurst(){if(game!=null&&mine&&(OgePlay._Burst(mode,game._TapWanted()))&&opts.device==2)touchBurst=true;}
        public void _Reserve(){if(game!=null&&mine){pointing=true;jump=false;select=0;}}

        // ---- 指して選ぶ(規則に _PointNo を書いたゲームだけ)。どの入口も画面 960×540 の点にして渡すだけ。当たり判定は置かない ----
        // デスクトップ = メニューと同じ視線の印、VR = 押した手の線と画面の面、スマホ = 絵の上の透明な板(OgeTouchBoard の _PointOn)
        private bool pointLeft,pointDown;
        private bool PointGame(){return game!=null&&mine&&sitting&&!leaving&&!capture&&!standing&&OgePlay._Game(mode)&&game._PointWanted();}
        private bool PointRay(bool left,out Vector2 at)
        {
            at=new Vector2(-1f,-1f);
            var hand=Networking.LocalPlayer.GetTrackingData(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
            if(hand.position==Vector3.zero)return false;
            Vector3 o=transform.parent.InverseTransformPoint(hand.position),d=transform.parent.InverseTransformDirection(hand.rotation*Vector3.forward);
            if(Mathf.Abs(d.z)<=.001f)return false;
            float far=(OgeBus.ScreenZ-o.z)/d.z;
            if(far<=0f)return false;
            o+=d*far;
            at=new Vector2(o.x/OgeBus.GameUnitM+OgeBus.GameWidth*.5f,(OgeBus.ScreenCenterY-o.y)/OgeBus.GameUnitM+OgeBus.GameHeight*.5f);
            return at.x>=0f&&at.x<OgeBus.GameWidth&&at.y>=0f&&at.y<OgeBus.GameHeight;
        }
        private Vector2 PointSpot()
        {
            if(opts.device==0)return new Vector2((desktopAim.x+OgeBus.GameWidth)*.5f,(OgeBus.GameHeight-desktopAim.y)*.5f);
            Vector2 at;
            if(!PointRay(pointLeft,out at)&&!pointDown){Vector2 other;if(PointRay(!pointLeft,out other)){pointLeft=!pointLeft;return other;}}
            return at;
        }
        private void PointUse(bool down,bool left)
        {
            if(down)pointLeft=left;
            else if(!pointDown||left!=pointLeft)return; // 押していない手・取り消した後の「離した」は渡さない
            pointDown=down;
            var at=PointSpot();
            game._PointAt(at.x,at.y,down?1:2,false);
        }
        private void PointDrop(){if(!pointDown)return;pointDown=false;game._PointAt(-1f,-1f,3,false);}
        // 「動かす」と「指して選ぶ」が替わった: 触ったままの指・釦と、引いたままの引き金は、離すまで効かない
        private bool pointWas;
        private void PointSwap()
        {
            bool now=game._PointWanted();
            if(now==pointWas)return;
            pointWas=now;
            _StickOff();_PadLand();_PointCancel();PointDrop();
            OgeEntry._EntryDrop(enter,768);actionA=false;actionB=false;
        }
        private void PointMove()
        {
            if(opts.device==2){if(Fingering())PointFinger(0);return;}
            if(opts.device==0){
                var head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                desktopAim=_StepDesktopAim(transform.parent.InverseTransformPoint(head.position),transform.parent.InverseTransformDirection(head.rotation*Vector3.forward));
                desktopAimValid=true;
            }
            var at=PointSpot();
            game._PointAt(at.x,at.y,0,false);
        }
        protected override void PointFinger(int act){if(game==null||!mine||act!=3&&!PointGame())return;var at=FingerAt();game._PointAt(at.x*OgeBus.GameWidth,at.y*OgeBus.GameHeight,act,true);}
        protected override bool PointBoard(){return game!=null&&game._PointWanted();}

        // 未着席のデスクトップだけは視線の中心を使う。
        private int DesktopHeadHit()
        {
            var p=Networking.LocalPlayer;
            if(!Utilities.IsValid(p))return -1;
            var head=p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 o=transform.parent.InverseTransformPoint(head.position);
            Vector3 ray=transform.parent.InverseTransformDirection(head.rotation*Vector3.forward).normalized;
            if(Mathf.Abs(ray.z)<=.001f)return -1;
            float distance=(OgeBus.ScreenZ-o.z)/ray.z;
            if(distance<=0f||distance>OgeBus.RayMaxDist)return -1;
            Vector3 at=o+ray*distance;
            int hit=game._Hit(at.x/OgeBus.GameUnitM+OgeBus.GameWidth*.5f,
                (OgeBus.ScreenCenterY-at.y)/OgeBus.GameUnitM+OgeBus.GameHeight*.5f);
            return hit;
        }

        // VRChat が作る当たりも一緒に伸縮するよう、Canvas の四角を固定して Transform で合わせる。
        public const int PanelCount=OgePhotoBoard.MaxLogs+1;
        public const float PanelSize=100f;
        [HideInInspector] public RectTransform[] panelButtons;
        private int[] panelIds=new int[PanelCount];
        private int panelView=-1,panelMask,panelDevice,panelRows,panelUsed;
        private bool PanelVisible()
        {
            return game!=null&&game.os!=null&&(OgeExit.IsLocalVr()||PhoneTouch())&&OgeMenu._Show(game.os)
                &&(!mine||(sitting&&!leaving&&!capture&&!probeOpen&&opts.device==1));
        }
        // スマホ(VR でない Android/iOS)は、座る前も画面の札を指で直に押す。座った後は PhonePad の札。
        private static bool PhoneTouch(){return OgeExit.IsMobilePlatform()&&!OgeExit.IsLocalVr();}
        private void PlacePanel(int id,Vector4 rect)
        {
            if(rect.z<=0f||rect.w<=0f||panelUsed>=PanelCount)return;
            var rt=panelButtons[panelUsed];
            panelIds[panelUsed++]=id;
            rt.localPosition=new Vector3((rect.x-OgeBus.GameWidth*.5f)*OgeBus.GameUnitM,
                OgeBus.ScreenCenterY+(OgeBus.GameHeight*.5f-rect.y)*OgeBus.GameUnitM,OgeBus.ScreenZ-.0005f);
            rt.localScale=new Vector3(rect.z*OgeBus.GameUnitM/PanelSize,rect.w*OgeBus.GameUnitM/PanelSize,.001f);
        }
        private Vector3 PanelHead()
        {
            return transform.parent.InverseTransformPoint(Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position);
        }
        private void RefreshPanels()
        {
            if(panelButtons==null||panelButtons.Length!=PanelCount)return;
            bool show=PanelVisible();
            int view=show?OgeMenu._View(game.os):-1;
            int mask=show?OgeMenu._Cards(game.os):0;
            int dev=show?OgeMenu._Device(game.os):0;
            int rows=show&&OgeMenu._List(game.os)&&photoBoard!=null?photoBoard._LogCount():0;
            if(view!=panelView||mask!=panelMask||dev!=panelDevice||rows!=panelRows){
                panelHover=-2;
                panelView=view;panelMask=mask;panelDevice=dev;panelRows=rows;
                int old=panelUsed;
                panelUsed=0;
                for(int row=0;row<rows;row++)PlacePanel(row,OgePhotoLayout.Row(row));
                for(int id=0;id<12;id++){
                    if((mask&(1<<id))==0)continue;
                    var rect=OgeBus.UiRect(view,id,dev);
                    rect.y+=OgeMenu._Shift(game.os,id);
                    if(rect.z>0f&&OgeMenu._Hit(game.os,rect.x,rect.y,rows)==id)PlacePanel(id,rect);
                }
                for(int i=panelUsed;i<old;i++)panelButtons[i].gameObject.SetActive(false);
            }
            if(panelUsed==0)return;
            Vector3 head=PanelHead();
            for(int i=0;i<panelUsed;i++){
                var rt=panelButtons[i];
                bool near=Vector3.Distance(head,rt.localPosition)<=OgeBus.RayMaxDist;
                if(!near&&panelHover==i)PanelExit(i);
                if(rt.gameObject.activeSelf!=near)rt.gameObject.SetActive(near);
            }
        }
        // Ray の選択は端末ごと。-2 は通常の操作、-1 はレイが札から外れた状態。
        private int panelHover=-2;
        public int _PanelFocus()
        {
            if(panelHover==-2||!PanelVisible()||OgeMenu._View(game.os)!=panelView||OgeMenu._Cards(game.os)!=panelMask||OgeMenu._Device(game.os)!=panelDevice)return -2;
            return panelHover<0?-1:panelIds[panelHover];
        }
        private void PanelEnter(int index)
        {
            if(index>=panelUsed||!PanelVisible()||!panelButtons[index].gameObject.activeInHierarchy)return;
            panelHover=index;
            game.SendCustomEvent("_RefreshUi");
        }
        private void PanelExit(int index)
        {
            if(panelHover!=index)return;
            panelHover=-1;
            game.SendCustomEvent("_RefreshUi");
        }
        public void _PanelEnter0(){PanelEnter(0);}
        public void _PanelExit0(){PanelExit(0);}
        public void _PanelEnter1(){PanelEnter(1);}
        public void _PanelExit1(){PanelExit(1);}
        public void _PanelEnter2(){PanelEnter(2);}
        public void _PanelExit2(){PanelExit(2);}
        public void _PanelEnter3(){PanelEnter(3);}
        public void _PanelExit3(){PanelExit(3);}
        public void _PanelEnter4(){PanelEnter(4);}
        public void _PanelExit4(){PanelExit(4);}
        public void _PanelEnter5(){PanelEnter(5);}
        public void _PanelExit5(){PanelExit(5);}
        public void _PanelEnter6(){PanelEnter(6);}
        public void _PanelExit6(){PanelExit(6);}
        public void _PanelEnter7(){PanelEnter(7);}
        public void _PanelExit7(){PanelExit(7);}
        public void _PanelEnter8(){PanelEnter(8);}
        public void _PanelExit8(){PanelExit(8);}
        public void _PanelEnter9(){PanelEnter(9);}
        public void _PanelExit9(){PanelExit(9);}
        public void _PanelEnter10(){PanelEnter(10);}
        public void _PanelExit10(){PanelExit(10);}
        private void PanelClick(int index)
        {
            if(index>=panelUsed||!PanelVisible()||pointing||triggerA&&triggerB)return;
            var rt=panelButtons[index];
            if(!rt.gameObject.activeInHierarchy||Vector3.Distance(PanelHead(),rt.localPosition)>OgeBus.RayMaxDist)return;
            if(OgeMenu._View(game.os)!=panelView||OgeMenu._Cards(game.os)!=panelMask||OgeMenu._Device(game.os)!=panelDevice)return;
            int id=panelIds[index];
            if(!mine){centerTap=false;game._PointPress(id);return;}
            game._Card(id);
        }
        // uGUI の SendCustomEvent は引数を渡せないため、池の番号だけを中継。
        public void _Panel0(){PanelClick(0);}
        public void _Panel1(){PanelClick(1);}
        public void _Panel2(){PanelClick(2);}
        public void _Panel3(){PanelClick(3);}
        public void _Panel4(){PanelClick(4);}
        public void _Panel5(){PanelClick(5);}
        public void _Panel6(){PanelClick(6);}
        public void _Panel7(){PanelClick(7);}
        public void _Panel8(){PanelClick(8);}
        public void _Panel9(){PanelClick(9);}
        public void _Panel10(){PanelClick(10);}
        private GameObject exitHint;
        private Material a4;
        private float eyeBefore,eyeInSeat,eyeBack; // 前の・席で下げた・戻された高さ
        private int eyeAgain;                      // 続けて同じ高さへ戻された数
        private bool eyeChanged;

        private void LowerEye(VRCPlayerApi p)
        {
            if(game==null||!Utilities.IsValid(p)||!p.isLocal)return;
            if(eyeBefore<=.05f)eyeBefore=p.GetAvatarEyeHeightAsMeters();
            if(eyeBefore<=.05f){
                if(seatMode==OgeHideMode.Top&&topWait++<8)topFitAt=Time.time+.5f;
                return;
            }
            topWait=0;
            eyeInSeat=EyeMin();
            eyeChanged=true;
            p.SetAvatarEyeHeightByMeters(eyeInSeat);
            // 筐体の上に座る: 姿勢と目の高さが入ってから腰の骨を測る。
            if(seatMode==OgeHideMode.Top&&TopCount()>0){topFitAt=Time.time+.6f;topLastEye=0f;}else topFitAt=0f;
        }
        private float EyeMin(){return Mathf.Clamp(.20f*transform.parent.lossyScale.y,.2f,1f);}
        // 筐体の上に座る: 座った本人の端末で、腰の骨を測って帯(席)と目の高さを決める。
        // RootT の 1 単位は h×目の高さなので、座る点 S(帯の席で固定)から腰の骨 P までは目の高さに比例する。
        // 目の高さ e' の時の腰は S+(P-S)×e'/e。腰を行き先 topSpot に一番近づける e' を出す。
        // e' が帯の幅(EyeMin〜×1.25)の外なら帯を替えて座り直し、内なら目の高さを e' にする(全員に同期され、見る人の端末も同じ所に座る)。
        public void _TopFit()
        {
            topFitAt=0f;
            var p=Networking.LocalPlayer;
            if(!mine||!sitting||changing||leaving||recapturing||seatMode!=OgeHideMode.Top||TopCount()==0||!Utilities.IsValid(p))return;
            if(!eyeChanged){LowerEye(p);return;}
            var seat=localSeat;
            if(seat==null||seat!=Chair(OgeHideMode.Top))return;
            var hipsAt=p.GetBonePosition(HumanBodyBones.Hips);
            float e=p.GetAvatarEyeHeightAsMeters();
            if(hipsAt==Vector3.zero||e<=.05f){if(topWait++<8)topFitAt=Time.time+.5f;else _Log(2,1,"腰の骨が読めない 目の高さ="+e);return;} // 出口: 席で体の骨が読めるまで待つ回数
            var s=seat.stationEnterPlayerLocation.position;
            // 画面前の追跡姿勢では、拡大しても天板に届かない。RootT が入るまで帯を決めない。
            var target=TopGoal()-s;
            var offset=hipsAt-s;
            if(Vector3.Dot(offset.normalized,target.normalized)<.9f||offset.magnitude<target.magnitude*.25f){
                if(topWait++<3){topFitAt=Time.time+.5f;return;}
                topWait=0;
                float gap=Showing()?0f:OgePlay._SeatGap(topRetry,mode);
                if(gap>0f){
                    topRetry++; // 数えるのは座り直した時だけ(遊びの最中に見ただけの分で、使い切らない)
                    _Log(2,1,"体が天板へ動かない "+topRetry+" 席="+seat.name+" 腰="+transform.parent.InverseTransformPoint(hipsAt).ToString("F2")+" 目の高さ="+e.ToString("F2")+" 間="+gap);
                    Reseat(gap);
                } // 0 の時は今の姿勢のまま。4 秒ごとの LookBody がまた測る
                return;
            }
            topWait=0;
            if(topRetry>0){_Log(2,1,"体が天板へ動いた "+topRetry+" 席="+seat.name);topRetry=0;}
            var w=(hipsAt-s)/e;
            float want=Vector3.Dot(target,w)/Mathf.Max(1e-6f,Vector3.Dot(w,w));
            float lo=EyeMin();
            int shift=0;
            if(want<lo*.995f)shift=-Mathf.CeilToInt(Mathf.Log(lo/Mathf.Max(.01f,want))/Mathf.Log(TopStep));
            else if(want>lo*TopStep*1.005f)shift=Mathf.FloorToInt(Mathf.Log(want/lo)/Mathf.Log(TopStep));
            int bin=Mathf.Clamp(TopBin()+shift,0,TopCount()-1);
            if(bin!=TopBin()&&topTries<6){
                topTries++;topBin=bin;
                Away();
                SendCustomEventDelayedFrames(nameof(_Sit),2);
                return;
            }
            want=Mathf.Clamp(want,lo,Mathf.Min(lo*TopStep,1f));
            eyeInSeat=want;
            if(Mathf.Abs(want-e)>.002f)p.SetAvatarEyeHeightByMeters(want);
            // 目の高さを替えた後にもう一度測る(2〜3 回で止まる)。
            if(Mathf.Abs(want-topLastEye)>.002f&&topTries++<6)topFitAt=Time.time+.6f;
            topLastEye=want;
        }
        // 記念撮影の一覧か写真を出している(見ている間は座り直さない)
        private bool Showing(){return OgeMenu._List(game.os)||OgeMenu._CardOpen(game.os);}
        // 座り直しのために席を離れる。前から引いている引き金は、離しても押した事にしない(引き金は、離した時に A か B になる)
        private void Away()
        {
            reseat=true;sitting=false;changing=true;
            OgeEntry._EntrySee(enter,PadHeld(),false);OgeEntry._EntryDrop(enter,768);
            ExitLocalSeat();
        }
        // 席を空けてから、同じ道で座り直す
        private void Reseat(float gap)
        {
            Away();
            SendCustomEventDelayedSeconds(nameof(_Sit),gap);
        }
        private int BodyAt(Vector3 hips){return hips==Vector3.zero?0:OgePlay._BodyAt(Vector3.Distance(hips,topSpot.position),transform.parent.lossyScale.y);}
        // この端末で見えている遊ぶ人の体が、天板に居るか。4 秒ごと。本人は測り直しへ、見る端末は本人へ座り直しを頼む
        // (席に着いた知らせが届いても、体が席の動きに従わない事が在る。ほかの人の体は、本人が座り直す以外に動かせない)
        private void LookBody()
        {
            var p=VRCPlayerApi.GetPlayerById(player);
            if(game==null||!sitting||changing||TopCount()==0||HideMode()!=OgeHideMode.Top||!Utilities.IsValid(p))return;
            var hips=p.GetBonePosition(HumanBodyBones.Hips);
            int at=BodyAt(hips);
            if(at!=bodyWas){
                bodyWas=at;var head=p.GetBonePosition(HumanBodyBones.Head); // 声は頭の所から出る
                _Log(2,1,"見える体"+(mine?" 自分":" 人")+(at==1?" 天板":at==2?" 天板に居ない":" 読めない")+" 腰="+transform.parent.InverseTransformPoint(hips).ToString("F2")+" 足元="+transform.parent.InverseTransformPoint(p.GetPosition()).ToString("F2")+" 頭="+transform.parent.InverseTransformPoint(head).ToString("F2")+" 自分の耳から頭まで="+Vector3.Distance(head,Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position).ToString("F1")+"m 目の高さ="+p.GetAvatarEyeHeightAsMeters().ToString("F2"));
            }
            bodyAway=at==2?bodyAway+1:0;
            if(mine){if(at==2)_TopFit();}
            else if(OgePlay._BodyAsk(bodyAway))SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetBodyAway));
        }
        [NetworkCallable(2)]
        public void NetBodyAway()
        {
            if(!mine||!Utilities.IsValid(NetworkCalling.CallingPlayer))return;
            // 本人の側もずれているのか、見る側だけなのかを、全員の記録に残す(後で読めるのは、たいてい見る人の記録だけ)
            SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetBodyMine),BodyAt(Networking.LocalPlayer.GetBonePosition(HumanBodyBones.Hips)),NetworkCalling.CallingPlayer.playerId);
            bodyAsked=true;
        }
        [NetworkCallable(2)]
        public void NetBodyMine(int at,int who)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||from.playerId!=player)return;
            _Log(2,1,"体のずれ"+(mine?" 自分":" 人")+(at==1?" 本人の側は天板(見る側だけのずれ)":at==2?" 本人の側もずれている":" 本人の側は読めない"));
        }
        private void RestoreEye()
        {
            var p=Networking.LocalPlayer;
            if(eyeChanged&&Utilities.IsValid(p)&&eyeBefore>.05f)p.SetAvatarEyeHeightByMeters(eyeBefore);
            eyeChanged=false;eyeBefore=0f;eyeInSeat=0f;eyeBack=0f;eyeAgain=0;
        }

        private const string AnchorName="__Ozaq_OGE_Audio_1";
        [System.NonSerialized] public OgeDeck audioHub;
        [System.NonSerialized] public bool wantsSong,audible;
        [System.NonSerialized] public Transform watchPanel;
        private OgeDeck[] decks=new OgeDeck[0];
        // 音: 全OGEでBGM2+効果音8。
        // どの台を鳴らすか・混ぜ率(soundTarget)・効果音の枠(effectBudget)は OgeHallが距離だけで決め、hub が配る。
        // 下の配列は hub が台の番号で引く物。台は途中で増えるので HallRoom で長さをそろえ、毎回詰め直す
        private float[] hallDist=new float[0],hallGain,hallGoal,hallWeight;
        private int[] hallFlag,hallSlots;
        private void HallRoom()
        {
            int n=decks.Length;
            if(hallDist.Length==n)return;
            hallDist=new float[n];hallGain=new float[n];hallGoal=new float[n];hallWeight=new float[n];
            hallFlag=new int[n];hallSlots=new int[n];
        }
        [System.NonSerialized] public float soundGain,soundTarget;
        [System.NonSerialized] public int effectBudget;
        // 大きさの正はこの配列。soundGain・soundTarget・wantsSong は、ほかの台(古い版の台も)が欄の名前で読み書きする写し
        [System.NonSerialized] public float[] loud=new float[OgeLevel._Size()];
        // 観る側の重さ(決まり「観る側の重さ」): hub が全台の段を決め、1フレームの観戦予算を配る。
        [System.NonSerialized] public int viewTier=2;
        private float viewWeight;
        private bool viewSeen;
        private int viewFrame=-1,viewClaims;
        private float viewUsed;
        private float viewLastClaim=-1f; // 最後に予算claimが通った時刻(15Hz保証の待ち。判断は OgeViewOs._ClaimAllow)
        private GameObject anchor;
        private string anchorName;
        private float nextCheck;
        private void JoinAudio()
        {
            // 古い版のOGE(hubにsoundTargetが無い)が先に_1を取っていたら、新しい台は
            // _2で別のhubを作る。古い台は今の動きのまま、エラーで止まらない。
            for(int k=1;k<=2;k++){
                string name="__Ozaq_OGE_Audio_"+k;
                var found=GameObject.Find(name);
                if(!found){
                    anchor=station.stationEnterPlayerLocation.gameObject;
                    anchorName=anchor.name;anchor.name=name;
                    audioHub=this;break;
                }
                bool old=false;
                foreach(var component in found.transform.parent.GetComponents(typeof(VRC.Udon.UdonBehaviour))){
                    var u=(VRC.Udon.UdonBehaviour)component;
                    if(u.GetProgramVariableType("audioHub")==null)continue;
                    if(u.GetProgramVariableType("soundTarget")==null){old=true;continue;}
                    audioHub=(OgeDeck)u.GetProgramVariable("audioHub");
                    if(Utilities.IsValid(audioHub))break;
                }
                if(Utilities.IsValid(audioHub))break;
                if(!old)break;
            }
            if(audioHub!=null)audioHub._RegisterSound(this);
        }
        public void _RegisterSound(OgeDeck unit)
        {
            for(int j=0;j<decks.Length;j++){
                if(decks[j]==unit)return;
                if(!Utilities.IsValid(decks[j])){decks[j]=unit;return;}
            }
            var expanded=new OgeDeck[decks.Length+1];
            for(int k=0;k<decks.Length;k++)expanded[k]=decks[k];
            expanded[decks.Length]=unit;decks=expanded;
        }
        private float SoundDistance(OgeDeck d,Vector3 head)
        {
            return OgeHall._Distance(Vector3.Distance(d.bus.screen.transform.position,head),d.watchPanel?Vector3.Distance(d.watchPanel.position,head):9999f);
        }
        public void _ChooseSound()
        {
            if(audioHub!=this||!Utilities.IsValid(Networking.LocalPlayer))return;
            nextCheck=Time.unscaledTime+OgeViewOs._ChoosePeriod();
            Vector3 head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            HallRoom();
            for(int i=0;i<decks.Length;i++){
                var d=decks[i];
                hallFlag[i]=0;
                if(!Utilities.IsValid(d)||d.audioHub!=this)continue;
                bool awake=d.gameObject.activeInHierarchy&&d.enabled;
                hallFlag[i]=1|(awake?2:0)|(d.mine?4:0)|(d.wantsSong?8:0);
                hallGain[i]=d.soundGain;hallSlots[i]=d.effectBudget;
                if(awake&&!d.mine&&d.wantsSong)hallDist[i]=SoundDistance(d,head);
            }
            OgeHall._Choose(decks.Length,hallDist,hallFlag,hallGain,hallGoal,hallSlots);
            for(int i=0;i<decks.Length;i++){
                if((hallFlag[i]&1)==0)continue;
                var d=decks[i];
                d.soundTarget=hallGoal[i];d.audible=hallGoal[i]>0f;d.effectBudget=hallSlots[i];
            }
        }
        // hubだけが毎フレーム全台の音量を寄せる(遊んでいる本人の重さを増やさない)。
        public void _StepSound()
        {
            if(audioHub!=this)return;
            float dt=Time.unscaledDeltaTime;
            for(int i=0;i<decks.Length;i++){
                var d=decks[i];
                if(Utilities.IsValid(d)&&d.audioHub==this)d._StepGain(dt);
            }
        }
        public void _StepGain(float dt)
        {
            OgeLevel._Target(loud,soundTarget);
            int step=OgeLevel._Step(loud,dt);
            soundGain=OgeLevel._Gain(loud);
            if(OgeLevel._Stops(step)){_Silence();if(music&&music.isPlaying)music.Pause();}
            if(!OgeLevel._Sounds(step))return;
            if(songs!=null)_SongTurn(dt);
            int go=OgeLevel._Resume(loud,!music||music.isPlaying);
            if(OgeLevel._Plays(go))music.Play();
            else if(OgeLevel._Wakes(go)){music.UnPause();if(!music.isPlaying)music.Play();}
            _ApplyVolumes();
        }
        public void _ApplyVolumes()
        {
            if(music)music.volume=OgeLevel._Music(loud);
            _Speak();
        }
        // 効果音: OSが言った口で、止める・鳴らす・大きさを当てるだけ
        private void _Speak()
        {
            OgeLevel._Target(loud,soundTarget);
            OgeMix._Frame(mix,mixLen,started,ends,ask,how,note,loud,Time.unscaledTime,effectBudget);
            for(int i=0;i<EffectLimit;i++){
                var s=effects[i];
                if(!s){if(ask[i]>1&&tracing)OgeTrace._Heard(trace,ask[16+i],9,0);continue;}
                if((ask[i]&1)!=0)s.Stop();
                s.volume=how[i];
                if((ask[i]&2)!=0){s.clip=sounds[ask[8+i]];s.pitch=how[8+i];s.Play();}
            }
            _Told();
        }
        // 頼んだ音がどうなったか(回の記録)
        private void _Told(){if(tracing)for(int i=0;i<note[0];i++)OgeTrace._Heard(trace,note[1+i*3],note[2+i*3],note[3+i*3]);}

        // 全台の観戦の段を決める(_ChooseSound と同じ hub・同じ周期)。視界の外・10m超は計算を止める(0)。
        // ただし 4m 以内は顔の向きを見ない: 台の横で自撮りすると、頭は画面を向かないがカメラには写る。
        // 止めた台の画面は、どれだけ離れても消さず、最後の絵を残す。
        // 見えている一番近い1台は見ている台(4: 計算60Hz・描画毎フレーム・予算claimの対象外)、
        // 2台目は近い観戦(2)、ほかは間引く(1)。遊んでいる本人(3)は削らない。
        public void _ChooseView()
        {
            if(audioHub!=this||!Utilities.IsValid(Networking.LocalPlayer))return;
            var head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 forward=head.rotation*Vector3.forward;
            // 本人が全画面の板で遊んでいる間は、ほかの台は 1 つも見えない(段 0 = 止める)
            bool covered=false;
            for(int i=0;i<decks.Length;i++)if(Utilities.IsValid(decks[i])&&decks[i].covers)covered=true;
            for(int i=0;i<decks.Length;i++){
                var d=decks[i];
                if(!Utilities.IsValid(d))continue;
                d.viewSeen=false;d.viewWeight=-999f;
                if(covered)continue;
                if(!d.gameObject.activeInHierarchy||!d.enabled||d.audioHub!=this)continue;
                Vector3 delta=d.bus.screen.transform.position-head.position;
                float dist=delta.magnitude;
                float dot=dist>0.001f?Vector3.Dot(forward,delta/dist):1f;
                d.viewSeen=OgeViewOs._Seen(dist,dot);
                d.viewWeight=OgeViewOs._Weight(dot,dist);
                if(d.watchPanel){
                    Vector3 tablet=d.watchPanel.position-head.position;
                    float td=tablet.magnitude;
                    if(td<2f&&td>0.001f){
                        float tdot=Vector3.Dot(forward,tablet/td);
                        if(OgeViewOs._TabletSeen(td,tdot))d.viewSeen=true;
                        d.viewWeight=Mathf.Max(d.viewWeight,OgeViewOs._Weight(tdot,td));
                    }
                }
            }
            HallRoom();
            for(int i=0;i<decks.Length;i++){
                var d=decks[i];
                hallFlag[i]=0;
                if(!Utilities.IsValid(d)||d.audioHub!=this)continue;
                hallFlag[i]=1|(d.mine?4:0)|(d.viewSeen?16:0);hallWeight[i]=d.viewWeight;
            }
            for(int i=0;i<decks.Length;i++){
                if((hallFlag[i]&1)==0)continue;
                var d=decks[i];
                int tier=OgeViewOs._TierOf(d.mine,d.viewSeen,OgeHall._Rank(decks.Length,hallWeight,hallFlag,i));
                if(tier!=d.viewTier){
                    d.viewTier=tier;
                    // 本人の台と一番見ている台の画面は、筐体より先に描く。画面のすぐ裏は筐体の面で、後から描くと
                    // 画面に隠れる所まで筐体の材質を塗っていた(画面と同じ広さ)。隠れがちなほかの台・タブレットは後のまま。
                    d.bus.screen.sortingOrder=OgeViewOs._Front(tier)?-1:0;
                    if(Utilities.IsValid(d.game))d.game._ViewTier(tier);
                }
                // 前の雛形で組んだゲームは、段 0 で自分の画面を消す。同じコマのうちに戻す
                if(!d.bus.screen.enabled)d.bus.screen.enabled=true;
            }
        }
        // 観戦の1フレーム予算(PC見込みms)。通常は合計1.0ms、盛り上がる瞬間・結果は2.0msまで。
        // どの台も1台目は必ず通す。加えて最後に通ってから1/15秒待った台は必ず通す(2台目以降15Hz保証)。
        public bool _ClaimView(float estMs,bool urgent)
        {
            if(!Utilities.IsValid(audioHub))return true;
            return audioHub._ClaimViewFrom(estMs,urgent,this);
        }
        // hub 側。通す・待たせる判断は OgeViewOs._ClaimAllow(予算+15Hz保証の待ち)。ここは数えるだけ
        public bool _ClaimViewFrom(float estMs,bool urgent,OgeDeck from)
        {
            if(viewFrame!=Time.frameCount){viewFrame=Time.frameCount;viewUsed=0f;viewClaims=0;}
            float now=Time.unscaledTime;
            if(!OgeViewOs._ClaimAllow(viewClaims,viewUsed,estMs,urgent,now-from.viewLastClaim))return false;
            viewUsed+=estMs;viewClaims++;from.viewLastClaim=now;
            return true;
        }
        // 観る人のワールドの BGM を止めてよいか、画面の真ん中から耳までを測る。台ごとに自分で測る(hub が古い版の台でも、段 0 でも、出たら必ず返す)
        private void _HearWorld()
        {
            if(mine||opts==null||!music)return;
            bool on=wantsSong&&soundTarget>0f&&Utilities.IsValid(Networking.LocalPlayer);
            opts._Hear(on,on?Vector3.Distance(bus.screen.transform.position,Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position):0f);
        }
        public void _FocusSound(bool focus)
        {
            audible=focus;
            soundTarget=focus?1f:0f;
            if(!focus)effectBudget=0;
        }
        public void _SongStart()
        {
            bool now=OgeLevel._Start(loud);wantsSong=true;
            if(Utilities.IsValid(audioHub))audioHub._ChooseSound();
            if(now&&music){music.Play();_ApplyVolumes();}
        }
        public void _SongContinue()
        {
            _TraceMark("再開");
            bool now=OgeLevel._Continue(loud);wantsSong=true;
            if(Utilities.IsValid(audioHub))audioHub._ChooseSound();
            if(now&&music){music.UnPause();if(!music.isPlaying)music.Play();_ApplyVolumes();}
        }
        // 曲が何本もあるゲーム。口は music 1 つ。いつ・どの曲へ・頭からか・大きさは OgeLevel._SongTurn。
        // ここは言われた曲を鳴らし、止めた所を覚えるだけ。番号・音量・下げる量は Panel の _Song が毎フレーム渡す
        private AudioClip[] songs;
        private float[] songTimes;
        private int songAt,songWant,songCue;
        private float songVolume=1f,songDuck;
        public void _Songs(AudioClip[] list){songs=list;songAt=0;songWant=0;songTimes=new float[list==null?0:list.Length];if(list!=null)OgeLevel._Song(loud,0f);if(music&&list!=null&&list.Length>0)music.clip=list[0];}
        public void _SongPick(int id,float volume,float duck,int cue){songWant=id;songVolume=volume;songDuck=duck;songCue=cue;}
        private void _SongTurn(float dt)
        {
            bool ready=songWant>=0&&songWant<songs.Length&&songs[songWant]!=null;
            int go=OgeLevel._SongTurn(loud,mode,songWant,ready,songVolume,songDuck,songCue,dt),next=OgeLevel._SongId(loud);
            bool top=OgeLevel._Plays(go);
            if(next!=songAt){
                songTimes[songAt]=music.time;songAt=next;music.clip=songs[next];
                if(wantsSong){music.Play();OgeLevel._SongPlayed(loud);}
                music.time=top?0f:songTimes[next];
            }else if(top)music.time=0f;
        }

        // 見る側(loose)は速さを少し変えて溜まりを保つので、大きくずれた時だけ合わせる(細かく合わせると音が切れる)
        public void _SongFollow(double at,double gain,bool loose)
        {
            OgeLevel._SongAt(loud,at,gain);
            if(!music||!music.isPlaying||!music.clip||loose&&Mathf.Abs(music.time-(float)at)<.4f)return;
            double to=OgePlay._SongSeek(music.time,at,music.clip.length);
            if(to>=0)music.time=(float)to;
        }
        // 振動。判断(揺らしてよい時・模様・上限)は OgePlay._Rumble*。Panel の _Rumble が本人の刻みの後に呼ぶ。
        private int[] rumble=new int[4];
        private int rumbleSide,rumbleCalls;
        private float rumbleAt=-9f;
        public void _Rumble(int kind,int side)
        {
            float now=Time.unscaledTime;
            int ms=OgePlay._RumbleGap(now-rumbleAt);rumbleAt=now;
            if(kind>rumble[0])rumbleSide=side;
            bool ok=OgePlay._RumbleOk(mine,OgePlay._Title(mode),OgePlay._Paused(mode),!sitting||leaving||capture);
            int on=OgePlay._RumbleStep(rumble,kind,ms,ok),before=rumbleCalls;
            if(on>0)rumbleCalls+=OgeExit.Rumble(opts.device,rumbleSide,on,OgePlay._RumbleForce(rumble[0],rumble[2]-1),OgePlay._RumbleFine(rumble[0]));
            if(tracing&&kind>0)OgeTrace._Heard(trace,OgeTrace._Tag(trace,1,kind),!ok?12:on<=0||rumble[2]!=1?13:rumbleCalls==before?11:0,0);
            // 揺れの始まりに 1 行だけ(刻みごと・毎フレームは出さない)。回数は揺らす口を呼んだ累計。OGE_DEBUG の時だけ出る
            if(on>0&&rumble[2]==1)OsakiGameEngineLogger.Warn("振動 種類="+rumble[0]+" 端末="+OgeExit.RumbleName(opts.device)+" タッチ="+(opts.device==2)+" 呼んだ回数="+rumbleCalls);
        }
        public void _SongPause(){OgeLevel._Halt(loud);wantsSong=false;music.Pause();_TraceMark("中断");}
        public void _SongStop(){OgeLevel._Halt(loud);wantsSong=false;music.Stop();}
        [HideInInspector] public GameObject returnTitle;
        private const string SeatLock="Ozaq.OGE.Seated.1";
        private void OnDisable(){
            if(mine&&Utilities.IsValid(Networking.LocalPlayer))_LeaveSeat();
            if(eyeChanged||covers||seatMarked)GiveBack(true);
            if(Utilities.IsValid(opts))opts._LetGo();
            _FocusSound(false);OgeLevel._Cut(loud);soundGain=0f;_Silence();if(music)music.Pause();
            if(anchor){anchor.name=anchorName;anchor=null;}
            if(audioHub==this){
                for(int i=0;i<decks.Length;i++)if(Utilities.IsValid(decks[i])&&decks[i]!=this)decks[i]._FocusSound(false);
                decks=new OgeDeck[0];
            }
            audioHub=null;
        }

        // 効果音の口は1台8つ。ただし同時に鳴らすのはhubの配った枠(effectBudget)までで、
        // 全OGE合計5。ゲームは「鳴らす」と言うだけでよい(宣言は任意の優先度だけ)。
        private const int EffectLimit=8;
        private AudioSource[] effects=new AudioSource[EffectLimit];
        // 混ぜ方の判断は OgeMix。ここは入れ物を持つだけ
        private int[] mix=new int[OgeMix._Size()];
        private float[] mixLen=new float[OgeMix._LenSize()];
        private float[] started=new float[EffectLimit];
        private float[] ends=new float[EffectLimit];
        private int[] ask=new int[OgeMix._AskSize()];
        private float[] how=new float[OgeMix._HowSize()];
        private int[] note=new int[OgeMix._NoteSize()];
        private AudioClip[] sounds=new AudioClip[512]; // 音の番号 → 素材。番号の無い頼みは後ろの空きに覚える
        [HideInInspector] public AudioSource[] extraVoices;
        private void InitVoices()
        {
            effects[0]=voice;
            // 音は画面の真ん中から出す(台の根元は床なので、画面の前に立つ人から遠い)
            var from=bus.screen.transform.position;
            if(music)music.transform.position=from;
            if(voice)voice.transform.position=from;
            for(int i=1;i<EffectLimit;i++){
                if(extraVoices!=null&&extraVoices.Length>=i)effects[i]=extraVoices[i-1];
                else if(voice){ // prefab に無い分は voice を写して足す
                    var more=Instantiate(voice.gameObject);
                    more.transform.SetParent(voice.transform.parent,false);
                    more.transform.localPosition=voice.transform.localPosition;
                    effects[i]=more.GetComponent<AudioSource>();
                }
                if(effects[i])effects[i].transform.position=from;
            }
            OgeLevel._Init(loud,music?music.volume:0f,voice?voice.volume:0f);
        }
        // 設定のミュート・3D減衰を全部の口へ写し、大きさを当て直す(大きさは OgeLocalOptions が loud へ入れる)。
        public void _Levels(){
            for(int i=1;i<EffectLimit;i++){
                var s=effects[i];if(!s||!voice)continue;
                s.mute=voice.mute;s.minDistance=voice.minDistance;s.maxDistance=voice.maxDistance;s.spatialBlend=voice.spatialBlend;
            }
            _ApplyVolumes();
        }
        public void _Silence()
        {
            OgeMix._Quiet(mix,ends,note);_Told();
            for(int i=0;i<EffectLimit;i++)if(effects[i])effects[i].Stop();
        }
        // level = 宣言の大きさ。Panel の _SoundLevel が返す
        public void _Enqueue(AudioClip sound,int rank){_Queue(_Number(sound),sound,rank,1f,0,100,100);}
        public void _Enqueue(AudioClip sound,int rank,float level){_Queue(_Number(sound),sound,rank,level,0,100,100);}
        // 番号を言わない頼み(札の音)の番号。前に頼まれた物ならその番号
        private int _Number(AudioClip sound)
        {
            for(int i=511;i>0;i--)if(sounds[i]==null||sounds[i]==sound)return i;
            return 0;
        }
        private void _Queue(int id,AudioClip sound,int rank,float level,int mark,int volume,int pitch)
        {
            if(!sound){if(mark!=0)OgeTrace._Heard(trace,mark,2,0);return;}
            sounds[id]=sound;
            int ticket=OgeMix._Add(mix,mixLen,id,rank,sound.length,level,mark);
            if(ticket<0){if(mark!=0)OgeTrace._Heard(trace,mark,3,0);}
            else if(volume!=100||pitch!=100)OgeMix._Tune(mixLen,ticket,volume,pitch);
        }

        // ---- 回の記録 ----
        // 開発の版(OGE_DEBUG)だけ、遊ぶ本人の回を [OGE] rec の行にする。購入者の手元では tracing が立たず、1 つも組み立てない。

        [System.NonSerialized] public bool tracing;
        private int[] trace=new int[OgeTrace._Size()];
        private int traceLast,traceGap;
        private string traceRun="";
        private int _TraceNow(){return Mathf.RoundToInt(Time.realtimeSinceStartup*1000f);}
        public void _TraceBegin(string what,int seed,int help,double[] start)
        {
            if(!OsakiGameEngineLogger.On())return;
            _TraceEnd("次の回");
            tracing=true;traceLast=_TraceNow();OgeTrace._Open(trace,traceLast);traceRun=seed.ToString();
            OsakiGameEngineLogger.Trace("B "+traceRun+" "+what+" "+seed+" "+help+" "+OgeExit.RumbleName(opts.device).Replace(" ","")+" "+opts.device,start);
        }

        public void _TraceBody(int id,int[] pack,int chunk)
        {
            if(!tracing)return;
            for(int i=0;i<pack.Length;i+=chunk)OsakiGameEngineLogger.Trace("F "+traceRun+" "+i+" "+pack.Length+" "+id,pack,i,Mathf.Min(chunk,pack.Length-i),0,0);
        }
        // 1 コマ回す直前に、規則へ渡す押し(24 ビット。25 ビット目は応援)
        public void _TraceBits(int bits)
        {
            if(!tracing)return;
            int now=_TraceNow();
            traceGap=now-traceLast;traceLast=now;
            if(OgeTrace._Stalled(traceGap))_TraceMark("止まっていた"); // 中断・固まった間。時刻とコマの対応がずれないように、ここで行を分ける
            traceGap=0;
            OgeTrace._Bits(trace,bits);
        }
        // 頼まれた音を、どうなったかまで追う
        public void _Hear(int id,AudioClip sound,int rank,float level){_HearAt(id,sound,rank,level,100,100);}
        // 大きさ(0〜100)と高さ(100 = 元)つき。規則の _SoundAt を使うゲームの出口が呼ぶ
        public void _HearAt(int id,AudioClip sound,int rank,float level,int volume,int pitch)
        {
            _Queue(id,sound,rank,level,tracing?OgeTrace._Tag(trace,0,id):0,volume,pitch);
        }
        public void _TraceMark(string why)
        {
            if(!tracing)return;
            OsakiGameEngineLogger.Trace("C "+traceRun+" "+trace[6]+" "+trace[3]+" "+trace[0]+" "+game._TraceScene()+" "+game._TraceScore()+" "+VRCPlayerApi.GetPlayerCount()+" "+trace[5]+" "+why+" "+traceGap,trace,OgeTrace._Inputs(),trace[1],OgeTrace._Events(),trace[2]*2);
            OgeTrace._Next(trace,_TraceNow());
        }
        public void _TraceEnd(string why){_TraceMark(why);tracing=false;}
        // 記録には、人の番号を書かない。札がその人の物かだけ
        private string Tag(int who){int holder=_Holder();return holder<0?" 札=空き":holder==who?" 札=その人":" 札=ほかの人";}
        public void _Log(int channel,int level,string line)
        {
            if(channel<0 || channel>4 || level<1 || level>4 || levels[channel]<level) return;
            // 出すのは開発の版(OGE_DEBUG)だけ。Android の VRChat は警告以上しか logcat に出さないので、どの段も警告で出す
            OsakiGameEngineLogger.Warn(channel+":"+level+" "+line);
            if(game!=null)return;
            forget=Time.time+4f;
        }
        private void Start()
        {
            DisableInteractive=true;
            if(OsakiGameEngineLogger.On())for(int i=0;i<levels.Length;i++)levels[i]=3; // 開発の版は席・観戦・始まり・結果まで残す
            // 旧筐体の着席用トリガーも画面を遮らないようにする。
            if(entry!=null)entry.enabled=false;
            bus.soundDeck=this;
            watchPanel=board!=null?board.slide:transform.parent.Find("OgeTablet/Grip");
            JoinAudio();
            exitHint=transform.parent.Find("ExitHint").gameObject;
            var cabinet=transform.parent.Find("OGE_Cabinet");
            if(cabinet)a4=cabinet.GetComponent<Renderer>().material;
            var caption=exitHint.GetComponent<RectTransform>();
                caption.sizeDelta=new Vector2(398f,58f);
                caption.localPosition=new Vector3(OgeBus.ExitHintOffsetX,OgeBus.ScreenCenterY+OgeBus.ExitHintOffsetY,OgeBus.ScreenZ+OgeBus.ExitHintOffsetZ);
            if(game!=null){
                opts=game._Options();
                if(menu!=null){
                    var gs=menu.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
                    for(int i=0;i<gs.Length;i++)gs[i].raycastTarget=false;
                }
                if(photoBoard==null){
                    var board=transform.parent.Find("PhotoBoard");
                    if(board!=null)photoBoard=board.GetComponent<OgePhotoBoard>();
                }
                if(photoBoard!=null)photoBoard.deck=this;
                caption.localPosition=new Vector3(OgeBus.ExitHintGameOffsetX,OgeBus.ScreenCenterY+OgeBus.ExitHintGameOffsetY,OgeBus.ScreenZ+OgeBus.ExitHintGameOffsetZ);

                PlaceSeats();
                rec._Own();
                InitVoices();game._Attach(this);
                InteractionText=game._Name();
            }
        }
        // 座る場所(目が画面の中央の高さに来る所)。作品の「拡大」が動かした分も、ここへ戻る
        private void PlaceSeats(){
            if(game==null)return;
            float scale=Mathf.Max(.01f,transform.parent.lossyScale.y);
            float eye=Mathf.Clamp(.20f*scale,.2f,1f);
            chair.stationEnterPlayerLocation.localPosition=new Vector3(0,OgeBus.ScreenCenterY-OgeBus.PlaySeatY-eye/scale,0);
            if(chairs!=null)for(int i=0;i<chairs.Length;i++)if(chairs[i]!=null)
                chairs[i].stationEnterPlayerLocation.localPosition=new Vector3(0,OgeBus.ScreenCenterY-OgeBus.PlaySeatY-(i>=TopFirst?TopEye*eye/.2f:eye)/scale,0);
        }
        // PLAY の表示に、廃止した着席用 Collider の有効状態を使わない。
        public bool _Vacant(){return player<0;}
        public void _Enter()
        {
            var p=Networking.LocalPlayer;
            if(player>=0||!Utilities.IsValid(p)||!OgeClaim._Open(claim,p.playerId))return;
            if(photoBoard!=null&&photoBoard._IsShowing())return;
            EnterStation(station);
        }
        private void EnterStation(VRCStation target){
            localSeat=target;expected=target;
            seatDeadline=Time.time+2f;
            target.UseStation(Networking.LocalPlayer);
        }
        // 本人は今要求した席だけを受け付ける。観戦側の通知で本人の復帰情報を消さない。
        private bool AcceptSeat(VRCPlayerApi p,GameObject source){
            if(!Utilities.IsValid(p))return false;
            if(!p.isLocal){
                if(!OgeClaim._Seen(claim,claimT,p.playerId,expected!=null))return false;
                nextSeatCheck=Time.time+4f;
            }else{
                if(expected==null||expected.gameObject!=source||leaving){
                    if(occupied!=source){
                        var stale=source.GetComponent<VRCStation>();
                        if(!mine&&expected==null){
                            localSeat=stale;
                            SendCustomEventDelayedSeconds(nameof(_SeatSweep),1f);
                        }
                        stale.ExitStation(p);
                    }
                    return false;
                }
                expected=null;
                if(!OgeClaim._Open(claim,p.playerId)){_Busy();return false;}
            }
            if(!p.isLocal)_Log(2,3,"席に着いた知らせ "+source.name+Tag(p.playerId));
            occupied=source;
            return true;
        }
        public override void OnStationEntered(VRCPlayerApi p)
        {
            if(!AcceptSeat(p,station.gameObject))return;
            sitting=false;
            if(photoBoard!=null){
                if(p.isLocal&&photoBoard._IsShowing())photoBoard._DismissCard();
                photoBoard._CloseList();
            }
            recapturing=false;
            cushion.enabled=false;
            if(!p.isLocal){ if(rec!=null)rec._TryCached(player); return; }
            if(game!=null)eyeBefore=p.GetAvatarEyeHeightAsMeters();
            // 持ち主になってから撮る・座る(_Capture・_ChangeSeat が claimed を待つ)。
            Ask(OgeClaim._Sit(claim,claimT,p.playerId,Time.time),0);
            // 写真をまだ持っていない人が居れば、残っている写真で済まさず、撮って渡す
            photo=waitingCount==0&&(rec._TryCached(player) || (cached && rec.capPid==player && rec.capSession!=0));
            capture=!photo&&(game==null||game._BodyWanted());
            if(capture){
                shownPose=0;
                if(game!=null)game._Loading(1,rec.frames.Length);
                loading._Open(bus.screen); // 組み立てが必ず付ける
                beganCapture=Time.time;
                SendCustomEventDelayedFrames(nameof(_Capture),2);
            }
            else SendCustomEventDelayedFrames(nameof(_ChangeSeat),1);
        }
        public override void OnAvatarChanged(VRCPlayerApi p){
            if(!Utilities.IsValid(p)||!p.isLocal)return;
            // VR は撮り直さず今の席に残る。着席中に帯だけを初期値に戻さない。
            if(!sitting&&!changing)topBin=-1;
            topTries=0;topWait=0;
            cached=false;cachedBeforeJoin=false;
            if(!mine||game==null)return;
            // VR で視界を止める再撮影はしない。
            // 前の写真を維持しつつ、VR 以外でタイトル待機中なら撮り直して全員へ配る。
            // プレイ中・VR では前の写真を使い続け、安全に撮れる時(タイトル復帰・次回着席)に撮り直す。
            recapturePending=true;
            // 撮影中・席を替えている途中でも、前のアバターの高さは忘れる(降りた時に新しい体へ当てない)
            eyeChanged=false;eyeBefore=0;topRetry=0;
            if(sitting){
                LowerEye(p);
                if(OgePlay._Title(mode)&&(opts==null||opts.device!=1))
                    SendCustomEventDelayedSeconds(nameof(_TryRecapture),1.0f);
            }
        }
        // 座ったままメニューで体の大きさを変えた時も、天板に座り直す
        public override void OnAvatarEyeHeightChanged(VRCPlayerApi p,float was){
            if(!mine||!sitting||!eyeChanged||seatMode!=OgeHideMode.Top||!Utilities.IsValid(p)||!p.isLocal)return;
            float eye=p.GetAvatarEyeHeightAsMeters();
            if(!OgePlay._EyeMoved(eye,eyeInSeat))return;
            eyeAgain=OgePlay._EyeAgain(eye,eyeBack,eyeAgain);eyeBack=eye;
            if(OgePlay._EyeGiveUp(eyeAgain))return; // ワールドが高さを守っている。戻し合わず、この席の間はその高さで遊ぶ
            topTries=0;topRetry=0;LowerEye(p);
        }
        public override void OnPlayerJoined(VRCPlayerApi p){
            if(!Utilities.IsValid(p)||p.isLocal)return;
            if(Networking.IsOwner(gameObject))SendCustomEventDelayedSeconds(nameof(_ShareHolder),2.5f);
            if(game==null||(!mine&&!cached&&!cachedBeforeJoin))return;
            for(int i=0;i<waitingCount;i++)if(waitingIds[i]==p.playerId)return;
            if(waitingCount==0)cachedBeforeJoin=cached;
            if(waitingCount<waitingIds.Length)waitingIds[waitingCount++]=p.playerId;
            else cachedBeforeJoin=false;
            cached=false;
            if(!mine)return;
            SendCustomEventDelayedSeconds(nameof(_ResyncLateJoin),2.5f);
            if(sitting&&!capture&&OgePlay._Title(mode)&&(opts==null||opts.device!=1))
                SendCustomEventDelayedSeconds(nameof(_TryRecapture),3.0f);
        }
        public void _ResyncLateJoin(){
            if(mine&&game!=null)game._Publish();
        }
        public void _TryRecapture(){
            if(!mine||!sitting||capture||changing||leaving||recapturing||game==null)return;
            // 撮影に失敗した場合は未受取のまま次の着席で再試行し、タイトルで繰り返さない。
            if(!game._BodyWanted())return;
            if(!recapturePending&&(waitingCount==0||!photo))return;
            if(!OgePlay._Title(mode))return;
            if(opts!=null&&opts.device==1)return;
            if(rec.rPhase!=0)return;
            // 人が続けて入っても、本人を何度も撮影の席へ運ばない(1 分に 1 回)
            float next=nextRecaptureAt+(recapturePending?0f:55f);
            if(Time.time<next){
                SendCustomEventDelayedSeconds(nameof(_TryRecapture),Mathf.Max(.5f,next-Time.time));
                return;
            }
            nextRecaptureAt=Time.time+5f;
            recapturePending=false;
            cached=false;
            recapturing=true;
            topFitAt=0f;
            sitting=false;
            exitHint.SetActive(false);
            if(menu!=null)menu.SetActive(false);
            RestoreEye();
            ExitLocalSeat();
            SendCustomEventDelayedFrames(nameof(_BeginRecapture),2);
        }
        public void _BeginRecapture(){
            if(!mine||!recapturing||!Utilities.IsValid(Networking.LocalPlayer))return;
            sitting=false;
            EnterStation(station);
        }
        public void _Capture(){
            if(!mine||!capture)return;
            if(!claimed){WaitClaim(nameof(_Capture));return;}
            if(!loading._Full()){SendCustomEventDelayedFrames(nameof(_Capture),1);return;} // 運ぶ所を見せない
            recordingCount=waitingCount;
            cachedBeforeJoin=false;
            rec.Record(waitingCount==0);
        }
        // 持ち主の返事を待つ。4 秒来なければ、そのまま始める(持ち主の端末が黙っていても遊べる。頼みは _ClaimTick が続ける)。
        private void WaitClaim(string next){
            beganCapture=Time.time; // 札を待つ間は、撮影の上限に数えない(数えると、撮らずに代役で始まる)
            if(OgeClaim._TimedOut(OgeClaim._Wait(claim,claimT,Time.time))){_Busy();return;}
            if(claimed)_Log(2,1,"席の札の返事が無い。そのまま始める");
            SendCustomEventDelayedSeconds(next,.1f);
        }
        // 持ち主の札。持ち主だけが決める(OgeGame の応援と同じ型)。先に届いた1人を持ち主にし、全員へ今の持ち主を知らせる。
        [NetworkCallable(4)]
        public void NetAsk()
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(gameObject))return;
            Ask(OgeClaim._Asked(claim,from.playerId),0);
        }
        // 持ち主が替わったら、座っている(頼んでいる途中の)本人が新しい持ち主へ名乗る。入ったばかりの人は札を知らない
        public override void OnOwnershipTransferred(VRCPlayerApi p)
        {
            Ask(OgeClaim._Moved(claim),0);
        }
        [NetworkCallable(4)]
        public void NetFree()
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(gameObject))return;
            Ask(OgeClaim._Freed(claim,from.playerId),0);
        }
        public void _ShareHolder(){
            if(!Networking.IsOwner(gameObject))return;
            SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetHolder),_Holder());
        }
        [NetworkCallable(2)]
        public void NetCheckSeat(){
            if(Networking.IsOwner(gameObject))Ask(OgeClaim._Asking(claimT,Time.time),0);
        }
        [NetworkCallable(4)]
        public void NetHolder(int who)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(from,gameObject))return;
            if(_Holder()!=who)_Log(2,3,"席の札"+(who<0?" 空き":who==player?" 座っている人":" ほかの人"));
            // 盤を握った人は席に座らないので、board のある作品は座っている人もここで知る
            Ask(OgeClaim._Heard(claim,claimT,who,Networking.LocalPlayer.playerId,expected!=null,board!=null,Time.time),who);
        }
        // 先客がいた: 座らせずに外へ出す。暗幕・ロード表示・録画・持ち主の札を閉じる(取り合いで負けた人の画面を固めない)。
        private void _Busy()
        {
            var me=Networking.LocalPlayer;
            // 申し込みが後から届いて持ち主の札を取り残すことがあるので、負けて外へ出る時も手放しを送る(持ち主は持っていない人の手放しを無視する)。
            OgeClaim._Lose(claim);Mine();
            standing=false;TiltReset();
            changing=false;sitting=false;leaving=false;recapturing=false;reseat=false;
            GiveBack(false);
            cushion.enabled=false;
            if(Utilities.IsValid(me))SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree));
            _Log(2,1,"使用中");
        }
        // 代役になる理由(撮り損ね・空の写真・読み戻しの失敗)。1回の撮影に1度だけ来る。見る側の端末でも出す。
        public void _OnRecTrouble()
        {
            OgeKiroku._Stand(rec.trouble);
        }
        // 前に遊んだ時の撮影の結果。Quest で遊んだ後に PC で入れば、PC のログで読める。
        public void _OnRecPast(){OgeKiroku._Past(rec.past);}
        public void _OnRecEnd()
        {
            if(!mine || !capture) return;
            photo=rec.capPid==player && rec.capSession!=0 && rec.lastOk;
            if(photo){
                waitingCount-=recordingCount;
                for(int i=0;i<waitingCount;i++)waitingIds[i]=waitingIds[i+recordingCount];
            }
            recordingCount=0;
            cachedBeforeJoin=photo&&!recapturePending&&waitingCount>0;
            cached=photo&&!recapturePending&&waitingCount==0;
            OgeKiroku._Photo(photo,photo?"":rec.trouble);
            capture=false;
            _ChangeSeat();
        }
        public void _ChangeSeat()
        {
            if(!mine || changing || sitting || leaving || capture || recapturing)return;
            if(!claimed){WaitClaim(nameof(_ChangeSeat));return;}
            changing=true;topTries=0;topWait=0;topRetry=0;bodyAsked=false;bodyTimes=0;bodyWas=0;
            ExitLocalSeat();
            SendCustomEventDelayedFrames(nameof(_Sit),2);
        }
        public void _Sit()
        {
            if(!mine || !changing || leaving || expected!=null)return;
            seatMode=HideMode();hideApplied=seatMode;
            EnterStation(Chair(seatMode));
        }

        private void CloseLoading(){loading._Close();if(game!=null)game._Loading(0,0);}
        public void _Seated(VRCPlayerApi p,GameObject source)
        {
            if(!AcceptSeat(p,source))return;
            cushion.enabled=false;
            sitting=true;
            if(!seatRow){seatRow=true;OgeKiroku._Seat(mine,true,game!=null?game._TraceScene():0);}
            nextSeatCheck=Time.time+4f;
            changing=false;
            if(mine&&reseat){reseat=false;LowerEye(p);exitHint.SetActive(true);if(game!=null)game._Publish();return;}
            if(mine){SeatMark(true);CloseLoading();pressT[1]=0;LowerEye(p);exitHint.SetActive(true);if(game!=null){game._Claim();game._Publish();}_Menu();}
        }
        public void _Left(VRCPlayerApi p,GameObject source)
        {
            if(!Utilities.IsValid(p))return;
            if(p.isLocal&&localSeat!=null&&localSeat.gameObject==source)localSeat=null;
            if(!p.isLocal)_Log(2,3,"席を出た知らせ "+source.name+Tag(p.playerId));
            if(player!=p.playerId||occupied!=source)return;
            occupied=null;
            // 見る台: 遊ぶ人は座った後も椅子を替える(撮影の席→遊ぶ席→高さ合わせ)。札がその人の間は空けない。本当に立った時は札の知らせ(NetHolder)・退出で空く
            if(!OgeClaim._Exited(claim,p.playerId,p.isLocal?p.playerId:-1))return;
            if(!changing&&!recapturing&&!leaving)Release();
        }
        public void _ReturnTitle(){if(mine&&game!=null)game._Card(8);}
        public void _Home()
        {
            if(!mine||!sitting||capture||leaving||game==null)return;
            PickKey("Home");
            select=0;jump=false;pointing=true;
            _SongStop();_Silence();
            _Menu();
            game._Publish();
        }
        private void _Menu()
        {
            _ApplyScene(0,mine);if(returnTitle)returnTitle.SetActive(false);
            if(game!=null)game._Title();
            if(mine&&sitting&&!capture&&!recapturing&&game!=null&&(recapturePending||(photo&&waitingCount>0))&&(opts==null||opts.device!=1))
                SendCustomEventDelayedSeconds(nameof(_TryRecapture),1.0f);
        }
        private bool seatRow; // 「座る」の行を書いた。1 回座る間に椅子を替えても 1 行だけ
        private void Release()
        {
            bool sweep=mine&&localSeat!=null;
            if(seatRow){seatRow=false;OgeKiroku._Seat(mine,false,game!=null?game._TraceScene():0);}
            _Log(2,3,"席を空ける"+Tag(player)+" 自分="+mine);
            expected=null;occupied=null;
            if(game!=null){_Silence();if(mine)game._Release();}
            if(mine)GiveBack(false);
            topFitAt=0f;
            exitHint.SetActive(false);
            if(!mine||recapturePending)cachedBeforeJoin=false;
            bool free=OgeClaim._Stand(claim)!=0;Mine();
            probeOpen=false;reseat=false;standing=false;
            if(free)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree));
            if(sweep){
                SendCustomEventDelayedSeconds(nameof(_SeatSweep),1f);
                SendCustomEventDelayedSeconds(nameof(_SeatSweep),3f);
            }
            cached=photo&&rec.capSession!=0&&!recapturePending&&waitingCount==0;
            recordingCount=0;
            recapturing=false;recapturePending=false;
            capture=false;
            cushion.enabled=false;touchBurst=false;touchA=false;touchMenu=false;_StickOff();_PadLand();
            changing=false;
            sitting=false;leaving=false;
            handle.localRotation=Quaternion.identity;
            jumpKey.localPosition=Vector3.zero;
            confirmKey.localPosition=Vector3.zero;
            backKey.localPosition=Vector3.zero;
            if(a4){a4.SetVector("_StickXY",Vector4.zero);a4.SetVector("_Lower",Vector4.zero);}
            _SongStop();
            jump=false;held=false;
            photo=false;
            actionA=false;actionB=false;OgePress._PressClear(press,pressT);OgeEntry._EntryDrop(enter,1023);
            pointing=false;select=0;axisX=0;axisY=0;
            desktopClick=false;desktopAimValid=false;
            triggerA=false;
            triggerB=false;
            horizontal=0;TiltReset();tiltKeys=0;
            vertical=0;
            lookX=0f;lookY=0f;
            _Menu();
        }
        public override void OnStationExited(VRCPlayerApi p){_Left(p,station.gameObject);}
        public override void OnPlayerLeft(VRCPlayerApi p){
            if(!Utilities.IsValid(p))return;
            for(int i=0;i<waitingCount;i++){
                if(waitingIds[i]!=p.playerId)continue;
                if(i<recordingCount)recordingCount--;
                waitingCount--;
                for(int j=i;j<waitingCount;j++)waitingIds[j]=waitingIds[j+1];
                if(waitingCount==0){
                    cached=cachedBeforeJoin&&!recapturePending;
                    cachedBeforeJoin=false;
                }
                break;
            }
            if(OgeClaim._Gone(claim,p.playerId)!=0)Release();
        }

        // リスポーン(本人の端末だけ)。この端末が本人に掛けた影響を、今の状態・順番・持ち主の返事に関係なく全部戻す。
        // ゲームの状態(持ち主・スコア)は壊れたままでもよい。持ち主の返事は待たない(Owner が居なくても、この端末だけで戻る)。
        public override void OnPlayerRespawn(VRCPlayerApi p)
        {
            if(!Utilities.IsValid(p))return;
            if(!p.isLocal){if(player==p.playerId)Release();return;}
            _Respawn();
        }
        public void _Respawn()
        {
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(me))return;
            _Log(2,2,"リスポーン: 影響を戻す");
            // 持ち主の札: 本人が持っていれば手放す(持ち主は持っていない人の手放しを無視する)
            Ask(OgeClaim._Respawn(claim,me.playerId),0);
            _Unwind(me);
            // リスポーン直後に席の遷移が遅れて届くことがあるので、少し後にもう一度降ろす(本人がまたこの台に座った後は触らない)
            SendCustomEventDelayedSeconds(nameof(_RespawnSweep),1f);
            SendCustomEventDelayedSeconds(nameof(_RespawnSweep),3f);
        }
        // ---- 遊ぶ人とワールドに掛けた影響を戻す所(ここ 1 か所) ----
        // 1 行が「戻し方 // 戻す: 何を ← 変える関数」の対。新しく何かを変えるなら、ここへ戻し方を 1 行足す。

        // 席を立つ・リスポーン・完全リセット・席の取り合いの負け・台が消えた時の全部がここを通る。
        // ゲーム(Port・Panel)が止まっていても戻るよう、台だけで戻す。何も変えていなければ何もしない。振動は 0.12 秒でひとりでに終わるので載せない。
        private void GiveBack(bool now)
        {
            // 降りた知らせ・録画の終わりの知らせが途中で返って来ても、席の切り替えや二重の解放を始めないように先に下ろす
            expected=null;occupied=null;capture=false;topFitAt=0f;
            RestoreEye();                     // 戻す: 目の高さ ← OgeDeck.LowerEye OgeDeck._TopFit
            _HideView();                      // 戻す: 本人の画面のカメラ(場面を隠した分) ← OgeTouchBoard.Cover
            if(opts!=null)opts._LetGo();      // 戻す: ワールドの BGM ← OgeLocalOptions.World OgeWorldMute._Take OgeWorldMute.Hold OgeWorldMute.OnEnable
            SeatMark(false);                  // 戻す: 座った印と、印を見て取れなくなる観戦タブレット ← OgeTablet.Occupancy OgeTablet.Launch OgeTablet.ResetVisuals
            if(rec!=null)rec._Respawn();      // 戻す: 撮影(席の行き先・カメラ・光・板) ← AvatarRecorder.GoFar AvatarRecorder.Update
            CloseLoading();                   // 戻す: 読み込みの覆い ← OgeDeck.OnStationEntered
            if(now)loading._Reset();
            PlaceSeats();                     // 戻す: 座る場所 ← *Options._Enlarge *Options.ReturnSeat
            ExitLocalSeat();                  // 戻す: 席(体の動き・トラッキングは席の Restore)と、手に持つ盤の取れる・取れない ← OgeDeck.EnterStation OgeHeld._Bind
            exitHint.SetActive(false);
        }
        private bool seatMarked; // 座った印を、この台が付けた(ほかの台に座っている人の印は消さない)
        private void SeatMark(bool on)
        {
            var me=Networking.LocalPlayer;
            if(seatMarked==on||!Utilities.IsValid(me))return;
            seatMarked=on;
            me.SetPlayerTag(SeatLock,on?"held":"");
        }
        // リスポーンと完全リセットで共通。ゲームに頼む前に、まず台だけで戻す
        private void _Unwind(VRCPlayerApi me)
        {
            GiveBack(true);
            if(board!=null)board._PutDown();
            // 録画・音・メニューなど、この台の状態(Release が持っている)
            if(mine||player==me.playerId)Release();
        }



        // 呼び口は標準のリセットスイッチ(GimmickReset)。全員の手元で 1 回ずつ呼ばれる(ローカルの呼び出し)。押せる人は GimmickReset の設定で決まる。
        // 全員の端末で、この台の座り・撮影・音・目の高さを戻し、持ち主がゲームの同期の状態を初期に戻す。パーシスタンス(PlayerData)には触らない。
        public void _ToRest()
        {
            OgeClaim._Reset(claim);
            _Log(2,1,"完全リセット");
            var me=Networking.LocalPlayer;
            if(Utilities.IsValid(me))_Unwind(me);
            if(game!=null)game._FullReset();
            // 遅れて届く席の遷移に備えて、リスポーンと同じ2回の降ろしを掛ける(本人がまた座った後は触らない)
            SendCustomEventDelayedSeconds(nameof(_RespawnSweep),1f);
            SendCustomEventDelayedSeconds(nameof(_RespawnSweep),3f);
        }
        // 通知が来なかった席だけ再試行。新しく座った時には古い予約を無視する。
        private void ExitLocalSeat(){
            if(localSeat!=null&&Utilities.IsValid(Networking.LocalPlayer))localSeat.ExitStation(Networking.LocalPlayer);
        }
        public void _SeatSweep()
        {
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(me)||mine||expected!=null)return;
            ExitLocalSeat();
        }
        public void _RespawnSweep()
        {
            if(mine||expected!=null)return;
            _SeatSweep();
            RestoreEye();
            CloseLoading();loading._Reset();
        }

        private bool PadUp(){return Input.GetKey(KeyCode.UpArrow);}
        private bool PadDown(){return Input.GetKey(KeyCode.DownArrow);}
        private bool PadLeft(){return Input.GetKey(KeyCode.LeftArrow);}
        private bool PadRight(){return Input.GetKey(KeyCode.RightArrow);}
        private bool PadJump(){return Input.GetKey(KeyCode.Return);}
        private bool PadJumpPressed(){return Input.GetKeyDown(KeyCode.Return);}
        private bool PadA(){return Input.GetKey(KeyCode.Z)||Input.GetKey(KeyCode.J);}
        private bool PadAPressed(){return Input.GetKeyDown(KeyCode.Z)||Input.GetKeyDown(KeyCode.J);}
        private bool PadB(){return Input.GetKey(KeyCode.X)||Input.GetKey(KeyCode.K)||Input.GetKey(KeyCode.B);}
        private bool PadBPressed(){return Input.GetKeyDown(KeyCode.X)||Input.GetKeyDown(KeyCode.K)||Input.GetKeyDown(KeyCode.B);}
        private bool PadInterrupt(){return Input.GetKey(KeyCode.P)||Input.GetKey(KeyCode.Backspace);}
        private bool PadInterruptPressed(){return Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Backspace);}
        private bool PadBack(){return Input.GetKey(KeyCode.Backspace);}
        private bool PadBackPressed(){return Input.GetKeyDown(KeyCode.Backspace);}
        // 生の印。撮影の間も遊びの間も読む分
        private int PadRaw()
        {
            int raw=(triggerA?1:0)|(triggerB?2:0)|(held?32:0)|(PadInterruptPressed()?4096:0);
            if(opts!=null&&opts.controller)raw|=262144|(Input.GetKeyDown(KeyCode.JoystickButton7)?65536:0);
            return raw;
        }
        // 今押している物(OgeEntry の raw)。パッドの番号は Web(exit.js)と同じ並び
        private int PadHeld()
        {
            int raw=(PadLeft()?1:0)|(PadRight()?2:0)|(PadUp()?4:0)|(PadDown()?8:0)|(held||padHeld||PadJump()?16:0)|(PadA()?32:0)|(PadB()?64:0)
                |(PadInterrupt()?128:0)|(PadBack()?192:0)|(triggerA?256:0)|(triggerB?512:0)|(Fingers()?1024:0);
            if(opts.controller)raw|=(Input.GetKey(KeyCode.JoystickButton0)?16:0)|(Input.GetKey(KeyCode.JoystickButton1)?64:0)
                |(Input.GetKey(KeyCode.JoystickButton2)?32:0)|(Input.GetKey(KeyCode.JoystickButton7)?128:0);
            return raw;
        }
        // 前の Update の後に押した物(もう離していても 1 度は効く)
        private int PadTapped()
        {
            int raw=(jump||PadJumpPressed()?16:0)|(PadAPressed()?32:0)|(PadBPressed()?64:0)|(PadInterruptPressed()?128:0)|(PadBackPressed()?192:0)
                |(actionA?256:0)|(actionB?512:0)|(touchMenu?128:0)|(touchA?32:0)|(touchBurst?OgePlay._Game(mode)?game._ABWanted()?64:32:16:0);
            if(opts.controller)raw|=(Input.GetKeyDown(KeyCode.JoystickButton0)?16:0)|(Input.GetKeyDown(KeyCode.JoystickButton1)?64:0)
                |(Input.GetKeyDown(KeyCode.JoystickButton2)?32:0)|(Input.GetKeyDown(KeyCode.JoystickButton7)?128:0);
            return raw;
        }
        // 1/60 秒に 1 回、ゲームの出口が呼ぶ。1 コマの押し
        public int _Push(){return OgeEntry._EntryPush(enter,leanX,leanY,opts.device==1?lookX:0f,opts.device==1?lookY:0f);}
        private float leanX,leanY; // スティック・指の台の倒し(キーは混ぜない)

        public override void InputJump(bool value,UdonInputEventArgs args){
            if(mine&&!standing){held=value;if(value&&sitting&&(!OgePlay._Paused(mode)||game!=null))jump=true;}}
        public override void InputMoveHorizontal(float value,UdonInputEventArgs args){if(mine&&!standing)horizontal=value;} // 盤を持つ人のスティックは歩く物

        public override void InputLookHorizontal(float value,UdonInputEventArgs args){if(mine&&!standing&&game!=null&&opts.device==1)lookX=value;}
        public override void InputLookVertical(float value,UdonInputEventArgs args){if(mine&&!standing&&game!=null&&opts.device==1)lookY=value;}
        // 上下(1 上・2 下・0 なし)。上下を遊びで使うゲーム(宣言 web.dirBits)の出口だけが読む。左右と同じ深さで入る
        public int _UpDown(){return OgePlay._StickBits(0f,axisY)>>2;}
        public override void InputMoveVertical(float value,UdonInputEventArgs args){if(mine&&!standing)vertical=value;}
        // 傾きを使うゲームだけ: VR でグリップを握った手が盤を持つ。水平は握った瞬間に 1 回だけ決める。
        // ここは手の向きと握り・放しを渡すだけ。角度・なめらかさ・持ち替えの決まりは OgePlay。
        private int tiltHold; // 0 なし・1 左・2 右
        private int tiltKeys;
        private double tiltX,tiltY,tiltBaseX,tiltBaseY,tiltFree=1; // 右・手前への度、握った時の度、放してからの秒
        private Quaternion tiltZero;
        private VRCPlayerApi.TrackingData TiltData(){
            return Networking.LocalPlayer.GetTrackingData(tiltHold==1?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
        }
        private Quaternion TiltHand(){return Quaternion.Inverse(transform.parent.rotation)*TiltData().rotation;}
        private Vector3 TiltUp(){return TiltHand()*Quaternion.Inverse(tiltZero)*Vector3.up;}
        private bool TiltLost(){return TiltData().position==Vector3.zero;}
        public override void InputGrab(bool value,UdonInputEventArgs args){
            if(!mine||board!=null||game==null||!game._TiltWanted()||!OgeExit.IsLocalVr())return; // 手に持つ盤のゲームは、盤そのものを傾ける
            TiltGrab(args.handType==HandType.LEFT?1:2,value,game._TiltLatch());
        }
        private void TiltReset(){tiltHold=0;tiltX=0;tiltY=0;tiltFree=1;}
        private void TiltGrab(int hand,bool down,bool latch){
            int next=OgePlay._TiltHold(tiltHold,hand,down,latch);
            if(next==0){if(tiltHold!=0)tiltFree=0;tiltHold=0;return;}
            if(!down)return;
            tiltBaseX=OgePlay._TiltBase(tiltX,tiltY,tiltHold!=0,tiltFree);
            tiltBaseY=OgePlay._TiltBase(tiltY,tiltX,tiltHold!=0,tiltFree);
            tiltHold=next;tiltZero=TiltHand();
        }
        private void TiltMove(double dt){
            if(tiltHold!=0&&TiltLost())TiltReset();
            bool on=tiltHold!=0;
            Vector3 up=on?TiltUp():Vector3.up;
            tiltX=OgePlay._TiltNext(tiltX,tiltBaseX+OgePlay._TiltAngle(up.x,up.y,up.z),on,tiltFree,dt);
            tiltY=OgePlay._TiltNext(tiltY,tiltBaseY+OgePlay._TiltAngle(-up.z,up.y,up.x),on,tiltFree,dt);
            if(!on)tiltFree+=dt;
        }
        private int TiltMask(){
            if(standing)return board._TiltBits();
            TiltMove(Time.deltaTime);
            int bits=OgePlay._TiltBits(OgePlay._TiltLean(tiltX),OgePlay._TiltLean(tiltY));
            if(tiltHold!=0||bits!=0)return bits;
            if(opts.device!=0)return OgePlay._TiltBits(axisX,-axisY);
            int keys=OgePlay._StickBits(axisX,axisY);
            tiltKeys=OgePlay._TiltStep(tiltKeys,keys,0);
            keys=OgePlay._TiltDirs(tiltKeys);
            double x=OgePlay._TiltX(keys),y=OgePlay._TiltY(keys);
            if(x!=0&&y!=0){x*=.70710678;y*=.70710678;}
            return OgePlay._TiltBits(x,y);
        }
        public override void InputUse(bool value,UdonInputEventArgs args)
        {
            if(!OgeExit.IsLocalVr()){
                if(!mine&&value&&game!=null&&OgeMenu._Show(game.os)){
                    // スマホの指は札で押す。札に当たらなかった時だけ、少し待って視線の中心で押す(同じ押しを 2 度にしない)。
                    if(PhoneTouch()){centerTap=true;SendCustomEventDelayedFrames(nameof(_CenterTap),3);return;}
                    int hit=DesktopHeadHit();
                    if(hit>=0)game._PointPress(hit);
                    return;
                }
                if(opts!=null&&opts.device==0&&PointGame()){PointUse(value,false);return;}
                if(mine&&value&&sitting&&!capture&&OgePlay._Menu(mode)&&game!=null)desktopClick=true;
                return;
            }
            if(standing&&board._Held())return; // 盤の Use は OgeHeld が受ける
            if(args.handType==HandType.LEFT) triggerB=value;
            else triggerA=value;
            if(PointGame()){PointUse(value,args.handType==HandType.LEFT);if(triggerA&&triggerB)PointDrop();return;} // 両手は中断の合図
            // 1 フレームの間に押して離しても、次の Update で一度だけ受ける(着席中・未着席とも共通)。
            if(value&&(!mine||(sitting&&!capture))){
                if(triggerA&&triggerB)pointing=true;
                if(triggerA)actionA=true;
                if(triggerB)actionB=true;
            }
        }

        private bool centerTap;
        public void _CenterTap(){
            if(!centerTap)return;
            centerTap=false;
            if(mine||game==null||!OgeMenu._Show(game.os))return;
            int hit=DesktopHeadHit();
            if(hit>=0)game._PointPress(hit);
        }

        public void _LeaveSeat()
        {
            if(!mine&&expected!=null){expected=null;_SeatSweep();return;}
            if(!mine || leaving || !Utilities.IsValid(Networking.LocalPlayer))return;
            leaving=true;
            if(photoBoard!=null)photoBoard._CloseList();
            // 先に予約・録画を取り消す。ExitStation 内で同期的に通知されても二重に解放しない。
            Release();
            _SeatSweep();
        }
        // 結果画面の「記念撮影」から呼ぶ: 最新ログ(0)のカードを出し、席を降りて画面の前に立つ。
        public void _PhotoLeave(){_PhotoLeaveIndex(0);}
        public void _PhotoLeaveIndex(int index)
        {
            if(!mine||photoBoard==null||!photoBoard._HasLogs())return;
            photoBoard._ShowPhoto(index);
            _LeaveSeat();
        }
        public void _Retry(){if(game!=null&&mine&&!capture&&OgePlay._Retry(mode,game._ResultReady())){PickKey("Again");select=2;pointing=false;}}
        public void _Point(){if(mine && OgePlay._Menu(mode) && !capture){if(game!=null){int primary=OgePlay._Primary(mode);PickKey(OgePlay._PrimaryHome(primary)?"Title":OgePlay._PrimaryResume(primary)?"Resume":"Start");}select=1;pointing=false;}}
        public void _Music(){if(mine&&game!=null)game._Card(5);}
        public void _Effect(){if(mine&&game!=null)game._Card(6);}

        private void Update()
        {
            if(!Utilities.IsValid(audioHub)||!audioHub.gameObject.activeInHierarchy||!audioHub.enabled)JoinAudio();
            if(audioHub==this){_StepSound();if(Time.unscaledTime>=nextCheck){_ChooseSound();_ChooseView();}}
            if(mix[0]>0)_Speak();
            if(tracing&&OgeTrace._Due(trace,_TraceNow()))_TraceMark("-");

            if(game!=null&&Time.unscaledTime>=nextHide){
                nextHide=Time.unscaledTime+.25f;
                _HearWorld();
                int hm=HideMode();
                if(hm!=hideApplied){hideApplied=hm;_HideModeChanged();}
            }
            if(expected!=null&&Time.time>=seatDeadline){
                expected=null;
                if(mine)_LeaveSeat();else _SeatSweep();
            }
            if(Time.time>=nextSeatCheck){
                nextSeatCheck=Time.time+4f;
                if(player>=0)LookBody();else{bodyWas=0;bodyAway=0;}
                Ask(OgeClaim._ClaimTick(claim,claimT,Networking.IsOwner(gameObject),Time.time),0);
                // 強制退出だけ届かず本人が既に歩き出した場合。固定席にいる間は足元が Enter にある。
                if(mine&&sitting&&localSeat!=null&&Utilities.IsValid(Networking.LocalPlayer)
                    &&Vector3.Distance(Networking.LocalPlayer.GetPosition(),localSeat.stationEnterPlayerLocation.position)>.5f){
                    _LeaveSeat();return;
                }
            }
            if(mine&&topFitAt>0f&&Time.time>=topFitAt)_TopFit();
            if(mine&&sitting&&!changing&&!leaving&&!recapturing&&!capture&&seatMode==OgeHideMode.Top&&!Showing()&&OgePlay._BodyRedo(bodyAsked,bodyTimes,mode)){bodyAsked=false;bodyTimes++;Reseat(.25f);}
            RefreshPanels();
            if(!mine){
                if(!triggerA&&!triggerB){actionA=false;actionB=false;pointing=false;}
                return;
            }
            if(capture){
                // 撮影の上限を過ぎても終わらない時は、撮影をやめて代役で遊ぶ(ロードが進まない固まりを残さない・席から降ろさない)。
                if(Time.time>beganCapture+rec.maxTotal+8f){rec._GiveUp();_OnRecEnd();return;}
                int rawOut=PadRaw()|(touchMenu?524288:0);touchMenu=false;
                int pose=Mathf.Max(shownPose,Mathf.Min(rec._LoadingPose(),rec.frames.Length-1)); // 戻らない・全部を超えない
                if(pose!=shownPose){shownPose=pose;if(game!=null)game._Loading(pose+1,rec.frames.Length);}
                OgeEntry._EntrySee(enter,PadHeld(),true);OgeEntry._EntryDrop(enter,1023); // 撮影の間から押したままの物は、離すまで効かない
                int device=game!=null?opts.device:0;
                bool quit=OgePress._PressShooting(press,pressT,rawOut,Time.unscaledDeltaTime,device);
                if(quit){_LeaveSeat();return;}
                if(Time.time>beganCapture+2f && rec.rPhase==0 && !rec.lastOk)_OnRecEnd();
                return;
            }
            if(!sitting&&!leaving&&game!=null){
                OgeEntry._EntrySee(enter,PadHeld(),_PanelFocus()>=0); // 座り直しの間に押した物は、座った後の 1 コマ目に届く
                if(!reseat)OgeEntry._EntryDrop(enter,1023); // 初めて座る前から押していた物(椅子を押した引き金など)は、離すまで効かない
            }
            if(!sitting||leaving||game==null)return;
            if(probeOpen){jump=false;select=0;OgeEntry._EntrySee(enter,PadHeld(),true);OgeEntry._EntryDrop(enter,1023);pointing=true;desktopClick=false;return;}
            PointSwap();
            bool pointGame=PointGame();
            if(pointGame)PointMove();else{PointDrop();_PointCancel();}
            if(opts.device==0){
                if(pointGame)desktopClick=false;
                else if(OgePlay._Game(mode)){desktopClick=false;desktopAimValid=false;}
                else{
                    var head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                    var root=transform.parent;
                    Vector3 o=root.InverseTransformPoint(head.position);
                    Vector3 dir=root.InverseTransformDirection(head.rotation*Vector3.forward);
                    Vector2 aim=_StepDesktopAim(o,dir);
                    bool moved=desktopAimValid&&(aim-desktopAim).sqrMagnitude>4f;
                    desktopAim=aim;desktopAimValid=true;
                    bool clicked=desktopClick&&!pointing&&select==0;
                    desktopClick=false;
                    game._DesktopPoint(aim,true,moved,clicked);
                    if(!mine||leaving){jump=false;select=0;return;}
                }
            }else desktopClick=false;
            Vector2 lean=PadPull(game._TiltWanted()?2:game._UpDownWanted()?1:0,horizontal,vertical);
            axisX=OgePress._PressLean(lean.x,PadRight(),PadLeft());
            axisY=OgePress._PressLean(lean.y,PadUp(),PadDown());
            float mag=OgePress._PressScale(axisX,axisY);
            axisX/=mag;axisY/=mag;
            leanX=lean.x;leanY=lean.y;
            int now=PadHeld(),tap=PadTapped();
            bool byRay=pointing||pointGame||_PanelFocus()>=0; // 引き金で指している
            if((tap&~now)!=0)OgeEntry._EntrySee(enter,now|tap,byRay);
            OgeEntry._EntrySee(enter,now,byRay);
            bool signal=(tap&240)!=0||OgePlay._StickBits(horizontal,0f)!=0;
            tap|=now;
            if((tap&16)!=0&&(jump||PadJumpPressed()||touchBurst))keyUntil=Time.time+.11f;
            if((tap&32)!=0||select==1)confirmUntil=Time.time+.11f;
            actionA=triggerA;actionB=triggerB;
            handle.localRotation=Quaternion.Euler(15f*axisY,0,-15f*axisX);
            jumpKey.localPosition=Time.time<keyUntil?Vector3.down*.004f:Vector3.zero;
            confirmKey.localPosition=(actionA || Time.time<confirmUntil)?Vector3.down*.004f:Vector3.zero;
            backKey.localPosition=(actionB || (tap&192)!=0)?Vector3.down*.004f:Vector3.zero;
            if(a4){
                a4.SetVector("_StickXY",new Vector4(axisX,axisY,0f,0f));
                a4.SetVector("_Lower",new Vector4(
                    Mathf.Clamp01(-jumpKey.localPosition.y/.004f),
                    Mathf.Clamp01(-confirmKey.localPosition.y/.004f),
                    Mathf.Clamp01(-backKey.localPosition.y/.004f),0f));
            }
            touchMenu=false;touchBurst=false;touchA=false;jump=false;actionA=false;actionB=false;
            BoardWatch(opts.device==2&&!pointGame&&OgePlay._Watch(mode,game._Live()),signal);
            int tilt=game._TiltWanted()?TiltMask():0; // メニュー中は手を追うだけで、送らない
            int target=OgeMenu._Point(select);
            select=0;
            if(target!=-1)game.card=target;
            if((tap&255)!=0||OgePlay._StickBits(leanX,leanY)!=0)panelHover=-2;
            if(!triggerA&&!triggerB)pointing=false;
            if(game._Koma(OgePlay._Game(mode)?tilt:0,_PanelFocus()))_LeaveSeat();
        }
    }
}

