using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ClippetView : MonoBehaviour
{
    const float CharacterW = 150f;
    const float CharacterH = 170f;
    const float BubbleW = 280f;
    const float BubbleH = 150f;

    public bool IsTalking => bubble != null && bubble.gameObject.activeSelf;

    RectTransform bubble;
    Text speech;
    Text hint;
    Image portrait;
    Button bubbleButton;
    GameObject choiceRow;
    string dialogueId;
    List<ClippetLine> lines = new List<ClippetLine>();
    int index;
    bool choicesActive;

    public static ClippetView Create(Transform parent)
    {
        var root = UiBuilder.Panel(parent, "Clippet", Color.clear);
        root.raycastTarget = false;
        var view = root.gameObject.AddComponent<ClippetView>();
        var rt = root.rectTransform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(CharacterW + BubbleW + 16f, CharacterH + 8f);
        rt.anchoredPosition = new Vector2(-12f, 8f);

        var portrait = UiBuilder.Panel(root.transform, "Portrait", Color.white);
        portrait.raycastTarget = true;
        portrait.preserveAspect = true;
        portrait.sprite = LoadClippy();
        view.portrait = portrait;
        var hotspot = portrait.gameObject.AddComponent<ClippetHotspot>();
        hotspot.view = view;
        var prt = portrait.rectTransform;
        prt.anchorMin = new Vector2(1f, 0f);
        prt.anchorMax = new Vector2(1f, 0f);
        prt.pivot = new Vector2(1f, 0f);
        prt.sizeDelta = new Vector2(CharacterW, CharacterH);
        prt.anchoredPosition = Vector2.zero;

        var bubbleImg = UiBuilder.Button(root.transform, "Bubble", new Color(1f, 0.98f, 0.86f));
        var colors = bubbleImg.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.94f);
        colors.pressedColor = new Color(0.95f, 0.93f, 0.8f);
        bubbleImg.colors = colors;
        view.bubbleButton = bubbleImg;
        view.bubble = bubbleImg.GetComponent<RectTransform>();
        view.bubble.anchorMin = new Vector2(1f, 0f);
        view.bubble.anchorMax = new Vector2(1f, 0f);
        view.bubble.pivot = new Vector2(1f, 0f);
        view.bubble.sizeDelta = new Vector2(BubbleW, BubbleH);
        view.bubble.anchoredPosition = new Vector2(-CharacterW - 8f, 36f);
        UiBuilder.BindClick(bubbleImg, view.Advance);

        var tail = UiBuilder.Panel(view.bubble, "Tail", new Color(1f, 0.98f, 0.86f));
        tail.raycastTarget = false;
        var trt = tail.rectTransform;
        trt.anchorMin = new Vector2(1f, 0f);
        trt.anchorMax = new Vector2(1f, 0f);
        trt.pivot = new Vector2(0f, 0.5f);
        trt.sizeDelta = new Vector2(18f, 16f);
        trt.anchoredPosition = new Vector2(-4f, 28f);
        trt.localRotation = Quaternion.Euler(0f, 0f, -28f);

        view.speech = UiBuilder.Label(view.bubble, "Speech", "", 16, UiBuilder.TextDark, TextAnchor.UpperLeft, true);
        var srt = view.speech.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(14f, 36f);
        srt.offsetMax = new Vector2(-12f, -12f);

        view.hint = UiBuilder.Label(view.bubble, "Hint", "Click to continue", 12, new Color(0.45f, 0.45f, 0.42f), TextAnchor.LowerRight);
        var hrt = view.hint.rectTransform;
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(12f, 6f);
        hrt.offsetMax = new Vector2(-12f, 0f);

        view.BuildChoices();
        view.HideBubble();
        return view;
    }

    void BuildChoices()
    {
        var row = UiBuilder.Panel(bubble, "Choices", Color.clear);
        row.raycastTarget = false;
        choiceRow = row.gameObject;
        var rt = row.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 34f);
        rt.anchoredPosition = new Vector2(0f, 6f);

        var yes = UiBuilder.Button(row.transform, "Yes", new Color(0.72f, 0.88f, 0.62f));
        var yrt = yes.GetComponent<RectTransform>();
        yrt.anchorMin = new Vector2(0f, 0f);
        yrt.anchorMax = new Vector2(0.5f, 1f);
        yrt.offsetMin = new Vector2(12f, 0f);
        yrt.offsetMax = new Vector2(-4f, 0f);
        var yesLabel = UiBuilder.Label(yes.transform, "L", "Yes", 15, UiBuilder.TextDark, TextAnchor.MiddleCenter);
        yesLabel.fontStyle = FontStyle.Bold;
        Fill(yesLabel.rectTransform);
        UiBuilder.BindClick(yes, OnChooseYes);

        var no = UiBuilder.Button(row.transform, "No", new Color(0.90f, 0.78f, 0.78f));
        var nrt = no.GetComponent<RectTransform>();
        nrt.anchorMin = new Vector2(0.5f, 0f);
        nrt.anchorMax = new Vector2(1f, 1f);
        nrt.offsetMin = new Vector2(4f, 0f);
        nrt.offsetMax = new Vector2(-12f, 0f);
        var noLabel = UiBuilder.Label(no.transform, "L", "No", 15, UiBuilder.TextDark, TextAnchor.MiddleCenter);
        noLabel.fontStyle = FontStyle.Bold;
        Fill(noLabel.rectTransform);
        UiBuilder.BindClick(no, OnChooseNo);

        SetChoicesVisible(false);
    }

    public void Play(string id)
    {
        dialogueId = id;
        lines = CSVLoader.Instance.GetClippetDialogue(id);
        index = 0;
        choicesActive = false;
        if (lines.Count == 0)
        {
            HideBubble();
            return;
        }

        bubble.gameObject.SetActive(true);
        ShowCurrent();
        DesktopController.Instance.BringClippetToFront();
    }

    void Advance()
    {
        GameState.Instance.InspectClickHandled = true;
        if (choicesActive)
            return;
        if (lines == null || lines.Count == 0 || !bubble.gameObject.activeSelf)
            return;

        if (index >= lines.Count - 1 || lines[index].isEnd)
        {
            Finish();
            return;
        }

        index++;
        ShowCurrent();
    }

    void ShowCurrent()
    {
        if (index < 0 || index >= lines.Count)
            return;
        speech.text = lines[index].text;
        bool showChoices = dialogueId == "click" && lines[index].isEnd;
        SetChoicesVisible(showChoices);
        if (!showChoices)
            hint.text = lines[index].isEnd ? "Click to close" : "Click to continue";
    }

    void SetChoicesVisible(bool on)
    {
        choicesActive = on;
        if (choiceRow != null)
            choiceRow.SetActive(on);
        if (hint != null)
            hint.gameObject.SetActive(!on);
        if (bubbleButton != null)
            bubbleButton.interactable = !on;
        if (speech != null)
        {
            var srt = speech.rectTransform;
            srt.offsetMin = new Vector2(14f, on ? 44f : 22f);
        }
    }

    void OnChooseYes()
    {
        GameState.Instance.InspectClickHandled = true;
        SetChoicesVisible(false);
        Finish();
        if (GameState.Instance.AllAbnormalsFoundToday() || GameState.Instance.FindFirstUnfoundAbnormal() == null)
        {
            Play("clickNoHint");
            return;
        }

        var unfound = GameState.Instance.FindFirstUnfoundAbnormal();
        Say(unfound != null ? unfound.hint : "");
    }

    void OnChooseNo()
    {
        GameState.Instance.InspectClickHandled = true;
        SetChoicesVisible(false);
        Finish();
    }

    void Finish()
    {
        SetChoicesVisible(false);
        HideBubble();
        if (!string.IsNullOrEmpty(dialogueId))
            GameState.Instance.FinishClippetDialogue(dialogueId);
        RefreshInspectVisual();
    }

    public void Say(string text)
    {
        dialogueId = "";
        lines = new List<ClippetLine> { new ClippetLine { text = text ?? "", isEnd = true } };
        index = 0;
        bubble.gameObject.SetActive(true);
        ShowCurrent();
        DesktopController.Instance.BringClippetToFront();
    }

    public void OnPortraitClick(bool right)
    {
        GameState.Instance.InspectClickHandled = true;

        // Day 2 guidance must be fully read before portrait clicks do anything.
        if (GameState.Instance.currentDay >= 2 && !GameState.Instance.HasFlag("finishClippetDialogue_day2"))
            return;

        // While any Clippet bubble dialogue is open: no inspect arm, no click* dialogue.
        if (IsTalking)
            return;

        if (right)
        {
            if (GameState.Instance.currentDay < 2)
                return;

            bool arm = !GameState.Instance.AbnormalInspectArmed;
            GameState.Instance.AbnormalInspectArmed = arm;
            RefreshInspectVisual();
            DesktopController.Instance.SetAbnormalInspectMode(arm);
            if (arm)
                Play("rightClick");
            else
                HideBubble();
            return;
        }

        if (GameState.Instance.AbnormalInspectArmed)
        {
            DesktopController.Instance.OnInspectResult(GameState.InspectResult.Miss);
            return;
        }

        if (GameState.Instance.currentDay < 2)
            return;

        var clickLines = CSVLoader.Instance.GetClippetDialogue("click");
        if (clickLines.Count == 0)
            return;
        Play("click");
    }

    public void RefreshInspectVisual()
    {
        if (portrait != null)
            portrait.color = GameState.Instance.AbnormalInspectArmed
                ? new Color(1f, 0.72f, 0.72f)
                : Color.white;
    }

    void HideBubble()
    {
        SetChoicesVisible(false);
        if (bubble != null)
            bubble.gameObject.SetActive(false);
        if (DesktopController.hasInitialized() && !GameState.Instance.AbnormalInspectArmed)
            DesktopController.Instance.ReleaseClippetLayer();
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite LoadClippy()
    {
        var sprite = Resources.Load<Sprite>("clippet/clippy");
        if (sprite != null)
            return sprite;
        var tex = Resources.Load<Texture2D>("clippet/clippy");
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return AppIconUtil.Load("todo");
    }
}

public class ClippetHotspot : MonoBehaviour, IPointerClickHandler
{
    public ClippetView view;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            view?.OnPortraitClick(true);
        else if (eventData.button == PointerEventData.InputButton.Left)
            view?.OnPortraitClick(false);
    }
}
