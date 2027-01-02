using UnityEngine;
using UdonSharp;
using VRC.SDKBase;

namespace com.osakishokai.osakigameengine.us
{
    // 出口の層(U#): VRC 固有の端末・入力・プラットフォーム判定を 1 か所に集約する。
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OgeExit : UdonSharpBehaviour
    {
        public const int InputOther = 0;
        public const int InputTouch = 1;
        public const int InputController = 2;
        public const int InputVive = 3;
        public const int InputOculus = 4;

        public static bool IsVr(VRCPlayerApi p)
        {
            // 理由: VRC の VR/デスクトップ判定を U# の出口層 1 か所に集約する
            return Utilities.IsValid(p) && p.IsUserInVR();
        }

        public static bool IsLocalVr()
        {
            return IsVr(Networking.LocalPlayer);
        }

        public static bool IsMobilePlatform()
        {
            // 理由: Android/iOS ビルド先判定を U# の出口層 1 か所に集約する
#if UNITY_ANDROID || UNITY_IOS
            return true;
#else
            return false;
#endif
        }

        // 理由: VRCInputMethod を出口非依存の整数コードに変換してコアへ渡す
        public static int InputCode(VRCInputMethod method)
        {
            // 理由: タッチ入力方式の判定を出口層に閉じ込める
            if (method == VRCInputMethod.Touch) return InputTouch;
            // 理由: ゲームパッド入力方式の判定を出口層に閉じ込める
            if (method == VRCInputMethod.Controller) return InputController;
            // 理由: Vive コントローラー種の判定を出口層に閉じ込める
            if (method == VRCInputMethod.Vive) return InputVive;
            // 理由: Oculus/Index/Pico コントローラー種の判定を出口層に閉じ込める
            if (method == VRCInputMethod.Oculus || method == VRCInputMethod.Index || method == VRCInputMethod.Pico) return InputOculus;
            return InputOther;
        }

        public static int LastInputCode()
        {
            return InputCode(VRC.SDKBase.InputManager.GetLastUsedInputMethod());
        }

        public static int DeviceKind(int inputCode, bool mobile, bool headset)
        {
            if (headset) return 1;
            return mobile && inputCode == InputTouch ? 2 : 0;
        }

        public static bool IsController(int device, int inputCode)
        {
            return device == 0 && inputCode == InputController;
        }

        // 記録に出す端末の名前
        public static string RumbleName(int device)
        {
            if (device == 1) return IsMobilePlatform() ? "Quest" : "PC VR";
            return IsMobilePlatform() ? "スマホ" : "PC";
        }

        public static int VrJumpIcon(int inputCode)
        {
            return inputCode == InputVive ? 6 : (inputCode == InputOculus ? 1 : 7);
        }

        // Web と共通の端末コード: -1=スマホ, 0=VR, 1=PC, 2=PC+パッド
        public static float DeviceStateCode(int device, bool controller)
        {
            if (device == 2) return -1f;
            if (device == 1) return 0f;
            return controller ? 2f : 1f;
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
