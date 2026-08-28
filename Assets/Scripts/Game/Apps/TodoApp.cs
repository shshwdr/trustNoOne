using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TodoApp : MonoBehaviour
{
    RectTransform listContent;
    readonly Dictionary<string, TodoRow> rows = new Dictionary<string, TodoRow>();
    readonly HashSet<string> typing = new HashSet<string>();

    class TodoRow
    {
        public GameObject root;
        public Text label;
        public Image strike;
        public string fullText;
    }

    public void Build(RectTransform content)
    {
        var window = content.GetComponentInParent<WindowView>();
        var clipboard = UiBuilder.LoadUi("Page_ToDoList");
        if (window != null && clipboard != null)
            window.ApplyTodoClipboard(clipboard);

        var bg = content.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = Color.clear;
            bg.raycastTarget = false;
        }

        var scroll = UiBuilder.Scroll(content, "Todos", out listContent);
        var scrollRt = scroll.GetComponent<RectTransform>();
        PadToClipboardPaper(scrollRt, window != null ? (RectTransform)window.transform : content);
        scroll.GetComponent<Image>().color = Color.clear;
        var layout = listContent.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.padding = new RectOffset(8, 8, 4, 8);
            layout.spacing = GameConfig.Instance.todoItemSpacing;
        }

        TodoTracker.Instance.Changed += Sync;
        TodoTracker.Instance.TodoAdded += OnTodoAdded;
        Sync();
    }

    static void PadToClipboardPaper(RectTransform scroll, RectTransform window)
    {
        const float ArtW = 473f;
        const float ArtH = 679f;
        float w = window != null ? window.sizeDelta.x : 280f;
        float h = window != null ? window.sizeDelta.y : 400f;
        scroll.anchorMin = Vector2.zero;
        scroll.anchorMax = Vector2.one;
        scroll.pivot = new Vector2(0.5f, 0.5f);
        scroll.offsetMin = new Vector2(w * 68f / ArtW, h * 58f / ArtH);
        scroll.offsetMax = new Vector2(-w * 66f / ArtW, -h * 142f / ArtH);
    }

    void OnDestroy()
    {
        if (!TodoTracker.hasInitialized())
            return;
        TodoTracker.Instance.Changed -= Sync;
        TodoTracker.Instance.TodoAdded -= OnTodoAdded;
    }

    public void ResetToInitial()
    {
        Sync();
    }

    void OnTodoAdded(string id)
    {
        typing.Add(id);
        DesktopController.Instance.FocusApp("todo");
    }

    void Sync()
    {
        if (listContent == null)
            return;

        var visible = new List<TodoInfo>(TodoTracker.Instance.VisibleTodos(GameState.Instance.currentDay));
        var keep = new HashSet<string>();
        foreach (var todo in visible)
        {
            keep.Add(todo.identifier);
            if (!rows.ContainsKey(todo.identifier))
                CreateRow(todo, typing.Contains(todo.identifier));
            else
                UpdateRow(todo);
        }

        var remove = new List<string>();
        foreach (var id in rows.Keys)
        {
            if (!keep.Contains(id))
                remove.Add(id);
        }

        foreach (var id in remove)
        {
            if (rows[id].root != null)
                Destroy(rows[id].root);
            rows.Remove(id);
            typing.Remove(id);
        }
    }

    void CreateRow(TodoInfo todo, bool typewrite)
    {
        var row = UiBuilder.Panel(listContent, "Todo_" + todo.identifier, Color.clear);
        UiBuilder.Layout(row, 32f, 32f);
        bool done = TodoTracker.Instance.IsCompleted(todo.identifier);
        string prefix = done ? "\u2713 " : "\u25A1 ";
        string display = GameState.Instance.FormatTodoText(todo);
        var label = UiBuilder.Label(row.transform, "Text", typewrite ? prefix : prefix + display, 18, UiBuilder.TextDark, TextAnchor.MiddleLeft);
        if (done)
            label.fontStyle = FontStyle.Italic;
        Stretch(label.rectTransform);

        var strike = UiBuilder.Panel(row.transform, "Strike", new Color(0.15f, 0.15f, 0.15f, 0.85f));
        var srt = strike.rectTransform;
        srt.anchorMin = new Vector2(0f, 0.5f);
        srt.anchorMax = new Vector2(1f, 0.5f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(-8f, 1.5f);
        srt.anchoredPosition = Vector2.zero;
        strike.raycastTarget = false;
        strike.enabled = done && !typewrite;

        var info = new TodoRow
        {
            root = row.gameObject,
            label = label,
            strike = strike,
            fullText = display
        };
        rows[todo.identifier] = info;
        row.transform.SetAsLastSibling();

        if (typewrite)
            StartCoroutine(Typewrite(todo.identifier, prefix, display));
    }

    void UpdateRow(TodoInfo todo)
    {
        if (!rows.TryGetValue(todo.identifier, out var info) || info.label == null)
            return;
        if (typing.Contains(todo.identifier))
            return;

        bool done = TodoTracker.Instance.IsCompleted(todo.identifier);
        string prefix = done ? "\u2713 " : "\u25A1 ";
        info.label.text = prefix + GameState.Instance.FormatTodoText(todo);
        info.label.fontStyle = done ? FontStyle.Italic : FontStyle.Normal;
        if (info.strike != null)
            info.strike.enabled = done;
    }

    IEnumerator Typewrite(string id, string prefix, string text)
    {
        if (!rows.TryGetValue(id, out var info) || info.label == null)
            yield break;

        info.label.text = prefix;
        for (int i = 0; i < text.Length; i++)
        {
            if (info.label == null)
                yield break;
            info.label.text = prefix + text.Substring(0, i + 1);
            yield return new WaitForSeconds(0.038f);
        }

        typing.Remove(id);
        var todo = CSVLoader.Instance.todoInfoMap.ContainsKey(id) ? CSVLoader.Instance.todoInfoMap[id] : null;
        if (todo != null)
            UpdateRow(todo);
    }

    public void FlashAbnormalTodo()
    {
        Sync();
        foreach (var todo in TodoTracker.Instance.VisibleTodos(GameState.Instance.currentDay))
        {
            if (!todo.IsClippetAbnormalTodo)
                continue;
            UpdateRow(todo);
            if (rows.TryGetValue(todo.identifier, out var info) && info.label != null)
                StartCoroutine(FlashRow(info.label));
            break;
        }
    }

    IEnumerator FlashRow(Text label)
    {
        if (label == null)
            yield break;
        var baseColor = UiBuilder.TextDark;
        var flashColor = new Color(0.85f, 0.12f, 0.12f);
        for (int i = 0; i < 3; i++)
        {
            if (label == null)
                yield break;
            label.color = flashColor;
            yield return new WaitForSeconds(0.18f);
            if (label == null)
                yield break;
            label.color = baseColor;
            yield return new WaitForSeconds(0.18f);
        }
        if (label != null)
            label.color = baseColor;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 0f);
        rt.offsetMax = new Vector2(-4f, 0f);
    }
}
