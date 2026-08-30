using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class AppIconUtil
{
    static Sprite[] appIconSprites;
    static Sprite newMessageSprite;
    static bool mouseCursorApplied;

    public static Sprite Load(string appId)
    {
        return Load(appId, false);
    }

    public static Sprite Load(string appId, bool hover)
    {
        if (string.IsNullOrWhiteSpace(appId))
            return MakeFallback("app");
        string suffix = hover ? "_B" : "_A";
        var sprite = LoadAppVariant(appId, suffix);
        if (sprite != null)
            return sprite;
        // Prefer the other variant over procedural fallback.
        sprite = LoadAppVariant(appId, hover ? "_A" : "_B");
        if (sprite != null)
            return sprite;
        sprite = LoadSprite("appIcon/" + appId);
        if (sprite != null)
            return sprite;
        return MakeFallback(appId);
    }

    public static Sprite LoadNewMessage()
    {
        if (newMessageSprite != null)
            return newMessageSprite;
        newMessageSprite = LoadSprite("appIcon/NewMessage");
        return newMessageSprite;
    }

    public static void ApplyMouseCursor()
    {
        if (mouseCursorApplied)
            return;
        var src = Resources.Load<Texture2D>("appIcon/MouseIcon");
        if (src == null)
        {
            var sprite = LoadSprite("appIcon/MouseIcon");
            if (sprite != null)
                src = sprite.texture;
        }
        if (src == null)
            return;

        Texture2D cursorTex = src;
        try
        {
            // Ensure CPU-accessible copy (Sprite import / compression often blocks SetCursor).
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(src.width, src.height, TextureFormat.ARGB32, false);
            copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            copy.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            cursorTex = copy;
        }
        catch (System.Exception)
        {
            cursorTex = src;
        }

        Cursor.SetCursor(cursorTex, Vector2.zero, CursorMode.Auto);
        mouseCursorApplied = true;
    }

    public static void BindHover(Image image, string appId, bool invert = false)
    {
        if (image == null || string.IsNullOrWhiteSpace(appId))
            return;
        var normal = Load(appId, invert);
        var hover = Load(appId, !invert);
        image.sprite = normal;
        var host = image.GetComponentInParent<Selectable>()?.gameObject ?? image.gameObject;
        var hoverComp = host.GetComponent<AppIconHover>();
        if (hoverComp == null)
            hoverComp = host.AddComponent<AppIconHover>();
        hoverComp.Bind(image, normal, hover);
    }

    static Sprite windowsSecurityOffSprite;
    static Sprite redXSprite;

    public static Sprite RedX()
    {
        if (redXSprite != null)
            return redXSprite;
        redXSprite = LoadSprite("appIcon/Red X");
        return redXSprite;
    }

    public static Sprite WindowsSecurityOff()
    {
        var file = LoadSprite("appIcon/windowsSecurityOff");
        if (file != null)
            return file;
        if (windowsSecurityOffSprite != null)
            return windowsSecurityOffSprite;

        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;

        var gold = new Color(0.98f, 0.72f, 0.08f, 1f);
        var blue = new Color(0.00f, 0.47f, 0.83f, 1f);
        var outline = new Color(0.07f, 0.16f, 0.30f, 1f);
        var red = new Color(0.91f, 0.12f, 0.16f, 1f);
        var white = Color.white;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float shield = ShieldCoverage(x + 0.5f, y + 0.5f);
                if (shield <= 0f)
                    continue;
                bool edge = ShieldCoverage(x - 0.5f, y + 0.5f) <= 0f
                    || ShieldCoverage(x + 1.5f, y + 0.5f) <= 0f
                    || ShieldCoverage(x + 0.5f, y - 0.5f) <= 0f
                    || ShieldCoverage(x + 0.5f, y + 1.5f) <= 0f;
                var fill = x < 32 ? gold : blue;
                var pixel = Color.Lerp(fill, outline, edge ? 0.85f : 0f);
                if (shield < 1f)
                    pixel.a *= shield;
                pixels[y * s + x] = pixel;
            }
        }

        const float rcx = 40f;
        const float rcy = 22f;
        const float rr = 15.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - rcx;
                float dy = y + 0.5f - rcy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > rr + 0.6f)
                    continue;
                float a = Mathf.Clamp01(rr + 0.6f - d);
                var prev = pixels[y * s + x];
                var badge = d > rr - 1.2f ? Color.Lerp(red, outline, 0.35f) : red;
                badge.a = a;
                pixels[y * s + x] = AlphaOver(prev, badge);
            }
        }

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float px = x + 0.5f - rcx;
                float py = y + 0.5f - rcy;
                float u = (px + py) / 1.4142f;
                float v = (py - px) / 1.4142f;
                bool arm = (Mathf.Abs(u) <= 8.2f && Mathf.Abs(v) <= 2.1f)
                    || (Mathf.Abs(v) <= 8.2f && Mathf.Abs(u) <= 2.1f);
                if (!arm)
                    continue;
                float dx = px;
                float dy = py;
                if (dx * dx + dy * dy > (rr - 2.4f) * (rr - 2.4f))
                    continue;
                var prev = pixels[y * s + x];
                pixels[y * s + x] = AlphaOver(prev, white);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        windowsSecurityOffSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return windowsSecurityOffSprite;
    }

    static float ShieldCoverage(float x, float y)
    {
        const float cx = 32f;
        const float top = 54f;
        const float bottom = 7f;
        const float half = 21f;
        if (y > top || y < bottom)
            return 0f;
        float t = (top - y) / (top - bottom);
        float halfW = t < 0.42f ? half : half * (1f - (t - 0.42f) / 0.58f);
        float dx = Mathf.Abs(x - cx);
        if (dx > halfW)
            return 0f;
        return Mathf.Clamp01(halfW - dx);
    }

    static Color AlphaOver(Color under, Color over)
    {
        float a = over.a + under.a * (1f - over.a);
        if (a <= 0.0001f)
            return Color.clear;
        float ia = 1f - over.a;
        return new Color(
            (over.r * over.a + under.r * under.a * ia) / a,
            (over.g * over.a + under.g * under.a * ia) / a,
            (over.b * over.a + under.b * under.a * ia) / a,
            a);
    }

    static Sprite LoadAppVariant(string appId, string suffix)
    {
        string key = appId + suffix;
        var direct = LoadSprite("appIcon/" + key);
        if (direct != null)
            return direct;

        string display = null;
        if (CSVLoader.hasInitialized())
        {
            var info = CSVLoader.Instance.GetApp(appId);
            if (info != null && !string.IsNullOrWhiteSpace(info.displayName))
                display = info.displayName.Trim();
        }

        EnsureAppIconCache();
        if (appIconSprites == null)
            return null;

        for (int i = 0; i < appIconSprites.Length; i++)
        {
            var sp = appIconSprites[i];
            if (sp == null || string.IsNullOrEmpty(sp.name))
                continue;
            if (!sp.name.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase))
                continue;
            string baseName = sp.name.Substring(0, sp.name.Length - suffix.Length);
            if (baseName.Equals(appId, System.StringComparison.OrdinalIgnoreCase))
                return sp;
            if (!string.IsNullOrEmpty(display) && baseName.Equals(display, System.StringComparison.OrdinalIgnoreCase))
                return sp;
            // e.g. todo → ToDoList_A
            if (baseName.IndexOf(appId, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return sp;
        }
        return null;
    }

    static void EnsureAppIconCache()
    {
        if (appIconSprites != null)
            return;
        appIconSprites = Resources.LoadAll<Sprite>("appIcon");
        if (appIconSprites == null)
            appIconSprites = new Sprite[0];
    }

    static Sprite LoadSprite(string path)
    {
        var sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
            return sprite;
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    public static Sprite LoadDiscord(string key)
    {
        string id = CanonicalDiscordKey(key);
        if (IsBrackeys(id))
        {
            var photo = LoadSprite("discordIcon/brackeys") ?? LoadSprite("discordIcon/Brackeys");
            if (photo != null)
                return photo;
        }
        return MakeLetter(id, ColorFromName(id));
    }

    public static void BindDiscordIcon(Image image, string key)
    {
        if (image == null)
            return;
        string id = CanonicalDiscordKey(key);
        if (IsBrackeys(id))
        {
            image.color = Color.white;
            image.sprite = LoadDiscord(id);
            image.preserveAspect = true;
            SetDiscordLetters(image, null);
            return;
        }

        image.sprite = Circle();
        image.color = ColorFromName(id);
        image.preserveAspect = true;
        SetDiscordLetters(image, DiscordLetters(id));
    }

    static string CanonicalDiscordKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key == "me")
            return "Flavedo";
        return key;
    }

    static bool IsBrackeys(string id)
    {
        return !string.IsNullOrEmpty(id) && id.Equals("brackeys", System.StringComparison.OrdinalIgnoreCase);
    }

    static string DiscordLetters(string id)
    {
        if (id.Equals("dm", System.StringComparison.OrdinalIgnoreCase))
            return "DM";
        if (id.Equals("brackeys2026", System.StringComparison.OrdinalIgnoreCase)
            || id.Equals("trustNoOne", System.StringComparison.OrdinalIgnoreCase))
            return "TNO";
        string display = DisplayName(id);
        if (string.IsNullOrEmpty(display))
            return "?";
        return char.ToUpperInvariant(display[0]).ToString();
    }

    static void SetDiscordLetters(Image image, string letters)
    {
        var existing = image.transform.Find("Letter");
        if (string.IsNullOrEmpty(letters))
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            return;
        }

        Text text;
        if (existing == null)
        {
            text = UiBuilder.Label(image.transform, "Letter", letters, 14, Color.white, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            text.supportRichText = false;
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            existing.gameObject.SetActive(true);
            text = existing.GetComponent<Text>();
            text.text = letters;
        }

        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 5;
        text.resizeTextMaxSize = 18;
        text.transform.SetAsFirstSibling();
    }

    public static Sprite LoadDiscordImage(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;
        key = key.Trim();
        var sprite = Resources.Load<Sprite>("discordImage/" + key);
        if (sprite != null)
            return sprite;

        // Multiple sprite sheet: CSV key "preview1-large_1" → sheet "preview1-large", sprite name "preview1-large_1"
        int underscore = key.LastIndexOf('_');
        if (underscore > 0)
        {
            string sheet = key.Substring(0, underscore);
            var all = Resources.LoadAll<Sprite>("discordImage/" + sheet);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == key)
                        return all[i];
                }
            }
        }

        var tex = Resources.Load<Texture2D>("discordImage/" + key);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    public static Sprite LoadWebImage(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;
        key = key.Trim();
        var sprite = Resources.Load<Sprite>("webImage/" + key);
        if (sprite != null)
            return sprite;
        var tex = Resources.Load<Texture2D>("webImage/" + key);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    static Sprite circleSprite;
    static Sprite pillSprite;
    static Sprite speakerSprite;

    public static Sprite Speaker()
    {
        if (speakerSprite != null)
            return speakerSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        for (int y = 10; y <= 21; y++)
        {
            for (int x = 4; x <= 10; x++)
                pixels[y * s + x] = Color.white;
        }
        for (int i = 0; i <= 8; i++)
        {
            int top = 8 - i / 2;
            int bot = 23 + i / 2;
            for (int y = top; y <= bot; y++)
                pixels[y * s + (10 + i)] = Color.white;
        }
        for (int a = 0; a < 3; a++)
        {
            int ox = 20 + a * 3;
            for (int t = -6 - a; t <= 6 + a; t++)
            {
                int y = 16 + t;
                if (ox >= 0 && ox < s && y >= 0 && y < s)
                    pixels[y * s + ox] = Color.white;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        speakerSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return speakerSprite;
    }

    public static Sprite Circle()
    {
        if (circleSprite != null)
            return circleSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[s * s];
        float c = (s - 1) * 0.5f;
        float r = c - 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - c, dy = y - c;
                pixels[y * s + x] = dx * dx + dy * dy <= r * r ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return circleSprite;
    }

    public static Sprite Pill()
    {
        if (pillSprite != null)
            return pillSprite;
        const int w = 64, h = 24;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[w * h];
        float r = (h - 1) * 0.5f;
        float cx0 = r, cx1 = w - 1 - r, cy = r;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = x >= cx0 && x <= cx1;
                if (!inside)
                {
                    float cx = x < cx0 ? cx0 : cx1;
                    float dx = x - cx, dy = y - cy;
                    inside = dx * dx + dy * dy <= r * r;
                }
                pixels[y * w + x] = inside ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        pillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 0, 12, 0));
        return pillSprite;
    }

    public static string DisplayName(string sender)
    {
        if (string.IsNullOrEmpty(sender) || sender == "me")
            return "Flavedo";
        if (sender == "system")
            return "System";
        return sender;
    }

    static Color ColorFromName(string name)
    {
        unchecked
        {
            int h = name.GetHashCode();
            return Color.HSVToRGB(((h & 0xff) / 255f), 0.45f, 0.75f);
        }
    }

    static Sprite MakeLetter(string name, Color bg)
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[64 * 64];
        float cx = 31.5f, cy = 31.5f;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = x - cx, dy = y - cy;
                pixels[y * 64 + x] = dx * dx + dy * dy <= 30 * 30 ? bg : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeFallback(string appId)
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color bg = appId == "gmail" ? new Color(0.85f, 0.25f, 0.2f)
            : appId == "web" ? new Color(0.2f, 0.45f, 0.85f)
            : appId == "todo" ? new Color(0.95f, 0.78f, 0.15f)
            : appId == "discord" ? new Color(0.35f, 0.40f, 0.95f)
            : new Color(0.4f, 0.4f, 0.45f);
        var pixels = new Color[64 * 64];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = bg;
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
    }
}

public class AppIconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Image target;
    Sprite normal;
    Sprite hover;

    public void Bind(Image image, Sprite normalSprite, Sprite hoverSprite)
    {
        target = image;
        normal = normalSprite;
        hover = hoverSprite != null ? hoverSprite : normalSprite;
        if (target != null && normal != null)
            target.sprite = normal;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (target != null && hover != null)
            target.sprite = hover;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (target != null && normal != null)
            target.sprite = normal;
    }
}
