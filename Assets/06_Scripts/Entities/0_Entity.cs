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
    ///     Get this entities renderer bounds in screen space.
    ///
    ///     So get the rectangle on the screen that surrounds this entity.
    ///     Essentially drawing a little rectangle around the entity entirely.
    /// </summary>
    public Rect GetScreenBoundsRect()
    {
        Bounds bounds = collider.bounds;

        // Convert the 8 corners of the bounding box to screen space
        Vector3[] corners = new Vector3[8];
        Vector3 entMin = bounds.min;
        Vector3 entMax = bounds.max;

        corners[0] = Camera.main.WorldToScreenPoint(
            new Vector3(entMin.x, entMin.y, entMin.z)
        );
        corners[1] = Camera.main.WorldToScreenPoint(
            new Vector3(entMax.x, entMin.y, entMin.z)
        );
        corners[2] = Camera.main.WorldToScreenPoint(
            new Vector3(entMin.x, entMax.y, entMin.z)
        );
        corners[3] = Camera.main.WorldToScreenPoint(
            new Vector3(entMin.x, entMin.y, entMax.z)
        );
        corners[4] = Camera.main.WorldToScreenPoint(
            new Vector3(entMax.x, entMax.y, entMin.z)
        );
        corners[5] = Camera.main.WorldToScreenPoint(
            new Vector3(entMin.x, entMax.y, entMax.z)
        );
        corners[6] = Camera.main.WorldToScreenPoint(
            new Vector3(entMax.x, entMin.y, entMax.z)
        );
        corners[7] = Camera.main.WorldToScreenPoint(
            new Vector3(entMax.x, entMax.y, entMax.z)
        );

        // Find the screen-space bounding box of those points
        float minX = corners[0].x;
        float maxX = corners[0].x;
        float minY = corners[0].y;
        float maxY = corners[0].y;

        for (int cornerIdx = 0; cornerIdx < 8; cornerIdx++)
        {
            Vector3 corner = corners[cornerIdx];
            if (corner.z < 0)
                continue; // Behind the camera
            minX = Mathf.Min(minX, corner.x);
            maxX = Mathf.Max(maxX, corner.x);
            minY = Mathf.Min(minY, corner.y);
            maxY = Mathf.Max(maxY, corner.y);
        }
        return new Rect(minX, Screen.height - maxY, maxX - minX, maxY - minY);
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
