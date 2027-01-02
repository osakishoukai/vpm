using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
namespace com.osakishokai.osakigameengine.us
{
    // OGE の土台: 台(OgeDeck)に差し込むゲームの口。
    // 台はゲームの中身を知らず、ここの口だけを呼ぶ。ゲームはこれを継いで、下の abstract を書く。
    // 場面の番号は OGE 共通: 0=タイトル 1=始まり 2=遊び中 3=結果。
    // 応援: 送る・確かめる・並べる・名前を出すのは土台。ゲームは CheerLanded(届いた時に何を起こすか)だけ書く。
    public abstract class OgeGame : UdonSharpBehaviour
    {
        [System.NonSerialized] public OgeDeck deck;
        // 遊ぶ本人の端末か。
        [System.NonSerialized] public bool own;
        // いま席にいて遊んでいる本人か。押しを受ける・全員へ送るのはこの人だけ。席の人は台(OgeDeck)の札が決めるので、
        // オブジェクトの持ち主(Networking の Owner)は見ない・替えない。受ける側は NetworkCalling.CallingPlayer で送り主を確かめる。
        public bool _Mine()
        {
            var me=Networking.LocalPlayer;
            if(!own||deck==null||!Utilities.IsValid(me))return false;
            int seat=deck._Holder();
            return seat<0||seat==me.playerId;
        }
        // 遊ぶ人: 今の挑戦の番号(種)。観る人: peer=見ている遊ぶ人、seenRound=見ている挑戦。
        [System.NonSerialized] public int round;
        protected int peer=-1;
        protected int seenRound;

