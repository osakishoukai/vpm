using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;
using com.osakishokai.osakigameengine.us;
using Object=UnityEngine.Object;

namespace com.osakishokai.osakigameengine.editor
{
    // 場面に置いた台を拡大縮小した時、筐体の上に座る体の行き先を、その倍率で計算し直す(エディタだけ)。
    // 遊ぶ人の体は 0.2m より小さくならないので、1 倍より小さい台では、組んだ時の動きのままだと体が天板からずれる。
    // 合わせるのは、倍率を変えて手を離した時・再生の前・上げる前。枠を付けた台は OgeFrameWatch が合わせる。
    static class OgeSeatFit
    {
        static readonly Dictionary<OgeDeck,float> seen=new Dictionary<OgeDeck,float>();
        static bool late;static double at;

        [InitializeOnLoadMethod] static void Start()
        {
            ObjectChangeEvents.changesPublished+=(ref ObjectChangeEventStream s)=>Look();
            EditorApplication.hierarchyChanged+=Look;
            EditorApplication.delayCall+=Look;
            EditorApplication.update+=()=>{if(late&&GUIUtility.hotControl==0&&EditorApplication.timeSinceStartup>=at)All();};
            EditorApplication.playModeStateChanged+=c=>{if(c==PlayModeStateChange.ExitingEditMode)All();};
        }
        static OgeDeck[] Decks()=>Object.FindObjectsByType<OgeDeck>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        static float Size(OgeDeck d)=>d.transform.parent?d.transform.parent.lossyScale.y:1f;
        static void Look()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)return;
            if(Decks().Any(d=>!seen.TryGetValue(d,out float s)||Mathf.Abs(s-Size(d))>1e-4f)){late=true;at=EditorApplication.timeSinceStartup+.3;}
        }
        internal static int All()
        {
            late=false;if(Application.isPlaying)return 0;
            seen.Clear();int n=0;
            foreach(var d in Decks()){
                seen[d]=Size(d);
                try{if(Fit(d))n++;}catch(Exception e){Debug.LogWarning("[OGE] 筐体の上に座る所を合わせ直せません: "+e.Message,d);}
            }
            return n;
        }
        // 返り値: 直したか
        internal static bool Fit(OgeDeck deck)
        {
            var game=deck.transform.parent;
            if(!game||OgeFrame.HoldOf(game)||!deck.topSpot||deck.chairs==null||deck.chairs.Length<=OgeDeck.TopFirst||deck.topSpots!=null&&deck.topSpots.Length>deck.chairs.Length-OgeDeck.TopFirst)return false;
            float s=game.lossyScale.y;if(s<.01f)return false;
            if(deck.topSpots==null||deck.topSpots.Length==0){
                // 帯ごとの行き先と天板の縁を持たない、前に組んだ台。どの台も持つ「初めに座る帯の行き先」から縁を戻し、下の計算に乗せる
                var made=PrefabUtility.GetCorrespondingObjectFromSource(game);float size=made?made.lossyScale.y:1f;
                if(size<.01f||Mathf.Abs(s-size)<1e-3f)return false; // 組んだ時の大きさのままなら、そのままで合っている
                deck.topSpots=new Vector3[0];deck.topEdge=OgeSeatTop.EdgeOf(deck.topSpot.localPosition,deck.topSpot.localEulerAngles.y,size);
            }
            var head=new Vector3(0,OgeBus.ScreenCenterY,OgeBus.SeatZ);
            var edge=(deck.topEdge-head)*s;float yaw=Mathf.Atan2(-edge.x,-edge.z)*Mathf.Rad2Deg,high=OgeSeatTop.High(s);
            OgeSeatTop.RootT(edge,yaw,Vector3.down*high,OgeSeatTop.H[OgeSeatTop.Mid],high,out var hips);
            var goal=game.InverseTransformPoint(game.TransformPoint(head)+game.rotation*hips);int mid=deck.topSpots.Length-OgeSeatTop.H.Length+OgeSeatTop.Mid;
            if(mid>=0&&(goal-deck.topSpots[mid]).magnitude*s<.0005f&&(goal-deck.topSpot.localPosition).magnitude*s<.0005f)return false;
            OgeFrame.SeatAt(deck,edge,yaw,high,game.TransformPoint(head),game.rotation);
            EditorSceneManager.MarkSceneDirty(deck.gameObject.scene);
            return true;
        }
        sealed class Gate:IVRCSDKBuildRequestedCallback
        {
            public int callbackOrder=>-190;
            public bool OnBuildRequested(VRCSDKRequestedBuildType type){if(All()>0)EditorSceneManager.SaveOpenScenes();return true;}
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
