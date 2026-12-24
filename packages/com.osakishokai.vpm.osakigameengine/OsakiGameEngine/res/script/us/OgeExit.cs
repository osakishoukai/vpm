using UnityEngine;
using UdonSharp;
using VRC.SDKBase;

namespace com.osakishokai.osakigameengine.us
{
    // 出口の層(U#): VRC 固有の端末・入力・プラットフォーム判定と、状態行 row[14] への書き込みを 1 か所に集約する。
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

        // 振動の強さの倍率(機種ごと。数は仮。実機で決める)
        public const float RumblePcVr = 1f;
        public const float RumbleQuest = 1f;
        public const float RumbleTouch = 1f;

        // 振動の出口はここ 1 か所。force・fine は 0〜100、side は -1 左・0 両方・1 右。本人の端末だけで揺れる(同期しない)。
        // スマホの本体が揺れるかは VRChat の文書に無い(実機待ち)ので、タッチの時も同じ口を通す
        // 返り値は PlayHapticEventInHand を呼んだ回数(記録用)
        public static int Rumble(int device, int side, int ms, int force, int fine)
        {
            VRCPlayerApi me = Networking.LocalPlayer;
            if (!Utilities.IsValid(me)) return 0;
            int calls = 0;
            float gain = device == 2 ? RumbleTouch : IsMobilePlatform() ? RumbleQuest : RumblePcVr;
            float amplitude = Mathf.Clamp01(force * .01f * gain);
            float hz = 40f + fine * 2.8f;
            if (OgePlay._RumbleHand(side, -1)) { me.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, ms * .001f, amplitude, hz); calls++; }
            if (OgePlay._RumbleHand(side, 1)) { me.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, ms * .001f, amplitude, hz); calls++; }
            return calls;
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

        // Web(web/exit.js) と共通の端末コード: -1=スマホ, 0=VR, 1=PC, 2=PC+パッド
        public static float DeviceStateCode(int device, bool controller)
        {
            if (device == 2) return -1f;
            if (device == 1) return 0f;
            return controller ? 2f : 1f;
        }

        // Web(ogeWriteExitState) と同じ状態番号 row[14] に出口情報を 1 か所から書く
        // ownerMenu: 1=持ち主のメニュー中(題・結果等) 0=遊び中/観戦 -1=空席の招待
        // <os_rows>
        // Generated from game/shelf/os_rows.json by os_rows.cjs. Do not edit by hand.
        public const int RowExit=14,RowExitEnd=14,RowExitRows=1,RowExitFloats=4;
        public const int RowLogo=15,RowLogoEnd=15,RowLogoRows=1,RowLogoFloats=4;
        public const int RowFx=748,RowFxEnd=776,RowFxRows=29,RowFxFloats=116,RowFxItems=749,RowFxWipe=775;
        public const int RowSpareFx=777,RowSpareFxEnd=784,RowSpareFxRows=8,RowSpareFxFloats=32;
        public const int RowCheer=785,RowCheerEnd=790,RowCheerRows=6,RowCheerFloats=24,RowCheerName=786;
        public const int RowLoading=791,RowLoadingEnd=791,RowLoadingRows=1,RowLoadingFloats=4;
        public const int RowSecret=792,RowSecretEnd=793,RowSecretRows=2,RowSecretFloats=8,RowSecretOn=793;
        public const int RowResult=818,RowResultEnd=821,RowResultRows=4,RowResultFloats=16;
        public const int RowMenu=822,RowMenuEnd=824,RowMenuRows=3,RowMenuFloats=12,RowMenuDevice=823,RowMenuCursor=824;
        public const int RowCredits=825,RowCreditsEnd=939,RowCreditsRows=115,RowCreditsFloats=460,RowCreditsGlyphs=837,RowCreditsInfo=938,RowCreditsHead=939;
        public const int RowPhoto=940,RowPhotoEnd=1021,RowPhotoRows=82,RowPhotoFloats=328,RowPhotoCard=941,RowPhotoNums=943,RowPhotoName=945,RowPhotoList=952;
        public const int RowSpare=1022,RowSpareEnd=1023,RowSpareRows=2,RowSpareFloats=8;
        public static void WriteMenuRows(Color[] row,int[] s,float cursorX,float cursorY){
            row[822]=new Color(s[0],s[1],s[2],s[3]);
            row[823]=new Color(s[4],s[5],s[6],s[7]);
            row[824]=new Color(cursorX,cursorY,s[28],s[26]);
        }
        // </os_rows>
        public static void WriteExitState(Color[] row, float ownerMenu, bool bgm, bool se, int device, bool controller)
        {
            row[RowExit] = new Color(ownerMenu, bgm ? 1f : 0f, se ? 1f : 0f, DeviceStateCode(device, controller));
        }
    }
}
