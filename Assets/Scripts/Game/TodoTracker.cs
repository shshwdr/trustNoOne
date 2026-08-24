using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TodoTracker : Singleton<TodoTracker>
{
    readonly HashSet<string> visible = new HashSet<string>();
    readonly HashSet<string> completed = new HashSet<string>();

    public event System.Action Changed;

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
                if (when.Count == 0)
                    continue;
                if (!when.All(GameState.Instance.HasFlag))
                    continue;

                completed.Add(todo.identifier);
                changed = true;
                progressed = true;
                RunActions(todo.CompleteActions);
            }
        }

        if (changed)
            Changed?.Invoke();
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
        Changed?.Invoke();
        Evaluate();
    }

    void RunActions(List<string> actions)
    {
        foreach (var action in actions)
        {
            if (action.StartsWith("addTodo_"))
                AddTodo(action.Substring("addTodo_".Length));
            else if (action == "endDay")
                DesktopController.Instance.UnlockShutdown();
            else
                Debug.LogWarning("Unknown completeAction " + action);
        }
    }
}
