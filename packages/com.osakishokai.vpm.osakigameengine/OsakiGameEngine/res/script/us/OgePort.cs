using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
using com.osakishokai.osakigameengine.us;
namespace com.osakishokai.osakigameengine.us
{
    // VRChat の出口。台(OgeDeck)と規則(OgeRule)をつなぐだけで、遊びの判断は書かない。どのゲームでも同じ本文は全部ここに在り、
    // 作品の <クラス>Port(雛形 port.cs.txt から生成)は、宣言で変わる値(_Setup)と Update だけを持つ。
    // 観戦の同期は VRChat にしか無い事なので、親の OgeSync(専用処理)に在る
    public abstract class OgePort : OgeSync
    {
        public OgeOptions options;
        public OgePanel panel;
        public Material face;
        public Mesh cards;
        public AudioClip[] cues; // 番号がそのまま音の番号。無い番号は空
        public AudioClip bgm; // 曲が 1 つの作品
        public AudioClip[] songs; // 曲が 2 つ以上の作品。0 番が題の曲。1 番からは宣言 sounds.songs の順
        // ---- 作品の宣言で変わる所。_Setup(生成)が、つなぐ時に 1 度だけ書く ----
        protected bool foot,photo,titled,pointer,logged,rumbles,follows,paced,tuned,picks;
        protected int[] creditLines,creditGlyphs;
        protected int creditBody,creditCount;
        protected float creditVeil;
        protected abstract void _Setup();
        private Color[] row;
        private Material mat;
        private AudioSource music;
        private OgePhotoBoard boardCache;
        private float debt;

