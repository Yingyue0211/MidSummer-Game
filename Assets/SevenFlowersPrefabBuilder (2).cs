// Seven Flowers - one-click Prefab builder
// Menu: SevenFlowers > Build All Prefabs
// Finds every flower/cluster/vegetation .fbx in the project, creates the wind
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
        { "veg-weeds", 0.5f },
        { "veg-shrub", 1.1f },
        { "veg-pine-short", 2.5f },
        { "veg-pine-tall", 4.5f },
        { "veg-tree-medium", 3.2f },
        { "veg-tree-tall", 5.0f },
    };
    const float HeroBendHeight = 1.75f;
    const float ClusterBendHeight = 0.9f;

    // Wind Strength per model: trees/shrub barely move, flowers sway
    static readonly Dictionary<string, float> WindStrengths = new Dictionary<string, float>
    {
        { "veg-weeds", 0.10f },
        { "veg-shrub", 0.03f },
        { "veg-pine-short", 0.025f },
        { "veg-pine-tall", 0.02f },
        { "veg-tree-medium", 0.03f },
        { "veg-tree-tall", 0.025f },
    };
    const float FlowerWindStrength = 0.08f;
    const float GrassWindStrength = 0.12f;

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
            bool isCluster = name.StartsWith("common-") || name.StartsWith("veg-");
            if (!isHero && !isCluster) continue;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) { skipped.Add(name); continue; }

            bool isGrass = name.Contains("grass") || name.Contains("weeds");
            float bend = BendHeights.TryGetValue(name, out float b)
                ? b
                : (isCluster ? ClusterBendHeight : HeroBendHeight);

            float strength = WindStrengths.TryGetValue(name, out float s)
                ? s
                : (isGrass ? GrassWindStrength : FlowerWindStrength);

            // unique material per bend+strength so weeds (0.5) and the
            // grass tuft (0.9) never overwrite each other's settings
            string matKey = (isGrass ? "grass" : "flower")
                + bend.ToString("0.00") + "_" + strength.ToString("0.000");
            if (!materials.TryGetValue(matKey, out Material mat))
            {
                mat = LoadOrCreateMaterial(
                    isGrass ? grassShader : flowerShader,
                    (isGrass ? "GrassWind_" : "FlowerWind_")
                        + bend.ToString("0.00") + "_" + strength.ToString("0.000"),
                    bend, strength);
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
            msg = "No flower models found. Put the flower-*.fbx, common-*.fbx " +
                  "and veg-*.fbx files in Assets first, then run this again.";
        EditorUtility.DisplayDialog("Seven Flowers", msg, "OK");
    }

    static Material LoadOrCreateMaterial(Shader shader, string name,
        float bendHeight, float windStrength)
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
        if (mat.HasProperty("_WindStrength"))
            mat.SetFloat("_WindStrength", windStrength);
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
