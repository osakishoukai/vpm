using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.osakigameengine.us;
namespace com.osakishokai.osakigameengine.us
{
    // VRChat の専用処理: 観戦の同期。遊ぶ人の押しの列・途中からの状態・体の形を送り、見る人の端末で同じ規則を進める。
    // 規則は同じ種・同じ入力なら同じ答えになるので、入力の列だけを送る。間の秒と遅れの決まりは OgeWatchOsに在る。
    // 絵と音の出し方・題・メニューは知らず、出口(OgePort)へは下の 3 つの口だけで頼む
    public abstract class OgeSync : OgeGame
    {
        public OgeRule g;
        // ---- 出口が答える口 ----
        protected abstract void Paint();
        protected abstract void Signal();   // 今のコマで鳴らす音を出す
        protected abstract void ResetRun(); // 回の始まりの形へ戻す(この中で SyncClear を呼ぶ)
        // ---- 作品の宣言で変わる所(出口の _Setup が書く) ----
        protected bool scored,core,near,body,cheers;
        protected int chunk,cells; // chunk = 1 回に送る数。1 回を 700 バイト以下にする
        protected int[] standPack; // 代役の形(まとめた物)。組み立ての時に、代役の絵から作ってある
        protected bool paused,opened;

        // ---- 出口が呼ぶ口 ----
        // 押しの列(題の間は、席に居る事)を送る間隔。next = 0 で、次に呼ばれた時すぐ送る
        protected float next;
        private float Gap(bool live){return near?OgeWatchOs._GapNear(live):OgeWatchOs._Gap(live);}
        protected void Beat(bool live){if(Time.time>=next){next=Time.time+Gap(live);_Publish();}}
        // 1 フレームに 1 回
        protected void SyncTurn()
        {
            if(body){
                if(own&&!OgePlay._Running(g._Mode()))BodyShot(false); // 遊びの間は替えない(途中で来た人に、今の回の形を渡せるように)
                BodyTurn();
                if(own)BodySend();
            }
            if(!core&&own)StateStep();
            if(core&&own)CoreStep();
        }
        // 台につないだ時に 1 度。規則がまだ何もしていない間に呼ぶ
        protected void SyncOpen()
        {
            if(body){
                bodyWork=new int[OgeBodyOs._Work()];
                standId=OgeBodyOs._Id(standPack,standPack.Length);
            }
            StateOpen();
        }
        // 回が始まる。この回で使う体の形を決める
        protected void BodyReady()
        {
            if(!body)return;
            BodyShot(true);
            while(BodyTurn()){} // まとめ終わる前に始めた時は、残りをここで終える
            BodyWear();
        }
        // 席に着いた。体の形は、この人の写真から作り直す
        protected void SyncStart(){if(body){shot=0;bodyPhase=0;bodyAsk=0;}}
        // 席を降りた。送りかけの物をやめる
        protected void SyncStop(){againAt=-1;stateAt=-1;stateAsk=false;}
        // 回が替わった。前の回の列・状態・得点の控えを捨てる
        protected void SyncClear()
        {
            if(body)bodyLate=false;
            tapeN=0;tapeTicks=0;sentN=0;sentTicks=0;againAt=-1;stateAt=-1;stateAsk=false;wantRound=0;wantPart=0;
            if(scored){trueN=0;shown=0;}
            if(core){coreOn=false;joinAsk=false;coreTime=0f;coreLast=0f;noteN=0;dueN=0;g.jSee=0;g.jN=0;}
            seen=0;playAt=0;playLeft=0;lag=0;ended=false;held=false;rolling=false;skipping=false;watchDebt=0f;
        }

