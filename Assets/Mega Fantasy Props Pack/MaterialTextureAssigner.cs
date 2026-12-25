using UnityEngine;
using UnityEditor;

public class MaterialTextureAssigner : EditorWindow
{
    [MenuItem("Tools/Auto Assign Base Maps")]
    static void AssignTextures()
    {
        string matPath = "Assets/Mega Fantasy Props Pack/Materials";
        string texPath = "Assets/Mega Fantasy Props Pack/Textures";

        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { matPath });

        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            string matName = mat.name;

            string[] texGuids = AssetDatabase.FindAssets(matName + " t:Texture2D", new[] { texPath });
            if (texGuids.Length > 0)
            {
                string texturePath = AssetDatabase.GUIDToAssetPath(texGuids[0]);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Done assigning textures!");
    }
}