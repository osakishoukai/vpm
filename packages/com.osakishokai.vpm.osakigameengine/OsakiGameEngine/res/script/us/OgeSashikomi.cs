namespace com.osakishokai.osakigameengine.us
{
    // 本流の差し込み口。どのゲームでも同じに通り、ここでは何もしない。本流は返事で分かれない(値を返さない)
    // パッチの置き場(OgeUreta.cs)は、同じ名前をより狭い型(OgeSync)で置く。置き場が在れば C# がそちらを選び、消せば本流を変えずにここに戻る
    internal static class OgeSashikomi
    {
        public static void _SashiAtama(this object o,string trace,ref bool cheers,ref int memo){} // 回が替わった
        public static void _SashiOkuru(this object o,string trace,OgeRule g,ref int push){} // 遊ぶ人が、1 コマの知らせを作った
        public static void _SashiOuen(this object o,string trace,int tick,ref bool landed,ref int memo){} // 着いた応援を規則に起こす前
        public static void _SashiMiru(this object o,string trace,OgeRule g,int push){} // 見る人が、1 コマ進めた
        public static void _SashiTen(this object o,string trace,OgeRule g,double score){} // 見る人が、知らせの得点の所まで来た
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.12
