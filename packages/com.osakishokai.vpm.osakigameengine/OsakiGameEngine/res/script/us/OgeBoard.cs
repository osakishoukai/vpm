using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.osakigameengine.us
{
    // 盤型の出口(卓)。ここにあるのは VRC にしか無い仕事だけ: イベントの運び・手とレーザー・表をシェーダーへ送る。
    // 誰の手を受けるか・いつ写しを出すかは OgeDesk(shelf/desk.ts)、規則と姿は OgeBoardGame(ゲームの ts)。
    // 手順は .dev/tools/oge/board_net_check.cjs の Client と同じ。片方を変えたら両方を変える。
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class OgeBoard : UdonSharpBehaviour
    {
        public OgeBoardGame game;
        public OgeDesk desk;
        public OgeBoardSeat envelope;      // VRCPlayerObject の元(ここから各人の物を引く)
        public Renderer pieces;
        public Transform[] plates;         // 触ってよい駒の上に出す板(VRCUiShape。使う枚数だけ出す)
        public OgeBoardKey[] plateKeys;
        public int seats=2;
        public AudioSource sound;          // 手が進んだ時の音(無くてもよい)。鳴らす席の前へ動かして使う
        public AudioClip[] cues;           // ゲームが番号で選ぶ音(_BoardCues と同じ並び。声・牌の音)
        public Vector3 made;               // 板を組んだ時の、駒の半分の大きさ
        public float cueFar=.3f;           // 真ん中から音の出る所まで(m)

        private const float Unit=1e-5f;    // 0.01mm → m
        private int me=-1;
        private bool vr,started,wasOwner;
        private float debt;
        private Texture2D data;
        private Color[] row;
        private int count,tags;
        private int[] tagW,tagD,tagMore,tagLook;
        // 届いた写しと封筒
        private int[] pend,envBits;
        private int pendVersion,pendWait,envVersion=-1,envSeat=-1;
        // 判定役が預かった手
        private int holdKey=-1,holdSeq=-1;
        private int mark;                  // 今押せる物の印(_Mark。下の 1 ビットは、押せる物があるか)
        private bool thinking;             // 自分のできる事を調べている途中
        private bool owned;                // 自分の席の手の中身が揃っている(揃わない手は返さない)
        private int hover=-1,lastAim=-1,lastHeld=-1,plateSeq=-1;
        private bool rest,useLeft,useRight,byLeft;
        private double reachAt;

        private void Start()
        {
            if(!Utilities.IsValid(Networking.LocalPlayer))return;
            me=Networking.LocalPlayer.playerId;vr=OgeExit.IsLocalVr();
            if(sound!=null)sound.volume*=OgeLocalOptions.Quiet;
            desk._Open(seats);game._World();
            count=game._BoardPieces();
            tagW=game._TagInfo(0);tagD=game._TagInfo(1);tagMore=game._TagInfo(2);tagLook=game._TagInfo(3);tags=tagW.Length;
            int wide=Mathf.Max(count*3,tags*4);
            row=new Color[wide*2];
            data=new Texture2D(wide,2,TextureFormat.RGBAFloat,false,true);data.filterMode=FilterMode.Point;
            var mat=pieces.material;
            mat.SetTexture("_Data",data);mat.SetFloat("_Count",count);mat.SetFloat("_Tags",tags);
            wasOwner=Networking.IsOwner(gameObject);
            if(wasOwner)_Take();
            else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetAsk));
        }

        // ---- 判定役 ----
        private void _Begin()
        {
            desk.from=me;_Cpu();
            int seed=Networking.GetServerTimeInMilliseconds()^me;
            _TraceBegin(seed);
            game._BoardNew(seed);
            started=true;_Lay(true);desk._Need(0);
        }
        private void _Cpu()
        {
            int mask=0;
            for(int s=0;s<seats;s++)if(desk.who[s]==0)mask|=1<<s;
            game._BoardCpu(mask);cpuMask=mask;
            if(traceOn)OgeTrace._Raw(trace,TraceCpu|mask);
        }
        private void _Take()
        {
            if(!started&&pend==null){_Beg();return;}
            // 抜けた後に届いた古い写しで、居ない人が席に残っている事がある
            for(int s=0;s<seats;s++)if(desk.who[s]>0&&!Utilities.IsValid(VRCPlayerApi.GetPlayerById(desk.who[s])))desk.who[s]=0;
            // 届いていた写しは、採ってから引き継ぐ(捨てると 1 手戻る)
            if(pend!=null){int[] v=pend;pend=null;game._BoardForget();game._BoardLoad(v);}
            bool first=!started;
            _TraceEnd("判定役の交代");   // 途中から引き受けた盤は、種から回し直せない
            started=true;desk._Take(me);_Cpu();game._BoardForget();
            int seat=desk._SeatOf(me);
            owned=seat>=0&&envBits!=null&&envSeat==seat&&game._BoardOwn(seat,envBits);
            if(first)_Lay(true); // 初めて盤を持った: 手がそろうのを待つ間も、公開の駒は見せる
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetHandPlease));
        }
        // 写しが届く前に判定役になった: 席の人に今の盤をもらう。誰も持っていなければ新しく配る
        private int beg;
        private void _Beg()
        {
            if(VRCPlayerApi.GetPlayerCount()<2){_Begin();return;}
            beg=120;SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetBoardPlease));
        }
        private void _BegWait()
        {
            if(beg<=0||--beg>0)return;
            if(pend!=null)_Take();else _Begin();
        }
        private void _Judge()
        {
            if(!started){_BegWait();return;}
            if(desk._Mended()){_TraceEnd("引き継ぎ");game._BoardMend(Networking.GetServerTimeInMilliseconds()^me);desk.mend=0;_Lay(false);desk._Need(0);}
            if(desk.mend==0){
                // 順番と締め切りは desk._JudgeStep が決める。ここは返った仕事をゲームに頼むだけ
                int seq=game._BoardSeq(),key=holdSeq==seq?holdKey:-1;
                int step=desk._JudgeStep(game._BoardAsking(),seq,game._BoardAskTime(0),game._BoardAskTime(1),game._BoardTurn(),game._BoardTurnTime(),key>=0);
                if(step==0||desk.quizAt>=0)_Ask(step);else _Turn(step==4?game._BoardBest():key);
            }
            if(desk._Clock(Networking.IsClogged))_Publish();
        }
        private void _Turn(int key)
        {
            if(traceOn)_TraceGap();
            bool went=game._BoardTick(key);
            if(traceOn)OgeTrace._Bits(trace,went?TraceWent|key+1:0);
            if(went){holdSeq=-1;_Lay(false);desk._Need(0);_Sound();}
        }
        // 同時の問い。1 コマに 1 席ずつ調べ、空いた席は CPU が答え、揃うか締め切りで 1 回だけ決める
        private void _Ask(int step)
        {
            if(traceOn)_TraceGap();
            int s=desk.quizAt;
            if(step==1){if(game._BoardThink(s))desk._QuizMight(s,game._BoardMight(s));}
            else if(step==2)_Say(s,game._BoardAnswer(s));
            if(traceOn)OgeTrace._Bits(trace,TraceAsk);
            if(desk._QuizDone()){
                if(traceOn){OgeTrace._Raw(trace,TraceDecide|seats);for(int i=0;i<seats;i++)OgeTrace._Raw(trace,desk.quizKey[i]+1);}
                game._BoardDecide(desk.quizKey);holdSeq=-1;_Lay(false);desk._Need(0);_Sound();}
        }
        // 自分のできる事を調べ終えたか。問いの間の判定役は、_Ask が 1 席ずつ調べている物を待つ(同じ物を 2 つ同時に進めると、どちらも終わらない)
        private bool _Known(int seat,bool owner)
        {
            return owner&&game._BoardAsking()?desk.quiz==game._BoardSeq()&&desk.quizMight[seat]>=0:game._BoardThink(seat);
        }
        private void _Say(int seat,int key)
        {
            if(desk.quizMight[seat]>=0)desk._QuizSay(seat,key,game._BoardWorth(seat,key));
        }
        private void _Publish()
        {
            // 封筒が先。写しは全員へ、手の中身は席の人にだけ
            for(int s=0;s<seats;s++){
                int id=desk.who[s];
                if(id<=0||id==me)continue;
                var p=VRCPlayerApi.GetPlayerById(id);
                if(!Utilities.IsValid(p))continue;
                var box=(OgeBoardSeat)Networking.FindComponentInPlayerObjects(p,envelope);
                if(!Utilities.IsValid(box))continue;
                int[] bits=new int[9];game._BoardHand(s,bits);box._Send(desk.version,s,bits);
            }
            int[] v=new int[game._BoardSize()];game._BoardSave(v);
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetState),desk.version,desk.who,v);
        }

        // ---- 観る・遊ぶ ----
        private void _Follow()
        {
            desk._Clock(true);
            if(pend==null)return;
            int seat=desk._SeatOf(me);
            bool have=envBits!=null&&envSeat==seat;
            // 自分の封筒が届くのを少し待つ(先に写しだけ見せると、自分の手が裏に返ってしまう)
            if(seat>=0&&!(have&&envVersion==pendVersion)&&--pendWait>0)return;
            int[] v=pend;pend=null;int old=started?game._BoardSeq():-1;
            game._BoardForget();game._BoardLoad(v);
            // 自分の手が揃わなければ、もう一度出してもらう
            owned=seat>=0&&have&&game._BoardOwn(seat,envBits);
            if(seat>=0&&!owned)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetAsk));
            started=true;_Lay(old<0||game._BoardSeq()<old);
            if(old>=0&&old!=game._BoardSeq())_Sound();
        }
        private void _Lay(bool deal)
        {
            int open=0,seat=desk._SeatOf(me);
            for(int s=0;s<seats;s++)if(desk.who[s]==0)open|=1<<s;
            game._Seats(open,seat);game._BoardLay(seat,deal);rest=false;
            pieces.material.SetVector("_Half",game._Half());   // 駒の大きさは、ゲームが並べる時に決める
        }
        private void _Sound()
        {
            if(sound==null)return;
            int cue=game._BoardCue();
            if(cue<0){sound.transform.localPosition=Vector3.zero;if(sound.clip!=null)sound.Play();return;}
            int seat=cue/1000,id=cue-seat*1000;int[] ids=game._BoardCues();
            for(int i=0;i<ids.Length&&i<cues.Length;i++){
                if(ids[i]!=id)continue;
                if(traceOn)OgeTrace._Heard(trace,OgeTrace._Tag(trace,0,id),cues[i]==null?2:sound.mute||sound.volume<.001f?8:0,0);
                if(cues[i]==null)continue;
                sound.transform.localPosition=seat<seats?Quaternion.Euler(0,-360f/seats*seat,0)*new Vector3(0,.05f,-cueFar):Vector3.zero;
                sound.PlayOneShot(cues[i],game._SoundLevel(id));return;
            }
        }

        // ---- 回の記録 ----
        // 開発の版(OGE_DEBUG)だけ、判定役の端末で [OGE] rec の行にする。入力の代わりに、進んだ手を残す。溜め方は OgeTrace、紙は .dev/docs/仕様/回の記録.md
        private const int TraceWent=1<<21,TraceCpu=1<<22,TraceAsk=1<<23,TraceDecide=3<<22;
        private bool traceOn;
        private int[] trace=new int[328];
        private int traceSeed,traceLast,traceGap,cpuMask;
        private int _TraceNow(){return Mathf.RoundToInt(Time.realtimeSinceStartup*1000f);}
        private void _TraceBegin(int seed)
        {
            if(!OsakiGameEngineLogger.On())return;
            _TraceEnd("次の回");
            traceOn=true;traceSeed=seed;traceLast=_TraceNow();OgeTrace._Open(trace,traceLast);
            OsakiGameEngineLogger.Trace("B "+seed+" "+game._TraceName()+" "+seed+" "+cpuMask+" "+(vr?"VR":"PC")+" 9",new double[0]);
        }
        // 止まっていた行は、手を進める前に閉じる(後だと、手は次の行・盤はこの行に入る)
        private void _TraceGap()
        {
            int now=_TraceNow();traceGap=now-traceLast;traceLast=now;
            if(OgeTrace._Stalled(traceGap))_TraceLine("止まっていた");
            traceGap=0;
        }
        private void _TraceLine(string why)
        {
            if(!traceOn)return;
            int[] v=new int[game._BoardSize()];game._BoardSave(v);
            OsakiGameEngineLogger.Trace("C "+traceSeed+" "+trace[6]+" "+trace[3]+" "+trace[0]+" "+game._BoardSeq()+" "+OgeTrace._Sum(v,v.Length)+" "+VRCPlayerApi.GetPlayerCount()+" "+trace[5]+" "+why+" "+traceGap,trace,OgeTrace._Inputs(),trace[1],OgeTrace._Events(),trace[2]*2);
            OgeTrace._Next(trace,_TraceNow());
        }
        private void _TraceEnd(string why){if(traceOn)_TraceLine(why);traceOn=false;}

        private void Update()
        {
            if(me<0)return;
            bool owner=Networking.IsOwner(gameObject);
            if(owner!=wasOwner){wasOwner=owner;if(owner)_Take();}
            if(started)_Hands();
            // 60Hz の時計は OS(OgePlay)の 1 か所
            debt+=Mathf.Min(OgePlay._FrameCap(false),Time.deltaTime);
            int steps=OgePlay._Steps(debt);debt=OgePlay._DebtLeft(debt,steps);
            float away=started&&desk._SeatOf(me)>=0?_Away():0;
            for(int i=0;i<steps;i++){
                if(owner)_Judge();else _Follow();
                if(!started)continue;
                if(desk._Away(me,away))_Push(2,0);   // 卓を離れた(判断は desk.ts)
                int seat=desk._SeatOf(me);
                if(seat>=0&&(owned||owner)){
                    if(!_Known(seat,owner))thinking=true;
                    else if(thinking){thinking=false;_Lay(false);}
                }
                game._BoardShow();
                if(game._TagAge())rest=false;
                _Send(game._TakePick());
                if(game._FarTick(seat,game._BoardSeq())&&!Networking.IsClogged){   // 運んでいる駒を周りの人へ(見た目だけ。落ちても対局は進む)
                    int[] m=game._FarMsg();
                    SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetCarry),game._BoardSeq(),m[0],m[1],m[2],m[3]);
                }
            }
            if(started&&steps>0){mark=_Mark();_Draw();}
            else if(started&&game._HeldAt()>=0){game._HoldAt();_Draw();}   // 画面が 60Hz より速い時も、持った駒は毎フレーム手に付ける
            if(traceOn&&OgeTrace._Due(trace,_TraceNow()))_TraceLine("-");
        }
        // 本人と卓の真ん中の、水平の距離(m)
        private float _Away()
        {
            Vector3 p=Networking.LocalPlayer.GetPosition()-transform.position;
            return Mathf.Sqrt(p.x*p.x+p.z*p.z);
        }
        // リスポーンした人は立った扱い(入口が卓の近くでも)
        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if(me>=0&&Utilities.IsValid(player)&&player.isLocal&&desk._SeatOf(me)>=0)_Push(2,0);
        }
        private void _Send(int key)
        {
            // 席の札(番号は board.ts の _SeatTags)
            if(key<=-10){if(key>-20)_Push(1,-10-key);else _Push(key==-20?2:3,0);return;}
            int seat=desk._SeatOf(me),seq=game._BoardSeq();
            if(key<0||seat<0)return;
            key=game._BoardPress(key);
            if(key<0){rest=false;return;}
            bool ask=game._BoardAsking(),owner=Networking.IsOwner(gameObject);
            if(ask?game._BoardWorth(seat,key)<0:game._BoardTurn()!=seat||!game._BoardCan(key))return;
            if(owner&&ask){if(desk._QuizSeat(me,seq)==seat)_Say(seat,key);}
            else if(owner){holdKey=key;holdSeq=seq;}
            else if(desk._Ask(seq))SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetSubmit),key,seq);
        }

        // ---- 手・レーザー・板 ----
        private Vector3 _Local(Vector3 world)
        {
            Vector3 p=transform.InverseTransformPoint(world)/Unit;p.z=-p.z;return p;
        }
        private VRCPlayerApi.TrackingData _Hand(bool left)
        {
            return Networking.LocalPlayer.GetTrackingData(vr?(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand):VRCPlayerApi.TrackingDataType.Head);
        }
        // 手でつかむ駒(選び方は board.ts の _Reach)。reachAt は線の上の距離(0 なら手で直に)
        private int _Find(bool left)
        {
            var hand=_Hand(left);Vector3 o=_Local(hand.position);
            Vector3 d=_Local(hand.position+hand.rotation*Vector3.forward)-o;
            d=d.normalized;
            int id=vr?game._Reach(o.x,o.y,o.z,d.x,d.y,d.z):game._Pick(o.x,o.y,o.z,d.x,d.y,d.z,300);
            reachAt=id>=0?game._HitAt():0;return id;
        }
        private Vector3 _Grip(bool left)
        {
            var hand=_Hand(left);Vector3 o=_Local(hand.position);
            if(reachAt<=0)return o;
            Vector3 d=_Local(hand.position+hand.rotation*Vector3.forward)-o;
            return o+d.normalized*(float)reachAt;
        }
        private void _Hands()
        {
            if(game._HeldAt()>=0){Vector3 g=_Grip(byLeft);game._Carry(g.x,g.y,g.z);return;}
            if((mark&1)==0)return;   // 押せる物が無い
            int id=hover;
            if(id<0)id=_Find(false);
            if(id<0&&vr)id=_Find(true);
            game._Aim(id);
        }
        public override void InputUse(bool value,UdonInputEventArgs args)
        {
            if(!started)return;
            bool left=vr&&args.handType==HandType.LEFT;
            if(!value){if(game._HeldAt()>=0&&left==byLeft)game._Up(false);return;}
            if(game._HeldAt()>=0){   // 空いた手を駒に添えて押したら持ち替え
                if(left==byLeft)return;
                Vector3 o=_Local(_Hand(left).position);
                if(game._Near(o.x,o.y,o.z,4000)!=game._HeldAt())return;
                byLeft=left;reachAt=0;game._Pass(o.x,o.y,o.z);return;
            }
            int id=_Find(left);
            if(id<0)return;
            byLeft=left;Vector3 g=_Grip(left);game._Down(id,g.x,g.y,g.z);
        }
        public void _Hover(int id){hover=id;}
        // 板とボタン。駒の板は、画面のタップ(スマホ)とデスクトップのクリック。VR は InputUse が受ける
        public void _Push(int kind,int id)
        {
            if(!started)return;
            if(kind==0){if(!vr&&game._HeldAt()<0)_Send(game._KeyOf(id));}
            else if(kind==1){if(Networking.IsOwner(gameObject))_SitDown(me,id);else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetSit),id);}
            else if(kind==2){if(Networking.IsOwner(gameObject))_StandUp(me);else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetStand));}
            else if(kind==3){if(Networking.IsOwner(gameObject))_Again(me);else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetAgain));}
            else _Send(id);
        }
        private bool _Empty(){for(int s=0;s<seats;s++)if(desk.who[s]>0)return false;return true;}
        // 誰も居なかった卓に座ったら、新しく配る(CPU だけで進んでいた盤の途中から始めない)
        private void _SitDown(int id,int seat){bool first=_Empty();if(!desk._Sit(id,seat))return;if(first){_Begin();return;}_Cpu();_Lay(false);desk._Need(0);}
        private void _StandUp(int id){if(desk._Leave(id)){_Cpu();_Lay(false);desk._Need(0);}}
        // 配り直しは、終わった後か、席に誰も居ない時だけ(遊んでいる人の盤を流さない)
        private void _Again(int id)
        {
            if(game._BoardTurn()<0||_Empty())_Begin();
        }

        // ---- 絵 ----
        private void _Draw()
        {
            int aim=game._AimAt(),held=game._HeldAt();
            bool dirty=game._BoardDirty();
            if(!dirty&&rest&&aim==lastAim&&held==lastHeld&&plateSeq==mark)return;
            rest=!dirty;lastAim=aim;lastHeld=held;
            int[] t=game._Table(),tilt=game._Tilt(),legal=game._Legal();
            float thick=game._Half().y;
            for(int i=0,k=0,r=0;i<count;i++,k+=8,r+=3){
                row[r]=new Color(t[k],t[k+1],t[k+2],t[k+3]);
                row[r+1]=new Color(t[k+4],t[k+5],t[k+6],t[k+7]);
                row[r+2]=new Color(tilt[i],thick,legal[i],i==held?2:(i==aim?1:0));
            }
            float board=game._TagThick();
            for(int i=0,k=count*8,r=row.Length/2;i<tags;i++,k+=8,r+=4){
                int id=count+i;
                row[r]=new Color(t[k],t[k+1],t[k+2],t[k+3]);
                row[r+1]=new Color(t[k+4],t[k+5],t[k+6],t[k+7]);
                row[r+2]=new Color(tilt[id],board,legal[id],id==held?2:(id==aim?1:0));
                row[r+3]=new Color(tagW[i],tagD[i],tagLook[i],tagMore[i]);
            }
            data.SetPixels(row);data.Apply(false,false);
            _Plates(t,tilt,legal);
        }
        // 手の番号だけでなく、どれが押せるかも混ぜる(手番の駒は、動き終わってから押せるようになる)
        private int _Mark(){int[] legal=game._Legal();int n=game._BoardSeq(),on=0;for(int i=0;i<legal.Length;i++)if(legal[i]!=0){n=n*31+i+1;on=1;}return n<<1|on;}
        private void _Plates(int[] t,int[] tilt,int[] legal)
        {
            plateSeq=mark;
            int n=0;Vector3 half=game._Half();
            if(rest||(plateSeq&1)==1)for(int i=legal.Length-1;i>=0&&n<plates.Length;i--){   // 言葉の札が先(数が足りない時に落とさない)
                if(legal[i]==0)continue;
                int k=i*8;var p=plates[n];
                p.localPosition=new Vector3(t[k],t[k+1],-t[k+2])*Unit;
                p.localRotation=Quaternion.Euler(0,-t[k+3],0)*Quaternion.Euler(-tilt[i],0,0);
                Vector3 want=i<count?half*(t[k+5]*.001f):new Vector3(tagW[i-count],game._TagThick(),tagD[i-count]);
                p.localScale=new Vector3(want.x/made.x,want.y/made.y,want.z/made.z);
                plateKeys[n].id=i;p.gameObject.SetActive(true);n++;
            }
            for(;n<plates.Length;n++)if(plates[n].gameObject.activeSelf)plates[n].gameObject.SetActive(false);
            if((plateSeq&1)==0)hover=-1;
        }

        // ---- 運び ----
        private int _Caller()
        {
            if(!NetworkCalling.InNetworkCall)return -1;
            var p=NetworkCalling.CallingPlayer;
            return Utilities.IsValid(p)?p.playerId:-1;
        }
        [NetworkCallable(4)]
        public void NetAsk(){if(_Caller()>0&&started&&Networking.IsOwner(gameObject))desk._Need(20);}
        [NetworkCallable(4)]
        public void NetSit(int seat){int id=_Caller();if(id>0&&started&&Networking.IsOwner(gameObject))_SitDown(id,seat);}
        [NetworkCallable(4)]
        public void NetStand(){int id=_Caller();if(id>0&&started&&Networking.IsOwner(gameObject))_StandUp(id);}
        [NetworkCallable(4)]
        public void NetAgain(){int id=_Caller();if(id>0&&started&&Networking.IsOwner(gameObject))_Again(id);}
        [NetworkCallable(10)]
        public void NetSubmit(int key,int seq)
        {
            int id=_Caller();
            if(id<=0||!started||!Networking.IsOwner(gameObject))return;
            if(game._BoardAsking()){int s=desk._QuizSeat(id,seq);if(s>=0)_Say(s,key);return;}
            if(!game._BoardCan(key))return;
            if(desk._Accept(id,seq,game._BoardSeq(),game._BoardTurn())){holdKey=key;holdSeq=seq;}
        }
        [NetworkCallable(12)]
        public void NetCarry(int seq,int what,int x,int y,int z)
        {
            int seat=desk._SeatOf(_Caller());
            if(!started||seat<0||seq!=game._BoardSeq()||game._BoardTurn()!=seat)return;
            game._FarIn(seat,what,x,y,z);rest=false;
        }
        [NetworkCallable(12)]
        public void NetState(int version,int[] who,int[] v)
        {
            if(me<0||Networking.IsOwner(gameObject)||who==null||who.Length!=8||v==null||v.Length!=game._BoardSize())return;
            var owner=Networking.GetOwner(gameObject);
            if(!Utilities.IsValid(owner)||!desk._Fresh(owner.playerId,_Caller(),version))return;
            for(int i=0;i<8;i++)desk.who[i]=who[i];
            pend=v;pendVersion=version;pendWait=30;
        }
        public void _Envelope(VRCPlayerApi from,int version,int seat,int[] bits)
        {
            if(!Utilities.IsValid(from)||!Networking.IsOwner(from,gameObject))return;
            envVersion=version;envSeat=seat;envBits=bits;
        }
        // 新しい判定役が盤を知らない: 席の人が、全員に配られている写しを返す(手の中身は、いつもの引き継ぎ NetHandPlease で返す)
        [NetworkCallable(4)]
        public void NetBoardPlease()
        {
            if(!started||desk._SeatOf(me)<0||Networking.IsOwner(gameObject))return;
            int[] v=new int[game._BoardSize()];game._BoardSave(v);
            SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetBoardBack),desk.seenVer,desk.who,v);
        }
        [NetworkCallable(4)]
        public void NetBoardBack(int version,int[] who,int[] v)
        {
            if(started||beg<=0||!Networking.IsOwner(gameObject)||who==null||who.Length!=8||v==null||v.Length!=game._BoardSize())return;
            if(pend!=null&&version<=pendVersion)return;
            for(int i=0;i<8;i++)desk.who[i]=who[i];
            desk.seenVer=version;pend=v;pendVersion=version;
            if(beg>20)beg=20; // ほかの席の人の、もっと新しい写しを少しだけ待つ
        }
        // 判定役が替わった: 席の人は、自分の手を新しい判定役にだけ返す
        [NetworkCallable(4)]
        public void NetHandPlease()
        {
            int seat=desk._SeatOf(me);
            if(seat<0||!started||!owned||Networking.IsOwner(gameObject))return;
            int[] bits=new int[9];game._BoardHand(seat,bits);
            SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(NetHandBack),seat,bits);
        }
        [NetworkCallable(4)]
        public void NetHandBack(int seat,int[] bits)
        {
            int id=_Caller();
            if(id<=0||bits==null||bits.Length!=9||!Networking.IsOwner(gameObject)||desk.mend==0||desk._SeatOf(id)!=seat||(desk.mendHave>>seat&1)!=0)return;
            if(game._BoardOwn(seat,bits))desk._Hand(seat);
        }
        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if(started&&Networking.IsOwner(gameObject)&&Utilities.IsValid(player)&&!player.isLocal)desk._Need(150);
        }
        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if(me<0||player==null||!desk._Leave(player.playerId))return;
            if(started&&Networking.IsOwner(gameObject)){_Cpu();desk._Need(0);}
        }
    }
}
