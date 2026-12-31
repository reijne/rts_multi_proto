using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     Walls of magic that nobody can pass. They disappear for good when all of
///     their portals belong to the player at the same time.
/// </summary>
public class MagicGate : MonoBehaviour
{
    [Serializable]
    class Seal
    {
        public CapturePoint portal;

        [Tooltip("Show at the gates who holds the portal.")]
        public GateCrystal[] crystals;
    }

    [SerializeField]
    Seal[] seals = { };

    [SerializeField]
    NavMeshObstacle[] obstacles = { };

    [SerializeField]
    Renderer[] walls = { };

    [SerializeField]
    float secondsToDisappear = 2.5f;

    static readonly int colorProperty = Shader.PropertyToID("_BaseColor");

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

    // When the last colour has reached the gates.
    float fadesAt;

    void Start()
    {
        // They all fade together.
        wallMaterial = new Material(walls[0].sharedMaterial);
        wallColor = wallMaterial.GetColor(colorProperty);
        foreach (Renderer wall in walls)
            wall.sharedMaterial = wallMaterial;

        foreach (Seal seal in seals)
        {
            seal.portal.OnCaptured += () => onCaptured(seal);
            foreach (GateCrystal crystal in seal.crystals)
                crystal.Show(seal.portal.GetColor(seal.portal.Owner));
        }
    }

    void onCaptured(Seal seal)
    {
        foreach (GateCrystal crystal in seal.crystals)
            crystal.Change(seal.portal.GetColor(seal.portal.Owner));

        if (IsOpen)
            return;

        if (Held == Total)
            open(seal);
        else if (seal.portal.Owner == EntityActor.player)
            Announcement.Show(
                $"Portal {Held} of {Total}! Leave some units to hold it.",
                News.Good
            );
        else
            Announcement.Show(
                "Portal lost! Somebody has to stay there.",
                News.Bad
            );
    }

    void open(Seal lastSeal)
    {
        IsOpen = true;
        fadesAt = Time.time + lastSeal.crystals.Max(c => c.SecondsAway);

        // The magic is broken, so they do not have to be guarded anymore.
        foreach (Seal seal in seals)
            seal.portal.NeedsGuards = false;

        OnOpened?.Invoke();
    }

    void Update()
    {
        if (!IsOpen || Time.time < fadesAt || !walls[0].enabled)
            return;

        float left = Mathf.Clamp01(
            1f - (Time.time - fadesAt) / secondsToDisappear
        );
        foreach (NavMeshObstacle obstacle in obstacles)
            obstacle.enabled = false;
        foreach (Renderer wall in walls)
            wall.enabled = left > 0f;
        foreach (Seal seal in seals)
            foreach (GateCrystal crystal in seal.crystals)
                crystal.FadeLine(left);

        Color color = wallColor;
        color.a *= left;
        wallMaterial.SetColor(colorProperty, color);
    }
}