        // ---- ゲームが書く ----
        public abstract OgeLocalOptions _Options();
        // 乗り口の名前(InteractionText)。
        public abstract string _Name();
        public abstract void _Attach(OgeDeck host);
        public abstract void _Claim();
        public abstract void _Release();
        public abstract void _Title();
        public abstract void _Publish();
        public abstract void _Settings();
        // 席の本人の 1 フレーム。中で 1 コマの口(_OsKoma)を、進んだ時間の分だけ回す。ray = 光線が乗っている札。戻り値 true で台を降りる。
        public abstract bool _Koma(int ray);
        [System.NonSerialized] public int card=-1; // 押した札。次の 1 コマが受け取る(-1 無し・-2 余白)
        // 今、遊びが動いている(場面2)。
        public abstract bool _Live();
        // 結果の札を押してよい頃合いか。
        public virtual bool _ResultReady(){return true;}
        // スマホの「おまかせ」などで始める時の助けの段。
        public virtual void _Help(int level){}
        // 遊ぶ人の体の写真を使うか。使わないゲーム("poses": "none")は false にすると、座った時の撮影を待たずに始まる。
        public virtual bool _BodyWanted(){return true;}
        // 体を撮っている間の進み具合(all=0 で閉じる)。絵は画面の 1 枚絵が描く。雛形の出口が行 791 へ書く
        public virtual void _Loading(int now,int all){}
        // 上下も遊びで使うか(宣言 web.dirBits)
        public virtual bool _UpDownWanted(){return false;}
        // スティックが丸ごと空いている作品か(左右も上下も傾きも使わない)。その時だけ、上に倒してもジャンプになる(OgeEntry._StickJump)
        public virtual bool _LeapWanted(){return false;}
        // 決める押しが 1 つの作品か(ジャンプの押しだけを使い、A・B では何も起きない)。その時だけ、遊びの間は A のキー(Enter・Z・J)もジャンプになる(OgePress._PressStep)
        public virtual bool _OneWanted(){return false;}
        // A と B を別の働きに使うか(規則が _PushA・_PushB で聞くゲーム)。true の時だけ、台は OgePlay._AB で「どちらを押したか」も渡す
        public virtual bool _ABWanted(){return false;}
        public virtual bool _TapWanted(){return false;}
        // 観る側の重さの段(決まり「観る側の重さ」)。台の集まり(OgeDeck の hub)が距離・視界・近さの順位で決める。
        // 0=止める(見えない・遠い。届いた数字と姿だけ持つ) 1=間引く 2=近い観戦 3=遊んでいる本人(削らない)。
        // ゲームは段に応じて観戦の計算・描画の頻度を落とす。盛り上がる瞬間と最後の数字は段によらず落とさない。
        public virtual void _ViewTier(int tier){}
        // 回の記録(OgeDeck の _Trace*)に添える、今の場面と得点
        public virtual int _TraceScene(){return 0;}
        public virtual double _TraceScore(){return 0;}
        // OS の入力と出力。ゲームは中身だけを差し込む。
        [System.NonSerialized] public int[] os=new int[34]; // 32 = OS の時計(ms), 33 = 音の合図
        [System.NonSerialized] public float logoAlpha=1f; // 題の字の出方(0 → 1)。動かすのは席の本人だけ。見ている人と空席は、出きった形
        protected virtual void MenuBegin(int level){}
        protected virtual void MenuSignal(int id){}
        // 題に足した釦の印(宣言 titleButtons)。Port は return g._OwnMask(); と書く。押しは 1 コマの口がゲームへ届ける。
        protected virtual int MenuOwn(){return 0;}
        protected virtual void MenuPaint(){}
        public virtual void _MenuTick(){}
        public virtual void _MenuDecide(){}
        private void PlayCue(){
            int cue=OgeMenu._Cue(os);
            if(OgeMenu._CueMoved(cue))_MenuTick();
            else if(OgeMenu._CueDecided(cue))_MenuDecide();
        }
        // op の動きの中身。
        private void OpBegin(){MenuBegin(OgeMenu._Level(os));_Publish();}
        private void OpPause(){deck._SongPause();}
        private void OpResume(){deck._SongContinue();}
        private void OpTitle(){deck._Home();}
        private void OpLeave(){deck._LeaveSeat();}
        private void OpPhotoShow(){if(deck.photoBoard!=null)deck.photoBoard._ShowPhoto(OgeMenu._Picked(os));}
        private void OpPhotoCard(){deck._PhotoLeaveIndex(OgeMenu._Picked(os));}
        private void OpPhotoList(){if(deck.photoBoard!=null)deck.photoBoard._ToggleList();}
        private void OpPhotoClose(){if(deck.photoBoard!=null)deck.photoBoard._DismissCard();}
        private void OpPhotoListClose(){if(deck.photoBoard!=null)deck.photoBoard._CloseList();}
        private void OpSignal(){MenuSignal(OgeMenu._Picked(os));}
        private void OpSound(){
            deck.bus.bgm=OgeMenu._Bgm(os);
            deck.bus.se=OgeMenu._Se(os);
            _Settings();
        }
        private void OpRedraw(){}
        private void OpWatchWindow(){var o=_Options();if(o!=null)o._ApplyWatch(OgeHall._WatchOp(os));}
        private void OpWatchVolume(){var o=_Options();if(o!=null)o._ApplyWatch(19);}
        private void OpCheer(){var o=_Options();if(o!=null)o._ApplyWatch(20);}
        private void OpEnter(){deck._Enter();}
        private void OpConsumed(){}
        public void _MenuReset(bool logo){
            card=-1;
            OgeMenu._Reset(os,logo,deck.bus.bgm,deck.bus.se,OgePlay._Delay());
            OgeMenu._Own(os,MenuOwn());
            logoAlpha=own?0f:1f;
        }
        // watch/logs は呼び手(options)が自 behaviour 内で用意する。ここから options へ外部呼び出しで取りに行かない。
        // 戻り値は着席した持ち主か。観戦の面の並べ直し(_SyncSurfaces)は呼び手が自前でやる。
        public bool _MenuScene(int scene,float elapsed,bool join,bool book,bool cursor,bool beam,bool credits,int watch,bool logs){
            bool seatedOwner=own&&deck!=null&&deck._Sits();
            if(placed)return seatedOwner; // 1 コマの口が、もう並べ終えている
            OgeMenu._Own(os,MenuOwn()); // 題で回した値の番号も毎回渡す(Web の scene と同じ)
            bool ready=OgeMenu._Rested(os);
            OgeHall._SceneFor(os,seatedOwner,scene,elapsed,OgePlay._Protect(),ready,join,logs,credits,book,cursor,beam,watch);
            // 未着席でも本人のレイだけを表示。外れたら方向入力用の選択は残し、光だけ消す。
            OgeMenu._Ray(os,deck._PanelFocus());
            Placed();
            return seatedOwner;
        }
        protected bool placed;
        protected void Placed(){if(deck!=null)deck._ApplyScene(OgeMenu._Stage(os),OgeMenu._Show(os));}
        public void _MenuFocus(int id){
            if(OgeMenu._List(os)&&deck.photoBoard!=null){
                if(deck.photoBoard._ListPoint(id))_MenuTick();
                return;
            }
            if(!OgeMenu._FocusOwn(os,own,id))return;
            _MenuTick();
            MenuPaint();
        }
        // 今押せる札の列(並びは OgeMenu._CardRects)。札は押すたびに替わるので、使う時に毎回もらい直す
        [System.NonSerialized] public float[] hitCards=new float[OgeMenu._CardRectsSize()];
        private float[] knob=new float[4];
        public int _Cards(){return OgeMenu._CardRects(os,deck.photoBoard==null?0:deck.photoBoard._LogCount(),hitCards);}
        public int _Hit(float x,float y){return OgeMenu._CardHit(hitCards,_Cards(),x,y);}
        // スマホの板の押し口(0〜6)の四角 [真ん中 x, y, 幅, 高さ]。札が無ければ幅 0
        public Vector4 _Knob(int slot){return OgeEntry._EntryKnob(hitCards,_Cards(),slot,knob)?new Vector4(knob[0],knob[1],knob[2],knob[3]):Vector4.zero;}
        public void _PhoneSlot(int slot){
            var at=_Knob(slot);
            if(at.z>0f)_Card(_Hit(at.x,at.y));
        }
        // 未着席者を含む全員のレイ＋トリガー押し。
        public void _PointPress(int id){
            if(deck==null||id<0)return;
            bool list=OgeMenu._List(os);
            int got=OgeMenu._CardPress(os,id,deck.mine,deck.photoBoard==null?0:deck.photoBoard._LogCount());
            if(list&&deck.photoBoard!=null)deck.photoBoard._SetFocusRow((got>>8)-1);
            Pointed(got&255);
        }
        // 直に指した押しの、札の頼み(op)を 1 度だけ動かす
        private void Pointed(int op){
            if(op==0){PlayCue();return;}
            // <op_dispatch_point>

            if(op==13){OpWatchVolume();PlayCue();return;}
            PlayCue();
            // op 1 開始: 何もしない(着席者の操作)
            // op 2 再挑戦: 何もしない(着席者の操作)
            // op 3 中断: 何もしない(着席者の操作)
            // op 4 再開: 何もしない(着席者の操作)
            // op 5 タイトル: 何もしない(着席者の操作)
            // op 6 降りる: 何もしない(着席者の操作)
            if(op==7){OpPhotoCard();return;}
            if(op==8){OpPhotoList();return;}
            if(op==9){OpPhotoClose();return;}
            // op 10 ゲームへの合図: 何もしない(着席側の合図)
            // op 11 音を適用: 何もしない(着席側の設定)
            if(op==12){OpWatchWindow();return;}
            if(op==14){OpCheer();return;}
            if(op==15){OpEnter();return;}
            if(op==16){OpConsumed();return;}
            // op 17 名前の窓: 何もしない(着席者の操作)
            if(op==18){OpPhotoShow();return;}
            if(op==19){OpPhotoListClose();return;}
            // </op_dispatch_point>
        }
        // 札が押された。押しは次の 1 コマが受け取る
        public void _Card(int id){
            if(deck!=null)deck._Reserve();
            if(id!=-1)card=id;
        }
        // 1 コマの口が返した札の頼み(op)を 1 度だけ動かす。0 は音の合図だけ。戻り値 true = 回が始まった・題へ戻った・席を降りた
        protected bool Answer(int op){
            if(op==0||op==17){PlayCue();return false;} // 17 名前の窓: VRChat は表示名を使うので、出ない
            // <op_dispatch_menu>

            if(op==11)OpSound();
            PlayCue();
            if(op==1){OpBegin();return true;}
            if(op==2){OpBegin();return true;}
            if(op==3)OpPause();
            if(op==4)OpResume();
            if(op==5){OpTitle();return true;}
            if(op==6){OpLeave();return true;}
            if(op==7){OpPhotoCard();return true;}
            if(op==8)OpPhotoList();
            if(op==9)OpPhotoClose();
            if(op==10)OpSignal();
            if(op==12)OpRedraw();
            // op 13 観戦の音量: 何もしない(着席側では出ない)
            // op 14 応援: 何もしない(着席側では出ない)
            // op 15 席に入る: 何もしない(着席済み)
            if(op==16){OpConsumed();return true;}
            // op 17 名前の窓: 何もしない(名前を聞く窓は無い)
            // op 18 写真を大きく見せる: 何もしない(着席側では出ない)
            if(op==19)OpPhotoListClose();
            // </op_dispatch_menu>
            MenuPaint();
            if(op==3||op==4)_Publish();
            return false;
        }
        // 指して選ぶゲームか(規則に _PointNo がある)と、画面 960×540 の点の受け口。act 0 動いた・1 押した・2 離した・3 取り消し・4 二つ目の釦
        public virtual bool _PointWanted(){return false;}
        public virtual void _PointAt(float x,float y,int act){}
        // デスクトップ全画面の視線ポインタ(画面座標 -960..960, -540..540)と左クリック。
        public virtual void _DesktopPoint(Vector2 pos,bool inside,bool moved,bool clicked){}


