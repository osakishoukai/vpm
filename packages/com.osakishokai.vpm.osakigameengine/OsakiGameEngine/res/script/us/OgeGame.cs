using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;
namespace com.osakishokai.osakigameengine.us
{
    // OGE の土台: 台(OgeDeck)に差し込むゲームの口(.dev/docs/設計メモ.md「土台とゲームの境目」)。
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
        // 遊ぶ本人の入力。戻り値 true で台を降りる。
        public abstract bool _Input(int mask,int keyIn,bool go,bool back,bool interrupt);
        // 今、遊びが動いている(場面2)。
        public abstract bool _Live();
        // 結果の札を押してよい頃合いか。
        public virtual bool _ResultReady(){return true;}
        // スマホの「おまかせ」などで始める時の助けの段。
        public virtual void _Help(int level){}
        // 遊ぶ人の体の写真を使うか。使わないゲーム("poses": "none")は false にすると、座った時の撮影を待たずに始まる。
        public virtual bool _BodyWanted(){return true;}
        // 体を撮っている間の進み具合(all=0 で閉じる)。絵は画面の 1 枚絵(chrome.cjs の ogeLoadingPart)が描く。雛形の出口が行 791 へ書く
        public virtual void _Loading(int now,int all){}
        // ゲームが隠しの入力(タイトルでの合図)を待っているか。待っている時だけ台は軽い押しをゲームに渡す。
        // 傾き(標準の入力の 1 つ)を使うゲームだけ true。入力の列の 8〜23 ビットに OgePlay._TiltBits が入る。
        public virtual bool _TiltWanted(){return false;}
        // 上下も遊びで使うか(宣言 web.dirBits)
        public virtual bool _UpDownWanted(){return false;}
        // スティックが丸ごと空いている作品か(左右も上下も傾きも使わない)。その時だけ、上に倒してもジャンプになる(OgePlay._StickJump)
        public virtual bool _LeapWanted(){return false;}
        // A と B を別の働きに使うか(規則が _PushA・_PushB で聞くゲーム)。true の時だけ、台は OgePlay._AB で「どちらを押したか」も渡す
        public virtual bool _ABWanted(){return false;}
        // 傾きの持ち方: true なら、一度握ると持ち、もう一度握ると放す(長く遊ぶゲーム用)。false は握っている間だけ。
        public virtual bool _TiltLatch(){return false;}
        public virtual bool _TapWanted(){return false;}
        // 隠しの入力が先頭から合っている途中か。途中の間、台は開始・メニュー決定にその入力を使わない。
        public virtual bool _CodeActive(){return false;}
        // 方向・A・B・戻る・軽い押しから、ゲームのキーの番号を決める(0=何もない)。
        public virtual int _Key(int changed,bool a,bool b,bool backKey,bool tap){return OgePlay._Key(changed,a);}
        // 戻るのキーをゲームが使った(メニューに回さない)か。
        public virtual bool _BackTaken(bool backKey){return false;}
        // 観る側の重さの段(決まり「観る側の重さ」)。台の集まり(OgeDeck の hub)が距離・視界・近さの順位で決める。
        // 0=止める(見えない・遠い。届いた数字と姿だけ持つ) 1=間引く 2=近い観戦 3=遊んでいる本人(削らない)。
        // ゲームは段に応じて観戦の計算・描画の頻度を落とす。盛り上がる瞬間と最後の数字は段によらず落とさない。
        public virtual void _ViewTier(int tier){}
        // 回の記録(OgeDeck の _Trace*)に添える、今の場面と得点
        public virtual int _TraceScene(){return 0;}
        public virtual double _TraceScore(){return 0;}
        // OS の入力と出力。ゲームは中身だけを差し込む。
        [System.NonSerialized] public int[] os=new int[34]; // 32 = OS の時計(ms), 33 = 音の合図
        [System.NonSerialized] public float logoAlpha;
        protected virtual int MenuCommand(int key,int card,int mask,int action){return action;}
        protected virtual int MenuHelp(){return 0;}
        protected virtual void MenuBegin(int level){}
        protected virtual void MenuSignal(int id){}
        // 題に足した釦の印(宣言 titleButtons)。Port は return g._OwnMask(); と書く。押しは MenuCommand(g._Press)がゲームへ届ける。
        protected virtual int MenuOwn(){return 0;}
        protected virtual void MenuPaint(){}
        public virtual void _MenuTick(){}
        public virtual void _MenuDecide(){}
        private void PlayCue(){
            int cue=OgeMenu._Cue(os);
            if(cue==1)_MenuTick();
            else if(cue==2)_MenuDecide();
        }
        // op の動きの中身(配り先は menu.ts の表から build が生成する。<op_dispatch_point>・<op_dispatch_menu>)。
        private void OpBegin(){MenuBegin(OgeMenu._Level(os));_Publish();}
        private void OpPause(){deck._SongPause();}
        private void OpResume(){deck._SongContinue();}
        private void OpTitle(){deck._Home();}
        private void OpLeave(){deck._LeaveSeat();}
        private void OpPhotoCardPoint(){
            if(deck.photoBoard==null)return;
            if(deck.mine)deck._PhotoLeaveIndex(OgeMenu._Picked(os));
            else deck.photoBoard._ShowPhoto(OgeMenu._Picked(os));
        }
        private void OpPhotoCardMenu(){deck._PhotoLeaveIndex(OgeMenu._Picked(os));}
        private void OpPhotoList(){if(deck.photoBoard!=null)deck.photoBoard._ToggleList();}
        private void OpPhotoClose(){
            if(deck.photoBoard==null)return;
            if(OgeMenu._View(os)==9)deck.photoBoard._DismissCard();
            else deck.photoBoard._CloseList();
        }
        private void OpSignal(){MenuSignal(OgeMenu._Picked(os));}
        private void OpSound(){
            deck.bus.bgm=OgeMenu._Bgm(os);
            deck.bus.se=OgeMenu._Se(os);
            _Settings();
        }
        private void OpRedraw(){}
        private void OpWatchWindow(){var o=_Options();if(o!=null)o._ApplyWatch(OgeMenu._View(os)==7?17:3);}
        private void OpWatchVolume(){var o=_Options();if(o!=null)o._ApplyWatch(19);}
        private void OpCheer(){var o=_Options();if(o!=null)o._ApplyWatch(20);}
        private void OpEnter(){deck._Enter();}
        private void OpConsumed(){}
        public void _MenuReset(bool logo){
            OgeMenu._Reset(os,logo,deck.bus.bgm,deck.bus.se,OgePlay._Delay());
            OgeMenu._Own(os,MenuOwn());
            logoAlpha=0f;
        }
        // watch/logs は呼び手(options)が自 behaviour 内で用意する。ここから options へ外部呼び出しで取りに行かない。
        // 戻り値は着席した持ち主か。観戦の面の並べ直し(_SyncSurfaces)は呼び手が自前でやる。
        public bool _MenuScene(int scene,float elapsed,bool join,int device,int jumpRow,bool book,bool cursor,bool credits,int watch,bool logs){
            OgeMenu._Own(os,MenuOwn()); // 題で回した値の番号も毎回渡す(Web の scene と同じ)
            bool ready=OgeMenu._Rested(os);
            bool seatedOwner=own&&deck!=null&&deck.mine&&deck.sitting;
            OgeMenu._Scene(os,scene,elapsed,OgePlay._Protect(),ready,seatedOwner,true,join,device,jumpRow,logs,credits,book,cursor,seatedOwner?0:watch);
            // 未着席でも本人のレイだけを表示。外れたら方向入力用の選択は残し、光だけ消す。
            OgeMenu._Ray(os,deck._PanelFocus());
            if(deck!=null)deck._ApplyScene(OgeMenu._Stage(os),OgeMenu._Show(os));
            return seatedOwner;
        }
        public void _MenuFocus(int id){
            if(OgeMenu._List(os)&&deck.photoBoard!=null){
                if(deck.photoBoard._ListPoint(id))_MenuTick();
                return;
            }
            if(!own||!OgeMenu._Has(os,id))return;
            int previous=OgeMenu._Aimed(os);
            bool changed=OgeMenu._Aim(os,id);
            if(changed)_MenuTick();
            if(changed||previous!=OgeMenu._Aimed(os))MenuPaint();
        }
        public int _Hit(float x,float y){
            int count=deck.photoBoard==null?0:deck.photoBoard._LogCount();
            return OgeMenu._Hit(os,x,y,count);
        }
        public void _PhoneSlot(int slot){
            deck._Reserve();
            _MenuPress(16+slot,0,0,false,false,false,0);
        }
        // 未着席者を含む全員のレイ＋トリガー押し(D-102: ボタンの押し方を OS の 1 か所に集約)。
        public void _PointPress(int id){
            if(deck==null||id<0)return;
            int op=0;
            if(OgeMenu._List(os)&&deck.photoBoard!=null){
                op=OgeMenu._AnswerList(os,-1,0,true,id,deck.photoBoard._LogCount());
                deck.photoBoard._SetFocusRow((op>>8)-1);op&=255;
            }else{
                op=OgeMenu._Apply(os,id,OgeMenu._Action(os,id),OgePlay._MenuHas(os[8],id),0,0,0);
            }
            if(op==0){PlayCue();return;}
            // <op_dispatch_point>
            // Generated from game/shelf/menu.ts <op_table> by menu_ops.cjs. Do not edit by hand.
            if(op==13){OpWatchVolume();PlayCue();return;}
            PlayCue();
            // op 1 開始: 何もしない(着席者の操作)
            // op 2 再挑戦: 何もしない(着席者の操作)
            // op 3 中断: 何もしない(着席者の操作)
            // op 4 再開: 何もしない(着席者の操作)
            // op 5 タイトル: 何もしない(着席者の操作)
            // op 6 降りる: 何もしない(着席者の操作)
            if(op==7){OpPhotoCardPoint();return;}
            if(op==8){OpPhotoList();return;}
            if(op==9){OpPhotoClose();return;}
            // op 10 ゲームへの合図: 何もしない(着席側の合図)
            // op 11 音を適用: 何もしない(着席側の設定)
            if(op==12){OpWatchWindow();return;}
            if(op==14){OpCheer();return;}
            if(op==15){OpEnter();return;}
            if(op==16){OpConsumed();return;}
            // </op_dispatch_point>
        }
        public bool _Card(int id){
            if(deck!=null)deck._Reserve();
            return _MenuPress(id,0,0,false,false,false,0);
        }
        public bool _MenuPress(int point,int dir,int key,bool confirm,bool back,bool interrupt,int mask){
            if(!_Mine())return false;
            logoAlpha=OgeMenu._Logo(os,0,true);
            MenuPaint();
            point=OgeMenu._Door(os,point);
            int card=OgeMenu._Ask(os,point,dir,confirm,back,interrupt,true);
            if(card==-9)return false;
            int op=0;
            if(OgeMenu._Listed(os,card)){
                if(deck.photoBoard!=null){
                    op=OgeMenu._AnswerList(os,deck.photoBoard._FocusRow(),dir,confirm,card,deck.photoBoard._LogCount());
                    deck.photoBoard._SetFocusRow((op>>8)-1);op&=255;
                }
                if(op==0){PlayCue();return true;}
            }else{
                int action=MenuCommand(OgeMenu._Key(os,key),card,mask,OgeMenu._Action(os,card));
                op=OgeMenu._Answer(os,card,dir,action,MenuHelp());
                if(op==0){PlayCue();if(dir!=0)MenuPaint();return false;}
            }
            // <op_dispatch_menu>
            // Generated from game/shelf/menu.ts <op_table> by menu_ops.cjs. Do not edit by hand.
            if(op==11)OpSound();
            PlayCue();
            if(op==1){OpBegin();return true;}
            if(op==2){OpBegin();return true;}
            if(op==3)OpPause();
            if(op==4)OpResume();
            if(op==5){OpTitle();return true;}
            if(op==6){OpLeave();return true;}
            if(op==7){OpPhotoCardMenu();return true;}
            if(op==8)OpPhotoList();
            if(op==9)OpPhotoClose();
            if(op==10)OpSignal();
            if(op==12)OpRedraw();
            // op 13 観戦の音量: 何もしない(着席側では出ない)
            // op 14 応援: 何もしない(着席側では出ない)
            // op 15 席に入る: 何もしない(着席済み)
            if(op==16){OpConsumed();return true;}
            // </op_dispatch_menu>
            MenuPaint();
            if(op==3||op==4)_Publish();
            return true;
        }
        // 指して選ぶゲームか(規則に _PointNo がある)と、画面 960×540 の点の受け口。act 0 動いた・1 押した・2 離した・3 取り消し・4 二つ目の釦
        public virtual bool _PointWanted(){return false;}
        public virtual void _PointAt(float x,float y,int act,bool touch){}
        // デスクトップ全画面の視線ポインタ(画面座標 -960..960, -540..540)と左クリック。
        public virtual void _DesktopPoint(Vector2 pos,bool inside,bool moved,bool clicked){}
        // 記念撮影の中身はゲームが game/<ゲーム>.photo.json で宣言し、背景は glsl の ogePhotoBg に書く(shelf/photo.glsl)。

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
        // 応援を並べる時計(遊びのコマ)。次の応援まで CheerGap コマ空ける。
        protected abstract int CheerClock();
        protected virtual int CheerGap(){return 360;}
        // 応援が届いた時に何を起こすか(遊ぶ本人の端末で、刻みの中で呼ぶ。観る人へはゲームの入力の記録で伝える)。
        protected abstract void CheerLanded(int donor);

        private int[] cheers=new int[OgeCheer._CheerSize()]; // 列の持ち方は OgeCheer
        protected int waiting; // 待つ人の数の写し(Port が読む)
        protected void ClearGifts(){OgeCheer._CheerClear(cheers);waiting=0;}
        // 観る人の「応援する」。全員へ送り、見ている遊ぶ人(pid)だけが受ける。
        public void _SendCheer(int pid,int run)
        {
            var o=_Options();
            if(o==null||!o.allowCheer||own||peer!=pid||run!=seenRound)return;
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
            if(own&&o!=null&&o.allowCheer&&run==round&&CheerOpen()&&OgeCheer._CheerOffer(cheers,id))waiting++;
        }
        // 遊ぶ本人の刻みの中で呼ぶ。間を空けて1つずつ届ける。
        public void _DeliverCheer()
        {
            if(!own||!CheerOpen())return;
            int id=OgeCheer._CheerTake(cheers,CheerClock(),CheerRoom());
            if(id<0)return;
            waiting--;
            var from=VRCPlayerApi.GetPlayerById(id);
            if(!Utilities.IsValid(from))return; // もう居ない人は間を使わない
            OgeCheer._CheerLanded(cheers,CheerClock(),CheerGap());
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
