using VRC.SDKBase;

namespace com.osakishokai.osakigameengine.us
{
    // 台の出来事の記録。どの作品でも同じ物が、[OGE] rec S の 1 行になる。押しと種(回の記録)は OgeDeck の _Trace… が書き、ここは「その回の周りで何が起きたか」だけ。
    // 出るのは開発の版(OGE_DEBUG)だけで、売る版では 1 文字も組み立てない。遊ぶ人の名前・番号は受け取らない(口が無い)。毎コマは呼ばない。

    public static class OgeKiroku
    {
        // what = "作品 規則の版 OGE の版"(回の始まりの行と同じ字)。台が開いた時に 1 回
        public static void _Ban(string what,int device)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row("版",what+" "+OgeExit.RumbleName(device).Replace(" ","")+" 部屋="+VRCPlayerApi.GetPlayerCount());
        }
        // 席。mine = 自分の事か(人のことは「人」とだけ書く)。scene = その時の場面(0 題・2 遊び・3 結果)
        public static void _Seat(bool mine,bool down,int scene)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row(down?"座る":"降りる",(mine?"自分":"人")+" 場面="+scene);
        }
        // 自分の撮影が終わった。why = 撮れなかった訳(撮れたら空)
        public static void _Photo(bool ok,string why)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row("撮影",(ok?"撮れた":"撮れない")+(why==""?"":" "+why));
        }
        // 代役の絵になった訳。見ている端末でも出る
        public static void _Stand(string why)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row("代役",why);
        }
        // 前に遊んだ時の撮影。"番号: 訳" で渡されるので、番号を落とす
        public static void _Past(string line)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row("前の撮影",line.Substring(line.IndexOf(": ")+1).Trim());
        }

        // ---- 見る人 ----
        // k = 見る台ごとの控え(new int[4]): 0 遅れているか・1 一番遅れたコマ・2 便りが来た時刻(ms)・3 便りが一番あいた長さ(ms)
        // did = 始めから・途中から。seen = 何コマ目から見るか
        public static void _Look(int[] k,string did,int run,int seen,int got,int now)
        {
            if(!OsakiGameEngineLogger.On())return;
            k[0]=0;k[1]=0;k[2]=now;k[3]=0;
            _Row("見る",did+" 回="+run+" コマ="+seen+"/"+got);
        }
        // 便りが届くたびに呼ぶ。3 秒より遅れた時と、1 秒より近くへ戻った時だけ書く
        public static void _Heard(int[] k,int run,int seen,int got,int asks,int now)
        {
            if(!OsakiGameEngineLogger.On())return;
            int late=got-seen,gap=now-k[2];
            k[2]=now;
            if(late>k[1])k[1]=late;
            if(gap>k[3])k[3]=gap;
            if(k[0]==0&&late>180){k[0]=1;_Row("遅れ","回="+run+" コマ="+seen+"/"+got+" 頼み直し="+asks+" 便りの間="+gap);}
            else if(k[0]==1&&late<60){k[0]=0;_Row("追いついた","回="+run+" コマ="+seen+"/"+got+" 頼み直し="+asks+" 一番の遅れ="+k[1]);}
        }
        // 見終わり。did = 結果・抜けた。score = この端末に出ていた点(遊ぶ人から届いた点に合わせた後の値)
        public static void _Seen(int[] k,string did,int run,int seen,int got,int asks,double score)
        {
            if(!OsakiGameEngineLogger.On())return;
            _Row("見た",did+" 回="+run+" コマ="+seen+"/"+got+" 頼み直し="+asks+" 一番の遅れ="+k[1]+" 一番あいた便り="+k[3]+" 点="+score);
        }

        public static void _Row(string what,string rest)
        {
            OsakiGameEngineLogger.Warn("rec S "+what+" "+System.DateTime.Now.ToString("HH:mm:ss.f")+" "+rest);
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
