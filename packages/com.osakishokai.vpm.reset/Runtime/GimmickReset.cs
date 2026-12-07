// ギミックリセット。置くだけで、大崎商会の仕掛けを全部、定常状態(入った時の位置・状態)に戻す長押しのボタン。対象の登録は要らない。
// 戻すのは、公開メソッド _ToRest を持つ大崎商会(名前空間 com.osakishokai)の U#。ビルドと Play の時に場面から集める(GimmickResetSceneStep)。
//   _ToRest は全員の手元で 1 回ずつ呼ばれる。中で、自分が持ち主の物だけを戻す(人が持っている物も手から離す)。何が定常かは各 U# が知っている
//   LightPlayer(流れている曲)と HelloPen(書いた絵)は戻さない。_ToRest の無い古い商品には何も起きない
// 見た目の入った prefab は UdonTemplate の Assets/Osaki/Common/GimmickReset(白・銀・グレー・黒の 4 種)。
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace com.osakishokai.vpm.reset
{
    public enum ResetBy { Everyone, Master, Names }

    [UdonBehaviourSyncMode(BehaviourSyncMode.Any)]
    public class GimmickReset : UdonSharpBehaviour
    {
        [Tooltip("戻さない物(子も全部)。空でよい")]
        public GameObject[] exclude;
        [Tooltip("押せる人。Everyone=全員 / Master=マスターだけ / Names=names に書いた人だけ")]
        public ResetBy who = ResetBy.Everyone;
        [Tooltip("Names: 押せる人の VRChat の表示名")]
        public string[] names;
        [Tooltip("押し続ける秒数")]
        public float seconds = 1.5f;

        [Header("見た目")]
        [Tooltip("押している間に沈むボタン(この物の +Z へ)")]
        public Transform button;
        public float depth = 0.003f;
        [Tooltip("押している間だけ出る輪(押している人にだけ見える)")]
        public GameObject gauge;
        public UnityEngine.UI.Image fill;

        [HideInInspector] public UdonSharpBehaviour[] targets;

        private bool pressing;
        private float pressAt, doneAt = -10f;
        private Vector3 home, gaugeScale;
        private int next = -1;

        void Start()
        {
            if (button != null) home = button.localPosition;
            if (gauge != null) { gaugeScale = gauge.transform.localScale; gauge.SetActive(false); }
            _Who();
        }

        private bool Allowed(VRCPlayerApi p)
        {
            if (!Utilities.IsValid(p)) return false;
            if (who == ResetBy.Master) return p.isMaster;
            return who == ResetBy.Everyone || (names != null && System.Array.IndexOf(names, p.displayName) >= 0);
        }

        /// <summary>押せない人には Interact を出さない(who・names を変えたら呼ぶ)</summary>
        public void _Who() { DisableInteractive = !Allowed(Networking.LocalPlayer); }

        public override void OnMasterTransferred(VRCPlayerApi newMaster) { _Who(); }

        public override void Interact()
        {
            if (pressing || !Allowed(Networking.LocalPlayer)) return;
            pressing = true;
            pressAt = Time.time;
            _PressTick();
        }

        public override void InputUse(bool value, UdonInputEventArgs args) { if (!value) pressing = false; }

        public void _PressTick()
        {
            float k = (Time.time - pressAt) / Mathf.Max(0.1f, seconds);
            if (pressing && k >= 1f) { pressing = false; _Reset(); }
            if (button != null) button.localPosition = home + (pressing ? Vector3.forward * depth : Vector3.zero);
            if (gauge != null) gauge.SetActive(pressing);
            if (!pressing) return;
            if (fill != null) fill.fillAmount = k;
            VRCPlayerApi me = Networking.LocalPlayer;
            if (gauge != null && me != null)
            {
                // ボタンと目を結ぶ線の上に置いて目の方を向け(どこから見てもボタンを囲む)、離れていても見える大きさに
                Vector3 c = button != null ? button.position : transform.position;
                Vector3 d = c - me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                float big = Mathf.Max(1f, d.magnitude / 0.7f);
                if (d.magnitude > 0.1f) gauge.transform.SetPositionAndRotation(c - d.normalized * (0.04f * big), Quaternion.LookRotation(d, Vector3.up));
                gauge.transform.localScale = gaugeScale * big;
            }
            SendCustomEventDelayedFrames(nameof(_PressTick), 1);
        }

        /// <summary>全員で定常状態に戻す(押せる人の手元で呼ぶ)</summary>
        public void _Reset() { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(DoReset)); }

        [NetworkCallable(2)]
        public void DoReset()
        {
            if (!Allowed(NetworkCalling.CallingPlayer) || Time.time - doneAt < 2f || next >= 0) return;
            doneAt = Time.time;
            next = 0;
            _ResetTick();
        }

        // 一度に送りすぎないよう、1 フレームに 5 つずつ
        public void _ResetTick()
        {
            for (int i = 0; i < 5 && targets != null && next < targets.Length; i++, next++)
                if (targets[next] != null) targets[next].SendCustomEvent("_ToRest");
            if (targets == null || next >= targets.Length) { next = -1; return; }
            SendCustomEventDelayedFrames(nameof(_ResetTick), 1);
        }
    }
}
