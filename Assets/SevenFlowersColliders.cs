#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SevenFlowersColliders
{
    [MenuItem("SevenFlowers/Add Map Colliders")]
    public static void AddMapColliders()
    {
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string nm = r.gameObject.name;
            if (r.GetComponent<Collider>() != null) continue;
            if (nm == "Terrain" || nm == "CliffRocks" || nm == "Bridge" ||
                nm.Contains("Cottage") && nm.EndsWith("_Body"))
            {
                var mc = r.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                n++;
            }
            else if (nm.StartsWith("Tree_") || nm == "AncientTree" || nm.StartsWith("Fence") ||
                     nm.StartsWith("Rock") || nm.StartsWith("LanternPost") || nm.StartsWith("Barrel") ||
                     nm.StartsWith("Crate") || nm.StartsWith("Table") || nm.StartsWith("Bench"))
            {
                var bc = r.gameObject.AddComponent<BoxCollider>();
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) { bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size; }
                n++;
            }
            else if (nm.StartsWith("Maypole"))
            {
                var cc = r.gameObject.AddComponent<CapsuleCollider>();
                cc.radius = 0.25f; cc.height = 7f; cc.center = new Vector3(0, 0, 3.5f);
                n++;
            }
        }
        EditorUtility.DisplayDialog("SevenFlowers", n + " colliders added. Save with Cmd+S.", "OK");
    }
}
#endif
