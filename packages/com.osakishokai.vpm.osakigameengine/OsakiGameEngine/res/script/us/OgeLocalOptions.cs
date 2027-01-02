using UnityEngine;
using UnityEngine.UI;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

namespace com.osakishokai.osakigameengine.us
{
    public abstract class OgeLocalOptions : UdonSharpBehaviour
    {
        [Header("音と演出（この台の初期値）")]
        // 音の大きさは、この 2 本だけ。真ん中が標準、0 で無音(BGM が 0 の台は、ワールドの曲も消さない)。大きさの決まりは OgeLevel._Slide
        [Range(0f,1f)] public float musicVolume=.5f;
        [Range(0f,1f)] public float effectVolume=.5f;
        public bool allowCheer=true;
        // 前の版の設定。作者が変えた値を 2 本へ移す(OgeVolumeMove)時に読むだけ
        [HideInInspector] public bool muteMusic,muteEffect;
        [HideInInspector] public float gameLevel=.16f;
        public const float Quiet=.20f;   // スライドの真ん中と同じ
        private const float Reach=6f;    // 音が 0 になる距離(m。画面の真ん中から)。台を縮めても縮めない。ほかの距離は、これからの割合(OgeHall)
        public AudioSource[] worldMusic=new AudioSource[0];
        [HideInInspector] public OgeWorldMute[] gates=new OgeWorldMute[0];
        [HideInInspector] public bool product;
        // 1 枚絵 UI ゲームでは遊ぶ本人のボタンをすべて画面全体の Play Canvas に置くため、本人時は bar(ControlBar) を隠す。
        [HideInInspector] public bool ownerUiOnPlay;
        // 差し込まれたゲーム(土台の口)。台・遊ぶ本人かはここから引く。
        protected abstract OgeGame Game();
        protected OgeDeck Host(){return Game().deck;}
        protected bool PlayingHere(){return Game().own;}
        protected abstract void ShowGuide(bool headset);
        // 応援の札と知らせは OGE 標準。全ゲーム「応援する」/「応援済」、
        // 知らせは「<名前>さんから応援がとどいた!」。ゲームが言い方を替える口は持たない。
        // 中断メニューの「設定」を開け閉めした時に、ゲームが札を並べ直す。
        protected abstract void Arrange();
        protected abstract int BestScore(bool alternate);
        protected abstract void ImportScores(int regular,int alternate);
        protected abstract string ScoreKey(bool alternate);
        [HideInInspector] public GameObject bar,guide;
        [HideInInspector] public GameObject cheerBtn,guideBtn,settingsBtn;
        // 観戦者の消音: 画面の内側・右上に、押せるボタンと分かる台座つきで置く。
        // 押すと BGM・SE をまとめて切る/戻す。遊んでいる本人には出さない。作りは OgeStandardUi.BuildSpeaker。
        [HideInInspector] public GameObject speaker,joinBtn;
        private bool holding,ready,dataReady,owner,visitor,guiding;
        private int peer=-1,session,stage=-1,sentRun,sentPlayer=-1;
        private bool halted;
        private float noticeBorn;
        private bool noticeOn;
        private Color[] noticeName=new Color[5];
        private int written,assisted;
        // 端末の判定(土台): 0=PC 1=VR 2=タッチ。controller=PC でパッド。vrJump=VR 機種のジャンプの絵の番号。
        [System.NonSerialized] public int device;
        [System.NonSerialized] public bool controller;
        protected int vrJump=1;
        protected bool mobilePlatform,headset;
        // 端末が替わった時(changed)・入力の機種が替わった時に、ゲームが画面を直す。
        protected virtual void DeviceChanged(bool changed){}
        protected virtual void DeviceOpened(){}
        protected virtual void MethodChanged(){}
        private void SetMethod(int inputCode){
            int before=device;
            var game=Game();
            device=game!=null&&game.deck!=null?game.deck._Kind(inputCode,mobilePlatform,headset):OgeExit.DeviceKind(inputCode,mobilePlatform,headset);
            controller=OgeExit.IsController(device,inputCode);
            if(device==1)vrJump=OgeExit.VrJumpIcon(inputCode);
            if(before!=device)layoutStamp=-1; // 札の置き方は端末でも変わる。OS の印は、端末が替わっただけでは増えない
            DeviceChanged(before!=device);
        }
        public void _Device(){
            mobilePlatform=OgeExit.IsMobilePlatform();
            headset=OgeExit.IsLocalVr();
            SetMethod(OgeExit.LastInputCode());
            var game=Game();
            if(game!=null&&game.own)DeviceOpened();
        }
        public void _Method(int inputCode){SetMethod(inputCode);MethodChanged();}
        public void _Open()
        {
            ready=true;
            bool first=OgeMenu._SoundFirst();
            Host().bus.bgm=first;Host().bus.se=first;
            Host().music.mute=false;Host().voice.mute=false;
            if(speaker!=null)speaker.SetActive(false);
            if(joinBtn!=null)joinBtn.SetActive(false);
            bar.SetActive(false);guide.SetActive(false);HideToast();
            _ReadBest();
        }
        public override void OnPlayerRestored(VRCPlayerApi p)
        {
            if(!Utilities.IsValid(p)||!p.isLocal)return;
            dataReady=true;
            if(ready){_ReadBest();_WriteBest();}
        }
        public void _ReadBest()
        {
            var p=Networking.LocalPlayer;
            if(!ready||!dataReady||!Utilities.IsValid(p))return;
            int n=0,h=0;
            if(PlayerData.TryGetInt(p,ScoreKey(false),out n))written=n;
            if(PlayerData.TryGetInt(p,ScoreKey(true),out h))assisted=h;
            ImportScores(written,assisted);
        }
        public void _WriteBest()
        {
            if(!ready||!dataReady)return;

            _ReadBest();
            int best=(int)OgePlay._BestMerge(written,BestScore(false));
            if(best!=written){written=best;PlayerData.SetInt(ScoreKey(false),written);}
            int helped=(int)OgePlay._BestMerge(assisted,BestScore(true));
            if(helped!=assisted){assisted=helped;PlayerData.SetInt(ScoreKey(true),assisted);}
        }
        private void World(bool on)
        {
            if(holding==on)return;
            holding=on;
            if(gates==null)return;
            for(int i=0;i<gates.Length;i++)if(gates[i]!=null){
                if(on)gates[i]._Take();else gates[i]._GiveBack();
            }
        }

