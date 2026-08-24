using UnityEngine;
using UnityEngine.UI;

public class ClippetView : MonoBehaviour
{
    public static ClippetView Create(Transform parent)
    {
        var root = UiBuilder.Panel(parent, "Clippet", Color.clear);
        root.raycastTarget = false;
        var view = root.gameObject.AddComponent<ClippetView>();
        var rt = root.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(180f, 90f);
        rt.anchoredPosition = new Vector2(24f, 24f);

        var body = UiBuilder.Panel(root.transform, "Body", new Color(0.95f, 0.95f, 0.9f));
        body.raycastTarget = false;
        var bodyRt = body.rectTransform;
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = Vector2.zero;
        bodyRt.offsetMax = Vector2.zero;

        var clip = UiBuilder.Panel(root.transform, "Clip", new Color(0.55f, 0.55f, 0.58f));
        clip.raycastTarget = false;
        var clipRt = clip.rectTransform;
        clipRt.anchorMin = new Vector2(0f, 0.5f);
        clipRt.anchorMax = new Vector2(0f, 0.5f);
        clipRt.pivot = new Vector2(0.5f, 0.5f);
        clipRt.sizeDelta = new Vector2(14f, 36f);
        clipRt.anchoredPosition = new Vector2(8f, 8f);

        var label = UiBuilder.Label(root.transform, "Speech", "Your computer looks fine.\nMaybe check Gmail.", 12, UiBuilder.TextDark, TextAnchor.UpperLeft, true);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(20f, 8f);
        lrt.offsetMax = new Vector2(-8f, -8f);
        return view;
    }
}
