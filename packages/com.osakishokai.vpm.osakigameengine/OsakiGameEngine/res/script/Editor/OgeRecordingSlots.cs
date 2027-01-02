using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;
using com.osakishokai.osakigameengine.us;

namespace com.osakishokai.osakigameengine.editor
{
    // 各端末の起動順・録画順に依存させず、非アクティブな台も含めて一度だけ割り当てる。
    public sealed class OgeRecordingSlots : IProcessSceneWithReport
    {
        // 共通のシーン処理(-120)の後、UdonSharp がシーンの変数を確定する(0)前。
        public int callbackOrder => -110;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // SDK のアップロード前処理で U# のプロキシが既に外れている場合も、Udon 本体は残る。
            var units = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<UdonBehaviour>(true))
                .Where(u => u.programSource is UdonSharp.UdonSharpProgramAsset a && a.GetClass() == typeof(AvatarRecorder))
                .ToArray();
            if (units.Length == 0) return;
            var recorders = units.Select(u => u.GetComponent<AvatarRecorder>()).Where(r => r != null).ToArray();
            foreach (var r in recorders) r.peers = recorders;
            // 上空に置く。地下は、ワールドの「落ちたら戻る高さ」(-5 の家が在る)より下になり、撮影の途中で出発点へ戻される。
            float floor = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<VRC_SceneDescriptor>(true))
                .Select(d => d.RespawnHeightY).DefaultIfEmpty(float.NegativeInfinity).Max() + 5f - Low;
            var decks = units.Select(u => u.transform.position).ToArray();
            var physics = scene.GetPhysicsScene();
            Physics.SyncTransforms();
            var used = new List<Vector3>();
            foreach (var u in units)
            {
                var r = u.GetComponent<AvatarRecorder>();
                if (!u.publicVariables.TryGetVariableValue(nameof(AvatarRecorder.farOffset), out Vector3 offset))
                    offset = Vector3.down * 10f;
                if (!u.publicVariables.TryGetVariableValue(nameof(AvatarRecorder.slotPitch), out float pitch))
                    pitch = 8f;
                Vector3 start = u.transform.position + (r ? r.farOffset : offset);
                float rise = Mathf.Max(10f, Mathf.Abs((r ? r.farOffset : offset).y));
                start.y = Mathf.Max(u.transform.position.y + rise, floor);
                var free = Candidates(start, Mathf.Max(8f, r ? r.slotPitch : pitch), units.Length)
                    .Where(p => used.All(q => Separate(p - q)) && decks.All(q => Separate(p - q)));
                // 上の階・屋根に掛からない所。どこも塞がっていれば、ほかの撮影と重ならないだけの所
                Vector3 center = free.Where(p => Empty(physics, p)).Concat(free).First();
                used.Add(center);
                if (r)
                {
                    r.studioCenter = center;
                    r.slot = used.Count;
                    UdonSharpEditorUtility.CopyProxyToUdon(r);
                }
                else
                {
                    Write(u, nameof(AvatarRecorder.studioCenter), center);
                    Write(u, nameof(AvatarRecorder.slot), used.Count);
                }
            }
        }

        static void Write<T>(UdonBehaviour u, string key, T value)
        {
            if (!u.publicVariables.TrySetVariableValue(key, value) &&
                !u.publicVariables.TryAddVariable(new UdonVariable<T>(key, value)))
                throw new BuildFailedException("OGE: 撮影位置を設定できません " + key);
        }

        // 席・体・左右カメラ・Keep の全軌道は半径4.34m、上下 -3.4～+5.8m 以内(見下ろし 60 度・傾き 45 度・顔の高さ 3m の端まで)。
        const float Radius = 4.34f, Low = -3.4f, High = 5.8f;

        // 撮る囲いと、その 2m 下(下の床に立つ人の頭が入る)までに、床・壁・屋根が無い。
        static bool Empty(PhysicsScene physics, Vector3 p) => physics.OverlapBox(
            p + Vector3.up * ((High + Low - 2f) / 2f), new Vector3(Radius, (High - Low + 2f) / 2f, Radius),
            new Collider[1], Quaternion.identity, ~0, QueryTriggerInteraction.Ignore) == 0;

        static bool Separate(Vector3 d) =>
            Mathf.Abs(d.y) >= 7.5f || d.x * d.x + d.z * d.z >= 9f * 9f;

        static IEnumerable<Vector3> Candidates(Vector3 start, float pitch, int count)
        {
            // まず自分の真上の3段。見る人から 50m 離れると、撮る人が代わりの姿で描かれるので、以降は周囲へ広げる。
            for (int ring = 0; ring <= Mathf.Max(3, count); ring++)
            for (int level = 0; level < 3; level++)
            for (int x = -ring; x <= ring; x++)
            {
                int z = ring - Mathf.Abs(x);
                yield return start + new Vector3(x * 10f, level * pitch, z * 10f);
                if (z != 0) yield return start + new Vector3(x * 10f, level * pitch, -z * 10f);
            }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
