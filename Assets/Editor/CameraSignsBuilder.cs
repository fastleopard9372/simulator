using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.UI;

// Creates the first version of the camera signs as Assets/Resources/UI/CameraSigns.prefab.
// An existing prefab is never changed: edit it by hand, or delete it to get this version again.
internal static class CameraSignsBuilder
{
    public const string PrefabPath = "Assets/Resources/UI/CameraSigns.prefab";

    public static void CreateIfMissing()
    {
        if (File.Exists(PrefabPath)) return;
        GameObject root = new GameObject("CameraSigns");
        RectTransform area = root.AddComponent<RectTransform>();
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = area.offsetMax = Vector2.zero;
        CameraSigns signs = root.AddComponent<CameraSigns>();
        signs.values = UiParts.WithShadow(UiParts.Label(area, "Values", "ISO 100    1/1000    f/2.8    1.0x", UiParts.Top, 0f, 100f, 420f, 22f, 18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f)));
        RectTransform centre = UiParts.Area(area, "Centre", UiParts.Centre, 0f, 0f, 30f, 30f);
        Color tint = new Color(1f, 1f, 1f, 0.6f);
        UiParts.Picture(UiParts.Area(centre, "Left", UiParts.Left, 0f, 0f, 10f, 1.5f), null, tint, false);
        UiParts.Picture(UiParts.Area(centre, "Right", UiParts.Right, 0f, 0f, 10f, 1.5f), null, tint, false);
        UiParts.Picture(UiParts.Area(centre, "Top", UiParts.Top, 0f, 0f, 1.5f, 10f), null, tint, false);
        UiParts.Picture(UiParts.Area(centre, "Bottom", UiParts.Bottom, 0f, 0f, 1.5f, 10f), null, tint, false);
        signs.centre = centre.gameObject;
        signs.weakSignal = UiParts.WithShadow(UiParts.Label(area, "Weak signal", "WEAK VIDEO SIGNAL", UiParts.Top, 0f, 124f, 420f, 26f, 21, TextAnchor.MiddleCenter, new Color(1f, 0.30f, 0.26f))).gameObject;
        signs.weakSignal.SetActive(false);
        PrefabUtility.CreatePrefab(PrefabPath, root);
        Object.DestroyImmediate(root);
        Debug.Log("Created " + PrefabPath);
    }
}
