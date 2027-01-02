using System.IO;
// 包みにすると、作る人の Editor(Assets/_Dev)とは別の組みになる。内輪の口は public にせず、そこにだけ見せる
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace com.osakishokai.osakigameengine.editor
{

    // VPM の包みで入れたプロジェクトでは、包みに在る物は包み、残り(音・見本の部屋)は Assets を返す。
    public static class OgeHome
    {
        public const string Assets="Assets/Osaki/OsakiGameEngine",TabletAssets="Assets/Osaki/OgeTablet",Package="com.osakishokai.vpm.osakigameengine";
        // 枠を付けた時に作る物の置き場。包みの中へは書けないので、いつも買った人の Assets の側(OgeFrame)
        public const string FrameMade="Assets/Osaki/OgeFrameMade";
        static string Real(string home,string rel)
        {
            string pack="Packages/"+Package+home.Substring(home.LastIndexOf('/'))+"/"+rel;
            return File.Exists(pack)||Directory.Exists(pack)?pack:home+"/"+rel;
        }
        public static string At(string rel){return Real(Assets,rel);}
        public static string Tablet(string rel){return Real(TabletAssets,rel);}
        // 土台のフォルダ。+ で道をつなぎ、文字列にする時に実物の場所が決まる
        public readonly struct Dir
        {
            readonly string rel;
            public Dir(string rel){this.rel=rel;}
            public static Dir operator+(Dir d,string more){return new Dir(d.rel+more);}
            public static implicit operator string(Dir d){return At(d.rel);}
            public override string ToString(){return At(rel);}
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.13
