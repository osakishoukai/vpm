
using UnityEditor;
using UnityEngine;

namespace com.osakishokai.vpm.drinkbase.editor
{
    [CustomEditor(typeof(IceDrinkRecipe))]
    public class IceDrinkRecipeEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var r = (IceDrinkRecipe)target;
            var p = r.ToPreset();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("見本(左ほど薄い所・右ほど厚い所)", EditorStyles.boldLabel);
            Swatch("上", p.Sigma, p.Scat);
            if (p.TwoLayer) Swatch("下", p.SigmaB, p.ScatB);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.Vector3Field("σ(自動)", p.Sigma);

            EditorGUILayout.Space();
            if (GUILayout.Button("シーンにグラスを1杯作る"))
            {
                var go = IceDrinkBuilder.Create(p, false);
                Undo.RegisterCreatedObjectUndo(go, "IceDrink");
                Selection.activeGameObject = go;
            }
        }

        static void Swatch(string label, Vector3 s, float scat)
        {
            var rect = EditorGUILayout.GetControlRect(false, 22);
            rect = EditorGUI.PrefixLabel(rect, new GUIContent(label));
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Lerp(0.25f, 2.5f, i / (n - 1f)) * IceDrinkRecipe.RefThickness;
                var l = new Color(Mathf.Exp(-s.x * d), Mathf.Exp(-s.y * d), Mathf.Exp(-s.z * d), 1f);
                l = Color.Lerp(l, Color.white, Mathf.Clamp01(scat * (1f - Mathf.Exp(-d))));
                var c = l.gamma; c.a = 1f;
                EditorGUI.DrawRect(new Rect(rect.x + rect.width * i / n, rect.y, rect.width / n + 1, rect.height), c);
            }
        }
    }
}
