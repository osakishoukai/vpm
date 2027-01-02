using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace com.osakishokai.osakigameengine.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AvrcLoading : UdonSharpBehaviour
    {
        public Renderer cover;
        public Camera panelCamera;
        public Renderer face; // ゲームの画面の写し。ロードの絵もその中にある。ここは目の前いっぱいに見せるだけ
        [Tooltip("入る前と戻った後だけ。撮影中は完全に不透明")]
        public float fadeTime = 0.16f;

        private Material veil;
        private float alpha;
        private bool showing;
        private RenderTexture film;

        public void _Open(Renderer screen)
        {
            var p = Networking.LocalPlayer;
            if (!Utilities.IsValid(p)) return;
            if (veil == null) veil = cover.material;

            showing = true;
            var lens = panelCamera.transform;
            float scale = Mathf.Max(0.001f, lens.lossyScale.y);
            panelCamera.orthographicSize = 0.45f * scale;
            panelCamera.nearClipPlane = 0.1f * scale;
            panelCamera.farClipPlane = 2f * scale;
            panelCamera.aspect = 16f / 9f;
            // カメラを全画面の板(OgeLens)と分ける訳: あちらは VR と近くで遊ぶスマホでは消され、台の前の釦の板も写る
            film = OgeBoardWindow._FilmOn(film, panelCamera, 0f);
            film.filterMode = FilterMode.Bilinear; // VR は目の画素と揃わない
            veil.SetTexture("_MainTex", film);
            face.GetComponent<MeshFilter>().sharedMesh = screen.GetComponent<MeshFilter>().sharedMesh;
            face.sharedMaterials = screen.sharedMaterials; // submesh ごとの材質の並びごと
            face.enabled = true;
            cover.enabled = true;
            Place();
        }

        public void _Close() { showing = false; }

        // 全部かぶったか。体を運ぶのは、この後
        public bool _Full() { return showing && alpha >= 1f; }

        // リスポーンの時の即時の消し(フェードを待たず、覆いを必ず外す)。
        public void _Reset()
        {
            showing = false;
            alpha = 0f;
            if (cover != null) cover.enabled = false;
            OgeBoardWindow._FilmOff(film, panelCamera);
        }

        private void OnDisable()
        {
            showing = false;
            alpha = 0f;
            if (cover != null) cover.enabled = false;
            OgeBoardWindow._FilmOff(film, panelCamera);
        }

        private void Place()
        {
            var head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            cover.transform.SetPositionAndRotation(head.position + head.rotation * Vector3.forward * .8f, head.rotation);
            veil.SetFloat("_Opacity", alpha * alpha * (3f - 2f * alpha));
        }

        public override void PostLateUpdate()
        {
            if (!showing && !cover.enabled) return;
            if (!Utilities.IsValid(Networking.LocalPlayer)) { OnDisable(); return; }
            alpha = Mathf.MoveTowards(alpha, showing ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(.01f, fadeTime));
            if (!showing && alpha <= 0f) { OnDisable(); return; }
            Place();
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
