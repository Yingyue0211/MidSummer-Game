#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SevenFlowersMapColor
{
    [MenuItem("SevenFlowers/Apply Map Materials")]
    public static void ApplyMapMaterials()
    {
        Directory.CreateDirectory("Assets/SevenFlowers/Materials");
        var vertex = GetMaterial("VertexColorMat", "SevenFlowers/VertexColor");
        var flower = GetMaterial("FlowerWindMat", "SevenFlowers/FlowerWind");
        var grass  = GetMaterial("GrassWindMat",  "SevenFlowers/GrassWind");
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string nm = r.gameObject.name;
            Material m = vertex;
            if (nm.Contains("Grass") || nm.Contains("Wheat")) m = grass;
            else if (nm.StartsWith("Buttercup") || nm.StartsWith("Cornflower") || nm.StartsWith("Fireweed") ||
                     nm.StartsWith("Harebell") || nm.StartsWith("OxeyeDaisy") || nm.StartsWith("RedClover") ||
                     nm.StartsWith("WoodAnemone") || nm.StartsWith("ChloeDaisy") || nm.Contains("Wildflower")) m = flower;
            r.sharedMaterial = m; n++;
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("SevenFlowers", n + " objects coloured. Save with Cmd+S.", "OK");
    }

    static Material GetMaterial(string name, string shaderName)
    {
        string path = "Assets/SevenFlowers/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find(shaderName);
        if (existing != null && shader != null && existing.shader == shader) return existing;
        if (existing != null) AssetDatabase.DeleteAsset(path);
        var mat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
#endif
