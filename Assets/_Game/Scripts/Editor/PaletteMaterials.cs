using System.IO;
using ITWerkstatt.Art;
using UnityEditor;
using UnityEngine;

namespace ITWerkstatt.EditorTools
{
    /// <summary>
    /// Baut aus der Palette je Farbe ein URP-Material (P_<name>) und verknuepft
    /// alle Modelle in _Game/Art/Models mit diesen statt mit eingebetteten Kopien.
    /// </summary>
    public static class PaletteMaterials
    {
        const string MatDir = "Assets/_Game/Art/Materials";
        const string ModelDir = "Assets/_Game/Art/Models";

        [MenuItem("IT-Werkstatt/Materialien aus Palette erzeugen")]
        public static void Build()
        {
            Directory.CreateDirectory(MatDir);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var kv in Palette.Hex)
            {
                var path = $"{MatDir}/P_{kv.Key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = shader;
                mat.SetColor("_BaseColor", Palette.Get(kv.Key));
                mat.SetFloat("_Smoothness", 0.35f);
                mat.SetFloat("_Metallic", 0f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (m is not Material src) continue;
                    var target = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{src.name}.mat");
                    if (target != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(src), target);
                    else Debug.LogWarning($"Kein Palettenmaterial fuer {src.name} in {path}");
                }
                imp.SaveAndReimport();
            }
            Debug.Log("Palettenmaterialien erzeugt und Modelle verknuepft.");
        }
    }
}
