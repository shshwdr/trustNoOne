using System.Collections.Generic;
using System.Linq;
using Sinbad;
using UnityEngine;

public class GmailInfo
{
    public string identifier;
    public string sender;
    public string title;
    public string content;
    public string time;
    public bool read;
}

public class TodoInfo
{
    public string identifier;
    public string text;
    public int day;
    public bool startVisible;
    public List<string> completeAction = new List<string>();
    public List<string> completeWhen = new List<string>();
    public List<string> startWhen = new List<string>();

    public List<string> CompleteWhenFlags => Clean(completeWhen);
    public List<string> CompleteActions => Clean(completeAction);
    public List<string> StartWhenFlags => Clean(startWhen);
    public bool StartWhenAllOther => StartWhenFlags.Contains("allOther");
    public bool IsClippetAbnormalTodo => !string.IsNullOrEmpty(identifier) && identifier.StartsWith("clippetAbnomal");

    static List<string> Clean(List<string> raw)
    {
        if (raw == null)
            return new List<string>();
        return raw.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
    }
}

public class AppInfo
{
    public string identifier;
    public string displayName;
    public float width;
    public float height;
}

public class WebpageInfo
{
    public string url;
    public string title;
    public string prefab;
}

public class DiscordServerInfo
{
    public string identifier;
    public string name;
    public bool visibleAtBeginning;
}

public class DiscordChannelInfo
{
    public string server;
    public string channelIdentifier;
    public string name;
    public bool visibleAtBeginning;
}

public class DiscordMessageInfo
{
    public string identifier;
    public string channel;
    public string sender;
    public string input;
    public string message;
    public string attachment;
    public List<string> image = new List<string>();
    public List<string> audio = new List<string>();
    public List<string> visibleAfterMessage = new List<string>();
    public string visibleAfterOtherType;
    public List<string> visibleAfterOtherIdentifier = new List<string>();
    public string time;
    public int visibleDay;
    public float delay;
    public string special;

    public int VisibleDay => visibleDay;

    public bool IsNoMember => HasSpecial("noMember") || HasSpecial("noMemeber");
    public bool IsNoScroll => HasSpecial("noScroll");
    public bool IsAddIcon => HasSpecial("addIcon");

