using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
///     Puts the buttons of the buildings next to each other.
///
///     The rule: they are in the same order as the buildings in the world, from
///     left to right. The player can hold a button and drag it to another place,
///     and then that order stays, also on the other maps.
/// </summary>
public class BuildingButtons : MonoBehaviour
{
    public static BuildingButtons singleton { get; private set; }

    [Tooltip("Between two buttons.")]
    [SerializeField]
    float space = 10f;

    [Tooltip("How quickly a button glides to its new place.")]
    [SerializeField]
    float glide = 18f;

    const string savedOrder = "Buildings.Order";
    const float secondsToHold = 0.25f;
    const float sizeInHand = 1.15f;

    // A click may move a little, so that it still is a click.
    const float shortestDrag = 8f;

    // From left to right.
    List<BuildingButton> buttons;
    bool isSorted = false;

    // The button under the mouse, while the left mouse button is down.
    BuildingButton held;
    PointerEventData mouse;
    float heldSince;
    bool isMoved;

    bool isInHand =>
        held != null && Time.unscaledTime - heldSince > secondsToHold;

    void Awake()
    {
        singleton = this;
        buttons = GetComponentsInChildren<BuildingButton>(true).ToList();
    }

    /// <summary> Which place a type of building has, counted from the left. </summary>
    public int GetPlace(EntityData type) =>
        buttons.FindIndex(button => button.Type == type);

    /// <summary> The mouse goes down on a button. </summary>
    public void Hold(BuildingButton button, PointerEventData mouse)
    {
        held = button;
        this.mouse = mouse;
        heldSince = Time.unscaledTime;
        isMoved = false;
    }

    public void LetGo()
    {
        if (isMoved)
            save();
        held = null;
    }

    // After the buttons found their buildings.
    void LateUpdate()
    {
        bool isFirstTime = !isSorted;
        if (isFirstTime)
            sort();

        if (PauseMenu.IsOpen)
            LetGo();
        if (isInHand)
            drag();

        float part = isFirstTime
            ? 1f
            : 1f - Mathf.Exp(-glide * Time.unscaledDeltaTime);
        for (int i = 0; i < buttons.Count; i++)
        {
            var button = (RectTransform)buttons[i].transform;
            bool isThisInHand = isInHand && buttons[i] == held;

            Vector3 size = Vector3.one * (isThisInHand ? sizeInHand : 1f);
            button.localScale = Vector3.Lerp(button.localScale, size, part);

            Vector2 spot = button.anchoredPosition;
            spot.x = isThisInHand
                ? getCursor()
                : Mathf.Lerp(spot.x, getSpot(i), part);
            button.anchoredPosition = spot;
        }
    }

    void sort()
    {
        isSorted = true;

        // Buttons that are not in the saved order keep the order of the world.
        string[] saved = PlayerPrefs.GetString(savedOrder).Split(',');
        buttons = getWorldOrder()
            .OrderBy(button =>
            {
                int place = Array.IndexOf(saved, button.Type.name);
                return place < 0 ? saved.Length : place;
            })
            .ToList();
    }

    /// <summary> From left to right, and the ones without a building last. </summary>
    IEnumerable<BuildingButton> getWorldOrder() =>
        buttons.OrderBy(
            button =>
                button.Buildings.Count == 0
                    ? float.PositiveInfinity
                    : button.Buildings.Average(
                        building => building.transform.position.x
                    )
        );

    void drag()
    {
        isMoved |=
            Mathf.Abs(mouse.position.x - mouse.pressPosition.x) > shortestDrag;
        if (!isMoved)
            return;

        // Letting go is not a click on the button.
        mouse.eligibleForClick = false;
        Tooltip.singleton.Hide(held);
        held.transform.SetAsLastSibling();

        int place = Mathf.RoundToInt((getCursor() - getSpot(0)) / step);
        buttons.Remove(held);
        buttons.Insert(place, held);
    }

    void save()
    {
        // The order of the world does not have to be remembered, so then the
        // buttons follow the buildings again.
        if (buttons.SequenceEqual(getWorldOrder()))
            PlayerPrefs.DeleteKey(savedOrder);
        else
            PlayerPrefs.SetString(
                savedOrder,
                string.Join(",", buttons.Select(button => button.Type.name))
            );

        // A browser does not tell when the player closes the page.
        PlayerPrefs.Save();
    }

    float width => ((RectTransform)buttons[0].transform).rect.width;
    float step => width + space;

    /// <summary> The middle of a place, counted from the left. </summary>
    float getSpot(int place) => width / 2f + place * step;

    /// <summary> Where the cursor is, but never further than the last place. </summary>
    float getCursor()
    {
        var area = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area,
            mouse.position,
            null,
            out Vector2 cursor
        );
        return Mathf.Clamp(
            cursor.x - area.rect.xMin,
            getSpot(0),
            getSpot(buttons.Count - 1)
        );
    }
}
