using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using VRC.SDKBase;
using com.osakishokai.osakigameengine.us;
using Object=UnityEngine.Object;

namespace com.osakishokai.osakigameengine.editor
{

    // ゲームの置き方は全部、台の根から見た画面の四角を基準に出来ている。だから台の根ごと枠の画面へ動かし、大きさを合わせる。
    // 根と一緒に傾けたり宙に浮かせたりしてはいけない物(遊ぶ席・撮影の席・降りる所・体の座る所)だけを、ここで置き直す。
    // 元の置き方は台の prefab が持っているので、戻す時は上書きを消すだけ。
    // 場面では「入れ物 > 枠・ゲーム・OGE_Home」の形になる。枠とゲームは兄弟なので、枠を消してもゲームは残り、元の筐体へ戻る(OgeFrameWatch)。
    public static class OgeFrame
    {
        // 枠の作者との約束。売った後に名前と意味を変えない(足すのはよい)
        public const string Screen="OGE_Screen",Seat="OGE_Seat",Stick="OGE_Stick",Buttons="OGE_Buttons",Title="OGE_Title",Top="OGE_Top";
        static readonly string[] Known={Screen,Seat,Stick,Buttons,Title,Top};
        // 道具が場面に置く物。Home = 元の置き場所の控え。Kept = 枠は買った人が先に置いていた物(戻す時に消さない)
        internal const string Made="OGE_Made",Home="OGE_Home",Kept="OGE_Kept";
        // 付けた時に作る物(座りの動き・黒い縁)の置き場。作品が初めから枠を付けて出す時は、その作品の中へ替える(Into)
        static string Folder=OgeHome.FrameMade;
        public static T Into<T>(string folder,Func<T> work){string was=Folder;Folder=folder;try{return work();}finally{Folder=was;}}
        const float TiltMax=60f,Up=2f*Mathf.Deg2Rad;

        // ---- 見つける ----
        public static Transform GameOf(GameObject go)
        {
            if(!go)return null;
            for(var t=go.transform;t;t=t.parent){
                if(IsHold(t))return Games(t).FirstOrDefault();
                foreach(Transform c in t){var d=c.GetComponent<OgeDeck>();if(d&&d.game)return t;}
            }
            var all=go.GetComponentsInChildren<OgeDeck>(true).Where(d=>d.game).ToArray();
            return all.Length==1?all[0].transform.parent:null;
        }
        static OgeDeck Deck(Transform game)=>game.GetComponentsInChildren<OgeDeck>(true).First(d=>d.transform.parent==game);
        static Transform[] Games(Transform frame)=>frame.GetComponentsInChildren<OgeDeck>(true).Select(d=>d.transform.parent).ToArray();
        // 枠の物だけ(中に入ったゲームの物・道具が付けた物は除く)
        static IEnumerable<Transform> Own(Transform frame)
        {
            var games=Games(frame);
            return frame.GetComponentsInChildren<Transform>(true).Where(t=>!games.Any(g=>t.IsChildOf(g)));
        }
        static Transform Mark(Transform frame,string name)
        {
            var hit=Own(frame).Where(t=>t.name==name).ToArray();
            if(hit.Length>1)throw new Exception("枠の中に "+name+" が "+hit.Length+" つあります。1 つにしてください: "+frame.name);
            return hit.FirstOrDefault();
        }
        public static bool IsFrame(GameObject go)=>go&&Own(go.transform).Any(t=>t.name==Screen);
        // 枠とゲームの入れ物
        public static bool IsHold(Transform t)=>t&&t.Find(Home);
        public static Transform HoldOf(Transform game)=>game&&IsHold(game.parent)?game.parent:null;
        public static Transform GameIn(Transform hold)=>Games(hold).FirstOrDefault();
        public static Transform FrameIn(Transform hold)=>hold.Cast<Transform>().FirstOrDefault(c=>c.name!=Home&&Games(c).Length==0&&IsFrame(c.gameObject));
        // 今付いている枠。付いていなければ null
        public static Transform FrameOf(Transform game)=>HoldOf(game)?FrameIn(HoldOf(game)):null;
        // 場面の物から、それが入っている枠
        public static GameObject FrameAt(GameObject go)
        {
            if(!go||GameOf(go))return null;
            var top=PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if(!top)top=go.transform.root.gameObject;
            return IsFrame(top)?top:null;
        }

