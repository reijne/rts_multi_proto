using System;
using System.Collections.Generic;
using UnityEngine;

public class Entity : MonoBehaviour
{
    public EntityData entityData;

    // Optional attributes
    public Animator animator { get; private set; }
    public Health health { get; private set; }
    public Moving moving { get; private set; }
    public Fighting fighting { get; private set; }
    public Spawning spawning { get; private set; }

    /// <summary> Everybody who fights this entity now. </summary>
    public readonly List<Fighting> attackers = new List<Fighting>();

    // Selection
    public event Action OnSelected;
    public event Action OnDeselected;
    private bool isSelected = false;
    public bool IsSelected => isSelected;
    public new BoxCollider collider { get; private set; }
    public float size { get; private set; }
    public float height { get; private set; }
    public float halfSize { get; private set; }

    // Used to determine whether this entity can still perform actions.
    private bool isEnabled = true;

    public bool IsEnabled
    {
        get => isEnabled;
        set
        {
            if (isEnabled && !value) // only fire when going from true → false
            {
                onDisable?.Invoke();
                Deselect();
            }
            isEnabled = value;
        }
    }
    public event Action onDisable;

    /// <summary> How fast it walks and attacks, 1 is normal. </summary>
    public float SpeedFactor { get; set; } = 1f;

    Renderer[] renderers;
    bool isHidden = false;

    /// <summary> Whether the fog of war covers this entity. </summary>
    public bool IsHidden
    {
        get => isHidden;
        set
        {
            if (isHidden == value)
                return;

            isHidden = value;
            renderers ??= GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
                renderer.forceRenderingOff = value;
        }
    }

    void Awake()
    {
        collider = GetComponent<BoxCollider>();
        size = Mathf.Max(
            collider.size.x * transform.localScale.x,
            collider.size.z * transform.localScale.z
        );

        halfSize = size / 2f;
        height = collider.size.y * transform.localScale.y;
        Debug.Log($"Entity height: {height}");

        animator = GetComponent<Animator>();

        // Warning: Does *not* need to exist for an Entity.
        health = GetComponent<Health>();
        // Warning: Does *not* need to exist for an Entity.
        moving = GetComponent<Moving>();
        // Warning: Does *not* need to exist for an Entity.
        fighting = GetComponent<Fighting>();
        spawning = GetComponent<Spawning>();
    }

    void Start()
    {
        if (entityData.Actor == EntityActor.player)
        {
            EntityController.singleton.Add(this);
        }
        else if (entityData.Actor == EntityActor.enemy)
        {
            EnemyController.singleton.Add(this);
        }

        // Units add themselves to the grid when they move, buildings never do.
        if (IsBuilding)
        {
            Vector3Int cell = GridPlane.singleton.Grid.WorldToCell(
                transform.position
            );
            GridPlane.singleton.Spawn(cell, this);
            onDisable += () => GridPlane.singleton.Remove(cell, this);
        }
        else if (SilhouetteDisplay.singleton != null)
        {
            SilhouetteDisplay.singleton.Add(this);
            onDisable += () => SilhouetteDisplay.singleton.Remove(this);
        }
    }

    public bool IsBuilding => moving == null;

    /// <summary>
    ///     The point of this entity that others walk to and measure distance from.
    ///
    ///     For a building that is the nearest wall, since its center is out of reach.
    /// </summary>
    public Vector3 GetNearestPoint(Vector3 from) =>
        IsBuilding ? collider.ClosestPoint(from) : transform.position;

    /// <summary>
    ///     How far another entity is, from us to its edge.
    ///
    ///     Most units are about as big, only the really big ones start closer.
    /// </summary>
    public float GetDistanceTo(Entity other)
    {
        float distance = Vector3.Distance(
            transform.position,
            other.GetNearestPoint(transform.position)
        );

        return other.IsBuilding
            ? distance
            : distance - Mathf.Max(0f, other.halfSize - normalHalfSize);
    }

    const float normalHalfSize = 0.75f;

    /// <summary>
    ///     The rectangle on the screen that surrounds this entity, counted from
    ///     the top left of the screen.
    /// </summary>
    /// <returns> Whether any of it is in front of the camera. </returns>
    public bool TryGetScreenRect(out Rect rect) =>
        TryGetScreenRect(collider.bounds, out rect);

    /// <summary> Where something is on the screen, counted from the top. </summary>
    public static bool TryGetScreenRect(Bounds bounds, out Rect rect)
    {
        Camera camera = Camera.main;
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;

        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 onScreen = camera.WorldToScreenPoint(
                new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z
                )
            );

            // Behind the camera everything is mirrored, so a building there
            // would seem to be somewhere on the screen.
            if (onScreen.z <= 0f)
                continue;

            min = Vector2.Min(min, onScreen);
            max = Vector2.Max(max, onScreen);
        }

        bool isInFront = min.x <= max.x;
        rect = isInFront
            ? Rect.MinMaxRect(
                min.x,
                Screen.height - max.y,
                max.x,
                Screen.height - min.y
            )
            : default;
        return isInFront;
    }

    public void Select()
    {
        isSelected = true;
        OnSelected?.Invoke();
    }

    public void Deselect()
    {
        isSelected = false;
        OnDeselected?.Invoke();
    }

    /// <summary> Can other target this, used to determine fighting target. </summary>
    public bool isDifferentTeam(Entity other)
    {
        if (!IsEnabled)
            return false;

        return entityData.Actor != other.entityData.Actor;
    }
}
