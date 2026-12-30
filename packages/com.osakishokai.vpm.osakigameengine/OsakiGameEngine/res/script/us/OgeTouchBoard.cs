using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Rendering;
using UdonSharp;
namespace com.osakishokai.osakigameengine.us
{

    public abstract class OgeTouchBoard : OgeBoardWindow
    {
        protected abstract bool Phone();     // 自分が使っているスマホの台
        protected abstract bool PhoneGame(); // その台で、遊んでいる最中(指の台だけが聞く)
        protected abstract void BoardDevice(int inputCode);
        protected abstract void BoardPoint();
                // 指して選ぶゲーム(規則に _PointNo)のスマホ: 絵の上に透明な板 Point を重ねる。Udon は指の座標を読めないので、
        // 横はその段の Slider の値、縦は 36 段(960×540 の 15 刻み)のどれに触れているかで読む。段の数はマスの数と関係なくいつも同じ
        private UnityEngine.UI.Slider finger;
        private int fingerHigh,fingerLow;
        protected abstract bool PointBoard();
        protected abstract OgeGame PointTarget(int act); // その指を渡す相手。渡さない時は null
        // 指の点を、絵の目盛りにしてゲームへ渡す
        protected void PointFinger(int act){var to=PointTarget(act);if(to==null)return;var at=FingerAt();to._PointAt(at.x*OgeBus.GameWidth,at.y*OgeBus.GameHeight,act);}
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
        public void _PointOff(){if(finger==null)return;PointFinger(2);finger=null;PointFinger(0);} // 離した指は、もう何も指していない(画面の外の点)
        protected override void _PointCancel(){if(finger==null)return;PointFinger(3);finger=null;}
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
        // 画面の釦(並びは OgeEntry の raw: 16 ジャンプ・32 A・64 B・128 中断)。今触れている物と、前の Update の後に触れた物。場面は見ない(何に使うかは OS)
        protected int padHeld,padTap;
        protected bool Fingers(){return band!=null;} // 指の台を引いている
        private float phoneLast=-1f;
        private UnityEngine.UI.Slider band;
        private RectTransform origin,knob,pull;
        private float boardPull=264f; // いっぱいまで引く長さ(盤の目盛り)。全画面では PlaceBoard が窓から決める
        private Transform idlePad;
        [HideInInspector] public float boardOffset;
        [HideInInspector] public float boardPlayScale=1f;
        private float zeroX;
        [HideInInspector] public Vector3 boardStick=new Vector3(8,.25f,65);
        // 左の帯を画面の端まで伸ばした分(帯の幅を 1 とする)。スライダーの値を元の帯の座標へ戻すのに使う
        private float bandGrow;
        // 遊ぶ間は、絵を窓いっぱいに出し、キーは外の余白へ置く。
        // 題・結果・中断と PC は、絵を窓の真ん中に等倍で置く
        protected override void PlaceBoard(float unit,Vector2 box){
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
            float l=(float)OgeEntry._PadBand(box.x,basis,boardOffset),r=box.x-l-basis;
            float wide=(float)OgeEntry._PadWidth(w,h,full/box.y);
            float from=(float)OgeEntry._PadFrom((w-wide)*.5f,l);
            float shift=(float)OgeEntry._PadTo(w,(w+wide)*.5f,r)-from-box.x;
            picture.localScale=Vector3.one*(wide/full);
            picture.anchoredPosition=Vector2.zero;
            boardPull=(float)OgeEntry._PullFull(wide*unit)/unit;
            keys.anchoredPosition=new Vector2(from+box.x*.5f-w*.5f,-(float)OgeEntry._PadDrop(h,box.y,wide*box.y/full));
            for(int k=0;k<keys.childCount;k++){
                var key=keys.GetChild(k).GetComponent<RectTransform>();
                if(key.anchorMin.x<.5f)continue;
                key.anchoredPosition=new Vector2(shift,key.anchoredPosition.y);
                // 絵に深く重なる丸だけ透かす
                var ink=key.GetComponent<UnityEngine.UI.Image>();
                if(ink==null)continue;
                float dx=keys.anchoredPosition.x+(key.anchorMin.x-.5f)*box.x+shift,dy=keys.anchoredPosition.y+(key.anchorMin.y-.5f)*box.y+key.anchoredPosition.y;
                Color tone=ink.color;tone.a=(float)OgeEntry._PadClear(dx,dy,wide*.5f,wide*box.y/full*.5f,key.sizeDelta.x);ink.color=tone;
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
        private void Press(int key){if(!Phone())return;padHeld|=key;padTap|=key;phoneLast=Time.unscaledTime;}
        private void Lift(int key){padHeld&=~key;phoneLast=-1f;}
        public void _PadJump(){Press(16);}
        public void _PadLand(){Lift(16);}
        public void _PadA(){Press(32);}
        public void _PadAOff(){Lift(32);}
        public void _PadB(){Press(64);}
        public void _PadBOff(){Lift(64);}
        public void _PadStop(){Press(128);}
        public void _PadStopOff(){Lift(128);}
        // 全部離した事にする。釦を隠す時は必ず呼ぶ(隠した釦には、離した知らせが来ない)
        public override void _PadDrop(){padHeld=0;padTap=0;phoneLast=-1f;}
        public override void _StickOff(){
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

        // 台を引いた分 [右, 上](-1..1)。tall: 上下も使う(8 方向。web.dirBits)。
        // 上下は、帯に重ねた ScrollRect が指と一緒に動かす Pull の位置で読む(Udon は指の座標を読めない)。式は Web の ogeDragLean・_Stick8 と同じ
        protected Vector2 PadPull(bool tall,float fallbackX,float fallbackY){
            if(!tall||band==null||pull==null)return new Vector2(PadAxis(fallbackX),fallbackY);
            Vector2 lean=pull.anchoredPosition/boardPull;
            float far=lean.magnitude;
            if(far>1f)lean=lean/far;
            knob.anchoredPosition=lean*boardStick.z;
            int k=OgeEntry._Stick8(lean.x,-lean.y);
            return new Vector2((k&2)!=0?1f:(k&1)!=0?-1f:0f,(k&4)!=0?1f:(k&8)!=0?-1f:0f);
        }

        // 全画面の板を✕で閉じた事は、VRChat が知らせない。動かす場面だけ、5 秒(押したままは 10 秒)入力が無ければ閉じたと見て中断にする。指して選ぶ場面は、触らずに考えるのがふつうなので見ない
        protected void BoardWatch(bool playing,bool signal){
            if(!playing){phoneLast=-1f;return;}
            if(phoneLast<0f||signal)phoneLast=Time.unscaledTime;
            if(OgePlay._Idle(Time.unscaledTime-phoneLast,band!=null||padHeld!=0)){
                _StickOff();_PadDrop();padTap=128;
            }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.5.2
