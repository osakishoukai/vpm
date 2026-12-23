using System.IO;
namespace com.osakishokai.osakigameengine.editor
{
    // 土台の置き場。道具の側の正は .dev/tools/oge/base_home.json(同じ値かは home_test.cjs が見る)。
    // VPM の包みで入れたプロジェクトでは、包みに在る物は包み、残り(音・見本の部屋)は Assets を返す。
    public static class OgeHome
    {
        public const string Assets="Assets/Osaki/OsakiGameEngine",TabletAssets="Assets/Osaki/OgeTablet",Package="com.osakishokai.vpm.osakigameengine";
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
