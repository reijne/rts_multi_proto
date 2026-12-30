using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum News
{
    Good,
    Bad,
}

/// <summary>
///     Big news on a banner that rolls open, for a few seconds.
/// </summary>
public class Announcement : MonoBehaviour
{
    [Serializable]
    class Look
    {
        public Sprite cloth;
        public Sprite rod;
    }

    static Announcement singleton;

    [SerializeField]
    CanvasGroup group;

    [Tooltip("Gets wider until the whole message is there.")]
    [SerializeField]
    RectTransform banner;

    [SerializeField]
    TextMeshProUGUI text;

    [SerializeField]
    Image cloth;

    [SerializeField]
    Image[] rods;

    [SerializeField]
    Look good;

    [SerializeField]
    Look bad;

    [SerializeField]
    float secondsToShow = 4f;

    const float secondsToRoll = 0.45f;
    const float secondsToAppear = 0.1f;

    // The room around the message, and how wide it can get.
    static readonly Vector2 room = new Vector2(110f, 26f);
    const float widest = 1300f;

    float shownAt = float.NegativeInfinity;
    Vector2 size;

    void Awake()
    {
        singleton = this;
        group.alpha = 0f;
    }

    public static void Show(string message, News news)
    {
        if (singleton != null)
            singleton.show(
                message,
                news == News.Good ? singleton.good : singleton.bad
            );
    }

    void show(string message, Look look)
    {
        cloth.sprite = look.cloth;
        foreach (Image rod in rods)
            rod.sprite = look.rod;

        text.text = message;
        Vector2 needed = text.GetPreferredValues(message, widest, 0f);
        text.rectTransform.sizeDelta = needed;
        size = needed + room;
        shownAt = Time.time;
    }

    /// <summary> Something more important is on the screen now. </summary>
    public static void Hide()
    {
        if (singleton != null)
            singleton.shownAt = float.NegativeInfinity;
    }

    void Update()
    {
        float passed = Time.time - shownAt;
        float left = secondsToShow - passed;

        float open = Mathf.Clamp01(Mathf.Min(passed, left) / secondsToRoll);
        banner.sizeDelta = new Vector2(
            Mathf.SmoothStep(0f, size.x, open),
            size.y
        );
        group.alpha = Mathf.Clamp01(Mathf.Min(passed, left) / secondsToAppear);
    }
}
