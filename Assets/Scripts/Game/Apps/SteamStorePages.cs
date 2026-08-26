using UnityEngine;
using UnityEngine.UI;

public static class SteamPapersPleasePage
{
    static readonly Color PageBg = new Color(0.11f, 0.15f, 0.18f);
    static readonly Color Panel = new Color(0.16f, 0.20f, 0.24f);
    static readonly Color BuyBar = new Color(0.18f, 0.22f, 0.26f);
    static readonly Color GreenBtn = new Color(0.46f, 0.69f, 0.13f);
    static readonly Color Soft = new Color(0.78f, 0.82f, 0.86f);

    public static void Build(RectTransform host)
    {
        var bg = host.GetComponent<Image>();
        if (bg != null)
            bg.color = PageBg;

        var scroll = UiBuilder.Scroll(host, "Page", out var content);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 12, 24);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        SteamPageUtil.AddNav(content);
        SteamPageUtil.AddTitle(content, "Papers, Please");
        SteamPageUtil.AddCapsule(content, "papers-please-capsule", "papers-please-header");

        AddBuyBlock(content);
        SteamPageUtil.AddReviews(content,
            "Very Positive (94% of 62,000)",
            "\"The most stressful paperwork of my life.\" — 10/10");
        SteamPageUtil.AddAbout(content,
            "The communist state of Arstotzka has ended a 6-year war with neighboring Kolechia and reclaimed its rightful half of the border town, Grestin.\n\nYour job as immigration inspector is to control who enters. Check documents. Detect forgeries. Trust no one.");
    }

    static void AddBuyBlock(RectTransform parent)
    {
        var bar = UiBuilder.Panel(parent, "BuyBar", BuyBar);
        UiBuilder.Layout(bar, 56f, 56f);
        bar.raycastTarget = true;

        var title = UiBuilder.Label(bar.transform, "BuyTitle", "Buy Trust No One", 18, Color.white, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        title.raycastTarget = false;
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(14f, 0f);
        trt.offsetMax = new Vector2(-210f, 0f);

        var priceBox = UiBuilder.Panel(bar.transform, "PriceBox", new Color(0f, 0f, 0f, 0.55f));
        priceBox.raycastTarget = false;
        var priceRt = priceBox.rectTransform;
        priceRt.anchorMin = new Vector2(1f, 0.5f);
        priceRt.anchorMax = new Vector2(1f, 0.5f);
        priceRt.pivot = new Vector2(1f, 0.5f);
        priceRt.sizeDelta = new Vector2(200f, 40f);
        priceRt.anchoredPosition = new Vector2(-10f, 0f);

        var price = UiBuilder.Label(priceBox.transform, "Price", "$999999", 16, Color.white, TextAnchor.MiddleLeft);
        price.raycastTarget = false;
        var prt = price.rectTransform;
        prt.anchorMin = new Vector2(0f, 0f);
        prt.anchorMax = new Vector2(0.45f, 1f);
        prt.offsetMin = new Vector2(10f, 0f);
        prt.offsetMax = Vector2.zero;

        var btn = UiBuilder.Panel(priceBox.transform, "Btn", GreenBtn);
        btn.raycastTarget = false;
        var brt = btn.rectTransform;
        brt.anchorMin = new Vector2(0.45f, 0f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        var btnLabel = UiBuilder.Label(btn.transform, "L", "Buy", 16, Color.white, TextAnchor.MiddleCenter);
        btnLabel.fontStyle = FontStyle.Bold;
        btnLabel.raycastTarget = false;
        SteamPageUtil.Fill(btnLabel.rectTransform);

        var inspect = bar.gameObject.AddComponent<DiscordInspectTarget>();
        inspect.Bind("paperPleaseBuy", "");
    }
}

public static class SteamNoHumanPage
{
    static readonly Color PageBg = new Color(0.10f, 0.12f, 0.14f);
    static readonly Color BuyBar = new Color(0.16f, 0.19f, 0.22f);
    static readonly Color PriceBg = new Color(0f, 0f, 0f, 0.85f);
    static readonly Color GreenBtn = new Color(0.46f, 0.69f, 0.13f);

    public static void Build(RectTransform host)
    {
        var bg = host.GetComponent<Image>();
        if (bg != null)
            bg.color = PageBg;

        var scroll = UiBuilder.Scroll(host, "Page", out var content);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 12, 24);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        SteamPageUtil.AddNav(content);
        SteamPageUtil.AddTitle(content, "No, I'm not a Human");
        SteamPageUtil.AddCapsule(content, "no-human-capsule", "no-human-header");
        AddSteamBuy(content);
        AddDoomedReview(content);
        SteamPageUtil.AddAbout(content,
            "Don't Panic\n\nSunrise. Twilight of Earth. The world is ending. The only refuge is in the night.\n\nBut the night belongs to the Visitors.\n\nA knock on the door. They look like us. Talk like us. Smell like us. Are they us? Look for the signs.");
    }

    static void AddSteamBuy(RectTransform parent)
    {
        var bar = UiBuilder.Panel(parent, "BuyBar", BuyBar);
        UiBuilder.Layout(bar, 64f, 64f);

        var title = UiBuilder.Label(bar.transform, "BuyTitle", "Buy No, I'm not a Human", 17, Color.white, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 0.45f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(12f, 0f);
        trt.offsetMax = new Vector2(-12f, -4f);

        var win = UiBuilder.Label(bar.transform, "Win", "▣", 14, Color.white, TextAnchor.MiddleRight);
        var wrt = win.rectTransform;
        wrt.anchorMin = new Vector2(1f, 0.55f);
        wrt.anchorMax = new Vector2(1f, 1f);
        wrt.pivot = new Vector2(1f, 0.5f);
        wrt.sizeDelta = new Vector2(28f, 20f);
        wrt.anchoredPosition = new Vector2(-10f, 0f);

        var idTag = UiBuilder.Label(bar.transform, "Id", "# 1128201", 12, new Color(0.75f, 0.78f, 0.8f), TextAnchor.MiddleLeft);
        var irt = idTag.rectTransform;
        irt.anchorMin = new Vector2(0f, 0f);
        irt.anchorMax = new Vector2(0f, 0.45f);
        irt.pivot = new Vector2(0f, 0.5f);
        irt.sizeDelta = new Vector2(100f, 18f);
        irt.anchoredPosition = new Vector2(12f, 4f);

        var widget = UiBuilder.Panel(bar.transform, "Widget", Color.clear);
        var wgt = widget.rectTransform;
        wgt.anchorMin = new Vector2(1f, 0f);
        wgt.anchorMax = new Vector2(1f, 0.52f);
        wgt.pivot = new Vector2(1f, 0.5f);
        wgt.sizeDelta = new Vector2(190f, 34f);
        wgt.anchoredPosition = new Vector2(-10f, 4f);

        var price = UiBuilder.Panel(widget.transform, "Price", PriceBg);
        var prt = price.rectTransform;
        prt.anchorMin = new Vector2(0f, 0f);
        prt.anchorMax = new Vector2(0.42f, 1f);
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        var priceLabel = UiBuilder.Label(price.transform, "L", "$14.99", 15, Color.white, TextAnchor.MiddleCenter);
        SteamPageUtil.Fill(priceLabel.rectTransform);

        var cart = UiBuilder.Panel(widget.transform, "Cart", GreenBtn);
        var crt = cart.rectTransform;
        crt.anchorMin = new Vector2(0.42f, 0f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;
        var cartLabel = UiBuilder.Label(cart.transform, "L", "Add to Cart", 14, Color.white, TextAnchor.MiddleCenter);
        SteamPageUtil.Fill(cartLabel.rectTransform);
    }

    static void AddDoomedReview(RectTransform parent)
    {
        var box = UiBuilder.Panel(parent, "Reviews", new Color(0.15f, 0.18f, 0.21f));
        UiBuilder.Layout(box, 150f, 150f);
        box.raycastTarget = true;
        var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(12, 12, 10, 10);
        v.spacing = 8f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var h = UiBuilder.Label(box.transform, "H", "Reviews", 18, Color.white, TextAnchor.MiddleLeft);
        h.fontStyle = FontStyle.Bold;
        h.raycastTarget = false;
        UiBuilder.Layout(h, 24f, 24f);
        var summary = UiBuilder.Label(box.transform, "Sum", "Overwhelmingly Positive (95% of 611)", 14, new Color(0.42f, 0.73f, 0.28f), TextAnchor.MiddleLeft, true);
        summary.raycastTarget = false;
        UiBuilder.Layout(summary, 22f, 22f);

        var review = UiBuilder.Label(box.transform, "Doomed", "WHEN YOU LOOK AT THIS PAGE, IT IS TOO LATE, YOU ARE DOOMED", 16, new Color(0.95f, 0.18f, 0.18f), TextAnchor.UpperLeft, true);
        review.fontStyle = FontStyle.Bold;
        review.raycastTarget = false;
        UiBuilder.Layout(review, 70f, 70f);

        var inspect = box.gameObject.AddComponent<DiscordInspectTarget>();
        inspect.Bind("notHumanReview", "");
    }
}

static class SteamPageUtil
{
    public static void AddNav(RectTransform parent)
    {
        var nav = UiBuilder.Panel(parent, "Nav", new Color(0.07f, 0.09f, 0.11f));
        UiBuilder.Layout(nav, 34f, 34f);
        var label = UiBuilder.Label(nav.transform, "L", "STORE    Community    About    Support", 14, new Color(0.75f, 0.78f, 0.82f), TextAnchor.MiddleLeft);
        Fill(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(12f, 0f);
    }

    public static void AddTitle(RectTransform parent, string title)
    {
        var t = UiBuilder.Label(parent, "Title", title, 26, Color.white, TextAnchor.MiddleLeft);
        t.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(t, 36f, 36f);
    }

    public static void AddCapsule(RectTransform parent, string primary, string fallback)
    {
        var img = UiBuilder.Panel(parent, "Capsule", new Color(0.2f, 0.24f, 0.28f));
        UiBuilder.Layout(img, 220f, 220f);
        var sprite = AppIconUtil.LoadWebImage(primary) ?? AppIconUtil.LoadWebImage(fallback);
        if (sprite != null)
        {
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            float aspect = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
            float h = Mathf.Clamp(640f * aspect, 160f, 280f);
            var le = img.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minHeight = h;
                le.preferredHeight = h;
            }
        }
        else
        {
            var placeholder = UiBuilder.Label(img.transform, "P", primary, 18, Color.white, TextAnchor.MiddleCenter, true);
            Fill(placeholder.rectTransform);
        }
    }

    public static void AddReviews(RectTransform parent, string summary, string quote)
    {
        var box = UiBuilder.Panel(parent, "Reviews", new Color(0.15f, 0.18f, 0.21f));
        UiBuilder.Layout(box, 120f, 120f);
        var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(12, 12, 10, 10);
        v.spacing = 6f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        var h = UiBuilder.Label(box.transform, "H", "Reviews", 18, Color.white, TextAnchor.MiddleLeft);
        h.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(h, 24f, 24f);
        var s = UiBuilder.Label(box.transform, "S", summary, 14, new Color(0.42f, 0.73f, 0.28f), TextAnchor.MiddleLeft, true);
        UiBuilder.Layout(s, 22f, 22f);
        var q = UiBuilder.Label(box.transform, "Q", quote, 15, new Color(0.8f, 0.84f, 0.88f), TextAnchor.UpperLeft, true);
        UiBuilder.Layout(q, 48f, 48f);
    }

    public static void AddAbout(RectTransform parent, string body)
    {
        var box = UiBuilder.Panel(parent, "About", new Color(0.15f, 0.18f, 0.21f));
        float h = Mathf.Clamp(90f + body.Length * 0.35f, 140f, 320f);
        UiBuilder.Layout(box, h, h);
        var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(12, 12, 10, 10);
        v.spacing = 8f;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        var title = UiBuilder.Label(box.transform, "H", "About This Game", 18, Color.white, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        UiBuilder.Layout(title, 24f, 24f);
        var text = UiBuilder.Label(box.transform, "B", body, 15, new Color(0.8f, 0.84f, 0.88f), TextAnchor.UpperLeft, true);
        UiBuilder.Layout(text, h - 50f, h - 50f);
    }

    public static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
