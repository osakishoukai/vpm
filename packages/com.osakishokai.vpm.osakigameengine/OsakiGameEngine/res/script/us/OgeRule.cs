using UdonSharp;
using UnityEngine;
namespace com.osakishokai.osakigameengine.us
{
    // ゲームの規則の親。Port の親(OgePort)は、この口と欄だけを使う。
    // 生成する側は、ここに在る口に override を付け、ここに在る欄は作品の側に出さない。口の形が違えば組みを止める。
    // 欄は、1 コマ・1 フレームに何度も読む OS の物だけ(欄の読みは、口を呼ぶより軽い)。値の入れ物は規則のコンポーネントに在り、どちらから読んでも同じ
    public abstract class OgeRule : UdonSharpBehaviour
    {
        [System.NonSerialized] public int tick;
        [System.NonSerialized] public int cmd;
        [System.NonSerialized] public double resultT;
        [System.NonSerialized] public int osKeys;
        [System.NonSerialized] public int sounds;
        [System.NonSerialized] public int[] sound=new int[8];
        [System.NonSerialized] public int[] seVol=new int[8];
        [System.NonSerialized] public int[] sePit=new int[8];
        [System.NonSerialized] public int rumK;
        [System.NonSerialized] public int jN;
        [System.NonSerialized] public int jSee;
        [System.NonSerialized] public int[] jWhat=new int[8];
        [System.NonSerialized] public Color[] packTo;

        // 遊び
        public virtual int _Mode(){return 0;}
        public virtual void _Begin(int seed,int help){}
        public virtual void _Title(){}
        public virtual void _Tick(int bits){}
        public virtual void _OsTick(){}
        public virtual void _Idle(double dt){}
        public virtual void _ResetFx(){}
        public virtual void _Cheer(){}
        public virtual void _OsHelp(int level){}
        public virtual int _OwnMask(){return 0;}
        public virtual int _PointNow(){return 0;}
        public virtual bool _Point(double x,double y,int act){return false;}
        public virtual void _JudgeDo(int what){}
        // 1 コマの口
        public virtual int _OsKoma(int[] s,int push,int point,int ray,int on,int row,int logs,int roll){return 0;}
        public virtual int _OsKomaTakes(int[] s,int uses){return 0;}
        // 絵・音・記録
        public virtual int _SignalRow(Color[] row){return 0;}
        public virtual void _PackInto(Color[] row,bool photo,bool pause){}
        public virtual int[] _PhotoStats(){return null;}
        // 始めの欄。_State… の 4 つは、売った版(ひつじ特急 1.0.4 まで)の規則が override を書いているので名前だけ残す。使わない
        public virtual double[] _StartGet(){return null;}
        public virtual void _StartSet(double[] v){}
        public virtual int _StateInts(){return 0;}
        public virtual int _StateReals(){return 0;}
        public virtual void _StateGet(int[] n,double[] s){}
        public virtual void _StateSet(int[] n,double[] s){}
        // 名前や型が作品で違う欄への橋
        public virtual double _OsPoint(){return 0;}          // 欄 score
        public virtual double _OsScore(){return 0;}          // 得点の欄(photoFields の 1 番目)
        public virtual void _OsScoreSet(double v){}
        public virtual void _OsStatsSet(int[] v){}           // 結果の数字(並びは _PhotoStats と同じ)
        public virtual float _OsRate(){return 1f;}           // 曲の速さ(sounds.rate)
        public virtual double _OsSongAt(){return -1;}        // 曲の位置合わせ(sounds.bgmFollow)
        public virtual double _OsGain(){return 1;}
        public virtual void _OsMask(int[] form){}            // 遊ぶ人の体の形
        public virtual void _OsFoot(float v){}
        public virtual void _OsLookFoot(float v){}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
