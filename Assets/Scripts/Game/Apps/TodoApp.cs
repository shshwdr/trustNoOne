using UnityEngine;
using UnityEngine.UI;

public class TodoApp : MonoBehaviour
{
    RectTransform listContent;

    public void Build(RectTransform content)
    {
        var bg = content.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = UiBuilder.TodoYellow;
            bg.raycastTarget = true;
        }

        var scroll = UiBuilder.Scroll(content, "Todos", out listContent);
        UiBuilder.Stretch(scroll.GetComponent<RectTransform>());
        scroll.GetComponent<Image>().color = Color.clear;

        TodoTracker.Instance.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (TodoTracker.hasInitialized())
            TodoTracker.Instance.Changed -= Refresh;
    }

    public void ResetToInitial()
    {
        Refresh();
    }

    void Refresh()
    {
        if (listContent == null)
            return;

        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);

        foreach (var todo in TodoTracker.Instance.VisibleTodos(GameState.Instance.currentDay))
        {
            var row = UiBuilder.Panel(listContent, "Todo_" + todo.identifier, Color.clear);
            UiBuilder.Layout(row, 32f, 32f);
            var done = TodoTracker.Instance.IsCompleted(todo.identifier);
            var label = UiBuilder.Label(row.transform, "Text", (done ? "\u2713 " : "\u25A1 ") + todo.text, 18, UiBuilder.TextDark, TextAnchor.MiddleLeft);
            if (done)
                label.fontStyle = FontStyle.Italic;
            Stretch(label.rectTransform);

            if (done)
            {
                var strike = UiBuilder.Panel(row.transform, "Strike", new Color(0.15f, 0.15f, 0.15f, 0.85f));
                var srt = strike.rectTransform;
                srt.anchorMin = new Vector2(0f, 0.5f);
                srt.anchorMax = new Vector2(1f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(-8f, 1.5f);
                srt.anchoredPosition = Vector2.zero;
                strike.raycastTarget = false;
            }
        }
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 0f);
        rt.offsetMax = new Vector2(-4f, 0f);
    }
}
