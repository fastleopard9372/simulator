using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UAVSimulator.WorldSystem;

// Takes trees out of city blocks: fewer trees make the program faster.
// Select block prefabs in Assets/World/Blocks first. Buildings, cars and hedges are not changed.
public static class WorldTrees
{
    private const float Stays = 0.7f;           // share of the trees and bushes that stays, every time the menu is used

    [MenuItem("UAV Simulator/World/Thin Out Trees In Selected Blocks", true)]
    private static bool Possible() { return Selected().Count > 0 && !EditorApplication.isPlaying; }

    [MenuItem("UAV Simulator/World/Thin Out Trees In Selected Blocks")]
    private static void ThinOut()
    {
        List<GameObject> blocks = Selected();
        if (!EditorUtility.DisplayDialog("Thin out trees", "This takes about " + Mathf.RoundToInt((1f - Stays) * 100f) + " of 100 trees and bushes out of " + blocks.Count + " block prefabs. It cannot be undone.", "Take out", "Cancel")) return;
        int gone = 0;
        foreach (GameObject block in blocks) gone += ThinOut(block, Stays);
        AssetDatabase.SaveAssets();
        Debug.Log(gone + " trees and bushes were taken out. Now choose UAV Simulator > World > Bake Blocks.");
    }

    private static List<GameObject> Selected()
    {
        List<GameObject> blocks = new List<GameObject>();
        foreach (GameObject item in Selection.gameObjects)
            if (item.GetComponent<WorldBlockPlan>() != null && AssetDatabase.GetAssetPath(item).EndsWith(".prefab")) blocks.Add(item);
        return blocks;
    }

    // Returns how many were taken out.
    public static int ThinOut(GameObject prefab, float share)
    {
        GameObject block = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        int gone = ThinOut(block.transform, "Tree", share) + ThinOut(block.transform, "Bush", share);
        if (gone > 0) PrefabUtility.ReplacePrefab(block, prefab, ReplacePrefabOptions.ConnectToPrefab);
        Object.DestroyImmediate(block);
        return gone;
    }

    // Always takes out the one that stands closest to another one, so the rest is even.
    private static int ThinOut(Transform block, string model, float share)
    {
        List<Transform> trees = new List<Transform>();
        foreach (MeshFilter filter in block.GetComponentsInChildren<MeshFilter>(true))
            if (filter.sharedMesh != null && filter.sharedMesh.name.StartsWith(model)) trees.Add(filter.transform);
        int before = trees.Count, wanted = Mathf.RoundToInt(before * share);
        while (trees.Count > wanted) {
            int closest = 0; float least = float.MaxValue;
            for (int i = 0; i < trees.Count; i++)
                for (int k = 0; k < i; k++) {
                    float way = (trees[i].position - trees[k].position).sqrMagnitude;
                    if (way < least) { least = way; closest = trees[i].localScale.y < trees[k].localScale.y ? i : k; }
                }
            Object.DestroyImmediate(trees[closest].gameObject);
            trees.RemoveAt(closest);
        }
        return before - trees.Count;
    }
}
