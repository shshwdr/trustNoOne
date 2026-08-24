using UnityEngine;

public static class GameEntry
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindObjectOfType<DesktopController>() != null)
            return;
        var go = new GameObject("Game");
        go.AddComponent<DesktopController>();
    }
}
