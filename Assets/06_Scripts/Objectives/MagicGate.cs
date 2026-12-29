using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     A wall of magic that nobody can pass. It disappears for good when all of
///     its portals belong to the player at the same time.
/// </summary>
public class MagicGate : MonoBehaviour
{
    [Serializable]
    class Seal
    {
        public CapturePoint portal;

        [Tooltip("Shows at the gate who holds the portal.")]
        public Renderer light;
    }

    [SerializeField]
    Seal[] seals = { };

    [SerializeField]
    NavMeshObstacle obstacle;

    [SerializeField]
    Renderer wall;

    [SerializeField]
    float secondsToDisappear = 2.5f;

    const float lightStrength = 3f;

    static readonly int colorProperty = Shader.PropertyToID("_BaseColor");
    static readonly Color good = new Color(0.55f, 0.85f, 1f);

    public event Action OnOpened;

    public bool IsOpen { get; private set; } = false;

    /// <summary> How many portals the player has to hold. </summary>
    public int Total => seals.Length;

    /// <summary> How many of them the player holds now. </summary>
    public int Held =>
        Array
            .FindAll(seals, seal => seal.portal.Owner == EntityActor.player)
            .Length;

    Material wallMaterial;
    Color wallColor;
    float openedAt;

    void Start()
    {
        wallMaterial = wall.material;
        wallColor = wallMaterial.GetColor(colorProperty);

        foreach (Seal seal in seals)
        {
            seal.portal.OnCaptured += () => onCaptured(seal);
            showLight(seal);
        }
    }

    void onCaptured(Seal seal)
    {
        showLight(seal);
        if (IsOpen)
            return;

        if (Held == Total)
            open();
        else if (seal.portal.Owner == EntityActor.player)
            Announcement.Show(
                $"Portal {Held} of {Total}! Leave some units to hold it.",
                good
            );
        else
            Announcement.Show(
                "Portal lost! Somebody has to stay there.",
                seal.portal.GetColor(EntityActor.enemy)
            );
    }

    void open()
    {
        IsOpen = true;
        openedAt = Time.time;
        obstacle.enabled = false;

        // The magic is broken, so they do not have to be guarded anymore.
        foreach (Seal seal in seals)
            seal.portal.NeedsGuards = false;

        Announcement.Show("The gate is open! Attack!", good);
        OnOpened?.Invoke();
    }

    void showLight(Seal seal) =>
        seal.light.material.SetColor(
            colorProperty,
            seal.portal.GetColor(seal.portal.Owner) * lightStrength
        );

    void Update()
    {
        if (!IsOpen || !wall.enabled)
            return;

        float left = 1f - (Time.time - openedAt) / secondsToDisappear;
        wall.enabled = left > 0f;

        Color color = wallColor;
        color.a *= Mathf.Clamp01(left);
        wallMaterial.SetColor(colorProperty, color);
    }

    /// <summary>
    ///     Where the enemy comes out while the gate is shut.
    /// </summary>
    /// <returns> Nothing when none of the portals is theirs. </returns>
    public CapturePoint GetRandomPortal(EntityActor owner)
    {
        Seal[] theirs = Array.FindAll(
            seals,
            seal => seal.portal.Owner == owner
        );
        return theirs.Length == 0
            ? null
            : theirs[UnityEngine.Random.Range(0, theirs.Length)].portal;
    }
}
