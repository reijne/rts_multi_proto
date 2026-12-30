using System;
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
        public Renderer[] lights;
    }

    [SerializeField]
    Seal[] seals = { };

    [SerializeField]
    NavMeshObstacle[] obstacles = { };

    [SerializeField]
    Renderer[] walls = { };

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
        // They all fade together.
        wallMaterial = new Material(walls[0].sharedMaterial);
        wallColor = wallMaterial.GetColor(colorProperty);
        foreach (Renderer wall in walls)
            wall.sharedMaterial = wallMaterial;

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
        foreach (NavMeshObstacle obstacle in obstacles)
            obstacle.enabled = false;

        // The magic is broken, so they do not have to be guarded anymore.
        foreach (Seal seal in seals)
            seal.portal.NeedsGuards = false;

        OnOpened?.Invoke();
    }

    void showLight(Seal seal)
    {
        Color color = seal.portal.GetColor(seal.portal.Owner);
        foreach (Renderer light in seal.lights)
            light.material.SetColor(colorProperty, color * lightStrength);
    }

    void Update()
    {
        if (!IsOpen || !walls[0].enabled)
            return;

        float left = 1f - (Time.time - openedAt) / secondsToDisappear;
        foreach (Renderer wall in walls)
            wall.enabled = left > 0f;

        Color color = wallColor;
        color.a *= Mathf.Clamp01(left);
        wallMaterial.SetColor(colorProperty, color);
    }
}
