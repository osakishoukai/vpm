using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkTable : UdonSharpBehaviour
    {
        [Tooltip("名前(見分け用)")]
        public string[] names;
        [Tooltip("吸収 σ(RGB)")]
        public Vector3[] sigma;
        [Tooltip("にごり s")]
        public float[] scat;
        [Tooltip("壁の泡")]
        public float[] wall;
        [Tooltip("昇る泡(炭酸の強さ)")]
        public float[] space;

        [Tooltip("2層の飲み物の、沈む方の番号(無ければ -1)。瓶の番号で引く")]
        public int[] under;
        [Tooltip("1回の量のうち、沈む方へ入る割合")]
        public float[] underFrac;

        [Tooltip("温かい(器から湯気が立つ)")]
        public bool[] hot;

        [Tooltip("泡(ビールの上の層)。縁まで盛り、時間では減らない")]
        public bool[] foam;

        [Tooltip("液面の絵(カプチーノのハート)")]
        public bool[] art;

        [Tooltip("混ぜ入れる物(シロップ)。中身のある器へ注ぐと、液の番号を変えずに下の層へ溶ける")]
        public bool[] mixIn;

        [Tooltip("液面の絵の番号(0 = なし、1 = ラテアート、2 = コーンポタージュ、3 = コンソメ、4 = カプチーノ、5 = エスプレッソ、11 = 液の色で染めたラテアート)。空なら art(カプチーノ)= 1")]
        public int[] surf;
        public int SurfOf(int id) { return surf != null && id >= 0 && id < surf.Length ? surf[id] : (ArtOf(id) ? 1 : 0); }

        [Tooltip("注ぐ時の滴の色。アルファ 0 なら吸収 σ から作る(緑茶は σ のままだと滴が黄色に見える)")]
        public Color[] pour;
        public bool HasPourColor(int id) { return pour != null && id >= 0 && id < pour.Length && pour[id].a > 0f; }

        public Color PourColorOf(int id)
        {
            if (!Has(id)) return Color.white;
            if (HasPourColor(id)) return pour[id];
            int un = UnderOf(id);
            Color c = BodyColor(id);
            if (un >= 0 && Has(un) && underFrac != null && id < underFrac.Length) c = Color.Lerp(c, BodyColor(un), underFrac[id]);
            c.a = 1f;
            return c;
        }

        private Color BodyColor(int id)
        {
            Vector3 sg = sigma[id];
            float s = scat[id];
            float bg = 0.93f;
            float tr = Mathf.Exp(-(sg.x + s)), tg = Mathf.Exp(-(sg.y + s)), tb = Mathf.Exp(-(sg.z + s));
            float ar = s / Mathf.Max(sg.x + s, 1e-4f), ag = s / Mathf.Max(sg.y + s, 1e-4f), ab = s / Mathf.Max(sg.z + s, 1e-4f);
            return new Color(bg * tr + 0.85f * ar * (1f - tr), bg * tg + 0.85f * ag * (1f - tg), bg * tb + 0.85f * ab * (1f - tb), 1f);
        }

        public bool PourClear(int id)
        {
            if (!Has(id) || HasPourColor(id)) return false;
            if (UnderOf(id) >= 0) return false;
            Color c = BodyColor(id);
            return scat[id] <= 0.35f && Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 0.6f;
        }

        public Material PourMaterialOf(int id) { return PourClear(id) ? dropsAdd : dropsTint; }
        [Tooltip("滴の材質(足す光)。普通の飲み物")]
        public Material dropsAdd;
        [Tooltip("滴の材質(重ねて描く)。滴の色のある飲み物。足す光だと木の机の上で緑が黄色に見えた")]
        public Material dropsTint;

        public bool MixInOf(int id) { return mixIn != null && id >= 0 && id < mixIn.Length && mixIn[id]; }
        public bool ArtOf(int id) { return art != null && id >= 0 && id < art.Length && art[id]; }
        public bool FoamOf(int id) { return foam != null && id >= 0 && id < foam.Length && foam[id]; }
        public bool HotOf(int id) { return hot != null && id >= 0 && id < hot.Length && hot[id]; }
        public int UnderOf(int id) { return under != null && id >= 0 && id < under.Length ? under[id] : -1; }
        public int Count() { return sigma != null ? sigma.Length : 0; }
        public bool Has(int id) { return id >= 0 && sigma != null && id < sigma.Length; }
    }
}
