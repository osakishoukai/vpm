using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.osakigameengine.us;
namespace com.osakishokai.osakigameengine.us
{
    // VRChat の専用処理: 観戦の同期。
    // 見る人は、押しの替わり目を少し遅れて同じコマで入れ、自分の端末で同じ規則を回す。知らせるのは 始まり(種)・押しの替わり目・得点・終わり(段)だけ。決まりは OgeWatchOsに在る。
    // 知らせは落ちる物として作る: 送り直さない・頼まない・状態の写しを送らない。
    // 絵と音の出し方・題・メニューは知らず、出口(OgePort)へは下の口だけで頼む
    public abstract class OgeSync : OgeAtlasBody
    {
        public OgeRule g;
        // ---- 出口が答える口 ----
        protected abstract void Paint();
        protected abstract void Signal();   // 今のコマで鳴らす音を出す
        protected abstract void ResetRun(); // 回の始まりの形へ戻す(この中で SyncClear を呼ぶ)
        protected abstract Texture Hero();  // いま画面に出す主人公の絵
        // ---- 作品の宣言で変わる所(出口の _Setup が書く) ----
        protected bool scored,body,cheers;
        protected int cells;
        // 売った版(ひつじ特急 1.0.4 まで)の出口が値を入れる欄。名前が無いとその版がコンパイルできない。中身は使わない
        protected int chunk;
        protected int[] standPack;
        protected bool paused,opened;

        // ---- 出口が呼ぶ口 ----
        // 1 フレームに 1 回
        protected void SyncTurn()
        {
            if(body&&!OgePlay._Running(g._Mode()))BodyWatch(); // 遊びの間は替えない
            owe=OgeWatchOs._Owes(owe,paused,saidStop,OgeWatchOs._Tells(keyLast,koma,saidKoma));
            if(own&&OgeWatchOs._Due(Time.time-said,owe))_Publish();
        }
        // 回が替わった。前の回の控えを捨てる
        protected void SyncClear()
        {
            koma=0;keyN=0;keyLast=0;lost=false;hold=0;saidKoma=0;gift=false;landed=false;gifts=0;
            seen=0;tellN=0;endAt=-1;held=false;ended=false;warm=0;watchDebt=0f;
            OgeWatchOs._FaceFrom(look,0);
            this._SashiAtama(trace,ref cheers,ref sashiMemo);
        }
        // ---- 押しの替わり目の控え。遊ぶ人は知らせに入れる分、見る人はこれから使う分 ----
        private int koma; // この回で規則を進めたコマの数(絵を止める間も数える。g.tick は止まる)
        private int[] keyAt=new int[256],keyPush=new int[256]; // 見る人の端末が何秒か止まっても、その間の押しが入る数
        private bool lost; // 使う前の押しを捨てた(見る人)
        private int keyN,keyLast,hold; // keyLast = 一番新しい替わり目のコマ・hold = 次のコマへ続く押し
        private void Keep(int at,int push)
        {
            if(keyN>=(own?64:keyAt.Length)){ // いっぱいなら、一番古い物を捨てる。遊ぶ人は知らせに入れる分だけでよい
                keyN--;lost=true;
                for(int i=0;i<keyN;i++){keyAt[i]=keyAt[i+1];keyPush[i]=keyPush[i+1];}
            }
            keyAt[keyN]=at;keyPush[keyN++]=push;keyLast=at;
        }

        // ---- 自分のキャラの当たりの形。いま主人公にしている絵から OgeAtlasBody が作る ----
        protected Texture bodyOf; // 形を頼んだ絵。null にすると読み直す
        private void BodyWatch()
        {
            var art=Hero();
            if(art!=bodyOf){
                bodyOf=art;
                int rows=BodyRows(art);
                if(rows>0)BodyAsk(art,cells,rows,deck.rec.hitCoverageMat,deck.rec.hitPackMat,deck.rec._Plate(512,rows*64),deck.rec._Plate(64,rows*65));
            }
            BodyTurn();
        }
        // 回が始まる。この回で使う形を規則に着せる
        protected void BodyWear()
        {
            if(!body)return;
            g._OsMask(BodyNow(cells));g._OsFoot(formFoot);
        }

