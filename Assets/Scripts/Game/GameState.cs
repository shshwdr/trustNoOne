using System.Collections.Generic;
using UnityEngine;

public class GameState : Singleton<GameState>
{
    public int currentDay = 1;
    public bool shutdownUnlocked;
    public bool clippetUnlocked;
    public float dayBeganAt;

    readonly HashSet<string> flags = new HashSet<string>();
    readonly HashSet<string> sentDiscord = new HashSet<string>();
    readonly HashSet<string> readDiscord = new HashSet<string>();
    readonly Dictionary<string, float> discordCompletedAt = new Dictionary<string, float>();
    readonly Dictionary<string, float> webVisitedAt = new Dictionary<string, float>();
    readonly HashSet<string> foundAbnormals = new HashSet<string>();
    readonly List<string> browserHistory = new List<string>();
    public bool AbnormalInspectArmed;
    public bool InspectClickHandled;

    public const string FlagWindowsSecurityOff = "windowsSecurityOff";
    public const string FlagAddDesktopIcon = "addDesktopIcon";

    public bool DefendDisabledActive => HasFlag(FlagWindowsSecurityOff);
    public bool ExtraDesktopIconVisible => HasFlag(FlagAddDesktopIcon);

    public enum InspectResult
    {
        Ignored,
        Found,
        AlreadyFound,
        Miss
    }

    public IReadOnlyList<string> BrowserHistory => browserHistory;

