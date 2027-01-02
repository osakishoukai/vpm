using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace com.osakishokai.osakigameengine.editor
{
    // 枠の入れ物の見張り(エディタだけ)。
    // 枠の飾りを隠した・消した・戻した: 体の座る所などを合わせ直す。
    // 枠を消した: ゲームを元の筐体に戻す。ゲームを消した: 枠だけを残す。どちらかを動かした: もう片方が付いて行き、止まったら席などを合わせ直す。
    // どれも、買った人の操作と同じ 1 回の Ctrl+Z で戻る。
    static class OgeFrameWatch
    {
        class Seen{public Matrix4x4 frame,game;public string worn;public bool on;}
        static readonly Dictionary<Transform,Seen> seen=new Dictionary<Transform,Seen>();
        static readonly HashSet<Transform> late=new HashSet<Transform>();
        static double at;static int group,again;static bool busy;

        [InitializeOnLoadMethod] static void Start()
        {
            ObjectChangeEvents.changesPublished+=(ref ObjectChangeEventStream s)=>Look();
            Undo.undoRedoPerformed+=()=>{late.Clear();Learn();}; // 戻す・やり直すの後は、そのまま覚え直すだけ
            EditorApplication.hierarchyChanged+=Look;
            EditorApplication.update+=()=>Settle(false);
            EditorApplication.delayCall+=Look;
        }
        static bool Off=>busy||EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer||Undo.isProcessing;
        static Transform[] Holds()=>UnityEngine.Object.FindObjectsByType<com.osakishokai.osakigameengine.us.OgeDeck>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Select(d=>OgeFrame.HoldOf(d.transform.parent)).Concat(seen.Keys).Where(h=>h&&OgeFrame.IsHold(h)).Distinct().ToArray();
        internal static void Learn(){seen.Clear();foreach(var h in Holds())Note(h);}
        static void Note(Transform h)
        {
            var f=OgeFrame.FrameIn(h);var g=OgeFrame.GameIn(h);
            if(f&&g)seen[h]=new Seen{frame=f.localToWorldMatrix,game=g.localToWorldMatrix,worn=OgeFrame.Worn(f),on=h.gameObject.activeInHierarchy};else seen.Remove(h);
        }
        static bool Near(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>1e-4f)return false;return true;}
        internal static void Look()
        {
            if(Off)return;
            busy=true;
            try{foreach(var h in Holds())Check(h);}
            catch(Exception e){Debug.LogException(e);}
            finally{busy=false;}
        }
        static void Check(Transform h)
        {
            OgeFrame.Loosen(h);
            var f=OgeFrame.FrameIn(h);var g=OgeFrame.GameIn(h);
            if(!f||!g){int n=Undo.GetCurrentGroup();seen.Remove(h);late.Remove(h);OgeFrame.Mend(h);Undo.CollapseUndoOperations(n);return;}
            if(!seen.TryGetValue(h,out var was)){Note(h);if(OgeFrame.Astray(h))Later(h);return;}
            Matrix4x4 a=f.localToWorldMatrix,b=g.localToWorldMatrix;
            bool frameMoved=!Near(a,was.frame),gameMoved=!Near(b,was.game);
            bool back=!was.on&&h.gameObject.activeInHierarchy;was.on=h.gameObject.activeInHierarchy; // 隠した台が、また見えた(隠している間は、床が読めていないかもしれない)
            if(!frameMoved&&!gameMoved&&!back&&was.worn==OgeFrame.Worn(f))return;
            if(frameMoved&&!gameMoved)Put(g,a*was.frame.inverse*was.game);
            else if(gameMoved&&!frameMoved)Put(f,b*was.game.inverse*was.frame);
            if(frameMoved!=gameMoved)OgeFrame.MoveHome(h,was.frame,f); // 両方なら入れ物ごと動いた。控えも一緒に動いている
            Note(h);Later(h);
        }
        static void Later(Transform h){again=0;late.Add(h);at=EditorApplication.timeSinceStartup+.3;group=Undo.GetCurrentGroup();}
        static void Put(Transform t,Matrix4x4 m)
        {
            Undo.RecordObject(t,"枠を動かす");
            new OgeFrame.Pose{at=m.GetColumn(3),turn=m.rotation,size=m.lossyScale}.Put(t);
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        // 手を離してから合わせ直す(引いている間は、付いて行くだけ)
        internal static void Settle(bool now)
        {
            if(late.Count==0||Off||!now&&(GUIUtility.hotControl!=0||EditorApplication.timeSinceStartup<at))return;
            var list=late.Where(h=>h).ToArray();
            // OGE を新しくした直後など、U# を組み終わるまで待つ(1 秒おき。60 回で諦めて、そのまま試す)
            if(!list.All(OgeFrame.CanSync)&&again++<60){at=EditorApplication.timeSinceStartup+1;return;}
            late.Clear();busy=true;
            try{foreach(var h in list){OgeFrame.Refit(h);Note(h);}Undo.CollapseUndoOperations(group);}
            catch(Exception e){Debug.LogWarning("[OGE] 枠に合わせ直せません: "+e.Message);}
            finally{busy=false;}
        }
        // 道具が自分で組み替えている間は見ない
        internal static T Quiet<T>(Func<T> work){bool b=busy;busy=true;try{return work();}finally{busy=b;Learn();}}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
