using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Building blocks for the game interface: areas, panels, labels, buttons and "< value >" selectors.
// x and y are always the distance from the given corner or edge, measured inwards.
internal static class UiParts
{
    public static readonly Color Orange = new Color(1f, 0.48f, 0.10f);
    public static readonly Color PanelColor = new Color(0.035f, 0.065f, 0.105f, 0.84f);
    public static readonly Color ButtonColor = new Color(0.14f, 0.20f, 0.28f, 0.95f);
    public static readonly Color LineColor = new Color(1f, 1f, 1f, 0.16f);
    public static readonly Color Muted = new Color(0.66f, 0.74f, 0.82f);
    public static readonly Color Dark = new Color(0.03f, 0.05f, 0.08f);

    public static readonly Vector2 TopLeft = new Vector2(0f, 1f), Top = new Vector2(0.5f, 1f), TopRight = new Vector2(1f, 1f);
    public static readonly Vector2 Left = new Vector2(0f, 0.5f), Centre = new Vector2(0.5f, 0.5f), Right = new Vector2(1f, 0.5f);
    public static readonly Vector2 BottomLeft = new Vector2(0f, 0f), Bottom = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);

    private const string SheetPath = "Assets/Textures/UI/GameUi.png";
    private const string FontPath = "Assets/Fonts/Rajdhani-SemiBold.ttf";
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static Font font;

    public static Font Font {
        get {
            if (font == null) font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new IOException("Missing interface font: " + FontPath);
            return font;
        }
    }

    public static Sprite Sprite(string name)
    {
        Sprite sprite;
        if (sprites.TryGetValue(name, out sprite) && sprite != null) return sprite;
        foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(SheetPath)) {
            sprite = item as Sprite;
            if (sprite != null) sprites[sprite.name] = sprite;
        }
        if (!sprites.TryGetValue(name, out sprite)) throw new IOException("Missing sprite " + name + " in " + SheetPath);
        return sprite;
    }

    // ---- areas and pictures ----

    public static GameObject Canvas(string name, int order)
    {
        GameObject root = new GameObject(name);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;        // never smaller than 1280 x 720, also on 4:3 and 16:10
        root.AddComponent<GraphicRaycaster>();
        return root;
    }

    public static RectTransform Area(Transform parent, string name, Vector2 corner, float x, float y, float width, float height)
    {
        RectTransform area = new GameObject(name).AddComponent<RectTransform>();
        area.SetParent(parent, false);
        area.anchorMin = area.anchorMax = area.pivot = corner;
        area.sizeDelta = new Vector2(width, height);
        area.anchoredPosition = new Vector2(corner.x > 0.75f ? -x : x, corner.y > 0.75f ? -y : y);
        return area;
    }

    // Covers its parent.
    public static RectTransform Fill(Transform parent, string name)
    {
        RectTransform area = new GameObject(name).AddComponent<RectTransform>();
        area.SetParent(parent, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = area.offsetMax = Vector2.zero;
        return area;
    }

    // touchable pictures stop clicks from reaching what is behind them.
    public static Image Picture(RectTransform area, string sprite, Color colour, bool touchable)
    {
        Image image = area.gameObject.AddComponent<Image>();
        if (sprite != null) image.sprite = Sprite(sprite);
        image.type = image.sprite != null && image.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        image.color = colour;
        image.raycastTarget = touchable;
        return image;
    }

    public static RectTransform Panel(Transform parent, string name, Vector2 corner, float x, float y, float width, float height)
    {
        RectTransform area = Area(parent, name, corner, x, y, width, height);
        Picture(area, "panel", PanelColor, true);
        Picture(Fill(area, "Frame"), "panel_line", LineColor, false);
        return area;
    }

    // Horizontal bar. Set fillAmount from 0 to 1.
    public static Image Bar(Transform parent, string name, Vector2 corner, float x, float y, float width, float height, Color colour)
    {
        RectTransform back = Area(parent, name, corner, x, y, width, height);
        Picture(back, null, new Color(1f, 1f, 1f, 0.16f), false);
        Image fill = Picture(Fill(back, "Fill"), "white", colour, false);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        return fill;
    }

    // Four rising bars for the signal of the remote control.
    public static void SignalBars(Transform parent, Image[] bars, float x, float y, Color colour)
    {
        for (int i = 0; i < bars.Length; i++)
            bars[i] = Picture(Area(parent, "Signal " + (i + 1), BottomLeft, x + i * 10f, y, 7f, 7f + i * 6f), null, colour, false);
    }

    // ---- texts ----

    public static Text Label(Transform parent, string name, string value, Vector2 corner, float x, float y,
        float width, float height, int size, TextAnchor alignment, Color colour)
    {
        Text text = Area(parent, name, corner, x, y, width, height).gameObject.AddComponent<Text>();
        text.font = Font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = colour;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    // Keeps text readable over the scene.
    public static Text WithShadow(Text text)
    {
        Shadow shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return text;
    }

    // ---- buttons ----

    public static Button Button(Transform parent, string name, Vector2 corner, float x, float y, float width, float height, Color colour)
    {
        RectTransform area = Area(parent, name, corner, x, y, width, height);
        Image image = Picture(area, "button", colour, true);
        Button button = area.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock tint = button.colors;
        tint.normalColor = new Color(0.9f, 0.9f, 0.9f);
        tint.highlightedColor = Color.white;
        tint.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        tint.fadeDuration = 0.06f;
        button.colors = tint;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        return button;
    }

    public static Button TextButton(Transform parent, string caption, Vector2 corner, float x, float y, float width, float height, int size, bool main)
    {
        Button button = Button(parent, caption, corner, x, y, width, height, main ? Orange : ButtonColor);
        Text text = Label(button.transform, "Caption", caption, Centre, 0f, 0f, width, height, size, TextAnchor.MiddleCenter, main ? Dark : Color.white);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return button;
    }

    public static Button IconButton(Transform parent, string name, string icon, Vector2 corner, float x, float y, float width, float height, float iconSize)
    {
        Button button = Button(parent, name, corner, x, y, width, height, PanelColor);
        Picture(Fill(button.transform, "Frame"), "button_line", LineColor, false);
        Picture(Area(button.transform, "Icon", Centre, 0f, 0f, iconSize, iconSize), icon, Color.white, false);
        return button;
    }

    public static void Click(Button button, UnityAction action) { UnityEventTools.AddPersistentListener(button.onClick, action); }
    public static void Click(Button button, UnityAction<int> action, int value) { UnityEventTools.AddIntPersistentListener(button.onClick, action, value); }

    // Puts the rows below each other. Rows that are switched off leave no gap.
    public static RectTransform Rows(Transform parent, string name, float x, float y, float width, float height, float gap)
    {
        RectTransform area = Area(parent, name, TopLeft, x, y, width, height);
        VerticalLayoutGroup list = area.gameObject.AddComponent<VerticalLayoutGroup>();
        list.childControlWidth = list.childControlHeight = false;
        list.childForceExpandWidth = list.childForceExpandHeight = false;
        list.spacing = gap;
        return area;
    }

    // One settings row: caption on the left, then "< value >". Returns the value text.
    public static Text Selector(Transform parent, string caption, float x, float y, float width, UnityAction<int> change)
    {
        RectTransform row = Area(parent, caption, TopLeft, x, y, width, 42f);
        Label(row, "Caption", caption, Left, 0f, 0f, 190f, 42f, 20, TextAnchor.MiddleLeft, Muted);
        float value = width - 190f - 96f;
        Button less = IconButton(row, "Previous", "left", Left, 190f, 0f, 48f, 42f, 24f);
        Button more = IconButton(row, "Next", "right", Right, 0f, 0f, 48f, 42f, 24f);
        Click(less, change, -1);
        Click(more, change, 1);
        return Label(row, "Value", "-", Left, 238f, 0f, value, 42f, 21, TextAnchor.MiddleCenter, Color.white);
    }
}
