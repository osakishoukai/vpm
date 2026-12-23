using UdonSharp;

namespace com.osakishokai.osakigameengine.us
{
    // 盤型のゲームの口。中身は game/<ゲーム>.ts から board_build.cjs が書く(手で継がない)。
    // 出口(OgeBoard)はここだけを呼び、規則・配り・動きの中身を知らない。
    public abstract class OgeBoardGame : UdonSharpBehaviour
    {
        // 規則(判定役だけが _BoardTick を回す)
        public abstract void _BoardNew(int seed);
        public abstract int _BoardSeq();
        public abstract int _BoardTurn();
        public abstract void _BoardCpu(int mask);
        public abstract bool _BoardCan(int key);
        public abstract int _BoardBest();
        public abstract bool _BoardTick(int key);
        // 見せ方
        public abstract int _BoardPieces();
        public abstract void _BoardLay(int viewer,bool deal);
        public abstract void _BoardShow();
        public abstract bool _BoardDirty();
        // 配る写し・本人だけの封筒・引き継ぎ
        public abstract int _BoardSize();
        public abstract void _BoardSave(int[] v);
        public abstract void _BoardLoad(int[] v);
        public abstract void _BoardHand(int seat,int[] bits);
        public abstract bool _BoardOwn(int seat,int[] bits);
        public abstract void _BoardForget();
        public abstract void _BoardMend(int seed);
        // 押した物(駒の番号・札の key)を、判定役へ送る手の番号に直す。端末の中だけの切り替え(「リーチ」の後に牌を選ぶ、「戻る」など)なら、並べ直して -1 を返す
        public virtual int _BoardPress(int key){return key;}
        // 同時の問い(鳴き・ロンなど、番が 1 人でない所)。使うゲームだけが ts に書く。desk.ts の _Quiz… と組む
        public virtual bool _BoardAsking(){return false;}
        // 席 seat ができる事を何コマかに分けて調べる(重い判定)。済んだら true。問いの _BoardMight・_BoardAnswer は済んでから呼ぶ。
        // 自分の席の分は、番の間も問いの間も毎コマ呼び、待った後に済んだら 1 度並べ直す(押せる札が出る)
        public virtual bool _BoardThink(int seat){return true;}
        public virtual int _BoardMight(int seat){return 0;}
        public virtual int _BoardWorth(int seat,int key){return -1;}
        public virtual int _BoardAnswer(int seat){return -1;}
        public virtual void _BoardDecide(int[] keys){}
        // 問いの間合い(コマ)。k 0 = 最低これだけ待つ(答えられる人が居ない時も同じ長さにして、手の中を悟らせない)・1 = 締め切り(見送りになる)
        public virtual int _BoardAskTime(int k){return k==0?60:900;}
        // 手番の締め切り(コマ)。過ぎたら判定役が _BoardBest で代わりに打つ。0 = いつまでも待つ
        public virtual int _BoardTurnTime(){return 0;}
        // 今の手番になった時の音。席*1000+効果音の番号(席 8 = 真ん中)、-1 なら卓の既定の音。写し(_BoardSave)に入れておくと全員の卓で鳴る
        public virtual int _BoardCue(){return -1;}
        public virtual int[] _BoardCues(){return new int[0];}   // 使う効果音の番号(json の board.cues から board_build が書く)
        public virtual float _SoundLevel(int id){return 1f;}   // 音ごとの大きさ(json の sounds.levels から board_build が書く)
        public virtual string _TraceName(){return "";}   // 回の記録の頭(作品・版。board_build が書く)
        // 部品(shelf/board.ts)
        public abstract bool _TagAge();
        public abstract int _Pick(double ox,double oy,double oz,double dx,double dy,double dz,double pad);
        public abstract int _Near(double x,double y,double z,double reach);
        public abstract int _Reach(double ox,double oy,double oz,double dx,double dy,double dz);
        public abstract void _Pass(double x,double y,double z);
        public abstract void _HoldAt();
        public abstract void _Aim(int id);
        public abstract bool _Down(int id,double x,double y,double z);
        public abstract void _Carry(double x,double y,double z);
        public abstract void _Up(bool touch);
        public abstract int _TakePick();
        public abstract bool _FarTick(int seat,int seq);            // 運ぶ姿を今送るなら true(中身は _FarMsg の 4 つ)
        public abstract void _FarIn(int seat,int what,int x,int y,int z);
        public abstract int[] _FarMsg();
        public abstract void _World();
        public abstract void _Seats(int open,int mine);
        public abstract int _KeyOf(int id);
        public abstract int[] _TagInfo(int k);
        public abstract int _TagThick();
        public abstract int[] _Table();
        public abstract int[] _Tilt();
        public abstract int[] _Legal();
        public abstract int _HeldAt();
        public abstract int _AimAt();
        public abstract double _HitAt();
        public abstract UnityEngine.Vector3 _Half();
    }
}