        // ---- 完全リセット(土台。インスタンスオーナーの札・OgeDeck.NetFullReset から呼ぶ) ----
        // 全員の端末で、この筐体の見る側の状態を捨てる(OgeDeck が座りを戻した後に呼ばれる)。
        public void _FullReset()
        {
            ClearGifts();
            peer=-1;seenRound=0;
            if(deck!=null&&deck.photoBoard!=null)deck.photoBoard._OnFullReset();
            _ResetView();
            // 全員へ送り直す物があるゲームのために、1 台だけが呼ぶ(ここの Owner は「誰か 1 台」の意味だけ。遊ぶ人とは限らない)。
            if(Networking.IsOwner(gameObject))_ResetShared();
        }
        // 見る側の状態を捨てる口(全端末)。ゲームが書く。既定は何もしない。
        public virtual void _ResetView(){}
        // 同期の状態を初期に戻す口(持ち主の端末だけ)。ゲームが書く。初期値もイベントで全員へ送る。既定は何もしない。
        public virtual void _ResetShared(){}

        // ---- 応援(土台) ----
        // 今、応援を受け付ける場面か(遊び中で、止まっていない)。
        protected abstract bool CheerOpen();
        // 届いた応援を今入れる余地があるか(画面の物の数の上限など)。
        protected virtual bool CheerRoom(){return true;}
        // 応援を並べる時計(遊びのコマ)。次の応援までの間は OgeCheer が決める。
        protected abstract int CheerClock();
        // 応援が届いた時に何を起こすか(遊ぶ本人の端末で、刻みの中で呼ぶ。観る人へはゲームの入力の記録で伝える)。
        protected abstract void CheerLanded(int donor);

