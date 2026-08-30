using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TodoTracker : Singleton<TodoTracker>
{
    readonly HashSet<string> visible = new HashSet<string>();
    readonly HashSet<string> completed = new HashSet<string>();

    public event System.Action Changed;
    public event System.Action<string> TodoAdded;

    public void InitDay(int day)
    {
        visible.Clear();
        completed.Clear();
        foreach (var todo in CSVLoader.Instance.todoList)
        {
            if (todo.day == day && todo.startVisible)
                visible.Add(todo.identifier);
        }

        Evaluate();
        Changed?.Invoke();
    }

    public IEnumerable<TodoInfo> VisibleTodos(int day)
    {
        return CSVLoader.Instance.todoList.Where(t => t.day == day && visible.Contains(t.identifier));
    }

    public bool IsCompleted(string id) => completed.Contains(id);
    public bool IsVisible(string id) => visible.Contains(id);

    public void Evaluate()
    {
        bool changed = false;
        bool progressed = true;
        int guard = 0;
        while (progressed && guard++ < 12)
        {
            progressed = false;
            foreach (var todo in CSVLoader.Instance.todoList)
            {
                if (!visible.Contains(todo.identifier) || completed.Contains(todo.identifier))
                    continue;
                var when = todo.CompleteWhenFlags;
                bool done = when.Count > 0 && when.All(HasCompleteFlag);
                if (!done && todo.IsClippetAbnormalTodo)
                {
                    int day = GameState.Instance.currentDay;
                    int total = GameState.Instance.AbnormalsTotal(day);
                    done = total > 0 && GameState.Instance.AbnormalsFound(day) >= total;
                }
                if (!done)
                    continue;

                completed.Add(todo.identifier);
                FmodAudio.PlaySfx(FmodAudio.SfxTodoList);
                changed = true;
                progressed = true;
                RunActions(todo.CompleteActions);
            }

            if (RevealStartWhenTodos())
            {
                changed = true;
                progressed = true;
            }
        }

        if (changed)
        {
            if (CanEndDay(GameState.Instance.currentDay))
                DesktopController.Instance.UnlockShutdown();
            Changed?.Invoke();
        }
    }

    public bool CanEndDay(int day)
    {
        var required = CSVLoader.Instance.todoList
            .Where(t => t.day == day && !t.StartWhenAllOther)
            .ToList();
        return required.Count > 0 && required.All(t => completed.Contains(t.identifier));
    }

    bool RevealStartWhenTodos()
    {
        bool added = false;
        int day = GameState.Instance.currentDay;
        foreach (var todo in CSVLoader.Instance.todoList)
        {
            if (todo.day != day || visible.Contains(todo.identifier))
                continue;
            if (!StartWhenSatisfied(todo))
                continue;
            visible.Add(todo.identifier);
            TodoAdded?.Invoke(todo.identifier);
            added = true;
        }

        return added;
    }

    bool StartWhenSatisfied(TodoInfo todo)
    {
        var flags = todo.StartWhenFlags;
        if (flags.Count == 0)
            return false;
        if (todo.StartWhenAllOther)
            return OthersComplete(todo.day, todo.identifier);
        foreach (var flag in flags)
        {
            if (!HasStartFlag(flag, todo))
                return false;
        }
        return true;
    }

    static bool HasStartFlag(string flag, TodoInfo todo)
    {
        if (string.IsNullOrWhiteSpace(flag))
            return false;
        if (flag == "allOther")
            return true;
        if (flag.StartsWith("clippet_"))
            return GameState.Instance.HasFlag("finishClippetDialogue_" + flag.Substring("clippet_".Length));
        if (flag.StartsWith("discordMessage_"))
            return GameState.Instance.WasDiscordRead(flag.Substring("discordMessage_".Length));
        return GameState.Instance.HasFlag(flag);
    }

    bool OthersComplete(int day, string selfId)
    {
        var others = CSVLoader.Instance.todoList
            .Where(t => t.day == day && t.identifier != selfId && !t.StartWhenAllOther)
            .ToList();
        return others.Count > 0 && others.All(t => completed.Contains(t.identifier));
    }

    static bool HasCompleteFlag(string flag)
    {
        if (GameState.Instance.HasFlag(flag))
            return true;
        if (flag.StartsWith("finishDialogue_"))
            return GameState.Instance.HasFlag("finishClippetDialogue_" + flag.Substring("finishDialogue_".Length));
        if (flag.StartsWith("discordFinish_"))
            return GameState.Instance.IsDiscordComplete(flag.Substring("discordFinish_".Length));
        return false;
    }

    public void AddTodo(string id)
    {
        if (string.IsNullOrEmpty(id) || visible.Contains(id))
            return;
        if (!CSVLoader.Instance.todoInfoMap.ContainsKey(id))
        {
            Debug.LogWarning("Unknown todo " + id);
            return;
        }

        visible.Add(id);
        TodoAdded?.Invoke(id);
        Changed?.Invoke();
        Evaluate();
    }

    public void ForceRefresh()
    {
        Changed?.Invoke();
    }

    void RunActions(List<string> actions)
    {
        foreach (var action in actions)
        {
            if (action.StartsWith("addTodo_"))
                AddTodo(action.Substring("addTodo_".Length));
            else if (action == "endDay")
                DesktopController.Instance.OnDayReadyToEnd();
            else
                Debug.LogWarning("Unknown completeAction " + action);
        }
    }
}
