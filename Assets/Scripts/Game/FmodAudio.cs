using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;
using FMODUnity;

public class FmodAudio : Singleton<FmodAudio>
{
    public const string MusicGameplay = "event:/Music/mus_gameplay_loop";
    public const string SfxActivateClipplet = "event:/SX/sx_activate_clipplet";
    public const string SfxFalseAnomaly = "event:/SX/sx_false_anomaly";
    public const string SfxTrueAnomaly = "event:/SX/sx_true_anomaly";
    public const string SfxKeyboardTyping = "event:/SX/sx_keyboard_typing";
    public const string SfxGmailNotification = "event:/SX/sx_gmail_notification";
    public const string SfxMouseClick = "event:/SX/sx_mouse_click";
    public const string SfxDiscordNotification = "event:/SX/sx_discord_notification";
    public const string SfxClippetDialogue = "event:/SX/sx_clippet_dialogue";
    public const string SfxClippetSnooze = "event:/SX/sx_clippet_snooze";
    public const string SfxShutdown = "event:/SX/sx_shutdown";
    public const string SfxTodoList = "event:/SX/sx_todo_list";

    const float TypingIdle = 0.3f;

    FMOD.Sound exclusiveSound;
    FMOD.Channel exclusiveChannel;
    FMOD.Studio.EventInstance musicInstance;
    FMOD.Studio.EventInstance typingInstance;
    Coroutine exclusiveLoad;
    Coroutine musicLoad;
    Coroutine typingLoad;
    float lastTypingAt = -999f;
    bool notificationsSeeded;
    readonly HashSet<string> notifiedGmail = new HashSet<string>();
    readonly HashSet<string> notifiedDiscord = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var _ = Instance;
        if (!RuntimeManager.IsInitialized)
        {
            var __ = RuntimeManager.StudioSystem;
        }
        PlayMusic(MusicGameplay);
    }

    protected override void Awake()
    {
        base.Awake();
        if (this == Instance)
            DontDestroyOnLoad(gameObject);
    }

    public static void PlayExclusive(string streamingAssetsRelativePath)
    {
        Instance.PlayExclusiveInternal(streamingAssetsRelativePath);
    }

    public static void StopExclusive()
    {
        if (!hasInitialized())
            return;
        Instance.StopExclusiveInternal();
    }

    public static void PlaySfx(string eventPath)
    {
        Instance.PlaySfxNowOrWhenReady(eventPath);
    }

    void PlaySfxNowOrWhenReady(string eventPath)
    {
        if (RuntimeManager.IsInitialized && RuntimeManager.HaveAllBanksLoaded)
        {
            RuntimeManager.PlayOneShot(eventPath);
            return;
        }
        StartCoroutine(PlaySfxWhenReady(eventPath));
    }

    public static void PlayMusic(string eventPath)
    {
        Instance.PlayMusicInternal(eventPath);
    }

    public static void StopMusic()
    {
        if (!hasInitialized())
            return;
        Instance.StopMusicInternal();
    }

    public static void NotifyTyping()
    {
        Instance.NotifyTypingInternal();
    }

    public static void StopTyping()
    {
        if (!hasInitialized())
            return;
        Instance.StopTypingInternal();
    }

    public static void ResetSession()
    {
        if (!hasInitialized())
            return;
        Instance.StopTypingInternal();
        Instance.notifiedGmail.Clear();
        Instance.notifiedDiscord.Clear();
        Instance.notificationsSeeded = false;
    }

    void Update()
    {
        if (typingInstance.isValid() && Time.unscaledTime - lastTypingAt > TypingIdle)
            StopTypingInternal();

        if (Input.GetMouseButtonDown(0))
            PlaySfx(SfxMouseClick);

        PollNotifications();
    }

    void PlayExclusiveInternal(string relativePath)
    {
        StopExclusiveInternal();
        exclusiveLoad = StartCoroutine(LoadAndPlayExclusive(relativePath));
    }

    void StopExclusiveInternal()
    {
        if (exclusiveLoad != null)
        {
            StopCoroutine(exclusiveLoad);
            exclusiveLoad = null;
        }

        if (exclusiveChannel.hasHandle())
        {
            exclusiveChannel.stop();
            exclusiveChannel.clearHandle();
        }

        if (exclusiveSound.hasHandle())
        {
            exclusiveSound.release();
            exclusiveSound.clearHandle();
        }
    }

    IEnumerator LoadAndPlayExclusive(string relativePath)
    {
        yield return WaitUntilReady(needBanks: false);

        string url = StreamingUrl(relativePath);
        using (var req = UnityWebRequest.Get(url))
        {
            yield return req.SendWebRequest();
            exclusiveLoad = null;
            if (req.result != UnityWebRequest.Result.Success || req.downloadHandler.data == null)
            {
                Debug.LogWarning("[FMOD] Failed to load clip: " + url + " " + req.error);
                yield break;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            yield return PlayDecodedOnWeb(req.downloadHandler.data);
#else
            PlayEncodedBytes(req.downloadHandler.data);
#endif
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern void FmodWebDecode_Start(IntPtr data, int length);

    [DllImport("__Internal")]
    static extern int FmodWebDecode_Status();

    [DllImport("__Internal")]
    static extern int FmodWebDecode_Rate();

    [DllImport("__Internal")]
    static extern int FmodWebDecode_Channels();

    [DllImport("__Internal")]
    static extern int FmodWebDecode_Frames();

    [DllImport("__Internal")]
    static extern void FmodWebDecode_CopyPcm(IntPtr dest);

    IEnumerator PlayDecodedOnWeb(byte[] data)
    {
        var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
        FmodWebDecode_Start(pin.AddrOfPinnedObject(), data.Length);
        pin.Free();

        while (FmodWebDecode_Status() == 0)
            yield return null;

        if (FmodWebDecode_Status() < 0)
        {
            Debug.LogWarning("[FMOD] Web audio decode failed.");
            yield break;
        }

        int rate = FmodWebDecode_Rate();
        int channels = FmodWebDecode_Channels();
        int frames = FmodWebDecode_Frames();
        int bytes = frames * channels * sizeof(float);
        var pcm = Marshal.AllocHGlobal(bytes);
        FmodWebDecode_CopyPcm(pcm);
        PlayPcm(pcm, (uint)bytes, channels, rate);
        Marshal.FreeHGlobal(pcm);
    }

    void PlayPcm(IntPtr pcm, uint byteLength, int channels, int rate)
    {
        var exinfo = new FMOD.CREATESOUNDEXINFO();
        exinfo.cbsize = Marshal.SizeOf<FMOD.CREATESOUNDEXINFO>();
        exinfo.length = byteLength;
        exinfo.numchannels = channels;
        exinfo.defaultfrequency = rate;
        exinfo.format = FMOD.SOUND_FORMAT.PCMFLOAT;

        var result = RuntimeManager.CoreSystem.createSound(
            pcm,
            FMOD.MODE.OPENMEMORY | FMOD.MODE.OPENRAW | FMOD.MODE.CREATESAMPLE | FMOD.MODE.LOOP_OFF | FMOD.MODE._2D,
            ref exinfo,
            out exclusiveSound);
        if (result != FMOD.RESULT.OK)
        {
            Debug.LogWarning("[FMOD] createSound PCM failed: " + result);
            exclusiveSound.clearHandle();
            return;
        }

        PlayExclusiveSound();
    }
#endif

    void PlayEncodedBytes(byte[] data)
    {
        var exinfo = new FMOD.CREATESOUNDEXINFO();
        exinfo.cbsize = Marshal.SizeOf<FMOD.CREATESOUNDEXINFO>();
        exinfo.length = (uint)data.Length;

        var result = RuntimeManager.CoreSystem.createSound(
            data,
            FMOD.MODE.OPENMEMORY | FMOD.MODE.CREATESAMPLE | FMOD.MODE.LOOP_OFF | FMOD.MODE._2D,
            ref exinfo,
            out exclusiveSound);
        if (result != FMOD.RESULT.OK)
        {
            Debug.LogWarning("[FMOD] createSound failed: " + result);
            exclusiveSound.clearHandle();
            return;
        }

        PlayExclusiveSound();
    }

    void PlayExclusiveSound()
    {
        var result = RuntimeManager.CoreSystem.playSound(exclusiveSound, default, false, out exclusiveChannel);
        if (result != FMOD.RESULT.OK)
        {
            Debug.LogWarning("[FMOD] playSound failed: " + result);
            exclusiveSound.release();
            exclusiveSound.clearHandle();
            exclusiveChannel.clearHandle();
        }
    }

    IEnumerator PlaySfxWhenReady(string eventPath)
    {
        yield return WaitUntilReady(needBanks: true);
        RuntimeManager.PlayOneShot(eventPath);
    }

    void PlayMusicInternal(string eventPath)
    {
        StopMusicInternal();
        musicLoad = StartCoroutine(StartMusicWhenReady(eventPath));
    }

    void StopMusicInternal()
    {
        if (musicLoad != null)
        {
            StopCoroutine(musicLoad);
            musicLoad = null;
        }

        if (musicInstance.isValid())
        {
            musicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            musicInstance.release();
            musicInstance.clearHandle();
        }
    }

    IEnumerator StartMusicWhenReady(string eventPath)
    {
        const float retryDelay = 1f;
        float waited = 0f;

        while (this != null && !musicInstance.isValid())
        {
            yield return WaitUntilReady(needBanks: true);

            FMOD.Studio.EventDescription desc = default;
            bool eventMissing = false;
            try
            {
                desc = RuntimeManager.GetEventDescription(eventPath);
            }
            catch (EventNotFoundException)
            {
                eventMissing = true;
            }

            if (eventMissing)
            {
                waited += retryDelay;
                if (waited > 10f)
                {
                    waited = 0f;
                    Debug.LogWarning("[FMOD] Waiting for banks to load (WebGL downloads StreamingAssets asynchronously).");
                }
                yield return new WaitForSecondsRealtime(retryDelay);
                continue;
            }

            desc.loadSampleData();

            FMOD.Studio.LOADING_STATE state;
            desc.getSampleLoadingState(out state);
            while (state == FMOD.Studio.LOADING_STATE.LOADING)
            {
                yield return null;
                desc.getSampleLoadingState(out state);
            }

            if (state != FMOD.Studio.LOADING_STATE.LOADED)
            {
                yield return new WaitForSecondsRealtime(retryDelay);
                continue;
            }

            musicInstance = RuntimeManager.CreateInstance(eventPath);
            musicInstance.start();
        }

        musicLoad = null;
    }

    void NotifyTypingInternal()
    {
        lastTypingAt = Time.unscaledTime;
        if (IsTypingPlaying())
            return;
        if (typingLoad == null)
            typingLoad = StartCoroutine(StartTypingWhenReady());
    }

    bool IsTypingPlaying()
    {
        if (!typingInstance.isValid())
            return false;
        typingInstance.getPlaybackState(out var state);
        return state != FMOD.Studio.PLAYBACK_STATE.STOPPED
            && state != FMOD.Studio.PLAYBACK_STATE.STOPPING;
    }

    IEnumerator StartTypingWhenReady()
    {
        yield return WaitUntilReady(needBanks: true);
        if (Time.unscaledTime - lastTypingAt > TypingIdle)
        {
            typingLoad = null;
            yield break;
        }
        if (!IsTypingPlaying())
        {
            if (typingInstance.isValid())
            {
                typingInstance.release();
                typingInstance.clearHandle();
            }
            typingInstance = RuntimeManager.CreateInstance(SfxKeyboardTyping);
            typingInstance.start();
        }
        typingLoad = null;
    }

    void StopTypingInternal()
    {
        if (typingLoad != null)
        {
            StopCoroutine(typingLoad);
            typingLoad = null;
        }
        if (typingInstance.isValid())
        {
            typingInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            typingInstance.release();
            typingInstance.clearHandle();
        }
    }

    void PollNotifications()
    {
        if (!CSVLoader.hasInitialized() || !GameState.hasInitialized())
            return;

        if (!notificationsSeeded)
        {
            foreach (var mail in CSVLoader.Instance.gmailList)
            {
                if (mail != null && !string.IsNullOrEmpty(mail.identifier))
                    notifiedGmail.Add(mail.identifier);
            }
            foreach (var msg in CSVLoader.Instance.discordMessages)
            {
                if (msg != null && !string.IsNullOrEmpty(msg.identifier) && GameState.Instance.IsDiscordRevealed(msg))
                    notifiedDiscord.Add(msg.identifier);
            }
            notificationsSeeded = true;
            if (GameState.Instance.HasGmailUnread())
                PlaySfx(SfxGmailNotification);
            return;
        }

        foreach (var mail in CSVLoader.Instance.gmailList)
        {
            if (mail == null || string.IsNullOrEmpty(mail.identifier))
                continue;
            if (!GameState.Instance.IsGmailUnread(mail))
                continue;
            if (!notifiedGmail.Add(mail.identifier))
                continue;
            PlaySfx(SfxGmailNotification);
        }

        foreach (var msg in CSVLoader.Instance.discordMessages)
        {
            if (msg == null || string.IsNullOrEmpty(msg.identifier) || msg.sender == "me")
                continue;
            if (!GameState.Instance.IsDiscordRevealed(msg) || !GameState.Instance.HasDiscordContent(msg))
                continue;
            if (!notifiedDiscord.Add(msg.identifier))
                continue;
            PlaySfx(SfxDiscordNotification);
        }
    }

    static IEnumerator WaitUntilReady(bool needBanks)
    {
        if (!RuntimeManager.IsInitialized)
        {
            var _ = RuntimeManager.StudioSystem;
        }

        while (!RuntimeManager.IsInitialized)
            yield return null;

        if (!needBanks)
            yield break;

        float waited = 0f;
        while (!RuntimeManager.HaveAllBanksLoaded)
        {
            waited += Time.unscaledDeltaTime;
            if (waited > 10f)
            {
                waited = 0f;
                Debug.LogWarning("[FMOD] Waiting for banks to load (WebGL downloads StreamingAssets asynchronously).");
            }
            yield return null;
        }

        while (RuntimeManager.AnySampleDataLoading())
            yield return null;
    }

    static string StreamingUrl(string relativePath)
    {
        return Application.streamingAssetsPath.TrimEnd('/', '\\')
            + "/" + relativePath.Replace('\\', '/').TrimStart('/', '\\');
    }

    void OnDisable()
    {
        StopExclusiveInternal();
        StopMusicInternal();
        StopTypingInternal();
    }
}
