using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Paints the stuffs (see Grain) and keeps them beside the wares, where the game finds them.
    static class GrainBuilder
    {
        const string At = "Assets/_Game/Resources/Grain.asset";

        [BridgeCommand("grain")]
        public static string Build()
        {
            var made = Grain.Make();
            var old = AssetDatabase.LoadAssetAtPath<Texture2DArray>(At);
            if (old != null) { EditorUtility.CopySerialized(made, old); Object.DestroyImmediate(made); AssetDatabase.SaveAssetIfDirty(old); }
            else AssetDatabase.CreateAsset(made, At);
            // A look at all of them, light above and lean below.
            var map = AssetDatabase.LoadAssetAtPath<Texture2DArray>(At);
            var sheet = new Texture2D(Grain.Size * 10, Grain.Size * 4, TextureFormat.RGB24, false, true);
            for (int i = 0; i < Grain.Count; i++)
            {
                var p = map.GetPixels(i);
                var a = new Color[p.Length]; var b = new Color[p.Length];
                for (int k = 0; k < p.Length; k++) { float l = p[k].b; a[k] = new Color(l, l, l); float lit = Mathf.Clamp01(0.5f + (p[k].r - 0.5f) * 0.9f + (p[k].g - 0.5f) * 0.9f) * l * 1.6f; b[k] = new Color(lit, lit, lit); }
                int y = i / 10 * 2 * Grain.Size;
                sheet.SetPixels(i % 10 * Grain.Size, y, Grain.Size, Grain.Size, a);
                sheet.SetPixels(i % 10 * Grain.Size, y + Grain.Size, Grain.Size, Grain.Size, b);
            }
            sheet.Apply();
            File.WriteAllBytes("Temp/ptk_grain.png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            return "saved " + At + " and Temp/ptk_grain.png";
        }
    }
}
