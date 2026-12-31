using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
///     Teaches how to play on a map of its own, one thing at a time. The next
///     hint comes when the player has done what the last one asked.
/// </summary>
public class Practice : MonoBehaviour
{
    class Step
    {
        public string text;
        public Func<Vector3?> where = () => null;
        public Action begin = () => { };
        public Func<bool> isDone;
    }

    [Header("On the map")]
    [SerializeField]
    Entity barracks;

    [Tooltip("Hidden until the men have to go there.")]
    [SerializeField]
    Transform flag;

    [SerializeField]
    float flagRadius = 8f;

    [Tooltip("The first enemy, who appears when the men are at the flag.")]
    [SerializeField]
    Entity gruntPrefab;

    [SerializeField]
    Transform gruntSpot;

    [SerializeField]
    Entity enemyBuilding;

    [Header("On the screen")]
    [SerializeField]
    CanvasGroup scroll;

    [SerializeField]
    TextMeshProUGUI text;

    [SerializeField]
    TextMeshProUGUI number;

    [Tooltip("Takes the place of the number when the player has done it.")]
    [SerializeField]
    GameObject done;

    [SerializeField]
    Pointer pointer;

    const float delay = 2f;
    const float secondsToFade = 0.3f;

    // Time to see what is asked, and then to see that it worked.
    const float leastSeconds = 1.5f;
    const float secondsToEnjoy = 1.6f;

    const float flagHeight = 5.2f;
    const float metersToLookAround = 12f;
    const int menToSelect = 3;
    const int menToTrain = 2;

    /// <summary> How many hints the player has followed. </summary>
    public int StepsDone { get; private set; } = 0;

    public int Total => steps.Length;

    Step[] steps;
    Step current => StepsDone < Total ? steps[StepsDone] : null;

    float beganAt = float.PositiveInfinity;
    float doneAt = float.PositiveInfinity;

    float looked;
    Vector3 lastFocus;
    int menAtStart;
    Entity grunt;

    void Start()
    {
        steps = new[]
        {
            new Step
            {
                text =
                    "Have a look around. Use the arrow keys, or push the mouse against the edge of the screen. The wheel zooms in and out.",
                begin = () => lastFocus = CameraController.singleton.Focus,
                isDone = hasLookedAround,
            },
            new Step
            {
                text =
                    "These are your men. Hold the left mouse button, and drag a box around them.",
                where = getSpotAboveMen,
                isDone = () => countMen(man => man.IsSelected) >= menNeeded,
            },
            new Step
            {
                text =
                    "Now right-click on the ground next to the flag, to send them there.",
                begin = () => flag.gameObject.SetActive(true),
                where = () => flag.position + Vector3.up * flagHeight,
                isDone = () => countMen(isAtFlag) >= menNeeded,
            },
            new Step
            {
                text =
                    "A grunt! Right-click on him to attack. Every enemy that you defeat earns gold.",
                begin = sendGrunt,
                where = () => isAlive(grunt) ? getTop(grunt) : null,
                isDone = () => !isAlive(grunt),
            },
            new Step
            {
                text =
                    "Time for a bigger army. Press H to go back to your barracks, or click on it.",
                begin = () => flag.gameObject.SetActive(false),
                where = () => getTop(barracks),
                isDone = () => barracks.IsSelected,
            },
            new Step
            {
                text =
                    "Click on the footman at the bottom of the screen, to train two more. That costs gold.",
                begin = () => menAtStart = countMen(man => true),
                where = () => barracks.IsSelected ? null : getTop(barracks),
                isDone = () => countMen(man => true) >= menAtStart + menToTrain,
            },
            new Step
            {
                text =
                    "Well done! Select all your men, and raid the house at the end of the road. Destroy it to win.",
                where = () =>
                    isAlive(enemyBuilding) ? getTop(enemyBuilding) : null,
                isDone = () => false,
            },
        };

        scroll.alpha = 0f;
        flag.gameObject.SetActive(false);
        Invoke(nameof(begin), delay);
    }

    void begin()
    {
        beganAt = Time.time;
        doneAt = float.PositiveInfinity;
        current.begin();

        text.text = current.text;
        number.text = $"{StepsDone + 1} of {Total}";
        number.gameObject.SetActive(true);
        done.SetActive(false);
    }

    void Update()
    {
        bool isOver = Match.singleton.IsOver;
        bool isWaiting = Time.time < doneAt;
        scroll.alpha = Mathf.MoveTowards(
            scroll.alpha,
            !isOver && Time.time >= beganAt ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );
        pointer.Target =
            !isOver && isWaiting && Time.time >= beganAt
                ? current.where()
                : null;

        if (isOver || current == null || Time.time < beganAt)
            return;

        if (!isWaiting)
        {
            if (Time.time >= doneAt + secondsToEnjoy)
            {
                StepsDone++;
                begin();
            }
        }
        // Ask first, because some of them count.
        else if (current.isDone() && Time.time >= beganAt + leastSeconds)
        {
            doneAt = Time.time;
            number.gameObject.SetActive(false);
            done.SetActive(true);
            SoundPlayer.Play(Sound.Gold);
        }
    }

    bool hasLookedAround()
    {
        Vector3 focus = CameraController.singleton.Focus;
        looked += Vector3.Distance(focus, lastFocus);
        lastFocus = focus;
        return looked >= metersToLookAround;
    }

    void sendGrunt()
    {
        grunt = Instantiate(
            gruntPrefab,
            gruntSpot.position,
            gruntSpot.rotation
        );
        grunt.moving.Execute(Order.AttackMove(flag.position));
    }

    static Vector3 getTop(Entity entity) =>
        entity.transform.position + Vector3.up * entity.height;

    static bool isAlive(Entity entity) => entity && entity.IsEnabled;

    static IReadOnlyList<Entity> ours => EntityController.singleton.entities;

    static int countMen(Predicate<Entity> which)
    {
        int count = 0;
        foreach (Entity entity in ours)
            if (!entity.IsBuilding && which(entity))
                count++;

        return count;
    }

    // Somebody can lose a few men before the hint is done.
    static int menNeeded => Mathf.Min(menToSelect, countMen(man => true));

    bool isAtFlag(Entity man) =>
        Vector3.Distance(man.transform.position, flag.position) < flagRadius;

    static Vector3? getSpotAboveMen()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (Entity entity in ours)
            if (!entity.IsBuilding)
            {
                sum += getTop(entity);
                count++;
            }

        return count == 0 ? null : sum / count;
    }
}
