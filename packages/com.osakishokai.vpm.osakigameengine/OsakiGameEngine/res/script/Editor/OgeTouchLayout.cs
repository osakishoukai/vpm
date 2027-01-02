using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.EventSystems;
using VRC.Udon;
using UdonSharpEditor;
using com.osakishokai.osakigameengine.us;
using VRC.SDK3.Components;
namespace com.osakishokai.osakigameengine.editor
{

    public static class OgeTouchLayout
    {
        [Serializable] public class Key
        {
            public string key,action,up,label,dom,phase,art,pressed,title,hint;
            public float x,y,worldX,worldY;
            public int worldD;
            public int w,h,size;
            public bool gold,down,plate;
        }
        [Serializable] public class Spec {
            public int width,height,columns,pictureWidth,ringSize,knobSize;
            public bool point; // 規則に _PointNo がある(指して選ぶ)
            public string ring,knob,rest;
            public float restX,restY,gameOffset,playScale,worldRestX,worldRestY,worldRestSize;
            public int restSize;
            public float surface,marginX,marginY,portraitY,travel,gain,dead;
            public Key[] keys;
            public Key[] guide;
        }
        // 絵は宣言の隣。無ければ土台の標準の絵
        static string Beside(TextAsset source,string art){
            string path=AssetDatabase.GetAssetPath(source),mine=path.Substring(0,path.LastIndexOf('/')+1)+art;
            return System.IO.File.Exists(mine)?mine:OgeHome.At("res/Screen/"+art);
        }
        static Sprite Icon(TextAsset source,string art){
            if(string.IsNullOrWhiteSpace(art))return null;
            if(art.Contains("..")||art.Contains("/")||art.Contains("\\")||!art.EndsWith(".png"))throw new Exception("layout image "+art);
            string file=Beside(source,art);
            var icon=AssetDatabase.LoadAssetAtPath<Sprite>(file);
            if(!icon)throw new Exception("Import as Sprite (Single): "+file);
            return icon;
        }

