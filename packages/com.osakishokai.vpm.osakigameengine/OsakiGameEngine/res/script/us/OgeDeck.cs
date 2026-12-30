using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)] // ネットワークイベント(NetAsk・NetHolder・NetFree)を送受するため None は不可(VRChat 公式: None では SendCustomNetworkEvent が働かない)
    public class OgeDeck : OgeDeckSeat
    {
        private bool held;
        public void _Transition(){if(game!=null)OgeMenu._Enter(game.os,OgePlay._Delay());}
        public void _ApplyScene(int value,bool show){
            topRetry=OgeClaim._SeatAgain(topRetry,mode,value);
            mode=value;
            if(menu.activeSelf!=show)menu.SetActive(show);
        }
        public int[] levels = {1,1,1,1,1};
        [System.NonSerialized] public int best;
        [System.NonSerialized] public bool probeOpen;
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
        private bool pointing;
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
        protected override bool Phone(){return game!=null&&mine&&opts.device==2;}
        protected override bool PhoneGame(){return Phone()&&_Sits()&&OgePlay._Game(mode);}
        protected override void BoardDevice(int inputCode){if(opts!=null)opts._Method(inputCode);}
        protected override void BoardPoint(){}
        protected override void BoardCover(){if(Utilities.IsValid(audioHub))audioHub._ChooseView();}
        public void _Reserve(){if(game!=null&&mine){pointing=true;jump=false;select=0;}}

        // ---- 指して選ぶ(規則に _PointNo を書いたゲームだけ)。どの入口も画面 960×540 の点にして渡すだけ。当たり判定は置かない ----
        // デスクトップ = メニューと同じ視線の印、VR = 押した手の線と画面の面、スマホ = 絵の上の透明な板(OgeTouchBoard の _PointOn)
        private bool pointLeft,pointDown;
        private bool PointGame(){return game!=null&&mine&&sitting&&!leaving&&!capture&&OgePlay._Game(mode)&&game._PointWanted();}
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
            game._PointAt(at.x,at.y,down?1:2);
        }
        private void PointDrop(){if(!pointDown)return;pointDown=false;game._PointAt(-1f,-1f,3);}
        // 「動かす」と「指して選ぶ」が替わった: 触ったままの指・釦と、引いたままの引き金は、離すまで効かない
        private bool pointWas;
        private void PointSwap()
        {
            bool now=game._PointWanted();
            if(now==pointWas)return;
            pointWas=now;
            _StickOff();_PadDrop();_PointCancel();PointDrop();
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
            game._PointAt(at.x,at.y,0);
        }
        protected override OgeGame PointTarget(int act){return game==null||!mine||act!=3&&!PointGame()?null:game;}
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
            return game!=null&&game.os!=null&&OgeMenu._Show(game.os)
                &&OgePlay._PanelOn(OgeExit.IsLocalVr()||PhoneTouch(),mine,_Sits(),leaving||capture||probeOpen,opts.device==1);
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
            int dev=show?opts.device:0;
            int rows=show&&OgeMenu._List(game.os)&&photoBoard!=null?photoBoard._LogCount():0;
            if(view!=panelView||mask!=panelMask||dev!=panelDevice||rows!=panelRows){
                panelHover=-2;
                panelView=view;panelMask=mask;panelDevice=dev;panelRows=rows;
                int old=panelUsed;
                panelUsed=0;
                int n=game._Cards()*6;
                var card=game.hitCards;
                for(int i=0;i<n;i+=6)PlacePanel((int)card[i],new Vector4(card[i+2],card[i+3],card[i+4],card[i+5])); // 四角の無い札(幅 0)は、置かれない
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
            if(panelHover==-2||!PanelVisible()||OgeMenu._View(game.os)!=panelView||OgeMenu._Cards(game.os)!=panelMask||opts.device!=panelDevice)return -2;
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
            if(OgeMenu._View(game.os)!=panelView||OgeMenu._Cards(game.os)!=panelMask||opts.device!=panelDevice)return;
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

        private const string AnchorName="__Ozaq_OGE_Audio_1";
        [System.NonSerialized] public OgeDeck audioHub;
        [System.NonSerialized] public bool wantsSong,audible;
        [System.NonSerialized] public Transform watchPanel;
        private OgeDeck[] decks=new OgeDeck[0];
        // 音: 全OGEでBGM2+効果音8(5 にしたら音が足りず、昨夜の 8 に戻した)。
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
        private float viewFar; // 見る人の頭から画面まで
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
            int free=-1; // 消えた台の場所が前に在っても、登録済みの台を 2 回入れない
            for(int j=0;j<decks.Length;j++){
                if(decks[j]==unit)return;
                if(free<0&&!Utilities.IsValid(decks[j]))free=j;
            }
            if(free>=0){decks[free]=unit;return;}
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
            _SongDo(songAt,OgeLevel._Plays(go)?1:OgeLevel._Wakes(go)?2:0,-1f,OgeLevel._Music(loud));
            _Speak();
        }
        public void _ApplyVolumes()
        {
            _SongDo(songAt,0,-1f,OgeLevel._Music(loud));
            _Speak();
        }
        // 効果音: OSに聞いて、言われた口を _Do で動かす
        private void _Speak()
        {
            OgeLevel._Target(loud,soundTarget);
            OgeMix._Frame(mix,mixLen,started,ends,ask,how,note,loud,Time.unscaledTime,effectBudget);
            if(tracing)for(int i=0;i<EffectLimit;i++)if(!effects[i]&&ask[i]>1)OgeTrace._Heard(trace,ask[16+i],9,0);
            _Do(ask,how);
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
                if(!d.gameObject.activeInHierarchy||!d.enabled||d.audioHub!=this)continue;
                Vector3 delta=d.bus.screen.transform.position-head.position;
                float dist=delta.magnitude;
                float dot=dist>0.001f?Vector3.Dot(forward,delta/dist):1f;
                float td=0f,tdot=0f;
                if(d.watchPanel){
                    Vector3 tablet=d.watchPanel.position-head.position;
                    td=tablet.magnitude;
                    if(td>0.001f)tdot=Vector3.Dot(forward,tablet/td);
                }
                d.viewSeen=OgeViewOs._Look(covered,dist,dot,td,tdot);
                d.viewFar=dist;
                d.viewWeight=OgeViewOs._LookWeight(covered,dist,dot,td,tdot);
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
                    d._Seen().sortingOrder=OgeViewOs._Front(tier)?-1:0;
                    if(Utilities.IsValid(d.game))d.game._ViewTier(tier);
                }
                d.thinTurn=i; // 台ごとにずらし、何台も在る時に同じコマへ集めない
                d.thinEvery=OgeViewOs._ThinEvery(d.mine,tier,d._Vacant(),d.viewFar);
                // 前の雛形で組んだゲームは、段 0 で自分の画面を消す。同じコマのうちに戻す
                if(!d._Seen().enabled)d._Seen().enabled=true;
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
            if(now&&music){_SongDo(songAt,1,-1f,OgeLevel._Music(loud));_Speak();}
        }
        public void _SongContinue()
        {
            _TraceMark("再開");
            bool now=OgeLevel._Continue(loud);wantsSong=true;
            if(Utilities.IsValid(audioHub))audioHub._ChooseSound();
            if(now&&music){_SongDo(songAt,2,-1f,OgeLevel._Music(loud));_Speak();}
        }
        // 曲が何本もあるゲーム。口は music 1 つ。いつ・どの曲へ・頭からか・大きさは OgeLevel._SongTurn。
        // ここは言われた曲を鳴らし、止めた所を覚えるだけ。番号・音量・下げる量は Panel の _Song が毎フレーム渡す
        private int songWant,songCue;
        private float songVolume=1f,songDuck;
        public void _Songs(AudioClip[] list){songWant=0;_SongList(list);if(list!=null)OgeLevel._Song(loud,0f);}
        public void _SongPick(int id,float volume,float duck,int cue){songWant=id;songVolume=volume;songDuck=duck;songCue=cue;}
        private void _SongTurn(float dt)
        {
            bool ready=songWant>=0&&songWant<songs.Length&&songs[songWant]!=null;
            int go=OgeLevel._SongTurn(loud,mode,songWant,ready,songVolume,songDuck,songCue,dt),next=OgeLevel._SongId(loud);
            bool play=next!=songAt&&wantsSong;
            _SongDo(next,OgeLevel._SongFlags(play,go),-1f,OgeLevel._Music(loud));
            if(play)OgeLevel._SongPlayed(loud);
        }

        // 見る側(loose)は速さを少し変えて溜まりを保つので、大きくずれた時だけ合わせる(細かく合わせると音が切れる)
        public void _SongFollow(double at,double gain,bool loose)
        {
            OgeLevel._SongAt(loud,at,gain);
            if(!music||!music.isPlaying||!music.clip||!OgePlay._SongFar(music.time,(float)at,loose))return;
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
            rumbleSide=OgePlay._RumbleSide(rumble,kind,side,rumbleSide);
            bool ok=OgePlay._RumbleOk(mine,OgePlay._Title(mode),OgePlay._Paused(mode),!_Sits()||leaving||capture);
            int on=OgePlay._RumbleStep(rumble,kind,ms,ok),before=rumbleCalls;
            if(on>0)rumbleCalls+=_Shake(rumbleSide,on,OgePlay._RumbleForce(rumble[0],rumble[2]-1),OgePlay._RumbleFine(rumble[0]));
            if(tracing&&kind>0)OgeTrace._Heard(trace,OgeTrace._Tag(trace,1,kind),!ok?12:on<=0||rumble[2]!=1?13:rumbleCalls==before?11:0,0);
            // 揺れの始まりに 1 行だけ(刻みごと・毎フレームは出さない)。回数は揺らす口を呼んだ累計。OGE_DEBUG の時だけ出る
            if(on>0&&rumble[2]==1)OsakiGameEngineLogger.Warn("振動 種類="+rumble[0]+" 端末="+OgeExit.RumbleName(opts.device)+" タッチ="+(opts.device==2)+" 呼んだ回数="+rumbleCalls);
        }
        public void _SongPause(){OgeLevel._Halt(loud);wantsSong=false;music.Pause();_TraceMark("中断");}
        public void _SongStop(){OgeLevel._Halt(loud);wantsSong=false;music.Stop();}
        [HideInInspector] public GameObject returnTitle;
        private void OnDestroy(){ThinOff();}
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
        // 混ぜ方の判断は OgeMix。ここは入れ物を持つだけ
        private int[] mix=new int[OgeMix._Size()];
        private float[] mixLen=new float[OgeMix._LenSize()];
        private double[] started=new double[EffectLimit];
        private double[] ends=new double[EffectLimit];
        private int[] ask=new int[OgeMix._AskSize()];
        private float[] how=new float[OgeMix._HowSize()];
        private int[] note=new int[OgeMix._NoteSize()];
        private void InitVoices()
        {
            _Mouths(bus.screen.transform.position); // 音は画面の真ん中から出す(台の根元は床なので、画面の前に立つ人から遠い)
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
        public override void _Silence()
        {
            OgeMix._Quiet(mix,ends,note);_Told();
            _Hush();
        }
        // level = 宣言の大きさ。Panel の _SoundLevel が返す
        public void _Enqueue(AudioClip sound,int rank){_Queue(_Number(sound),sound,rank,1f,0,100,100);}
        public void _Enqueue(AudioClip sound,int rank,float level){_Queue(_Number(sound),sound,rank,level,0,100,100);}
        // 番号を言わない頼み(札の音)の番号。前に頼まれた物ならその番号
        private int _Number(AudioClip sound)
        {
            int free=0; // 同じ音が、空きより下に在る事もある。全部見てから空きを使う
            for(int i=511;i>0;i--){if(sounds[i]==sound)return i;if(free==0&&sounds[i]==null)free=i;}
            return free;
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
        public override void _Log(int channel,int level,string line)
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
            watchPanel=transform.parent.Find("OgeTablet/Grip");
            JoinAudio();
            SeatHint(game!=null);
            var cabinet=transform.parent.Find("OGE_Cabinet");
            if(cabinet)a4=cabinet.GetComponent<Renderer>().material;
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
                PlaceSeats();
                rec._Own();
                InitVoices();game._Attach(this);
                InteractionText=game._Name();
                if(OgeExit.IsMobilePlatform())_Thin();
            }
        }
        public void _Thin(){ThinOn(bus.screen);}
        public override void PostLateUpdate(){ThinTick(bus.screen);}
        public void _ReturnTitle(){if(mine&&game!=null)game._Card(8);}
        public void _Home()
        {
            if(game==null||!OgePlay._HomeOk(mine,_Sits(),capture||leaving))return;
            PickKey("Home");
            // 何を、どの順でするかは OS が言う
            for(int i=0;OgePlay._HomeJob(i)!=0;i++){
                int job=OgePlay._HomeJob(i);
                if((job&1)!=0)_Reserve();
                if((job&2)!=0)_SongStop();
                if((job&4)!=0)_Menu();
                if((job&8)!=0)game._Publish();
            }
        }
        // 席を離れる前から引いている引き金は、離しても押した事にしない(引き金は、離した時に A か B になる)
        protected override void SeatDropTrigger(){OgeEntry._EntrySee(enter,PadHeld(),false);OgeEntry._EntryDrop(enter,768);}
        protected override void SeatHome(){pressT[1]=0;}
        // 席が空いた: 押しと、台のスティック・ボタンの模型を休みの形へ
        protected override void SeatRest()
        {
            probeOpen=false;
            _StickOff();_PadDrop();
            KeyRest();
            _SongStop();
            jump=false;held=false;
            actionA=false;actionB=false;OgePress._PressClear(press,pressT);OgeEntry._EntryDrop(enter,1023);
            pointing=false;select=0;axisX=0;axisY=0;
            desktopClick=false;desktopAimValid=false;
            triggerA=false;
            triggerB=false;
            horizontal=0;
            vertical=0;
            lookX=0f;lookY=0f;
        }
        protected override void _Menu()
        {
            _ApplyScene(0,mine);if(returnTitle)returnTitle.SetActive(false);
            if(game!=null)game._Title();
            RetakeLater();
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
            int raw=padHeld|(PadLeft()?1:0)|(PadRight()?2:0)|(PadUp()?4:0)|(PadDown()?8:0)|(held||PadJump()?16:0)|(PadA()?32:0)|(PadB()?64:0)
                |(PadInterrupt()?128:0)|(PadBack()?192:0)|(triggerA?256:0)|(triggerB?512:0)|(Fingers()?1024:0);
            if(opts.controller)raw|=(Input.GetKey(KeyCode.JoystickButton0)?16:0)|(Input.GetKey(KeyCode.JoystickButton1)?64:0)
                |(Input.GetKey(KeyCode.JoystickButton2)?32:0)|(Input.GetKey(KeyCode.JoystickButton7)?128:0);
            return raw;
        }
        // 前の Update の後に押した物(もう離していても 1 度は効く)
        private int PadTapped()
        {
            int raw=padTap|(jump||PadJumpPressed()?16:0)|(PadAPressed()?32:0)|(PadBPressed()?64:0)|(PadInterruptPressed()?128:0)|(PadBackPressed()?192:0)
                |(actionA?256:0)|(actionB?512:0);
            if(opts.controller)raw|=(Input.GetKeyDown(KeyCode.JoystickButton0)?16:0)|(Input.GetKeyDown(KeyCode.JoystickButton1)?64:0)
                |(Input.GetKeyDown(KeyCode.JoystickButton2)?32:0)|(Input.GetKeyDown(KeyCode.JoystickButton7)?128:0);
            return raw;
        }
        // 1/60 秒に 1 回、ゲームの出口が呼ぶ。1 コマの押し
        public int _Push(){return OgeEntry._EntryPush(enter,leanX,leanY,opts.device==1?lookX:0f,opts.device==1?lookY:0f);}
        private float leanX,leanY; // スティック・指の台の倒し(キーは混ぜない)

        public override void InputJump(bool value,UdonInputEventArgs args){
            if(mine){held=value;if(value&&OgePlay._JumpOk(mode,sitting,game!=null))jump=true;}}
        public override void InputMoveHorizontal(float value,UdonInputEventArgs args){if(mine)horizontal=value;}

        public override void InputLookHorizontal(float value,UdonInputEventArgs args){if(mine&&game!=null&&opts.device==1)lookX=value;}
        public override void InputLookVertical(float value,UdonInputEventArgs args){if(mine&&game!=null&&opts.device==1)lookY=value;}
        // 上下(1 上・2 下・0 なし)。上下を遊びで使うゲーム(宣言 web.dirBits)の出口だけが読む。左右と同じ深さで入る
        public int _UpDown(){return OgeEntry._StickBits(0f,axisY)>>2;}
        public override void InputMoveVertical(float value,UdonInputEventArgs args){if(mine)vertical=value;}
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
                if(value&&game!=null&&OgePlay._ClickOn(mode,mine,sitting,capture))desktopClick=true;
                return;
            }
            if(args.handType==HandType.LEFT) triggerB=value;
            else triggerA=value;
            // 1 フレームの間に押して離しても、次の Update で一度だけ受ける(着席中・未着席とも共通)。
            int use=OgeEntry._EntryGrip(value,triggerA&&triggerB,PointGame(),OgePlay._PressOk(mine,sitting,capture));
            if((use&1)!=0)PointUse(value,args.handType==HandType.LEFT);
            if((use&2)!=0)PointDrop();
            if((use&4)!=0)pointing=true;
            if((use&8)!=0){if(triggerA)actionA=true;if(triggerB)actionB=true;}
        }

        private bool centerTap;
        public void _CenterTap(){
            if(!centerTap)return;
            centerTap=false;
            if(mine||game==null||!OgeMenu._Show(game.os))return;
            int hit=DesktopHeadHit();
            if(hit>=0)game._PointPress(hit);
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
        private string[] primaryKeys={"Title","Start","Resume"}; // OS の主の釦の役の番号(OgePlay._Primary)順に並べた、スマホの板(PhonePad)の中の物の名前
        public void _Point(){if(OgePlay._DecideOk(mode,mine,capture)){if(game!=null)PickKey(primaryKeys[OgePlay._Primary(mode)]);select=1;pointing=false;}}
        public void _Music(){if(mine&&game!=null)game._Card(5);}
        public void _Effect(){if(mine&&game!=null)game._Card(6);}

        private float nextHear;
        private void Update()
        {
            if(!Utilities.IsValid(audioHub)||!audioHub.gameObject.activeInHierarchy||!audioHub.enabled)JoinAudio();
            if(audioHub==this){_StepSound();if(Time.unscaledTime>=nextCheck){_ChooseSound();_ChooseView();}}
            if(mix[0]>0)_Speak();
            if(tracing&&OgeTrace._Due(trace,_TraceNow()))_TraceMark("-");

            if(game!=null&&Time.unscaledTime>=nextHear){nextHear=Time.unscaledTime+.25f;_HearWorld();}
            if(SeatTick())return;
            RefreshPanels();
            if(!mine){
                if(!triggerA&&!triggerB){actionA=false;actionB=false;pointing=false;}
                return;
            }
            if(capture){
                if(ShootOver())return;
                int rawOut=PadRaw()|((padTap&128)!=0?524288:0);padTap=0;
                ShootShow();
                OgeEntry._EntrySee(enter,PadHeld(),true);OgeEntry._EntryDrop(enter,1023); // 撮影の間から押したままの物は、離すまで効かない
                int device=game!=null?opts.device:0;
                bool quit=OgeClaim._ShootLeave(OgePress._PressHold(press,pressT,rawOut,Time.unscaledDeltaTime,device));
                if(quit){_LeaveSeat();return;}
                ShootEnd();
                return;
            }
            if(!sitting&&!leaving&&game!=null){
                OgeEntry._EntrySee(enter,PadHeld(),_PanelFocus()>=0); // 座り直しの間に押した物は、座った後の 1 コマ目に届く
                if(!reseat){OgeEntry._EntryDrop(enter,1023);padTap=0;} // 初めて座る前から押していた物(椅子を押した引き金など)は、離すまで効かない
            }
            if(!sitting||leaving||game==null)return;
            if(probeOpen){jump=false;padTap=0;select=0;OgeEntry._EntrySee(enter,PadHeld(),true);OgeEntry._EntryDrop(enter,1023);pointing=true;desktopClick=false;return;}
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
                    bool moved=desktopAimValid&&OgePlay._AimMoved(aim.x-desktopAim.x,aim.y-desktopAim.y);
                    desktopAim=aim;desktopAimValid=true;
                    bool clicked=OgeEntry._EntryClick(desktopClick,pointing,select!=0);
                    desktopClick=false;
                    game._DesktopPoint(aim,true,moved,clicked);
                    if(!mine||leaving){jump=false;padTap=0;select=0;return;}
                }
            }else desktopClick=false;
            Vector2 lean=PadPull(game._UpDownWanted(),horizontal,vertical);
            axisX=OgePress._PressLean(lean.x,PadRight(),PadLeft());
            axisY=OgePress._PressLean(lean.y,PadUp(),PadDown());
            float mag=OgeEntry._EntryRound(axisX,axisY);
            axisX/=mag;axisY/=mag;
            leanX=lean.x;leanY=lean.y;
            int now=PadHeld(),tap=PadTapped();
            bool byRay=OgePlay._ByRay(pointing,pointGame,_PanelFocus());
            if((tap&~now)!=0)OgeEntry._EntrySee(enter,now|tap,byRay);
            OgeEntry._EntrySee(enter,now,byRay);
            bool signal=OgePlay._Stirred(tap,OgeEntry._StickBits(horizontal,0f));
            tap|=now;
            // 筐体の釦の沈み方: 跳ぶは今押した時だけ、A は押した時か主の釦を選んだ時、握っている間は引き金のまま
            KeyShow(axisX,axisY,(tap&16)!=0&&(jump||PadJumpPressed()||(padTap&16)!=0),(tap&32)!=0||select==1,triggerA,triggerB||(tap&192)!=0);
            padTap=0;jump=false;actionA=false;actionB=false;
            BoardWatch(OgePlay._WatchBoard(Phone(),pointGame,mode,game._Live()),signal);
            int target=OgeMenu._Point(select);
            select=0;
            if(target!=-1)game.card=target;
            if(OgePlay._RayYield(tap,OgeEntry._StickBits(leanX,leanY)))panelHover=-2;
            if(!triggerA&&!triggerB)pointing=false;
            if(game._Koma(_PanelFocus()))_LeaveSeat();
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.5.2