        // ---- 台(OgeGame)の口 ----
        public override OgeLocalOptions _Options(){return options;}
        public override int _TraceScene(){return g._Mode();}
        public override double _TraceScore(){return g._OsPoint();}
        public override bool _Live(){return OgePlay._Running(g._Mode());}
        public override bool _ResultReady(){return OgeMenu._CardResult(os)&&OgeMenu._Show(os);}
        public override void _Help(int level){g._OsHelp(level);}
        public override void _DesktopPoint(Vector2 pos,bool inside,bool moved,bool clicked){if(own&&options!=null)options._DesktopPoint(pos,inside,moved,clicked);}
        public override void _MenuTick(){MenuCue(OgeMenu._CueSound(1,own,deck!=null&&deck.bus.se));}
        public override void _MenuDecide(){MenuCue(OgeMenu._CueSound(2,own,deck!=null&&deck.bus.se));}
        private void MenuCue(int id){if(id>=0&&id<cues.Length&&cues[id]!=null)Effect(id);}
        protected override int MenuOwn(){return titled?g._OwnMask():0;}
        protected override void MenuBegin(int level){_BeginRound(OgePlay._Seed(Networking.GetServerTimeInMilliseconds()&2147483647),level);}
        protected override void MenuSignal(int id){Signal();if(options!=null)options._WriteKeep();} // 題の釦・「はじめから」で変わった数は、その場で残す(Web の opSignal と同じ)
        protected override void MenuPaint(){paused=OgeMenu._Paused(os);Paint();}
        public override void _ViewTier(int tier)
        {
            viewTier=tier;
            if(tier>0&&peer<0&&opened)Paint();
        }
        protected override bool CheerOpen()
        {
            bool ok=OgeWatchOs._Cheers(told,OgePlay._Running(g._Mode()),paused);
            return ok;
        }
        protected override int CheerClock(){return g.tick;}
        // 指して選ぶ: 台が画面 960×540 の点を渡す。番号に直すのは規則(_PointNo)、送るのは番号だけ
        private bool pointed;
        private float pointX,pointY;
        private bool pointNow;
        public override bool _PointWanted(){return pointer&&g._PointNow()!=0;}
        public override void _PointAt(float x,float y,int act)
        {
            if(!_Mine()||!OgePlay._Running(g._Mode()))return;
            act=OgeMenu._PointAct(os,act);
            if(act<0)return;
            pointed=x>=0f&&!OgePlay._PointGone(act);pointX=x;pointY=y;
            g._Point(x,y,act);
        }
        public override void _Attach(OgeDeck host)
        {
            _Setup();
            deck=host;music=host.music;
            if(picks)deck._Songs(songs);
            else music.clip=bgm; // 曲の無い作品では空
            var screen=host.bus.screen;
            row=panel._Row();
            mat=host._Screen(screen,cards,face,row.Length);
            mat.SetTexture("_Photo",host.rec.atlas);mat.SetTexture("_PhotoMeter",host.rec.photoMeter);
            creditBuf=new float[OgePanel.RowCreditsRows*4];
            g._Begin(OgePlay._SeedFirst(),0);
            options.credits=creditBody;
            opened=true;beat=(int)(Random.value*8f);options._Device();options._Open();
            _Title();
            OgeKiroku._Ban(trace,options.device);
        }
        public override void _Claim()
        {
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(me))return;
            EndWatch();own=true;peer=-1;
            options._Device();_MenuReset(true);
            options._ReadBest();deck._SongStart();
        }
        public override void _Release()
        {
            if(own){SyncStop();deck._TraceEnd("席を降りた");_Help(0);} // アシストは、座っている間だけ
            options._OwnerOff();own=false;_MenuReset(false);peer=-1;deck._SongStop();options._State(-1,0,0,false);
        }
        public override void _ResetView()
        {
            if(!opened)return;
            EndWatch();peer=-1;options._State(-1,0,0,false);
            _Title();
        }
        public override void OnPlayerLeft(VRCPlayerApi p){if(Utilities.IsValid(p)&&p.playerId==peer)Leave();}
        public override void _Settings()
        {
            if(!opened)return;
            options._Audio();Paint();
        }
        protected override void ResetRun()
        {
            g._ResetFx();ClearGifts();
            gift=false;told=false;paused=false;debt=0f;
            if(rumbles)g.rumK=0;
            SyncClear();
            for(int i=0;i<row.Length;i++)row[i]=Color.clear;
            g.packTo=null; // 行を消したので、次は全部詰める
        }
        public override void _Title()
        {
            if(!opened)return;
            if(own)deck._TraceEnd("題へ");
            if(!own)EndWatch(); // 見ている間に台が題へ戻しても(席の知らせの行き違い)、次の便りで見直せるように
            ResetRun();g._Title();
            if(own){options._WriteKeep();deck.menu.SetActive(true);if(!music.isPlaying)deck._SongStart();}
            else options._OwnerOff();
            Paint();
        }
        public void _BeginRound(int seed,int help)
        {
            BodyWear();
            deck._TraceEnd("次の回"); // 規則を始める前に、前の回の最後の場面と得点で記録を閉じる
            ResetRun();
            startKeep=g._StartGet();
            round=seed;startHelp=help;told=true;owe=true;
            g._Begin(seed,help);
            OgeMenu._Enter(os,OgePlay._Delay());
            if(!music.isPlaying)deck._SongStart();
            deck._TraceBegin(trace,seed,help,startKeep);
            Signal();Paint();
        }
        // 今受ける入力(境目の E-8)。釦は、作品が使う物だけが組んで在るので、作品の押しは全部で聞く
        public int _Takes(){return g._OsKomaTakes(os,127);}
        // 席の本人の 1 フレーム。順は全部 OS。ここは、返った頼みを 1 度だけ動かす
        private bool driven; // 台が 1 コマの口を回している(題の時計を、下の Update が二重に進めない)
        public override bool _Koma(int ray)
        {
            if(!_Mine())return true;
            driven=true;
            debt+=Mathf.Min(OgePlay._FrameCap(OgeMenu._Title(os)),Time.unscaledDeltaTime);
            int steps=OgePlay._Steps(debt);
            if(steps==0)return false;
            debt=OgePlay._DebtLeft(debt,steps);
            int on=options._Has(),roll=OgePlay._CreditsLength(creditBody);
            if(_LeapWanted())on|=16;
            if(_OneWanted())on|=32;
            var book=deck.photoBoard;
            bool home=false;
            for(int i=0;i<steps&&!home;i++){
                bool live=told&&OgePlay._Running(g._Mode());
                if(waiting>0&&OgeMenu._CanTick(os)&&!OgeMenu._Title(os))_DeliverCheer();
                int hit=card;card=-1;
                int got=g._OsKoma(os,deck._Push(),hit,ray,on,book==null?-1:book._FocusRow(),book==null?0:book._LogCount(),roll);
                if((got&2048)!=0&&book!=null)book._SetFocusRow((got>>16)-1);
                if((got&256)!=0){
                    int bits=OgeTrace._Plain(g.osKeys);
                    if(deck.tracing)deck._TraceBits(gift?OgeTrace._Gift(bits):bits);
                    if(live)Record(bits);
                    Signal();
                }
                if((got&512)!=0){
                    options._WriteBest();options._WriteKeep();
                    if(logged&&deck.photoBoard!=null)deck.photoBoard._StoreResult(os,g._PhotoStats());
                    deck._TraceMark("結果");
                    owe=true;
                }
                if(Answer(got&255))return false; // 回が始まった・題へ戻った・席を降りた
                home=(got&1024)!=0;
            }
            logoAlpha=OgeMenu._Logo(os,0,false);
            // 「指して選ぶ」と「動かす」の場面が替わった(規則の _PointNow)。スマホの台と板を見せ替える(触ったままの指を外すのは台)
            if(pointer&&pointNow!=_PointWanted()){pointNow=!pointNow;options._Swap();}
            if(home){_Title();_Publish();return false;} // 規則が自分で題へ戻った(CPU 観戦を止めた・くじを引き終えた)
            if(rumbles)panel._Rumble(deck);
            Placed();
            placed=true;Paint();placed=false;
            return false;
        }
        private float idleAt,idlePhase=-1f,idleDebt;
        private int beat; // 始まりは台ごとに散らす(眠る台が同じコマに起きない)
        // 親クラスの Update は、UdonSharp では作品のクラスに入らない。作品の Update がこれを呼ぶ
        protected void Frame()
        {
            if(!opened||OgeViewOs._Doze(own||replaying,viewTier,++beat))return;
            float dt=Time.unscaledDeltaTime;
            SyncTurn();
            if(picks&&(own||replaying))panel._Song(deck);
            if(!own&&replaying){Watch(dt);return;}
            if(own&&driven){driven=false;return;} // 席の本人は、台が 1 コマの口で進める
            if(!OgePlay._AtTitle(g._Mode()))return;
            // 待機の題: 近い 2 台は毎フレーム・ほかは 12Hz・見えない台は止める(OgeViewOs)
            if(!own&&viewTier==0){idleDebt=0f;return;}
            idleDebt+=Mathf.Min(dt,OgeViewOs._IdleCap(own,OgePlay._FrameCap(true)));
            if(!OgeViewOs._IdleDue(Time.time,idleAt))return;
            if(idlePhase<0f)idlePhase=Random.value;
            idleAt=OgeViewOs._IdleNextAt(own,viewTier,Time.time,idlePhase);
            int steps=OgePlay._Steps(idleDebt);
            for(int i=0;i<steps;i++){
                g._Idle(OgePlay._IdleDt());
                OgeMenu._CreditTick(os,OgePlay._CreditsLength(creditBody));
            }
            idleDebt=OgePlay._DebtLeft(idleDebt,steps);
            Paint();
        }