        private int[] cheerLine=new int[OgeCheer._CheerSize()]; // 列の持ち方は OgeCheer
        protected int waiting; // 待つ人の数の写し(Port が読む)
        protected void ClearGifts(){OgeCheer._CheerClear(cheerLine);waiting=0;}
        // 観る人の「応援する」。全員へ送り、見ている遊ぶ人(pid)だけが受ける。
        public void _SendCheer(int pid,int run)
        {
            var o=_Options();
            if(o==null||!OgeCheer._CheerSend(o.allowCheer,own,peer==pid,run==seenRound))return;
            SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(ReceiveCheer),pid,run);
        }
        [NetworkCallable(2)]
        public void ReceiveCheer(int pid,int run)
        {
            var from=NetworkCalling.CallingPlayer;
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(from)||!Utilities.IsValid(me)||pid!=me.playerId||from.playerId==pid)return;
            if(!_Mine())return;
            _AcceptCheer(from.playerId,run);
        }
        // 1回の挑戦につき1人1回、8人まで並べる。
        public void _AcceptCheer(int id,int run)
        {
            var o=_Options();
            if(own&&o!=null&&o.allowCheer&&run==round&&CheerOpen()&&OgeCheer._CheerOffer(cheerLine,id))waiting++;
        }
        // 遊ぶ本人の刻みの中で呼ぶ。間を空けて1つずつ届ける。
        public void _DeliverCheer()
        {
            if(!own||!CheerOpen())return;
            int id=OgeCheer._CheerTake(cheerLine,CheerClock(),CheerRoom());
            if(id<0)return;
            waiting--;
            var from=VRCPlayerApi.GetPlayerById(id);
            if(!Utilities.IsValid(from))return; // もう居ない人は間を使わない
            OgeCheer._CheerLanded(cheerLine,CheerClock());
            CheerLanded(id);
            var o=_Options();if(o!=null)o._Notice(from.displayName);
            if(VRCPlayerApi.GetPlayerCount()>1)SendCustomNetworkEvent(NetworkEventTarget.Others,nameof(CheerArrived),id,round);
        }
        [NetworkCallable(2)]
        public void CheerArrived(int id,int run)
        {
            var from=NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(from)||from.playerId!=peer||own||run!=seenRound)return;
            var donor=VRCPlayerApi.GetPlayerById(id);
            var o=_Options();
            if(Utilities.IsValid(donor)&&o!=null)o._Notice(donor.displayName);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
