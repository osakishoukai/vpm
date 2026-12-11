// 意図の印: 原則は置かない物(座る仕組み・体が当たる当たり判定・器具の無い灯り など)を、わざと置いた理由。
// 置いた時に、置く関数の必須の引数として書く(ぱん 2026-12-11「作成する関数の必須の引数にすればいいだけ」)。
// 開発の検査(world_lint)は、印の付いた物の、その検査の NG を出さずに「意図」として数える。
// IEditorOnly なので VRChat のビルドで消える(ワールドにも買い手のビルドにも残らない)。
using System;
using UnityEngine;
using VRC.SDKBase;

namespace com.osakishokai.vpm.build
{
    [AddComponentMenu("Osaki/Osaki Intent")]
    public sealed class OsakiIntent : MonoBehaviour, IEditorOnly
    {
        [Tooltip("外す検査の名前(world_lint の検査名。空白区切りで複数。例: station / collider_purpose tiny_collider / light_no_fixture)")]
        public string checks = "";

        [Tooltip("なぜ置くか(1行)")]
        public string reason = "";

        /// <summary>部品 T を付け、その部品の検査を外す印を理由つきで付ける。Collider → collider_purpose tiny_collider、
        /// VRCStation → station、Light → light_no_fixture。他の部品は Mark で検査名を名指しする。</summary>
        public static T Add<T>(GameObject go, string reason) where T : Component
        {
            var c = go.AddComponent<T>();
            Mark(go, ChecksOf(typeof(T)), reason);
            return c;
        }

        /// <summary>物に、検査 checks(空白区切り)を外す印を理由つきで付ける。同じ物に何度付けても1つにまとまる。</summary>
        public static OsakiIntent Mark(GameObject go, string checks, string reason)
        {
            if (go == null) throw new ArgumentNullException(nameof(go));
            if (string.IsNullOrWhiteSpace(checks)) throw new ArgumentException("外す検査の名前が要る", nameof(checks));
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("置く理由が要る(意図の無い物は置かない)", nameof(reason));
            var i = go.GetComponent<OsakiIntent>();
            if (i == null) i = go.AddComponent<OsakiIntent>();
            foreach (var c in checks.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (Array.IndexOf(i.checks.Split(' '), c) < 0) i.checks = (i.checks + " " + c).Trim();
            if (!i.reason.Contains(reason.Trim())) i.reason = string.IsNullOrEmpty(i.reason) ? reason.Trim() : i.reason + " / " + reason.Trim();
            return i;
        }

        static string ChecksOf(Type t)
        {
            if (typeof(Collider).IsAssignableFrom(t)) return "collider_purpose tiny_collider";
            if (typeof(Light).IsAssignableFrom(t)) return "light_no_fixture";
            if (t.Name == "VRCStation") return "station";
            throw new ArgumentException(t.Name + " の検査名が決まっていない。OsakiIntent.Mark(go, \"<検査名>\", reason) で付ける");
        }
    }
}
