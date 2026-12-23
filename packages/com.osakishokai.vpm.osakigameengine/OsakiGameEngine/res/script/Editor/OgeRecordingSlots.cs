using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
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
            float ceiling = units.Min(u => u.transform.position.y) - 10f;
            var used = new List<Vector3>();
            foreach (var u in units)
            {
                var r = u.GetComponent<AvatarRecorder>();
                if (!u.publicVariables.TryGetVariableValue(nameof(AvatarRecorder.farOffset), out Vector3 offset))
                    offset = Vector3.down * 10f;
                if (!u.publicVariables.TryGetVariableValue(nameof(AvatarRecorder.slotPitch), out float pitch))
                    pitch = 8f;
                Vector3 start = u.transform.position + (r ? r.farOffset : offset);
                start.y = Mathf.Min(start.y, ceiling);
                Vector3 center = Candidates(start, Mathf.Max(8f, r ? r.slotPitch : pitch), used.Count)
                    .First(p => used.All(q => Separate(p - q)));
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

        // 席・体・左右カメラ・Keep の全軌道は半径4.34m、上下 -2.53～+4.33m 以内。
        static bool Separate(Vector3 d) =>
            Mathf.Abs(d.y) >= 7.5f || d.x * d.x + d.z * d.z >= 9f * 9f;

        static IEnumerable<Vector3> Candidates(Vector3 start, float pitch, int count)
        {
            // まず自分の足元の5段。深くし続けると遠距離の代替表示になるため、以降は周囲へ広げる。
            for (int ring = 0; ring <= count; ring++)
            for (int level = 0; level < 5; level++)
            for (int x = -ring; x <= ring; x++)
            {
                int z = ring - Mathf.Abs(x);
                yield return start + new Vector3(x * 10f, -level * pitch, z * 10f);
                if (z != 0) yield return start + new Vector3(x * 10f, -level * pitch, -z * 10f);
            }
        }
    }
}
