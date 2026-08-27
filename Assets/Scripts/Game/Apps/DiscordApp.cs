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
    static readonly Color InputDisabled = new Color(0.15f, 0.16f, 0.17f);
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
    ScrollRect messageScroll;
    readonly HashSet<string> shownMessageIds = new HashSet<string>();
    string messagesChannelId;
    RectTransform memberList;
    Text chatTitle;
    Text composerText;
    Image caret;
    Image composerBg;
    DiscordComposer composerCatcher;
    bool composerFocused;
    float caretBlink;
    string currentServer;
    string currentChannel;
    DiscordMessageInfo draft;
    string[] draftWords = new string[0];
    int filledWords;
    string lastViewKey;

    public bool BlocksDayCheat => composerFocused && draft != null;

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
        memberList.gameObject.AddComponent<RectMask2D>();

        var chatRt = chat;
        chatRt.offsetMin = new Vector2(ServerW + ChannelW, 0f);
        chatRt.offsetMax = new Vector2(-MemberW, 0f);

        BuildUserBar();
        BuildChatChrome(chat);
        RefreshServers();
        OpenFirstVisible();
        lastViewKey = GameState.Instance.DiscordViewKey();
    }

    public void ResetToInitial()
    {
        filledWords = 0;
        OpenFirstVisible();
    }

    public void Open(string serverId, string channelId)
    {
        if (string.IsNullOrEmpty(serverId) || !GameState.Instance.ServerIsVisible(serverId))
            OpenFirstVisible();
        else
            SelectServer(serverId, channelId);
    }

    void OpenFirstVisible()
    {
        var first = CSVLoader.Instance.discordServers.FirstOrDefault(s => GameState.Instance.ServerIsVisible(s.identifier));
        if (first != null)
            SelectServer(first.identifier, null);
        else
        {
            currentServer = null;
            currentChannel = null;
            RefreshMessages();
            RefreshChannels();
            RefreshServers();
            RefreshMembers();
            RefreshComposer();
        }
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

        composerBg = UiBuilder.Panel(chat, "Input", InputBg);
        var irt = composerBg.rectTransform;
        irt.anchorMin = new Vector2(0f, 0f);
        irt.anchorMax = new Vector2(1f, 0f);
        irt.pivot = new Vector2(0.5f, 0f);
        irt.anchoredPosition = new Vector2(0f, 8f);
        irt.sizeDelta = new Vector2(-20f, InputH);
        composerCatcher = composerBg.gameObject.AddComponent<DiscordComposer>();
        composerCatcher.app = this;
        composerText = UiBuilder.Label(composerBg.transform, "Draft", "Message", 15, TextMute, TextAnchor.MiddleLeft, true);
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
        messageScroll = scroll;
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
            if (!GameState.Instance.ServerIsVisible(server.identifier))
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
            if (GameState.Instance.ServerHasUnread(server.identifier))
                UiBuilder.UnreadDot(btn.transform, 22f, new Vector2(-1f, 1f));
            var captured = server.identifier;
            UiBuilder.BindClick(btn, () => SelectServer(captured, null));
            y -= 48f;
        }
    }

    void SelectServer(string serverId, string channelId)
    {
        currentServer = serverId;
        var channels = VisibleChannels(serverId);
        var pick = channels.FirstOrDefault(c => c.channelIdentifier == channelId) ?? channels.FirstOrDefault();
        if (pick != null)
            SelectChannel(pick.channelIdentifier);
        else
        {
            currentChannel = null;
            RefreshMessages();
            RefreshChannels();
            RefreshServers();
            RefreshMembers();
            RefreshComposer();
        }
    }

    List<DiscordChannelInfo> VisibleChannels(string serverId)
    {
        return CSVLoader.Instance.discordChannels
            .Where(c => c.server == serverId && GameState.Instance.ChannelIsVisible(c.channelIdentifier))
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
            label.rectTransform.offsetMax = new Vector2(-14f, 0f);
            if (GameState.Instance.ChannelHasUnread(channel.channelIdentifier))
                UiBuilder.UnreadDot(btn.transform, 18f, new Vector2(-6f, 4f));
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
        RefreshMessages();
        PrepareDraft();
        RefreshChannels();
        RefreshServers();
        RefreshMembers();
        RefreshComposer();
        lastViewKey = GameState.Instance.DiscordViewKey();
    }

    IEnumerable<DiscordMessageInfo> VisibleMessages()
    {
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg.channel != currentChannel)
                continue;
            if (GameState.Instance.IsDiscordRevealed(msg) && GameState.Instance.HasDiscordContent(msg))
                yield return msg;
        }
    }

    void RefreshMessages()
    {
        if (messageList == null)
            return;

        if (messagesChannelId != currentChannel)
        {
            shownMessageIds.Clear();
            messagesChannelId = currentChannel;
        }

        var visible = new List<DiscordMessageInfo>(VisibleMessages());
        bool shouldScroll = false;
        foreach (var msg in visible)
        {
            if (shownMessageIds.Contains(msg.identifier))
                continue;
            if (!msg.IsNoScroll)
                shouldScroll = true;
        }

        ClearKids(messageList);
        shownMessageIds.Clear();
        foreach (var msg in visible)
        {
            AddMessageRow(msg);
            shownMessageIds.Add(msg.identifier);
            if (GameState.Instance.IsDiscordUnread(msg))
                GameState.Instance.MarkDiscordRead(msg.identifier);
        }

        if (shouldScroll)
            ScrollMessagesToBottom();
    }

    void ScrollMessagesToBottom()
    {
        if (messageScroll == null || messageList == null)
            return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(messageList);
        messageScroll.verticalNormalizedPosition = 0f;
    }

    void AddMessageRow(DiscordMessageInfo msg)
    {
        if (msg != null && msg.IsAddIcon)
            GameState.Instance.UnlockExtraDesktopIcon();

        if (TryParseTeamInvite(msg.message, out var inviteServerId))
        {
            AddTeamInviteRow(msg, inviteServerId);
            return;
        }

        if (msg.sender == "system")
        {
            AddSystemMessageRow(msg);
            return;
        }

        var images = msg.Images;
        var audios = msg.Audios;
        const float imgW = 240f;
        float textH = Mathf.Max(28f, 18f + (msg.message ?? "").Length / 2.4f);
        var sprites = new List<Sprite>();
        float imagesH = 0f;
        foreach (var imageName in images)
        {
            var sprite = AppIconUtil.LoadDiscordImage(imageName);
            sprites.Add(sprite);
            if (sprite != null)
            {
                float aspect = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
                imagesH += Mathf.Clamp(imgW * aspect, 72f, 160f) + 8f;
            }
            else
                imagesH += 128f;
        }
        float audioH = audios.Count * 40f;
        float mediaH = imagesH + audioH;
        float h = 30f + textH + mediaH;

        var row = UiBuilder.Panel(messageList, "M" + msg.identifier, Color.clear);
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

        var body = UiBuilder.Label(row.transform, "B", "", 14, TextMain, TextAnchor.UpperLeft, true);
        body.raycastTarget = true;
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(46f, 4f + mediaH);
        body.rectTransform.offsetMax = new Vector2(-8f, -22f);
        FillDiscordMessageBody(body, msg.message ?? "");
        var bodyHit = body.gameObject.AddComponent<DiscordInspectTarget>();
        bodyHit.Bind("discordMessage", msg.identifier);

        float y = 6f;
        for (int i = audios.Count - 1; i >= 0; i--)
        {
            AddAudioButton(row.transform, audios[i], y);
            y += 40f;
        }
        for (int i = images.Count - 1; i >= 0; i--)
        {
            var sprite = sprites[i];
            float imgH = 120f;
            if (sprite != null)
            {
                float aspect = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
                imgH = Mathf.Clamp(imgW * aspect, 72f, 160f);
            }
            var picture = UiBuilder.Panel(row.transform, "Img" + i, Color.white);
            picture.sprite = sprite;
            picture.preserveAspect = true;
            picture.raycastTarget = true;
            if (sprite == null)
                picture.color = new Color(0.22f, 0.23f, 0.25f);
            var prt = picture.rectTransform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(0f, 0f);
            prt.pivot = new Vector2(0f, 0f);
            prt.sizeDelta = new Vector2(imgW, imgH);
            prt.anchoredPosition = new Vector2(46f, y);
            var hit = picture.gameObject.AddComponent<DiscordInspectTarget>();
            hit.Bind("discordImage", images[i]);
            y += imgH + 8f;
        }
    }

    static readonly Color SystemText = new Color(0.35f, 0.36f, 0.38f);
    static readonly Color InviteBg = new Color(0.12f, 0.13f, 0.14f);
    static readonly Color InviteBtn = new Color(0.14f, 0.50f, 0.28f);

    void AddSystemMessageRow(DiscordMessageInfo msg)
    {
        float textH = Mathf.Max(22f, 16f + (msg.message ?? "").Length / 3f);
        float h = 12f + textH;
        var row = UiBuilder.Panel(messageList, "M" + msg.identifier, Color.clear);
        UiBuilder.Layout(row, h, h);

        var body = UiBuilder.Label(row.transform, "B", msg.message ?? "", 13, SystemText, TextAnchor.MiddleLeft, true);
        body.fontStyle = FontStyle.Italic;
        body.raycastTarget = true;
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(16f, 4f);
        body.rectTransform.offsetMax = new Vector2(-12f, -4f);
        var bodyHit = body.gameObject.AddComponent<DiscordInspectTarget>();
        bodyHit.Bind("discordMessage", msg.identifier);
    }

    void AddTeamInviteRow(DiscordMessageInfo msg, string serverId)
    {
        const float cardH = 148f;
        const float cardW = 280f;
        float top = msg.sender == "system" ? 8f : 28f;
        float h = top + cardH + 10f;

        var row = UiBuilder.Panel(messageList, "M" + msg.identifier, Color.clear);
        UiBuilder.Layout(row, h, h);

        float contentLeft = 16f;
        if (msg.sender != "system")
        {
            contentLeft = 46f;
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
        }

        var server = CSVLoader.Instance.discordServers.FirstOrDefault(s => s.identifier == serverId);
        string serverName = server != null && !string.IsNullOrWhiteSpace(server.name) ? server.name : serverId;

        var card = UiBuilder.Panel(row.transform, "Invite", InviteBg);
        var crt = card.rectTransform;
        crt.anchorMin = new Vector2(0f, 1f);
        crt.anchorMax = new Vector2(0f, 1f);
        crt.pivot = new Vector2(0f, 1f);
        crt.sizeDelta = new Vector2(cardW, cardH);
        crt.anchoredPosition = new Vector2(contentLeft, -top);

        var icon = UiBuilder.Panel(card.transform, "Icon", Color.white);
        string iconKey = serverId;
        if (serverId == "brackeys2026")
            iconKey = "brackeys";
        icon.sprite = AppIconUtil.LoadDiscord(iconKey);
        icon.preserveAspect = true;
        var irt = icon.rectTransform;
        irt.anchorMin = new Vector2(0f, 1f);
        irt.anchorMax = new Vector2(0f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.sizeDelta = new Vector2(56f, 56f);
        irt.anchoredPosition = new Vector2(14f, -14f);

        var title = UiBuilder.Label(card.transform, "Name", serverName, 16, Color.white, TextAnchor.UpperLeft, true);
        title.fontStyle = FontStyle.Bold;
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.offsetMin = new Vector2(14f, -96f);
        title.rectTransform.offsetMax = new Vector2(-14f, -76f);

        var go = UiBuilder.Button(card.transform, "Go", InviteBtn);
        var grt = go.GetComponent<RectTransform>();
        grt.anchorMin = new Vector2(0f, 0f);
        grt.anchorMax = new Vector2(1f, 0f);
        grt.pivot = new Vector2(0.5f, 0f);
        grt.sizeDelta = new Vector2(-28f, 36f);
        grt.anchoredPosition = new Vector2(0f, 12f);
        var goLabel = UiBuilder.Label(go.transform, "L", "Go to Server", 15, Color.white, TextAnchor.MiddleCenter);
        goLabel.fontStyle = FontStyle.Bold;
        var glrt = goLabel.rectTransform;
        glrt.anchorMin = Vector2.zero;
        glrt.anchorMax = Vector2.one;
        glrt.offsetMin = Vector2.zero;
        glrt.offsetMax = Vector2.zero;
        var captured = serverId;
        UiBuilder.BindClick(go, () =>
        {
            if (GameState.Instance.AbnormalInspectArmed)
                return;
            DesktopController.Instance.OpenDiscord(captured, null);
        });

        var hit = card.gameObject.AddComponent<DiscordInspectTarget>();
        hit.Bind("discordMessage", msg.identifier);
        card.raycastTarget = true;
    }

    static bool TryParseTeamInvite(string message, out string serverId)
    {
        serverId = null;
        if (string.IsNullOrWhiteSpace(message))
            return false;
        var trimmed = message.Trim();
        if (!trimmed.StartsWith("[teamInvite_") || !trimmed.EndsWith("]"))
            return false;
        serverId = trimmed.Substring("[teamInvite_".Length, trimmed.Length - "[teamInvite_".Length - 1).Trim();
        return !string.IsNullOrEmpty(serverId);
    }

    void AddAudioButton(Transform parent, string audioName, float y)
    {
        var btn = UiBuilder.Button(parent, "Audio_" + audioName, new Color(0.28f, 0.30f, 0.34f));
        var rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(36f, 32f);
        rt.anchoredPosition = new Vector2(46f, y);
        var icon = UiBuilder.Panel(btn.transform, "I", Color.white);
        icon.sprite = AppIconUtil.Speaker();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        UiBuilder.Stretch(icon.rectTransform);
        icon.rectTransform.offsetMin = new Vector2(6f, 4f);
        icon.rectTransform.offsetMax = new Vector2(-6f, -4f);
        var captured = audioName;
        UiBuilder.BindClick(btn, () =>
        {
            if (GameState.Instance.AbnormalInspectArmed)
                return;
            PlayAudio(captured);
        });
        var hit = btn.gameObject.AddComponent<DiscordInspectTarget>();
        hit.Bind("discordAudio", audioName);
    }

    AudioSource audioSource;

    void PlayAudio(string audioName)
    {
        if (string.IsNullOrWhiteSpace(audioName))
            return;
        var clip = Resources.Load<AudioClip>("discordAudio/" + audioName.Trim());
        if (clip == null)
            return;
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.PlayOneShot(clip);
    }

    void RefreshMembers()
    {
        ClearKids(memberList);

        var channelIds = new HashSet<string>();
        foreach (var channel in CSVLoader.Instance.discordChannels)
        {
            if (channel.server == currentServer)
                channelIds.Add(channel.channelIdentifier);
        }

        bool showAllSpeakers = currentServer == "brackeys";
        var names = CSVLoader.Instance.discordMessages
            .Where(m => channelIds.Contains(m.channel)
                && m.sender != "system"
                && !m.IsNoMember
                && (showAllSpeakers || GameState.Instance.IsDiscordRevealed(m)))
            .Select(m => AppIconUtil.DisplayName(m.sender))
            .Distinct()
            .ToList();

        string me = AppIconUtil.DisplayName("me");
        names.RemoveAll(n => n == me);
        names.Insert(0, me);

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
        draft = GameState.Instance.FindReadyDraft(currentChannel);
        draftWords = draft == null
            ? new string[0]
            : draft.ComposerInput.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        filledWords = 0;
    }

    void RefreshComposer()
    {
        if (composerText == null)
            return;

        bool canType = draft != null;
        if (composerBg != null)
        {
            composerBg.color = canType ? InputBg : InputDisabled;
            composerBg.raycastTarget = canType;
        }
        if (composerCatcher != null)
            composerCatcher.enabled = canType;

        if (!canType)
        {
            composerFocused = false;
            if (caret != null)
                caret.gameObject.SetActive(false);
            composerText.text = "Message #" + ChannelName();
            composerText.color = new Color(0.38f, 0.40f, 0.43f);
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
        if (draft == null)
            return;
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
        string viewKey = GameState.Instance.DiscordViewKey();
        if (viewKey != lastViewKey)
        {
            string previousDraft = draft != null ? draft.identifier : null;
            RefreshMessages();
            PrepareDraft();
            if (draft == null || draft.identifier != previousDraft)
                filledWords = 0;
            RefreshChannels();
            RefreshServers();
            RefreshMembers();
            RefreshComposer();
            lastViewKey = GameState.Instance.DiscordViewKey();
        }

        if (!IsWindowFront())
        {
            composerFocused = false;
            if (caret != null)
                caret.gameObject.SetActive(false);
            return;
        }

        if (draft != null && !composerFocused && !string.IsNullOrEmpty(Input.inputString))
            FocusComposer();

        if (composerFocused && draft != null)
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
        RefreshMessages();
        PrepareDraft();
        RefreshChannels();
        RefreshServers();
        RefreshMembers();
        RefreshComposer();
        lastViewKey = GameState.Instance.DiscordViewKey();
    }

    static readonly System.Text.RegularExpressions.Regex AnchorTag =
        new System.Text.RegularExpressions.Regex(@"<a=([^>]+)>(.*?)</a>",
            System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    static void FillDiscordMessageBody(Text body, string raw)
    {
        if (body == null)
            return;
        string firstUrl = null;
        string display = AnchorTag.Replace(raw ?? "", m =>
        {
            string url = m.Groups[1].Value.Trim();
            string label = m.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(firstUrl))
                firstUrl = url;
            if (string.IsNullOrEmpty(label))
                label = url;
            return $"<color=#5B8CFFFF>{label}</color>";
        });
        body.supportRichText = true;
        body.text = display;
        if (!string.IsNullOrEmpty(firstUrl))
        {
            var link = body.gameObject.GetComponent<DiscordMessageLinkClick>();
            if (link == null)
                link = body.gameObject.AddComponent<DiscordMessageLinkClick>();
            link.url = firstUrl;
        }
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

public class DiscordMessageLinkClick : MonoBehaviour, IPointerClickHandler
{
    public string url;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        if (GameState.Instance.AbnormalInspectArmed)
            return;
        if (string.IsNullOrWhiteSpace(url))
            return;
        DesktopController.Instance.OpenUrl(url.Trim());
    }
}

public class DiscordComposer : MonoBehaviour, IPointerClickHandler
{
    public DiscordApp app;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (GameState.Instance.AbnormalInspectArmed)
            return;
        app?.FocusComposer();
    }
}

public class DiscordInspectTarget : MonoBehaviour, IPointerClickHandler
{
    public string type;
    public string identifier;

    public void Bind(string reportType, string reportId)
    {
        type = reportType;
        identifier = reportId;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        if (!GameState.Instance.AbnormalInspectArmed)
            return;
        DesktopController.Instance.ResolveInspectTarget(type, identifier);
    }
}
