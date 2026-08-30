using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DesktopController : Singleton<DesktopController>
{
    public const float TaskbarHeight = 60f;
    public RectTransform WindowLayer { get; private set; }

    Canvas canvas;
    RectTransform iconLayer;
    RectTransform clippetLayer;
    RectTransform taskbar;
    GameObject startMenu;
    Button shutdownButton;
    Button startButton;
    CanvasGroup startHint;
    GameObject toastGo;
    float toastUntil;
    ClippetView clippet;
    CanvasGroup inspectFlash;
    Image inspectFlashImage;
    AbnormalInspectCatcher inspectCatcher;
    readonly Dictionary<string, WindowView> windows = new Dictionary<string, WindowView>();
    readonly Dictionary<string, bool> iconVisible = new Dictionary<string, bool>();
    readonly List<string> iconOrder = new List<string>();
    readonly Dictionary<string, AppSession> sessions = new Dictionary<string, AppSession>();

    class AppSession
    {
        public GmailApp gmail;
        public WebApp web;
        public TodoApp todo;
        public DiscordApp discord;
    }

    void Start()
    {
        CSVLoader.Instance.Init();
        GameState.Instance.currentDay = 1;
        TodoTracker.Instance.InitDay(1);
        GameState.Instance.OnDayBegan();

        UiBuilder.EnsureEventSystem();
        BuildDesktop();
        AppIconUtil.ApplyMouseCursor();
        ShowIcon("gmail");
        ShowIcon("todo");
        OpenApp("todo", resetToInitial: false);
        if (windows.TryGetValue("todo", out var todoWindow))
            todoWindow.PlaceTopRight(new Vector2(24f, 24f));
        TodoTracker.Instance.Changed += OnTodosChanged;
        RefreshStartHint();
    }

    void BuildDesktop()
    {
        canvas = UiBuilder.CreateDesktopCanvas();
        canvas.name = "DesktopCanvas";
        var wallpaper = canvas.GetComponent<Image>();
        if (wallpaper == null)
            wallpaper = canvas.gameObject.AddComponent<Image>();
        wallpaper.color = UiBuilder.DesktopBg;
        wallpaper.raycastTarget = true;

        if (Camera.main != null)
            Camera.main.backgroundColor = UiBuilder.DesktopBg;

        var icons = UiBuilder.Panel(canvas.transform, "Icons", Color.clear);
        icons.raycastTarget = false;
        iconLayer = icons.rectTransform;
        UiBuilder.Stretch(iconLayer);
        iconLayer.offsetMin = new Vector2(0f, TaskbarHeight);

        var clippetPanel = UiBuilder.Panel(canvas.transform, "ClippetLayer", Color.clear);
        clippetPanel.raycastTarget = false;
        clippetLayer = clippetPanel.rectTransform;
        UiBuilder.Stretch(clippetLayer);
        clippetLayer.offsetMin = new Vector2(0f, TaskbarHeight);

        var windowsPanel = UiBuilder.Panel(canvas.transform, "Windows", Color.clear);
        windowsPanel.raycastTarget = false;
        WindowLayer = windowsPanel.rectTransform;
        UiBuilder.Stretch(WindowLayer);
        WindowLayer.offsetMin = new Vector2(0f, TaskbarHeight);

        BuildTaskbar();
        EnsureInspectFlash();
    }

    void EnsureInspectFlash()
    {
        if (canvas == null)
            return;
        if (inspectFlash != null)
            return;
        inspectFlashImage = UiBuilder.Panel(canvas.transform, "InspectFlash", new Color(0.85f, 0.08f, 0.08f, 1f));
        inspectFlashImage.raycastTarget = false;
        UiBuilder.Stretch(inspectFlashImage.rectTransform);
        inspectFlash = inspectFlashImage.gameObject.AddComponent<CanvasGroup>();
        inspectFlash.blocksRaycasts = false;
        inspectFlash.interactable = false;
        inspectFlash.alpha = 0f;
        inspectCatcher = inspectFlashImage.gameObject.AddComponent<AbnormalInspectCatcher>();
        inspectFlashImage.gameObject.SetActive(false);
    }

    void BuildTaskbar()
    {
        var bar = UiBuilder.Panel(canvas.transform, "Taskbar", new Color(0.12f, 0.14f, 0.18f, 0.96f));
        taskbar = bar.rectTransform;
        taskbar.anchorMin = new Vector2(0f, 0f);
        taskbar.anchorMax = new Vector2(1f, 0f);
        taskbar.pivot = new Vector2(0.5f, 0f);
        taskbar.sizeDelta = new Vector2(0f, TaskbarHeight);
        taskbar.anchoredPosition = Vector2.zero;

        var start = UiBuilder.Button(taskbar, "Start", new Color(0.18f, 0.2f, 0.26f));
        startButton = start;
        var srt = start.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 0.5f);
        srt.sizeDelta = new Vector2(132f, 0f);
        srt.anchoredPosition = Vector2.zero;
        var hintImg = UiBuilder.Panel(start.transform, "Hint", Color.white);
        hintImg.raycastTarget = false;
        UiBuilder.Stretch(hintImg.rectTransform);
        startHint = hintImg.gameObject.AddComponent<CanvasGroup>();
        startHint.blocksRaycasts = false;
        startHint.interactable = false;
        startHint.alpha = 0f;
        hintImg.gameObject.SetActive(false);
        UiBuilder.Label(start.transform, "L", "Start", 20, Color.white, TextAnchor.MiddleCenter);
        var sl = start.transform.Find("L").GetComponent<RectTransform>();
        sl.anchorMin = Vector2.zero;
        sl.anchorMax = Vector2.one;
        sl.offsetMin = Vector2.zero;
        sl.offsetMax = Vector2.zero;
        sl.SetAsLastSibling();
        UiBuilder.BindClick(start, ToggleStartMenu);

        var menu = UiBuilder.Panel(canvas.transform, "StartMenu", new Color(0.16f, 0.18f, 0.22f, 0.98f));
        startMenu = menu.gameObject;
        var mrt = menu.rectTransform;
        mrt.anchorMin = new Vector2(0f, 0f);
        mrt.anchorMax = new Vector2(0f, 0f);
        mrt.pivot = new Vector2(0f, 0f);
        mrt.sizeDelta = new Vector2(220f, 72f);
        mrt.anchoredPosition = new Vector2(8f, TaskbarHeight + 6f);
        shutdownButton = UiBuilder.Button(menu.transform, "Shutdown", new Color(0.28f, 0.18f, 0.18f));
        UiBuilder.Stretch(shutdownButton.GetComponent<RectTransform>());
        shutdownButton.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 8f);
        shutdownButton.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -8f);
        UiBuilder.Label(shutdownButton.transform, "L", "Shut down", 16, Color.white, TextAnchor.MiddleCenter);
        var shl = shutdownButton.transform.Find("L").GetComponent<RectTransform>();
        shl.anchorMin = Vector2.zero;
        shl.anchorMax = Vector2.one;
        shl.offsetMin = Vector2.zero;
        shl.offsetMax = Vector2.zero;
        UiBuilder.BindClick(shutdownButton, Shutdown);
        startMenu.SetActive(false);
        RefreshStartHint();
        RefreshTaskbar();
    }

    public void ShowClippet(string dialogueId = "start")
    {
        GameState.Instance.clippetUnlocked = true;
        if (clippetLayer == null)
            return;
        if (clippet == null)
            clippet = ClippetView.Create(clippetLayer);
        clippet.PlayDayGreeting();
        if (!GameState.Instance.HasFlag("finishClippetDialogue_" + dialogueId))
            clippet.Play(dialogueId);
        else
            ReleaseClippetLayer();
    }

    public void BringClippetToFront()
    {
        if (clippetLayer == null)
            return;
        clippetLayer.SetAsLastSibling();
        if (startMenu != null && startMenu.activeSelf)
            startMenu.transform.SetAsLastSibling();
        if (toastGo != null)
            toastGo.transform.SetAsLastSibling();
        var overlay = canvas != null ? canvas.transform.Find("DayOverlay") : null;
        if (overlay != null)
            overlay.SetAsLastSibling();
    }

    public void ReleaseClippetLayer()
    {
        if (clippetLayer == null || WindowLayer == null)
            return;
        int windowsIndex = WindowLayer.GetSiblingIndex();
        int clippetIndex = clippetLayer.GetSiblingIndex();
        if (clippetIndex > windowsIndex)
            clippetLayer.SetSiblingIndex(windowsIndex);
    }

    public void OnDayReadyToEnd()
    {
        RefreshStartHint();
    }

    void OnTodosChanged()
    {
        RefreshStartHint();
    }

    void ToggleStartMenu()
    {
        if (startMenu == null)
            return;
        startMenu.SetActive(!startMenu.activeSelf);
        if (startMenu.activeSelf)
            startMenu.transform.SetAsLastSibling();
        RefreshStartHint();
    }

    public void UnlockShutdown()
    {
        RefreshStartHint();
    }

    void RefreshStartHint()
    {
        bool ready = TodoTracker.hasInitialized() && TodoTracker.Instance.CanEndDay(GameState.Instance.currentDay);
        GameState.Instance.shutdownUnlocked = ready;
        if (startHint != null)
        {
            startHint.gameObject.SetActive(ready);
            if (!ready)
                startHint.alpha = 0f;
        }

        if (shutdownButton == null)
            return;
        shutdownButton.interactable = true;
        var img = shutdownButton.GetComponent<Image>();
        if (img != null)
            img.color = ready ? new Color(0.55f, 0.18f, 0.18f) : new Color(0.28f, 0.18f, 0.18f);
    }

    void Shutdown()
    {
        if (startMenu != null)
            startMenu.SetActive(false);
        if (!TodoTracker.Instance.CanEndDay(GameState.Instance.currentDay))
        {
            ShowToast("Finish today's ToDo list before calling it a day.");
            return;
        }
        FmodAudio.PlaySfx(FmodAudio.SfxShutdown);
        int next = GameState.Instance.currentDay + 1;
        ShowDayOverlay(next, cheat: false);
    }

    void JumpToDay(int day)
    {
        if (day < 1 || day > 7)
            return;
        if (sessions.TryGetValue("discord", out var session) && session.discord != null && session.discord.BlocksDayCheat)
            return;

        GameState.Instance.SeedAllWebHistory();
        ShowIcon("gmail");
        ShowIcon("todo");
        ShowIcon("web");
        ShowIcon("discord");
        if (day >= 4)
            ShowIcon("unity");
        ShowDayOverlay(day, cheat: true);
    }

    void ShowDayOverlay(int day, bool cheat)
    {
        if (canvas == null)
            return;
        var existing = canvas.transform.Find("DayOverlay");
        if (existing != null)
            DestroyImmediate(existing.gameObject);

        if (startMenu != null)
            startMenu.SetActive(false);

        var overlay = UiBuilder.Button(canvas.transform, "DayOverlay", Color.black);
        overlay.name = "DayOverlay";
        var rt = overlay.GetComponent<RectTransform>();
        UiBuilder.Stretch(rt);
        overlay.transform.SetAsLastSibling();
        var label = UiBuilder.Label(overlay.transform, "Day", "Day " + day, 42, Color.white, TextAnchor.MiddleCenter);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        UiBuilder.BindClick(overlay, () =>
        {
            if (cheat)
                GameState.Instance.ApplyDayCheat(day);
            GameState.Instance.currentDay = day;
            GameState.Instance.shutdownUnlocked = false;
            ReloadDesktop();
        });
    }

    void ReloadDesktop()
    {
        windows.Clear();
        sessions.Clear();
        clippet = null;
        clippetLayer = null;
        startHint = null;
        startButton = null;
        toastGo = null;
        inspectFlash = null;
        inspectFlashImage = null;
        inspectCatcher = null;
        if (canvas != null)
            Destroy(canvas.gameObject);
        canvas = null;
        startMenu = null;
        shutdownButton = null;
        taskbar = null;
        TodoTracker.Instance.InitDay(GameState.Instance.currentDay);
        GameState.Instance.OnDayBegan();
        GameState.Instance.ApplyDiscordSpecials(refreshUi: false);
        BuildDesktop();
        RefreshIcons();
        if (GameState.Instance.currentDay <= 1)
            ShowIcon("gmail");
        if (GameState.Instance.currentDay >= 4)
            ShowIcon("unity");
        if (GameState.Instance.clippetUnlocked)
        {
            string dialogue = GameState.Instance.currentDay <= 1 ? "start" : "day" + GameState.Instance.currentDay;
            ShowClippet(dialogue);
        }
        OpenTodoForDay();
        RefreshStartHint();
        lastUnreadKey = null;
        SetAbnormalInspectMode(false);
    }

    void OpenTodoForDay()
    {
        ShowIcon("todo");
        OpenApp("todo", resetToInitial: false);
        if (windows.TryGetValue("todo", out var todoWindow) && todoWindow != null)
            todoWindow.PlaceTopRight(new Vector2(24f, 24f));
    }

    void Update()
    {
        if (startHint != null && startHint.gameObject.activeSelf)
            startHint.alpha = 0.12f + 0.4f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f));

        if (toastGo != null && Time.unscaledTime >= toastUntil)
        {
            Destroy(toastGo);
            toastGo = null;
        }

        HandleDayCheat();
        RefreshUnreadBadgesIfNeeded();
        GameState.Instance.ApplyDiscordSpecials();
        UpdateInspectFlash();
        if (clippet != null)
            clippet.RefreshInspectVisual();
    }

    void UpdateInspectFlash()
    {
        EnsureInspectFlash();
        if (inspectFlash == null)
            return;
        bool armed = GameState.Instance.AbnormalInspectArmed;
        if (!armed)
        {
            if (inspectFlash.gameObject.activeSelf)
            {
                inspectFlash.alpha = 0f;
                inspectFlash.blocksRaycasts = false;
                if (inspectFlashImage != null)
                    inspectFlashImage.raycastTarget = false;
                inspectFlash.gameObject.SetActive(false);
            }
            return;
        }

        if (!inspectFlash.gameObject.activeSelf)
            inspectFlash.gameObject.SetActive(true);
        inspectFlash.blocksRaycasts = true;
        if (inspectFlashImage != null)
            inspectFlashImage.raycastTarget = true;
        inspectFlash.transform.SetAsLastSibling();
        if (toastGo != null)
            toastGo.transform.SetAsLastSibling();
        var overlay = canvas != null ? canvas.transform.Find("DayOverlay") : null;
        if (overlay != null)
            overlay.SetAsLastSibling();
        if (clippetLayer != null)
            clippetLayer.SetAsLastSibling();
        inspectFlash.alpha = 0.06f + 0.1f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.5f));
    }

    string lastUnreadKey;

    void RefreshUnreadBadgesIfNeeded()
    {
        string key = (GameState.Instance.HasGmailUnread() ? "g" : "") + (GameState.Instance.HasDiscordAppUnread() ? "d" : "");
        if (key == lastUnreadKey)
            return;
        lastUnreadKey = key;
        RefreshIcons();
        RefreshTaskbar();
    }

    public void InvalidateUnreadBadges()
    {
        lastUnreadKey = null;
        RefreshUnreadBadgesIfNeeded();
    }

    void HandleDayCheat()
    {
        if (sessions.TryGetValue("discord", out var session) && session.discord != null && session.discord.BlocksDayCheat)
            return;

        for (int day = 1; day <= 7; day++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + day) || Input.GetKeyDown(KeyCode.Keypad0 + day))
            {
                JumpToDay(day);
                return;
            }
        }
    }

    void ShowToast(string message)
    {
        if (canvas == null)
            return;
        if (toastGo != null)
            Destroy(toastGo);

        var panel = UiBuilder.Panel(canvas.transform, "Toast", new Color(0.12f, 0.13f, 0.16f, 0.95f));
        toastGo = panel.gameObject;
        var rt = panel.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(520f, 48f);
        rt.anchoredPosition = new Vector2(0f, TaskbarHeight + 52f);
        var label = UiBuilder.Label(panel.transform, "T", message, 16, Color.white, TextAnchor.MiddleCenter, true);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(12f, 4f);
        lrt.offsetMax = new Vector2(-12f, -4f);
        toastGo.transform.SetAsLastSibling();
        toastUntil = Time.unscaledTime + 2.8f;
    }

    void RefreshTaskbar()
    {
        if (taskbar == null)
            return;
        for (int i = taskbar.childCount - 1; i >= 0; i--)
        {
            var child = taskbar.GetChild(i);
            if (child.name == "Start")
                continue;
            Destroy(child.gameObject);
        }

        int index = 0;
        var shown = new HashSet<string>();
        foreach (var appId in iconOrder)
        {
            if (AddOpenTaskbarIcon(appId, index))
            {
                shown.Add(appId);
                index++;
            }
        }
        foreach (var kv in windows)
        {
            if (shown.Contains(kv.Key))
                continue;
            if (AddOpenTaskbarIcon(kv.Key, index))
                index++;
        }

        if (GameState.hasInitialized())
            BuildWindowsSecurityTray();
    }

    bool AddOpenTaskbarIcon(string appId, int index)
    {
        if (!windows.TryGetValue(appId, out var window) || window == null || !window.gameObject.activeSelf)
            return false;

        var btn = UiBuilder.Button(taskbar, "TB_" + appId, Color.clear);
        var rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(48f, 48f);
        rt.anchoredPosition = new Vector2(160f + index * 56f, 0f);

        var icon = UiBuilder.Panel(btn.transform, "I", Color.white);
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        UiBuilder.Stretch(icon.rectTransform);
        var sprite = UiBuilder.LoadUi("TaskBar/" + appId);
        if (sprite != null)
            UiBuilder.ApplySprite(icon, sprite);
        else
            AppIconUtil.BindHover(icon, appId);

        if (AppHasUnread(appId))
            UiBuilder.UnreadDot(icon.transform, 28f, new Vector2(1f, 1f));
        var captured = appId;
        UiBuilder.BindClick(btn, () => OpenApp(captured, resetToInitial: false));
        return true;
    }

    void BuildWindowsSecurityTray()
    {
        var tray = UiBuilder.Panel(taskbar, "TraySecurity", new Color(0.08f, 0.09f, 0.12f, 0.95f));
        var trayRt = tray.rectTransform;
        trayRt.anchorMin = new Vector2(1f, 0.5f);
        trayRt.anchorMax = new Vector2(1f, 0.5f);
        trayRt.pivot = new Vector2(1f, 0.5f);
        trayRt.sizeDelta = new Vector2(44f, 44f);
        trayRt.anchoredPosition = new Vector2(-10f, 0f);

        var icon = UiBuilder.Panel(tray.transform, "I", Color.white);
        icon.sprite = AppIconUtil.WindowsSecurityOff();
        icon.preserveAspect = true;
        icon.raycastTarget = true;
        UiBuilder.Stretch(icon.rectTransform);
        icon.rectTransform.offsetMin = new Vector2(4f, 4f);
        icon.rectTransform.offsetMax = new Vector2(-4f, -4f);

        if (GameState.Instance.DefendDisabledActive)
        {
            var redXSprite = AppIconUtil.RedX();
            if (redXSprite != null)
            {
                var redX = UiBuilder.Panel(tray.transform, "RedX", Color.white);
                UiBuilder.ApplySprite(redX, redXSprite);
                redX.raycastTarget = false;
                var xRt = redX.rectTransform;
                xRt.anchorMin = new Vector2(1f, 0f);
                xRt.anchorMax = new Vector2(1f, 0f);
                xRt.pivot = new Vector2(1f, 0f);
                xRt.sizeDelta = new Vector2(22f, 22f);
                xRt.anchoredPosition = new Vector2(-1f, 1f);
            }

            var inspect = tray.gameObject.AddComponent<DiscordInspectTarget>();
            inspect.Bind("defendDisabled", "");
        }
    }

    public void RefreshDesktopVisuals()
    {
        RefreshIcons();
        RefreshTaskbar();
    }

    public void ShowIcon(string appId)
    {
        if (!iconVisible.ContainsKey(appId) || !iconVisible[appId])
        {
            iconVisible[appId] = true;
            if (!iconOrder.Contains(appId))
                iconOrder.Add(appId);
        }
        RefreshIcons();
        RefreshTaskbar();
    }

    void RefreshIcons()
    {
        if (iconLayer == null)
            return;
        for (int i = iconLayer.childCount - 1; i >= 0; i--)
            Destroy(iconLayer.GetChild(i).gameObject);

        int shown = 0;
        foreach (var appId in iconOrder)
        {
            if (!iconVisible.ContainsKey(appId) || !iconVisible[appId])
                continue;
            CreateIcon(appId, shown);
            shown++;
        }

        if (GameState.hasInitialized() && GameState.Instance.ExtraDesktopIconVisible)
            CreateIcon("web", shown, invertHover: true, inspectType: "deskApp", nameSuffix: "_extra");
    }

    void CreateIcon(string appId, int index, bool invertHover = false, string inspectType = null, string nameSuffix = null)
    {
        var info = CSVLoader.Instance.GetApp(appId);
        var label = info != null ? info.displayName : appId;

        var btn = UiBuilder.Button(iconLayer, "Icon_" + appId + (nameSuffix ?? ""), Color.clear);
        var rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        const int iconsPerColumn = 3;
        const float colW = 160f;
        const float rowH = 183f;
        int col = index / iconsPerColumn;
        int row = index % iconsPerColumn;
        rt.sizeDelta = new Vector2(150f, 165f);
        rt.anchoredPosition = new Vector2(24f + col * colW, -20f - row * rowH);

        var icon = UiBuilder.Panel(btn.transform, "Image", Color.white);
        var iconRt = icon.rectTransform;
        iconRt.anchorMin = new Vector2(0.5f, 1f);
        iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.sizeDelta = new Vector2(96f, 96f);
        iconRt.anchoredPosition = new Vector2(0f, -4f);
        AppIconUtil.BindHover(icon, appId, invertHover);
        icon.preserveAspect = true;
        icon.color = Color.white;
        if (!invertHover && AppHasUnread(appId))
            UiBuilder.UnreadDot(icon.transform, 36f, new Vector2(-6f, -6f), topRight: true);

        var text = UiBuilder.Label(btn.transform, "Label", label, 20, Color.white, TextAnchor.UpperCenter, true);
        text.rectTransform.anchorMin = new Vector2(0f, 0f);
        text.rectTransform.anchorMax = new Vector2(1f, 0f);
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(0f, 48f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 2f);

        if (!string.IsNullOrEmpty(inspectType))
        {
            var inspect = btn.gameObject.AddComponent<DiscordInspectTarget>();
            inspect.Bind(inspectType, "");
        }

        var open = btn.gameObject.AddComponent<DesktopIconClick>();
        open.appId = appId;
        open.resetToInitial = true;
    }

    static bool AppHasUnread(string appId)
    {
        if (appId == "gmail")
            return GameState.Instance.HasGmailUnread();
        if (appId == "discord")
            return GameState.Instance.HasDiscordAppUnread();
        return false;
    }

    public void SetAbnormalInspectMode(bool armed)
    {
        GameState.Instance.AbnormalInspectArmed = armed;
        EnsureInspectFlash();
        if (inspectFlash != null)
        {
            inspectFlash.gameObject.SetActive(armed);
            inspectFlash.alpha = armed ? 0.1f : 0f;
            inspectFlash.blocksRaycasts = armed;
            inspectFlash.interactable = armed;
        }
        if (inspectFlashImage != null)
            inspectFlashImage.raycastTarget = armed;
        if (clippet != null)
            clippet.RefreshInspectVisual();
        if (armed)
            BringClippetToFront();
        else
            ReleaseClippetLayer();
    }

    public void ResolveInspectTarget(string type, string identifier)
    {
        var result = GameState.Instance.HandleAbnormalTarget(type, identifier);
        if (result == GameState.InspectResult.Ignored)
            return;
        if (result == GameState.InspectResult.Found)
        {
            var info = GameState.Instance.FindAbnormal(type, identifier);
            OnAbnormalFound(info != null ? info.clippet : null);
            return;
        }
        OnInspectResult(result);
    }

    public void OnInspectResult(GameState.InspectResult result)
    {
        if (result == GameState.InspectResult.Ignored)
            return;

        GameState.Instance.InspectClickHandled = true;
        if (result == GameState.InspectResult.Miss)
        {
            GameState.Instance.AbnormalInspectArmed = false;
            SetAbnormalInspectMode(false);
            if (clippet == null && clippetLayer != null)
                clippet = ClippetView.Create(clippetLayer);
            clippet?.Play("noAbnormal");
            FmodAudio.PlaySfx(FmodAudio.SfxFalseAnomaly);
            return;
        }

        if (result == GameState.InspectResult.AlreadyFound)
        {
            SetAbnormalInspectMode(false);
            if (clippet == null && clippetLayer != null)
                clippet = ClippetView.Create(clippetLayer);
            clippet?.Play("abnormalAgain");
        }
    }

    public void OnAbnormalFound(string clippetLine)
    {
        FmodAudio.PlaySfx(FmodAudio.SfxTrueAnomaly);
        SetAbnormalInspectMode(false);
        TodoTracker.Instance.Evaluate();
        TodoTracker.Instance.ForceRefresh();

        if (clippet == null && clippetLayer != null)
            clippet = ClippetView.Create(clippetLayer);
        if (clippet != null)
        {
            clippet.RefreshInspectVisual();
            if (!string.IsNullOrWhiteSpace(clippetLine))
                clippet.Say(clippetLine, foundAbnormal: true);
        }

        RefreshTaskbar();

        FocusApp("todo");
        if (sessions.TryGetValue("todo", out var session) && session.todo != null)
            session.todo.FlashAbnormalTodo();
    }

    public void RestartGame()
    {
        GameState.Instance.ResetAll();
        iconVisible.Clear();
        iconOrder.Clear();
        lastUnreadKey = null;
        FmodAudio.ResetSession();
        ReloadDesktop();
    }

    public void OpenApp(string appId, bool resetToInitial)
    {
        if (startMenu != null)
            startMenu.SetActive(false);

        if (appId == "unity")
        {
            OpenUnityEnding();
            return;
        }

        if (windows.TryGetValue(appId, out var existing) && existing != null)
        {
            existing.gameObject.SetActive(true);
            existing.Focus();
            if (resetToInitial)
                ResetApp(appId);
            RefreshTaskbar();
            return;
        }

        var info = CSVLoader.Instance.GetApp(appId);
        if (info == null)
        {
            Debug.LogWarning("Unknown app " + appId);
            return;
        }

        var window = WindowView.Create(WindowLayer, appId, info.displayName, WindowWidth(info), WindowHeight(info));
        windows[appId] = window;
        PlaceDefault(window, appId);
        MountApp(window, appId);
        window.Focus();
        RefreshTaskbar();
    }

    public void FocusApp(string appId)
    {
        OpenApp(appId, resetToInitial: false);
    }

    void OpenUnityEnding()
    {
        if (clippetLayer == null)
            return;
        if (clippet == null)
            clippet = ClippetView.Create(clippetLayer);
        if (clippet.IsPlaying("end"))
        {
            BringClippetToFront();
            return;
        }
        clippet.Play("end");
    }

    public void OpenDiscord(string serverId, string channelId)
    {
        ShowIcon("discord");
        OpenApp("discord", resetToInitial: false);
        if (sessions.TryGetValue("discord", out var session) && session.discord != null)
            session.discord.Open(serverId, channelId);
    }

    static float WindowWidth(AppInfo info)
    {
        if (info.identifier == "todo")
            return 280f;
        if (info.identifier == "discord")
            return Mathf.Max(info.width, 860f);
        return Mathf.Max(info.width, 560f);
    }

    static float WindowHeight(AppInfo info)
    {
        if (info.identifier == "todo")
            return 280f * 679f / 473f;
        if (info.identifier == "discord")
            return Mathf.Max(info.height, 500f);
        return Mathf.Max(info.height, 420f);
    }

    void PlaceDefault(WindowView window, string appId)
    {
        if (appId == "todo")
            window.PlaceTopRight(new Vector2(24f, 24f));
        else if (appId == "gmail")
            window.PlaceCenter(new Vector2(-180f, 20f));
        else if (appId == "web")
            window.PlaceCenter(new Vector2(140f, 10f));
        else
            window.PlaceCenter(Vector2.zero);
    }

    void MountApp(WindowView window, string appId)
    {
        var session = new AppSession();
        sessions[appId] = session;
        if (appId == "todo")
        {
            session.todo = window.Content.gameObject.AddComponent<TodoApp>();
            session.todo.Build(window.Content);
        }
        else if (appId == "gmail")
        {
            session.gmail = window.Content.gameObject.AddComponent<GmailApp>();
            session.gmail.Build(window.Content);
        }
        else if (appId == "web")
        {
            session.web = window.Content.gameObject.AddComponent<WebApp>();
            session.web.Build(window.Content);
        }
        else if (appId == "discord")
        {
            var image = window.Content.GetComponent<Image>();
            if (image != null)
                image.color = new Color(0.19f, 0.20f, 0.22f);
            var title = window.transform.Find("TitleBar")?.GetComponent<Image>();
            if (title != null)
                title.color = new Color(0.12f, 0.13f, 0.16f);
            session.discord = window.Content.gameObject.AddComponent<DiscordApp>();
            session.discord.Build(window.Content);
        }
    }

    void ResetApp(string appId)
    {
        if (!sessions.TryGetValue(appId, out var session))
            return;
        session.gmail?.ResetToInitial();
        session.web?.ResetToInitial();
        session.todo?.ResetToInitial();
        session.discord?.ResetToInitial();
    }

    public void CloseApp(string appId)
    {
        if (!windows.TryGetValue(appId, out var window) || window == null)
            return;
        window.gameObject.SetActive(false);
        RefreshTaskbar();
    }

    public void OnWindowFocused(string appId)
    {
        if (windows.TryGetValue(appId, out var window) && window != null)
            window.transform.SetAsLastSibling();
        if (startMenu != null)
            startMenu.SetActive(false);
        if (clippet != null && clippet.IsTalking)
            BringClippetToFront();
    }

    public void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            var fallback = CSVLoader.Instance.FindWebpage(null);
            if (fallback == null)
                return;
            url = fallback.url;
        }

        ShowIcon("web");
        OpenApp("web", resetToInitial: false);
        if (sessions.TryGetValue("web", out var session) && session.web != null)
            session.web.Navigate(url);
    }
}

