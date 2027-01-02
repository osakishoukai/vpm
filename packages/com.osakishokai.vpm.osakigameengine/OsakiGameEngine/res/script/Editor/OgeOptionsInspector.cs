using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharpEditor;
using VRC.SDK3.Video.Components;
using VRC.SDK3.Video.Components.AVPro;
using com.osakishokai.osakigameengine.us;

namespace com.osakishokai.osakigameengine.editor
{
    // 土台の調整項目(どのゲームの OgeLocalOptions にも出る)。ワールドの曲の自動検知と消音係の配線もここ。
    [CustomEditor(typeof(OgeLocalOptions),true)]
    public class OgeOptionsInspector : Editor
    {
        static readonly string[] labels={"BGMの音量","効果音の音量","応援を受ける"};
        static readonly string[] keys={"musicVolume","effectVolume","allowCheer"};
        public override void OnInspectorGUI()
        {
            if(UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target))return;
            var panel=(OgeLocalOptions)target;
            serializedObject.Update();
            for(int i=0;i<keys.Length;i++)EditorGUILayout.PropertyField(serializedObject.FindProperty(keys[i]),new GUIContent(labels[i]));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("遊ぶ人と、すぐ前で見ている人だけ、ワールドの曲を消す",EditorStyles.boldLabel);
            // 数字の前後は、折り返さない空白(\u00a0)。普通の空白だと、そこで行が切れる
            EditorGUILayout.HelpBox("見る人は、画面から\u00a03m\u00a0より近いと消え、4.2m\u00a0離れると戻ります。\nBGM\u00a0を\u00a00\u00a0にすると、ワールドの曲は消しません。",MessageType.Info);
            bool scene=!EditorApplication.isPlaying&&!EditorUtility.IsPersistent(panel)&&panel.gameObject.scene.IsValid()&&PrefabStageUtility.GetPrefabStage(panel.gameObject)==null;
            using(new EditorGUI.DisabledScope(!scene)){
                bool scan=GUILayout.Button("ワールドの曲と動画プレイヤーを探して追加");
                EditorGUILayout.PropertyField(serializedObject.FindProperty("worldMusic"),new GUIContent("消音する音源"),true);
                bool modified=serializedObject.ApplyModifiedProperties();
                bool repair=GUILayout.Button("一覧の消音係をつなぎ直す");
                if(scene&&(modified||scan||repair))Wire(panel,scan);
            }
            if(!scene)EditorGUILayout.LabelField("シーンに置いた台で音源を登録できます。");
        }
        const float Song=30f; // 曲と見なす長さ(秒)
        // VRChat の動画の部品が、音の出口に使っているか。動画の音は中身が空で、長さや名前では分からない。
        // 製品の名前は見ないので、知らないプレイヤーでも拾える。同じプレイヤーのボタンの音は、つながっていないので入らない
        static HashSet<AudioSource> VideoOutputs(GameObject[] roots)
        {
            var found=new HashSet<AudioSource>();
            foreach(var root in roots){
                foreach(var speaker in root.GetComponentsInChildren<VRCAVProVideoSpeaker>(true))found.UnionWith(speaker.GetComponents<AudioSource>());
                foreach(var player in root.GetComponentsInChildren<VRCUnityVideoPlayer>(true)){
                    var list=new SerializedObject(player).FindProperty("targetAudioSources");
                    for(int i=0;list!=null&&i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue is AudioSource s)found.Add(s);
                }
                // iwaSync3 は、自分のビルドの時に出口をつなぐ。置いただけの間は、iwaSync3 のスピーカーの部品が持つ音を出口と見る(型は名前で引く)
                foreach(var part in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if(part&&part.GetType().FullName=="HoshinoLabs.IwaSync3.Speaker")found.UnionWith(part.GetComponentsInChildren<AudioSource>(true).Where(x=>!x.clip));
            }
            return found;
        }
        // 中身の在る音は、ループで、長くて、名前か置き場所で曲と分かる物だけ。迷う物は入れない(作者が一覧へ手で足す)
        static bool IsSong(AudioSource s)
        {
            if(!s.clip||!s.loop||s.clip.length<Song)return false;
            string n=(s.name+" "+(s.transform.parent?s.transform.parent.name:"")+" "+s.clip.name+" "+Path.GetFileName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(s.clip))??"")).ToLowerInvariant();
            if(n.Contains("効果音")||n.Contains("環境音")||n.Contains("ambience")||n.Contains("ambient")||n.Contains("sfx"))return false;
            return n.Contains("bgm")||n.Contains("music")||n.Contains("音楽")||n.Contains("楽曲");
        }
        // OGE の台の音(別の版の台も)は、相手にしない
        static bool OfDeck(AudioSource s)
        {
            if(s.GetComponentInParent<OgeLocalOptions>(true))return true;
            for(Transform t=s.transform;t;t=t.parent)if(t.Find("Station")&&t.Find("PlaySeat"))return true;
            return false;
        }

        // LightPlayer の SpeakerAvproMono は、LightPlayer のビルド処理(OsakiLightPlayerBuildProcessor)が
        // ビルドの時にだけ足すため、エディタの探索には無い。探す前に同じ処理を呼んで足しておく(冪等・LightPlayer は触らない)。
        // 型は名前で引く(OGE は LightPlayer のパッケージに依存しない)。
        static void PatchLightPlayers(GameObject root)
        {
            MethodInfo patch=null;
            foreach(var asm in AppDomain.CurrentDomain.GetAssemblies()){
                var t=asm.GetType("com.osakishokai.vpm.lightplayer.us.editor.OsakiLightPlayerBuildProcessor");
                if(t!=null){patch=t.GetMethod("PatchPlayer",BindingFlags.Public|BindingFlags.Static);break;}
            }
            if(patch==null)return;
            foreach(var u in root.GetComponentsInChildren<MonoBehaviour>(true)){
                if(!u||u.GetType().FullName!="com.osakishokai.vpm.lightplayer.us.OsakiLightPlayer")continue;
                patch.Invoke(null,new object[]{u});
            }
        }

        public static IEnumerable<AudioSource> Scan(GameObject[] roots)
        {
            var video=VideoOutputs(roots);
            return roots.SelectMany(r=>r.GetComponentsInChildren<AudioSource>(true)).Where(s=>!OfDeck(s)&&(video.Contains(s)||IsSong(s)));
        }
        // 消音係は、台ごとに自分の物を、台の下の 1 つの入れ物に持つ。場面の直下には作らない
        const string Box="OGE 消音係";
        static OgeWorldMute Gate(Transform deck,AudioSource s)
        {
            var box=deck.Find(Box);
            if(!box)box=Child(deck,Box);
            var gate=Child(box,Box+" "+s.name).gameObject.AddUdonSharpComponent<OgeWorldMute>();
            gate.speaker=s;
            UdonSharpEditorUtility.CopyProxyToUdon(gate);
            EditorUtility.SetDirty(gate);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(gate));
            return gate;
        }
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);
            Undo.RegisterCreatedObjectUndo(t.gameObject,"音源ごとの消音係");
            return t;
        }
        // 前の版が場面の直下に作った消音係を片付ける(Undo で戻る)。買った人の場面の物なので、作ったままの形で、場面の何からも指されていない物だけ
        static void Sweep(GameObject[] roots)
        {
            var old=roots.Where(Untouched).ToList();
            if(old.Count==0)return;
            foreach(var part in roots.SelectMany(r=>r.GetComponentsInChildren<Component>(true)).Where(c=>c)){
                var at=new SerializedObject(part).GetIterator();bool inside=true;
                while(at.Next(inside)){
                    inside=at.propertyType!=SerializedPropertyType.String;
                    if(at.propertyType!=SerializedPropertyType.ObjectReference||Ledger(part,at.propertyPath))continue;
                    var to=at.objectReferenceValue;var go=to is Component c?c.gameObject:to as GameObject;
                    if(go&&go!=part.gameObject)old.Remove(go);
                }
            }
            foreach(var r in old)Undo.DestroyObjectImmediate(r);
        }
        // VRChat に上げる時、SDK が場面の Udon を全部自動で控える番号の表(場面の説明の部品の NetworkIDs)か。使っている印ではない。
        // コードから見える名前は NetworkIDCollection だが、保存される欄の名前は NetworkIDs
        static bool Ledger(Component part,string path)
        {
            return part is VRC.SDKBase.VRC_SceneDescriptor&&path.StartsWith("NetworkIDs.Array.");
        }
        static bool Untouched(GameObject r)=>r.name.StartsWith(Box+" ")&&r.transform.childCount==0&&!PrefabUtility.IsPartOfAnyPrefab(r)
            &&r.GetComponent<OgeWorldMute>()&&r.GetComponents<Component>().Length==3; // Transform・消音係・その Udon
        public static void Wire(OgeLocalOptions panel,bool scan)
        {
            var scene=panel.gameObject.scene;
            if(EditorApplication.isPlaying||!scene.IsValid()||EditorUtility.IsPersistent(panel))throw new InvalidOperationException("Scene only");
            var roots=scene.GetRootGameObjects();
            Undo.RecordObject(panel,"OGE の消音一覧");
            if(scan)foreach(var r in roots)PatchLightPlayers(r);
            var list=(panel.worldMusic??Array.Empty<AudioSource>()).Where(s=>s&&s.gameObject.scene==scene);
            if(scan)list=list.Concat(Scan(roots));
            var targets=list.Where(s=>!s.transform.IsChildOf(panel.transform)).Distinct().ToArray();
            var known=panel.GetComponentsInChildren<OgeWorldMute>(true).Where(x=>x.speaker).ToList();
            var links=new List<OgeWorldMute>();
            foreach(var s in targets){
                var gate=known.FirstOrDefault(g=>g.speaker==s);
                if(!gate)known.Add(gate=Gate(panel.transform,s));
                links.Add(gate);
            }
            panel.worldMusic=targets;panel.gates=links.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(panel);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(panel);
            foreach(var item in new UnityEngine.Object[]{panel,backing}){
                if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                EditorUtility.SetDirty(item);
            }
            Sweep(roots);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
    // 前の版の「初めから消す」「ゲームの音量」を変えてある台は、その値を 2 本のスライドへ移す。場面を開いた時・上げる前に、1 台につき 1 回
    static class OgeVolumeMove
    {
        const float Was=.16f; // 前の版の標準
        [InitializeOnLoadMethod] static void Start(){EditorApplication.delayCall+=()=>All();EditorSceneManager.sceneOpened+=(s,m)=>All();EditorApplication.hierarchyChanged+=()=>All();}
        internal static int All()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)return 0;
            int n=0;
            foreach(var o in UnityEngine.Object.FindObjectsByType<OgeLocalOptions>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(Move(o))n++;
            return n;
        }
        internal static bool Move(OgeLocalOptions o)
        {
            if(!o.muteMusic&&!o.muteEffect&&Mathf.Abs(o.gameLevel-Was)<1e-4f)return false;
            float at=Mathf.Clamp01(.5f*o.gameLevel/Was);
            o.musicVolume=o.muteMusic?0f:at;o.effectVolume=o.muteEffect?0f:at;
            o.muteMusic=o.muteEffect=false;o.gameLevel=Was;
            UdonSharpEditorUtility.CopyProxyToUdon(o);
            foreach(var item in new UnityEngine.Object[]{o,UdonSharpEditorUtility.GetBackingUdonBehaviour(o)}){
                if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                EditorUtility.SetDirty(item);
            }
            EditorSceneManager.MarkSceneDirty(o.gameObject.scene);
            return true;
        }
        sealed class Gate:VRC.SDKBase.Editor.BuildPipeline.IVRCSDKBuildRequestedCallback
        {
            public int callbackOrder=>-191;
            public bool OnBuildRequested(VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType type){if(All()>0)EditorSceneManager.SaveOpenScenes();return true;}
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
