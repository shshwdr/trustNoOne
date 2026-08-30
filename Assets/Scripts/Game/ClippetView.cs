using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ClippetView : MonoBehaviour
{
    const float CharacterW = 150f;
    const float CharacterH = 170f;
    const float BubbleArtW = 432f;
    const float BubbleArtH = 244f;
    const float BubbleW = 304f;
    const float BubbleH = BubbleW * BubbleArtH / BubbleArtW;
    const float BubblePadL = BubbleW * 28f / BubbleArtW;
    const float BubblePadT = BubbleH * 26f / BubbleArtH;
    const float BubblePadB = BubbleH * 30f / BubbleArtH;
    const int SpeechFontSize = 20;
    static float BubblePadR => GameConfig.Instance.clippetBubblePadRight;
    const string AnimFolder = "Clipper";
    const string PrefixGreet = "Cli_Greet";
    const string PrefixHappy = "Cli_Happy";
    const string PrefixSpeak = "Cli_Speak";
    const string PrefixSleep = "Cli_Sleep";

    static readonly Regex LinkTag = new Regex(
        @"<link=([^>]+)>(.*?)</link>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase);

    public bool IsTalking => bubble != null && bubble.gameObject.activeSelf;
    public bool IsPlaying(string id) => IsTalking && dialogueId == id;

    RectTransform bubble;
    Text speech;
    RectTransform speechFlow;
    Text hint;
    Image portrait;
    Button bubbleButton;
    GameObject choiceRow;
    GameObject restartRow;
    GameObject replyRow;
    Text replyLabel;
    string dialogueId;
    List<ClippetLine> lines = new List<ClippetLine>();
    int index;
    bool choicesActive;
    bool waitingForLink;
    bool waitingForRestart;
    bool waitingForReply;
    bool talkSession;
    bool happyAnim;
    bool greetIntroActive;
    string currentAnimPrefix;
    int animFrame;
    float animElapsed;
    int animLoopsLeft;
    float sleepAt = -1f;
    static Sprite[] allClipperSprites;
    static readonly Dictionary<string, Sprite[]> clipperAnims = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);

    public static ClippetView Create(Transform parent)
    {
        var root = UiBuilder.Panel(parent, "Clippet", Color.clear);
        root.raycastTarget = false;
        var view = root.gameObject.AddComponent<ClippetView>();
        var rt = root.rectTransform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(CharacterW + BubbleW + 16f, Mathf.Max(CharacterH, BubbleH + 28f) + 8f);
        rt.anchoredPosition = new Vector2(-12f, 8f);

        var portrait = UiBuilder.Panel(root.transform, "Portrait", Color.white);
        portrait.raycastTarget = true;
        portrait.preserveAspect = true;
        view.portrait = portrait;
        var hotspot = portrait.gameObject.AddComponent<ClippetHotspot>();
        hotspot.view = view;
        var prt = portrait.rectTransform;
        prt.anchorMin = new Vector2(1f, 0f);
        prt.anchorMax = new Vector2(1f, 0f);
        prt.pivot = new Vector2(1f, 0f);
        prt.sizeDelta = new Vector2(CharacterW, CharacterH);
        prt.anchoredPosition = Vector2.zero;

        var bubbleImg = UiBuilder.Button(root.transform, "Bubble", Color.white);
        var bubbleSprite = UiBuilder.LoadUi("Page_Clip_Bubble");
        if (bubbleSprite != null)
            UiBuilder.ApplySprite(bubbleImg.image, bubbleSprite);
        var colors = bubbleImg.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.96f);
        colors.pressedColor = new Color(0.96f, 0.94f, 0.88f);
        colors.disabledColor = Color.white;
        bubbleImg.colors = colors;
        view.bubbleButton = bubbleImg;
        view.bubble = bubbleImg.GetComponent<RectTransform>();
        view.bubble.anchorMin = new Vector2(1f, 0f);
        view.bubble.anchorMax = new Vector2(1f, 0f);
        view.bubble.pivot = new Vector2(1f, 0f);
        view.bubble.sizeDelta = new Vector2(BubbleW, BubbleH);
        view.bubble.anchoredPosition = new Vector2(-CharacterW - 4f, 28f);
        UiBuilder.BindClick(bubbleImg, view.Advance);

        view.speech = UiBuilder.Label(view.bubble, "Speech", "", SpeechFontSize, UiBuilder.TextDark, TextAnchor.UpperLeft, true);
        view.speech.resizeTextForBestFit = true;
        view.speech.resizeTextMinSize = 12;
        view.speech.resizeTextMaxSize = SpeechFontSize;
        view.speech.verticalOverflow = VerticalWrapMode.Truncate;
        var srt = view.speech.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(BubblePadL, BubblePadB + 18f);
        srt.offsetMax = new Vector2(-BubblePadR, -BubblePadT);

        var flow = UiBuilder.Panel(view.bubble, "SpeechFlow", Color.clear);
        flow.raycastTarget = false;
        view.speechFlow = flow.rectTransform;
        view.speechFlow.anchorMin = Vector2.zero;
        view.speechFlow.anchorMax = Vector2.one;
        view.speechFlow.offsetMin = new Vector2(BubblePadL, BubblePadB + 18f);
        view.speechFlow.offsetMax = new Vector2(-BubblePadR, -BubblePadT);
        var vlg = flow.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 0f;
        vlg.padding = new RectOffset(0, 0, 0, 0);
        flow.gameObject.SetActive(false);

        view.hint = UiBuilder.Label(view.bubble, "Hint", "Click to continue", 12, new Color(0.45f, 0.45f, 0.42f), TextAnchor.LowerRight);
        var hrt = view.hint.rectTransform;
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(BubblePadL, BubblePadB);
        hrt.offsetMax = new Vector2(-BubblePadR, -BubblePadT);

        view.BuildChoices();
        view.BuildRestart();
        view.BuildReply();
        view.HideBubble();
        view.PlayAnim(PrefixSleep);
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
        rt.sizeDelta = new Vector2(-(BubblePadL + BubblePadR), 34f);
        rt.anchoredPosition = new Vector2((BubblePadL - BubblePadR) * 0.5f, BubblePadB);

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

    void BuildRestart()
    {
        var row = UiBuilder.Panel(bubble, "Restart", Color.clear);
        row.raycastTarget = false;
        restartRow = row.gameObject;
        var rt = row.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(-(BubblePadL + BubblePadR), 34f);
        rt.anchoredPosition = new Vector2((BubblePadL - BubblePadR) * 0.5f, BubblePadB);

        var btn = UiBuilder.Button(row.transform, "RestartBtn", new Color(0.72f, 0.88f, 0.62f));
        UiBuilder.Stretch(btn.GetComponent<RectTransform>());
        btn.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 0f);
        btn.GetComponent<RectTransform>().offsetMax = new Vector2(-12f, 0f);
        var label = UiBuilder.Label(btn.transform, "L", "restart game", 15, UiBuilder.TextDark, TextAnchor.MiddleCenter);
        label.fontStyle = FontStyle.Bold;
        Fill(label.rectTransform);
        UiBuilder.BindClick(btn, OnRestartGame);
        restartRow.SetActive(false);
    }

    void BuildReply()
    {
        var row = UiBuilder.Panel(bubble, "Reply", Color.clear);
        row.raycastTarget = false;
        replyRow = row.gameObject;
        var rt = row.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(-(BubblePadL + BubblePadR), 52f);
        rt.anchoredPosition = new Vector2((BubblePadL - BubblePadR) * 0.5f, BubblePadB);

        var btn = UiBuilder.Button(row.transform, "ReplyBtn", new Color(0.72f, 0.88f, 0.62f));
        UiBuilder.Stretch(btn.GetComponent<RectTransform>());
        btn.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 0f);
        btn.GetComponent<RectTransform>().offsetMax = new Vector2(-12f, 0f);
        replyLabel = UiBuilder.Label(btn.transform, "L", "", 13, UiBuilder.TextDark, TextAnchor.MiddleCenter, true);
        replyLabel.fontStyle = FontStyle.Bold;
        Fill(replyLabel.rectTransform);
        UiBuilder.BindClick(btn, OnChooseReply);
        replyRow.SetActive(false);
    }

    public void PlayDayGreeting()
    {
        CancelSleepCountdown();
        greetIntroActive = true;
        PlayAnim(PrefixGreet, GameConfig.Instance.clippetGreetLoopCount);
    }

    public void Play(string id)
    {
        dialogueId = id;
        lines = CSVLoader.Instance.GetClippetDialogue(id);
        index = 0;
        choicesActive = false;
        waitingForLink = false;
        waitingForRestart = false;
        waitingForReply = false;
        happyAnim = false;
        CancelSleepCountdown();
        if (lines.Count == 0)
        {
            HideBubble();
            return;
        }

        talkSession = true;
        bubble.gameObject.SetActive(true);
        ShowCurrent();
        DesktopController.Instance.BringClippetToFront();
    }

    void Advance()
    {
        GameState.Instance.InspectClickHandled = true;
        if (choicesActive || waitingForLink || waitingForRestart || waitingForReply)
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

        FmodAudio.PlaySfx(FmodAudio.SfxClippetDialogue);

        var line = lines[index];
        waitingForLink = false;
        waitingForRestart = RequiresRestart(line);
        string replyText = (line.choice ?? "").Trim();
        waitingForReply = !waitingForRestart && replyText.Length > 0;
        bool showChoices = dialogueId == "click" && line.isEnd && !waitingForRestart && !waitingForReply;

        ClearSpeechFlow();
        if (TryParseLink(line.text, out var prefix, out var url, out var label, out var suffix))
        {
            waitingForLink = true;
            speech.text = "";
            speech.enabled = false;
            BuildLinkedSpeech(prefix, url, label, suffix);
            hint.text = "Click the link to continue";
        }
        else
        {
            speech.enabled = true;
            speech.text = line.text;
            if (speechFlow != null)
                speechFlow.gameObject.SetActive(false);
            if (!showChoices && !waitingForRestart && !waitingForReply)
                hint.text = line.isEnd ? "Click to close" : "Click to continue";
        }

        SetChoicesVisible(showChoices);
        SetRestartVisible(waitingForRestart);
        SetReplyVisible(waitingForReply, waitingForReply ? replyText : null);
        ApplyBubbleChrome();
        RefreshTalkAnim();
    }

    bool RequiresRestart(ClippetLine line)
    {
        if (line == null)
            return false;
        if (line.HasAction("restart"))
            return true;
        return dialogueId == "end" && line.isEnd;
    }

    void SetChoicesVisible(bool on)
    {
        choicesActive = on;
        if (choiceRow != null)
            choiceRow.SetActive(on);
        ApplyBubbleChrome();
    }

    void SetRestartVisible(bool on)
    {
        waitingForRestart = on;
        if (restartRow != null)
            restartRow.SetActive(on);
        ApplyBubbleChrome();
    }

    void SetReplyVisible(bool on, string label = null)
    {
        waitingForReply = on;
        if (replyLabel != null && !string.IsNullOrEmpty(label))
            replyLabel.text = label;
        if (replyRow != null)
            replyRow.SetActive(on);
        ApplyBubbleChrome();
    }

    void ApplyBubbleChrome()
    {
        bool blockAdvance = choicesActive || waitingForLink || waitingForRestart || waitingForReply;
        if (bubbleButton != null)
            bubbleButton.interactable = !blockAdvance;
        if (hint != null)
            hint.gameObject.SetActive(!choicesActive && !waitingForRestart && !waitingForReply);
        float chrome = waitingForReply ? 56f : ((choicesActive || waitingForRestart) ? 38f : 18f);
        StretchSpeech(BubblePadB + chrome);
        if (bubble != null)
            bubble.sizeDelta = new Vector2(BubbleW, BubbleH);
    }

    void StretchSpeech(float bottom)
    {
        if (speech != null)
        {
            var srt = speech.rectTransform;
            srt.offsetMin = new Vector2(BubblePadL, bottom);
            srt.offsetMax = new Vector2(-BubblePadR, -BubblePadT);
        }
        if (speechFlow != null)
        {
            speechFlow.offsetMin = new Vector2(BubblePadL, bottom);
            speechFlow.offsetMax = new Vector2(-BubblePadR, -BubblePadT);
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

    void OnChooseReply()
    {
        GameState.Instance.InspectClickHandled = true;
        SetReplyVisible(false);
        if (lines == null || lines.Count == 0)
        {
            Finish();
            return;
        }
        if (index >= lines.Count - 1 || lines[index].isEnd)
        {
            Finish();
            return;
        }
        index++;
        ShowCurrent();
    }

    void OnRestartGame()
    {
        GameState.Instance.InspectClickHandled = true;
        if (DesktopController.hasInitialized())
            DesktopController.Instance.RestartGame();
    }

    void Finish()
    {
        SetChoicesVisible(false);
        SetRestartVisible(false);
        SetReplyVisible(false);
        waitingForLink = false;
        HideBubble();
        if (!string.IsNullOrEmpty(dialogueId))
            GameState.Instance.FinishClippetDialogue(dialogueId);
        RefreshInspectVisual();
    }

    public void Say(string text, bool foundAbnormal = false)
    {
        dialogueId = "";
        lines = new List<ClippetLine> { new ClippetLine { text = text ?? "", isEnd = true } };
        index = 0;
        waitingForLink = false;
        waitingForRestart = false;
        waitingForReply = false;
        happyAnim = foundAbnormal;
        if (foundAbnormal)
            greetIntroActive = false;
        CancelSleepCountdown();
        talkSession = true;
        bubble.gameObject.SetActive(true);
        ShowCurrent();
        DesktopController.Instance.BringClippetToFront();
    }

    public void OnPortraitClick(bool right)
    {
        GameState.Instance.InspectClickHandled = true;

        // While any Clippet bubble dialogue is open: no inspect arm, no click dialogue.
        if (IsTalking)
            return;

        if (right)
        {
            if (GameState.Instance.currentDay < 2)
                return;

            bool arm = !GameState.Instance.AbnormalInspectArmed;
            FmodAudio.PlaySfx(FmodAudio.SfxActivateClipplet);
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
        bool endedTalk = talkSession;
        talkSession = false;
        SetChoicesVisible(false);
        SetRestartVisible(false);
        SetReplyVisible(false);
        waitingForLink = false;
        ClearSpeechFlow();
        if (bubble != null)
            bubble.gameObject.SetActive(false);
        if (DesktopController.hasInitialized() && !GameState.Instance.AbnormalInspectArmed)
            DesktopController.Instance.ReleaseClippetLayer();
        if (endedTalk)
            BeginSleepCountdown();
    }

    static bool TryParseLink(string raw, out string prefix, out string url, out string label, out string suffix)
    {
        prefix = "";
        url = "";
        label = "";
        suffix = "";
        if (string.IsNullOrEmpty(raw))
            return false;
        var match = LinkTag.Match(raw);
        if (!match.Success)
            return false;
        prefix = raw.Substring(0, match.Index);
        url = (match.Groups[1].Value ?? "").Trim();
        label = match.Groups[2].Value;
        suffix = raw.Substring(match.Index + match.Length);
        return !string.IsNullOrEmpty(url);
    }

    void BuildLinkedSpeech(string prefix, string url, string label, string suffix)
    {
        if (speechFlow == null)
            return;
        speechFlow.gameObject.SetActive(true);
        ClearSpeechFlow();

        float maxW = speechFlow.rect.width;
        if (maxW < 8f)
            maxW = BubbleW - BubblePadL - BubblePadR;

        var pieces = new List<SpeechPiece>();
        AddTextChunks(pieces, prefix);
        pieces.Add(new SpeechPiece { text = string.IsNullOrEmpty(label) ? url : label, url = url });
        AddTextChunks(pieces, suffix);

        Transform line = NewSpeechLine();
        float used = 0f;
        for (int i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            float w = MeasureWidth(piece.text);
            if (used > 0f && used + w > maxW)
            {
                line = NewSpeechLine();
                used = 0f;
            }

            if (!string.IsNullOrEmpty(piece.url))
                AddLinkWord(line, piece.text, piece.url);
            else
                AddPlainWord(line, piece.text);
            used += w;
        }
    }

    struct SpeechPiece
    {
        public string text;
        public string url;
    }

    static void AddTextChunks(List<SpeechPiece> pieces, string text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        foreach (Match match in Regex.Matches(text, @"\s*\S+\s*"))
        {
            if (match.Success && match.Length > 0)
                pieces.Add(new SpeechPiece { text = match.Value });
        }
    }

    Transform NewSpeechLine()
    {
        var img = UiBuilder.Panel(speechFlow, "Line", Color.clear);
        img.raycastTarget = false;
        var le = img.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 24f;
        le.preferredHeight = 24f;
        le.flexibleWidth = 1f;
        var h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleLeft;
        h.spacing = 0f;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        h.padding = new RectOffset(0, 0, 0, 0);
        return img.transform;
    }

    void AddPlainWord(Transform line, string word)
    {
        var label = UiBuilder.Label(line, "W", word, SpeechFontSize, UiBuilder.TextDark, TextAnchor.MiddleLeft, false);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        float w = Mathf.Max(1f, label.preferredWidth);
        var le = label.gameObject.AddComponent<LayoutElement>();
        le.minWidth = w;
        le.preferredWidth = w;
        le.flexibleWidth = 0f;
    }

    void AddLinkWord(Transform line, string word, string url)
    {
        var btn = UiBuilder.Button(line, "Link", Color.clear);
        var colors = btn.colors;
        colors.normalColor = Color.clear;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.2f);
        btn.colors = colors;
        var text = UiBuilder.Label(btn.transform, "T", word, SpeechFontSize, UiBuilder.LinkBlue, TextAnchor.MiddleLeft, false);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.fontStyle = FontStyle.Bold;
        float w = Mathf.Max(12f, text.preferredWidth);
        var le = btn.gameObject.AddComponent<LayoutElement>();
        le.minWidth = w;
        le.preferredWidth = w;
        le.minHeight = 24f;
        le.preferredHeight = 24f;
        le.flexibleWidth = 0f;
        Fill(text.rectTransform);

        var underline = UiBuilder.Panel(btn.transform, "Underline", UiBuilder.LinkBlue);
        underline.raycastTarget = false;
        var urt = underline.rectTransform;
        urt.anchorMin = new Vector2(0f, 0f);
        urt.anchorMax = new Vector2(1f, 0f);
        urt.pivot = new Vector2(0.5f, 0f);
        urt.sizeDelta = new Vector2(0f, 1.5f);
        urt.anchoredPosition = new Vector2(0f, 2f);

        var captured = url;
        UiBuilder.BindClick(btn, () => OnSpeechLinkClicked(captured));
    }

    float MeasureWidth(string word)
    {
        if (string.IsNullOrEmpty(word) || speech == null)
            return 8f;
        var settings = speech.GetGenerationSettings(new Vector2(1000f, 40f));
        settings.richText = false;
        settings.horizontalOverflow = HorizontalWrapMode.Overflow;
        var gen = new TextGenerator();
        return Mathf.Max(1f, gen.GetPreferredWidth(word, settings));
    }

    void OnSpeechLinkClicked(string url)
    {
        GameState.Instance.InspectClickHandled = true;
        if (string.IsNullOrWhiteSpace(url) || !waitingForLink)
            return;
        Application.OpenURL(url.Trim());
        waitingForLink = false;
        ApplyBubbleChrome();
        Advance();
    }

    void ClearSpeechFlow()
    {
        if (speechFlow == null)
            return;
        for (int i = speechFlow.childCount - 1; i >= 0; i--)
            DestroyImmediate(speechFlow.GetChild(i).gameObject);
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void Update()
    {
        AdvanceAnim();
        if (sleepAt >= 0f && Time.unscaledTime >= sleepAt)
        {
            sleepAt = -1f;

            FmodAudio.PlaySfx(FmodAudio.SfxClippetSnooze);
            PlayAnim(PrefixSleep);
        }
    }

    void RefreshTalkAnim()
    {
        if (happyAnim)
        {
            greetIntroActive = false;
            PlayAnim(PrefixHappy);
            return;
        }

        if (greetIntroActive)
            return;
        PlayAnim(CurrentExpressPrefix());
    }

    string CurrentExpressPrefix()
    {
        if (lines != null && index >= 0 && index < lines.Count)
        {
            string express = (lines[index].express ?? "").Trim();
            if (express.Length > 0)
                return express;
        }
        return PrefixSpeak;
    }

    void BeginSleepCountdown()
    {
        greetIntroActive = false;
        if (animLoopsLeft > 0)
            animLoopsLeft = -1;
        sleepAt = Time.unscaledTime + GameConfig.Instance.clippetSleepDelay;
    }

    void CancelSleepCountdown()
    {
        sleepAt = -1f;
    }

    void PlayAnim(string prefix, int loops = -1)
    {
        prefix = ResolveAnimPrefix(prefix);
        if (string.Equals(currentAnimPrefix, prefix, StringComparison.OrdinalIgnoreCase))
        {
            if (loops < 0)
                animLoopsLeft = -1;
            return;
        }

        currentAnimPrefix = prefix;
        animFrame = 0;
        animElapsed = 0f;
        animLoopsLeft = loops;
        ApplyAnimFrame();
    }

    static string ResolveAnimPrefix(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            prefix = PrefixSpeak;
        else
            prefix = prefix.Trim();
        var frames = GetAnimFrames(prefix);
        if (frames.Length == 0 && !string.Equals(prefix, PrefixSpeak, StringComparison.OrdinalIgnoreCase))
            prefix = PrefixSpeak;
        return prefix;
    }

    void AdvanceAnim()
    {
        var frames = GetAnimFrames(currentAnimPrefix);
        if (frames.Length == 0)
            return;

        float duration = GameConfig.Instance.clippetFrameDuration;
        if (duration <= 0f)
            duration = 0.3f;
        animElapsed += Time.unscaledDeltaTime;
        while (animElapsed >= duration)
        {
            animElapsed -= duration;
            int next = animFrame + 1;
            if (next >= frames.Length)
            {
                bool finishedFinite = false;
                if (animLoopsLeft > 0)
                {
                    animLoopsLeft--;
                    finishedFinite = animLoopsLeft == 0;
                }
                next = 0;
                animFrame = next;
                ApplyAnimFrame();
                if (finishedFinite)
                {
                    OnAnimLoopsFinished();
                    return;
                }
                frames = GetAnimFrames(currentAnimPrefix);
                if (frames.Length == 0)
                    return;
                continue;
            }
            animFrame = next;
            ApplyAnimFrame();
        }
    }

    void OnAnimLoopsFinished()
    {
        greetIntroActive = false;
        if (IsTalking)
            PlayAnim(happyAnim ? PrefixHappy : CurrentExpressPrefix());
        else
            BeginSleepCountdown();
    }

    void ApplyAnimFrame()
    {
        if (portrait == null)
            return;
        var frames = GetAnimFrames(currentAnimPrefix);
        if (frames.Length == 0)
            return;
        if (animFrame < 0 || animFrame >= frames.Length)
            animFrame = 0;
        portrait.sprite = frames[animFrame];
    }

    static Sprite[] GetAnimFrames(string prefix)
    {
        EnsureClipperSprites();
        if (string.IsNullOrEmpty(prefix))
            prefix = PrefixSpeak;
        if (clipperAnims.TryGetValue(prefix, out var cached))
            return cached;

        var matches = new List<Sprite>();
        if (allClipperSprites != null)
        {
            for (int i = 0; i < allClipperSprites.Length; i++)
            {
                var sprite = allClipperSprites[i];
                if (sprite != null && sprite.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    matches.Add(sprite);
            }
        }
        matches.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        var frames = matches.ToArray();
        clipperAnims[prefix] = frames;
        return frames;
    }

    static void EnsureClipperSprites()
    {
        if (allClipperSprites != null)
            return;
        allClipperSprites = Resources.LoadAll<Sprite>(AnimFolder);
        if (allClipperSprites == null)
            allClipperSprites = new Sprite[0];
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
