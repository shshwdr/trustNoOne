using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WebApp : MonoBehaviour
{
    public const string BlankUrl = "about:blank";

    RectTransform root;
    Text addressText;
    RectTransform pageHost;
    GameObject historyPanel;
    readonly List<string> history = new List<string>();
    string currentUrl = BlankUrl;

    public void Build(RectTransform content)
    {
        root = content;

        var toolbar = UiBuilder.Panel(root, "Toolbar", new Color(0.88f, 0.88f, 0.9f));
        UiBuilder.AnchorFillWidth(toolbar.rectTransform, 0f, 40f);

        var histBtn = UiBuilder.Button(toolbar.transform, "History", new Color(0.78f, 0.78f, 0.82f));
        var histRt = histBtn.GetComponent<RectTransform>();
        histRt.anchorMin = new Vector2(1f, 0.5f);
        histRt.anchorMax = new Vector2(1f, 0.5f);
        histRt.pivot = new Vector2(1f, 0.5f);
        histRt.sizeDelta = new Vector2(96f, 30f);
        histRt.anchoredPosition = new Vector2(-6f, 0f);
        UiBuilder.Label(histBtn.transform, "Label", "History", 16, UiBuilder.TextDark, TextAnchor.MiddleCenter);
        StretchFill(histBtn.transform.Find("Label").GetComponent<RectTransform>());
        UiBuilder.BindClick(histBtn, ToggleHistory);

        var addrBg = UiBuilder.Panel(toolbar.transform, "AddressBg", Color.white);
        var addrRt = addrBg.rectTransform;
        addrRt.anchorMin = Vector2.zero;
        addrRt.anchorMax = Vector2.one;
        addrRt.offsetMin = new Vector2(8f, 5f);
        addrRt.offsetMax = new Vector2(-110f, -5f);
        addressText = UiBuilder.Label(addrBg.transform, "Address", "", 16, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        var at = addressText.rectTransform;
        at.anchorMin = Vector2.zero;
        at.anchorMax = Vector2.one;
        at.offsetMin = new Vector2(8f, 0f);
        at.offsetMax = new Vector2(-8f, 0f);
        histBtn.transform.SetAsLastSibling();

        var hostImg = UiBuilder.Panel(root, "PageHost", Color.white);
        hostImg.raycastTarget = false;
        UiBuilder.AnchorFillBelow(hostImg.rectTransform, 40f);
        pageHost = hostImg.rectTransform;

        ShowBlank();
    }

    public void ResetToInitial()
    {
        HideHistory();
        Navigate(BlankUrl, addHistory: false);
    }

    public void Navigate(string url, bool addHistory = true)
    {
        if (string.IsNullOrWhiteSpace(url))
            url = BlankUrl;

        currentUrl = url;
        addressText.text = url;
        ClearHost();
        HideHistory();

        if (url == BlankUrl)
        {
            ShowBlank();
            return;
        }

        var page = CSVLoader.Instance.FindWebpage(url);
        if (page == null)
        {
            ShowUnavailable(url);
            return;
        }

        addressText.text = page.url;
        if (addHistory)
            Remember(page.url);
        BuildPage(page);
    }

    void Remember(string url)
    {
        history.Remove(url);
        history.Insert(0, url);
    }

    void BuildPage(WebpageInfo page)
    {
        if (page.prefab == "brackeysFake")
            BrackeysFakePage.Build(pageHost);
        else
            ShowUnavailable(page.url);
    }

    void ShowBlank()
    {
        currentUrl = BlankUrl;
        addressText.text = "";
        var label = UiBuilder.Label(pageHost, "Blank", "New tab", 22, new Color(0.5f, 0.5f, 0.5f), TextAnchor.MiddleCenter);
        StretchFill(label.rectTransform);
    }

    void ShowUnavailable(string url)
    {
        var label = UiBuilder.Label(pageHost, "Missing", "This page is not available\n" + url, 18, UiBuilder.TextDark, TextAnchor.MiddleCenter, true);
        StretchFill(label.rectTransform);
    }

    void ToggleHistory()
    {
        if (historyPanel != null)
        {
            HideHistory();
            return;
        }

        var panel = UiBuilder.Panel(root, "HistoryPanel", new Color(1f, 1f, 1f, 0.97f));
        historyPanel = panel.gameObject;
        var rt = panel.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-8f, -44f);
        rt.sizeDelta = new Vector2(320f, 220f);

        var title = UiBuilder.Label(panel.transform, "Title", "History", 18, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        UiBuilder.AnchorFillWidth(title.rectTransform, 0f, 32f);
        title.rectTransform.offsetMin = new Vector2(8f, title.rectTransform.offsetMin.y);

        var scroll = UiBuilder.Scroll(panel.transform, "List", out var content);
        UiBuilder.AnchorFillBelow(scroll.GetComponent<RectTransform>(), 32f);

        if (history.Count == 0)
        {
            var empty = UiBuilder.Label(content, "Empty", "No pages yet", 16, new Color(0.45f, 0.45f, 0.45f), TextAnchor.UpperLeft);
            UiBuilder.Layout(empty, 28f, 28f);
            return;
        }

        foreach (var url in history)
        {
            var page = CSVLoader.Instance.FindWebpage(url);
            var label = page != null ? page.title + "\n" + page.url : url;
            var row = UiBuilder.Button(content, "H", new Color(0.95f, 0.95f, 0.96f));
            UiBuilder.Layout(row, 48f, 48f);
            UiBuilder.Label(row.transform, "T", label, 15, UiBuilder.TextDark, TextAnchor.MiddleLeft, true);
            StretchFill(row.transform.Find("T").GetComponent<RectTransform>(), 6f);
            var captured = url;
            UiBuilder.BindClick(row, () => Navigate(captured));
        }
    }

    void HideHistory()
    {
        if (historyPanel == null)
            return;
        Destroy(historyPanel);
        historyPanel = null;
    }

    void ClearHost()
    {
        for (int i = pageHost.childCount - 1; i >= 0; i--)
            Destroy(pageHost.GetChild(i).gameObject);
    }

    static void StretchFill(RectTransform rt, float pad = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, 0f);
        rt.offsetMax = new Vector2(-pad, 0f);
    }
}
