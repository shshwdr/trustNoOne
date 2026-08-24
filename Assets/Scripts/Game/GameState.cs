using System.Collections.Generic;
using UnityEngine;

public class GameState : Singleton<GameState>
{
    public int currentDay = 1;
    public bool shutdownUnlocked;
    readonly HashSet<string> flags = new HashSet<string>();
    readonly HashSet<string> sentDiscord = new HashSet<string>();

    public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    public bool SetFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag) || flags.Contains(flag))
            return false;
        flags.Add(flag);
        TodoTracker.Instance.Evaluate();
        return true;
    }

    public bool WasDiscordSent(string id) => sentDiscord.Contains(id);

    public void MarkDiscordSent(string id)
    {
        if (string.IsNullOrEmpty(id) || sentDiscord.Contains(id))
            return;
        sentDiscord.Add(id);
        SetFlag("discordSend_" + id);
    }
}

