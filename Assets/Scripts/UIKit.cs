using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Small helper for building the menus in code, so every screen shares the same style.
public static class UIKit
{
    public static readonly Color PanelColor = new Color(0.03f, 0.03f, 0.08f, 0.88f);
    public static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.08f);
    public static readonly Color TextColor = new Color(0.92f, 0.95f, 1f);
    public static readonly Color DimText = new Color(0.6f, 0.65f, 0.78f);

    public static Canvas CreateCanvas(string name, int sortOrder)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    // Places a RectTransform relative to an anchor point (0..1 on each axis).
    public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(GameObject go, Transform parent)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align, Color color)
    {
        GameObject go = new GameObject("Text");
        Place(go, parent, anchor, position, box);
        Text t = go.AddComponent<Text>();
        t.font = GameAssets.UIFont;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Soft colored glow behind text.
    public static void AddGlow(Text t, Color color, float distance)
    {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(color.r, color.g, color.b, 0.35f);
        o.effectDistance = new Vector2(distance, distance);
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.6f);
        s.effectDistance = new Vector2(3f, -3f);
    }

    public static Image Panel(Transform parent, Color color)
    {
        GameObject go = new GameObject("Panel");
        Stretch(go, parent);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Image Box(Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject("Box");
        Place(go, parent, anchor, position, size);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Button Button(Transform parent, string label, Vector2 position, Vector2 size, UnityAction onClick)
    {
        GameObject go = new GameObject("Button_" + label);
        Place(go, parent, new Vector2(0.5f, 0.5f), position, size);
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.16f, 0.32f, 0.85f);

        Button b = go.AddComponent<Button>();
        ColorBlock colors = b.colors;
        colors.normalColor = new Color(0.4f, 0.4f, 0.4f, 1f);
        colors.highlightedColor = new Color(1.6f, 1.6f, 1.8f, 1f);
        colors.selectedColor = new Color(1.6f, 1.6f, 1.8f, 1f);
        colors.pressedColor = new Color(2.2f, 2.2f, 2.4f, 1f);
        colors.colorMultiplier = 1.5f;
        colors.fadeDuration = 0.08f;
        b.colors = colors;
        b.targetGraphic = bg;

        // Thin bright line along the bottom edge
        Image line = Box(go.transform, new Color(1f, 1f, 1f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(size.x, 2f));
        line.raycastTarget = false;

        Text t = Label(go.transform, label, 34, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, TextColor);
        t.fontStyle = FontStyle.Bold;

        go.AddComponent<ButtonJuice>();
        b.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            onClick();
        });
        return b;
    }

    public static Slider Slider(Transform parent, string label, Vector2 position, float value, UnityAction<float> onChange)
    {
        GameObject row = new GameObject("Slider_" + label);
        Place(row, parent, new Vector2(0.5f, 0.5f), position, new Vector2(700f, 60f));

        Label(row.transform, label, 30, new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(220f, 60f), TextAnchor.MiddleLeft, TextColor);

        GameObject sliderGo = new GameObject("Slider");
        Place(sliderGo, row.transform, new Vector2(1f, 0.5f), new Vector2(-220f, 0f), new Vector2(420f, 24f));
        Slider s = sliderGo.AddComponent<Slider>();

        Image bg = Box(sliderGo.transform, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 10f));

        GameObject fillArea = new GameObject("FillArea");
        RectTransform fa = Stretch(fillArea, sliderGo.transform);
        fa.offsetMin = new Vector2(0f, 7f);
        fa.offsetMax = new Vector2(0f, -7f);
        GameObject fill = new GameObject("Fill");
        RectTransform fillRt = Stretch(fill, fillArea.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.45f, 0.75f, 1f);
        fillImg.raycastTarget = false;

        GameObject handleArea = new GameObject("HandleArea");
        Stretch(handleArea, sliderGo.transform);
        GameObject handle = new GameObject("Handle");
        RectTransform hr = handle.AddComponent<RectTransform>();
        hr.SetParent(handleArea.transform, false);
        hr.sizeDelta = new Vector2(28f, 0f);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = Color.white;

        s.fillRect = fillRt;
        s.handleRect = hr;
        s.targetGraphic = handleImg;
        s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.value = value;
        s.onValueChanged.AddListener(onChange);
        bg.raycastTarget = true;
        return s;
    }
}

// Buttons grow a little when hovered or selected.
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    float target = 1f;

    public void OnPointerEnter(PointerEventData e) { target = 1.06f; }
    public void OnPointerExit(PointerEventData e) { target = 1f; }
    public void OnSelect(BaseEventData e) { target = 1.06f; }
    public void OnDeselect(BaseEventData e) { target = 1f; }

    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.5f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
