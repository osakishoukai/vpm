using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;
using VRC.Udon;
using com.osakishokai.osakigameengine.us;

namespace com.osakishokai.osakigameengine.editor
{
    // 台の音源に VRCSpatialAudioSource(Gain 0)を付ける。無い音源に SDK が足す時の既定は Gain +10 dB で、
    // 作者が決めた大きさ(OgeLocalOptions の 2 本のスライド)より大きく鳴りうるため。作者が自分で付けた物は変えない。
    public sealed class OgeSpeakerGain : IProcessSceneWithReport
    {
        public int callbackOrder => -110;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var unit in root.GetComponentsInChildren<UdonBehaviour>(true))
            {
                if (!(unit.programSource is UdonSharp.UdonSharpProgramAsset a) || a.GetClass() != typeof(OgeDeck)) continue;
                foreach (var s in unit.GetComponentsInChildren<AudioSource>(true).Where(s => !s.GetComponent<VRCSpatialAudioSource>()))
                {
                    var v = s.gameObject.AddComponent<VRCSpatialAudioSource>();
                    v.Gain = 0;
                    v.EnableSpatialization = false;
                    v.UseAudioSourceVolumeCurve = true;
                    s.spatialize = false;
                }
            }
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
