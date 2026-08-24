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
}

public class TodoInfo
{
    public string identifier;
    public string text;
    public int day;
    public bool startVisible;
    public List<string> completeAction = new List<string>();
    public List<string> completeWhen = new List<string>();

    public List<string> CompleteWhenFlags => Clean(completeWhen);
    public List<string> CompleteActions => Clean(completeAction);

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
    public string message;
    public string time;
    public string visibleAt;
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

        webpageList = CsvUtil.LoadObjects<WebpageInfo>("webpage");
        foreach (var info in webpageList)
            webpageInfoMap[info.url] = info;

        discordServers = CsvUtil.LoadObjects<DiscordServerInfo>("discord");
        discordChannels = CsvUtil.LoadObjects<DiscordChannelInfo>("discordChannel");
        discordMessages = CsvUtil.LoadObjects<DiscordMessageInfo>("discordMessage");
        foreach (var info in discordMessages)
            discordMessageMap[info.identifier] = info;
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
        if (webpageInfoMap.TryGetValue(url, out var info))
            return info;
        return null;
    }
}
