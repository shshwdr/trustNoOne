using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DiscordApp : MonoBehaviour
{
    static readonly Color ServerBg = new Color(0.12f, 0.12f, 0.13f);
    static readonly Color ChannelBg = new Color(0.17f, 0.18f, 0.19f);
    static readonly Color ChatBg = new Color(0.19f, 0.20f, 0.22f);
    static readonly Color InputBg = new Color(0.22f, 0.23f, 0.25f);
    static readonly Color Highlight = new Color(0.25f, 0.26f, 0.29f);
    static readonly Color TextMain = new Color(0.95f, 0.96f, 0.96f);
    static readonly Color TextMute = new Color(0.58f, 0.61f, 0.65f);
    static readonly Color Online = new Color(0.14f, 0.65f, 0.35f);

    const float ServerW = 56f;
    const float ChannelW = 196f;
    const float MemberW = 168f;
    const float UserBarH = 44f;
    const float ChatHeadH = 36f;
    const float InputH = 56f;

    RectTransform root;
    RectTransform serverList;
    RectTransform channelList;
    RectTransform messageList;
    RectTransform memberList;
    Text chatTitle;
    Text composerText;
    Image caret;
    bool composerFocused;
    float caretBlink;
    string currentServer;
    string currentChannel;
    DiscordMessageInfo draft;
    string[] draftWords = new string[0];
    int filledWords;

    public void Build(RectTransform content)
    {
        root = content;
        var bg = content.GetComponent<Image>();
        if (bg != null)
            bg.color = ChatBg;

        serverList = Column(content, "Servers", ServerBg, 0f, ServerW, true);
        channelList = Column(content, "Channels", ChannelBg, ServerW, ChannelW, true);
        var chat = Column(content, "Chat", ChatBg, ServerW + ChannelW, -1f, false);
        memberList = Column(content, "Members", ChannelBg, 0f, MemberW, false);
        var memberRt = memberList;
        memberRt.anchorMin = new Vector2(1f, 0f);
        memberRt.anchorMax = new Vector2(1f, 1f);
        memberRt.pivot = new Vector2(1f, 0.5f);
        memberRt.anchoredPosition = Vector2.zero;
        memberRt.sizeDelta = new Vector2(MemberW, 0f);
        memberRt.offsetMin = new Vector2(-MemberW, 0f);
        memberRt.offsetMax = Vector2.zero;

        var chatRt = chat;
        chatRt.offsetMin = new Vector2(ServerW + ChannelW, 0f);
        chatRt.offsetMax = new Vector2(-MemberW, 0f);

        BuildUserBar();
        BuildChatChrome(chat);
        RefreshServers();
        var first = CSVLoader.Instance.discordServers.FirstOrDefault(s => s.visibleAtBeginning);
        if (first != null)
            SelectServer(first.identifier, null);
    }

    public void ResetToInitial()
    {
        filledWords = 0;
        var first = CSVLoader.Instance.discordServers.FirstOrDefault(s => s.visibleAtBeginning);
        if (first != null)
            SelectServer(first.identifier, null);
    }

    public void Open(string serverId, string channelId)
    {
        if (string.IsNullOrEmpty(serverId))
            ResetToInitial();
        else
            SelectServer(serverId, channelId);
    }

    RectTransform Column(RectTransform parent, string name, Color color, float left, float width, bool fromLeft)
    {
        var img = UiBuilder.Panel(parent, name, color);
        var rt = img.rectTransform;
        if (fromLeft)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(left, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
        }
        else if (width < 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
        }
        return rt;
    }

    void BuildUserBar()
    {
        var bar = UiBuilder.Panel(channelList, "Me", new Color(0.14f, 0.15f, 0.16f));
        var rt = bar.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, UserBarH);
        rt.anchoredPosition = Vector2.zero;

        var avatar = UiBuilder.Panel(bar.transform, "Avatar", Color.white);
        avatar.sprite = AppIconUtil.LoadDiscord("Flavedo");
        avatar.preserveAspect = true;
        var art = avatar.rectTransform;
        art.anchorMin = new Vector2(0f, 0.5f);
        art.anchorMax = new Vector2(0f, 0.5f);
        art.pivot = new Vector2(0.5f, 0.5f);
        art.sizeDelta = new Vector2(28f, 28f);
        art.anchoredPosition = new Vector2(22f, 0f);

        var ring = UiBuilder.Panel(avatar.transform, "OnlineRing", new Color(0.14f, 0.15f, 0.16f));
        ring.raycastTarget = false;
        var rrt = ring.rectTransform;
        rrt.anchorMin = new Vector2(0f, 0f);
        rrt.anchorMax = new Vector2(0f, 0f);
        rrt.pivot = new Vector2(0.5f, 0.5f);
        rrt.sizeDelta = new Vector2(11f, 11f);
        rrt.anchoredPosition = new Vector2(3f, 3f);

        var online = UiBuilder.Panel(avatar.transform, "Online", Online);
        online.raycastTarget = false;
        var ort = online.rectTransform;
        ort.anchorMin = new Vector2(0f, 0f);
        ort.anchorMax = new Vector2(0f, 0f);
        ort.pivot = new Vector2(0.5f, 0.5f);
        ort.sizeDelta = new Vector2(7f, 7f);
        ort.anchoredPosition = new Vector2(3f, 3f);

        var name = UiBuilder.Label(bar.transform, "Name", "Flavedo", 14, TextMain, TextAnchor.MiddleLeft);
        name.rectTransform.anchorMin = Vector2.zero;
        name.rectTransform.anchorMax = Vector2.one;
        name.rectTransform.offsetMin = new Vector2(44f, 0f);
        name.rectTransform.offsetMax = new Vector2(-8f, 0f);
    }

    void BuildChatChrome(RectTransform chat)
    {
        var head = UiBuilder.Panel(chat, "Head", new Color(0.19f, 0.20f, 0.22f));
        UiBuilder.AnchorFillWidth(head.rectTransform, 0f, ChatHeadH);
        chatTitle = UiBuilder.Label(head.transform, "Title", "# channel", 16, TextMain, TextAnchor.MiddleLeft);
        chatTitle.rectTransform.anchorMin = Vector2.zero;
        chatTitle.rectTransform.anchorMax = Vector2.one;
        chatTitle.rectTransform.offsetMin = new Vector2(12f, 0f);
        chatTitle.rectTransform.offsetMax = new Vector2(-8f, 0f);

        var input = UiBuilder.Panel(chat, "Input", InputBg);
        var irt = input.rectTransform;
        irt.anchorMin = new Vector2(0f, 0f);
        irt.anchorMax = new Vector2(1f, 0f);
        irt.pivot = new Vector2(0.5f, 0f);
        irt.anchoredPosition = new Vector2(0f, 8f);
        irt.sizeDelta = new Vector2(-20f, InputH);
        var catcher = input.gameObject.AddComponent<DiscordComposer>();
        catcher.app = this;
        composerText = UiBuilder.Label(input.transform, "Draft", "Message", 15, TextMute, TextAnchor.MiddleLeft, true);
        composerText.raycastTarget = false;
        composerText.rectTransform.anchorMin = Vector2.zero;
        composerText.rectTransform.anchorMax = Vector2.one;
        composerText.rectTransform.offsetMin = new Vector2(12f, 4f);
        composerText.rectTransform.offsetMax = new Vector2(-12f, -4f);

        caret = UiBuilder.Panel(composerText.transform, "Caret", TextMain);
        caret.raycastTarget = false;
        var crt = caret.rectTransform;
        crt.anchorMin = new Vector2(0f, 0.18f);
        crt.anchorMax = new Vector2(0f, 0.82f);
        crt.pivot = new Vector2(0f, 0.5f);
        crt.sizeDelta = new Vector2(1.5f, 0f);
        crt.anchoredPosition = Vector2.zero;
        caret.gameObject.SetActive(false);

        var scroll = UiBuilder.Scroll(chat, "Messages", out messageList);
        var srt = scroll.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(0f, InputH + 10f);
        srt.offsetMax = new Vector2(0f, -ChatHeadH);
        scroll.GetComponent<Image>().color = Color.clear;
    }

    void RefreshServers()
    {
        ClearKids(serverList);

        float y = -8f;
        foreach (var server in CSVLoader.Instance.discordServers)
        {
            if (!server.visibleAtBeginning)
                continue;
            var btn = UiBuilder.Button(serverList, server.identifier, Color.clear);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(40f, 40f);
            rt.anchoredPosition = new Vector2(0f, y);
            var icon = UiBuilder.Panel(btn.transform, "Icon", Color.white);
            icon.sprite = AppIconUtil.LoadDiscord(server.identifier);
            icon.preserveAspect = true;
            UiBuilder.Stretch(icon.rectTransform);
            var captured = server.identifier;
            UiBuilder.BindClick(btn, () => SelectServer(captured, null));
            y -= 48f;
        }
    }

    void SelectServer(string serverId, string channelId)
    {
        currentServer = serverId;
        RefreshChannels();
        var channels = VisibleChannels(serverId);
        var pick = channels.FirstOrDefault(c => c.channelIdentifier == channelId) ?? channels.FirstOrDefault();
        if (pick != null)
            SelectChannel(pick.channelIdentifier);
        else
        {
            currentChannel = null;
            RefreshMessages();
            RefreshMembers();
        }
    }

    List<DiscordChannelInfo> VisibleChannels(string serverId)
    {
        return CSVLoader.Instance.discordChannels
            .Where(c => c.server == serverId && c.visibleAtBeginning)
            .ToList();
    }

    void RefreshChannels()
    {
        ClearKids(channelList, "Me");

        var server = CSVLoader.Instance.discordServers.FirstOrDefault(s => s.identifier == currentServer);
        var title = UiBuilder.Label(channelList, "ServerName", server != null ? server.name : "", 15, TextMain, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(0f, 36f);
        trt.anchoredPosition = Vector2.zero;
        trt.offsetMin = new Vector2(10f, trt.offsetMin.y);

        float y = -40f;
        foreach (var channel in VisibleChannels(currentServer))
        {
            bool on = channel.channelIdentifier == currentChannel;
            var btn = UiBuilder.Button(channelList, channel.channelIdentifier, on ? Highlight : Color.clear);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-12f, 28f);
            rt.anchoredPosition = new Vector2(0f, y);
            var label = UiBuilder.Label(btn.transform, "N", "#  " + channel.name, 14, on ? TextMain : TextMute, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(8f, 0f);
            label.rectTransform.offsetMax = new Vector2(-4f, 0f);
            var captured = channel.channelIdentifier;
            UiBuilder.BindClick(btn, () => SelectChannel(captured));
            y -= 30f;
        }
    }

    void SelectChannel(string channelId)
    {
        currentChannel = channelId;
        var ch = CSVLoader.Instance.discordChannels.FirstOrDefault(c => c.channelIdentifier == channelId);
        if (chatTitle != null)
            chatTitle.text = "#  " + (ch != null ? ch.name : channelId);
        PrepareDraft();
        RefreshChannels();
        RefreshMessages();
        RefreshMembers();
        RefreshComposer();
    }

    IEnumerable<DiscordMessageInfo> VisibleMessages()
    {
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg.channel != currentChannel)
                continue;
            if (msg.sender == "me")
            {
                if (GameState.Instance.WasDiscordSent(msg.identifier))
                    yield return msg;
                continue;
            }
            if (!string.IsNullOrWhiteSpace(msg.visibleAt) && !GameState.Instance.HasFlag(msg.visibleAt))
                continue;
            yield return msg;
        }
    }

    void RefreshMessages()
    {
        if (messageList == null)
            return;
        ClearKids(messageList);

        foreach (var msg in VisibleMessages())
            AddMessageRow(msg);
    }

    void AddMessageRow(DiscordMessageInfo msg)
    {
        var row = UiBuilder.Panel(messageList, "M" + msg.identifier, Color.clear);
        float h = 28f + Mathf.Max(36f, 16f + msg.message.Length / 2.4f);
        UiBuilder.Layout(row, h, h);

        var avatar = UiBuilder.Panel(row.transform, "A", Color.white);
        avatar.sprite = AppIconUtil.LoadDiscord(msg.sender);
        avatar.preserveAspect = true;
        var art = avatar.rectTransform;
        art.anchorMin = new Vector2(0f, 1f);
        art.anchorMax = new Vector2(0f, 1f);
        art.pivot = new Vector2(0.5f, 1f);
        art.sizeDelta = new Vector2(32f, 32f);
        art.anchoredPosition = new Vector2(22f, -6f);

        var name = UiBuilder.Label(row.transform, "N", AppIconUtil.DisplayName(msg.sender), 14, Color.white, TextAnchor.UpperLeft);
        name.fontStyle = FontStyle.Bold;
        name.rectTransform.anchorMin = new Vector2(0f, 1f);
        name.rectTransform.anchorMax = new Vector2(1f, 1f);
        name.rectTransform.offsetMin = new Vector2(46f, -22f);
        name.rectTransform.offsetMax = new Vector2(-8f, -4f);

        if (!string.IsNullOrEmpty(msg.time))
        {
            var time = UiBuilder.Label(row.transform, "T", msg.time, 11, TextMute, TextAnchor.UpperRight);
            time.rectTransform.anchorMin = new Vector2(1f, 1f);
            time.rectTransform.anchorMax = new Vector2(1f, 1f);
            time.rectTransform.pivot = new Vector2(1f, 1f);
            time.rectTransform.sizeDelta = new Vector2(80f, 18f);
            time.rectTransform.anchoredPosition = new Vector2(-8f, -4f);
        }

        var body = UiBuilder.Label(row.transform, "B", msg.message, 14, TextMain, TextAnchor.UpperLeft, true);
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(46f, 4f);
        body.rectTransform.offsetMax = new Vector2(-8f, -22f);
    }

    void RefreshMembers()
    {
        ClearKids(memberList);

        var names = CSVLoader.Instance.discordMessages
            .Where(m => m.channel == currentChannel)
            .Select(m => AppIconUtil.DisplayName(m.sender))
            .Distinct()
            .ToList();

        var header = UiBuilder.Label(memberList, "H", "Members  " + names.Count, 13, TextMute, TextAnchor.MiddleLeft);
        var hrt = header.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = Vector2.zero;
        hrt.sizeDelta = new Vector2(0f, 26f);
        hrt.offsetMin = new Vector2(10f, hrt.offsetMin.y);
        hrt.offsetMax = new Vector2(-8f, hrt.offsetMax.y);

        float y = -30f;
        foreach (var person in names)
        {
            var row = UiBuilder.Panel(memberList, person, Color.clear);
            row.raycastTarget = false;
            var rt = row.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 30f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(8, 6, 4, 4);
            rowLayout.spacing = 8f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            var avatar = UiBuilder.Panel(row.transform, "A", Color.white);
            avatar.raycastTarget = false;
            avatar.sprite = AppIconUtil.LoadDiscord(person);
            avatar.preserveAspect = true;
            var art = avatar.rectTransform;
            art.anchorMin = new Vector2(0f, 0.5f);
            art.anchorMax = new Vector2(0f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(22f, 22f);
            UiBuilder.Layout(avatar, 22f, 22f);
            UiBuilder.LayoutWidth(avatar, 22f, 22f);

            var name = UiBuilder.Label(row.transform, "N", person, 13, TextMain, TextAnchor.MiddleLeft, false);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0.5f);
            nrt.anchorMax = new Vector2(0f, 0.5f);
            nrt.pivot = new Vector2(0f, 0.5f);
            nrt.sizeDelta = new Vector2(120f, 22f);
            UiBuilder.Layout(name, 22f, 22f);
            y -= 30f;
        }
    }

    void PrepareDraft()
    {
        draft = CSVLoader.Instance.discordMessages.FirstOrDefault(m =>
            m.channel == currentChannel && m.sender == "me" && !GameState.Instance.WasDiscordSent(m.identifier));
        draftWords = draft == null
            ? new string[0]
            : draft.message.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        filledWords = 0;
    }

    void RefreshComposer()
    {
        if (composerText == null)
            return;
        if (draft == null)
        {
            composerText.text = "Message #" + ChannelName();
            composerText.color = TextMute;
            return;
        }

        if (filledWords <= 0)
        {
            composerText.text = "Message #" + ChannelName();
            composerText.color = TextMute;
        }
        else
        {
            composerText.text = string.Join(" ", draftWords.Take(filledWords));
            composerText.color = TextMain;
        }
    }

    string ChannelName()
    {
        var ch = CSVLoader.Instance.discordChannels.FirstOrDefault(c => c.channelIdentifier == currentChannel);
        return ch != null ? ch.name : "";
    }

    public void FocusComposer()
    {
        composerFocused = true;
        caretBlink = 0f;
        PlaceCaret();
        if (caret != null)
            caret.gameObject.SetActive(true);
    }

    bool IsWindowFront()
    {
        var window = GetComponentInParent<WindowView>();
        if (window == null || !window.gameObject.activeInHierarchy)
            return false;
        return window.transform.parent == null || window.transform.GetSiblingIndex() == window.transform.parent.childCount - 1;
    }

    void Update()
    {
        if (!IsWindowFront())
        {
            composerFocused = false;
            if (caret != null)
                caret.gameObject.SetActive(false);
            return;
        }

        if (!composerFocused && !string.IsNullOrEmpty(Input.inputString))
            FocusComposer();

        if (composerFocused)
        {
            caretBlink += Time.unscaledDeltaTime;
            if (caret != null)
                caret.gameObject.SetActive(Mathf.Repeat(caretBlink, 1f) < 0.53f);
            PlaceCaret();
            HandleComposerInput();
        }
        else if (caret != null)
            caret.gameObject.SetActive(false);
    }

    void PlaceCaret()
    {
        if (caret == null || composerText == null)
            return;
        float x = 0f;
        if (filledWords > 0)
        {
            var settings = composerText.GetGenerationSettings(composerText.rectTransform.rect.size);
            composerText.cachedTextGenerator.Populate(composerText.text, settings);
            var chars = new List<UICharInfo>();
            composerText.cachedTextGenerator.GetCharacters(chars);
            if (chars.Count > 0)
            {
                var last = chars[chars.Count - 1];
                x = last.cursorPos.x + last.charWidth;
            }
            else
                x = composerText.preferredWidth;
        }
        caret.rectTransform.anchoredPosition = new Vector2(Mathf.Max(0f, x + 1f), 0f);
    }

    public void HandleComposerInput()
    {
        if (!composerFocused || draft == null || !isActiveAndEnabled)
            return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            TrySend();
            return;
        }

        if (string.IsNullOrEmpty(Input.inputString))
            return;
        foreach (var c in Input.inputString)
        {
            if (c == '\n' || c == '\r')
                TrySend();
            else if (!char.IsControl(c) && filledWords < draftWords.Length)
            {
                filledWords++;
                RefreshComposer();
                caretBlink = 0f;
                PlaceCaret();
            }
        }
    }

    void TrySend()
    {
        if (draft == null || filledWords < draftWords.Length)
            return;
        GameState.Instance.MarkDiscordSent(draft.identifier);
        PrepareDraft();
        RefreshMessages();
        RefreshMembers();
        RefreshComposer();
    }

    static void ClearKids(Transform parent, string keep = null)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            if (keep != null && child.name == keep)
                continue;
            Object.DestroyImmediate(child.gameObject);
        }
    }
}

public class DiscordComposer : MonoBehaviour, IPointerClickHandler
{
    public DiscordApp app;

    public void OnPointerClick(PointerEventData eventData)
    {
        app?.FocusComposer();
    }
}
