namespace com.osakishokai.osakigameengine.us
{
    // パッチの置き場(Ozaq の OGEのレイヤー.md の、ただ 1 つの例外)。この 1 ファイルの外に、ゲーム名・商品の版・印で分ける処理を書かない
    // 下の「相手」の行は、門が、台帳の商品の版と印に突き合わせる。版は 1 つずつ書く(範囲・以上は無い)
    // 相手: OgeHitsuji 1.0.0 1.0.1 1.0.2 1.0.3 1.0.4
    // 直すわけ: 羊の大きさが端末で違う / 応援を受ける印が無い / 15 秒より前の応援は 15 秒で効かせる / 大行進の始まりを見る人に知らせる
    internal static class OgeUreta
    {
        public static void _SashiAtama(this OgeSync o,string trace,ref bool cheers,ref int memo)
        {
            if(!_Mine(trace))return;
            cheers=true;memo=0;
        }
        public static void _SashiOkuru(this OgeSync o,string trace,OgeRule g,ref int push)
        {
            if(!_Mine(trace))return;
            push=push&~100663312|((int)g.GetProgramVariable("fever")==479?16:0);
        }
        public static void _SashiOuen(this OgeSync o,string trace,int tick,ref bool landed,ref int memo)
        {
            if(!_Mine(trace))return;
            if(tick<900){if(landed){memo=1;landed=false;}return;}
            if(memo==1){landed=true;memo=0;}
        }
        public static void _SashiMiru(this OgeSync o,string trace,OgeRule g,int push)
        {
            if(!_Mine(trace))return;
            if((push&16)!=0&&(int)g.GetProgramVariable("fever")==0)g._Cheer();
        }
        public static void _SashiTen(this OgeSync o,string trace,OgeRule g,double score)
        {
            if(!_Mine(trace))return;
            if(g._OsScore()==score)return;
            g.SetProgramVariable("cm",(int)score*100);
            g.SendCustomEvent("_Size");
        }
        private static bool _Mine(string trace){return trace=="hitsuji 1cd1607cfe466f5da5024800abce480cbe5cd286 oge-base-180";}
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
