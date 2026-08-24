using UnityEngine;
using UnityEngine.UI;

public static class BrackeysFakePage
{
    const string TeamBody = "Teams are allowed and encouraged! Visit the jam_find_a_team channel on Discord to find someone to team up with. We recommend that you keep your team under 4 members; It can be hard to coordinate more in just a week. Other than what we recommend, there is no team size restriction.";
    static readonly Color BodyColor = new Color(0.9f, 0.9f, 0.95f);

    public static void Build(RectTransform host)
    {
        var bg = host.GetComponent<Image>();
        if (bg != null)
            bg.color = new Color(0.18f, 0.14f, 0.35f);

        var scroll = UiBuilder.Scroll(host, "Page", out var content);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 12, 20);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childForceExpandWidth = true;

        AddNav(content);
        AddText(content, "Brackeys Game Jam 2026.2", 28, Color.white, FontStyle.Bold, 40f);
        AddText(content, "Hosted by Brackeys, AquaXV, Yasahiro, Duxez  •  #BrackeysGameJam", 16, new Color(0.55f, 0.9f, 1f), FontStyle.Normal, 24f);
        AddText(content, "Overview    Submissions    Community    Submission feed", 16, Color.white, FontStyle.Normal, 26f);

        var box = UiBuilder.Panel(content, "JoinBox", new Color(0f, 0f, 0f, 0.35f));
        UiBuilder.Layout(box, 120f, 120f);
        var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(12, 12, 10, 10);
        v.spacing = 8f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        AddText(box.transform, "Submissions open from August 23rd 2026 at 6:00 PM to August 30th 2026 at 6:00 PM", 15, Color.white, FontStyle.Normal, 40f);
        AddText(box.transform, "Submissions due in 5 days", 16, Color.white, FontStyle.Bold, 24f);

        bool joined = GameState.Instance.HasFlag("joinBrackeys");
        var join = UiBuilder.Button(box.transform, "JoinNow", new Color(0.15f, 0.9f, 0.95f));
        UiBuilder.Layout(join, 36f, 36f);
        var joinLabel = UiBuilder.Label(join.transform, "Label", joined ? "Joined" : "Join Now", 18, Color.black, TextAnchor.MiddleCenter);
        joinLabel.fontStyle = FontStyle.Bold;
        Fill(joinLabel.rectTransform);
        join.interactable = !joined;

        AddText(content, "3... 2... 1 week to make a game!", 22, Color.white, FontStyle.Bold, 32f);
        AddText(content, "The Brackeys Game Jam runs twice a year and is a fun way to try out ideas, meet other devs and talk about your games and their progress. The game you make must be based on the jam theme which is announced when the jam starts.", 16, BodyColor, FontStyle.Normal, 90f);
        AddText(content, "Can I team up? 🤝", 22, Color.white, FontStyle.Bold, 32f);
        var teamUp = AddTeamUp(content);
        AddText(content, "The theme for the jam is:", 18, Color.white, FontStyle.Bold, 28f);
        AddText(content, "Trust No One", 26, new Color(0.4f, 1f, 1f), FontStyle.Bold, 36f);

        UiBuilder.BindClick(join, () =>
        {
            GameState.Instance.SetFlag("joinBrackeys");
            joinLabel.text = "Joined";
            join.interactable = false;
            teamUp.Refresh();
        });
    }

    static void AddNav(RectTransform parent)
    {
        var nav = UiBuilder.Panel(parent, "Nav", Color.black);
        var navLayout = UiBuilder.Layout(nav, 36f, 36f);
        navLayout.minWidth = 480f;
        navLayout.flexibleWidth = 1f;

        float x = 16f;
        foreach (var item in new[] { "itch.io", "Browse Games", "Game Jams", "Upload Game" })
        {
            var label = UiBuilder.Label(nav.transform, item, item, 16, Color.white, TextAnchor.MiddleLeft, false);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            float w = 14f + item.Length * 8.6f;
            rt.sizeDelta = new Vector2(w, 0f);
            rt.anchoredPosition = new Vector2(x, 0f);
            x += w + 16f;
        }
    }

    static JamTeamUpText AddTeamUp(RectTransform parent)
    {
        var block = UiBuilder.Panel(parent, "TeamUp", Color.clear);
        block.raycastTarget = false;
        var le = UiBuilder.Layout(block, 110f, 110f);
        le.flexibleWidth = 1f;
        block.gameObject.AddComponent<SimpleFlowLayout>();
        var teamUp = block.gameObject.AddComponent<JamTeamUpText>();
        teamUp.Build(block.rectTransform, TeamBody);
        return teamUp;
    }

    static void AddText(Transform parent, string text, int size, Color color, FontStyle style, float height)
    {
        var label = UiBuilder.Label(parent, "T", text, size, color, TextAnchor.MiddleCenter, true);
        label.fontStyle = style;
        UiBuilder.Layout(label, height, height);
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}

