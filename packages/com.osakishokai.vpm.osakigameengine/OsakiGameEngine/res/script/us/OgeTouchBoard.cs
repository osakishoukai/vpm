using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Rendering;
using UdonSharp;
namespace com.osakishokai.osakigameengine.us
{

    public abstract class OgeTouchBoard : UdonSharpBehaviour
    {
        protected abstract bool PhoneGame();
        protected abstract void BoardJump();
        protected abstract void BoardLost();
        protected abstract void BoardDevice(int inputCode);
        protected abstract void BoardPoint();
        protected abstract void BoardCover();
        // 指して選ぶゲーム(規則に _PointNo)のスマホ: 絵の上に透明な板 Point を重ねる。Udon は指の座標を読めないので、
        // 横はその段の Slider の値、縦は 36 段(960×540 の 15 刻み)のどれに触れているかで読む。段の数はマスの数と関係なくいつも同じ
        private UnityEngine.UI.Slider finger;
        private int fingerHigh,fingerLow;
        protected abstract bool PointBoard();
        protected abstract void PointFinger(int act);
        protected bool Fingering(){return finger!=null;}
        // 絵の左上 0,0・右下 1,1
        protected Vector2 FingerAt(){return finger==null?new Vector2(-1f,-1f):new Vector2(finger.value,(fingerHigh*6+fingerLow+.5f)/36f);}
        public void _PointOn(){
            if(!PhoneGame()||!PointBoard())return;
            _PointCancel(); // 前の指が残っていたら、離した知らせが来なかった物として取り消し、この指を新しい押しにする(2 本目の指と見分ける口は無い。時計では切らない: つまんだまま考える)
            var plate=(touchSurface!=null?touchSurface:transform.parent.Find("PhonePad")).Find("Point");
            if(plate==null)return;
            finger=plate.Find("Row"+(fingerHigh*6+fingerLow)).GetComponent<UnityEngine.UI.Slider>();
            PointFinger(1);
        }
        public void _PointOff(){if(finger==null)return;PointFinger(2);finger=null;}
        protected void _PointCancel(){if(finger==null)return;PointFinger(3);finger=null;}
        public void _PointHigh0(){fingerHigh=0;}
        public void _PointLow0(){fingerLow=0;}
        public void _PointHigh1(){fingerHigh=1;}
        public void _PointLow1(){fingerLow=1;}
        public void _PointHigh2(){fingerHigh=2;}
        public void _PointLow2(){fingerLow=2;}
        public void _PointHigh3(){fingerHigh=3;}
        public void _PointLow3(){fingerLow=3;}
        public void _PointHigh4(){fingerHigh=4;}
        public void _PointLow4(){fingerLow=4;}
        public void _PointHigh5(){fingerHigh=5;}
        public void _PointLow5(){fingerLow=5;}
        protected bool padHeld;
        protected bool Fingers(){return band!=null;} // 指の台を引いている
        private float phoneLast=-1f;
        private UnityEngine.UI.Slider band;
        private RectTransform origin,knob,pull;
        private float boardPull=264f; // いっぱいまで引く長さ(盤の目盛り)。全画面では PlaceBoard が窓から決める
        private Transform idlePad;
        [HideInInspector] public float boardOffset;
        [HideInInspector] public float boardPlayScale=1f;
        [System.NonSerialized] public Transform touchSurface;
        private float zeroX;
        [HideInInspector] public Vector3 boardMargins=new Vector3(.88f,.94f,.86f);
        [HideInInspector] public Vector3 boardStick=new Vector3(8,.25f,65);
        private Transform display,window;
        private Camera lens;
        private RenderTexture film;
        private bool sizing,boardKeys,usesLens,boardLive;
        private float fitW,fitH;
        // 左の帯を画面の端まで伸ばした分(帯の幅を 1 とする)。スライダーの値を元の帯の座標へ戻すのに使う
        private float bandGrow;
        // 全画面の板(OgeDisplay)は不透明で画面の端まで覆う。その間も本人のカメラは裏で部屋と筐体の画面を
        // 描いていた(誰にも見えない)。板が出ている間だけ場面の層を外す。
        // 残す層: UI(5)・VRChat のメニューと名札(12)・鏡(18)・InternalUI(19)・VRChat の予約(3・6・7・15・16・20・21)。
        // 外した分だけを覚えて戻すので、2 台が重なっても・ワールドが別に外していても壊さない。
        private const int WorldLayers=~((1<<3)|(1<<5)|(1<<6)|(1<<7)|(1<<12)|(1<<15)|(1<<16)|(1<<18)|(1<<19)|(1<<20)|(1<<21));
        // 板が場面を覆っている(ほかの台の観戦の段も「見えていない」にする)
        [System.NonSerialized] public bool covers;
        private int coveredLayers;
        private bool coveredSky;
        private void Cover(bool on){
            if(covers==on)return;
            covers=on;
            var eye=VRCCameraSettings.ScreenCamera;
            if(eye==null)return;
            int now=eye.CullingMask.value;
            LayerMask next=default(LayerMask);
            if(on){
                coveredLayers=now&WorldLayers;
                next.value=now&~WorldLayers;
                coveredSky=eye.ClearFlags==CameraClearFlags.Skybox;
                if(coveredSky)eye.ClearFlags=CameraClearFlags.SolidColor;
            }else{
                next.value=now|coveredLayers;
                coveredLayers=0;
                if(coveredSky)eye.ClearFlags=CameraClearFlags.Skybox;
                coveredSky=false;
            }
            eye.CullingMask=next;
            BoardCover();
        }
        public void _HideView(){
            usesLens=false;
            Cover(false);
            if(display!=null)display.gameObject.SetActive(false);
            if(lens!=null){lens.enabled=false;lens.gameObject.SetActive(false);}
            if(touchSurface!=null){_StickOff();_PadLand();_PointCancel();touchSurface=null;}
            var plane=transform.parent.Find("PhonePad");
            if(plane!=null){
                var group=plane.GetComponent<CanvasGroup>();
                if(group!=null){group.alpha=1;group.blocksRaycasts=true;}
            }
        }
        public bool _Flat(int kind,bool mobile,bool seated,bool manual){
            return seated&&(kind==0&&!mobile||kind==2&&mobile&&!manual);
        }

