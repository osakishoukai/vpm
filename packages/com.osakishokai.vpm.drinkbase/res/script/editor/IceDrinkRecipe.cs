

using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.editor
{
    [CreateAssetMenu(menuName = "IceDrink/飲み物のレシピ", fileName = "NewDrink", order = 0)]
    public class IceDrinkRecipe : ScriptableObject
    {
        [Tooltip("名前(英数字。グラス・瓶・マテリアルの名前になる)")]
        public string drinkName = "NewDrink";
        [Tooltip("並ぶ順(小さい順)")]
        public int order = 100;

        [Header("色(グラス1杯を横から見た色)")]
        public Color color = new Color(0.8f, 0.4f, 0.2f);
        [Tooltip("にごり(0 = 透き通る、大きいほど白っぽく光を返す。牛乳のように向こうが見えない物は 10 前後)")]
        [Range(0f, 15f)] public float cloudiness = 0.1f;

        [Header("二層(下と上で色を変える)")]
        public bool twoLayer;
        [Tooltip("下の層の色")]
        public Color bottomColor = new Color(0.6f, 0.05f, 0.1f);
        [Range(0f, 0.5f)] public float bottomCloudiness = 0.02f;
        [Tooltip("境目(底 = 0、液面 = 1)。この範囲で下の色から上の色へ移る")]
        [Range(0f, 1f)] public float layerLow = 0.32f;
        [Range(0f, 1f)] public float layerHigh = 0.48f;

        [Header("泡と氷")]
        [Tooltip("グラスの壁に付く泡")]
        [Range(0f, 1f)] public float wallBubbles = 0.5f;
        [Tooltip("液の中を昇る泡(炭酸の強さ)")]
        [Range(0f, 1f)] public float risingBubbles = 0.3f;
        public IceKind ice = IceKind.Cubes;
        [Tooltip("温かい飲み物(器から湯気が立つ)")]
        public bool hot;
        [Tooltip("2層の上の層は泡(ビール)。時間で下の層へ戻り、細かい泡の粒が見える")]
        public bool foamTop;
        [Tooltip("液面に絵(カプチーノのハート)")]
        public bool latteArt;
        [Tooltip("混ぜ入れる物(シロップ)。中身のある器へ注ぐと、液の番号を変えずに溶ける")]
        public bool mixIn;

        [Header("瓶")]
        [Tooltip("瓶に貼るラベルの絵(正方形がよい。正面に、絵の縦横比のまま貼る)")]
        public Texture2D label;
        [Tooltip("瓶の机に瓶を並べない(機械・ポット・ティーバッグなどから注ぐ飲み物)")]
        public bool noBottle;

        public const float RefThickness = 2f * IceDrinkBuilder.RL;

        public static Vector3 SigmaFromColor(Color c)
        {
            Color l = c.linear;
            float S(float v) => -Mathf.Log(Mathf.Clamp(v, 1e-5f, 1f)) / RefThickness;
            return new Vector3(S(l.r), S(l.g), S(l.b));
        }

        public static Color ColorFromSigma(Vector3 s)
        {
            var l = new Color(Mathf.Exp(-s.x * RefThickness), Mathf.Exp(-s.y * RefThickness), Mathf.Exp(-s.z * RefThickness), 1f);
            return l.gamma;
        }

        public DrinkPreset ToPreset() => new DrinkPreset
        {
            Name = string.IsNullOrEmpty(drinkName) ? name : drinkName,
            Sigma = SigmaFromColor(color), Scat = cloudiness,
            TwoLayer = twoLayer, SigmaB = SigmaFromColor(bottomColor), ScatB = bottomCloudiness,
            GradLo = Mathf.Min(layerLow, layerHigh), GradHi = Mathf.Max(layerLow, layerHigh),
            Wall = wallBubbles, Space = risingBubbles, Ice = ice, Label = label, Hot = hot, Foam = foamTop, Art = latteArt, MixIn = mixIn, NoBottle = noBottle,
        };

        public void FromPreset(DrinkPreset p)
        {
            drinkName = p.Name;
            color = ColorFromSigma(p.Sigma); cloudiness = p.Scat;
            twoLayer = p.TwoLayer;
            bottomColor = ColorFromSigma(p.TwoLayer ? p.SigmaB : p.Sigma); bottomCloudiness = p.TwoLayer ? p.ScatB : p.Scat;
            layerLow = p.GradLo; layerHigh = p.GradHi;
            wallBubbles = p.Wall; risingBubbles = p.Space; ice = p.Ice; hot = p.Hot; foamTop = p.Foam; latteArt = p.Art; mixIn = p.MixIn; noBottle = p.NoBottle;
        }
    }
}
