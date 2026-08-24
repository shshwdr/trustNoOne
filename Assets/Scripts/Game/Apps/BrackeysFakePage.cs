using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class BrackeysFakePage
{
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

        var join = UiBuilder.Button(box.transform, "JoinNow", new Color(0.15f, 0.9f, 0.95f));
        UiBuilder.Layout(join, 36f, 36f);
        var joinLabel = UiBuilder.Label(join.transform, "Label", "Join Now", 18, Color.black, TextAnchor.MiddleCenter);
        joinLabel.fontStyle = FontStyle.Bold;
        Fill(joinLabel.rectTransform);
        UiBuilder.BindClick(join, () =>
        {
            GameState.Instance.SetFlag("joinBrackeys");
            joinLabel.text = "Joined";
            join.interactable = false;
        });

        AddText(content, "3... 2... 1 week to make a game!", 22, Color.white, FontStyle.Bold, 32f);
        AddText(content, "The Brackeys Game Jam runs twice a year and is a fun way to try out ideas, meet other devs and talk about your games and their progress. The game you make must be based on the jam theme which is announced when the jam starts.", 16, new Color(0.9f, 0.9f, 0.95f), FontStyle.Normal, 90f);
        AddText(content, "Can I team up? 🤝", 22, Color.white, FontStyle.Bold, 32f);
        AddTeamUp(content);
        AddText(content, "The theme for the jam is:", 18, Color.white, FontStyle.Bold, 28f);
        AddText(content, "Trust No One", 26, new Color(0.4f, 1f, 1f), FontStyle.Bold, 36f);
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

    static void AddTeamUp(RectTransform parent)
    {
        var label = UiBuilder.Label(
            parent,
            "TeamUp",
            "Teams are allowed and encouraged! Visit the jam_find_a_team channel on <color=#2B6BFF><u>Discord</u></color> to find someone to team up with. We recommend that you keep your team under 4 members; It can be hard to coordinate more in just a week. Other than what we recommend, there is no team size restriction.",
            16,
            new Color(0.9f, 0.9f, 0.95f),
            TextAnchor.UpperCenter,
            true);
        label.supportRichText = true;
        label.raycastTarget = true;
        var fitter = label.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        UiBuilder.Layout(label, 110f, 110f);
        label.gameObject.AddComponent<BrackeysDiscordLink>();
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

public class BrackeysDiscordLink : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        DesktopController.Instance.OpenDiscord("brackeys", "b_findTeam");
    }
}
