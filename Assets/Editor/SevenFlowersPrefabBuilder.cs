// Seven Flowers - one-click Prefab builder
// Menu: SevenFlowers > Build All Prefabs
// Finds every flower/cluster .fbx in the project, creates the wind
// materials, applies them, and saves a ready-to-use Prefab for each.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SevenFlowersPrefabBuilder
{
    const string Root = "Assets/SevenFlowers";
    const string PrefabFolder = Root + "/Prefabs";
    const string MaterialFolder = Root + "/Materials";

    // Bend Height per model (matches each flower's real height)
    static readonly Dictionary<string, float> BendHeights = new Dictionary<string, float>
    {
        { "flower-fireweed", 2.3f },
        { "flower-cornflower", 2.0f },
    };
    const float HeroBendHeight = 1.75f;
    const float ClusterBendHeight = 0.9f;

    [MenuItem("SevenFlowers/Build All Prefabs")]
    public static void BuildAll()
    {
        EnsureFolder(Root);
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        Shader flowerShader = Shader.Find("SevenFlowers/FlowerWind");
        Shader grassShader = Shader.Find("SevenFlowers/GrassWind");
        if (flowerShader == null || grassShader == null)
        {
            EditorUtility.DisplayDialog("Seven Flowers",
                "Shader not found. Put FlowerWind.shader and GrassWind.shader " +
                "in Assets first, wait for Unity to compile, then run this again.",
                "OK");
            return;
        }

        // one material per bend-height group, reused across prefabs
        var materials = new Dictionary<string, Material>();

        string[] guids = AssetDatabase.FindAssets("t:Model");
        int built = 0;
        var skipped = new List<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);
            bool isHero = name.StartsWith("flower-");
            bool isCluster = name.StartsWith("common-");
            if (!isHero && !isCluster) continue;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) { skipped.Add(name); continue; }

            bool isGrass = name.Contains("grass");
            float bend = BendHeights.TryGetValue(name, out float b)
                ? b
                : (isCluster ? ClusterBendHeight : HeroBendHeight);

            string matKey = (isGrass ? "grass" : "flower") + bend.ToString("0.00");
            if (!materials.TryGetValue(matKey, out Material mat))
            {
                mat = LoadOrCreateMaterial(
                    isGrass ? grassShader : flowerShader,
                    isGrass ? "GrassWind" : "FlowerWind_" + bend.ToString("0.00"),
                    bend);
                materials[matKey] = mat;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                renderer.sharedMaterials = mats;
            }

            string prefabPath = PrefabFolder + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
            built++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = built + " prefabs built in " + PrefabFolder +
                     ".\nDrag them into the scene - colours and wind sway are already on.";
        if (skipped.Count > 0)
            msg += "\nSkipped (could not load): " + string.Join(", ", skipped);
        if (built == 0)
            msg = "No flower models found. Put the flower-*.fbx and common-*.fbx " +
                  "files in Assets first, then run this again.";
        EditorUtility.DisplayDialog("Seven Flowers", msg, "OK");
    }

    static Material LoadOrCreateMaterial(Shader shader, string name, float bendHeight)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        if (mat.HasProperty("_BendHeight"))
            mat.SetFloat("_BendHeight", bendHeight);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
