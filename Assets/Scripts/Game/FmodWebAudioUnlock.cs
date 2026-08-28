using UnityEngine;
using FMODUnity;

#if UNITY_WEBGL && !UNITY_EDITOR
public class FmodWebAudioUnlock : MonoBehaviour
{
    bool resumeOnGesture = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("FmodWebAudioUnlock");
        DontDestroyOnLoad(go);
        go.AddComponent<FmodWebAudioUnlock>();
    }

    void Update()
    {
        if (!resumeOnGesture || !HasUserGesture())
            return;

        Unlock();
    }

    void OnApplicationPause(bool pause)
    {
        if (!pause)
            resumeOnGesture = true;
    }

    void OnApplicationFocus(bool focus)
    {
        if (focus)
            resumeOnGesture = true;
    }

    static bool HasUserGesture()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            return true;
        if (Input.anyKeyDown)
            return true;
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            return true;
        return false;
    }

    void Unlock()
    {
        if (!RuntimeManager.IsInitialized)
        {
            var _ = RuntimeManager.StudioSystem;
            if (!RuntimeManager.IsInitialized)
                return;
        }

        resumeOnGesture = false;
        RuntimeManager.PauseAllEvents(false);
        RuntimeManager.CoreSystem.mixerSuspend();
        RuntimeManager.CoreSystem.mixerResume();
    }
}
#endif