        // ---- 音と絵 ----
        private void Effect(int id){if(id<cues.Length)deck._Enqueue(cues[id],panel._SoundPriority(id),panel._SoundLevel(id));}
        protected override void Signal()
        {
            int n=g._SignalRow(row);
            if(n>0&&(own||replaying)){
                int[] se=g.sound;
                if(!tuned)for(int i=0;i<n;i++)deck._Hear(se[i],se[i]<cues.Length?cues[se[i]]:null,panel._SoundPriority(se[i]),panel._SoundLevel(se[i]));
                else for(int i=0;i<n;i++)deck._HearAt(se[i],se[i]<cues.Length?cues[se[i]]:null,panel._SoundPriority(se[i]),panel._SoundLevel(se[i]),g.seVol[i],g.sePit[i]);
            }
            g.sounds=0;
        }
        protected override void Paint()
        {
            if(follows)deck._SongFollow(g._OsSongAt(),g._OsGain(),!own);
            if(paced)deck._SongRate(g._OsRate()); // 曲の速さ(宣言 sounds.rate)
            int run=own?round:seenRound;
            options._State(peer,run,g._Mode(),paused);
            FaceOn();
            if(foot)Foot();
            bool asPhoto=photo&&Photo();
            g._PackInto(row,asPhoto,paused);
            FaceOff();
            ShowLocal();
        }
        // どの絵を主人公にするか。写真か代役かで分かれるのは、ここだけ(絵も、当たりの形も、この答えに従う。当たりを作る側は知らない)
        // 当たりを使う作品の遊ぶ人は、遊びの間に写真が出来ても次の回まで替えない(絵と当たりを同じ物にそろえる)
        private int shotNow; // 使う写真の番号(0 = 代役)
        private bool Shot()
        {
            if(!own||!body||!_Live())shotNow=deck.rec.HitReady()&&deck.rec.capPid==(own?Networking.LocalPlayer.playerId:peer)?deck.rec.capSession:0;
            return shotNow!=0&&shotNow==deck.rec.capSession;
        }
        private int heroAt; // 前に答えた写真の番号(0 = 代役)。同じ板に別の写真が入った時も、当たりを読み直させる
        protected override Texture Hero()
        {
            int at=Shot()?deck.rec.capSession:0;
            if(at!=heroAt){heroAt=at;bodyOf=null;}
            return at!=0?deck.rec.atlas:mat.GetTexture("_Akane");
        }
        private bool Photo(){return Shot()&&!OgePlay._AtTitle(g._Mode());}
        // 写真の足の裏の高さ(絵だけ)。体の形を読み終えるまでは 0(規則の既定の高さ)
        private int footOf;
        private void Foot()
        {
            int now=Photo()?deck.rec.capSession:0;
            if(footOf==now)return;
            footOf=now;g._OsLookFoot(now==0?0f:deck.rec._FootLine());
        }
        public void _RefreshUi(){if(opened)ShowLocal();}
        private int loadNow,loadAll;
        public override void _Loading(int now,int all){if(loadNow==now&&loadAll==all)return;loadNow=now;loadAll=all;if(!opened)return;if(all>0)options._Device();ShowLocal();}
        private float[] creditBuf;
        private bool creditsShown;
        private void ShowLocal()
        {
            int scene=g._Mode();
            bool join=OgePlay._JoinOpen(scene,peer,deck._Vacant());
            float after=(float)g.resultT;
            int dev=options._WriteUi(row,scene,after,join);
            // VR は本体のレーザーだけ。指す印を重ねない
            bool aim=options._Kind()!=1&&OgePlay._Aim(pointer,own,pointed,OgePlay._Running(scene),paused);
            if(aim)row[OgePanel.RowMenuCursor]=new Color(pointX,pointY,1f,row[OgePanel.RowMenuCursor].a); // 指す印。本人の画面だけ
            // row[14] は出口の共通の書き手だけが書く(Web の ogeWriteExitState と同じ形)
            OgePanel.WriteExitState(row,OgePlay._ExitMenu(own,OgeMenu._OwnerMenu(os),scene),deck.bus.bgm,deck.bus.se,dev&3,(dev&4)!=0);
            row[OgePanel.RowLogo]=new Color(logoAlpha,0,0,0);
            row[OgePanel.RowLoading]=new Color(loadNow,loadAll,0,0);
            if(boardCache==null)boardCache=deck.photoBoard;
            if(boardCache!=null)boardCache._WriteRow(row);
            if(OgeMenu._CreditsOn(os)){
                creditsShown=true;
                OgeCreditsOs._Pack(creditBuf,0,os[15],creditBody,creditVeil,creditLines,creditCount,creditGlyphs);
                for(int i=0;i<OgePanel.RowCreditsRows;i++){int k=i*4;row[OgePanel.RowCredits+i]=new Color(creditBuf[k],creditBuf[k+1],creditBuf[k+2],creditBuf[k+3]);}
            }else if(creditsShown){creditsShown=false;row[OgePanel.RowCreditsInfo]=Color.clear;row[OgePanel.RowCreditsHead]=Color.clear;}
            deck._Show(row);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
