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

    void ApplyDefaults()
    {
        defaultDiscordFollowUpDelay = 5f;
    }

    void OnEnable()
    {
        if (defaultDiscordFollowUpDelay <= 0f)
            defaultDiscordFollowUpDelay = 5f;
    }
}