        private int hear;
        public void _Hear(bool sounding,float distance)
        {
            if(hear==0&&!sounding)return;
            int was=hear;
            hear=OgeHall._Hear(sounding,distance,Host().music.maxDistance,hear);
            if((was>0)!=(hear>0))World(OgeHall._WorldMute(Tune(),owner,visitor,halted,hear));
        }
        protected void OnDisable(){World(false);}
        // 台の戻し(OgeDeck.GiveBack)から。ゲームが止まっていても、止めたワールドの BGM を返す。ゲームが動いていれば、次の _State で決め直す
        public void _LetGo(){hear=0;owner=false;visitor=false;peer=-1;stage=-1;World(false);}
        protected void OnEnable(){if(ready)_Audio();}
        // ゲームの曲が鳴る台か。0 にした台は、ワールドの曲を消さない
        private bool Tune(){return Host().bus.bgm&&musicVolume>0f;}
        public void _Audio()
        {
            if(!ready)return;
            var d=Host();
            float blend=owner?0f:1f;
            d.voice.spatialBlend=blend;d.music.spatialBlend=blend;
            OgeLevel._Set(d.loud,OgeMenu._Music(stage,true,1f),d.bus.bgm,d.bus.se,OgeLevel._Slide(musicVolume),OgeLevel._Slide(effectVolume));
            d.voice.mute=!OgeLevel._Se(d.loud);d.music.mute=!OgeLevel._Bgm(d.loud);
            float full=OgeHall._Full(Reach);
            d.voice.minDistance=full;d.music.minDistance=full;d.voice.maxDistance=Reach;d.music.maxDistance=Reach;d._Levels();

            World(OgeHall._WorldMute(Tune(),owner,visitor,halted,hear));
            if(bar.activeSelf)LayoutControls();
        }
        public void _State(int id,int run,int mode,bool paused)
        {
            if(!ready)return;
            bool mine=PlayingHere();
            int turn=OgeHall._Turn(owner,mine,peer,id,session,run,stage,mode,halted,paused);
            if(turn==0)return;
            guiding=false;guide.SetActive(false);
            if((turn&2)!=0)HideToast();
            layoutStamp=-1;
            owner=mine;peer=id;session=run;stage=mode;halted=paused;
            visitor=OgeHall._Visitor(owner,id);
            var h=Host();
            bool photo=h!=null&&h.photoBoard!=null&&h.photoBoard._IsShowing();
            bar.SetActive(OgeHall._BarShown(visitor,photo));
            if(speaker!=null&&OgeHall._SpeakerHidden(owner,photo))speaker.SetActive(false);
            if(settingsBtn!=null)settingsBtn.SetActive(false);
            LayoutControls();
            _Audio();
        }
        // 既存 prefab の透明な入力面。配置は OS が貸した札の矩形だけを使う。
        protected void _PlaceInputs(Transform pad){
            var game=Game();
            for(int i=0;i<pad.childCount;i++){
                var tr=pad.GetChild(i);
                if(tr.GetComponent<CanvasGroup>()==null)continue;
                int slot=-1;
                for(int k=0;k<7;k++)if(tr.name==OgeBus.PhoneInput(k))slot=k;
                if(slot<0){
                    if(tr.GetComponent<CanvasGroup>().alpha==0f)tr.gameObject.SetActive(false);
                    continue;
                }
                var rect=game._Knob(slot);
                tr.gameObject.SetActive(rect.z>0f);
                if(rect.z<=0f)continue;
                OgeBus.PlacePhoneRect(tr.GetComponent<RectTransform>(),rect);
            }
        }
        public void _BoardEffect(){Game()._PhoneSlot(5);}
        public void _BoardMusic(){Game()._PhoneSlot(4);}
        public void _BoardSettings(){Game()._PhoneSlot(3);}
        public void _Settings(){if(PlayingHere())_BoardSettings();}
        private OgeDeck deckCache;
        private OgePhotoBoard boardCache;
        private OgeBus busCache;
        private OgeDeck DeckCached(){
            if(deckCache==null)deckCache=Host();
            if(deckCache!=null){
                if(boardCache==null)boardCache=deckCache.photoBoard;
                if(busCache==null)busCache=deckCache.bus;
            }
            return deckCache;
        }
        public int _BoardState(){
            DeckCached();
            return boardCache!=null?boardCache._MenuState():0;
        }
        public int _WatchFlags(int boardState){
            return OgeHall._WatchOver(boardState,OgeHall._Watch(visitor,allowCheer&&OgePlay._Cheer(stage,halted),
                OgeMenu._Sound(busCache!=null&&busCache.bgm,busCache!=null&&busCache.se),OgePlay._Send(sentPlayer==peer,sentRun==session)));
        }
        private int layoutStamp=-1;
        private void Surface(GameObject panel,int channel){
            if(panel==null)return;
            if(OgeExit.IsLocalVr()){panel.SetActive(false);return;}
            var state=Game().os;
            int id=OgeHall._Surface(state,channel);
            bool on=id>=0;
            panel.SetActive(on);
            if(!on)return;
            OgeBus.PlaceGameRect(panel.GetComponent<RectTransform>(),Host().transform.parent,OgeUiLayout.UiRect(OgeMenu._View(state),id,device));
            // 元の板は最初から透明な当たり面だけ。絵と字は画面の 822〜824 行で描く。
        }
        public void _LayoutControls(){layoutStamp=-1;if(Game()==null||!Game().own)LayoutControls();}
        // owner は _State で受けた自前の値。毎コマ game.own を外部読みしない
        public void _SyncSurfaces(){if(!owner)LayoutControls();}
        private OgeGame gameCache;
        private int[] osCache;
        private void LayoutControls(){
            if(gameCache==null){gameCache=Game();if(gameCache!=null)osCache=gameCache.os;}
            var game=gameCache;
            if(game==null||!ready)return;
            var d=DeckCached();
            if(layoutStamp==OgeMenu._Stamp(osCache))return;
            layoutStamp=OgeMenu._Stamp(osCache);
            if(bar!=null){var p=bar.transform.localPosition;p.z=OgeBus.ControlsZ;bar.transform.localPosition=p;}
            Surface(speaker,0);
            Surface(cheerBtn,1);
            Surface(guideBtn,2);
            Surface(joinBtn,4);
        }
        public virtual Vector2 _ControlsBand(){return new Vector2(OgeUiLayout.ControlsBandY0,OgeUiLayout.ControlsBandY1);}
        public void _Speaker(){WatchPress(0);}
        public void _Cheer(){WatchPress(1);}
        public void _Guide(){
            if(PlayingHere()){Game()._PhoneSlot(2);return;}
            WatchPress(2);
        }
        private void WatchPress(int channel){
            if(owner)return;
            var game=Game();
            int id=OgeHall._Surface(game.os,channel);
            if(id>=0)game._PointPress(id);
        }
        public void _ApplyWatch(int op){
            if(owner)return;
            var game=Game();
            int act=OgeHall._WatchAct(op,sentPlayer==peer,sentRun==session);
            if((act&1)!=0){
                var d=Host();
                bool sound=OgeMenu._SoundFlip(d.bus.bgm,d.bus.se);
                d.bus.bgm=sound;d.bus.se=sound;
                _Audio();
                bool restart=OgeHall._Restart(visitor,halted,d.bus.bgm,d.music.isPlaying);
                if(restart)d._SongStart();
            }
            if((act&2)!=0){
                guiding=!guiding;
                guide.SetActive(guiding);
                ShowGuide(OgeExit.IsLocalVr());
            }
            if((act&4)!=0){
                sentPlayer=peer;sentRun=session;
                game._SendCheer(peer,session);
            }
            game.SendCustomEvent("_RefreshUi");
        }
        // 応援の知らせ。絵・動き・消えるまでの長さは画面の 1 枚絵が持つ。ここは名前と、出てからの秒を行 785〜790 へ書くだけ。
        // 名前は16字+省略、改行なし。
        public void _Notice(string who)
        {
            if(string.IsNullOrEmpty(who))return;
            who=OgeTextMap.Short(who.Replace("\n"," ").Replace("\r"," "));
            string chars=OgeTextMap.Chars();
            for(int i=0;i<noticeName.Length;i++){
                var c=Color.clear;
                for(int k=0;k<4;k++){
                    int n=i*4+k;
                    if(n>=who.Length)break;
                    int g=chars.IndexOf(who[n]);if(g<0)g=chars.IndexOf('?');
                    c[k]=g+1;
                }
                noticeName[i]=c;
            }
            noticeBorn=Time.time;
            if(noticeOn)return;
            noticeOn=true;_NoticeTick();
        }
        private void HideToast(){noticeOn=false;}
        protected void WriteNotice(Color[] row)
        {
            if(!noticeOn){row[OgePanel.RowCheer]=Color.clear;return;}
            row[OgePanel.RowCheer]=new Color(Time.time-noticeBorn,1f,0f,0f);
            System.Array.Copy(noticeName,0,row,OgePanel.RowCheerName,noticeName.Length);
        }
        // 止まっている画面(題・中断)でも動くよう、出ている間だけ画面を描き直させる。
        // 基底クラスの Update は UdonSharp の子プログラムに入らないので、遅延イベントで刻む。
        public void _NoticeTick()
        {
            if(!OgeCheer._Notice(Time.time-noticeBorn))HideToast();
            Game().SendCustomEvent("_RefreshUi");
            if(noticeOn)SendCustomEventDelayedFrames(nameof(_NoticeTick),1);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
