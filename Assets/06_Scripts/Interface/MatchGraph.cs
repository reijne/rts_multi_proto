using System;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
///     Shows how something changed during a match. Pointing at it tells the
///     numbers of that moment.
/// </summary>
public class MatchGraph : MonoBehaviour
{
    [SerializeField]
    InkLines lines;

    [Tooltip("What this is about, or the numbers under the cursor.")]
    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI highest;

    [SerializeField]
    TextMeshProUGUI duration;

    [Tooltip("At the end of every line, in the same order.")]
    [SerializeField]
    TextMeshProUGUI[] names = { };

    [SerializeField]
    Color[] colors = { };

    [Tooltip("Stands at the moment under the cursor.")]
    [SerializeField]
    RectTransform marker;

    // Two names under each other need this much space.
    const float nameHeight = 30f;

    float[] seconds = { };
    int[][] values = { };
    string normalTitle;

    void Awake() => normalTitle = title.text;

    /// <param name="values"> For every line, one number for every moment. </param>
    public void Show(float[] seconds, params int[][] values)
    {
        this.seconds = seconds;
        this.values = values;
        marker.gameObject.SetActive(false);

        int top = roundUp(values.Max(line => line.Max()));
        highest.text = top.ToString();
        duration.text = FormatTime(seconds[^1]);

        InkLines.Line[] drawn = values
            .Select(
                (line, i) =>
                    new InkLines.Line(
                        line.Select(
                                (value, moment) =>
                                    new Vector2(
                                        getPart(moment),
                                        (float)value / top
                                    )
                            )
                            .ToArray(),
                        colors[i]
                    )
            )
            .ToArray();
        lines.Draw(drawn);
        placeNames(drawn);
    }

    public static string FormatTime(float seconds) =>
        TimeSpan.FromSeconds(seconds).ToString(@"m\:ss");

    float getPart(int moment) =>
        Mathf.InverseLerp(seconds[0], seconds[^1], seconds[moment]);

    /// <summary> The next number that is easy to read: 10, 20, 50, 100... </summary>
    static int roundUp(int value)
    {
        for (int step = 10; ; step *= 10)
            foreach (int part in new[] { step, step * 2, step * 5 })
                if (value <= part)
                    return part;
    }

    /// <summary> Next to where the lines end, but never on top of each other. </summary>
    void placeNames(InkLines.Line[] drawn)
    {
        float lowest = float.NegativeInfinity;
        foreach (
            int i in Enumerable
                .Range(0, drawn.Length)
                .OrderBy(i => drawn[i].Points[^1].y)
        )
        {
            Vector2 end = lines.GetPosition(drawn[i].Points[^1]);
            end.y = Mathf.Max(end.y, lowest + nameHeight);
            lowest = end.y;
            names[i].rectTransform.anchoredPosition = end;
        }
    }

    void Update()
    {
        bool isPointedAt = tryGetPart(out float part);
        marker.gameObject.SetActive(isPointedAt);
        if (!isPointedAt)
        {
            title.text = normalTitle;
            return;
        }

        int moment = getMoment(part);
        marker.anchoredPosition = lines.GetPosition(
            new Vector2(getPart(moment), 0f)
        );
        title.text =
            FormatTime(seconds[moment])
            + ":  "
            + string.Join(
                ", ",
                values.Select((line, i) => $"{names[i].text} {line[moment]}")
            );
    }

    /// <summary> How far the cursor is, from 0 on the left to 1. </summary>
    bool tryGetPart(out float part)
    {
        Rect area = lines.rectTransform.rect;
        bool isInside =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                lines.rectTransform,
                Input.mousePosition,
                null,
                out Vector2 cursor
            ) && area.Contains(cursor);

        part = Mathf.InverseLerp(area.xMin, area.xMax, cursor.x);
        return isInside && seconds.Length > 0;
    }

    /// <summary> The closest moment that we know the numbers of. </summary>
    int getMoment(float part)
    {
        int closest = 0;
        for (int i = 1; i < seconds.Length; i++)
            if (
                Mathf.Abs(getPart(i) - part)
                < Mathf.Abs(getPart(closest) - part)
            )
                closest = i;
        return closest;
    }
}