public class DesktopIconClick : MonoBehaviour, IPointerClickHandler
{
    public string appId;
    public bool resetToInitial = true;
    float lastClickAt = -10f;
    const float DoubleClickWindow = 0.4f;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        if (GameState.hasInitialized() && GameState.Instance.AbnormalInspectArmed)
            return;

        float now = Time.unscaledTime;
        bool doubleClick = eventData.clickCount >= 2 || (now - lastClickAt <= DoubleClickWindow);
        lastClickAt = now;
        if (!doubleClick)
            return;
        lastClickAt = -10f;
        if (DesktopController.hasInitialized())
            DesktopController.Instance.OpenApp(appId, resetToInitial);
    }
}

public class AbnormalInspectCatcher : MonoBehaviour, IPointerClickHandler
{
    static readonly List<RaycastResult> Hits = new List<RaycastResult>();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        if (!GameState.Instance.AbnormalInspectArmed)
            return;

        Hits.Clear();
        if (EventSystem.current != null)
            EventSystem.current.RaycastAll(eventData, Hits);

        DiscordInspectTarget target = null;
        for (int i = 0; i < Hits.Count; i++)
        {
            var go = Hits[i].gameObject;
            if (go == null || go == gameObject)
                continue;
            if (go.transform == transform || go.transform.IsChildOf(transform))
                continue;
            target = go.GetComponent<DiscordInspectTarget>();
            if (target == null)
                target = go.GetComponentInParent<DiscordInspectTarget>();
            if (target != null)
                break;
        }

        if (target != null)
            DesktopController.Instance.ResolveInspectTarget(target.type, target.identifier);
        else
            DesktopController.Instance.OnInspectResult(GameState.InspectResult.Miss);
    }
}
