using UdonSharp;
using UnityEngine;
namespace com.osakishokai.osakigameengine.us
{
    // 作品の Panelの親。Port の親(OgePort)は、この口だけを呼ぶ
    public abstract class OgePanel : UdonSharpBehaviour
    {
        public virtual Color[] _Row(){return null;} // 絵の行。長さが画面の幅
        public virtual int _SoundPriority(int id){return 1;}
        public virtual float _SoundLevel(int id){return 1f;}
        public virtual void _Song(OgeDeck deck){}
        public virtual void _Rumble(OgeDeck deck){}
        // 絵の行の番号と、行を書く口(作品の Panel に依らない)
        // Web(ogeWriteExitState) と同じ状態番号 row[14] に出口情報を 1 か所から書く
        // ownerMenu: 1=持ち主のメニュー中(題・結果等) 0=遊び中/観戦 -1=空席の招待
        // <os_rows>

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
        public static void WriteMenuRows(Color[] row,int[] s,int dev,int hop,float cursorX,float cursorY){
            row[822]=new Color(s[0],s[1]&16777215,s[2],s[3]);
            row[823]=new Color(dev,hop,s[6],s[7]);
            row[824]=new Color(cursorX,cursorY,s[28],s[26]);
        }
        // </os_rows>
        public static void WriteExitState(Color[] row, float ownerMenu, bool bgm, bool se, int device, bool controller)
        {
            row[RowExit] = new Color(ownerMenu, bgm ? 1f : 0f, se ? 1f : 0f, OgeExit.DeviceStateCode(device, controller));
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
