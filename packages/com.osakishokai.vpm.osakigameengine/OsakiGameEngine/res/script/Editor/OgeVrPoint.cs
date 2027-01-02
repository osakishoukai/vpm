using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using VRC.Udon;

namespace com.osakishokai.osakigameengine.editor
{

    // VR の指して選ぶ板 VrPoint を、ワールドを組む時に足す。指の板(PhonePad/Point)を持つ台 = 指して選ぶゲーム。
    // 台の prefab には焼かないので、前に組んだ台も、OGE の更新だけで本体のレーザーで指せる
    public class OgeVrPoint : IProcessSceneWithReport
    {
        public int callbackOrder { get { return 0; } }
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var row in root.GetComponentsInChildren<EventTrigger>(true))
                {
                    var point = row.transform.parent;
                    if (row.name != "Row0" || point == null || point.name != "Point" || point.parent == null || point.parent.name != "PhonePad") continue;
                    var deck = row.triggers[0].callback.GetPersistentTarget(0) as UdonBehaviour; // 指の板の知らせ先 = 台
                    if (deck != null) OgeTouchLayout.BuildVrPoint(point.parent.parent, deck);
                }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
