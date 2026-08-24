using UnityEngine;

public static class AppIconUtil
{
    public static Sprite Load(string appId)
    {
        var sprite = Resources.Load<Sprite>("appIcon/" + appId);
        if (sprite != null)
            return sprite;

        var tex = Resources.Load<Texture2D>("appIcon/" + appId);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

        return MakeFallback(appId);
    }

    public static Sprite LoadDiscord(string key)
    {
        if (string.IsNullOrEmpty(key) || key == "me")
            key = "Flavedo";
        var sprite = Resources.Load<Sprite>("discordIcon/" + key);
        if (sprite != null)
            return sprite;
        var tex = Resources.Load<Texture2D>("discordIcon/" + key);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return MakeLetter(key, ColorFromName(key));
    }

    public static string DisplayName(string sender)
    {
        if (string.IsNullOrEmpty(sender) || sender == "me")
            return "Flavedo";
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