    public bool HasSpecial(string flag)
    {
        if (string.IsNullOrWhiteSpace(special) || string.IsNullOrWhiteSpace(flag))
            return false;
        foreach (var part in special.Split('|'))
        {
            if (part.Trim().Equals(flag, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Text the player types in the composer. Falls back to message when input is empty.</summary>
    public string ComposerInput =>
        !string.IsNullOrWhiteSpace(input) ? input : (message ?? "");

    public float DelaySeconds
    {
        get
        {
            if (sender == "me")
                return 0f;
            if (delay > 0f)
                return delay;
            if (VisibleAfterMessages.Count > 0 || HasVisibleAfterOther)
                return GameConfig.Instance.defaultDiscordFollowUpDelay;
            return 0f;
        }
    }
    public List<string> Images => CleanNames(image);
    public List<string> Audios => CleanNames(audio);
    public List<string> VisibleAfterMessages => CleanNames(visibleAfterMessage);
    public List<string> VisibleAfterOtherIdentifiers => CleanNames(visibleAfterOtherIdentifier);
    public bool HasVisibleAfterOther =>
        !string.IsNullOrWhiteSpace(visibleAfterOtherType) && VisibleAfterOtherIdentifiers.Count > 0;

    static List<string> CleanNames(List<string> raw)
    {
        if (raw == null)
            return new List<string>();
        return raw.Where(s => !string.IsNullOrWhiteSpace(s) && s != "0").Select(s => s.Trim()).ToList();
    }
}

public class AbnormalInfo
{
    public string type;
    public string identifier;
    public string clippet;
    public int day;
    public string hint;

    public string Key => type + "|" + identifier + "|" + day;
}

public class ClippetLine
{
    public string identifier;
    public string text;
    public bool isEnd;
    public List<string> action = new List<string>();
    public string choice;
    public string express;

    public bool HasAction(string name)
    {
        if (action == null || string.IsNullOrEmpty(name))
            return false;
        for (int i = 0; i < action.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(action[i]))
                continue;
            if (action[i].Trim().Equals(name, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

public class CSVLoader : Singleton<CSVLoader>
{
    public List<GmailInfo> gmailList = new List<GmailInfo>();
    public Dictionary<string, GmailInfo> gmailInfoMap = new Dictionary<string, GmailInfo>();

    public List<TodoInfo> todoList = new List<TodoInfo>();
    public Dictionary<string, TodoInfo> todoInfoMap = new Dictionary<string, TodoInfo>();

    public List<AppInfo> appList = new List<AppInfo>();
    public Dictionary<string, AppInfo> appInfoMap = new Dictionary<string, AppInfo>();

    public List<WebpageInfo> webpageList = new List<WebpageInfo>();
    public Dictionary<string, WebpageInfo> webpageInfoMap = new Dictionary<string, WebpageInfo>();

    public List<DiscordServerInfo> discordServers = new List<DiscordServerInfo>();
    public List<DiscordChannelInfo> discordChannels = new List<DiscordChannelInfo>();
    public List<DiscordMessageInfo> discordMessages = new List<DiscordMessageInfo>();
    public Dictionary<string, DiscordMessageInfo> discordMessageMap = new Dictionary<string, DiscordMessageInfo>();

    public List<ClippetLine> clippetLines = new List<ClippetLine>();
    public List<AbnormalInfo> abnormalList = new List<AbnormalInfo>();
    public Dictionary<int, int> abnormalTotalByDay = new Dictionary<int, int>();

    bool inited;

    public void Init()
    {
        if (inited)
            return;
        inited = true;

        gmailList = CsvUtil.LoadObjects<GmailInfo>("gmail");
        foreach (var info in gmailList)
            gmailInfoMap[info.identifier] = info;

        todoList = CsvUtil.LoadObjects<TodoInfo>("todo");
        foreach (var info in todoList)
            todoInfoMap[info.identifier] = info;

        appList = CsvUtil.LoadObjects<AppInfo>("app");
        foreach (var info in appList)
            appInfoMap[info.identifier] = info;

        if (!appInfoMap.ContainsKey("discord"))
        {
            var discord = new AppInfo { identifier = "discord", displayName = "Discord", width = 900, height = 520 };
            appList.Add(discord);
            appInfoMap[discord.identifier] = discord;
        }

        if (!appInfoMap.ContainsKey("unity"))
        {
            var unity = new AppInfo { identifier = "unity", displayName = "Unity", width = 400, height = 300 };
            appList.Add(unity);
            appInfoMap[unity.identifier] = unity;
        }

        webpageList = CsvUtil.LoadObjects<WebpageInfo>("webpage");
        webpageInfoMap.Clear();
        foreach (var info in webpageList)
        {
            if (info.url != null)
                info.url = info.url.Trim();
            if (string.IsNullOrWhiteSpace(info.url))
                continue;
            webpageInfoMap[info.url] = info;
        }

        discordServers = CsvUtil.LoadObjects<DiscordServerInfo>("discord");
        discordChannels = CsvUtil.LoadObjects<DiscordChannelInfo>("discordChannel");
        foreach (var channel in discordChannels)
            channel.visibleAtBeginning = true;
        discordMessages = CsvUtil.LoadObjects<DiscordMessageInfo>("discordMessage")
            .Where(info => !string.IsNullOrWhiteSpace(info.identifier))
            .ToList();
        foreach (var info in discordMessages)
        {
            if (info.image == null)
                info.image = new List<string>();
            if (info.audio == null)
                info.audio = new List<string>();
            if (info.visibleAfterMessage == null)
                info.visibleAfterMessage = new List<string>();
            if (info.visibleAfterOtherIdentifier == null)
                info.visibleAfterOtherIdentifier = new List<string>();
            if (!string.IsNullOrWhiteSpace(info.input) && info.sender != "me")
                Debug.LogError($"discordMessage '{info.identifier}': input only allowed when sender is me (got '{info.sender}')");
            discordMessageMap[info.identifier] = info;
        }

        clippetLines = CsvUtil.LoadObjects<ClippetLine>("clippet");
        string currentDialogue = "";
        foreach (var line in clippetLines)
        {
            if (!string.IsNullOrWhiteSpace(line.identifier))
                currentDialogue = line.identifier.Trim();
            else
                line.identifier = currentDialogue;

            if (line.identifier == "end"
                && string.IsNullOrWhiteSpace(line.choice)
                && (line.text ?? "").StartsWith("Why are you making a real game"))
            {
                line.choice = "because I'm working on the Brackeys Game Jam";
            }
        }

        abnormalList = CsvUtil.LoadObjects<AbnormalInfo>("abnormal");
        abnormalTotalByDay.Clear();
        foreach (var info in abnormalList)
        {
            if (!abnormalTotalByDay.ContainsKey(info.day))
                abnormalTotalByDay[info.day] = 0;
            abnormalTotalByDay[info.day]++;
        }
    }

    public List<ClippetLine> GetClippetDialogue(string id)
    {
        var list = new List<ClippetLine>();
        foreach (var line in clippetLines)
        {
            if (line.identifier != id)
            {
                if (list.Count > 0)
                    break;
                continue;
            }
            list.Add(line);
            if (line.isEnd)
                break;
        }
        return list;
    }

    public AppInfo GetApp(string id)
    {
        appInfoMap.TryGetValue(id, out var info);
        return info;
    }

    public WebpageInfo FindWebpage(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return webpageList.Count > 0 ? webpageList[0] : null;
        url = url.Trim();
        if (webpageInfoMap.TryGetValue(url, out var info))
            return info;

        string stripped = StripUrlProtocol(url).TrimEnd('/');
        foreach (var kv in webpageInfoMap)
        {
            if (string.Equals(kv.Key.TrimEnd('/'), url.TrimEnd('/'), System.StringComparison.OrdinalIgnoreCase))
                return kv.Value;
            if (string.Equals(StripUrlProtocol(kv.Key).TrimEnd('/'), stripped, System.StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        }

        if (PaypalRequestPage.IsPaypalUrl(url))
            return new WebpageInfo { url = url, title = "Paypal", prefab = "paypal" };
        return null;
    }

    static string StripUrlProtocol(string url)
    {
        if (string.IsNullOrEmpty(url))
            return "";
        if (url.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase))
            return url.Substring(8);
        if (url.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase))
            return url.Substring(7);
        return url;
    }
}