        // ---- 付ける・戻す ----
        // frame は Project の prefab でも、場面に置いてある枠でもよい。返す文は、付いたけれど気を付ける事(無ければ空)
        public static string Attach(GameObject gameObject,GameObject frameObject)
        {
            var game=GameOf(gameObject);
            if(!game)throw new Exception("ゲームの台を 1 台選んでください");
            if(!IsFrame(frameObject))throw new Exception("この枠には、画面の目印 "+Screen+" がありません");
            CanEdit(game);
            if(Games(frameObject.transform).Any(g=>g!=game))throw new Exception("この枠には、もう別のゲームが付いています。先に戻してください");
            return Step("枠を付ける",()=>{
                Undo.RegisterFullObjectHierarchyUndo(game.gameObject,"枠を付ける");
                Transform frame;
                if(FrameOf(game)==frameObject.transform)frame=frameObject.transform; // 枠を直した後の合わせ直し
                else{
                    if(HoldOf(game))Leave(game);
                    bool kept=!EditorUtility.IsPersistent(frameObject);
                    if(kept){
                        frame=frameObject.transform;
                        if(frame.parent&&PrefabUtility.IsPartOfPrefabInstance(frame)&&PrefabUtility.GetOutermostPrefabInstanceRoot(frameObject)!=frameObject)throw new Exception("ほかの prefab の中にある枠には付けられません。枠だけを場面に置いてください");
                        Undo.RegisterFullObjectHierarchyUndo(frame.gameObject,"枠を付ける");
                    }else{
                        frame=((GameObject)PrefabUtility.InstantiatePrefab(frameObject,game.gameObject.scene)).transform;
                        Undo.RegisterCreatedObjectUndo(frame.gameObject,"枠を付ける");
                        Stand(frame,game);
                    }
                    var hold=new GameObject(game.name+" + "+frame.name).transform;
                    SceneManager.MoveGameObjectToScene(hold.gameObject,game.gameObject.scene);
                    Undo.RegisterCreatedObjectUndo(hold.gameObject,"枠を付ける");
                    var parent=kept?frame.parent:game.parent;
                    if(parent)hold.SetParent(parent,false);
                    new Pose{at=frame.position,turn=Quaternion.LookRotation(Flat(frame.forward),Vector3.up),size=Vector3.one}.Put(hold);
                    var memo=Child(hold,Home);Pose.Of(game).Put(memo);
                    if(kept)Child(memo,Kept);
                    Undo.SetTransformParent(frame,hold,"枠を付ける");
                    Undo.SetTransformParent(game,hold,"枠を付ける");
                }
                return Fit(game,frame);
            });
        }
        public static void Detach(GameObject gameObject)
        {
            var game=GameOf(gameObject);
            if(!game||!HoldOf(game))throw new Exception("この台には、枠が付いていません");
            CanEdit(game);
            Step("元の筐体に戻す",()=>{Undo.RegisterFullObjectHierarchyUndo(game.gameObject,"元の筐体に戻す");Leave(game);return "";});
        }

        static void CanEdit(Transform game)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("再生を止めてから付け替えてください");
            if(EditorUtility.IsPersistent(game)||PrefabStageUtility.GetPrefabStage(game.gameObject)!=null)throw new Exception("場面(シーン)に置いた台を選んでください");
            Loosen(HoldOf(game));
            if(HoldOf(game)&&PrefabUtility.GetOutermostPrefabInstanceRoot(HoldOf(game).gameObject))throw new Exception("ほかの prefab の中にある台は付け替えられません。台だけを場面に置いてください");
            if(PrefabUtility.GetNearestPrefabInstanceRoot(game.gameObject)!=game.gameObject)throw new Exception("prefab をほどいた台は付け替えられません。台を Project から置き直してください");
            if(!HoldOf(game)&&game.parent&&PrefabUtility.GetOutermostPrefabInstanceRoot(game.gameObject)!=game.gameObject)throw new Exception("ほかの prefab の中にある台は付け替えられません。台だけを場面に置いてください");
        }
        // 初めから枠が付いている台(入れ物ごと 1 つの prefab)を場面に置いた時。入れ物だけをほどく。中のゲームと枠は、それぞれの prefab のまま残る。
        // ほどかないと、中の枠を消す・替える事を Unity が断る
        internal static void Loosen(Transform hold)
        {
            if(!hold||EditorUtility.IsPersistent(hold)||PrefabUtility.GetOutermostPrefabInstanceRoot(hold.gameObject)!=hold.gameObject)return;
            if(hold.gameObject.hideFlags!=HideFlags.None||PrefabStageUtility.GetPrefabStage(hold.gameObject)!=null)return; // 引いている途中の見本・prefab の編集
            int group=Undo.GetCurrentGroup();
            PrefabUtility.UnpackPrefabInstance(hold.gameObject,PrefabUnpackMode.OutermostRoot,InteractionMode.UserAction);
            Undo.CollapseUndoOperations(group);
        }
        // 途中で止まったら、始める前に戻す
        static string Step(string name,Func<string> work)=>OgeFrameWatch.Quiet(()=>Steps(name,work));
        static string Steps(string name,Func<string> work)
        {
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName(name);
            try{var said=work();Undo.CollapseUndoOperations(group);EditorSceneManager.MarkAllScenesDirty();return said;}
            catch{Undo.RevertAllDownToGroup(group);throw;}
        }