        public static void Prepare(TextAsset source){
            var data=JsonUtility.FromJson<Spec>(source.text);
            void SpriteFile(string art){
                if(string.IsNullOrEmpty(art))return;
                if(art.Contains("..")||art.Contains("/")||art.Contains("\\")||!art.EndsWith(".png"))throw new Exception("layout image "+art);
                string file=Beside(source,art);
                var importer=AssetImporter.GetAtPath(file) as TextureImporter;
                if(!importer)throw new Exception(file);
                if(importer.textureType==TextureImporterType.Sprite&&importer.spriteImportMode==SpriteImportMode.Single&&
                   !importer.mipmapEnabled&&importer.textureCompression==TextureImporterCompression.Uncompressed&&importer.sRGBTexture&&importer.filterMode==FilterMode.Bilinear)return;
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;importer.sRGBTexture=true;importer.filterMode=FilterMode.Bilinear;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            SpriteFile(data.ring);SpriteFile(data.knob);SpriteFile(data.rest);foreach(var k in data.keys){SpriteFile(k.art);SpriteFile(k.pressed);}
        }
        static RectTransform Node(Transform parent,string name,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);return t;
        }
        static Image Face(RectTransform t,Color32 color,bool hit){
            var i=t.GetComponent<Image>();if(!i)i=t.gameObject.AddComponent<Image>();
            i.color=color;i.raycastTarget=hit;return i;
        }
        static Text Caption(RectTransform parent,Font font,string name,string word,int size,Color32 color){
            var t=parent.Find(name) as RectTransform;
            if(!t)t=Node(parent,name,0,0,0,0);
            t.sizeDelta=parent.sizeDelta-new Vector2(8,4);
            var text=t.GetComponent<Text>();if(!text)text=t.gameObject.AddComponent<Text>();
            text.font=font;text.fontSize=size;text.text=word;text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false;text.supportRichText=false;text.color=color;return text;
        }
        // 指して選ぶ板の 36 段。段は上から 0〜35。横は Slider の値、縦はどの段に触れたか
        static void Rows(RectTransform sheet,UdonBehaviour deck,bool laser){
            for(int i=0;i<36;i++){
                var row=Node(sheet,"Row"+i,0,0,0,0);
                row.anchorMin=new Vector2(0,(35-i)/36f);row.anchorMax=new Vector2(1,(36-i)/36f);
                var s=row.gameObject.AddComponent<Slider>();
                s.targetGraphic=Face(row,new Color32(0,0,0,0),true);s.navigation=new Navigation{mode=Navigation.Mode.None};
                s.transition=Selectable.Transition.None;
                s.handleRect=Node(row,"X",0,0,0,0);s.direction=Slider.Direction.LeftToRight;
                var ev=row.gameObject.AddComponent<EventTrigger>();
                void On(EventTriggerType id,params string[] calls){Calls(ev,deck,id,calls);}
                string high="_PointHigh"+i/6,low="_PointLow"+i%6;
                if(laser){On(EventTriggerType.PointerEnter,high,low,"_PointStrip");On(EventTriggerType.PointerDown,high,low,"_PointOn");}
                else{On(EventTriggerType.PointerEnter,high,low);On(EventTriggerType.PointerDown,high,low,"_PointOn");}
                On(EventTriggerType.PointerUp,"_PointOff");
            }
        }
        // VR の指して選ぶ板。画面の絵に重ねる世界の Canvas で、VRChat 本体のレーザーが当たり、引き金で押す
        public static void BuildVrPoint(Transform t,UdonBehaviour deck){
            var old=t.Find("VrPoint");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var sheet=Node(t,"VrPoint",0,0,OgeBus.GameWidth,OgeBus.GameHeight);
            sheet.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            sheet.gameObject.AddComponent<GraphicRaycaster>();
            sheet.gameObject.AddComponent<VRCUiShape>().AllowFocusView=false;
            // 札の当たり(ScreenZ-.0005)より奥。札が出ていれば札が勝つ
            sheet.localPosition=new Vector3(0,OgeBus.ScreenCenterY,OgeBus.ScreenZ-.0002f);
            sheet.localScale=Vector3.one*OgeBus.GameUnitM;
            Rows(sheet,deck,true);
            // 引く前の横の位置を読む 36 列のマス。指している段の上へ移る(OgeTouchBoard の _PointStrip)。段より手前
            var strip=Node(sheet,"Strip",0,0,0,0);
            for(int i=0;i<36;i++){
                var cell=Node(strip,"Cell"+i,0,0,0,0);
                cell.anchorMin=new Vector2(i/36f,0);cell.anchorMax=new Vector2((i+1)/36f,1);
                var s=cell.gameObject.AddComponent<Slider>();
                s.targetGraphic=Face(cell,new Color32(0,0,0,0),true);s.navigation=new Navigation{mode=Navigation.Mode.None};
                s.transition=Selectable.Transition.None;
                s.handleRect=Node(cell,"X",0,0,0,0);s.direction=Slider.Direction.LeftToRight;
                var ev=cell.gameObject.AddComponent<EventTrigger>();
                string high="_PointColHigh"+i/6,low="_PointColLow"+i%6;
                Calls(ev,deck,EventTriggerType.PointerEnter,high,low);Calls(ev,deck,EventTriggerType.PointerDown,high,low,"_PointCell");Calls(ev,deck,EventTriggerType.PointerUp,"_PointOff");
            }
            strip.gameObject.SetActive(false);
            var edge=sheet.gameObject.AddComponent<EventTrigger>(); // 板へ入った時・板の外へ出た時だけ届く
            Calls(edge,deck,EventTriggerType.PointerEnter,"_PointBack");Calls(edge,deck,EventTriggerType.PointerExit,"_PointAway");
            sheet.gameObject.SetActive(false);
        }
        static void Calls(EventTrigger ev,UdonBehaviour deck,EventTriggerType id,params string[] calls){
            var e=new EventTrigger.Entry{eventID=id};
            foreach(string call in calls)UnityEventTools.AddStringPersistentListener(e.callback,deck.SendCustomEvent,call);
            ev.triggers.Add(e);
        }
        public static RectTransform Build(Transform t,UdonBehaviour deck,TextAsset source,Font font)
        {
            var data=JsonUtility.FromJson<Spec>(source.text);
            if(data.width<=0||data.height<=0||data.surface<=0||data.surface>1||data.keys==null)throw new Exception("touch layout");
            if(data.columns!=10||data.pictureWidth<=0||data.gain<=0||data.dead<0||data.dead>=1||data.marginX<=0||data.marginY<=0||data.portraitY<=0)throw new Exception("touch ranges");
            var board=deck.GetComponent<OgeTouchBoard>();
            if(!board||UdonSharpEditorUtility.GetBackingUdonBehaviour(board)!=deck)throw new Exception("OgeTouchBoard on "+deck.name);
            board.boardMargins=new Vector3(data.marginX,data.marginY,data.portraitY);
            board.boardStick=new Vector3(data.gain,data.dead,data.travel);board.boardOffset=data.gameOffset;
            board.boardPlayScale=data.playScale>0?data.playScale:1f;
            UdonSharpEditorUtility.CopyProxyToUdon(board);EditorUtility.SetDirty(deck);EditorUtility.SetDirty(board);
            var pad=t.Find("PhonePad") as RectTransform;
            if(!pad)pad=Node(t,"PhonePad",0,0,data.width,data.height);
            var canvas=pad.GetComponent<Canvas>();if(!canvas)canvas=pad.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;canvas.sortingOrder=32;
            if(!pad.GetComponent<GraphicRaycaster>())pad.gameObject.AddComponent<GraphicRaycaster>();
            var shape=pad.GetComponent<VRCUiShape>();if(!shape)shape=pad.gameObject.AddComponent<VRCUiShape>();shape.AllowFocusView=true;
            pad.sizeDelta=new Vector2(data.width,data.height);
            Face(pad,new Color32(0,0,0,0),true);
            void Gesture(GameObject obj,string down,string up){
                var ev=obj.GetComponent<EventTrigger>();if(!ev)ev=obj.AddComponent<EventTrigger>();
                ev.triggers.Clear();
                void Bind(EventTriggerType id,string action){
                    var e=new EventTrigger.Entry {eventID=id};
                    UnityEventTools.AddStringPersistentListener(e.callback,deck.SendCustomEvent,action);ev.triggers.Add(e);
                }
                Bind(EventTriggerType.PointerDown,down);
                if(!string.IsNullOrEmpty(up))Bind(EventTriggerType.PointerUp,up);
            }
            var gold=new Color32(255,222,130,255);var night=new Color32(27,22,61,255);
            foreach(var key in data.keys){
                var rect=pad.Find(key.key) as RectTransform;
                if(!rect)rect=Node(pad,key.key,0,0,key.w,key.h);
                rect.sizeDelta=new Vector2(key.w,key.h);
                rect.anchorMin=rect.anchorMax=new Vector2(key.x,key.y);rect.anchoredPosition=Vector2.zero;
                bool play=key.phase=="play";
                var bg=Face(rect,play?new Color32(29,22,72,126):key.gold?gold:new Color32(34,29,74,247),true);
                var txt=Caption(rect,font,"文字",key.label,key.size,key.gold?night:play?gold:new Color32(255,255,255,255));
                bg.sprite=Icon(source,key.art);txt.gameObject.SetActive(!bg.sprite||key.plate);
                if(bg.sprite)bg.color=Color.white;
                var b=rect.GetComponent<Button>();if(!b)b=rect.gameObject.AddComponent<Button>();
                b.enabled=true;b.targetGraphic=bg;b.navigation=new Navigation{mode=Navigation.Mode.None};
                b.onClick=new Button.ButtonClickedEvent();
                var down=Icon(source,key.pressed);
                b.transition=down?Selectable.Transition.SpriteSwap:Selectable.Transition.ColorTint;
                b.spriteState=new SpriteState{pressedSprite=down};
                if(key.down||!string.IsNullOrEmpty(key.up))Gesture(rect.gameObject,key.action,key.up);
                else{
                    var ev=rect.GetComponent<EventTrigger>();if(ev)ev.triggers.Clear();
                    UnityEventTools.AddStringPersistentListener(b.onClick,deck.SendCustomEvent,key.action);
                }
                rect.gameObject.SetActive(false);
            }
            var area=pad.Find("Float") as RectTransform;
            if(!area)area=Node(pad,"Float",0,0,0,0);
            area.anchorMin=Vector2.zero;area.anchorMax=new Vector2(data.surface,1);area.anchoredPosition=Vector2.zero;
            for(int i=0;i<10;i++){
                var zone=area.Find("Band"+i) as RectTransform;
                if(!zone)zone=Node(area,"Band"+i,0,0,0,0);
                zone.anchorMin=new Vector2(0,i*.1f);zone.anchorMax=new Vector2(1,(i+1)*.1f);
                var plate=Face(zone,new Color32(0,0,0,0),true);
                var s=zone.GetComponent<Slider>();if(!s)s=zone.gameObject.AddComponent<Slider>();
                s.targetGraphic=plate;s.navigation=new Navigation{mode=Navigation.Mode.None};
                s.transition=Selectable.Transition.None;
                if(!s.handleRect)s.handleRect=Node(zone,"X",0,0,0,0);
                s.direction=Slider.Direction.LeftToRight;s.value=.5f;
                // 上下も読むための相棒: 指と一緒に Pull が動く(OgeTouchBoard の PadPull)。Slider と同じ物に付けるので、両方に指の動きが届く
                var pull=zone.Find("Pull") as RectTransform;
                if(!pull)pull=Node(zone,"Pull",0,0,0,0);
                var drag=zone.GetComponent<ScrollRect>();if(!drag)drag=zone.gameObject.AddComponent<ScrollRect>();
                drag.content=pull;drag.horizontal=drag.vertical=true;drag.movementType=ScrollRect.MovementType.Unrestricted;
                drag.inertia=false;drag.scrollSensitivity=0;
                Gesture(zone.gameObject,"_Stick"+i,"_StickOff");
            }
            var rest=area.Find("Rest") as RectTransform;
            if(!rest)rest=Node(area,"Rest",0,0,data.restSize,data.restSize);
            rest.sizeDelta=Vector2.one*data.restSize;
            rest.anchorMin=rest.anchorMax=new Vector2(data.restX/data.surface,data.restY);
            rest.anchoredPosition=Vector2.zero;
            Face(rest,Color.white,false).sprite=Icon(source,data.rest);
            rest.gameObject.SetActive(!string.IsNullOrEmpty(data.rest));
            var mark=area.Find("Origin") as RectTransform;
            if(!mark)mark=Node(area,"Origin",0,0,data.ringSize,data.ringSize);
            mark.sizeDelta=Vector2.one*data.ringSize;
            var ring=Face(mark,Color.white,false);ring.sprite=Icon(source,data.ring);
            // 原点の印は輪と Knob だけ。前の作りで足された飾りの子(矢印など)は隠す
            foreach(Transform c in mark)if(c.name!="Knob")c.gameObject.SetActive(false);
            var knob=mark.Find("Knob") as RectTransform;
            if(!knob)knob=Node(mark,"Knob",0,0,data.knobSize,data.knobSize);
            knob.sizeDelta=Vector2.one*data.knobSize;
            Face(knob,Color.white,false).sprite=Icon(source,data.knob);
            area.SetAsFirstSibling();mark.gameObject.SetActive(false);area.gameObject.SetActive(false);
            if(data.point){
                // 指して選ぶ板。読み方は OgeTouchBoard の _PointOn。段は上から 0〜35。釦より下(先に描く)に置き、釦が勝つ
                var sheet=Node(pad,"Point",0,0,data.pictureWidth,data.height);
                Rows(sheet,deck,false);
                sheet.SetAsFirstSibling();sheet.gameObject.SetActive(false);
            }
            if(!pad.GetComponent<CanvasGroup>())pad.gameObject.AddComponent<CanvasGroup>();
            pad.gameObject.SetActive(false);return pad;
        }

