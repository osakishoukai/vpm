using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace com.osakishokai.osakigameengine.editor
{
    // 枠の付け替えの操作。絵で選ぶか(OgeFramePick)、枠をゲームの上へ落とす(ゲームを枠の上へ落としても同じ)
    public sealed class OgeFrameWindow:EditorWindow
    {
        Transform game;Vector2 roll;

        [MenuItem("Tools/OsakiGameEngine/枠の付け替え")]
        static void Open(){GetWindow<OgeFrameWindow>("枠の付け替え").minSize=new Vector2(300,150);}
        void OnSelectionChange()=>Repaint();
        void OnGUI()
        {
            // 選んでいる台。選んでいなければ、前に選んでいた台か、場面に 1 台だけの台
            var pick=OgeFramePick.GameAt(Selection.activeGameObject);
            if(pick)game=pick;
            else if(!game){var all=FindObjectsByType<us.OgeDeck>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);if(all.Length==1&&all[0].game)game=all[0].transform.parent;}
            if(!game){EditorGUILayout.HelpBox("場面に置いたゲームの台を選んでください",MessageType.Info);return;}
            EditorGUILayout.LabelField(game.name);
            roll=EditorGUILayout.BeginScrollView(roll);OgeFramePick.Draw(game,position.width-16);EditorGUILayout.EndScrollView();
        }
        internal static string Run(Func<string> work)
        {
            try{return work();}
            catch(Exception e){Debug.LogException(e);return e.Message;}
        }

        [InitializeOnLoadMethod] static void Listen()
        {
            DragAndDrop.AddDropHandler((DragAndDrop.HierarchyDropHandler)OnHierarchy);
            DragAndDrop.AddDropHandler((DragAndDrop.SceneDropHandler)OnScene);
        }
        static DragAndDropVisualMode OnHierarchy(int id,HierarchyDropFlags mode,Transform parent,bool perform)
            =>(mode&HierarchyDropFlags.DropUpon)==0?DragAndDropVisualMode.None:Drop(EditorUtility.InstanceIDToObject(id) as GameObject,perform);
        static DragAndDropVisualMode OnScene(Object on,Vector3 at,Vector2 view,Transform parent,bool perform)=>Drop(on as GameObject,perform);
        // None を返すと、いつもの落とし方になる
        static DragAndDropVisualMode Drop(GameObject on,bool perform)
        {
            var held=DragAndDrop.objectReferences.Length==1?DragAndDrop.objectReferences[0] as GameObject:null;
            if(!on||!held||EditorApplication.isPlayingOrWillChangePlaymode)return DragAndDropVisualMode.None;
            var heldGame=OgeFrame.GameOf(held);var onGame=OgeFrame.GameOf(on);
            // 台を 1 台だけ含む部屋などへ落とした時は、いつもの落とし方のまま
            if(onGame&&!on.transform.IsChildOf(OgeFrame.HoldOf(onGame)?OgeFrame.HoldOf(onGame):onGame))onGame=null;
            Func<string> work=null;
            if(!heldGame&&onGame&&OgeFrame.IsFrame(held))work=()=>OgeFrame.Attach(onGame.gameObject,held);
            else if(heldGame&&!onGame){
                var spot=OgeFrame.FrameAt(on);
                if(spot)work=()=>{
                    if(!EditorUtility.IsPersistent(held))return OgeFrame.Attach(held,spot);
                    var unit=(GameObject)PrefabUtility.InstantiatePrefab(held,spot.scene);
                    Undo.RegisterCreatedObjectUndo(unit,"ゲームを置く");
                    unit.transform.position=new Vector3(spot.transform.position.x,0,spot.transform.position.z);
                    return OgeFrame.Attach(unit,spot);
                };
            }
            if(work==null)return DragAndDropVisualMode.None;
            if(perform){DragAndDrop.AcceptDrag();EditorApplication.delayCall+=()=>{var s=Run(work);if(s!="")EditorUtility.DisplayDialog("枠の付け替え",s,"OK");};}
            return DragAndDropVisualMode.Link;
        }
    }
}
