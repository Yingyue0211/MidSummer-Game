#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SevenFlowersMapScatter
{
    // ===== 数量(想多想少改这里) =====
    const int GrassCount   = 700;   // 草
    const int FlowerCount  = 350;   // 花
    const int BushCount    = 180;   // 灌木/蕨类
    const int TreeCount    = 130;   // 树
    const int RockCount    = 70;    // 石头(有石头模型才撒)
    const float MapRadius  = 42f;   // 地图半径, v2 地图约 90x90
    const float VillageRadius = 8f; // 中间村子留空的半径

    static readonly System.Random Rng = new System.Random(20261223);

    // 菜单
    [MenuItem("SevenFlowers/Build All Prefabs")]
    public static void BuildPrefabs()
    {
        var models = FindModels();
        if (models.Count == 0) { Debug.LogWarning("[SevenFlowers] Assets 里没找到模型"); return; }

        Directory.CreateDirectory("Assets/SevenFlowers/Prefabs");
        int made = 0;
        foreach (var model in models)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (inst == null) continue;
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            StripCamerasLights(inst);
            ApplyMaterial(inst, CategoryOf(model.name));
            string path = "Assets/SevenFlowers/Prefabs/" + model.name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, path);
            Object.DestroyImmediate(inst);
            made++;
        }
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Seven Flowers",
            made + " prefabs built in Assets/SevenFlowers/Prefabs.\n" +
            "包括你新加的 grass / plantfern / plantbush / plantflower 等全部模型。\n" +
            "下一步: SevenFlowers > Scatter Map (Zelda Style)", "OK");
    }

    [MenuItem("SevenFlowers/Scatter Map (Zelda Style)")]
    public static void Scatter()
    {
        var models = FindModels();
        var byCat = new Dictionary<string, List<GameObject>>();
        foreach (var m in models)
        {
            string c = CategoryOf(m.name);
            if (c == "prop" || c == "skip") continue; // 屋子桌子不乱撒, 手动摆
            if (!byCat.ContainsKey(c)) byCat[c] = new List<GameObject>();
            byCat[c].Add(m);
        }
        if (byCat.Count == 0) { Debug.LogWarning("[SevenFlowers] 没找到可撒的模型"); return; }

        ClearScatter(silent: true);
        var root = new GameObject("SevenFlowers_Scatter");
        Undo.RegisterCreatedObjectUndo(root, "Scatter Map");

        int total = 0;
        total += ScatterCategory(root, byCat, "grass",  GrassCount);
        total += ScatterCategory(root, byCat, "flower", FlowerCount);
        total += ScatterCategory(root, byCat, "bush",   BushCount);
        total += ScatterCategory(root, byCat, "tree",   TreeCount);
        total += ScatterCategory(root, byCat, "rock",   RockCount);

        EditorUtility.SetDirty(root);
        Debug.Log($"[SevenFlowers] 撒完, 一共 {total} 个。太密/太稀改脚本最上面的数字再跑一次。");
    }

    [MenuItem("SevenFlowers/Clear Scatter")]
    public static void ClearScatterMenu() => ClearScatter(silent: false);

    static void ClearScatter(bool silent)
    {
        var old = GameObject.Find("SevenFlowers_Scatter");
        if (old != null) Undo.DestroyObjectImmediate(old);
        else if (!silent) Debug.Log("[SevenFlowers] 没有可删的 Scatter");
    }

    //  撒 
    static int ScatterCategory(GameObject root, Dictionary<string, List<GameObject>> byCat, string cat, int count)
    {
        if (!byCat.TryGetValue(cat, out var list) || list.Count == 0) return 0;
        var parent = new GameObject(cat);
        parent.transform.SetParent(root.transform);

        int placed = 0, tries = 0;
        while (placed < count && tries < count * 20)
        {
            tries++;
            Vector3 pos = SamplePosition(cat);
            if (pos == Vector3.positiveInfinity) continue;

            var model = list[Rng.Next(list.Count)];
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            if (inst == null) continue;

            inst.transform.position = GroundSnap(pos);
            inst.transform.rotation = Quaternion.Euler(0f, (float)Rng.NextDouble() * 360f, 0f);
            float s = cat == "tree" ? Rand(0.9f, 1.7f) : Rand(0.75f, 1.4f);
            string mn = model.name.ToLowerInvariant();
            if (mn.Contains("grass")) s *= 2.5f;       // 你的草丛只有 0.3 高, 放大才看得见
            else if (mn.Contains("shrub")) s *= 1.3f;
            else if (mn.Contains("flower1") || mn.Contains("daisy")) s *= 1.4f;
            StripCamerasLights(inst);
            inst.transform.localScale = Vector3.one * s;
            ApplyMaterial(inst, cat);
            placed++;
        }
        return placed;
    }

    static Vector3 SamplePosition(string cat)
    {
        float angle = (float)Rng.NextDouble() * Mathf.PI * 2f;
        float r = VillageRadius + (float)Mathf.Sqrt((float)Rng.NextDouble()) * (MapRadius - VillageRadius);
        float x = Mathf.Cos(angle) * r;
        float z = Mathf.Sin(angle) * r;

        if (cat == "tree" && z < -6f && Rng.NextDouble() < 0.75) return Vector3.positiveInfinity; // 南边少种树
        if (cat == "flower" && z > 14f && Rng.NextDouble() < 0.7) return Vector3.positiveInfinity; // 花主要在南边
        if (Mathf.Abs(x) < 2.2f || Mathf.Abs(z) < 2.2f) return Vector3.positiveInfinity;           // 土路留空
        return new Vector3(x, 0f, z);
    }


    static Vector3 GroundSnap(Vector3 pos)
    {
        var origin = new Vector3(pos.x, 60f, pos.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 120f))
            return new Vector3(pos.x, hit.point.y - 0.05f, pos.z);
        return pos;
    }

    // 找模型 / 分类
    static List<GameObject> FindModels()
    {
        var result = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".fbx" && ext != ".blend" && ext != ".obj") continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null && CategoryOf(go.name) != "skip") result.Add(go);
        }
        return result;
    }

    static string CategoryOf(string name)
    {
        string n = name.ToLowerInvariant();
        if (n.StartsWith("seven-") || n.Contains("map") || n.Contains("terrain") || n.Contains("inputsystem") ||
            n.Contains("tutorial") || n.Contains("readme")) return "skip";
        if (n.Contains("pot") || n.Contains("garden")) return "prop"; // 盆栽摆屋边, 不撒野外
        if (n.Contains("grass") || n.Contains("weed")) return "grass";
        if (n.Contains("flower") || n.Contains("clover") || n.Contains("daisy") ||
            n.Contains("poppy") || n.Contains("dandelion")) return "flower";
        if (n.Contains("tree") || n.Contains("pine") || n.Contains("birch")) return "tree";
        if (n.Contains("bush") || n.Contains("shrub") || n.Contains("fern") ||
            n.Contains("plant") || n.Contains("garden")) return "bush";
        if (n.Contains("rock") || n.Contains("stone")) return "rock";
        if (n.Contains("prop") || n.Contains("cottage") || n.Contains("table") ||
            n.Contains("chair") || n.Contains("maypole") || n.Contains("fence")) return "prop";
        return "bush"; 
    }

    //  材质 
    static void ApplyMaterial(GameObject inst, string cat)
    {
        Material mat = GetMaterial(cat);
        if (mat == null) return;
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = mat;
    }

    static Material GetMaterial(string cat)
    {
        string shaderName = cat == "flower" ? "SevenFlowers/FlowerWind"
                          : cat == "grass"  ? "SevenFlowers/GrassWind"
                          : "SevenFlowers/VertexColor";
        string matName = cat == "flower" ? "FlowerWindMat"
                       : cat == "grass"  ? "GrassWindMat" : "VertexColorMat";
        string path = "Assets/SevenFlowers/Materials/" + matName + ".mat";

        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            var want = Shader.Find(shaderName);
            if (want != null && existing.shader != want) existing.shader = want;
            return existing;
        }

        var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return null;
        Directory.CreateDirectory("Assets/SevenFlowers/Materials");
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }


    static void StripCamerasLights(GameObject inst)
    {
        foreach (var c in inst.GetComponentsInChildren<Component>(true))
            if (c != null && c.GetType().Name.StartsWith("UniversalAdditional"))
                Object.DestroyImmediate(c);
        foreach (var cam in inst.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(cam);
        foreach (var li in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(li);
    }

    static float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
}
#endif