        public static RectTransform BuildView(Transform t,RectTransform pad,TextAsset source,params string[] worldOnly){
            var data=JsonUtility.FromJson<Spec>(source.text);
            RectTransform Surface(Transform root,string name,float w,float h){
                var tr=root.Find(name) as RectTransform;
                if(!tr)tr=Node(root,name,0,0,w,h);
                tr.sizeDelta=new Vector2(w,h);return tr;
            }
            var lens=t.Find("OgeLens");if(!lens){lens=new GameObject("OgeLens").transform;lens.SetParent(t,false);}
            lens.gameObject.SetActive(false);
            lens.localPosition=new Vector3(pad.localPosition.x,pad.localPosition.y,-.20f);
            var c=lens.GetComponent<Camera>();if(!c)c=lens.gameObject.AddComponent<Camera>();
            c.enabled=false;c.orthographic=true;c.orthographicSize=.5f*pad.localScale.y*data.height;
            c.nearClipPlane=.003f;c.farClipPlane=.211f;c.depth=-25;
            c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color32(12,9,35,255);
            c.allowHDR=false;c.allowMSAA=false;c.allowDynamicResolution=false;c.useOcclusionCulling=false;
            c.cullingMask=1|(1<<5);
            var canvas=Surface(t,"OgeDisplay",data.width,data.height);
            canvas.gameObject.SetActive(false);
            var overlay=canvas.GetComponent<Canvas>();if(!overlay)overlay=canvas.gameObject.AddComponent<Canvas>();
            overlay.renderMode=RenderMode.ScreenSpaceOverlay;overlay.sortingOrder=71;
            if(!canvas.GetComponent<GraphicRaycaster>())canvas.gameObject.AddComponent<GraphicRaycaster>();
            Face(canvas,new Color32(9,8,27,255),true);
            var window=Surface(canvas,"Window",data.width,data.height);
            var screen=Surface(window,"Game",data.pictureWidth,data.height);
            var picture=screen.GetComponent<RawImage>();if(!picture)picture=screen.gameObject.AddComponent<RawImage>();
            picture.raycastTarget=false;
            var keys=Surface(window,"Keys",data.width,data.height);
            for(int i=keys.childCount-1;i>=0;i--)UnityEngine.Object.DestroyImmediate(keys.GetChild(i).gameObject);
            foreach(RectTransform key in pad){
                if(Array.IndexOf(worldOnly,key.name)>=0)continue;
                var control=UnityEngine.Object.Instantiate(key,keys,false);control.name=key.name;

                foreach(var k in data.keys)if(k.key==key.name&&k.phase=="play"&&k.worldD>0){
                    key.anchorMin=key.anchorMax=new Vector2(k.worldX,k.worldY>0?k.worldY:k.y);
                    key.sizeDelta=Vector2.one*k.worldD;
                }
                if(key.name=="Float"&&data.worldRestSize>0){
                    var rest=(RectTransform)key.Find("Rest");
                    rest.anchorMin=rest.anchorMax=new Vector2(data.worldRestX/data.surface,data.worldRestY);
                    rest.sizeDelta=Vector2.one*data.worldRestSize;
                }
                var a=control.anchoredPosition3D;a.z=0;control.anchoredPosition3D=a;
            }
            foreach(var tr in canvas.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=5;
            return window;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.12
