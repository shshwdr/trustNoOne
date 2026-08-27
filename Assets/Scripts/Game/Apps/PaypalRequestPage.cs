using System;
using UnityEngine;
using UnityEngine.UI;

public static class PaypalRequestPage
{
    static readonly Color PageBg = new Color(0.91f, 0.92f, 0.93f);
    static readonly Color CardWhite = Color.white;
    static readonly Color Muted = new Color(0.38f, 0.40f, 0.42f);
    static readonly Color Amount = new Color(0.13f, 0.14f, 0.16f);
    static readonly Color BoxBorder = new Color(0.78f, 0.80f, 0.82f);
    static readonly Color BtnBlue = new Color(0.00f, 0.44f, 0.73f);
    static readonly Color AvatarBg = new Color(0.82f, 0.84f, 0.86f);
    static readonly Color AvatarFg = new Color(0.68f, 0.70f, 0.73f);
    static readonly Color IconBg = new Color(0.86f, 0.87f, 0.89f);

    static Sprite roundedSprite;
    static Sprite personSprite;
    static Sprite billSprite;

    public static bool IsPaypalUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;
        string host = HostOf(url);
        return host.Equals("paypal.com", StringComparison.OrdinalIgnoreCase)
            || host.Equals("www.paypal.com", StringComparison.OrdinalIgnoreCase);
    }

    public static void Build(RectTransform host, string url)
    {
        var bg = host.GetComponent<Image>();
        if (bg != null)
            bg.color = PageBg;

        var page = UiBuilder.Panel(host, "PaypalPage", PageBg);
        UiBuilder.Stretch(page.rectTransform);
        var inspect = page.gameObject.AddComponent<DiscordInspectTarget>();
        inspect.Bind("web", url ?? "");

        string receiver = GetParam(url, "receiver");
        string reason = GetParam(url, "reason").Replace('_', ' ');
        if (string.IsNullOrWhiteSpace(receiver))
            receiver = "unknown";

        var icon = UiBuilder.Panel(page.transform, "RequestIcon", IconBg);
        icon.sprite = BillIcon();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var iconRt = icon.rectTransform;
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.sizeDelta = new Vector2(36f, 36f);
        iconRt.anchoredPosition = new Vector2(0f, -10f);

        var card = UiBuilder.Panel(page.transform, "Card", CardWhite);
        card.sprite = Rounded();
        card.type = Image.Type.Sliced;
        card.raycastTarget = true;
        var cardRt = card.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(340f, 292f);
        cardRt.anchoredPosition = new Vector2(0f, -12f);

        var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 18, 16);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        AddAvatar(card.transform);

        var from = UiBuilder.Label(card.transform, "From", "Requesting from " + receiver, 15, Muted, TextAnchor.MiddleCenter, true);
        from.raycastTarget = false;
        UiBuilder.Layout(from, 22f, 22f);

        var amount = UiBuilder.Label(card.transform, "Amount", "$ 100.00", 36, Amount, TextAnchor.MiddleCenter);
        amount.fontStyle = FontStyle.Bold;
        amount.raycastTarget = false;
        UiBuilder.Layout(amount, 42f, 42f);

        var usd = UiBuilder.Label(card.transform, "USD", "USD  \u25BE", 14, Muted, TextAnchor.MiddleCenter);
        usd.raycastTarget = false;
        UiBuilder.Layout(usd, 18f, 18f);

        var box = UiBuilder.Panel(card.transform, "Reason", Color.white);
        box.sprite = Rounded();
        box.type = Image.Type.Sliced;
        box.raycastTarget = false;
        UiBuilder.Layout(box, 40f, 40f);
        var outline = box.gameObject.AddComponent<Outline>();
        outline.effectColor = BoxBorder;
        outline.effectDistance = new Vector2(1f, -1f);
        var reasonLabel = UiBuilder.Label(box.transform, "T", reason, 14, UiBuilder.TextDark, TextAnchor.MiddleLeft, true);
        reasonLabel.raycastTarget = false;
        var rrt = reasonLabel.rectTransform;
        rrt.anchorMin = Vector2.zero;
        rrt.anchorMax = Vector2.one;
        rrt.offsetMin = new Vector2(10f, 4f);
        rrt.offsetMax = new Vector2(-10f, -4f);

        var btn = UiBuilder.Panel(card.transform, "RequestBtn", BtnBlue);
        btn.sprite = Rounded();
        btn.type = Image.Type.Sliced;
        btn.raycastTarget = false;
        UiBuilder.Layout(btn, 42f, 42f);
        var btnLabel = UiBuilder.Label(btn.transform, "L", "Accept Request", 16, Color.white, TextAnchor.MiddleCenter);
        btnLabel.fontStyle = FontStyle.Bold;
        btnLabel.raycastTarget = false;
        var brt = btnLabel.rectTransform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
    }

    public static string GetParam(string url, string key)
    {
        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(key))
            return "";
        string token = key + "=";
        int start = 0;
        while (start < url.Length)
        {
            int i = url.IndexOf(token, start, StringComparison.OrdinalIgnoreCase);
            if (i < 0)
                return "";
            if (i > 0)
            {
                char prev = url[i - 1];
                if (prev != '/' && prev != '?' && prev != '&')
                {
                    start = i + 1;
                    continue;
                }
            }
            i += token.Length;
            int end = url.IndexOf('&', i);
            if (end < 0)
                end = url.Length;
            string raw = url.Substring(i, end - i);
            try
            {
                return Uri.UnescapeDataString(raw.Replace('+', ' '));
            }
            catch (Exception)
            {
                return raw;
            }
        }
        return "";
    }

    static void AddAvatar(Transform parent)
    {
        var row = UiBuilder.Panel(parent, "AvatarRow", Color.clear);
        row.raycastTarget = false;
        UiBuilder.Layout(row, 72f, 72f);

        var avatar = UiBuilder.Panel(row.transform, "Avatar", AvatarBg);
        avatar.sprite = AppIconUtil.Circle();
        avatar.raycastTarget = false;
        var art = avatar.rectTransform;
        art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
        art.sizeDelta = new Vector2(72f, 72f);

        var person = UiBuilder.Panel(avatar.transform, "Person", AvatarFg);
        person.sprite = PersonIcon();
        person.preserveAspect = true;
        person.raycastTarget = false;
        var prt = person.rectTransform;
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = new Vector2(14f, 8f);
        prt.offsetMax = new Vector2(-14f, -10f);
    }

    static string HostOf(string url)
    {
        string s = url.Trim();
        if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            s = s.Substring(8);
        else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            s = s.Substring(7);
        int slash = s.IndexOf('/');
        int q = s.IndexOf('?');
        int end = s.Length;
        if (slash >= 0)
            end = Mathf.Min(end, slash);
        if (q >= 0)
            end = Mathf.Min(end, q);
        return s.Substring(0, end);
    }

    static Sprite Rounded()
    {
        if (roundedSprite != null)
            return roundedSprite;
        const int s = 64;
        const int r = 10;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = 0f, dy = 0f;
                if (x < r)
                    dx = r - x;
                else if (x >= s - r)
                    dx = x - (s - 1 - r);
                if (y < r)
                    dy = r - y;
                else if (y >= s - r)
                    dy = y - (s - 1 - r);
                bool inside = dx == 0f || dy == 0f || dx * dx + dy * dy <= r * r;
                pixels[y * s + x] = inside ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        roundedSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return roundedSprite;
    }

    static Sprite PersonIcon()
    {
        if (personSprite != null)
            return personSprite;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        FillCircle(pixels, s, 32f, 42f, 12f, Color.white);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x - 32f) / 22f;
                float dy = (y - 12f) / 16f;
                if (dy >= 0f && dx * dx + dy * dy <= 1f)
                    pixels[y * s + x] = Color.white;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        personSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return personSprite;
    }

    static Sprite BillIcon()
    {
        if (billSprite != null)
            return billSprite;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        float c = 31.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - c, dy = y - c;
                pixels[y * s + x] = dx * dx + dy * dy <= 30 * 30 ? Color.white : Color.clear;
            }
        }
        for (int y = 26; y <= 40; y++)
        {
            for (int x = 18; x <= 46; x++)
            {
                bool edge = y == 26 || y == 40 || x == 18 || x == 46;
                if (edge || ((x + y) % 7 == 0 && x > 20 && x < 44 && y > 28 && y < 38))
                    pixels[y * s + x] = new Color(0.45f, 0.47f, 0.5f, 1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        billSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return billSprite;
    }

    static void FillCircle(Color[] pixels, int s, float cx, float cy, float r, Color color)
    {
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= r * r)
                    pixels[y * s + x] = color;
            }
        }
    }
}
