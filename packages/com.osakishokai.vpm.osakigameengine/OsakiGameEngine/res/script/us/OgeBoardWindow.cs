using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Rendering;
using UdonSharp;
namespace com.osakishokai.osakigameengine.us
{
    // 出口(VRChat): 全画面の板・覆い・写すカメラを組んで、戻す。釦を読むのは、継いだ側の OgeTouchBoard(入口)。
    // U# では親の本文が子のプログラムに入るので、部品(コンポーネント)は増えない
    public abstract class OgeBoardWindow : OgeOut
    {
        protected abstract void BoardCover();
        // 平らに出す端末か
        public bool _Flat(int kind,bool mobile,bool seated,bool manual){
            return seated&&(kind==0&&!mobile||kind==2&&mobile&&!manual);
        }
        public abstract void _StickOff();
        public abstract void _PadDrop();
        protected abstract void _PointCancel();
        protected abstract void PlaceBoard(float unit,Vector2 box); // 絵とキーを、窓の中のどこに置くか
        [HideInInspector] public Vector3 boardMargins=new Vector3(.88f,.94f,.86f);
        [System.NonSerialized] public Transform touchSurface;
        protected Transform display,window;
        protected Camera lens;
        private RenderTexture film;
        protected bool sizing,boardKeys,usesLens,boardLive;
        protected float fitW,fitH;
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
            _FilmOff(film,lens);
            if(touchSurface!=null){_StickOff();_PadDrop();_PointCancel();touchSurface=null;}
            var plane=transform.parent.Find("PhonePad");
            if(plane!=null){
                var group=plane.GetComponent<CanvasGroup>();
                if(group!=null){group.alpha=1;group.blocksRaycasts=true;}
            }
        }
        // 画面を写す絵は、全画面の板も、撮影中の幕(AvrcLoading)も、ここだけが作る。大きさも端末ごとの違いも、ここだけが決める。
        // shown = 画面の上に出る高さ(画素)。負 = 端末の板(ThinOn)。0 なら、その人の画面に 16:9 で収まるいっぱい。VR は窓と目の画素数が違うので決まった大きさ。
        // 大きさが変わった時だけ作り直し、古い方の中身は捨てる。
        // 点けるのもここ: VRChat は、ワールドを開いた時に写し先の無いカメラを切るので、つなぐだけでは写らない
        public static RenderTexture _FilmOn(RenderTexture film,Camera cam,float shown){
            bool mobile=OgeExit.IsMobilePlatform(),small=shown<0f;
            if(shown<=0f){
                var eye=VRCCameraSettings.ScreenCamera;
                shown=mobile?900f:OgeExit.IsLocalVr()||eye==null?1440f:Mathf.Min(eye.PixelHeight,eye.PixelWidth/cam.aspect);
            }
            int rh=Mathf.Clamp(Mathf.RoundToInt(shown),(int)OgeBus.GameHeight,mobile?1080:2160); // ゲームの絵の大きさより粗くしない
            rh=small?ThinH:(rh/2)*2;
            int rw=Mathf.RoundToInt(rh*cam.aspect);
            if(film==null||film.width!=rw||film.height!=rh){
                if(film!=null)film.Release();
                film=new RenderTexture(rw,rh,24,RenderTextureFormat.ARGB32);
                film.useMipMap=small; // 端末の板は、遠くから見た時に細い線がちらつかないように
                film.filterMode=small?FilterMode.Trilinear:FilterMode.Point;film.wrapMode=TextureWrapMode.Clamp;
            }
            cam.targetTexture=film;
            cam.gameObject.SetActive(true);cam.enabled=!small; // 端末の板は、要るコマにだけ手で写す
            return film;
        }
        // 写しを終える。カメラを消し、絵の中身だけを捨てる(入れ物は次に使い回すので、何度開いても溜まらない)
        public static void _FilmOff(RenderTexture film,Camera cam){
            if(cam!=null){cam.enabled=false;cam.gameObject.SetActive(false);}
            if(film!=null)film.Release();
        }
        // 端末(スマホ・Quest・Pico)の画面。札の重ね塗りは重いので、両目の画素でじかに描かず、台ごとに 1 枚の小さい板(Screen の子 Thin)へ 2 コマに 1 回だけ描き、
        // 見せるのはその板だけにする。元の画面は写す間だけ点けるので、本人の目・写真・鏡には映らない。写す層も分けるので、手や釦は板に入らない。
        // PC では呼ばれず、板は消えたまま。板の無い、前に売った台では何も起きない
        public const int ThinH=360,ThinLayer=28; // 層は、撮影中の覆い(AvrcLoading の 29。どのカメラにも全面に出る)と分ける。同じだと、隣の台の板に覆いの絵が写る
        protected Renderer thin;
        private Camera thinEye;
        private RenderTexture thinFilm;
        protected int thinTurn,thinEvery=1; // 何コマめに写すか・何コマに 1 回か(OgeDeck._ChooseView が、台の並びの番号と OgeViewOs._ThinEvery で決める)
        protected void ThinOn(Renderer screen){
            var at=screen.transform.Find("Thin");
            if(at==null||thin!=null)return;
            thin=at.GetComponent<Renderer>();
            thinEye=at.Find("Eye").GetComponent<Camera>();
            thinEye.aspect=16f/9f;thinFilm=_FilmOn(null,thinEye,-1f);
            thin.material.SetTexture("_MainTex",thinFilm);
            thin.sortingOrder=screen.sortingOrder;thinEye.cullingMask=1<<ThinLayer;
            screen.gameObject.layer=ThinLayer;
            at.gameObject.SetActive(true);
            ThinShot(screen);
        }
        // 毎コマ。誰の目にも写真にも映っていない板は描かない
        protected void ThinTick(Renderer screen){
            if(thin==null||!thin.isVisible)return;
            if(OgeViewOs._ThinDue(Time.frameCount,thinTurn,thinEvery))ThinShot(screen);
        }
        // 台ごと消された時。入れ物も放す(中身だけだと、台を作るたびに残る)。隠しただけの台では呼ばれないので、戻せばそのまま映る
        protected void ThinOff(){if(thinFilm==null)return;thinFilm.Release();Destroy(thinFilm);thinFilm=null;}
        private void ThinShot(Renderer screen){
            var body=screen.transform.lossyScale; // 台は、置いた人が拡大縮小できる。横だけ伸ばした台は、伸びたまま全部写す(板の絵の大きさは変えない)
            thinEye.orthographicSize=body.y*.5f;thinEye.aspect=body.x/Mathf.Max(body.y,.0001f);
            screen.enabled=true;thinEye.Render();screen.enabled=false;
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
                lens.aspect=picture.rectTransform.sizeDelta.x/picture.rectTransform.sizeDelta.y;
                film=_FilmOn(film,lens,0f);picture.texture=film;
                lens.orthographicSize=picture.rectTransform.sizeDelta.y*.5f*root.Find("PhonePad").localScale.y*unit;
                lens.nearClipPlane=.003f*unit;lens.farClipPlane=.211f*unit;
                // 写すのは画面と UI だけ。持てる物の層(13)を入れると、横の観戦タブレット(画面と同じ 8 回描き)が絵の外で描かれる
                lens.cullingMask=1|(1<<5);
            }else{
                _FilmOff(film,lens);picture.texture=source;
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
            }else if(touchSurface!=null){_StickOff();_PadDrop();_PointCancel();touchSurface=null;}
            FitWindow();
            if(!sizing){sizing=true;SendCustomEventDelayedFrames(nameof(_ResizeWindow),2);}
            return window;
        }
        public void _ResizeWindow(){
            // 台ごと消された時も、部屋が見えないまま残さない
            if(display==null||!display.gameObject.activeInHierarchy){sizing=false;Cover(false);return;}
            FitWindow();SendCustomEventDelayedFrames(nameof(_ResizeWindow),4);
        }
        // 絵とキーの置き場所を、窓の大きさに合わせる
        private void FitWindow(){
            var r=display.GetComponent<RectTransform>().rect;
            if(r.width<=0||r.height<=0||r.width==fitW&&r.height==fitH)return;
            fitW=r.width;fitH=r.height;
            var box=window.Find(boardKeys?"Keys":"Game").GetComponent<RectTransform>().sizeDelta;
            float ratio=boardKeys?(float)OgeEntry._PadScale(fitW,fitH,box.x,box.y,boardMargins.x,boardMargins.y,boardMargins.z):
                Mathf.Min(fitW/box.x,fitH/box.y);
            window.localScale=new Vector3(ratio,ratio,1f);
            PlaceBoard(ratio,box);
            if(usesLens&&lens!=null&&lens.enabled){
                var gameRect=window.Find("Game").GetComponent<RectTransform>();
                float gs=gameRect.localScale.y;
                film=_FilmOn(film,lens,gameRect.sizeDelta.y*ratio*gs);
                gameRect.GetComponent<UnityEngine.UI.RawImage>().texture=film;
            }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
