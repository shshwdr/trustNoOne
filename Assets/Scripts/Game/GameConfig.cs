using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Game/Game Config")]
public class GameConfig : ScriptableObject
{
    static GameConfig cached;

    public static GameConfig Instance
    {
        get
        {
            if (cached == null)
                cached = Resources.Load<GameConfig>("GameConfig");
            if (cached == null)
            {
                cached = CreateInstance<GameConfig>();
                cached.ApplyDefaults();
            }
            return cached;
        }
    }

    [Header("Discord")]
    [Tooltip("Non-me messages with any visibleAfterMessage deps use this delay when CSV delay is empty/0.")]
    public float defaultDiscordFollowUpDelay = 5f;

    [Header("Clippet")]
    [Tooltip("Seconds each Clipper sprite is shown while looping an animation.")]
    public float clippetFrameDuration = 0.3f;
    [Tooltip("How many times Cli_Greet loops at the start of each day.")]
    public int clippetGreetLoopCount = 3;
    [Tooltip("After dialogue ends, keep the last animation this many seconds before Cli_Sleep.")]
    public float clippetSleepDelay = 10f;
    [Tooltip("Empty space on the right of Clippet bubble text (avoids the tail).")]
    public float clippetBubblePadRight = 60f;

    [Header("Todo")]
    [Tooltip("Vertical space between ToDo rows.")]
    public float todoItemSpacing = 2f;

    [Header("Desktop")]
    [Tooltip("Desktop wallpaper / background color.")]
    public Color desktopColor = new Color(0.18f, 0.42f, 0.62f);

    void ApplyDefaults()
    {
        defaultDiscordFollowUpDelay = 5f;
        clippetFrameDuration = 0.3f;
        clippetGreetLoopCount = 3;
        clippetSleepDelay = 10f;
        clippetBubblePadRight = 60f;
        todoItemSpacing = 2f;
        desktopColor = new Color(0.18f, 0.42f, 0.62f);
    }

    void OnEnable()
    {
        if (defaultDiscordFollowUpDelay <= 0f)
            defaultDiscordFollowUpDelay = 5f;
        if (clippetFrameDuration <= 0f)
            clippetFrameDuration = 0.3f;
        if (clippetGreetLoopCount <= 0)
            clippetGreetLoopCount = 3;
        if (clippetSleepDelay <= 0f)
            clippetSleepDelay = 10f;
        if (clippetBubblePadRight <= 0f)
            clippetBubblePadRight = 60f;
        if (todoItemSpacing < 0f)
            todoItemSpacing = 2f;
    }
}