public class JamTeamUpText : MonoBehaviour
{
    static readonly Color BodyColor = new Color(0.9f, 0.9f, 0.95f);

    Button linkButton;
    Text linkLabel;
    Image underline;

    public void Build(RectTransform parent, string body)
    {
        var words = body.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            if (word == "Discord")
                AddDiscord(parent);
            else
                AddWord(parent, word);
        }

        Refresh();
    }

    void AddWord(RectTransform parent, string word)
    {
        var label = UiBuilder.Label(parent, "W", word, 16, BodyColor, TextAnchor.MiddleLeft, false);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        float w = Mathf.Max(8f, label.preferredWidth);
        var rt = label.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w, 22f);
        UiBuilder.LayoutWidth(label, w, w);
        UiBuilder.Layout(label, 22f, 22f);
    }

    void AddDiscord(RectTransform parent)
    {
        linkButton = UiBuilder.Button(parent, "Discord", Color.clear);
        var rt = linkButton.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);

        linkLabel = UiBuilder.Label(rt, "T", "Discord", 16, BodyColor, TextAnchor.MiddleCenter, false);
        linkLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        float w = Mathf.Max(12f, linkLabel.preferredWidth);
        rt.sizeDelta = new Vector2(w, 22f);
        UiBuilder.LayoutWidth(linkButton, w, w);
        UiBuilder.Layout(linkButton, 22f, 22f);

        var lrt = linkLabel.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        underline = UiBuilder.Panel(rt, "U", UiBuilder.LinkBlue);
        underline.raycastTarget = false;
        var urt = underline.rectTransform;
        urt.anchorMin = new Vector2(0f, 0f);
        urt.anchorMax = new Vector2(1f, 0f);
        urt.pivot = new Vector2(0.5f, 0f);
        urt.sizeDelta = new Vector2(0f, 1.5f);
        urt.anchoredPosition = new Vector2(0f, 2f);

        var colors = linkButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.disabledColor = Color.white;
        linkButton.colors = colors;
        UiBuilder.BindClick(linkButton, () => DesktopController.Instance.OpenDiscord("brackeys", "b_findTeam"));
    }

    public void Refresh()
    {
        bool on = GameState.Instance.HasFlag("joinBrackeys");
        if (linkLabel != null)
            linkLabel.color = on ? UiBuilder.LinkBlue : BodyColor;
        if (underline != null)
            underline.enabled = on;
        if (linkButton != null)
        {
            linkButton.interactable = on;
            var img = linkButton.GetComponent<Image>();
            if (img != null)
                img.raycastTarget = on;
        }
    }
}

public class SimpleFlowLayout : MonoBehaviour
{
    public float spacingX = 6f;
    public float lineHeight = 22f;

    void LateUpdate()
    {
        Relayout();
    }

    void Relayout()
    {
        var rt = (RectTransform)transform;
        float maxW = rt.rect.width;
        if (maxW < 8f)
            return;

        float x = 0f;
        float y = 0f;
        int lines = 1;
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = (RectTransform)transform.GetChild(i);
            float w = LayoutUtility.GetPreferredWidth(child);
            if (w < 1f)
                w = child.sizeDelta.x;
            if (x > 0.01f && x + w > maxW)
            {
                x = 0f;
                y -= lineHeight;
                lines++;
            }

            child.anchorMin = new Vector2(0f, 1f);
            child.anchorMax = new Vector2(0f, 1f);
            child.pivot = new Vector2(0f, 1f);
            child.sizeDelta = new Vector2(w, lineHeight);
            child.anchoredPosition = new Vector2(x, y);
            x += w + spacingX;
        }

        float prefH = Mathf.Max(lineHeight, lines * lineHeight);
        var le = GetComponent<LayoutElement>();
        if (le != null)
        {
            le.minHeight = prefH;
            le.preferredHeight = prefH;
        }
    }
}
