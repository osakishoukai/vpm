using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace com.osakishokai.osakigameengine.editor
{
    // 枠を絵で選ぶ所。場面で台(か、付いている枠・入れ物)を選ぶと、インスペクターの頭に出る。絵を押すと替わる。青い囲みが今の枠。
    // 並ぶのは、このプロジェクトにある OGE_Screen を持つ prefab 全部。登録は要らない。
    static class OgeFramePick
    {
        const float Size=92;
        static string said="";static int saidFor;

        [InitializeOnLoadMethod] static void Start()
        {
            Editor.finishedDefaultHeaderGUI+=e=>{if(e.targets.Length==1&&e.target is GameObject go){var g=GameAt(go);if(g)Draw(g,EditorGUIUtility.currentViewWidth-28);}};
            EditorApplication.projectChanged+=()=>{list=null;foreach(var p in pics.Values)Object.DestroyImmediate(p);pics.Clear();};
        }
        // 選んだ物が、場面にある台・その枠・入れ物のどれかなら、その台
        internal static Transform GameAt(GameObject go)
        {
            if(!go||EditorUtility.IsPersistent(go)||!go.scene.IsValid()||UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(go))return null;
            var t=go.transform;
            if(OgeFrame.IsHold(t))return OgeFrame.GameIn(t);
            if(OgeFrame.IsHold(t.parent))return OgeFrame.GameIn(t.parent);
            foreach(Transform c in t){var d=c.GetComponent<us.OgeDeck>();if(d&&d.game)return t;}
            return null;
        }
        internal static void Draw(Transform game,float width)
        {
            var frames=List();var on=OgeFrame.FrameOf(game);
            var now=on?PrefabUtility.GetCorrespondingObjectFromSource(on.gameObject):null;
            EditorGUILayout.LabelField("枠",EditorStyles.boldLabel);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
                int across=Mathf.Max(1,(int)(width/(Size+4))),n=frames.Count+1;
                for(int i=0;i<n;i+=across)using(new EditorGUILayout.HorizontalScope()){
                    for(int k=i;k<Mathf.Min(n,i+across);k++){
                        if(k==0){if(Tile(PrefabUtility.GetCorrespondingObjectFromSource(game.gameObject),"元の筐体",!on)&&on)Do(game,()=>{OgeFrame.Detach(game.gameObject);return "";});}
                        else{var f=frames[k-1];if(Tile(f,f.name,on&&now==f)&&!(on&&now==f))Do(game,()=>OgeFrame.Attach(game.gameObject,f));}
                    }
                    GUILayout.FlexibleSpace();
                }
            }
            if(said!=""&&saidFor==game.GetInstanceID())EditorGUILayout.HelpBox(said,MessageType.Warning);
        }
        static bool Tile(GameObject prefab,string name,bool on)
        {
            var r=GUILayoutUtility.GetRect(Size,Size+16,GUILayout.Width(Size));
            var pic=Picture(prefab);
            bool hit=GUI.Button(r,new GUIContent("",prefab?AssetDatabase.GetAssetPath(prefab):""));
            var at=new Rect(r.x+3,r.y+3,Size-6,Size-6);
            if(pic)GUI.DrawTexture(at,pic,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(r.x,r.yMax-17,Size,16),name,Name);
            if(on)foreach(var b in new[]{new Rect(r.x,r.y,r.width,3),new Rect(r.x,r.yMax-3,r.width,3),new Rect(r.x,r.y,3,r.height),new Rect(r.xMax-3,r.y,3,r.height)})EditorGUI.DrawRect(b,new Color(.2f,.6f,1f));
            return hit;
        }
        // 描いている最中に組み替えると画面が乱れるので、描き終わってから
        static void Do(Transform game,Func<string> work)=>EditorApplication.delayCall+=()=>{
            if(!game)return;
            said=OgeFrameWindow.Run(work);saidFor=game.GetInstanceID();
            Selection.activeGameObject=game.gameObject; // 枠を選んでいた時、その枠は消えている
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        };

        static GUIStyle name_;
        static GUIStyle Name=>name_??=new GUIStyle(EditorStyles.miniLabel){alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip};

        // ---- 絵。遊ぶ人の側の斜め前から撮る(Unity の見本の絵は、裏から写る・なかなか出ない) ----
        static readonly Dictionary<GameObject,Texture2D> pics=new Dictionary<GameObject,Texture2D>();
        static readonly HashSet<GameObject> asked=new HashSet<GameObject>();
        static Texture2D Picture(GameObject prefab)
        {
            if(!prefab)return null;
            if(pics.TryGetValue(prefab,out var t)&&t)return t;
            if(asked.Add(prefab))EditorApplication.delayCall+=()=>{
                try{pics[prefab]=Shoot(prefab);}catch(Exception e){Debug.LogWarning("[OGE] 枠の絵を描けません: "+prefab.name+" "+e.Message);return;}
                asked.Remove(prefab);UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            };
            return null;
        }
        static Texture2D Shoot(GameObject prefab)
        {
            var studio=new PreviewRenderUtility();Material black=null;
            try{
                var g=studio.InstantiatePrefabInScene(prefab);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var deck=g.GetComponentInChildren<us.OgeDeck>(true);
                black=new Material(Shader.Find("Unlit/Color")){color=new Color(.02f,.02f,.04f)};
                var show=deck?OgeFrame.Body(g.transform).SelectMany(b=>b.GetComponentsInChildren<MeshRenderer>(true)).ToList():g.GetComponentsInChildren<MeshRenderer>(true).Where(m=>m.name!=OgeFrame.Title).ToList();
                var face=deck?(Renderer)deck.bus.screen:show.First(m=>m.name==OgeFrame.Screen);
                foreach(var m in g.GetComponentsInChildren<Renderer>(true))m.enabled=m==face||show.Contains(m);
                foreach(var c in g.GetComponentsInChildren<Canvas>(true))c.enabled=false;
                if(face){face.sharedMaterial=black;if(!deck)face.gameObject.SetActive(true);}
                var box=show[0].bounds;foreach(var m in show)box.Encapsulate(m.bounds);
                var cam=studio.camera;cam.fieldOfView=24;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.42f,.43f,.46f);
                var dir=Quaternion.Euler(14,28,0)*Vector3.forward;float far=box.extents.magnitude/Mathf.Sin(12*Mathf.Deg2Rad)*.88f;
                cam.transform.SetPositionAndRotation(box.center-dir*far,Quaternion.LookRotation(dir));cam.nearClipPlane=.05f;cam.farClipPlane=far*3;
                studio.lights[0].intensity=1.1f;studio.lights[0].transform.rotation=Quaternion.Euler(35,10,0);studio.lights[1].intensity=.7f;studio.ambientColor=new Color(.5f,.5f,.5f);
                studio.BeginStaticPreview(new Rect(0,0,192,192));studio.Render();
                var pic=studio.EndStaticPreview();pic.hideFlags=HideFlags.HideAndDontSave;return pic;
            }finally{studio.Cleanup();if(black)Object.DestroyImmediate(black);}
        }

        // ---- プロジェクトの枠を探す。prefab を全部は開かず、字で当たりを付ける。前に見た物は日付で覚えておく ----
        const string Memo="Library/OgeFrames.txt";
        static List<GameObject> list;
        internal static List<GameObject> List()
        {
            if(list!=null&&list.All(f=>f))return list;
            var old=new Dictionary<string,string>();
            if(File.Exists(Memo))foreach(var l in File.ReadAllLines(Memo)){int c=l.LastIndexOf('|');if(c>0)old[l.Substring(0,c)]=l.Substring(c+1);}
            var keep=new List<string>();list=new List<GameObject>();
            foreach(var path in AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p=>p,StringComparer.Ordinal)){
                string key=path,has;
                try{
                    var file=Path.GetFullPath(path);key+="|"+File.GetLastWriteTimeUtc(file).Ticks;
                    if(!old.TryGetValue(key,out has))has=File.ReadAllText(file).Contains(OgeFrame.Screen)?"1":"0";
                }catch(IOException){continue;}
                keep.Add(key+"|"+has);if(has!="1")continue;
                var f=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(f&&OgeFrame.IsFrame(f)&&!f.GetComponentInChildren<us.OgeDeck>(true))list.Add(f);
            }
            File.WriteAllLines(Memo,keep);
            return list;
        }
    }
}
