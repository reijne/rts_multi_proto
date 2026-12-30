using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     A spot on the map that belongs to the player or to the enemy.
///
///     The other side captures it by standing in the ring, without any
///     units of the owner in there.
/// </summary>
public class CapturePoint : MonoBehaviour
{
    [SerializeField]
    EntityActor startingOwner = EntityActor.enemy;

    [SerializeField]
    float radius = 8f;

    [SerializeField]
    float secondsToCapture = 8f;

    [Tooltip(
        "Goes back to the enemy when nobody of the player stands in the ring."
    )]
    [SerializeField]
    bool needsGuards = false;

    [SerializeField]
    float secondsWithoutGuards = 12f;

    [Header("Income while the player holds it")]
    [SerializeField]
    int goldPerPayment = 1;

    [SerializeField]
    float secondsBetweenPayments = 2f;

    [Header("Looks")]
    [Tooltip("Lies around the area, in the colour of the owner.")]
    [SerializeField]
    LineRenderer ring;

    [Tooltip("Fills up in the colour of whoever is capturing.")]
    [SerializeField]
    LineRenderer progressRing;

    [SerializeField]
    Renderer portal;

    [Tooltip("The material of the portal that gets the colour of the owner.")]
    [SerializeField]
    Material glowMaterial;

    [SerializeField]
    float glowStrength = 3f;

    [SerializeField]
    Color playerColor = new Color(0.15f, 0.5f, 1f);

    [SerializeField]
    Color enemyColor = new Color(1f, 0.1f, 0.05f);

    public event Action OnCaptured;

    public EntityActor Owner { get; private set; }

    /// <summary> The side that can capture it. </summary>
    public EntityActor Other =>
        Owner == EntityActor.player ? EntityActor.enemy : EntityActor.player;

    /// <summary> How far the other side is with capturing, from 0 to 1. </summary>
    public float Progress { get; private set; } = 0f;

    /// <summary> Both sides are in the ring, so nobody makes progress. </summary>
    public bool IsContested { get; private set; } = false;

    public bool NeedsGuards
    {
        get => needsGuards;
        set => needsGuards = value;
    }

    /// <summary> The player left it alone, so it is going back to the enemy. </summary>
    public bool IsDeserted =>
        needsGuards
        && Owner == EntityActor.player
        && !ownerInside
        && !otherInside;

    /// <summary> Where units come out of the portal. </summary>
    public Vector3 Exit => transform.position + transform.forward * 4f;

    public Color GetColor(EntityActor actor) =>
        actor == EntityActor.player ? playerColor : enemyColor;

    const int ringSegments = 64;
    const float secondsBetweenChecks = 0.2f;
    const float maximumHeightDifference = 3f;

    // How much brighter the portal gets, and how fast it burns then.
    const float surgeStrength = 4f;
    const float flickersPerSecond = 3f;

    Material glow;
    float surgeUntil = float.NegativeInfinity;
    float nextCheck;
    float nextPayment;
    bool ownerInside;
    bool otherInside;

    void Awake()
    {
        Owner = startingOwner;

        // Use our own copy, so other portals keep their colour.
        glow = new Material(glowMaterial);
        Material[] materials = portal.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
            if (materials[i] == glowMaterial)
                materials[i] = glow;
        portal.sharedMaterials = materials;

        showOwner();
        showProgress();
    }

    void Update()
    {
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + secondsBetweenChecks;
            lookWhoIsInside();
        }

        updateProgress();
        payPlayer();
        showSurge();
    }

    /// <summary> Something big comes through the portal. </summary>
    public void Surge(float seconds) => surgeUntil = Time.time + seconds;

    void showSurge()
    {
        if (surgeUntil == float.NegativeInfinity)
            return;

        bool isDone = Time.time >= surgeUntil;
        float flicker = Mathf.PingPong(Time.time * flickersPerSecond, 1f);
        float strength = isDone ? 1f : Mathf.Lerp(1f, surgeStrength, flicker);
        glow.SetColor("_Color", GetColor(Owner) * (glowStrength * strength));
        if (isDone)
            surgeUntil = float.NegativeInfinity;
    }

    void lookWhoIsInside()
    {
        ownerInside = false;
        otherInside = false;

        var inRange = GridPlane.singleton.GetEntitiesInRange(
            transform.position,
            Mathf.CeilToInt(radius)
        );

        for (int i = 0; i < inRange.Count; i++)
        {
            Entity entity = inRange[i];
            if (!entity.IsEnabled || entity.IsBuilding || !isInside(entity))
                continue;

            if (entity.entityData.Actor == Owner)
                ownerInside = true;
            else
                otherInside = true;
        }

        IsContested = ownerInside && otherInside;
    }

    bool isInside(Entity entity)
    {
        Vector3 offset = entity.transform.position - transform.position;
        if (Mathf.Abs(offset.y) > maximumHeightDifference)
            return false;

        offset.y = 0;
        return offset.magnitude <= radius;
    }

    void updateProgress()
    {
        if (IsContested || (!otherInside && !IsDeserted && Progress == 0f))
            return;

        // It falls back when the other side leaves.
        float speed =
            1f / (IsDeserted ? secondsWithoutGuards : secondsToCapture);
        float direction = otherInside || IsDeserted ? 1f : -1f;
        Progress = Mathf.Clamp01(Progress + direction * speed * Time.deltaTime);

        if (Progress >= 1f)
            capture();

        showProgress();
    }

    void capture()
    {
        Owner = Other;
        Progress = 0f;
        (ownerInside, otherInside) = (otherInside, ownerInside);
        nextPayment = Time.time + secondsBetweenPayments;

        showOwner();
        OnCaptured?.Invoke();
    }

    void payPlayer()
    {
        if (Owner != EntityActor.player || Time.time < nextPayment)
            return;

        nextPayment = Time.time + secondsBetweenPayments;
        ResourceController.singleton.AddGold(goldPerPayment);
    }

    /// <summary> Somewhere to stand inside the ring, but not in the portal itself. </summary>
    public Vector3 GetRandomSpot()
    {
        float angle = UnityEngine.Random.Range(0f, 360f);
        Vector3 spot =
            transform.position
            + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius * 0.65f;

        return NavMesh.SamplePosition(
            spot,
            out NavMeshHit walkable,
            2f,
            NavMesh.AllAreas
        )
            ? walkable.position
            : Exit;
    }

    void showOwner()
    {
        Color color = GetColor(Owner);
        glow.SetColor("_Color", color * glowStrength);
        drawCircle(ring, radius, 1f, color);
    }

    void showProgress()
    {
        // Just inside the other ring.
        drawCircle(
            progressRing,
            radius - ring.widthMultiplier,
            Progress,
            GetColor(Other)
        );
    }

    /// <summary> Draw a part of a circle on the ground, from 0 to 1. </summary>
    void drawCircle(LineRenderer line, float size, float part, Color color)
    {
        line.enabled = part > 0f;
        line.startColor = color;
        line.endColor = color;
        line.positionCount = Mathf.CeilToInt(ringSegments * part) + 1;

        for (int i = 0; i < line.positionCount; i++)
        {
            float angle =
                Mathf.Min(i / (float)ringSegments, part) * Mathf.PI * 2f;

            // The line lies flat, so its own z points at the sky.
            line.SetPosition(
                i,
                new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * size
            );
        }
    }
}