        private void EnsureFilm(UnityEngine.UI.RawImage picture,int rw,int rh){
            if(film==null||film.width!=rw||film.height!=rh){
                if(film!=null)film.Release();
                film=new RenderTexture(rw,rh,24,RenderTextureFormat.ARGB32);
                film.filterMode=FilterMode.Point;film.wrapMode=TextureWrapMode.Clamp;
            }
            picture.texture=film;
            lens.targetTexture=film;
        }
        public Transform _Present(int kind,bool mobile,bool seated,bool manual,Texture source){
            if(!_Flat(kind,mobile,seated,manual)){_HideView();return null;}
            var root=transform.parent;
            if(display==null){
                display=root.Find("OgeDisplay");if(display==null)return null;
                window=display.Find("Window");lens=root.Find("OgeLens").GetComponent<Camera>();
            }
            var picture=window.Find("Game").GetComponent<UnityEngine.UI.RawImage>();
            boardKeys=kind==2;
            usesLens=source==null;
            var keys=window.Find("Keys");
            var mouse=window.Find("Pointer");
            display.gameObject.SetActive(true);
            Cover(true);
            keys.gameObject.SetActive(boardKeys);if(mouse!=null)mouse.gameObject.SetActive(!boardKeys);
            var pad=root.Find("PhonePad");
            var group=pad.GetComponent<CanvasGroup>();group.alpha=boardKeys?0:1;group.blocksRaycasts=!boardKeys;
            var plate=pad.Find("Point");
            bool live=boardKeys&&(pad.Find("Float").gameObject.activeSelf||plate!=null&&plate.gameObject.activeSelf);
            boardLive=live;fitW=-1f; // 絵とキーの置き場所は FitWindow が決め直す
            if(usesLens){
                float unit=Mathf.Max(.01f,root.lossyScale.y);
                int rw=kind==0?1920:1536,rh=kind==0?1080:864;
                EnsureFilm(picture,rw,rh);
                lens.aspect=picture.rectTransform.sizeDelta.x/picture.rectTransform.sizeDelta.y;
                lens.orthographicSize=picture.rectTransform.sizeDelta.y*.5f*root.Find("PhonePad").localScale.y*unit;
                lens.nearClipPlane=.003f*unit;lens.farClipPlane=.211f*unit;
                // 写すのは画面と UI だけ。持てる物の層(13)を入れると、横の観戦タブレット(画面と同じ 8 回描き)が絵の外で描かれる
                lens.cullingMask=1|(1<<5);
                lens.gameObject.SetActive(true);lens.enabled=true;
            }else{
                lens.enabled=false;lens.gameObject.SetActive(false);picture.texture=source;
            }
            if(boardKeys){
                touchSurface=keys;
                for(int k=0;k<keys.childCount;k++){
                    var dst=keys.GetChild(k);var src=pad.Find(dst.name);
                    if(src==null){dst.gameObject.SetActive(false);continue;}
                    dst.gameObject.SetActive(src.gameObject.activeSelf);
                    if(!src.gameObject.activeSelf||live)continue;
                    var a=dst.GetComponent<RectTransform>();var b=src.GetComponent<RectTransform>();
                    a.anchorMin=b.anchorMin;a.anchorMax=b.anchorMax;a.anchoredPosition=b.anchoredPosition;a.sizeDelta=b.sizeDelta;
                }
            }else if(touchSurface!=null){_StickOff();_PadLand();_PointCancel();touchSurface=null;}
            FitWindow();
            if(!sizing){sizing=true;SendCustomEventDelayedFrames(nameof(_ResizeWindow),2);}
            return window;
        }
        public void _ResizeWindow(){
            // 台ごと消された時も、部屋が見えないまま残さない
            if(display==null||!display.gameObject.activeInHierarchy){sizing=false;Cover(false);return;}
            FitWindow();SendCustomEventDelayedFrames(nameof(_ResizeWindow),4);
        }
        private void FitWindow(){
            var r=display.GetComponent<RectTransform>().rect;
            if(r.width<=0||r.height<=0||r.width==fitW&&r.height==fitH)return;
            fitW=r.width;fitH=r.height;
            var box=window.Find(boardKeys?"Keys":"Game").GetComponent<RectTransform>().sizeDelta;
            float ratio=boardKeys?(float)OgePlay._PadScale(fitW,fitH,box.x,box.y,boardMargins.x,boardMargins.y,boardMargins.z):
                Mathf.Min(fitW/box.x,fitH/box.y);
            window.localScale=new Vector3(ratio,ratio,1f);
            PlaceBoard(ratio,box);
            if(usesLens&&lens!=null&&lens.enabled){
                var gameRect=window.Find("Game").GetComponent<RectTransform>();
                float gs=gameRect.localScale.y;
                int maxW=boardKeys?1920:3840,maxH=boardKeys?1080:2160;
                int rh=Mathf.Clamp(Mathf.RoundToInt(gameRect.sizeDelta.y*ratio*gs),540,maxH);
                rh=Mathf.Max(540,(rh/2)*2);
                int rw=Mathf.Clamp(Mathf.RoundToInt(rh*(gameRect.sizeDelta.x/gameRect.sizeDelta.y)),960,maxW);
                EnsureFilm(gameRect.GetComponent<UnityEngine.UI.RawImage>(),rw,rh);
            }
        }
        // 遊ぶ間は、絵を窓いっぱいに出し、キーは外の余白へ置く。
        // 題・結果・中断と PC は、絵を窓の真ん中に等倍で置く
        private void PlaceBoard(float unit,Vector2 box){
            var picture=window.Find("Game").GetComponent<RectTransform>();
            var keys=window.Find("Keys").GetComponent<RectTransform>();
            if(!boardKeys||!boardLive){
                picture.anchoredPosition=Vector2.zero;picture.localScale=Vector3.one;
                keys.anchoredPosition=Vector2.zero;
                return;
            }
            // 以下は盤の目盛り(窓の大きさを unit で割る)
            float full=picture.sizeDelta.x,w=fitW/unit,h=fitH/unit;
            float basis=full*(boardPlayScale>0?boardPlayScale:1f);
            float l=(float)OgePlay._PadBand(box.x,basis,boardOffset),r=box.x-l-basis;
            float wide=(float)OgePlay._PadWidth(w,h,full/box.y);
            float from=(float)OgePlay._PadFrom((w-wide)*.5f,l);
            float shift=(float)OgePlay._PadTo(w,(w+wide)*.5f,r)-from-box.x;
            picture.localScale=Vector3.one*(wide/full);
            picture.anchoredPosition=Vector2.zero;
            boardPull=(float)OgePlay._PullFull(wide*unit)/unit;
            keys.anchoredPosition=new Vector2(from+box.x*.5f-w*.5f,-(float)OgePlay._PadDrop(h,box.y,wide*box.y/full));
            for(int k=0;k<keys.childCount;k++){
                var key=keys.GetChild(k).GetComponent<RectTransform>();
                if(key.anchorMin.x<.5f)continue;
                key.anchoredPosition=new Vector2(shift,key.anchoredPosition.y);
                // 絵に深く重なる丸だけ透かす
                var ink=key.GetComponent<UnityEngine.UI.Image>();
                if(ink==null)continue;
                float dx=keys.anchoredPosition.x+(key.anchorMin.x-.5f)*box.x+shift,dy=keys.anchoredPosition.y+(key.anchorMin.y-.5f)*box.y+key.anchoredPosition.y;
                Color tone=ink.color;tone.a=(float)OgePlay._PadClear(dx,dy,wide*.5f,wide*box.y/full*.5f,key.sizeDelta.x);ink.color=tone;
            }
            var plate=keys.Find("Point"); // 指して選ぶ板は、広げた絵にぴったり重ねる
            if(plate!=null){
                var over=plate.GetComponent<RectTransform>();
                over.anchoredPosition=picture.anchoredPosition-keys.anchoredPosition;over.sizeDelta=picture.sizeDelta*(wide/full);
            }
            // 左の帯は画面の端まで触れる
            var area=keys.Find("Float").GetComponent<RectTransform>();
            float extra=from;
            bandGrow=extra/(box.x*area.anchorMax.x);
            for(int k=0;k<10;k++)area.Find("Band"+k).GetComponent<RectTransform>().offsetMin=new Vector2(-extra,0);
        }
        [System.NonSerialized] public float pointX,pointY;
        [System.NonSerialized] public int pointRow=-1,pointCount;
        [System.NonSerialized] public int lastPick,repeatPick,pickSerial;
        protected void PickKey(string key){
            var touch=transform.parent.Find("PhonePad");
            if(touch==null)return;
            var action=touch.Find(key);if(action==null)return;
            var uv=action.GetComponent<RectTransform>().anchorMin;
            _Pick(uv.x,uv.y);
        }
        public void _Pick(float x,float y){
            int px=Mathf.Clamp(Mathf.FloorToInt(x*1024f),0,1023);
            int py=Mathf.Clamp(Mathf.FloorToInt(y*1024f),0,1023);
            int value=1048576|(py<<10)|px;
            repeatPick=lastPick==value?repeatPick+1:1;lastPick=value;pickSerial++;
        }
        [System.NonSerialized] public Vector2 displaySize;
        public override void OnScreenUpdate(VRC.SDK3.Platform.ScreenUpdateData data){displaySize=data.resolution;}
        public override void OnInputMethodChanged(VRCInputMethod method){BoardDevice(OgeExit.InputCode(method));}
        public int _Kind(int inputCode,bool mobile,bool headset){
            return OgeExit.DeviceKind(inputCode,mobile,headset);
        }
        public void _PadJump(){if(PhoneGame()){padHeld=true;phoneLast=Time.unscaledTime;BoardJump();}}
        public void _PadLand(){padHeld=false;phoneLast=-1f;}
        public void _StickOff(){
            band=null;phoneLast=-1f;
            if(origin!=null)origin.gameObject.SetActive(false);
            if(idlePad!=null)idlePad.gameObject.SetActive(true);
        }
        private void Stick(int row){
            if(!PhoneGame()||band!=null)return;
            var area=touchSurface!=null?touchSurface.Find("Float"):transform.parent.Find("PhonePad/Float");
            band=area.Find("Band"+row).GetComponent<UnityEngine.UI.Slider>();
            pull=(RectTransform)band.transform.Find("Pull");
            if(pull!=null)pull.anchoredPosition=Vector2.zero;
            zeroX=BandX();phoneLast=Time.unscaledTime;
            idlePad=area.Find("Rest");
            if(idlePad!=null)idlePad.gameObject.SetActive(false);
            origin=area.Find("Origin").GetComponent<RectTransform>();
            knob=origin.Find("Knob").GetComponent<RectTransform>();
            var at=new Vector2(zeroX,(row+.5f)*.1f);
            origin.anchorMin=at;origin.anchorMax=at;origin.anchoredPosition=Vector2.zero;
            origin.gameObject.SetActive(true);
            pointX=zeroX*area.GetComponent<RectTransform>().anchorMax.x;
            pointY=at.y;pointRow=row;pointCount++;
            BoardPoint();
        }
        public void _Stick0(){Stick(0);}
        public void _Stick1(){Stick(1);}
        public void _Stick2(){Stick(2);}
        public void _Stick3(){Stick(3);}
        public void _Stick4(){Stick(4);}
        public void _Stick5(){Stick(5);}
        public void _Stick6(){Stick(6);}
        public void _Stick7(){Stick(7);}
        public void _Stick8(){Stick(8);}
        public void _Stick9(){Stick(9);}
        // 触った横の位置。元の帯の左端が 0・右端が 1(帯より外側は負)
        private float BandX(){return touchSurface!=null?band.value*(1f+bandGrow)-bandGrow:band.value;}
        protected float PadAxis(float fallback){
            if(band==null)return fallback;
            float value=Mathf.Clamp((BandX()-zeroX)*boardStick.x,-1f,1f);
            knob.anchoredPosition=new Vector2(value*boardStick.z,0);
            return Mathf.Abs(value)>boardStick.y?value:fallback;
        }

