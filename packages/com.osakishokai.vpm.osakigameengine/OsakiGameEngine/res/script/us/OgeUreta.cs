namespace com.osakishokai.osakigameengine.us
{
    // 発売済みのゲームの専用処理(芯 5 章の、ただ 1 つの例外)。いまはひつじ特急 1.0.4 の 1 つだけ。ほかの作品からは使えない。
    // 直すわけ: 見る人の羊の大きさは自分の端末で育つので、当たりの小さな違いから、遊ぶ人と何倍も違う大きさになる回が在る。
    //   応援が届いても大行進が始まらない(売った物に、応援を受ける印 cheers が立っていない)ので、立てる。
    //   羊が小さいうちに大行進が始まると点滅が増えるので、始まって 15 秒より前の応援は、15 秒になったら効かせる。
    //   応援でない大行進も端末ごとの当たりで始まり、見る人だけ遅れる回が在るので、始まったコマを知らせる。
    // このファイルと、呼ぶ 5 か所(OgeSync.StepWatch 2・OgeSync.SyncClear・OgeSync.Record 2)を消せば、この専用処理だけが消える
    internal static class OgeUreta
    {
        // 相手は、いま売っている zip の中の印(名前・規則の中身・土台の版)が丸ごと同じ物だけ。組み直した物・次の版には当たらない
        // 見る人の羊の大きさを、遊ぶ人の得点に合わせる(体高 cm = 得点 × 100)。得点が合っている間は触らない
        public static void _Step(string trace,OgeRule g,double score)
        {
            if(!_Mine(trace)||g._OsScore()==score)return;
            g.SetProgramVariable("cm",(int)score*100);
            g.SendCustomEvent("_Size");
        }
        // 応援を受ける作品か。遊ぶ人も見る人も、回の始まりに聞く
        public static bool _Cheers(string trace,bool cheers){return cheers||_Mine(trace);}
        // 届いた応援を、いま効かせてよいか。遊ぶ人だけが聞く。見る人へは、効いたコマで印が届く
        public static bool _Ready(string trace,int tick){return tick>=900||!_Mine(trace);}
        // 大行進の始まりの印は、押しの 16(このゲームは使わない。A と B の別も一緒に外す)。遊ぶ人: 始まったコマ(残り 479)の押しに付ける
        public static int _Tell(string trace,OgeRule g,int push){return _Mine(trace)?push&~100663312|((int)g.GetProgramVariable("fever")==479?16:0):push;}
        // 見る人: 印の付いたコマを回した後に、始まっていなければ始める。もう始まっていれば何もしない
        public static void _Hear(string trace,OgeRule g,int push)
        {
            if(_Mine(trace)&&(push&16)!=0&&(int)g.GetProgramVariable("fever")==0)g._Cheer();
        }
        private static bool _Mine(string trace){return trace=="hitsuji 1cd1607cfe466f5da5024800abce480cbe5cd286 oge-base-180";}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.4
