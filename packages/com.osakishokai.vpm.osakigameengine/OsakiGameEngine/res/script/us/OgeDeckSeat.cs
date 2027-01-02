using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    // 台の、VRChat にしか無い事(OGE の芯 5 章「プラットフォーム専用処理」): 席・札の便り・アバターの撮影の段取り・目の高さ・掛けた影響を戻す所。
    // 1 人かどうか・いつ撮るかの決まりは OgeClaimと OgeTake。押し・絵・音は知らず、下の口で台(OgeDeck)に頼む
    public abstract class OgeDeckSeat : OgeTouchBoard
    {
        public abstract void _Log(int channel,int level,string line);
        public abstract void _Silence();
        protected abstract void _Menu();          // 題の画面へ
        protected abstract void SeatHome();       // 遊ぶ席に着いた
        protected abstract void SeatRest();       // 席が空いた: 押しと模型と曲を休みの形へ
        protected abstract void SeatDropTrigger();// 座り直しの前に、引いたままの引き金を捨てる

        // 差し込んだゲーム(土台の口 OgeGame)。
        [HideInInspector,UnityEngine.Serialization.FormerlySerializedAs("star")] public OgeGame game;
        // 記念撮影と直近結果のログ(OGE 標準)。
        [HideInInspector] public OgePhotoBoard photoBoard;
        protected OgeLocalOptions opts;
        public OgeBus bus;
        public AvatarRecorder rec;
        public AvrcLoading loading;
        protected int shownPose;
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
        protected int topRetry; // 天板へ動かない体を座り直させた回数(続けて動かなかった数。動いた・新しく座った・アバターか体の大きさが替わったら 0 から。題へ戻ったら _SeatAgain)
        protected int bodyWas,bodyAway,bodyTimes; // 見える体の置き場(0 = 読めない)・天板に居ない回数・頼まれて座り直した回数
        protected bool bodyAsked;
        private int bodySeen; // 見る端末の画面に、遊ぶ人の体が続けて写っていた回数
        protected float topFitAt,topLastEye;
        private OgeHideMode hide;
        protected float nextHide,hideSearch;
        protected int hideApplied,seatMode=1;
        protected bool reseat;
        // ---- 台のスティックとボタンの模型(ワールドに置いた台にしか無い)。遊ぶ人の押しに合わせて動かす ----
        public Transform handle;
        public Transform jumpKey;
        public Transform confirmKey;
        public Transform backKey;
        protected Material a4; // 光る筐体の材質。無ければ模型だけ
        private float keyUntil,confirmUntil; // 短い押しでも、目に見える間は沈める
        // x・y = スティックの倒し。jumped・confirmed = 今押した・confirm・back = 押している
        protected void KeyShow(float x,float y,bool jumped,bool confirmed,bool confirm,bool back)
        {
            if(jumped)keyUntil=Time.time+.11f;
            if(confirmed)confirmUntil=Time.time+.11f;
            KeyPose(x,y,Time.time<keyUntil,confirm||Time.time<confirmUntil,back);
        }
        protected void KeyRest(){KeyPose(0f,0f,false,false,false);}
        private void KeyPose(float x,float y,bool jump,bool confirm,bool back)
        {
            handle.localRotation=Quaternion.Euler(15f*y,0,-15f*x);
            jumpKey.localPosition=jump?Vector3.down*.004f:Vector3.zero;
            confirmKey.localPosition=confirm?Vector3.down*.004f:Vector3.zero;
            backKey.localPosition=back?Vector3.down*.004f:Vector3.zero;
            if(!a4)return;
            a4.SetVector("_StickXY",new Vector4(x,y,0f,0f));
            a4.SetVector("_Lower",new Vector4(jump?1f:0f,confirm?1f:0f,back?1f:0f,0f));
        }
        protected int HideMode(){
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
        public BoxCollider cushion;
        protected bool changing;
        // 椅子に体が着いているか。体と椅子を動かす所・押しを受ける所だけが見る(座り直しの間は体が椅子に無いので偽)
        [System.NonSerialized] public bool sitting;
        // 本人が座っているか。座り直し(椅子の都合で 2 コマ〜1 秒離れる)は降りたのではないので、その間も真。画面と記録はこちらを見る
        public bool _Sits(){return mine&&(sitting||reseat);}
        protected bool leaving;
        protected bool recapturing;
        // 誰に写真を渡せていないか・撮り直しの予約は OgeTake。離席しても未受取の人は残す
        protected int[] take=new int[OgeTake._Size()];
        private float[] takeT=new float[1];
        private bool AtTitle(){return OgePlay._Title(mode);}
        protected bool InVr(){return opts!=null&&opts.device==1;}
        public GameObject menu;
        [System.NonSerialized] public int mode;
        [System.NonSerialized] public bool mine;
        protected bool capture;
        protected float beganCapture;
        // 1つの筐体は同時に1人。持ち主(Owner)が先に届いた1人を holder にし、全員へ知らせる。
        // 負けた人は座らず外へ出る。撮影は持ち主になってから始める(録画の部品を2人で取り合わない)。
        // 札の決まりは OgeClaim。始まりの値は _Init と同じ(Start の前に知らせが来ても空席に見える)
        protected int[] claim={-1,-1,-1,0,0,0,0,0};
        protected float[] claimT={0f,0f,-99f,-99f,-99f}; // 始まりの値は OgeClaim._Init と同じ
        protected int player{get{return OgeClaim._Player(claim);}}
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
        protected void Ask(int ask,int who){
            Mine();
            if((ask&1)!=0)Release();
            if((ask&2)!=0){OgeClaim._Sitter(claim,who);if(rec!=null)rec._TryCached(who);}
            if((ask&4)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetAsk));
            else if((ask&8)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree),OgeClaim._Stamp(claim));
            else if((ask&16)!=0)_LeaveSeat();
            else if((ask&32)!=0)_Busy();
            else if((ask&64)!=0)_ShareHolder();
            else if((ask&128)!=0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetCheckSeat));
            else if((ask&256)!=0)SendCustomEventDelayedSeconds(nameof(_AskLate),1f);
        }
        public void _AskLate(){Ask(OgeClaim._Moved(claim,claimT,false,Time.time),0);} // まだ座っていれば、もう 1 度名乗る
        // mine はほかの部品も読むので、札の写しとして残す。書くのはここだけ
        private void Mine(){mine=OgeClaim._Mine(claim);}
        protected float seatDeadline,nextSeatCheck;
        private GameObject occupied;
        protected VRCStation expected,localSeat;
        protected GameObject exitHint;
        // 降り方の札を見つけて、置き場所へ。ゲームの在る台は、ゲームの画面に重ならない所
        protected void SeatHint(bool playable)
        {
            exitHint=transform.parent.Find("ExitHint").gameObject;
            var caption=exitHint.GetComponent<RectTransform>();
            caption.sizeDelta=new Vector2(398f,58f);
            caption.localPosition=playable
                ?new Vector3(OgeBus.ExitHintGameOffsetX,OgeBus.ScreenCenterY+OgeBus.ExitHintGameOffsetY,OgeBus.ScreenZ+OgeBus.ExitHintGameOffsetZ)
                :new Vector3(OgeBus.ExitHintOffsetX,OgeBus.ScreenCenterY+OgeBus.ExitHintOffsetY,OgeBus.ScreenZ+OgeBus.ExitHintOffsetZ);
        }
        private float eyeBefore,eyeInSeat,eyeBack; // 前の・席で下げた・戻された高さ
        private int eyeAgain;                      // 続けて同じ高さへ戻された数
        protected bool eyeChanged;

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
                float gap=Showing()?0f:OgeClaim._SeatGap(topRetry,mode);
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
        protected bool Showing(){return OgeMenu._List(game.os)||OgeMenu._CardOpen(game.os);}
        // 座り直しのために席を離れる。前から引いている引き金は、離しても押した事にしない(引き金は、離した時に A か B になる)
        private void Away()
        {
            reseat=true;sitting=false;changing=true;
            SeatDropTrigger();
            ExitLocalSeat();
        }
        // 席を空けてから、同じ道で座り直す
        protected void Reseat(float gap)
        {
            Away();
            SendCustomEventDelayedSeconds(nameof(_Sit),gap);
        }
        private int BodyAt(Vector3 hips){return hips==Vector3.zero?0:OgeClaim._BodyAt(Vector3.Distance(hips,topSpot.position),transform.parent.lossyScale.y);}
        // 見る端末: 遊ぶ人の体が画面に写っているかを 0.25 秒ごとに見る。行き先と、今読める腰の両方が写っている時だけ
        protected void WatchBody()
        {
            var p=VRCPlayerApi.GetPlayerById(player);
            bool seen=!mine&&sitting&&topSpot!=null&&Utilities.IsValid(p);
            if(seen){
                var head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                Vector3 way=head.rotation*Vector3.forward;
                seen=InSight(head.position,way,topSpot.position)&&InSight(head.position,way,p.GetBonePosition(HumanBodyBones.Hips));
            }
            bodySeen=OgeClaim._BodySeen(bodySeen,seen);
        }
        // 人の目に映る画面。端末では小さい板、PC では画面そのもの
        public Renderer _Seen(){return thin!=null?thin:bus.screen;}
        private bool InSight(Vector3 eye,Vector3 way,Vector3 at)
        {
            return OgeClaim._BodySight(_Seen().isVisible,Vector3.Distance(at,eye),Vector3.Dot(way,(at-eye).normalized));
        }
        // この端末で見えている遊ぶ人の体が、天板に居るか。4 秒ごと。本人は測り直しへ、見る端末は本人へ座り直しを頼む
        // (席に着いた知らせが届いても、体が席の動きに従わない事が在る。ほかの人の体は、本人が座り直す以外に動かせない)
        protected void LookBody()
        {
            var p=VRCPlayerApi.GetPlayerById(player);
            if(game==null||!sitting||changing||TopCount()==0||HideMode()!=OgeHideMode.Top||!Utilities.IsValid(p))return;
            var hips=p.GetBonePosition(HumanBodyBones.Hips);
            int at=BodyAt(hips);
            bool sure=mine||OgeClaim._BodySure(bodySeen); // 写っていない体は、前の所に残っているだけかもしれない
            if(at!=bodyWas){
                bodyWas=at;var head=p.GetBonePosition(HumanBodyBones.Head); // 声は頭の所から出る
                _Log(2,1,"見える体"+(mine?" 自分":" 人")+(at==1?" 天板":at==2?" 天板に居ない":" 読めない")+(sure?"":" 画面に写っていない")+" 腰="+transform.parent.InverseTransformPoint(hips).ToString("F2")+" 足元="+transform.parent.InverseTransformPoint(p.GetPosition()).ToString("F2")+" 頭="+transform.parent.InverseTransformPoint(head).ToString("F2")+" 自分の耳から頭まで="+Vector3.Distance(head,Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position).ToString("F1")+"m 目の高さ="+p.GetAvatarEyeHeightAsMeters().ToString("F2"));
            }
            bodyAway=at==2&&sure?bodyAway+1:0;
            if(mine){if(at==2)_TopFit();}
            else if(OgeClaim._BodyAsk(bodyAway))SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetBodyAway));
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
            bool back=eyeChanged&&Utilities.IsValid(p)&&eyeBefore>.05f;
            float high=eyeBefore;
            // 高さを変えた知らせ(OnAvatarEyeHeightChanged)は、変える命令の中で返る事が在る。先に忘れないと、もう一度下げてしまう
            eyeChanged=false;eyeBefore=0f;eyeInSeat=0f;eyeBack=0f;eyeAgain=0;
            if(back)p.SetAvatarEyeHeightByMeters(high);
        }
        private const string SeatLock="Ozaq.OGE.Seated.1";
        // 記録には、人の番号を書かない。札がその人の物かだけ
        private string Tag(int who){int holder=_Holder();return holder<0?" 札=空き":holder==who?" 札=その人":" 札=ほかの人";}
        // 座る場所(目が画面の中央の高さに来る所)。作品の「拡大」が動かした分も、ここへ戻る
        protected void PlaceSeats(){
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
            // 撮影は返事を 0.4 秒だけ待って始め(_Capture)、遊ぶ席へは持ち主の返事を待ってから移る(_ChangeSeat)。
            Ask(OgeClaim._Sit(claim,claimT,p.playerId,Time.time,Networking.GetServerTimeInMilliseconds()),0);
            bool hit=OgeTake._Waiting(take)==0&&rec._TryCached(player); // 待つ人が居れば撮るので、残っている板は開かない
            capture=OgeTake._Enter(take,hit,rec.capPid==player&&rec.capSession!=0,game==null||game._BodyWanted());
            if(capture){
                shownPose=0;
                if(game!=null)game._Loading(1,rec.frames.Length);
                loading._Open(bus.screen); // 組み立てが必ず付ける
                beganCapture=Time.time;
                SendCustomEventDelayedFrames(nameof(_Capture),2);
            }
            else SendCustomEventDelayedFrames(nameof(_ChangeSeat),1);
            _Here();
        }
        public override void OnAvatarChanged(VRCPlayerApi p){
            if(!Utilities.IsValid(p)||!p.isLocal)return;
            // VR は撮り直さず今の席に残る。着席中に帯だけを初期値に戻さない。
            if(!sitting&&!changing)topBin=-1;
            topTries=0;topWait=0;
            bool own=mine&&game!=null,again=OgeTake._Changed(take,own,sitting,AtTitle(),InVr());
            if(!own)return;
            // VR で視界を止める再撮影はしない。
            // 前の写真を維持しつつ、VR 以外でタイトル待機中なら撮り直して全員へ配る。
            // プレイ中・VR では前の写真を使い続け、安全に撮れる時(タイトル復帰・次回着席)に撮り直す。
            // 撮影中・席を替えている途中でも、前のアバターの高さは忘れる(降りた時に新しい体へ当てない)
            eyeChanged=false;eyeBefore=0;topRetry=0;
            if(sitting){
                LowerEye(p);
                if(again)SendCustomEventDelayedSeconds(nameof(_TryRecapture),1.0f);
            }
        }
        // 座ったままメニューで体の大きさを変えた時も、天板に座り直す
        public override void OnAvatarEyeHeightChanged(VRCPlayerApi p,float was){
            if(!mine||!sitting||!eyeChanged||seatMode!=OgeHideMode.Top||!Utilities.IsValid(p)||!p.isLocal)return;
            float eye=p.GetAvatarEyeHeightAsMeters();
            if(!OgeClaim._EyeMoved(eye,eyeInSeat))return;
            eyeAgain=OgeClaim._EyeAgain(eye,eyeBack,eyeAgain);eyeBack=eye;
            if(OgeClaim._EyeGiveUp(eyeAgain))return; // ワールドが高さを守っている。戻し合わず、この席の間はその高さで遊ぶ
            topTries=0;topRetry=0;LowerEye(p);
        }
        public override void OnPlayerJoined(VRCPlayerApi p){
            if(!Utilities.IsValid(p)||p.isLocal)return;
            if(Networking.IsOwner(gameObject))SendCustomEventDelayedSeconds(nameof(_ShareHolder),2.5f);
            int todo=OgeTake._Joined(take,p.playerId,game!=null,mine,_Sits(),capture,AtTitle(),InVr());
            if((todo&1)!=0)SendCustomEventDelayedSeconds(nameof(_ResyncLateJoin),2.5f);
            if((todo&2)!=0)SendCustomEventDelayedSeconds(nameof(_TryRecapture),3.0f);
        }
        public void _ResyncLateJoin(){
            if(mine&&game!=null)game._Publish();
        }
        public void _TryRecapture(){
            if(!mine||!sitting||capture||changing||leaving||recapturing||game==null)return;
            // 撮影に失敗した場合は未受取のまま次の着席で再試行し、タイトルで繰り返さない。
            bool want=OgeTake._Want(take,game._BodyWanted(),AtTitle(),InVr(),rec.rPhase==0);
            if(OgeTake._Later(take,takeT,Time.time,want))SendCustomEventDelayedSeconds(nameof(_TryRecapture),OgeTake._Wait(take,takeT,Time.time));
            if(!OgeTake._TakeDue(take,takeT,Time.time,want))return;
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
            bool may=OgeClaim._MayShoot(claim,claimT,Time.time);
            if(!may){
                beganCapture=Time.time; // 札を待つ間は、撮影の上限に数えない
                SendCustomEventDelayedFrames(nameof(_Capture),1);
                return;
            }
            if(!loading._Full()){SendCustomEventDelayedFrames(nameof(_Capture),1);return;} // 運ぶ所を見せない
            OgeTake._Began(take);
            rec.Record(OgeTake._Waiting(take)==0);
        }
        // 遊ぶ席へ移るまで(撮る間と、写真を持ったまま座り直した時の返事待ち)は、遊ぶ人の便り(NetTape)がまだ出ない。代わりに「座っている」とだけ 2 秒ごとに知らせる。
        // 知らせないと、持ち主が黙っている部屋と、途中から来た人の端末で、撮影の間は空席に見える(PLAY が出て、2 人目が座れる)
        public void _Here(){
            if(!mine||sitting)return;
            ShareHere();
            SendCustomEventDelayedSeconds(nameof(_Here),2f);
        }
        protected void ShareHere(){SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetHere),OgeClaim._Stamp(claim));}
        // since = 送った人が座った時刻(サーバーのミリ秒)
        [NetworkCallable(2)]
        public void NetHere(int since){
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||rec==null)return;
            // 本当に撮っている人は、撮影の席(この端末に見える所)か、この台の撮影場所に居る。よそに居る人の知らせでは席を埋めない
            var at=from.GetPosition();
            if(mine){ // 持ち主が黙っている間に 2 人が座った時は、先に座った人が残る
                if(OgeClaim._Beside(Vector3.Distance(at,station.transform.position),Vector3.Distance(at,rec.studioCenter)))Ask(OgeClaim._Rival(claim,claimT,from.playerId,since,Time.time),0);
                return;
            }
            if(OgeClaim._There(Vector3.Distance(at,station.transform.position),Vector3.Distance(at,rec.studioCenter))){
                int was=player;
                OgeClaim._HereFrom(claim,claimT,from.playerId,since,Time.time);
                if(player!=was)rec._TryCached(player);
            }
        }
        // 座っていた本人が立った。途中から来た人には「席を出た」が届かないので、これで空ける。空けられるのは自分の席だけ
        public void _Gone(){if(!mine)SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetGone),OgeClaim._Stamp(claim));} // 立つ直前の便りに追い越されないよう、少し後に送る
        [NetworkCallable(2)]
        public void NetGone(int since){
            var from=NetworkCalling.CallingPlayer;
            if(Utilities.IsValid(from)&&OgeClaim._Stood(claim,claimT,from.playerId,since,Time.time))Release();
        }
        // 持ち主の返事を待つ。4 秒来なければ、そのまま始める(持ち主の端末が黙っていても遊べる。頼みは _ClaimTick が続ける)。
        private void WaitClaim(string next){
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
            Ask(OgeClaim._Asked(claim,claimT,from.playerId,Networking.LocalPlayer.playerId,Time.time),0);
        }
        // 持ち主が替わったら、座っている(頼んでいる途中の)本人が新しい持ち主へ名乗る。入ったばかりの人は札を知らない
        public override void OnOwnershipTransferred(VRCPlayerApi p)
        {
            Ask(OgeClaim._Moved(claim,claimT,Networking.IsOwner(gameObject),Time.time),0);
        }
        [NetworkCallable(4)]
        public void NetFree(int since)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(gameObject))return;
            Ask(OgeClaim._Freed(claim,claimT,from.playerId,since,Time.time),0);
        }
        public void _ShareHolder(){
            if(!Networking.IsOwner(gameObject))return;
            SendCustomNetworkEvent(NetworkEventTarget.All,nameof(NetHolder),_Holder());
        }
        [NetworkCallable(2)]
        public void NetCheckSeat(){
            if(Networking.IsOwner(gameObject))Ask(OgeClaim._Asking(claimT,Time.time),0);
        }
        // 部屋に居ない人か。居なくなった人の札が遅れて届くと、誰も手放せず、誰も座れない席が残る。届いた時は受け取らず、もう付いていれば 4 秒の見回りで外す
        protected bool Absent(int id){return id>=0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(id));}
        [NetworkCallable(4)]
        public void NetHolder(int who)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||!Networking.IsOwner(from,gameObject)||Absent(who))return;
            if(_Holder()!=who)_Log(2,3,"席の札"+(who<0?" 空き":who==player?" 座っている人":" ほかの人"));
            Ask(OgeClaim._Heard(claim,claimT,who,Networking.LocalPlayer.playerId,expected!=null,Time.time),who);
        }
        // 先客がいた: 座らせずに外へ出す。暗幕・ロード表示・録画・持ち主の札を閉じる(取り合いで負けた人の画面を固めない)。
        private void _Busy()
        {
            var me=Networking.LocalPlayer;
            // 申し込みが後から届いて持ち主の札を取り残すことがあるので、負けて外へ出る時も手放しを送る(持ち主は持っていない人の手放しを無視する)。
            OgeClaim._Lose(claim);Mine();
            changing=false;sitting=false;leaving=false;recapturing=false;reseat=false;
            GiveBack(false);
            cushion.enabled=false;
            if(Utilities.IsValid(me))SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree),OgeClaim._Stamp(claim));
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
            bool photo=OgeTake._Ended(take,rec.capPid==player && rec.capSession!=0 && rec.lastOk);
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
            if(mine){SeatMark(true);CloseLoading();SeatHome();LowerEye(p);exitHint.SetActive(true);if(game!=null){game._Claim();game._Publish();}_Menu();}
        }
        public void _Left(VRCPlayerApi p,GameObject source)
        {
            if(!Utilities.IsValid(p))return;
            if(p.isLocal&&localSeat!=null&&localSeat.gameObject==source)localSeat=null;
            if(!p.isLocal)_Log(2,3,"席を出た知らせ "+source.name+Tag(p.playerId));
            if(player!=p.playerId||occupied!=source)return;
            occupied=null;
            // 見る台: 遊ぶ人は座った後も椅子を替える(撮影の席→遊ぶ席→高さ合わせ)。札がその人の間は空けない。本当に立った時は札の知らせ(NetHolder)・退出で空く
            if(!OgeClaim._Exited(claim,claimT,p.playerId,p.isLocal?p.playerId:-1,Time.time))return;
            if(!changing&&!recapturing&&!leaving)Release();
        }
        private bool seatRow; // 「座る」の行を書いた。1 回座る間に椅子を替えても 1 行だけ
        protected void Release()
        {
            bool sweep=mine&&localSeat!=null;
            if(seatRow){seatRow=false;OgeKiroku._Seat(mine,false,game!=null?game._TraceScene():0);}
            _Log(2,3,"席を空ける"+Tag(player)+" 自分="+mine);
            expected=null;occupied=null;
            if(game!=null){_Silence();if(mine)game._Release();}
            if(mine)GiveBack(false);
            topFitAt=0f;
            exitHint.SetActive(false);
            OgeTake._Release(take,mine,rec!=null&&rec.capSession!=0);
            bool free=OgeClaim._Stand(claim)!=0;Mine();
            reseat=false;
            if(free){SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetFree),OgeClaim._Stamp(claim));SendCustomEventDelayedSeconds(nameof(_Gone),.3f);}
            if(sweep){
                SendCustomEventDelayedSeconds(nameof(_SeatSweep),1f);
                SendCustomEventDelayedSeconds(nameof(_SeatSweep),3f);
            }
            recapturing=false;
            capture=false;
            cushion.enabled=false;
            changing=false;
            sitting=false;leaving=false;
            SeatRest();
            _Menu();
        }
        public override void OnStationExited(VRCPlayerApi p){_Left(p,station.gameObject);}
        public override void OnPlayerLeft(VRCPlayerApi p){
            if(!Utilities.IsValid(p))return;
            OgeTake._Left(take,p.playerId);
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
        protected void GiveBack(bool now)
        {
            // 降りた知らせ・録画の終わりの知らせが途中で返って来ても、席の切り替えや二重の解放を始めないように先に下ろす
            expected=null;occupied=null;capture=false;topFitAt=0f;
            RestoreEye();                     // 戻す: 目の高さ ← OgeDeckSeat.LowerEye OgeDeckSeat._TopFit
            _HideView();                      // 戻す: 本人の画面のカメラ(場面を隠した分) ← OgeBoardWindow.Cover
            if(opts!=null)opts._LetGo();      // 戻す: ワールドの BGM ← OgeLocalOptions.World OgeWorldMute._Take OgeWorldMute.Hold OgeWorldMute.OnEnable
            SeatMark(false);                  // 戻す: 座った印と、印を見て取れなくなる観戦タブレット ← OgeTablet.Occupancy OgeTablet.Launch OgeTablet.ResetVisuals
            if(rec!=null)rec._Respawn();      // 戻す: 撮影(席の行き先・カメラ・光・板) ← AvatarRecorder.GoFar AvatarRecorder.Update
            CloseLoading();                   // 戻す: 読み込みの覆い ← OgeDeckSeat.OnStationEntered
            if(now)loading._Reset();
            PlaceSeats();                     // 戻す: 座る場所 ← *Options._Enlarge *Options.ReturnSeat
            ExitLocalSeat();                  // 戻す: 席(体の動き・トラッキングは席の Restore) ← OgeDeckSeat.EnterStation
            exitHint.SetActive(false);
        }
        protected bool seatMarked; // 座った印を、この台が付けた(ほかの台に座っている人の印は消さない)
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
        // ---- 台が毎コマ呼ぶ所 ----
        // 席の見回り。この台の人が席を降りたら真(台はこのコマの残りをしない)
        protected bool SeatTick()
        {
            if(game!=null&&Time.unscaledTime>=nextHide){
                nextHide=Time.unscaledTime+.25f;
                int hm=HideMode();
                if(hm!=hideApplied){hideApplied=hm;_HideModeChanged();}
                WatchBody();
            }
            if(expected!=null&&Time.time>=seatDeadline){
                expected=null;
                if(mine)_LeaveSeat();else _SeatSweep();
            }
            if(Time.time>=nextSeatCheck){
                nextSeatCheck=Time.time+4f;
                if(player>=0)LookBody();else{bodyWas=0;bodyAway=0;}
                int left=Absent(_Holder())?_Holder():Absent(player)?player:-1;
                if(left>=0&&OgeClaim._Gone(claim,left)!=0)Release();
                int todo=OgeClaim._ClaimTick(claim,claimT,Networking.IsOwner(gameObject),Time.time);
                if((todo&4)!=0&&sitting)ShareHere(); // 返事の無いまま遊んでいる間は、座った時刻も知らせ続ける
                Ask(todo,0);
                // 強制退出だけ届かず本人が既に歩き出した場合。固定席にいる間は足元が Enter にある。
                if(mine&&sitting&&localSeat!=null&&Utilities.IsValid(Networking.LocalPlayer)
                    &&Vector3.Distance(Networking.LocalPlayer.GetPosition(),localSeat.stationEnterPlayerLocation.position)>.5f){
                    _LeaveSeat();return true;
                }
            }
            if(mine&&topFitAt>0f&&Time.time>=topFitAt)_TopFit();
            if(mine&&sitting&&!changing&&!leaving&&!recapturing&&!capture&&seatMode==OgeHideMode.Top&&!Showing()&&OgeClaim._BodyRedo(bodyAsked,bodyTimes,mode)){bodyAsked=false;bodyTimes++;Reseat(.25f);}
            return false;
        }
        // 撮影の上限を過ぎても終わらない時は、撮影をやめて代役で遊ぶ(ロードが進まない固まりを残さない・席から降ろさない)。
        protected bool ShootOver()
        {
            if(!OgeTake._Over(Time.time,beganCapture,rec.maxTotal))return false;
            rec._GiveUp();_OnRecEnd();
            return true;
        }
        protected void ShootShow()
        {
            int pose=Mathf.Max(shownPose,Mathf.Min(rec._LoadingPose(),rec.frames.Length-1)); // 戻らない・全部を超えない
            if(pose!=shownPose){shownPose=pose;if(game!=null)game._Loading(pose+1,rec.frames.Length);}
        }
        // 終わりの知らせが来ないまま撮影機が空いた時の受け
        protected void ShootEnd(){if(OgeTake._Stalled(Time.time,beganCapture,rec.rPhase==0,rec.lastOk))_OnRecEnd();}
        // 題へ戻った。まだ写真を受け取っていない人か、着替えの予約が在れば、後で撮り直す
        protected void RetakeLater()
        {
            if(OgeTake._AtTitle(take,_Sits()&&!capture&&!recapturing&&game!=null,InVr()))
                SendCustomEventDelayedSeconds(nameof(_TryRecapture),1.0f);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