        // ---- 送る(遊ぶ人) ----
        // v = 印(OgeWatchOs._Mark)・種・コマ・直前の押しの替わり目(OgeWatchOs._Put)。得点はどの便にも付く
        protected int startHelp;
        protected double[] startKeep; // 規則を始める直前の、残した数(_StartGet)。見る人も、この数で始める
        private float saidStart=-9f;   // それを言った時
        protected bool told; // 台が始めた回だけを見せる。題の釦から規則が自分で始める物(CPU 観戦・くじ)の間、見る人は題のまま
        protected bool gift; // 次に回すコマに、応援が届いている
        protected bool landed; // 着いた応援を、まだ規則に起こしていない
        private int sashiMemo; // 差し込み口の控え。本流は読まない
        private int gifts;   // この回に届いた応援の数。見る人は、もう聞いた数
        private float said=-9f;
        protected bool owe;  // 言う事が在る(始まり・押し・止めた・終わり)
        private bool saidStop;
        private int saidKoma;
        // 応援が着いた。規則に起こすのは、次のコマの前(Record)。見る人へは同じコマの印で伝わる
        protected override void CheerLanded(int donor){
            landed=cheers;
        }
        // 規則が 1 コマ進んだ後に 1 回。bits = そのコマの押し
        protected void Record(int bits)
        {
            koma++;
            int push=OgeWatchOs._Push(bits,gift);
            this._SashiOkuru(trace,g,ref push);
            if(gift)gifts++;
            gift=false;
            if(push!=hold)Keep(koma,push);
            hold=OgeWatchOs._Held(push);
            this._SashiOuen(trace,g.tick,ref landed,ref sashiMemo);
            if(landed){landed=false;gift=true;g._Cheer();}
        }
        // 今を 1 つ言う。詰まっていれば言わない(空いたら、その時の今を言う)
        public override void _Publish()
        {
            owe=true;
            if(!_Mine()||Networking.IsClogged||!OgeWatchOs._Due(Time.time-said,true))return;
            int scene=g._Mode();
            bool run=told&&!OgePlay._AtTitle(scene);
            saidStop=paused;
            Say(OgeWatchOs._LateIn(OgeWatchOs._Mark(paused,run,OgePlay._Ended(scene),startHelp,Rank(),gifts),koma-g.tick));
        }
        private int Rank()
        {
            var rank=g.GetProgramVariable("rank");
            return rank==null?0:(int)rank;
        }
        // 席を降りた
        protected void SyncStop(){Say(OgeWatchOs._Gone());}
        private void Say(int mark)
        {
            int from=0;
            while(from<keyN&&!OgeWatchOs._InTail(keyAt[from],koma))from++;
            var stats=OgeWatchOs._Is(mark,4)?g._PhotoStats():null; // 終わりの知らせだけ、後ろに結果の数字を足す
            int more=stats==null?0:stats.Length;
            var v=new int[OgeWatchOs._Size(keyN-from)+more];
            v[0]=mark;v[1]=round;v[2]=koma;
            for(int i=from;i<keyN;i++)OgeWatchOs._Put(v,i-from,koma,keyAt[i],keyPush[i]);
            for(int i=0;i<more;i++)v[v.Length-more+i]=stats[i];
            bool first=OgeWatchOs._Is(mark,2)&&OgeWatchOs._StartIn(koma,Time.time-saidStart,OgeWatchOs._Is(mark,4));
            if(first){saidStart=Time.time;SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetStart),round,startKeep);} // 今を言う前に。先に着けば、見る人はすぐ回に入れる
            said=Time.time;saidKoma=koma;owe=false;
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(NetNow),v,scored?g._OsScore():0.0);
        }

        // ---- 受ける(見る人) ----
        protected bool replaying,ended,held;
        private int seen; // 聞いたコマ
        private int late; // 遊ぶ人の規則の時計が、コマより遅れている数(OgeWatchOs._LateIn)
        private float came;       // 聞いた時
        private double real;    // いま見せる正の得点。自分の端末の規則が数えた得点は、終わりまで画面に出さない
        private int[] tellAt=new int[16];
        private double[] tellScore=new double[16]; // 聞いた得点。画面がそのコマへ来た時に見せる
        private int tellN;
        private int endAt=-1,endRank; // 終わったコマと段(まだ聞いていなければ -1)
        private int[] endStats;       // 遊ぶ人の結果の数字
        protected int warm;       // 音も絵も出さずに進める残りのコマ(途中から入った時)
        protected string trace; // 回の記録の頭(作品の名前と規則の版)
        private double[] mine;    // 見ている間、よけておく自分の記録
        private float watchDebt,nextPaint;
        protected int viewTier=2;
        private double[] look=new double[2]; // 見せている得点の覚え(OgeWatchOs._FaceNext が書く)
        private double count;     // 差し替えている間、よけておく規則の得点
        private int heardWho=-1,heardSeed,askWho=-1,askSeed; // 残した数を聞いた回・待っている回
        private double[] heardStart;
        private float askAt;
        // 遊ぶ人の、回の始まりの残した数。NetNow とは別の知らせにする(NetNow の形は、公開した版どうしが同じ部屋に混ざっても届くように変えない)
        [NetworkCallable(20)]
        public void NetStart(int seed,double[] start)
        {
            var from=NetworkCalling.CallingPlayer;
            if(own||!opened||!Utilities.IsValid(from)||start==null||!deck._HeardFrom(from.playerId))return;
            heardWho=from.playerId;heardSeed=seed;heardStart=start;
        }
        // その回の残した数。まだ聞いていなければ、少し待ってから、よけた自分の数で始める(NetStart を言わない古い版の人を見る時)。null = まだ待つ
        private double[] StartOf(int who,int seed)
        {
            if(heardWho==who&&heardSeed==seed)return heardStart;
            if(askWho!=who||askSeed!=seed){askWho=who;askSeed=seed;askAt=Time.time;}
            if(!OgeWatchOs._StartLate(Time.time-askAt))return null;
            return replaying?mine:g._StartGet();
        }
        [NetworkCallable(20)]
        public void NetNow(int[] v,double score)
        {
            var from=NetworkCalling.CallingPlayer;
            if(own||!opened||!Utilities.IsValid(from)||v==null||v.Length<3)return;
            int who=from.playerId,mark=v[0];
            if(OgeWatchOs._Is(mark,OgeWatchOs._Gone())){if(who==peer)Leave();return;}
            if(!deck._HeardFrom(who))return; // 席の人かどうかは台が決める
            if(!OgeWatchOs._Is(mark,2)){
                if(peer!=who||replaying){EndWatch();peer=who;seenRound=0;_Title();}
                return;
            }
            bool over=OgeWatchOs._Is(mark,4),same=replaying&&peer==who&&seenRound==v[1];
            if(OgeWatchOs._Old(same,v[2],seen,endAt>=0,over))return;
            if(!same){
                var start=StartOf(who,v[1]);
                if(start==null)return;
                real=score;late=OgeWatchOs._LateOf(mark);BeginWatch(who,v[1],OgeWatchOs._HelpOf(mark),v[2],over,start);
            }
            seen=v[2];came=Time.time;
            int more=0;
            if(over){
                var stats=g._PhotoStats();
                more=stats==null?0:stats.Length;
                endStats=new int[more];
                for(int i=0;i<more;i++)endStats[i]=v[v.Length-more+i];
            }
            for(int i=0;i<v.Length-3-more;i++){
                int at=OgeWatchOs._AtOf(v,i);
                if(at<=keyLast)continue;
                int push=OgeWatchOs._PushOf(v,i);
                Keep(at,push);
                if(OgeWatchOs._Gifted(push))gifts++;
            }
            int all=OgeWatchOs._GiftsOf(mark);
            if(same&&all!=(gifts&7))gift=true; // 応援の替わり目が落ちた。次のコマで効かせる
            gifts=all;
            Tell(seen,score);
            if(over){endAt=seen;endRank=OgeWatchOs._RankOf(mark);}
            Finish();
            Hold(OgeWatchOs._Is(mark,1));
        }
        private void Tell(int at,double score)
        {
            if(tellN==tellAt.Length){
                tellN--;
                for(int i=0;i<tellN;i++){tellAt[i]=tellAt[i+1];tellScore[i]=tellScore[i+1];}
            }
            tellAt[tellN]=at;tellScore[tellN++]=score;
        }
        // 回に入る。始まりを聞いた時も、途中から来た時・始まりが落ちた時も、同じ道
        private void BeginWatch(int who,int seed,int help,int tick,bool over,double[] start)
        {
            if(!replaying)mine=g._StartGet();
            ResetRun();
            peer=who;seenRound=seed;replaying=true;
            BodyWear();
            g._StartSet(start); // 自分の残した数は mine によけてある。遊ぶ人の数で始める(残した数で中身の変わる遊び・続けて見た時の足し込み)
            g._Begin(seed,help);
            int at=OgeWatchOs._From(tick,over);
            if(at>0){
                int clock=OgeWatchOs._Clock(at,late);
                warm=OgeWatchOs._Warm();
                if(clock>0){g.tick=clock;koma=at;}else warm+=at;
            }
            OgeWatchOs._FaceFrom(look,real);
            deck._SongStart();
            OgeKiroku._Look(kiroku,"観戦",seed,at,tick,(int)(Time.realtimeSinceStartup*1000f));
            if(at==0){Signal();Paint();}
        }
        // 見る人の画面に詰める間だけ、規則の得点を、見せる値に差し替える。詰めたら必ず戻す
        protected void FaceOn()
        {
            if(!OgeWatchOs._Glides(scored,replaying))return;
            count=g._OsScore();
            g._OsScoreSet(OgeWatchOs._FaceNext(look,real,Time.unscaledTime,OgeWatchOs._Over(OgePlay._Ended(g._Mode()),warm,paused)));
        }
        protected void FaceOff(){if(OgeWatchOs._Glides(scored,replaying))g._OsScoreSet(count);}
        // 聞いた終わりのコマへ来た。自分の画面がどうなっていても、遊ぶ人の段・得点・結果の数字で結果にする
        private void Finish()
        {
            if(ended||!OgeWatchOs._Ends(endAt,koma))return;
            ended=true;warm=0;
            real=tellScore[tellN-1];tellN=0;
            g.SetProgramVariable("mode",3);
            g.SetProgramVariable("rank",endRank);
            g._OsStatsSet(endStats);
            if(scored)g._OsScoreSet(real);
        }
        private int[] kiroku=new int[4]; // 見ている間の遅れの控え(OgeKiroku)
        protected void EndWatch()
        {
            if(!replaying)return;
            OgeKiroku._Seen(kiroku,ended?"結果":"抜けた",seenRound,g.tick,seen,0,g._OsPoint());
            replaying=false;g._StartSet(mine);deck._Silence();deck._SongStop();
            ResetRun();
        }
        // 端末に残す数(Options が読み書きする)。見ている間は、よけておいた自分の物
        public double[] _Kept(){return replaying?mine:g._StartGet();}
        public void _Keep(double[] v){if(replaying)mine=v;else g._StartSet(v);}
        protected void Leave(){EndWatch();peer=-1;_Title();}
        // 遊ぶ人が止めた・動かしたのに、画面を合わせる
        private void Hold(bool on)
        {
            held=on;
            int turn=OgeWatchOs._Turn(held,paused);
            if(turn==0)return;
            paused=held;
            if(held)deck._SongPause();else deck._SongContinue();
            Paint();
        }
        // 自分の演出を 1 コマ進める
        private void StepWatch(bool loud)
        {
            koma++;
            int push=hold,n=0;
            if(keyN>0&&keyAt[0]<=koma){ // 使う物が無いコマでは、並びに触らない
                for(int i=0;i<keyN;i++){
                    if(keyAt[i]<=koma){push=OgeWatchOs._Join(push,keyPush[i]);continue;}
                    keyAt[n]=keyAt[i];keyPush[n++]=keyPush[i];
                }
                keyN=n;
            }
            hold=OgeWatchOs._Held(push);
            if(cheers&&!ended&&(gift||OgeWatchOs._Gifted(push)))g._Cheer();
            gift=false;
            g._Tick(OgeWatchOs._Push(push,false));
            this._SashiMiru(trace,g,push);
            int now=g._Mode(),stay=OgeWatchOs._Wait(now,ended||OgeWatchOs._Ends(endAt,koma));
            if(stay!=now){g.SetProgramVariable("mode",stay);loud=false;}
            g._OsTick();
            n=0;
            for(int i=0;i<tellN;i++){
                if(tellAt[i]<=koma&&tellAt[i]!=endAt){real=tellScore[i];this._SashiTen(trace,g,real);continue;}
                tellAt[n]=tellAt[i];tellScore[n++]=tellScore[i];
            }
            tellN=n;
            Finish();
            if(loud)Signal();else g._ResetFx();
        }
        protected void Watch(float dt)
        {
            if(viewTier==0||held&&warm==0)return; // 止まっている回へ途中から入った時も、場面は作る
            bool focus=OgeViewOs._Best(viewTier);
            if(warm>0){
                if(OgeViewOs._ClaimNeeded(focus)&&!deck._ClaimView(OgeWatchOs._SkipMs(),false))return;
                float began=Time.realtimeSinceStartup;
                while(OgeWatchOs._Rush(warm,Time.realtimeSinceStartup-began)){StepWatch(false);warm--;}
                if(warm<=0){warm=0;watchDebt=0f;Paint();} // 早送りの間に結果まで来ると、負になる
                return;
            }
            float silent=Time.time-came;
            if(!ended){
                float lag=OgeWatchOs._Lag(seen,silent,koma);
                if(OgeWatchOs._Waits(koma,seen,lag))return;
                int skip=OgeWatchOs._Jump(lag,lost);
                if(skip>0){koma+=skip;g.tick+=skip;lost=false;}
                else{warm=OgeWatchOs._Chase(lag);if(warm>0)return;}
                dt*=OgeWatchOs._Rate(lag);
            }
            watchDebt+=dt;
            if(!OgeViewOs._PaintDue(focus,Time.unscaledTime,nextPaint))return;
            int steps=OgeWatchOs._Upto(OgePlay._Steps(watchDebt),koma,seen,ended);
            if(steps==0)return;
            if(OgeViewOs._ClaimNeeded(focus)&&!deck._ClaimView(steps*.5f,false))return;
            for(int i=0;i<steps;i++)StepWatch(true);
            watchDebt=OgePlay._DebtLeft(watchDebt,steps);
            nextPaint=OgeViewOs._PaintNext(Time.unscaledTime,OgeViewOs._PaintHz(focus,viewTier,0));
            Paint();
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
