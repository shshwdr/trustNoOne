using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DesktopController : Singleton<DesktopController>
{
    public const float TaskbarHeight = 40f;
    public RectTransform WindowLayer { get; private set; }

    Canvas canvas;
    RectTransform iconLayer;
    RectTransform taskbar;
    GameObject startMenu;
    Button shutdownButton;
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

        UiBuilder.EnsureEventSystem();
        BuildDesktop();
        ShowIcon("gmail");
        ShowIcon("todo");
        OpenApp("todo", resetToInitial: false);
        if (windows.TryGetValue("todo", out var todoWindow))
            todoWindow.PlaceTopRight(new Vector2(24f, 24f));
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

        var windowsPanel = UiBuilder.Panel(canvas.transform, "Windows", Color.clear);
        windowsPanel.raycastTarget = false;
        WindowLayer = windowsPanel.rectTransform;
        UiBuilder.Stretch(WindowLayer);
        WindowLayer.offsetMin = new Vector2(0f, TaskbarHeight);

        BuildTaskbar();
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
        var srt = start.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 0.5f);
        srt.sizeDelta = new Vector2(88f, 0f);
        srt.anchoredPosition = Vector2.zero;
        UiBuilder.Label(start.transform, "L", "Start", 16, Color.white, TextAnchor.MiddleCenter);
        var sl = start.transform.Find("L").GetComponent<RectTransform>();
        sl.anchorMin = Vector2.zero;
        sl.anchorMax = Vector2.one;
        sl.offsetMin = Vector2.zero;
        sl.offsetMax = Vector2.zero;
        UiBuilder.BindClick(start, ToggleStartMenu);

        var menu = UiBuilder.Panel(canvas.transform, "StartMenu", new Color(0.16f, 0.18f, 0.22f, 0.98f));
        startMenu = menu.gameObject;
        var mrt = menu.rectTransform;
        mrt.anchorMin = new Vector2(0f, 0f);
        mrt.anchorMax = new Vector2(0f, 0f);
        mrt.pivot = new Vector2(0f, 0f);
        mrt.sizeDelta = new Vector2(180f, 52f);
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
        RefreshShutdownState();
        RefreshTaskbar();
    }

    void ToggleStartMenu()
    {
        if (startMenu == null)
            return;
        startMenu.SetActive(!startMenu.activeSelf);
        if (startMenu.activeSelf)
            startMenu.transform.SetAsLastSibling();
        RefreshShutdownState();
    }

    public void UnlockShutdown()
    {
        GameState.Instance.shutdownUnlocked = true;
        RefreshShutdownState();
    }

    void RefreshShutdownState()
    {
        if (shutdownButton == null)
            return;
        bool on = GameState.Instance.shutdownUnlocked;
        shutdownButton.interactable = on;
        var img = shutdownButton.GetComponent<Image>();
        if (img != null)
            img.color = on ? new Color(0.55f, 0.18f, 0.18f) : new Color(0.28f, 0.18f, 0.18f);
    }

    void Shutdown()
    {
        if (!GameState.Instance.shutdownUnlocked)
            return;
        startMenu.SetActive(false);
        int next = GameState.Instance.currentDay + 1;
        var overlay = UiBuilder.Button(canvas.transform, "DayOverlay", Color.black);
        var rt = overlay.GetComponent<RectTransform>();
        UiBuilder.Stretch(rt);
        overlay.transform.SetAsLastSibling();
        var label = UiBuilder.Label(overlay.transform, "Day", "Day " + next, 42, Color.white, TextAnchor.MiddleCenter);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        UiBuilder.BindClick(overlay, () =>
        {
            GameState.Instance.currentDay = next;
            GameState.Instance.shutdownUnlocked = false;
            ReloadDesktop();
        });
    }

    void ReloadDesktop()
    {
        windows.Clear();
        sessions.Clear();
        if (canvas != null)
            Destroy(canvas.gameObject);
        canvas = null;
        startMenu = null;
        shutdownButton = null;
        taskbar = null;
        TodoTracker.Instance.InitDay(GameState.Instance.currentDay);
        BuildDesktop();
        RefreshIcons();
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
        foreach (var appId in iconOrder)
        {
            if (!iconVisible.ContainsKey(appId) || !iconVisible[appId])
                continue;
            var btn = UiBuilder.Button(taskbar, "TB_" + appId, new Color(0.22f, 0.24f, 0.28f));
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(32f, 32f);
            rt.anchoredPosition = new Vector2(110f + index * 38f, 0f);
            var icon = UiBuilder.Panel(btn.transform, "I", Color.white);
            icon.sprite = AppIconUtil.Load(appId);
            icon.preserveAspect = true;
            UiBuilder.Stretch(icon.rectTransform);
            var captured = appId;
            UiBuilder.BindClick(btn, () => OpenApp(captured, resetToInitial: false));
            index++;
        }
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
    }

    void CreateIcon(string appId, int index)
    {
        var info = CSVLoader.Instance.GetApp(appId);
        var label = info != null ? info.displayName : appId;

        var btn = UiBuilder.Button(iconLayer, "Icon_" + appId, Color.clear);
        var rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(100f, 110f);
        rt.anchoredPosition = new Vector2(24f, -20f - index * 122f);

        var icon = UiBuilder.Panel(btn.transform, "Image", Color.white);
        var iconRt = icon.rectTransform;
        iconRt.anchorMin = new Vector2(0.5f, 1f);
        iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.sizeDelta = new Vector2(64f, 64f);
        iconRt.anchoredPosition = new Vector2(0f, -4f);
        icon.sprite = AppIconUtil.Load(appId);
        icon.preserveAspect = true;
        icon.color = Color.white;

        var text = UiBuilder.Label(btn.transform, "Label", label, 16, Color.white, TextAnchor.UpperCenter, true);
        text.rectTransform.anchorMin = new Vector2(0f, 0f);
        text.rectTransform.anchorMax = new Vector2(1f, 0f);
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(0f, 36f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 2f);

        UiBuilder.BindClick(btn, () => OpenApp(appId, resetToInitial: true));
    }

    public void OpenApp(string appId, bool resetToInitial)
    {
        if (startMenu != null)
            startMenu.SetActive(false);

        if (windows.TryGetValue(appId, out var existing) && existing != null && existing.gameObject.activeSelf)
        {
            existing.Focus();
            return;
        }

        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            existing.Focus();
            if (resetToInitial)
                ResetApp(appId);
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
            return Mathf.Max(info.width, 300f);
        if (info.identifier == "discord")
            return Mathf.Max(info.width, 860f);
        return Mathf.Max(info.width, 560f);
    }

    static float WindowHeight(AppInfo info)
    {
        if (info.identifier == "todo")
            return Mathf.Max(info.height, 220f);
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
            var image = window.Content.GetComponent<Image>();
            if (image != null)
                image.color = UiBuilder.TodoYellow;
            var title = window.transform.Find("TitleBar")?.GetComponent<Image>();
            if (title != null)
                title.color = new Color(0.82f, 0.68f, 0.12f);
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
    }

    public void OnWindowFocused(string appId)
    {
        if (windows.TryGetValue(appId, out var window) && window != null)
            window.transform.SetAsLastSibling();
        if (startMenu != null)
            startMenu.SetActive(false);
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
