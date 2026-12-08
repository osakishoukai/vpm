using UdonSharp;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.us
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DrinkPourer : UdonSharpBehaviour
    {
        [Tooltip("DrinkTable の飲み物の番号")]
        public int drinkId;
        [Tooltip("滴の色と材質を引く表(注ぐ物の番号から決める。滴の色はここでは決めない)")]
        public DrinkTable table;
        [Tooltip("滴が器に当たっている間に入る量(器いっぱい = 1 / 秒)")]
        public float rate = 0.8f;
        [Tooltip("2層の飲み物の上の層だけを注ぐ(ビールサーバーの泡)")]
        public bool topOnly;
        [Tooltip("空の器に注ぎ始めた時、角氷も一緒に入れる(酎ハイサーバー等。氷を入れられる器だけ)")]
        public bool ice;

        [System.NonSerialized] public float heat = -1f;

        private int painted = -2;

        private void Start()
        {
            // 器に入る量は各自の滴の当たりで決まる。見ていない人の所でも滴を動かす
            ParticleSystem ps = GetComponent<ParticleSystem>();
            if (ps != null) { var m = ps.main; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; }
            Paint(drinkId);
        }

        public void Paint(int id)
        {
            drinkId = id;
            if (painted == id || table == null || !table.Has(id)) return;
            painted = id;
            ParticleSystem ps = GetComponent<ParticleSystem>();
            if (ps != null) { var m = ps.main; m.startColor = table.PourColorOf(id); }
            ParticleSystemRenderer r = GetComponent<ParticleSystemRenderer>();
            Material mat = table.PourMaterialOf(id);
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        public float HeatOf()
        {
            if (heat >= 0f) return heat;
            return table != null && table.HotOf(drinkId) ? 1f : 0f;
        }
    }
}