        // ---- 自分のキャラの当たりの形 ----
        // 遊ぶ人の端末が、絵と同じ撮影の体の印を 1 フレームに 1 コマずつまとめ、まとめた物から戻した形で遊ぶ。見る人へは、まとめた物を回の前に 1 度だけ送る。
        // 回の間は形を替えない。どの形で遊んでいるかの番号は、押しの列の便の頭に載る。同じ番号の形がそろうまで、見る人はその回を始めない
        private int[] form,formPack,building,packing,bodyWork;
        private float formFoot,keptFoot;
        private int[] kept,keptPack; // 見る人: 新しい形が届いた時に、見ている回の形をよけておく所。その回を見直す時に戻す
        private int keptId;
        protected int usedId;
        private int formId,wantBody,makeId,shot; // 手元の形・今の回の形・見たい回の形・作っている形・まとめた撮影
        private int bodyPhase; // 0 無し・1 まとめている・2 戻している
        private void BodyOpen(int[] pack,int id)
        {
            packing=pack;makeId=id;building=new int[OgeBodyOs._Form()];bodyPhase=2;
            OgeBodyOs._OpenStart(bodyWork);
        }
        // 1 コマ分進める。答えは、まだ仕事があったか
        private bool BodyTurn()
        {
            if(bodyPhase==0)return false;
            if(bodyPhase==1){
                deck.rec._ReadMask(bodyWork[1],building);
                if(OgeBodyOs._PackCell(bodyWork,building,packing)){
                    var done=new int[OgeBodyOs._Size(bodyWork)];
                    System.Array.Copy(packing,0,done,0,done.Length);
                    BodyOpen(done,OgeBodyOs._Id(done,done.Length));
                }
            }else if(OgeBodyOs._OpenCell(bodyWork,packing,packing.Length,building)){
                if(formId!=0&&formId==wantBody){kept=form;keptPack=formPack;keptId=formId;keptFoot=formFoot;}
                bodyPhase=0;form=building;formPack=packing;formId=makeId;formFoot=OgeBodyOs._Foot(formPack);
                if(own){sendId=formId;sendPack=formPack;bodyAsk=OgeWatchOs._All(formPack.Length);}
                else if(bodyLate&&wantPart>0&&wantBody==formId)Resume();
            }
            return true;
        }
        protected int standId;
        // 遊ぶ人: 新しい撮影の体の印が読めたら、まとめ始める。使える写真が無ければ(shot = -1)代役の形。must = もう始まる(待たない)
        private void BodyShot(bool must)
        {
            int now=deck.rec.capPid==Networking.LocalPlayer.playerId&&deck.rec.HitReady()?deck.rec.capSession:must||!deck.rec._Working()?-1:0;
            if(now==0&&bodyPhase==1){shot=0;bodyPhase=0;} // 読んでいる途中で写真が替わった
            if(now==shot||now==0)return;
            shot=now;bodyPhase=0;
            if(now<0){BodyOpen(standPack,standId);return;}
            packing=new int[OgeBodyOs._Room()];building=new int[OgeBodyOs._Form()];bodyPhase=1;
            OgeBodyOs._PackStart(bodyWork,packing,cells,OgeBodyOs._FootRow(deck.rec._FootLine()));
        }
        // 見る人: その形が手元に在れば使う。よけておいた方なら、入れ替える
        private bool BodyPick(int id)
        {
            if(id==formId)return true;
            if(id==0||id!=keptId)return false;
            var a=form;form=kept;kept=a;a=formPack;formPack=keptPack;keptPack=a;
            keptId=formId;formId=id;
            float foot=formFoot;formFoot=keptFoot;keptFoot=foot;
            return true;
        }
        private void BodyWear()
        {
            usedId=formId;usedPack=formPack;
            g._OsMask(form);g._OsFoot(formFoot);
        }
        // 形が先。今の状態を送っている途中でも割り込む(状態が 30 便ある作品では、形を待たせると、見る人がいつまでも始められない)
        protected int[] usedPack,sendPack; // 今の回の形・送っている形。結果の間に撮り直すと、この 2 つは手元の形と違う
        private int sendId;
        private void BodySend()
        {
            if(bodyAsk==0||Time.time<stateTime||Networking.IsClogged)return;
            int k=OgeBodyOs._Low(bodyAsk),from=k*OgeWatchOs._Chunk();
            bodyAsk&=bodyAsk-1;
            var part=new int[Mathf.Min(OgeWatchOs._Chunk(),sendPack.Length-from)];
            System.Array.Copy(sendPack,from,part,0,part.Length);
            var head=new int[]{sendId,k,sendPack.Length};
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetBody),head,part);
            stateTime=Time.time+OgeWatchOs._StateGap(againAt>=0);
        }
        [NetworkCallable(4)]
        public void NetBodyAsk(int id,int left)
        {
            if(!body||!own||id==0)return;
            var pack=id==usedId?usedPack:shot!=0&&bodyPhase==0&&id==formId?formPack:null;
            if(pack==null)return;
            if(sendId!=id){sendId=id;sendPack=pack;bodyAsk=0;}
            bodyAsk|=left&OgeWatchOs._All(pack.Length);
        }
        // 見る人: その回の形が手元にあるか。無ければ、足りない便だけ頼む
        private int gotId,gotLeft;
        private int[] gotPack;
        private float bodyAsked=-9f;
        private bool bodyLate;
        private bool BodyHave(int flag)
        {
            int id=OgeWatchOs._FlagId(flag);
            wantBody=id;
            if(BodyPick(id))return true;
            if((bodyPhase!=2||makeId!=id)&&Time.time>bodyAsked+OgeWatchOs._BodyGap()){
                bodyAsked=Time.time;
                SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetBodyAsk),id,gotId==id?gotLeft:-1);
            }
            return false;
        }
        [NetworkCallable(10)]
        public void NetBody(int[] head,int[] part)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!body||own||!opened||!Utilities.IsValid(from)||head==null||part==null||head.Length!=3||!OgeWatchOs._Fits(head[1],head[2],part.Length))return; // 出口: VRChat で届いた物の形の確かめ
            int id=head[0],bit=1<<head[1],size=head[2];
            if(!deck._HeardFrom(from.playerId))return;
            bodyAsked=Time.time;
            if(id==formId||id==keptId||bodyPhase==2&&makeId==id)return;
            if(gotId!=id||gotPack.Length!=size){gotId=id;gotPack=new int[size];gotLeft=OgeWatchOs._All(size);}
            if((gotLeft&bit)==0)return;
            System.Array.Copy(part,0,gotPack,head[1]*OgeWatchOs._Chunk(),part.Length);
            gotLeft-=bit;
            if(gotLeft!=0)return;
            gotId=0;
            if(OgeBodyOs._Id(gotPack,gotPack.Length)==id)BodyOpen(gotPack,id);
            else bodyAsked=-9f; // 番号が合わない物は使わない(次の便りで、間を空けずに頼み直す)
        }

        private int bodyAsk; // 当たりの形の、これから送る便(ビット)。形を使わない作品では 0 のまま
        // ---- 入力の列。1 つ = 入力 24 ビット + 応援 1 ビット + 続いた数-1(6 ビット)。詰め方と読み方は OgeTraceの 1 つ ----
        private int[] tape=new int[4096];
        private int tapeN,tapeTicks,sentN,sentTicks; // 送った所より前の 1 つには足さない
        protected bool gift;
        protected void Record(int bits)
        {
            if(gift)bits=OgeTrace._Gift(bits);
            gift=false;tapeTicks++;
            int one=OgeTrace._Pack(bits);
            if(tapeN>sentN&&OgeTrace._Same(tape[tapeN-1],one)){tape[tapeN-1]+=1<<25;return;}
            Put(one);
        }
        private void Put(int one)
        {
            if(tapeN>=tape.Length){var more=new int[tape.Length*2];System.Array.Copy(tape,0,more,0,tapeN);tape=more;}
            tape[tapeN++]=one;
        }
        private int[] Cut(int from,int count)
        {
            var part=new int[count];
            System.Array.Copy(tape,from,part,0,count);
            return part;
        }

        // ---- 送る(遊ぶ人) ----
        // head = 遊ぶ人・種・助け・列の始まりのコマ・印(1 止まっている 2 遊んでいる 4 終わりまで送った 8 得点は、この列の終わりのコマの物)
        // start = 始める直前の、答えに効く欄(規則の _StartGet。記録・持ち越す物)
        private bool retry;
        protected void Send(int who,int from,int[] part)
        {
            int scene=g._Mode();
            bool run=who>=0&&told&&!OgePlay._AtTitle(scene);
            int end=from;
            for(int i=0;i<part.Length;i++)end+=OgeTrace._Long(part[i]);
            double score=0;
            if(scored)score=g._OsScore();
            bool whole=end==tapeTicks;
            int mark=OgeWatchOs._Mark(paused,run,OgePlay._Ended(scene),whole);
            if(body&&run)mark|=OgeWatchOs._Flag(usedId);
            var head=new int[]{who,run?round:0,startHelp,from,mark};
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetTape),head,part,run?start:new double[0],score);
        }
        protected double[] start=new double[0];
        protected int startHelp;
        // 台が始めた回だけを見せる。題の釦から規則が自分で始める物(CPU 観戦・くじ)の間、見る人は題のまま
        protected bool told;
        public override void _Publish()
        {
            if(!_Mine())return;
            if(Networking.IsClogged){
                if(!retry){retry=true;SendCustomEventDelayedSeconds(nameof(_Retry),OgeWatchOs._ClogGap());}
                return;
            }
            int who=Networking.LocalPlayer.playerId;
            do{
                int count=Mathf.Min(chunk,tapeN-sentN),from=sentTicks;
                var part=Cut(sentN,count);
                for(int i=0;i<count;i++)sentTicks+=OgeTrace._Long(part[i]);
                sentN+=count;
                Send(who,from,part);
            }while(sentN<tapeN);
        }
        public void _Retry(){retry=false;_Publish();}
        // 途中から見た人・取りこぼした人の頼み。全員へ届き、遊ぶ人だけが答える。持っている所の続きを、間を空けて送り直す
        private int againAt=-1,againTicks;
        [NetworkCallable(4)]
        public void NetAsk(int run,int have)
        {
            if(!own||!told||run!=round||OgePlay._AtTitle(g._Mode()))return;
            if(OgeWatchOs._Far(tapeTicks-have)){
                stateAsk=true;
                if(core){coreOn=true;joinAsk=true;}
                return;
            }
            int at=sentN,ticks=sentTicks; // 遠い頼みは上で済んでいるので、後ろから数えれば近い
            while(at>0&&ticks>have){at--;ticks-=OgeTrace._Long(tape[at]);}
            bool busy=againAt>=0;
            if(busy&&at>=againAt)return;
            againAt=at;againTicks=ticks;
            if(!busy)_Again();
        }
        public void _Again()
        {
            if(!own||againAt<0)return;
            if(againAt>=sentN){againAt=-1;return;}
            if(!Networking.IsClogged){
                int count=Mathf.Min(chunk,sentN-againAt),from=againTicks;
                var part=Cut(againAt,count);
                for(int i=0;i<count;i++)againTicks+=OgeTrace._Long(part[i]);
                againAt+=count;
                Send(Networking.LocalPlayer.playerId,from,part);
            }
            SendCustomEventDelayedSeconds(nameof(_Again),OgeWatchOs._AgainGap());
        }

        // ---- 今の状態を送る(遊ぶ人) ----
        // 元 = 作りたての規則(fresh)に始めの欄を入れて、同じ種で始めた直後の状態。どの端末でも同じ物を作れる。それと違う数だけを、
        // 1 便 700 バイト以下に分けて送る。
        // 見比べるのは 1 フレームに少しずつ。写すのは 1 つのコマで一度に済ませるので、送る間に遊びが進んでも混ざらない。続きのコマは、いつもの列で届く
        // 場所は、整数の欄・小数の欄の順の通し番号。ints = [場所<<9 | 小数か<<8 | 続く数-1] と、その後に続く整数。小数は reals に順に入る
        private int[] freshInts,baseInts,nowInts;
        private double[] freshReals,baseReals,nowReals;
        private int[] stateInts=new int[180];
        private double[] stateReals=new double[90];
        private bool stateAsk,stateFull;
        private int stateAt=-1,stateTick,statePart,stateRun,stateNext,intN,realN;
        private float stateTime;
        private void StateOpen() // 規則がまだ何もしていない時に 1 度だけ
        {
            int n=g._StateInts(),s=g._StateReals();
            freshInts=new int[n];baseInts=new int[n];nowInts=new int[n];
            freshReals=new double[s];baseReals=new double[s];nowReals=new double[s];
            g._StateGet(freshInts,freshReals);
        }
        // 元を作る。規則の中身は、始めた直後に変わる(呼んだ側が戻すか、上書きする)
        protected void StateBase(double[] first,int seed,int help)
        {
            g._StateSet(freshInts,freshReals);
            g._StartSet(first);g._Begin(seed,help);
            g._StateGet(baseInts,baseReals);
        }
        // 小さい欄だけの作品(sync.core): 途中から来た人がいる回だけ、今の欄を 3 秒おきと、大きな出来事(sync.judge)のすぐ後に送る。
        // notes = 起きた事(コマ・中身)の組。見る人の端末は自分では起こさず、そのコマまで進んだ時に起こす
        // 人が来た時だけ、sync.join の欄(今いる敵など)も足す
        private bool coreOn,joinAsk,joinNow;
        private float coreTime,coreLast;
        private int[] notes=new int[16];
        private int noteN;
        protected void CoreNote()
        {
            if(coreOn)for(int i=0;i<g.jN&&noteN<notes.Length;i++){notes[noteN++]=tapeTicks;notes[noteN++]=g.jWhat[i];coreTime=Mathf.Min(coreTime,coreLast+OgeWatchOs._CoreSoon(bodyAsk!=0));}
            g.jN=0;
        }
        private void CoreStep()
        {
            if(coreOn&&stateAt<0&&Time.time>=coreTime)stateAsk=true;
            do{StateStep();}while(stateAt>=0&&!Networking.IsClogged);
        }
        private void StateStep()
        {
            if(stateAt<0){
                if(!stateAsk||!told||OgePlay._AtTitle(g._Mode()))return;
                if(sentTicks!=tapeTicks)_Publish();
                if(sentTicks!=tapeTicks)return; // 詰まっている。列の切れ目がそろうまで待つ
                stateAsk=false;stateFull=false;stateAt=0;statePart=0;stateTick=tapeTicks;stateNext=-1;intN=0;realN=0;
                if(core){
                    System.Array.Copy(baseInts,0,nowInts,0,nowInts.Length);System.Array.Copy(baseReals,0,nowReals,0,nowReals.Length); // 今ある個数より後ろは、元のまま
                    joinNow=joinAsk;joinAsk=false;coreLast=Time.time;
                }
                g._StateGet(nowInts,nowReals);
                if(!core){
                    StateBase(start,round,startHelp);
                    g._StateSet(nowInts,nowReals);
                }
                if(core)coreTime=Time.time+OgeWatchOs._CoreGap();
                return;
            }
            int whole=nowInts.Length,size=whole+nowReals.Length,room=core?652-16*4:652; // 小さい欄だけの作品は、起きた事 8 つの分を空ける
            if(!stateFull){
                int stop=Mathf.Min(stateAt+OgeWatchOs._StateScan(),size);
                while(stateAt<stop&&!stateFull){
                    if(core){
                        if(!joinNow){
                            if(stateAt>=g._CoreInts()&&stateAt<whole)stateAt=whole;
                            if(stateAt>=whole+g._CoreReals()){stateAt=size;break;}
                        }
                    }
                    int kind=-1,n=0; // 0 整数で送る・256 小数で送る
                    double v=0;
                    if(stateAt<whole){n=nowInts[stateAt];if(n!=baseInts[stateAt])kind=0;}
                    else{
                        v=nowReals[stateAt-whole];
                        if(v!=baseReals[stateAt-whole]){
                            kind=v>-1000000000.0&&v<1000000000.0&&System.Math.Floor(v)==v?0:256; // 出口: VRChat の送り方(1 通 1024 バイト)だけの詰め方
                            if(kind==0)n=(int)v;
                        }
                    }
                    if(kind>=0){
                        if(stateAt==stateNext&&(stateInts[stateRun]&256)==kind&&(stateInts[stateRun]&255)<255)stateInts[stateRun]++; // 出口: VRChat の送り方(1 通 1024 バイト)だけの詰め方
                        else{stateRun=intN;stateInts[intN++]=(stateAt<<9)|kind;}
                        stateNext=stateAt+1;
                        if(kind==0)stateInts[intN++]=n;else stateReals[realN++]=v;
                        stateFull=intN*4+realN*8>room; // 出口: VRChat の送り方だけの詰め方。頭 5 個と 3 つの配列の印を足して 700 まで
                    }
                    stateAt++;
                }
                if(stateAt>=size)stateFull=true;
            }
            if(!stateFull||Networking.IsClogged)return;
            if(!core&&Time.time<stateTime)return;
            var a=new int[intN];var b=new double[realN];
            System.Array.Copy(stateInts,0,a,0,intN);System.Array.Copy(stateReals,0,b,0,realN);
            bool last=stateAt>=size;
            var head=new int[]{Networking.LocalPlayer.playerId,round,stateTick,statePart,last?1:0};
            if(core){
                if(joinNow)head[4]|=2;
                if(statePart==0&&noteN>0){
                    var more=new int[5+noteN];
                    System.Array.Copy(head,0,more,0,5);System.Array.Copy(notes,0,more,5,noteN);
                    head=more;noteN=0;
                }
            }
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetState),head,a,b);
            stateTime=Time.time+OgeWatchOs._StateGap(againAt>=0);statePart++;stateNext=-1;intN=0;realN=0;stateFull=false;
            if(last)stateAt=-1;
        }

        // ---- 今の状態を受ける(途中から来た人・離れて戻った人) ----
        // そろうまでは題を見せておく(止まった絵を出さない)。状態のコマより後の列は、いつもの便りから先に溜めておく
        private int wantWho,wantRound,wantHelp,wantTick,wantPart,gotInts,gotReals;
        private double[] wantFirst=new double[0];
        private int[] getInts=new int[2048];
        private double[] getReals=new double[1024];
        private float wantTime;
        private void Want(int[] head,int[] part,double[] first,double score)
        {
            if(viewTier==0)return; // 見えない間は頼まない
            if(replaying){peer=-1;_Title();}
            if(wantRound!=head[1]||wantWho!=head[0]){wantWho=head[0];wantRound=head[1];wantHelp=head[2];wantFirst=first;wantPart=0;}
            if(body&&bodyLate)wantTime=Time.time; // 状態はそろっていて、形を待っているだけ。捨てない
            if(wantPart>0&&OgeWatchOs._StateLost(Time.time-wantTime))wantPart=0;
            if(wantPart>0&&head[3]==tapeTicks){
                Append(part);ended=(head[4]&4)!=0;held=(head[4]&1)!=0;
                if(scored&&(head[4]&8)!=0)Truth(score);
                return;
            }
            if((wantPart==0||head[3]>tapeTicks)&&Time.time>asked+OgeWatchOs._AskGap()){
                asked=Time.time;
                SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetAsk),wantRound,wantPart==0?0:tapeTicks);
            }
        }
        [NetworkCallable(10)]
        public void NetState(int[] head,int[] ints,double[] reals)
        {
            var from=NetworkCalling.CallingPlayer;
            if(own||!opened||!Utilities.IsValid(from)||head==null||ints==null||reals==null||head.Length<5)return; // 出口: VRChat で届いた物の形の確かめ(頭は 5 個)
            if(core){
                if(replaying&&g.jSee!=0){
                    if(from.playerId==peer&&head[0]==peer&&head[1]==seenRound)CoreTake(head,ints,reals);
                    return;
                }
            }
            if(core&&(head[4]&2)==0)return;
            if(wantRound==0||head[0]!=from.playerId||head[0]!=wantWho||head[1]!=wantRound)return;
            if(body&&head[3]==0)bodyLate=false;
            if(head[3]==0){wantPart=0;wantTick=head[2];gotInts=0;gotReals=0;tapeN=0;tapeTicks=wantTick;ended=false;held=false;
                if(scored)trueN=0;
            }
            else if(head[3]!=wantPart||head[2]!=wantTick)return;
            if(gotInts+ints.Length>getInts.Length){var more=new int[getInts.Length*2];System.Array.Copy(getInts,0,more,0,gotInts);getInts=more;}
            if(gotReals+reals.Length>getReals.Length){var wide=new double[getReals.Length*2];System.Array.Copy(getReals,0,wide,0,gotReals);getReals=wide;}
            for(int i=0;i<ints.Length;i++)getInts[gotInts+i]=ints[i];
            for(int i=0;i<reals.Length;i++)getReals[gotReals+i]=reals[i];
            gotInts+=ints.Length;gotReals+=reals.Length;wantPart++;wantTime=Time.time;
            if((head[4]&1)!=0)Resume();
        }
        // 届いた差を、元(baseInts・baseReals)に重ねて規則へ入れる
        private void Overlay(int[] ints,int left,double[] reals,bool all)
        {
            int whole=baseInts.Length,size=whole+baseReals.Length,i=0,r=0,a=whole,b=baseReals.Length;
            if(core&&!all){g._StateGet(nowInts,nowReals);a=g._CoreInts();b=g._CoreReals();} // 人が来た時だけの欄は、自分の物のまま
            System.Array.Copy(baseInts,0,nowInts,0,a);System.Array.Copy(baseReals,0,nowReals,0,b);
            while(i<left){
                int run=ints[i++],slot=run>>9,count=(run&255)+1;
                if(slot+count>size)break;
                for(int k=slot;k<slot+count;k++){
                    if((run&256)!=0)nowReals[k-whole]=reals[r++];
                    else if(k<whole)nowInts[k]=ints[i++];
                    else nowReals[k-whole]=ints[i++];
                }
            }
            g._StateSet(nowInts,nowReals);
        }
        // 途中から見ている間に届いた、その後の欄と出来事。そのコマまで進んだ時に当てる
        private int[][] dueHead=new int[8][];
        private int[][] dueInts=new int[8][];
        private double[][] dueReals=new double[8][];
        private bool[] dueWhole=new bool[8];
        private int dueN;
        private void CoreTake(int[] head,int[] ints,double[] reals)
        {
            if(head[3]==0){
                if(dueN==dueHead.Length)CoreDrop();
                dueHead[dueN]=head;dueInts[dueN]=ints;dueReals[dueN]=reals;dueWhole[dueN]=(head[4]&1)!=0;
                dueN++;
            }else{
                int at=dueN-1;
                if(at<0||dueWhole[at]||dueHead[at][2]!=head[2]||head[3]!=dueHead[at][3]+1)return;
                var a=dueInts[at];var b=dueReals[at];
                var x=new int[a.Length+ints.Length];var y=new double[b.Length+reals.Length];
                System.Array.Copy(a,0,x,0,a.Length);System.Array.Copy(ints,0,x,a.Length,ints.Length);
                System.Array.Copy(b,0,y,0,b.Length);System.Array.Copy(reals,0,y,b.Length,reals.Length);
                dueInts[at]=x;dueReals[at]=y;dueHead[at][3]=head[3];dueWhole[at]=(head[4]&1)!=0;
            }
            CoreDue();
        }
        private void CoreDrop()
        {
            dueN--;
            for(int i=0;i<dueN;i++){dueHead[i]=dueHead[i+1];dueInts[i]=dueInts[i+1];dueReals[i]=dueReals[i+1];dueWhole[i]=dueWhole[i+1];}
        }
        private void CoreDue()
        {
            while(dueN>0){
                var head=dueHead[0];
                for(int i=5;i+1<head.Length;i+=2)if(head[i+1]!=0&&head[i]<=seen){g._JudgeDo(head[i+1]);head[i+1]=0;}
                if(head[2]>seen||!dueWhole[0]&&dueN==1)return;
                if(head[2]==seen&&dueWhole[0])Overlay(dueInts[0],dueInts[0].Length,dueReals[0],(head[4]&2)!=0); // 遅れて届いた古い欄は当てない(時計が戻る)
                CoreDrop();
            }
        }
        private void Resume()
        {
            if(body){
                bodyLate=!BodyPick(wantBody);
                if(bodyLate)return; // 状態が先にそろった。形がそろった所(BodyTurn)で続ける
            }
            int n=tapeN,ticks=tapeTicks,at=wantTick,left=gotInts,seed=wantRound;
            bool over=ended,stop=held;
            int marks=trueN;
            BeginWatch(wantWho,seed,wantHelp,wantFirst,false);
            tapeN=n;tapeTicks=ticks;seen=at;ended=over;
            StateBase(wantFirst,seed,wantHelp);
            Overlay(getInts,left,getReals,true);g._ResetFx();
            if(core)g.jSee=1;
            if(scored){trueN=marks;Settle();shown=g._OsScore();}
            lag=tapeTicks-seen;Hold(stop);Paint();
            OgeKiroku._Look(kiroku,"途中から",seed,seen,tapeTicks,(int)(Time.realtimeSinceStartup*1000f));
        }

        // ---- 受ける(見る人) ----
        protected bool replaying,ended,held,rolling,skipping;
        private int seen,playAt,playLeft,lag,asks; // lag = 状態が届くまでに進んでいたコマ。追いつくまでは、遠いと見なさない asks = 取りこぼして頼み直した数(回の記録に残す)
        private double[] mine; // 見ている間、よけておく自分の記録
        private float asked=-9f,watchDebt,nextPaint;
        protected int viewTier=2;
        [NetworkCallable(20)]
        public void NetTape(int[] head,int[] part,double[] first,double score)
        {
            var from=NetworkCalling.CallingPlayer;
            if(own||!opened||!Utilities.IsValid(from)||head==null||part==null||first==null||head.Length!=5||part.Length>chunk)return;
            int who=head[0];
            if(who<0){if(from.playerId==peer)Leave();return;}
            // 席の人かどうかは台が決める(札の人。札がまだ無ければ、今見ている人)
            if(from.playerId!=who||!deck._HeardFrom(who))return;
            if((head[4]&2)==0){
                if(peer!=who||replaying){EndWatch();peer=who;seenRound=0;_Title();}
                return;
            }
            if(peer!=who||!replaying||seenRound!=head[1]){
                if(body&&!BodyHave(head[4])&&!OgeWatchOs._Far(head[3]))return; // 途中から見る時は、形と状態を一緒に頼む
                if(OgeWatchOs._Far(head[3])){Want(head,part,first,score);return;}
                BeginWatch(who,head[1],head[2],first,true);
            }
            if(OgeWatchOs._Far(head[3]-tapeTicks)){Want(head,part,first,score);return;} // 大きく抜けた
            if(head[3]==tapeTicks){
                Append(part);OgeKiroku._Heard(kiroku,seenRound,seen,tapeTicks,asks,(int)(Time.realtimeSinceStartup*1000f));
                if(scored&&(head[4]&8)!=0)Truth(score);
                ended=(head[4]&4)!=0;Hold((head[4]&1)!=0);
            }else if(head[3]>tapeTicks&&Time.time>asked+OgeWatchOs._AskGap()){
                asked=Time.time;asks++;
                SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetAsk),seenRound,tapeTicks);
            }
        }
        // 得点の正は、遊ぶ人から届いた値。そのコマまで進んだら、自分で計算した得点をそれに合わせる(細かい所はずれてよいが、得点は合わせる)
        private int[] trueAt=new int[32];
        private double[] trueScore=new double[32];
        private int trueN;
        protected double shown;
        protected float shownTime;
        private void Truth(double score)
        {
            if(trueN>0&&trueAt[trueN-1]==tapeTicks)trueN--;
            if(trueN==trueAt.Length){trueN--;for(int i=0;i<trueN;i++){trueAt[i]=trueAt[i+1];trueScore[i]=trueScore[i+1];}}
            trueAt[trueN]=tapeTicks;trueScore[trueN++]=score;
            Settle();
        }
        private void Settle()
        {
            int n=0;
            while(n<trueN&&trueAt[n]<=seen)n++;
            if(n==0)return;
            g._OsScoreSet(trueScore[n-1]);
            trueN-=n;
            for(int i=0;i<trueN;i++){trueAt[i]=trueAt[i+n];trueScore[i]=trueScore[i+n];}
        }
        private void Append(int[] part)
        {
            for(int i=0;i<part.Length;i++){Put(part[i]&0x7fffffff);tapeTicks+=OgeTrace._Long(part[i]);}
        }
        // show = 始まりの音と絵を出す(途中の状態から続ける時は出さない)
        private void BeginWatch(int who,int seed,int help,double[] first,bool show)
        {
            if(!replaying)mine=g._StartGet();
            ResetRun();
            peer=who;seenRound=seed;replaying=true;
            if(body)BodyWear();
            g._StartSet(first);g._Begin(seed,help);
            deck._SongStart();
            if(show){OgeKiroku._Look(kiroku,"始めから",seed,0,tapeTicks,(int)(Time.realtimeSinceStartup*1000f));Signal();Paint();}
        }
        private int[] kiroku=new int[4]; // 見ている間の遅れの控え(OgeKiroku)
        protected void EndWatch()
        {
            if(!replaying)return;
            OgeKiroku._Seen(kiroku,OgePlay._Running(g._Mode())?"抜けた":"結果",seenRound,seen,tapeTicks,asks,g._OsPoint());
            replaying=false;asks=0;g._StartSet(mine);deck._Silence();deck._SongStop();
            ResetRun();
        }
        // 端末に残す数(Options が読み書きする)。見ている間は、よけておいた自分の物
        public double[] _Kept(){return replaying?mine:g._StartGet();}
        public void _Keep(double[] v){if(replaying)mine=v;else g._StartSet(v);}
        protected void Leave(){EndWatch();peer=-1;_Title();}
        private void Hold(bool on)
        {
            if(held==on)return;
            held=on;
            if(!on)Halt();
        }
        // 遊ぶ人が止めた・動かしたのに、画面を合わせる
        private void Halt()
        {
            int turn=OgeWatchOs._Turn(held,paused);
            if(turn==0)return;
            paused=held;
            if(held)deck._SongPause();else deck._SongContinue();
            Paint();
        }
        private void StepWatch(bool loud)
        {
            int bits=0;
            if(OgePlay._Running(g._Mode())){
                if(playLeft==0)playLeft=OgeTrace._Long(tape[playAt]);
                bits=OgeTrace._Keys(tape[playAt]);
                if(--playLeft==0)playAt++;
                seen++;
            }
            if(cheers&&OgeTrace._Gifted(bits))g._Cheer();
            g._Tick(OgeTrace._Plain(bits));g._OsTick();
            if(core){
                g.jN=0;
                if(dueN>0)CoreDue();
            }
            if(scored&&trueN>0)Settle();
            if(loud)Signal();else g._ResetFx();
        }
        protected void Watch(float dt)
        {
            if(viewTier==0)return;
            bool focus=OgeViewOs._Best(viewTier);
            if(OgePlay._Running(g._Mode())){
                int back=tapeTicks-seen;
                bool last=ended||held;
                int plan=OgeWatchOs._Plan(skipping,rolling,near,back,lag,last);
                if((plan&1)!=0){peer=-1;_Title();return;} // 離れて戻った・計算が追いつかない: 次の便りで、今の状態から見直す
                skipping=(plan&2)!=0;
                if(skipping){
                    // 途中から見た・見えない間に溜まった分は、音を出さずに追いつく
                    if(OgeViewOs._ClaimNeeded(focus)&&!deck._ClaimView(OgeWatchOs._SkipMs(),false))return;
                    float began=Time.realtimeSinceStartup;
                    while(OgeWatchOs._Rush(back,OgePlay._Running(g._Mode()),Time.realtimeSinceStartup-began)){StepWatch(false);back--;}
                    if(OgeWatchOs._Rushing(back,OgePlay._Running(g._Mode()))){
                        // 早送りの絵を見せる(止まった絵のまま待たせない)
                        bool due=OgeViewOs._PaintDue(false,Time.unscaledTime,nextPaint);
                        if(due){PaintLater(OgeViewOs._PaintHz(false,viewTier,0));Paint();}
                        return;
                    }
                    skipping=false;rolling=true;watchDebt=0f;lag=0;Paint();
                    plan=OgeWatchOs._Caught(back);
                }
                if((plan&4)!=0){
                    rolling=false;watchDebt=0f;
                    if(held)Halt();
                    return;
                }
                if((plan&8)!=0)return;
                rolling=true;
                dt*=OgeWatchOs._Rate(back,last);
            }
            watchDebt+=dt;
            if(!OgeViewOs._PaintDue(focus,Time.unscaledTime,nextPaint))return;
            int steps=OgePlay._Steps(watchDebt);
            if(steps==0)return;
            if(OgeViewOs._ClaimNeeded(focus)&&!deck._ClaimView(steps*.5f,false))return;
            int done=0;
            while(OgeWatchOs._More(done,steps,OgePlay._Running(g._Mode()),tapeTicks-seen)){StepWatch(true);done++;}
            watchDebt=OgePlay._DebtLeft(watchDebt,done);
            float hz=OgeViewOs._PaintHz(focus,viewTier,0);
            PaintLater(hz);
            Paint();
        }
        private void PaintLater(float hz){nextPaint=OgeViewOs._PaintNext(Time.unscaledTime,hz);}
    }
}
