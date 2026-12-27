using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Moving : MonoBehaviour
{
    public MovingData movingData;
    public Entity entity { get; private set; }

    NavMeshAgent navMeshAgent;

    GameObject moveIndicator;
    MovingTarget? movingTarget;

    // The spot we were sent to. After a fight on the way we continue to it.
    Vector3? destination;

    // Where to go after that.
    readonly List<Vector3> route = new List<Vector3>();

    // We left our route to follow an enemy.
    bool isOffRoute = false;

    // Close enough to a spot halfway the route to go to the next one.
    const float closeToRoute = 1.5f;
    const float closeToDestination = 0.2f;

    Vector3Int gridPosition;

    public bool IsChasing => movingTarget.HasValue;

    public bool IsWalking =>
        entity.IsEnabled
        && (navMeshAgent.pathPending || navMeshAgent.velocity.magnitude > 0.5f);

    public Vector3? Destination => destination;

    /// <summary> Where this unit goes after its destination. </summary>
    public IReadOnlyList<Vector3> Route => route;

    void Awake()
    {
        entity = GetComponent<Entity>();
        // entity.OnSelected += () => showMoveTargetActive(true);
        // entity.OnDeselected += () => showMoveTargetActive(false);
        entity.onDisable += OnDisabled;

        navMeshAgent = gameObject.AddComponent<NavMeshAgent>();
        navMeshAgent.speed = movingData.MovementSpeed;
        navMeshAgent.acceleration = movingData.Acceleration;
        navMeshAgent.angularSpeed = movingData.AngularSpeed;
        navMeshAgent.radius = movingData.Radius;
    }

    void OnDisabled()
    {
        removeMovingTarget(true);
        GridPlane.singleton.Remove(gridPosition, entity);
        Destroy(navMeshAgent);
    }

    void showMoveTargetActive(bool active)
    {
        if (moveIndicator != null)
            moveIndicator.SetActive(active && entity.IsEnabled);
    }

    void removeMovingTarget(bool performDestroy)
    {
        movingTarget = null;

        if (performDestroy)
            Destroy(moveIndicator);
    }

    void Start()
    {
        gridPosition = GridPlane.singleton.Grid.WorldToCell(transform.position);
        GridPlane.singleton.Spawn(gridPosition, entity);
    }

    public void MoveTo(Vector3 dest)
    {
        if (!entity.IsEnabled)
            return;

        route.Clear();
        walkTo(dest);
    }

    /// <summary> Go to a spot after all the ones we are already going to. </summary>
    public void AddToRoute(Vector3 dest)
    {
        if (!entity.IsEnabled)
            return;

        route.Add(dest);
        if (destination == null && !isOffRoute)
            continueRoute();
    }

    void walkTo(Vector3 dest)
    {
        // This order replaces the enemy we were chasing.
        removeMovingTarget(false);
        isOffRoute = false;
        destination = dest;

        navMeshAgent.SetDestination(dest);
        navMeshAgent.stoppingDistance = movingData.StoppingDistance;
        updateMoveIndicator(dest);
    }

    /// <summary> Continue where we were going, or stand still when we were not. </summary>
    void continueRoute()
    {
        if (destination == null && route.Count > 0)
        {
            destination = route[0];
            route.RemoveAt(0);
        }

        if (destination != null)
            walkTo(destination.Value);
        else
            navMeshAgent.ResetPath();
    }

    /// <summary> Go back to our own orders if we were following an enemy. </summary>
    public void StopChasing()
    {
        if (!entity.IsEnabled || !isOffRoute)
            return;

        removeMovingTarget(false);
        isOffRoute = false;
        continueRoute();
    }

    bool hasArrived()
    {
        float closeEnough = route.Count > 0 ? closeToRoute : closeToDestination;

        return !navMeshAgent.pathPending
            && navMeshAgent.remainingDistance
                <= navMeshAgent.stoppingDistance + closeEnough;
    }

    void updateMoveIndicator(Vector3 dest)
    {
        moveIndicator = Game.InstantiateOrMove(
            movingData.MoveIndicatorPrefab,
            moveIndicator,
            dest
        );
    }

    // Set a target transform to move towards, essentially following
    // that transform.
    public void MoveTo(MovingTarget newTarget)
    {
        bool isSameEnemy =
            movingTarget.HasValue
            && movingTarget.Value.entity == newTarget.entity;

        movingTarget = newTarget;
        isOffRoute = true;
        navMeshAgent.stoppingDistance = newTarget.closeEnoughDistance;

        // Remove the target if it is disabled and that is still the target.
        if (!isSameEnemy)
            newTarget.entity.onDisable += () =>
            {
                if (
                    movingTarget.HasValue
                    && movingTarget.Value.entity == newTarget.entity
                )
                    removeMovingTarget(false);
            };
    }

    void FixedUpdate()
    {
        if (!entity.IsEnabled)
            return;

        navMeshAgent.speed = movingData.MovementSpeed * entity.SpeedFactor;

        if (movingTarget.HasValue)
        {
            Vector3 target = movingTarget.Value.entity.GetNearestPoint(
                transform.position
            );
            navMeshAgent.SetDestination(target);
            updateMoveIndicator(target);
        }
        else if (destination != null && !isOffRoute && hasArrived())
        {
            destination = null;
            if (route.Count > 0)
                continueRoute();
        }

        SetMoving(navMeshAgent.velocity.magnitude > 0);

        updateGrid();
    }

    void updateGrid()
    {
        Vector3Int newGridPos = GridPlane.singleton.Grid.WorldToCell(
            transform.position
        );

        if (GridPlane.singleton.Move(gridPosition, newGridPos, entity))
            gridPosition = newGridPos;
    }

    // Set the animator `isMoving` param, enabling the Run animation.
    void SetMoving(bool moving)
    {
        if (entity.animator != null)
            entity.animator.SetBool("isMoving", moving);

        showMoveTargetActive(moving);
    }
}

public struct MovingTarget
{
    public readonly Entity entity;
    public readonly float closeEnoughDistance;

    public MovingTarget(Entity entity, float closeEnoughDistance)
    {
        this.entity = entity;
        this.closeEnoughDistance = closeEnoughDistance;
    }
}
