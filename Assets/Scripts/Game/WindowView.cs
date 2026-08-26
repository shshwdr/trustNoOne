using UnityEngine;
using UnityEngine.UI;

public class WindowView : MonoBehaviour
{
    public string AppId { get; private set; }
    public RectTransform Content { get; private set; }

    const float TitleHeight = 40f;

    public static WindowView Create(Transform parent, string appId, string title, float width, float height)
    {
        var rootImg = UiBuilder.Panel(parent, "Window_" + appId, UiBuilder.WindowBg);
        var view = rootImg.gameObject.AddComponent<WindowView>();
        view.AppId = appId;
        var rt = UiBuilder.Size(rootImg, width, height);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        var focus = rootImg.gameObject.AddComponent<WindowFocusCatcher>();
        focus.onFocus = view.Focus;

        var titleImg = UiBuilder.Panel(rootImg.transform, "TitleBar", UiBuilder.TitleBar);
        var titleRt = titleImg.rectTransform;
        UiBuilder.AnchorFillWidth(titleRt, 0f, TitleHeight);
        var drag = titleImg.gameObject.AddComponent<WindowDragHandle>();
        drag.window = rt;
        drag.onFocus = view.Focus;

        var titleText = UiBuilder.Label(titleImg.transform, "Title", title, 20, UiBuilder.TitleText, TextAnchor.MiddleLeft);
        var titleTextRt = titleText.rectTransform;
        titleTextRt.anchorMin = Vector2.zero;
        titleTextRt.anchorMax = Vector2.one;
        titleTextRt.offsetMin = new Vector2(12f, 0f);
        titleTextRt.offsetMax = new Vector2(-44f, 0f);

        var close = UiBuilder.Button(titleImg.transform, "Close", UiBuilder.CloseBg);
        var closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.sizeDelta = new Vector2(40f, 40f);
        closeRt.anchoredPosition = Vector2.zero;
        UiBuilder.Label(close.transform, "X", "X", 20, Color.white, TextAnchor.MiddleCenter);
        UiBuilder.BindClick(close, view.Close);

        var contentImg = UiBuilder.Panel(rootImg.transform, "Content", Color.clear);
        contentImg.raycastTarget = false;
        UiBuilder.AnchorFillBelow(contentImg.rectTransform, TitleHeight);
        view.Content = contentImg.rectTransform;

        return view;
    }

    public void SetTitle(string title)
    {
        var text = transform.Find("TitleBar/Title")?.GetComponent<Text>();
        if (text != null)
            text.text = title;
    }

    public void Focus()
    {
        transform.SetAsLastSibling();
        DesktopController.Instance.OnWindowFocused(AppId);
    }

    public void Close()
    {
        if (GameState.Instance.AbnormalInspectArmed)
            return;
        DesktopController.Instance.CloseApp(AppId);
    }

    public void PlaceTopRight(Vector2 padding)
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-padding.x, -padding.y);
    }

    public void PlaceCenter(Vector2 offset)
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
    }
}
