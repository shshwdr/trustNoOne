using UnityEngine;
using UnityEngine.UI;

public static class GoogleTrustSearchPage
{
    static readonly Color PageBg = new Color(1f, 1f, 1f);
    static readonly Color Muted = new Color(0.42f, 0.45f, 0.47f);
    static readonly Color Green = new Color(0.13f, 0.55f, 0.25f);
    static readonly Color Link = new Color(0.10f, 0.28f, 0.80f);

    const string PapersUrl = "https://store.steampowered.com/app/239030/Papers_Please/";
    const string NoHumanUrl = "https://store.steampowered.com/app/3180070/No_Im_not_a_Human/";

    public static void Build(RectTransform host, WebApp web)
    {
        var bg = host.GetComponent<Image>();
        if (bg != null)
            bg.color = PageBg;

        var scroll = UiBuilder.Scroll(host, "Page", out var content);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 18, 28);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var logo = UiBuilder.Label(content, "Logo", "Googol", 34, new Color(0.26f, 0.52f, 0.96f), TextAnchor.MiddleLeft);
        logo.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(logo, 42f, 42f);

        var search = UiBuilder.Panel(content, "Search", Color.white);
        UiBuilder.Layout(search, 44f, 44f);
        var searchOutline = search.gameObject.AddComponent<Outline>();
        searchOutline.effectColor = new Color(0.78f, 0.80f, 0.82f);
        searchOutline.effectDistance = new Vector2(1f, -1f);
        var searchText = UiBuilder.Label(search.transform, "Q", "trust no one", 18, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        StretchPad(searchText.rectTransform, 16f);

        AddResult(content, web,
            PapersUrl,
            "Papers, Please on Steam",
            "A dystopian document thriller. Check papers. Stamp papers. Trust no one at the border.",
            "store.steampowered.com › app › 239030 › Papers_Please");

        AddResult(content, web,
            NoHumanUrl,
            "No, I'm not a Human on Steam",
            "WARNING. Stay inside. Lock your doors. Only let humans in. An anxiety horror about paranoia.",
            "store.steampowered.com › app › 3180070 › No_Im_not_a_Human");
    }

    static void AddResult(RectTransform parent, WebApp web, string url, string title, string snippet, string crumb)
    {
        var row = UiBuilder.Button(parent, "Result", Color.clear);
        UiBuilder.Layout(row, 108f, 108f);
        var v = row.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(0, 0, 4, 4);
        v.spacing = 2f;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var crumbLabel = UiBuilder.Label(row.transform, "C", crumb, 13, Green, TextAnchor.MiddleLeft, true);
        UiBuilder.Layout(crumbLabel, 18f, 18f);
        var titleLabel = UiBuilder.Label(row.transform, "T", title, 20, Link, TextAnchor.MiddleLeft, true);
        titleLabel.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(titleLabel, 28f, 28f);
        var snip = UiBuilder.Label(row.transform, "S", snippet, 15, Muted, TextAnchor.UpperLeft, true);
        UiBuilder.Layout(snip, 44f, 44f);

        UiBuilder.BindClick(row, () =>
        {
            if (GameState.Instance.AbnormalInspectArmed)
                return;
            if (web != null)
                web.Navigate(url);
            else
                DesktopController.Instance.OpenUrl(url);
        });
    }

    static void StretchPad(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, 0f);
        rt.offsetMax = new Vector2(-pad, 0f);
    }
}