        // 台を引いた分 [右, 上](-1..1)。way: 0=左右だけ・1=8 方向(web.dirBits)・2=傾き(web.tilt)。
        // 上下は、帯に重ねた ScrollRect が指と一緒に動かす Pull の位置で読む(Udon は指の座標を読めない)。式は Web の ogeDragLean・_Stick8 と同じ
        protected Vector2 PadPull(int way,float fallbackX,float fallbackY){
            if(way==0||band==null||pull==null)return new Vector2(PadAxis(fallbackX),fallbackY);
            Vector2 lean=pull.anchoredPosition/boardPull;
            float far=lean.magnitude;
            if(far>1f)lean=lean/far;
            knob.anchoredPosition=lean*boardStick.z;
            if(way==2)return lean;
            int k=OgePlay._Stick8(lean.x,-lean.y);
            return new Vector2((k&2)!=0?1f:(k&1)!=0?-1f:0f,(k&4)!=0?1f:(k&8)!=0?-1f:0f);
        }

        // 全画面の板を✕で閉じた事は、VRChat が知らせない。動かす場面だけ、5 秒(押したままは 10 秒)入力が無ければ閉じたと見て中断にする。指して選ぶ場面は、触らずに考えるのがふつうなので見ない
        protected void BoardWatch(bool playing,bool signal){
            if(!playing){phoneLast=-1f;return;}
            if(phoneLast<0f||signal)phoneLast=Time.unscaledTime;
            if(OgePlay._Idle(Time.unscaledTime-phoneLast,band!=null||padHeld)){
                _StickOff();_PadLand();BoardLost();
            }
        }
    }
}
