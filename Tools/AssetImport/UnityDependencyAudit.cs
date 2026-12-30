using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class UnityDependencyAudit
{
    public static void Run()
    {
        HashSet<string> found = new HashSet<string>();
        foreach (string path in AssetDatabase.GetAllAssetPaths()) {
            if (!path.StartsWith("Assets/") || Candidate(path) || path.EndsWith(".cs")) continue;
            foreach (string dependency in AssetDatabase.GetDependencies(path))
                if (Candidate(dependency)) found.Add(path + " -> " + dependency);
        }
        foreach (string entry in found) Debug.Log("RETAINED_DEP " + entry);
        Debug.Log("RETAINED_DEP_COUNT " + found.Count);
    }

    private static bool Candidate(string path)
    {
        string name = Path.GetFileName(path);
        if (path == "Assets/Scenes/Countryside.unity" || path == "Assets/Scenes/TrainingCenter.unity" ||
            path == "Assets/Prefabs/Environment/Gate.prefab" ||
            path == "Assets/Materials/Environment/CountryWater.mat" ||
            path.StartsWith("Assets/Models/Environment/Generated/Country") ||
            path == "Assets/Models/Environment/Generated/River.asset") return true;
        foreach (string prefix in new string[] { "D02", "D03", "D04", "A02", "A03" })
            if (name.StartsWith(prefix + "_") || name == prefix + ".asset") return true;
        return path.StartsWith("Assets/Materials/Environment/Country_") ||
            path.StartsWith("Assets/Materials/Environment/Training_") ||
            path.StartsWith("Assets/Textures/Environment/Country_") ||
            path.StartsWith("Assets/Textures/Environment/Training_");
    }
}
