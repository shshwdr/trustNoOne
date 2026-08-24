using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

public class GmailApp : MonoBehaviour
{
    RectTransform root;
    GameObject inboxGo;
    GameObject detailGo;

    public void Build(RectTransform content)
    {
        root = content;
        ShowInbox();
    }

    public void ResetToInitial()
    {
        ShowInbox();
    }

    void ShowInbox()
    {
        Clear();
        inboxGo = new GameObject("Inbox", typeof(RectTransform));
        inboxGo.transform.SetParent(root, false);
        UiBuilder.Stretch(inboxGo.GetComponent<RectTransform>());

        var header = UiBuilder.Panel(inboxGo.transform, "Header", new Color(0.85f, 0.22f, 0.18f));
        UiBuilder.AnchorFillWidth(header.rectTransform, 0f, 44f);
        var headerLabel = UiBuilder.Label(header.transform, "InboxLabel", "Inbox", 22, Color.white, TextAnchor.MiddleLeft);
        StretchText(headerLabel.rectTransform, 12f);

        var scroll = UiBuilder.Scroll(inboxGo.transform, "List", out var content);
        UiBuilder.AnchorFillBelow(scroll.GetComponent<RectTransform>(), 44f);

        var mails = CSVLoader.Instance.gmailList;
        for (int i = 0; i < mails.Count; i++)
        {
            var mail = mails[i];
            var bg = i % 2 == 0 ? UiBuilder.RowBg : UiBuilder.RowAlt;
            var row = UiBuilder.Button(content, "Mail_" + mail.identifier, bg);
            UiBuilder.Layout(row, 64f, 64f);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(0f, 64f);

            var sender = UiBuilder.Label(row.transform, "Sender", mail.sender, 18, UiBuilder.TextDark, TextAnchor.UpperLeft);
            sender.fontStyle = FontStyle.Bold;
            sender.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            sender.rectTransform.anchorMax = new Vector2(1f, 1f);
            sender.rectTransform.offsetMin = new Vector2(8f, 0f);
            sender.rectTransform.offsetMax = new Vector2(-8f, -4f);

            var title = UiBuilder.Label(row.transform, "Title", mail.title, 16, new Color(0.25f, 0.25f, 0.25f), TextAnchor.LowerLeft, true);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.55f);
            title.rectTransform.offsetMin = new Vector2(8f, 4f);
            title.rectTransform.offsetMax = new Vector2(-8f, 0f);

            var captured = mail.identifier;
            UiBuilder.BindClick(row, () => OpenMail(captured));
        }
    }

    void OpenMail(string identifier)
    {
        if (!CSVLoader.Instance.gmailInfoMap.TryGetValue(identifier, out var mail))
            return;

        GameState.Instance.SetFlag("openGmailContent_" + identifier);
        ShowDetail(mail);
    }

    void ShowDetail(GmailInfo mail)
    {
        Clear();
        detailGo = new GameObject("Detail", typeof(RectTransform));
        detailGo.transform.SetParent(root, false);
        UiBuilder.Stretch(detailGo.GetComponent<RectTransform>());

        var back = UiBuilder.Button(detailGo.transform, "Back", new Color(0.9f, 0.9f, 0.9f));
        UiBuilder.AnchorFillWidth(back.GetComponent<RectTransform>(), 0f, 36f);
        UiBuilder.Label(back.transform, "BackLabel", "< Inbox", 18, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        StretchText(back.transform.Find("BackLabel").GetComponent<RectTransform>(), 10f);
        UiBuilder.BindClick(back, ShowInbox);

        var scroll = UiBuilder.Scroll(detailGo.transform, "Body", out var content);
        UiBuilder.AnchorFillBelow(scroll.GetComponent<RectTransform>(), 36f);

        AddBlock(content, mail.sender, 20, true);
        AddBlock(content, mail.title, 22, true);
        BuildContent(content, mail.content);
    }

    void AddBlock(RectTransform parent, string text, int size, bool bold)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;
        var label = UiBuilder.Label(parent, "Block", text, size, UiBuilder.TextDark, TextAnchor.UpperLeft, true);
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        var fitter = label.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        UiBuilder.Layout(label, size + 4f);
    }

    void BuildContent(RectTransform parent, string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return;

        var regex = new Regex("<a=([^>]*)>(.*?)</a>", RegexOptions.Singleline);
        int last = 0;
        foreach (Match match in regex.Matches(raw))
        {
            if (match.Index > last)
                AddBlock(parent, raw.Substring(last, match.Index - last).Trim(), 18, false);

            var href = (match.Groups[1].Value ?? "").Trim();
            var label = match.Groups[2].Value;
            if (string.IsNullOrEmpty(href))
            {
                var page = CSVLoader.Instance.FindWebpage(null);
                href = page != null ? page.url : href;
            }

            var linkBtn = UiBuilder.Button(parent, "Link", Color.clear);
            linkBtn.GetComponent<Image>().raycastTarget = true;
            var linkText = UiBuilder.Label(linkBtn.transform, "Text", label, 18, UiBuilder.LinkBlue, TextAnchor.MiddleLeft);
            StretchText(linkText.rectTransform, 0f);
            var underline = UiBuilder.Panel(linkBtn.transform, "Underline", UiBuilder.LinkBlue);
            var urt = underline.rectTransform;
            urt.anchorMin = new Vector2(0f, 0f);
            urt.anchorMax = new Vector2(1f, 0f);
            urt.pivot = new Vector2(0.5f, 0f);
            urt.sizeDelta = new Vector2(0f, 1.5f);
            urt.anchoredPosition = new Vector2(0f, 4f);
            underline.raycastTarget = false;
            UiBuilder.Layout(linkBtn, 28f, 28f);
            var captured = href;
            UiBuilder.BindClick(linkBtn, () => DesktopController.Instance.OpenUrl(captured));

            last = match.Index + match.Length;
        }

        if (last < raw.Length)
            AddBlock(parent, raw.Substring(last).Trim(), 18, false);
    }

    static void StretchText(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, 0f);
        rt.offsetMax = new Vector2(-pad, 0f);
    }

    void Clear()
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            Destroy(root.GetChild(i).gameObject);
        inboxGo = null;
        detailGo = null;
    }
}