    public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public bool SetFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag) || flags.Contains(flag))
            return false;
        flags.Add(flag);
        if (flag == "joinBrackeys")
            DesktopController.Instance.ShowClippet("start");
        TodoTracker.Instance.Evaluate();
        return true;
    }

    public void OnDayBegan()
    {
        dayBeganAt = Time.unscaledTime;
    }

    public void ResetAll()
    {
        currentDay = 1;
        shutdownUnlocked = false;
        clippetUnlocked = false;
        dayBeganAt = Time.unscaledTime;
        flags.Clear();
        sentDiscord.Clear();
        readDiscord.Clear();
        discordCompletedAt.Clear();
        webVisitedAt.Clear();
        foundAbnormals.Clear();
        browserHistory.Clear();
        AbnormalInspectArmed = false;
        InspectClickHandled = false;
    }

    public bool WasDiscordSent(string id) => sentDiscord.Contains(id);
    public bool WasDiscordRead(string id) => readDiscord.Contains(id);

    public void MarkDiscordSent(string id)
    {
        if (string.IsNullOrEmpty(id) || sentDiscord.Contains(id))
            return;
        sentDiscord.Add(id);
        discordCompletedAt[id] = Time.unscaledTime;
        SetFlag("discordSend_" + id);
        TryUnlockAddIconFromMessage(id);
        if (DesktopController.hasInitialized())
            DesktopController.Instance.InvalidateUnreadBadges();
    }

    public void MarkDiscordRead(string id)
    {
        if (string.IsNullOrEmpty(id) || readDiscord.Contains(id))
            return;
        readDiscord.Add(id);
        discordCompletedAt[id] = Time.unscaledTime;
        TodoTracker.Instance.Evaluate();
        TryUnlockAddIconFromMessage(id);
        if (DesktopController.hasInitialized())
            DesktopController.Instance.InvalidateUnreadBadges();
    }

    public bool IsDiscordComplete(string id)
    {
        if (string.IsNullOrEmpty(id) || !CSVLoader.Instance.discordMessageMap.TryGetValue(id, out var msg))
            return false;
        return IsDiscordComplete(msg);
    }

    public bool IsDiscordComplete(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        if (msg.sender == "me")
            return WasDiscordSent(msg.identifier);
        return WasDiscordRead(msg.identifier);
    }

    public bool IsDiscordDayOk(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        int day = msg.VisibleDay;
        return day <= 0 || currentDay >= day;
    }

    public bool IsDiscordAfterOk(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        var deps = msg.VisibleAfterMessages;
        for (int i = 0; i < deps.Count; i++)
        {
            if (!IsDiscordComplete(deps[i]))
                return false;
        }
        return IsDiscordOtherAfterOk(msg);
    }

    public bool IsDiscordOtherAfterOk(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        if (string.IsNullOrWhiteSpace(msg.visibleAfterOtherType))
            return true;
        var type = msg.visibleAfterOtherType.Trim();
        var ids = msg.VisibleAfterOtherIdentifiers;
        if (ids.Count == 0)
            return true;
        if (type.Equals("web", System.StringComparison.OrdinalIgnoreCase))
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (!HasVisitedUrl(ids[i]))
                    return false;
            }
            return true;
        }
        Debug.LogWarning("Unknown visibleAfterOtherType: " + type);
        return false;
    }

    public static string NormalizeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "";
        return url.Trim().TrimEnd('/');
    }

    public bool HasVisitedUrl(string url)
    {
        var key = NormalizeUrl(url);
        if (string.IsNullOrEmpty(key))
            return false;
        if (webVisitedAt.ContainsKey(key))
            return true;
        foreach (var visited in browserHistory)
        {
            if (NormalizeUrl(visited) == key)
                return true;
        }
        return false;
    }

    public float DiscordEligibleAt(DiscordMessageInfo msg)
    {
        float t = dayBeganAt;
        if (msg == null)
            return t;
        var deps = msg.VisibleAfterMessages;
        for (int i = 0; i < deps.Count; i++)
        {
            if (discordCompletedAt.TryGetValue(deps[i], out var doneAt))
                t = Mathf.Max(t, doneAt);
        }
        if (!string.IsNullOrWhiteSpace(msg.visibleAfterOtherType)
            && msg.visibleAfterOtherType.Trim().Equals("web", System.StringComparison.OrdinalIgnoreCase))
        {
            var urls = msg.VisibleAfterOtherIdentifiers;
            for (int i = 0; i < urls.Count; i++)
            {
                var key = NormalizeUrl(urls[i]);
                if (webVisitedAt.TryGetValue(key, out var visitedAt))
                    t = Mathf.Max(t, visitedAt);
            }
        }
        return t;
    }

    public bool IsDiscordDelayElapsed(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        if (msg.sender == "me")
            return true;
        float delay = msg.DelaySeconds;
        if (delay <= 0f)
            return true;
        return Time.unscaledTime >= DiscordEligibleAt(msg) + delay;
    }

    public bool IsDiscordUnlocked(DiscordMessageInfo msg)
    {
        return IsDiscordDayOk(msg) && IsDiscordAfterOk(msg) && IsDiscordDelayElapsed(msg);
    }

    public bool IsDiscordRevealed(DiscordMessageInfo msg)
    {
        if (!IsDiscordDayOk(msg) || !IsDiscordAfterOk(msg))
            return false;
        if (msg.sender == "me")
            return WasDiscordSent(msg.identifier);
        if (!IsDiscordDelayElapsed(msg))
            return false;
        return true;
    }

    public bool IsDiscordDraftReady(DiscordMessageInfo msg)
    {
        return msg != null
            && msg.sender == "me"
            && !WasDiscordSent(msg.identifier)
            && IsDiscordDayOk(msg)
            && IsDiscordAfterOk(msg);
    }

    public bool IsDiscordUnread(DiscordMessageInfo msg)
    {
        return msg != null
            && !string.IsNullOrEmpty(msg.identifier)
            && msg.sender != "me"
            && HasDiscordContent(msg)
            && IsDiscordRevealed(msg)
            && !WasDiscordRead(msg.identifier);
    }

    public bool HasDiscordContent(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        return !string.IsNullOrWhiteSpace(msg.message)
            || (msg.Images != null && msg.Images.Count > 0)
            || (msg.Audios != null && msg.Audios.Count > 0)
            || !string.IsNullOrWhiteSpace(msg.attachment);
    }

    public bool MessageDrivesChannel(DiscordMessageInfo msg)
    {
        if (!HasDiscordContent(msg))
            return false;
        return IsDiscordRevealed(msg) || IsDiscordDraftReady(msg);
    }

    public bool ChannelIsVisible(string channelId)
    {
        if (string.IsNullOrEmpty(channelId))
            return false;
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg.channel == channelId && MessageDrivesChannel(msg))
                return true;
        }
        return false;
    }

    public bool ServerIsVisible(string serverId)
    {
        if (string.IsNullOrEmpty(serverId))
            return false;
        foreach (var channel in CSVLoader.Instance.discordChannels)
        {
            if (channel.server == serverId && ChannelIsVisible(channel.channelIdentifier))
                return true;
        }
        return false;
    }

    public bool ChannelHasUnread(string channelId)
    {
        if (string.IsNullOrEmpty(channelId))
            return false;
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg.channel == channelId && IsDiscordUnread(msg))
                return true;
        }
        return false;
    }

    public bool ServerHasUnread(string serverId)
    {
        if (string.IsNullOrEmpty(serverId))
            return false;
        foreach (var channel in CSVLoader.Instance.discordChannels)
        {
            if (channel.server == serverId && ChannelHasUnread(channel.channelIdentifier))
                return true;
        }
        return false;
    }

    public DiscordMessageInfo FindReadyDraft(string channelId)
    {
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg.channel == channelId && IsDiscordDraftReady(msg))
                return msg;
        }
        return null;
    }

    public bool IsGmailUnread(GmailInfo mail)
    {
        if (mail == null || mail.read)
            return false;
        return !HasFlag("openGmailContent_" + mail.identifier);
    }

    public bool HasGmailUnread()
    {
        foreach (var mail in CSVLoader.Instance.gmailList)
        {
            if (IsGmailUnread(mail))
                return true;
        }
        return false;
    }

    public bool HasDiscordAppUnread()
    {
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (IsDiscordUnread(msg))
                return true;
        }
        return false;
    }

    public int AbnormalsTotal(int day)
    {
        int n = 0;
        foreach (var info in CSVLoader.Instance.abnormalList)
        {
            if (info.day == day)
                n++;
        }
        return n;
    }

    public int AbnormalsFound(int day)
    {
        int n = 0;
        foreach (var info in CSVLoader.Instance.abnormalList)
        {
            if (info.day == day && foundAbnormals.Contains(info.Key))
                n++;
        }
        return n;
    }

    public bool AllAbnormalsFoundToday()
    {
        int total = 0;
        int found = 0;
        foreach (var info in CSVLoader.Instance.abnormalList)
        {
            if (!AbnormalDayMatches(info, currentDay))
                continue;
            total++;
            if (foundAbnormals.Contains(info.Key))
                found++;
        }
        return total > 0 && found >= total;
    }

    public AbnormalInfo FindFirstUnfoundAbnormal()
    {
        foreach (var info in CSVLoader.Instance.abnormalList)
        {
            if (!AbnormalDayMatches(info, currentDay))
                continue;
            if (!foundAbnormals.Contains(info.Key))
                return info;
        }
        return null;
    }

    public InspectResult HandleAbnormalTarget(string type, string identifier)
    {
        if (!AbnormalInspectArmed)
            return InspectResult.Ignored;

        InspectClickHandled = true;
        if (string.IsNullOrEmpty(type))
            return InspectResult.Miss;

        AbnormalInfo match = FindAbnormal(type, identifier);
        if (match == null)
            return InspectResult.Miss;

        if (foundAbnormals.Contains(match.Key))
        {
            AbnormalInspectArmed = false;
            return InspectResult.AlreadyFound;
        }

        if (match.type == "defendDisabled" && !HasFlag(FlagWindowsSecurityOff))
            return InspectResult.Miss;

        foundAbnormals.Add(match.Key);
        AbnormalInspectArmed = false;
        if (match.type != "defendDisabled")
            SetFlag(FlagWindowsSecurityOff);
        return InspectResult.Found;
    }

    public AbnormalInfo FindAbnormal(string type, string identifier)
    {
        if (string.IsNullOrEmpty(type))
            return null;
        foreach (var info in CSVLoader.Instance.abnormalList)
        {
            if (!AbnormalDayMatches(info, currentDay))
                continue;
            if (info.type != type)
                continue;
            // CSV identifier empty → match by type only (paperPleaseBuy / notHumanReview)
            if (!string.IsNullOrWhiteSpace(info.identifier)
                && info.identifier != identifier
                && info.identifier != type)
                continue;
            return info;
        }
        return null;
    }

    static bool AbnormalDayMatches(AbnormalInfo info, int day)
    {
        if (info == null)
            return false;
        // day unset in CSV → available any day until filled in
        return info.day <= 0 || info.day == day;
    }

    public bool TryReportAbnormal(string type, string identifier)
    {
        return HandleAbnormalTarget(type, identifier) == InspectResult.Found;
    }

    public string FormatTodoText(TodoInfo todo)
    {
        if (todo == null)
            return "";
        if (todo.IsClippetAbnormalTodo)
            return string.Format(todo.text, AbnormalsFound(currentDay), AbnormalsTotal(currentDay));
        return todo.text;
    }

    public string DiscordViewKey()
    {
        var parts = new List<string>();
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (IsDiscordRevealed(msg))
                parts.Add("v" + msg.identifier);
            if (IsDiscordDraftReady(msg))
                parts.Add("d" + msg.identifier);
            if (IsDiscordUnread(msg))
                parts.Add("u" + msg.identifier);
        }
        parts.Add("w" + webVisitedAt.Count);
        return string.Join(",", parts);
    }

    public void FinishClippetDialogue(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        SetFlag("finishClippetDialogue_" + id);
    }

    public void RememberVisit(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || url == "about:blank")
            return;
        url = url.Trim();
        browserHistory.Remove(url);
        browserHistory.Insert(0, url);
        webVisitedAt[NormalizeUrl(url)] = Time.unscaledTime;
        TodoTracker.Instance.Evaluate();
    }

    public void SeedAllWebHistory()
    {
        if (!CSVLoader.hasInitialized())
            return;
        foreach (var page in CSVLoader.Instance.webpageList)
            RememberVisit(page.url);
    }

    public void ApplyDayCheat(int day)
    {
        SeedAllWebHistory();
        if (day >= 2)
        {
            flags.Add("joinBrackeys");
            flags.Add("openGmailContent_brackeys");
            flags.Add("finishClippetDialogue_start");
            clippetUnlocked = true;
        }

        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (DependsOnDayOrLater(msg, day))
                continue;
            if (msg.sender == "me")
                MarkDiscordSent(msg.identifier);
            else
                MarkDiscordRead(msg.identifier);
        }
        ApplyDiscordSpecials(refreshUi: false);
    }

    public void ApplyDiscordSpecials(bool refreshUi = true)
    {
        if (!CSVLoader.hasInitialized() || HasFlag(FlagAddDesktopIcon))
            return;
        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (!msg.IsAddIcon || !IsAddIconConversationComplete(msg))
                continue;
            UnlockExtraDesktopIcon(refreshUi);
            return;
        }
    }

    public void UnlockExtraDesktopIcon(bool refreshUi = true)
    {
        if (!SetFlag(FlagAddDesktopIcon))
            return;
        if (refreshUi && DesktopController.hasInitialized())
            DesktopController.Instance.RefreshDesktopVisuals();
    }

    void TryUnlockAddIconFromMessage(string id)
    {
        if (string.IsNullOrEmpty(id) || !CSVLoader.hasInitialized())
            return;
        if (!CSVLoader.Instance.discordMessageMap.TryGetValue(id, out var msg) || msg == null)
            return;
        if (msg.IsAddIcon)
            UnlockExtraDesktopIcon();
    }

    bool IsAddIconConversationComplete(DiscordMessageInfo msg)
    {
        if (msg == null)
            return false;
        if (msg.sender == "me")
            return WasDiscordSent(msg.identifier);
        return IsDiscordRevealed(msg);
    }

    bool DependsOnDayOrLater(DiscordMessageInfo msg, int day)
    {
        var seen = new HashSet<string>();
        var stack = new Stack<DiscordMessageInfo>();
        if (msg != null)
            stack.Push(msg);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current == null || string.IsNullOrEmpty(current.identifier) || !seen.Add(current.identifier))
                continue;
            int visibleDay = current.VisibleDay <= 0 ? 1 : current.VisibleDay;
            if (visibleDay >= day)
                return true;
            var deps = current.VisibleAfterMessages;
            for (int i = 0; i < deps.Count; i++)
            {
                if (CSVLoader.Instance.discordMessageMap.TryGetValue(deps[i], out var dep))
                    stack.Push(dep);
            }
        }
        return false;
    }
}
