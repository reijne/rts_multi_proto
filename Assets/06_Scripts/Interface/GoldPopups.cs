using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
///     Shows how much gold you got, floating up from the enemy that had it.
/// </summary>
public class GoldPopups : MonoBehaviour
{
    class Popup
    {
        public RectTransform body;
        public CanvasGroup group;
        public TextMeshProUGUI text;

        public Vector3 spot;
        public float side;
        public float shownAt;
    }

    static GoldPopups singleton;

    [Tooltip("The example for all others, hidden.")]
    [SerializeField]
    CanvasGroup template;

    [SerializeField]
    float secondsToShow = 1.4f;

    [Tooltip("How far they float up, on the screen.")]
    [SerializeField]
    float distance = 80f;

    // Next to each other when many enemies fall at the same time.
    const float sideways = 26f;

    readonly List<Popup> popups = new List<Popup>();

    void Awake()
    {
        singleton = this;
        template.gameObject.SetActive(false);
    }

    /// <param name="spot"> Where it comes from in the world. </param>
    public static void Show(int amount, Vector3 spot)
    {
        if (singleton != null && amount > 0 && FogOfWar.IsVisible(spot))
            singleton.show(amount, spot);
    }

    void show(int amount, Vector3 spot)
    {
        Popup popup = popups.Find(popup => !popup.group.gameObject.activeSelf);
        if (popup == null)
        {
            CanvasGroup copy = Instantiate(template, transform);
            popup = new Popup
            {
                group = copy,
                body = (RectTransform)copy.transform,
                text = copy.GetComponentInChildren<TextMeshProUGUI>(true),
            };
            popups.Add(popup);
        }

        popup.text.text = $"+{amount}";
        popup.spot = spot;
        popup.side = Random.Range(-sideways, sideways);
        popup.shownAt = Time.time;
        popup.group.gameObject.SetActive(true);
        place(popup);
    }

    // After the camera moved.
    void LateUpdate()
    {
        foreach (Popup popup in popups)
            if (popup.group.gameObject.activeSelf)
                place(popup);
    }

    void place(Popup popup)
    {
        float passed = (Time.time - popup.shownAt) / secondsToShow;
        Vector3 inView = Camera.main.WorldToViewportPoint(popup.spot);
        if (passed >= 1f || inView.z < 0f)
        {
            popup.group.gameObject.SetActive(false);
            return;
        }

        // Quick at first, and slower at the end.
        float up = 1f - (1f - passed) * (1f - passed);
        popup.body.anchorMin = popup.body.anchorMax = inView;
        popup.body.anchoredPosition = new Vector2(popup.side, up * distance);
        popup.group.alpha = Mathf.Clamp01((1f - passed) * 2.5f);
    }
}
