using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WebApp : MonoBehaviour
{
    public const string BlankUrl = "about:blank";
    public const string HistoryUrl = "history";

    RectTransform root;
    Text addressText;
    RectTransform pageHost;
    string currentUrl = HistoryUrl;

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
        UiBuilder.BindClick(histBtn, ShowHistoryPage);

        var addrBg = UiBuilder.Panel(toolbar.transform, "AddressBg", Color.white);
        addrBg.gameObject.AddComponent<RectMask2D>();
        var addrRt = addrBg.rectTransform;
        addrRt.anchorMin = Vector2.zero;
        addrRt.anchorMax = Vector2.one;
        addrRt.offsetMin = new Vector2(8f, 5f);
        addrRt.offsetMax = new Vector2(-110f, -5f);
        addressText = UiBuilder.Label(addrBg.transform, "Address", "", 16, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        addressText.horizontalOverflow = HorizontalWrapMode.Overflow;
        addressText.verticalOverflow = VerticalWrapMode.Truncate;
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

        ShowHistoryPage();
    }

    public void ResetToInitial()
    {
        ShowHistoryPage();
    }

    public void Navigate(string url, bool addHistory = true)
    {
        if (string.IsNullOrWhiteSpace(url) || url == HistoryUrl || url == BlankUrl)
        {
            ShowHistoryPage();
            return;
        }

        currentUrl = url;
        addressText.text = url;
        ClearHost();

        var page = CSVLoader.Instance.FindWebpage(url);
        if (page == null)
        {
            ShowUnavailable(url);
            return;
        }

        addressText.text = page.url;
        if (addHistory)
            GameState.Instance.RememberVisit(page.url);
        BuildPage(page);
    }

    public void ShowHistoryPage()
    {
        currentUrl = HistoryUrl;
        addressText.text = "History";
        ClearHost();

        var scroll = UiBuilder.Scroll(pageHost, "HistoryList", out var content);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;

        var title = UiBuilder.Label(content, "Title", "History", 20, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(title, 32f, 32f);

        var history = GameState.Instance.BrowserHistory;
        if (history.Count == 0)
        {
            var empty = UiBuilder.Label(content, "Empty", "No pages yet. Open a link to start browsing.", 16, new Color(0.45f, 0.45f, 0.45f), TextAnchor.UpperLeft, true);
            UiBuilder.Layout(empty, 40f, 40f);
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

    void BuildPage(WebpageInfo page)
    {
        if (page.prefab == "brackeysFake")
            BrackeysFakePage.Build(pageHost);
        else if (page.prefab == "google")
            GoogleTrustSearchPage.Build(pageHost, this);
        else if (page.prefab == "paperPlease")
            SteamPapersPleasePage.Build(pageHost);
        else if (page.prefab == "notHuman")
            SteamNoHumanPage.Build(pageHost);
        else if (page.prefab == "paypal")
            PaypalRequestPage.Build(pageHost, page.url);
        else
            ShowUnavailable(page.url);
    }

    void ShowUnavailable(string url)
    {
        var label = UiBuilder.Label(pageHost, "Missing", "This page is not available\n" + url, 18, UiBuilder.TextDark, TextAnchor.MiddleCenter, true);
        StretchFill(label.rectTransform);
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
