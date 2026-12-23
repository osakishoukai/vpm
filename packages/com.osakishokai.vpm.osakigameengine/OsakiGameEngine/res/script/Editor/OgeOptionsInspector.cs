using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UdonSharpEditor;
using com.osakishokai.osakigameengine.us;

namespace com.osakishokai.osakigameengine.editor
{
    // 土台の調整項目(どのゲームの OgeLocalOptions にも出る)。ワールドの曲の自動検知と消音係の配線もここ。
    [CustomEditor(typeof(OgeLocalOptions),true)]
    public class OgeOptionsInspector : Editor
    {
        static readonly string[] labels={"ゲームのBGMを初めから消す","効果音を初めから消す","応援を受ける","ゲームの音量","観戦の音量","聞こえる範囲（m）"};
        static readonly string[] keys={"muteMusic","muteEffect","allowCheer","gameLevel","audienceLevel","audienceRange"};
        public override void OnInspectorGUI()
        {
            if(UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target))return;
            var panel=(OgeLocalOptions)target;
            serializedObject.Update();
            for(int i=0;i<keys.Length;i++)EditorGUILayout.PropertyField(serializedObject.FindProperty(keys[i]),new GUIContent(labels[i]));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("遊んでいる人だけ、ワールドの曲を消す",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("ゲームの曲が入の間だけ。ワールド側の音量・再生・同期は変えません。複数の台は同じ音源の消音係を共有します。",MessageType.Info);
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
        static string Player(string name)
        {
            string n=name.ToLowerInvariant();
            if(n.Contains("iwasync"))return "iwaSync";
            if(n.Contains("yamaplayer")||n.Contains("yamastream")||n.Contains("yama-stream"))return "YamaPlayer";
            if(n.Contains("vizvid")||n.Contains("vvmw"))return "VizVid";
            if(n.Contains("lightplayer"))return "LightPlayer";
            return "";
        }
        public static string Classify(AudioSource s)
        {
            if(!s||s.GetComponentInParent<OgeLocalOptions>(true))return "";
            for(Transform t=s.transform;t;t=t.parent){
                if(t.Find("Station")&&t.Find("PlaySeat"))return "";
                string tag=Player(t.name);
                if(tag!="")return tag;
                foreach(var component in t.GetComponents<MonoBehaviour>())if(component){
                    tag=Player(component.GetType().FullName);
                    if(tag!="")return tag;
                }
            }
            string n=(s.name+" "+(s.clip?s.clip.name:"")).ToLowerInvariant();
            if(n.Contains("効果音")||n.Contains("環境音")||n.Contains("ambience")||n.Contains("sfx"))return "";
            return s.loop||n.Contains("bgm")||n.Contains("music")||n.Contains("音楽")||n.Contains("楽曲")?"曲":"";
        }

        // LightPlayer の SpeakerAvproMono は、LightPlayer のビルド処理(OsakiLightPlayerBuildProcessor)が
        // ビルドの時にだけ足すため、エディタの探索には無い。探す前に同じ処理を呼んで足しておく(冪等・LightPlayer は触らない)。
        // 型は名前で引く(OGE は LightPlayer のパッケージに依存しない。Player() と同じ作り)。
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

        static IEnumerable<AudioSource> Scan(GameObject root)
        {
            foreach(var s in root.GetComponentsInChildren<AudioSource>(true))if(Classify(s)!="")yield return s;
            foreach(var u in root.GetComponentsInChildren<MonoBehaviour>(true)){
                if(!u||Player(u.GetType().FullName)=="")continue;
                var obj=new SerializedObject(u);var prop=obj.GetIterator();
                bool descend=true;
                while(prop.Next(descend)){
                    descend=prop.propertyType==SerializedPropertyType.Generic&&prop.depth<12;
                    if(prop.propertyType==SerializedPropertyType.ObjectReference&&prop.objectReferenceValue is AudioSource s&&
                       s.gameObject.scene==root.scene&&!s.GetComponentInParent<OgeLocalOptions>(true))yield return s;
                }
            }
        }
        public static void Wire(OgeLocalOptions panel,bool scan)
        {
            var scene=panel.gameObject.scene;
            if(EditorApplication.isPlaying||!scene.IsValid()||EditorUtility.IsPersistent(panel))throw new InvalidOperationException("Scene only");
            var roots=scene.GetRootGameObjects();
            Undo.RecordObject(panel,"OGE の消音一覧");
            if(scan)foreach(var r in roots)PatchLightPlayers(r);
            var list=(panel.worldMusic??Array.Empty<AudioSource>()).Where(s=>s&&s.gameObject.scene==scene);
            if(scan)list=list.Concat(roots.SelectMany(Scan));
            var targets=list.Where(s=>!s.transform.IsChildOf(panel.transform)).Distinct().ToArray();
            var known=roots.SelectMany(g=>g.GetComponentsInChildren<OgeWorldMute>(true)).Where(x=>x.speaker).ToList();
            var links=new List<OgeWorldMute>();
            foreach(var s in targets){
                var gate=known.FirstOrDefault(g=>g.speaker==s);
                if(!gate){
                    var go=new GameObject("OGE 消音係 "+s.name);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                    Undo.RegisterCreatedObjectUndo(go,"音源ごとの消音係");
                    gate=go.AddUdonSharpComponent<OgeWorldMute>();
                    gate.speaker=s;known.Add(gate);
                    UdonSharpEditorUtility.CopyProxyToUdon(gate);
                    EditorUtility.SetDirty(gate);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(gate));
                }
                links.Add(gate);
            }
            panel.worldMusic=targets;panel.gates=links.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(panel);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(panel);
            foreach(var item in new UnityEngine.Object[]{panel,backing}){
                if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                EditorUtility.SetDirty(item);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