        public struct Pose
        {
            public Vector3 at,size;public Quaternion turn;
            public static Pose Of(Transform t)=>new Pose{at=t.position,turn=t.rotation,size=t.lossyScale};
            public void Put(Transform t)
            {
                t.SetPositionAndRotation(at,turn);
                var p=t.parent?t.parent.lossyScale:Vector3.one;
                t.localScale=new Vector3(size.x/p.x,size.y/p.y,size.z/p.z);
            }
        }
        // 観戦タブレットのように手で動かす物は、台が動いても買った人が置いた所に残す
        static List<(Transform t,Pose p)> Carried(Transform game)=>game.Cast<Transform>()
            .Where(c=>c.GetComponentInChildren<VRC_Pickup>(true)).Select(c=>(c,Pose.Of(c))).ToList();
        static void Carry(List<(Transform t,Pose p)> list){foreach(var (t,p) in list){p.Put(t);Keep(t);}}
        static void Keep(Object o)
        {
            if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
            EditorUtility.SetDirty(o);
        }
        // 仕事の終わりにもう一度控える。始めの控えだけでは、間に親を替えたり子を作ったりした時、Ctrl+Y で席などが prefab の置き方へ戻る。
        // 組を分けないと 2 度目の控えは捨てられる(組は呼び手が 1 つにまとめる)
        static void Seal(Transform t,string name){Undo.FlushUndoRecordObjects();Undo.IncrementCurrentGroup();Undo.RegisterFullObjectHierarchyUndo(t.gameObject,name);}
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);
            Undo.RegisterCreatedObjectUndo(t.gameObject,name);
            return t;
        }

        // 元の筐体に戻す。枠がもう消されていてもよい
        internal static void Leave(Transform game)
        {
            var hold=HoldOf(game);var memo=hold.Find(Home);var frame=FrameIn(hold);
            bool kept=memo.Find(Kept);var home=Pose.Of(memo);
            Reset(game);
            var carried=Carried(game);
            Undo.SetTransformParent(game,hold.parent,"元の筐体に戻す");
            home.Put(game);Keep(game);Carry(carried);
            if(frame&&kept)Free(frame);
            Undo.DestroyObjectImmediate(hold.gameObject);
            Seal(game,"元の筐体に戻す");
        }
        // 枠だけを入れ物から出す
        static void Free(Transform frame){Clear(frame);Undo.SetTransformParent(frame,frame.parent.parent,"枠を外す");}
        // 枠かゲームのどちらかが消された入れ物を片付ける
        internal static void Mend(Transform hold)
        {
            var game=GameIn(hold);
            if(game){Undo.RegisterFullObjectHierarchyUndo(game.gameObject,"元の筐体に戻す");Leave(game);return;}
            var frame=FrameIn(hold);
            if(frame){Undo.RegisterFullObjectHierarchyUndo(frame.gameObject,"枠を外す");Free(frame);}
            Undo.DestroyObjectImmediate(hold.gameObject);
        }
        // 枠が動いた分だけ、戻る場所も横へ動かす(壁の枠を上げても、戻った筐体は床に立つ)
        internal static void MoveHome(Transform hold,Matrix4x4 was,Transform frame)
        {
            var memo=hold.Find(Home);Undo.RecordObject(memo,"枠を動かす");
            var old=memo.position;var to=frame.localToWorldMatrix*was.inverse;
            var at=to.MultiplyPoint3x4(old);at.y=old.y;
            if((at-old).magnitude>.01f)at.y=Floor(new Vector3(at.x,Mark(frame,Screen).position.y,at.z),hold,old.y);
            memo.SetPositionAndRotation(at,Quaternion.LookRotation(Flat(to.MultiplyVector(memo.forward)),Vector3.up));
        }
        // 枠の中で隠していないか。枠より上(台・台を入れた親)の表示は見ない。部屋ごと隠してある台を「枠に何も無い = 画面だけの枠」と読むと、体が画面の右上に座ってしまう。
        // 枠とゲームの両方を消してある時も、台ごと隠したのと同じ
        static bool Shown(Transform t,Transform frame)
        {
            for(;t&&t!=frame;t=t.parent)if(!t.gameObject.activeSelf)return false;
            if(frame.gameObject.activeSelf)return true;
            var game=frame.parent?GameIn(frame.parent):null;
            return game&&!game.gameObject.activeSelf;
        }
        // 枠の見えている物の控え。飾りを隠す・消す・戻すと変わる(道具が付けた物は数えない)
        internal static string Worn(Transform frame)=>string.Join(" ",Own(frame).Where(t=>t.name!=Made&&Shown(t,frame)&&(t.name==Top||t.GetComponent<MeshRenderer>())&&!t.GetComponentsInParent<Transform>(true).Any(p=>p.name==Made)).Select(t=>t.GetInstanceID()));
        // 合わせ直した値を Udon へ書けるか。U# を組み終わる前に始めると途中で止まり、体の座る所が枠の無い台の所へ戻ったまま残る
        internal static bool CanSync(Transform hold)
        {
            var game=GameIn(hold);if(!game)return true;
            var deck=Deck(game);var code=UdonSharpEditorUtility.GetUdonSharpProgramAsset(deck);
            if(!code)return false;
            try{code.UpdateProgram();if(code.GetRealProgram()==null)return false;UdonSharpEditorUtility.CopyProxyToUdon(deck);return true;}
            catch(Exception){return false;}
        }
        internal static void Refit(Transform hold)
        {
            var game=GameIn(hold);var frame=FrameIn(hold);if(!game||!frame)return;
            Undo.RegisterFullObjectHierarchyUndo(hold.gameObject,"枠に合わせる");
            Fit(game,frame);
        }
        // 床に立つ枠は台と同じ床へ。原点より下にも形がある枠(壁掛け・額縁)は、画面の真ん中を今の画面に合わせる
        static void Stand(Transform frame,Transform game)
        {
            frame.SetPositionAndRotation(game.position,Quaternion.LookRotation(Flat(game.forward),Vector3.up));
            frame.localScale*=game.lossyScale.y; // 縮めた・広げた台には、同じ比の枠
            var shape=Own(frame).Select(t=>t.GetComponent<Renderer>()).Where(r=>r&&!Known.Contains(r.name)).ToArray();
            if(shape.Length>0&&shape.Min(r=>r.bounds.min.y)>=frame.position.y-.02f)return;
            frame.position+=Deck(game).bus.screen.transform.position-Mark(frame,Screen).position;
        }
        static Vector3 Flat(Vector3 v){v.y=0;return v.sqrMagnitude<1e-6f?Vector3.forward:v.normalized;}

        // ---- 台を prefab の置き方へ戻す ----
        static VRC.SDK3.Components.VRCStation[] Chairs(OgeDeck deck)=>
            (deck.chairs??new VRC.SDK3.Components.VRCStation[0]).Cast<VRC.SDK3.Components.VRCStation>().Append((VRC.SDK3.Components.VRCStation)deck.chair).Where(c=>c).Distinct().ToArray();
        static T Source<T>(T o) where T:Object=>PrefabUtility.GetCorrespondingObjectFromSource(o);
        static void Undo1(Object o,params string[] fields)
        {
            var so=new SerializedObject(o);
            foreach(var f in fields){
                var p=so.FindProperty(f);
                if(p!=null&&p.prefabOverride)PrefabUtility.RevertPropertyOverride(p,InteractionMode.AutomatedAction);
            }
        }
        static void Back(Transform t){if(t&&Source(t))PrefabUtility.RevertObjectOverride(t,InteractionMode.AutomatedAction);}
        static void Clear(Transform frame)
        {
            foreach(var t in Own(frame).Where(t=>t.name==Made).ToArray())if(t)Undo.DestroyObjectImmediate(t.gameObject);
            foreach(var name in new[]{Screen,Title}){
                var r=Mark(frame,name)?.GetComponent<Renderer>();
                if(r){r.enabled=true;Undo1(r,"m_Enabled");}
            }
        }
        static void Reset(Transform game)
        {
            var deck=Deck(game);
            foreach(var part in Body(game))Undo1(part,"m_IsActive");
            Back(deck.station.transform);Back(deck.topSpot);Back(Exit(deck));
            foreach(var c in Chairs(deck)){Back(c.transform);Undo1(c,"animatorController");}
            Undo1(deck,"handle","jumpKey","confirmKey","backKey","topSpots");
            Sync(deck);
        }
        static void Sync(OgeDeck deck)
        {
            Keep(deck);UdonSharpEditorUtility.CopyProxyToUdon(deck);
            Keep(UdonSharpEditorUtility.GetBackingUdonBehaviour(deck));
        }
        static Transform Exit(OgeDeck deck)=>((VRC.SDK3.Components.VRCStation)deck.chair).stationExitPlayerLocation;
        // 元の筐体の見た目と当たり: 仕掛け(Udon・カメラ・UI)を持たない、形・当たり・灯りだけの子
        internal static GameObject[] Body(Transform game)
        {
            var screen=Deck(game).bus.screen.transform;
            return game.Cast<Transform>().Where(c=>c!=screen
                &&(c.GetComponentInChildren<MeshRenderer>(true)||c.GetComponentInChildren<Light>(true)||c.GetComponentInChildren<Collider>(true))
                &&!c.GetComponentInChildren<VRC.Udon.UdonBehaviour>(true)&&!c.GetComponentInChildren<VRCStation>(true)
                &&!c.GetComponentInChildren<Camera>(true)&&!c.GetComponentInChildren<Canvas>(true)).Select(c=>c.gameObject).ToArray();
        }

        // ---- 枠に合わせる(何度やっても同じ) ----
        static string Fit(Transform game,Transform frame)
        {
            var hold=HoldOf(game);Clear(frame);Reset(game);
            var deck=Deck(game);var notes=new List<string>();
            var whole=frame.lossyScale;
            var mark=Mark(frame,Screen);var hole=mark.lossyScale;
            // 1 つの箱を伸ばしただけの枠は通す。歪む物(斜めの画面・レバー・ボタン・椅子)がある時だけ断る
            if(Mathf.Abs(whole.x/whole.y-1)>.01f||Mathf.Abs(whole.z/whole.y-1)>.01f){
                Vector3 r=mark.TransformVector(Vector3.right).normalized,u=mark.TransformVector(Vector3.up).normalized,d=mark.TransformVector(Vector3.forward).normalized;
                if(Mathf.Abs(Vector3.Dot(r,u))+Mathf.Abs(Vector3.Dot(u,d))+Mathf.Abs(Vector3.Dot(d,r))>.01f||new[]{Stick,Buttons,Seat}.Any(n=>Mark(frame,n)))throw new Exception("枠は、縦・横・奥を同じ比で拡大してください(画面やレバーが歪みます)");
            }
            if(hole.x<.1f||hole.y<.05f)throw new Exception(Screen+" が小さすぎます(幅 10cm から)");
            Vector3 f=mark.forward;
            if(Mathf.Abs(f.y)>Mathf.Sin(TiltMax*Mathf.Deg2Rad))throw new Exception("画面が寝すぎています("+Screen+" の傾きは "+TiltMax+" 度まで)");
            if(mark.up.y<=0||Mathf.Abs(mark.right.y)>Up)throw new Exception(Screen+" が横か逆さに回っています");

            // 画面: 16:9 のまま穴に入る一番大きい大きさ。余りは黒い縁
            float s=Mathf.Min(hole.x/OgeBus.ScreenW,hole.y/OgeBus.ScreenH);
            var carried=Carried(game);
            var pose=new Pose{turn=mark.rotation,size=Vector3.one*s};
            pose.at=mark.position-f*.004f-mark.rotation*new Vector3(0,OgeBus.ScreenCenterY,OgeBus.ScreenZ)*s;
            pose.Put(game);Keep(game);Carry(carried);
            Plate(mark,"Unlit/Color",null);

            foreach(var part in Body(game)){part.SetActive(false);Keep(part);}

            // 目は、いつも画面の真ん中の正面(離れ方は画面の大きさに比例)。席は傾けない
            Vector3 middle=mark.position,eye=middle-f*(OgeBus.ScreenZ-OgeBus.SeatZ)*s;
            var ahead=Quaternion.LookRotation(Flat(f),Vector3.up);
            foreach(var c in Chairs(deck)){
                c.transform.SetPositionAndRotation(eye-Vector3.up*(OgeBus.ScreenCenterY-OgeBus.PlaySeatY)*s,ahead);
                Keep(c.transform);
            }
            // 降りる所と撮影の席は床の上
            var seat=Mark(frame,Seat);
            Vector3 stand=eye;stand.y=seat?seat.position.y:Floor(eye,hold,Mathf.Min(hold.Find(Home).position.y,eye.y));
            new Pose{at=stand,turn=ahead,size=Vector3.one}.Put(deck.station.transform);Keep(deck.station.transform);
            var exit=Exit(deck);
            Vector3 off=seat?seat.position:stand;off-=ahead*Vector3.forward*.56f;
            if(!seat)off.y=Floor(new Vector3(off.x,eye.y,off.z),hold,stand.y);
            exit.SetPositionAndRotation(off,ahead);Keep(exit);

            if(seat)Stool(game,seat);
            Knobs(deck,frame);
            var title=Mark(frame,Title);
            if(title&&title.lossyScale.x>0&&title.lossyScale.y>0){
                var art=Banner(Marquee(game),title.lossyScale.x/title.lossyScale.y);
                if(art)Plate(title,"Unlit/Texture",art);else notes.Add("この作品には題の絵が無いので、"+Title+" は空けました");
            }
            var shape=Shape(frame);
            var top=Mark(frame,Top);
            SitTop(deck,shape,mark,eye,ahead,s,top&&Shown(top,frame)?top:null); // 屋根ごと隠した目印は使わず、残った形の上の縁に座る
            Sync(deck);

            foreach(var t in Own(frame))if(t.name.StartsWith("OGE_")&&!Known.Contains(t.name)&&t.name!=Made&&t!=frame&&!t.GetComponent<MeshRenderer>())
                notes.Add("知らない目印 "+t.name+" は使いませんでした(OGE を新しくすると使えるかもしれません)");
            var wall=Blocked(game,frame,shape,eye);
            if(wall!=null)notes.Add("枠の "+wall+" が画面の前をふさいでいます。画面が見えない・押せない所があります");
            Seal(hold,"枠を付ける");
            return string.Join("\n",notes);
        }

        // 看板の絵は 6.4:1。背の高い看板では細い帯になるので、隣に背の高い絵(<クラス名>_MarqueeTall.png。2.65:1)があればそちら。無い作品は横長のまま
        static Texture Banner(Texture art,float ratio)
        {
            if(!art||ratio>4.5f)return art;
            var tall=AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GetAssetPath(art).Replace("_Marquee.","_MarqueeTall."));
            return tall?tall:art;
        }
        // 目印の四角に合わせた板。絵が無ければ黒(画面の縁)、あれば縦横の比を保って中に収める
        static void Plate(Transform mark,string shader,Texture art)
        {
            var own=mark.GetComponent<Renderer>();
            if(own){own.enabled=false;Keep(own);}
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name=Made;Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(mark,false);
            Undo.RegisterCreatedObjectUndo(go,Made);
            string path=Folder+"/"+(art?"Title_"+art.name:"Black")+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){Ready();mat=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(mat,path);}
            if(art){
                mat.mainTexture=art;EditorUtility.SetDirty(mat);
                float want=Wide(art),have=mark.lossyScale.x/mark.lossyScale.y;
                go.transform.localScale=new Vector3(Mathf.Min(1,want/have),Mathf.Min(1,have/want),1);
            }else mat.color=Color.black;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        }
        // 絵の元の縦横の比。取り込みで 2 のべき乗へ広げた絵は、読んだ大きさの比が元と違う
        static float Wide(Texture art)
        {
            int w=art.width,h=art.height;
            if(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(art)) is TextureImporter from)from.GetSourceTextureWidthAndHeight(out w,out h);
            return (float)w/h;
        }
        static void Ready(){Directory.CreateDirectory(Folder);AssetDatabase.Refresh();}
        static Texture Marquee(Transform game)=>Body(game).SelectMany(b=>b.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials)
            .Where(m=>m&&m.HasProperty("_Marquee")).Select(m=>m.GetTexture("_Marquee")).FirstOrDefault(t=>t);
        // 椅子は台が持っている物の写し
        static void Stool(Transform game,Transform seat)
        {
            var own=game.Find("Stool");if(!own)return;
            var copy=Object.Instantiate(own.gameObject,seat);copy.name=Made;copy.SetActive(true);
            copy.transform.localPosition=Vector3.zero;copy.transform.localRotation=own.localRotation;copy.transform.localScale=own.localScale;
            Undo.RegisterCreatedObjectUndo(copy,Made);
        }
        // レバーとボタンは、枠が自分で持って来た物を台が動かす。持たない枠・目印の無い枠では出さない(台の中の見えない節が動くだけ)
        static void Knobs(OgeDeck deck,Transform frame)
        {
            var stick=Mark(frame,Stick);if(stick&&stick.Find("Handle"))deck.handle=stick.Find("Handle");
            var keys=Mark(frame,Buttons);
            if(keys&&keys.Find("Jump/Press")){deck.jumpKey=keys.Find("Jump/Press");deck.confirmKey=keys.Find("A/Press");deck.backKey=keys.Find("B/Press");}
        }

        // ---- 床・ふさぎ ----
        static float Floor(Vector3 from,Transform hold,float none)
        {
            Physics.SyncTransforms();float best=float.NegativeInfinity;
            foreach(var h in Physics.RaycastAll(from,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore))
                if(!h.transform.IsChildOf(hold)&&!h.collider.attachedRigidbody)best=Mathf.Max(best,h.point.y);
            return float.IsNegativeInfinity(best)?none:best;
        }
        // 枠の見える形の三角(世界の座標)
        static List<(Transform t,Vector3[] v)> Shape(Transform frame)
        {
            var list=new List<(Transform,Vector3[])>();
            foreach(var t in Own(frame)){
                var r=t.GetComponent<MeshRenderer>();var m=t.GetComponent<MeshFilter>();
                if(!r||!r.enabled||!m||!m.sharedMesh||!Shown(t,frame)||t.GetComponentsInParent<Transform>(true).Any(p=>p.name==Made||p.name==Stick||p.name==Buttons))continue;
                var w=m.sharedMesh.vertices.Select(t.TransformPoint).ToArray();
                list.Add((t,m.sharedMesh.triangles.Select(i=>w[i]).ToArray()));
            }
            return list;
        }
        static string Blocked(Transform game,Transform frame,List<(Transform t,Vector3[] v)> shape,Vector3 eye)
        {
            Physics.SyncTransforms();
            var solid=Own(frame).SelectMany(t=>t.GetComponents<Collider>()).Where(c=>c.enabled&&c.gameObject.activeInHierarchy&&!Known.Contains(c.name)).ToArray();
            for(int x=0;x<7;x++)for(int y=0;y<5;y++){
                Vector3 to=game.TransformPoint(new Vector3((x/6f-.5f)*OgeBus.ScreenW*.98f,OgeBus.ScreenCenterY+(y/4f-.5f)*OgeBus.ScreenH*.98f,OgeBus.ScreenZ))-eye;
                float far=to.magnitude-.001f;var ray=new Ray(eye,to);
                foreach(var c in solid)if(c.Raycast(ray,out _,far))return c.name+" の当たり";
                foreach(var (t,v) in shape)for(int i=0;i<v.Length;i+=3)if(Hit(ray,v[i],v[i+1],v[i+2],far))return t.name;
            }
            return null;
        }
        static bool Hit(Ray r,Vector3 a,Vector3 b,Vector3 c,float far)
        {
            Vector3 e=b-a,g=c-a,p=Vector3.Cross(r.direction,g);float d=Vector3.Dot(e,p);
            if(d<1e-12f)return false; // 裏は見えない
            Vector3 q=r.origin-a;float u=Vector3.Dot(q,p)/d;if(u<0||u>1)return false;
            Vector3 k=Vector3.Cross(q,e);float v=Vector3.Dot(r.direction,k)/d;if(v<0||u+v>1)return false;
            float z=Vector3.Dot(g,k)/d;return z>0&&z<far;
        }

        // ---- 遊ぶ人の体が座る所(枠の上の縁) ----
        static bool Sits(OgeDeck deck)=>deck.topSpot&&deck.chairs!=null&&deck.chairs.Length>OgeDeck.TopFirst;
        // 座る縁(目から見た所)と、座った目の高さ・体の向き
        static Vector3 Edge(List<(Transform t,Vector3[] v)> shape,Transform mark,Vector3 eye,Quaternion ahead,float s,Transform top,out float high,out float yaw)
        {
            var turn=Quaternion.Inverse(ahead);
            var box=new Bounds(turn*(mark.position-eye),Vector3.zero);
            var half=new Vector2(OgeBus.ScreenHalfW,OgeBus.ScreenHalfH)*s;
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})box.Encapsulate(turn*(mark.position+mark.right*half.x*x+mark.up*half.y*y-eye));
            OgeSeatTop.Spot(box,shape.SelectMany(p=>p.v).Select(p=>turn*(p-eye)).ToList(),out var edge,out _,out _);
            if(top)edge=turn*(top.position-eye); // 屋根のように、いちばん高い所が座る所でない枠
            // OgeDeck.PlaceSeats と同じ目の高さ
            high=OgeSeatTop.High(s);
            yaw=Mathf.Atan2(-edge.x,-edge.z)*Mathf.Rad2Deg;
            return edge;
        }
        // 場面を閉じている間に、枠の prefab の飾りを外した時: 開いた時に、体の座る所が今の形と合っていない
        internal static bool Astray(Transform hold)
        {
            var frame=FrameIn(hold);var deck=Deck(GameIn(hold));if(!Sits(deck))return false;
            var mark=Mark(frame,Screen);var top=Mark(frame,Top);float s=deck.transform.parent.lossyScale.y;
            Vector3 eye=mark.position-mark.forward*(OgeBus.ScreenZ-OgeBus.SeatZ)*s;var ahead=Quaternion.LookRotation(Flat(mark.forward),Vector3.up);
            var edge=Edge(Shape(frame),mark,eye,ahead,s,top&&Shown(top,frame)?top:null,out float high,out float yaw);
            OgeSeatTop.RootT(edge,yaw,Vector3.down*high,OgeSeatTop.H[OgeSeatTop.Mid],high,out var hips);
            return (deck.topSpot.position-(eye+ahead*hips)).magnitude>.03f*Mathf.Max(s,.3f);
        }
        static void SitTop(OgeDeck deck,List<(Transform t,Vector3[] v)> shape,Transform mark,Vector3 eye,Quaternion ahead,float s,Transform top)
        {
            if(!Sits(deck))return;
            var edge=Edge(shape,mark,eye,ahead,s,top,out float high,out float yaw);
            SeatAt(deck,edge,yaw,high,eye,ahead);
        }
        // 帯ごとの席の動きと、腰の行き先を入れる。edge は目から見た縁(m)。枠を付けた台(SitTop)と、拡大縮小した台(OgeSeatFit)の両方が使う
        internal static void SeatAt(OgeDeck deck,Vector3 edge,float yaw,float high,Vector3 eye,Quaternion ahead)
        {
            int tops=deck.chairs.Length-OgeDeck.TopFirst,skip=Mathf.Max(0,OgeSeatTop.H.Length-tops); // 前に売った台には、いちばん脚の長い帯が無い
            var spots=new Vector3[Mathf.Min(tops,OgeSeatTop.H.Length)];
            for(int i=0;i<spots.Length;i++){
                var root=OgeSeatTop.RootT(edge,yaw,Vector3.down*high,OgeSeatTop.H[i+skip],high,out var hips);
                spots[i]=deck.transform.parent.InverseTransformPoint(eye+ahead*hips);
                if(i+skip==OgeSeatTop.Mid){deck.topSpot.SetPositionAndRotation(eye+ahead*hips,ahead*Quaternion.Euler(0,yaw,0));Keep(deck.topSpot);}
                var chair=(VRC.SDK3.Components.VRCStation)deck.chairs[i+OgeDeck.TopFirst];if(!chair)continue;
                var from=Source(chair);
                chair.animatorController=Sitting((from?from:chair).animatorController as AnimatorController,root,yaw);
                Keep(chair);
            }
            deck.topSpots=spots;Sync(deck);
        }
        // その席の動きは、もう root へ座るか(単位。0.002 = 0.5mm)
        static bool Reaches(AnimatorController c,Vector3 root,float yaw)
        {
            var clip=c?c.layers[0].stateMachine.states.Select(x=>x.state).FirstOrDefault(x=>x.name=="Hide")?.motion as AnimationClip:null;
            if(!clip)return false;
            float V(string n)=>AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),n))?.Evaluate(0f)??float.NaN;
            var q=Quaternion.Euler(0,yaw,0)*OgeSeatTopPose.Body;
            return (new Vector3(V("RootT.x"),V("RootT.y"),V("RootT.z"))-root).magnitude<.002f&&Mathf.Abs(Quaternion.Dot(q,new Quaternion(V("RootQ.x"),V("RootQ.y"),V("RootQ.z"),V("RootQ.w"))))>.99999f;
        }
        // 台の座りの動きを写し、行き先だけ替える。同じ行き先なら前に作った物を使う
        static AnimatorController Sitting(AnimatorController from,Vector3 root,float yaw)
        {
            string src=AssetDatabase.GetAssetPath(from);
            if(!from||src=="")throw new Exception("台の席に、座りの動きがありません");
            if(Reaches(from,root,yaw))return from;
            // この部品の型が無いまま書き込むと、体を元へ戻す設定が落ちる
            if(Type.GetType("VRC.SDK3.Avatars.Components.VRCAnimatorTrackingControl, VRCSDK3A")==null)throw new Exception("体を隠す部品(VRCSDK3A.dll)がまだ入っていません。ネットにつないで Unity を開き直すと、自動で入ります。入ってから、もう一度付けてください");
            if(yaw<-179.99f)yaw+=360f; // -180 度と 180 度は同じ姿勢。計算の端数で分かれて、同じ動きが 2 つ出来る
            string key=Hash128.Compute(AssetDatabase.AssetPathToGUID(src)+root.ToString("F4").Replace("-0.0000","0.0000")+yaw.ToString("F2")).ToString().Substring(0,12);
            string path=Folder+"/Sit_"+key+".controller",move=Folder+"/Sit_"+key+".anim";
            var made=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(made&&AssetDatabase.LoadAssetAtPath<AnimationClip>(move))return made;
            Ready();
            var pose=from.layers[0].stateMachine.states.First(x=>x.state.name=="Hide").state.motion;
            AssetDatabase.DeleteAsset(path);AssetDatabase.DeleteAsset(move);
            if(!AssetDatabase.CopyAsset(src,path)||!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(pose),move))throw new Exception("書けない: "+path);
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(move);
            var q=Quaternion.Euler(0,yaw,0)*OgeSeatTopPose.Body;
            foreach(var (name,v) in new[]{("RootT.x",root.x),("RootT.y",root.y),("RootT.z",root.z),("RootQ.x",q.x),("RootQ.y",q.y),("RootQ.z",q.z),("RootQ.w",q.w)})
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),name),AnimationCurve.Constant(0f,clip.length,v));
            made=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var state=made.layers[0].stateMachine.states.First(x=>x.state.name=="Hide").state;
            state.motion=clip;EditorUtility.SetDirty(state);EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip);AssetDatabase.SaveAssetIfDirty(made);
            return made;
        }

        // 枠を付けた後に上げ下げしても、降りる所が床の下や宙にならないように、再生とビルドの時に床を見直す
        sealed class Ground:IProcessSceneWithReport
        {
            public int callbackOrder=>-115; // 撮影の場所を決める(OgeRecordingSlots -110)前
            public void OnProcessScene(Scene scene,BuildReport report)
            {
                foreach(var memo in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name==Home&&t.parent).ToArray()){
                    var hold=memo.parent;var all=hold.GetComponentsInChildren<Transform>(true);
                    var mark=all.FirstOrDefault(t=>t.name==Screen);
                    if(!mark||all.Any(t=>t.name==Seat))continue;
                    foreach(var exit in hold.GetComponentsInChildren<VRCStation>(true).Select(c=>c.stationExitPlayerLocation).Where(t=>t).Distinct()){
                        var p=exit.position;p.y=Floor(new Vector3(p.x,mark.position.y,p.z),hold,p.y);exit.position=p;
                    }
                }
            }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
