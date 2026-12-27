using UnityEngine;
using UnityEngine.UI;

internal sealed class InteractionPrompt
{
    Canvas canvas;

    public void Show(string action)
    {
        if (!canvas)
        {
            canvas = new GameObject("Interaction prompt", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var label = new GameObject("Action", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rect = label.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 70);
            rect.sizeDelta = new Vector2(360, 42);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 23;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = "[ SPACE ]   " + action;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .9f);
            shadow.effectDistance = new Vector2(1, -2);
        }
        canvas.enabled = true;
    }

    public void Hide()
    {
        if (canvas) canvas.enabled = false;
    }

    public void Clear()
    {
        if (canvas) Object.Destroy(canvas.gameObject);
        canvas = null;
    }
}
