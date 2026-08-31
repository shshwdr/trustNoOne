using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UiBuilder
{
    public static readonly Color WindowBg = new Color(0.93f, 0.93f, 0.94f);
    public static readonly Color TitleBar = new Color(0.22f, 0.22f, 0.24f);
    public static readonly Color TitleText = Color.white;
    public static readonly Color CloseBg = new Color(0.75f, 0.22f, 0.22f);
    public static readonly Color TextDark = new Color(0.12f, 0.12f, 0.12f);
    public static readonly Color LinkBlue = new Color(0.17f, 0.42f, 1f);
    public static readonly Color TodoYellow = new Color(1f, 0.92f, 0.4f);
    public static readonly Color RowBg = new Color(1f, 1f, 1f);
    public static readonly Color RowAlt = new Color(0.96f, 0.96f, 0.97f);

    public static Color DesktopBg => GameConfig.Instance != null
        ? GameConfig.Instance.desktopColor
        : new Color(0.18f, 0.42f, 0.62f);

    static Font cachedFont;

    public static Font Font
    {
        get
        {
            if (cachedFont != null)
                return cachedFont;
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }
    }

    public static Canvas CreateDesktopCanvas()
    {
        var go = new GameObject("DesktopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        Stretch(go.GetComponent<RectTransform>());
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
            return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    public static Image Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return image;
    }

    public static Sprite LoadUi(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;
        var sprite = Resources.Load<Sprite>("UI/" + fileName);
        if (sprite != null)
            return sprite;
        var tex = Resources.Load<Texture2D>("UI/" + fileName);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    public static void ApplySprite(Image image, Sprite sprite, bool preserveAspect = true)
    {
        if (image == null || sprite == null)
            return;
        image.sprite = sprite;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = preserveAspect;
    }

    public static Text Label(Transform parent, string name, string content, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        var font = Font;
        if (font != null)
            text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.supportRichText = true;
        text.text = content;
        return text;
    }

    public static Button Button(Transform parent, string name, Color color)
    {
        var image = Panel(parent, name, color);
        var button = image.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
        button.colors = colors;
        return button;
    }

    public static RectTransform Size(Component c, float w, float h)
    {
        var rt = c.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static void AnchorFillWidth(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -top);
        rt.sizeDelta = new Vector2(0f, height);
    }

    public static void AnchorFillBelow(RectTransform rt, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = new Vector2(0f, -top);
    }

    public static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
    {
        var viewportImg = Panel(parent, name, new Color(0, 0, 0, 0.02f));
        viewportImg.gameObject.AddComponent<RectMask2D>();
        var scroll = viewportImg.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;

        var contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(viewportImg.transform, false);
        content = contentGo.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var layout = contentGo.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 2f;
        layout.padding = new RectOffset(6, 6, 6, 6);

        scroll.content = content;
        scroll.viewport = viewportImg.rectTransform;
        return scroll;
    }

    public static LayoutElement Layout(Component c, float minH = -1, float prefH = -1)
    {
        var le = c.gameObject.GetComponent<LayoutElement>();
        if (le == null)
            le = c.gameObject.AddComponent<LayoutElement>();
        if (minH >= 0)
            le.minHeight = minH;
        if (prefH >= 0)
            le.preferredHeight = prefH;
        return le;
    }

    public static LayoutElement LayoutWidth(Component c, float minW, float prefW)
    {
        var le = Layout(c);
        le.minWidth = minW;
        le.preferredWidth = prefW;
        le.flexibleWidth = 0;
        return le;
    }

    public static Image UnreadDot(Transform parent, float size, Vector2 inset, bool topRight = false)
    {
        var badge = Panel(parent, "Unread", Color.white);
        var sprite = AppIconUtil.LoadNewMessage();
        if (sprite != null)
        {
            badge.sprite = sprite;
            badge.preserveAspect = true;
        }
        else
        {
            badge.sprite = AppIconUtil.Circle();
            badge.color = new Color(0.94f, 0.18f, 0.22f);
            badge.preserveAspect = true;
        }
        badge.raycastTarget = false;
        var rt = badge.rectTransform;
        if (topRight)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
        }
        else
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
        }
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = inset;
        return badge;
    }

    public static void BindClick(Button button, UnityAction action)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }
}

public class WindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerDownHandler
{
    public RectTransform window;
    public System.Action onFocus;
    Vector2 startPointer;
    Vector2 startPos;

    public void OnPointerDown(PointerEventData eventData)
    {
        onFocus?.Invoke();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        startPointer = eventData.position;
        startPos = window.anchoredPosition;
        onFocus?.Invoke();
    }

    public void OnDrag(PointerEventData eventData)
    {
        var canvas = window.GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        window.anchoredPosition = startPos + (eventData.position - startPointer) / scale;
    }
}

public class WindowFocusCatcher : MonoBehaviour, IPointerDownHandler
{
    public System.Action onFocus;

    public void OnPointerDown(PointerEventData eventData)
    {
        onFocus?.Invoke();
    }
}
