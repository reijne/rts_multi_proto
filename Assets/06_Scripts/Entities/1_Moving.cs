using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Moving : MonoBehaviour
{
    public MovingData movingData;
    public Entity entity { get; private set; }

    NavMeshAgent navMeshAgent;

    GameObject moveIndicator;

    // The enemy we follow now, and where we are walking for that.
    MovingTarget? movingTarget;
    Vector3 chasePosition;

    // What we have to do now. After a fight on the way we continue with it.
    Order? current;

    // What to do after that.
    readonly List<Order> route = new List<Order>();

    // We left our route to follow an enemy.
    bool isOffRoute = false;

    // Where to look now that we stand still, if that matters.
    Vector3? facing;

    // Where the player left us, and where we looked there. We go back to it when
    // a fight is over. Enemies have a post for that, see `Fighting`.
    Vector3? place;
    Vector3? placeFacing;

    // When we last got closer to our spot, and how it was then.
    float lastProgress;
    float lastRemainingDistance;
    Vector3 lastProgressPosition;

    // Close enough to a spot halfway the route to go to the next one.
    const float closeToRoute = 1.5f;
    const float closeToDestination = 0.2f;

    // Others stood in the way, so our place is where we are instead.
    const float closeToPlace = 1f;

    // Somebody else stands in the way, so little by little we accept a spot that
    // is further away. First everybody gets time to walk around each other.
    const float closeWhenBlocked = 4f;
    const float secondsUntilBlocked = 0.7f;
    const float secondsToAccept = 1.5f;

    // Running away does not work, so turn around.
    const float secondsUntilSurrounded = 1.5f;
    const float smallestProgress = 0.4f;

    // Close enough to the place where an enemy fell before we got there.
    const float closeToFallen = 3f;

    const float slowestSteps = 0.5f;

    // Run to an enemy that is closer than this, and leave the others behind.
    const float distanceToRun = 12f;

    // An enemy has to move this much before we adjust our path.
    const float smallestAdjustment = 0.25f;

    Vector3Int gridPosition;

    /// <summary> We got other orders, or we finished them. </summary>
    public event Action OnOrderChanged;

    public bool IsChasing => movingTarget.HasValue;

    /// <summary>
    ///     Walk no faster than this, to stay with others. Not in a fight.
    /// </summary>
    public float SpeedLimit { get; set; } = Mathf.Infinity;

    /// <summary> How the player wants the group of this unit to stand. </summary>
    public FormationShape Shape { get; set; } = FormationShape.Line;

    public bool IsWalking =>
        entity.IsEnabled
        && (navMeshAgent.pathPending || navMeshAgent.velocity.magnitude > 0.5f);

    /// <summary> What this unit has to do now, if anything. </summary>
    public Order? CurrentOrder => current;

    public Vector3? Destination => current?.Spot;

    /// <summary>
    ///     Where the player left this unit, nothing when it is on its way.
    /// </summary>
    public Vector3? Place => place;

    /// <summary>
    ///     On the way back to our place after a fight. Nobody told us to, so
    ///     everything else goes first.
    /// </summary>
    public bool IsReturning { get; private set; } = false;

    /// <summary> The player sent us somewhere, and we are not there yet. </summary>
    public bool IsOrdered => current != null && !IsReturning;

    /// <summary> What this unit does after its current order. </summary>
    public IReadOnlyList<Order> Route => route;

    /// <summary> Get out of here, or to another spot, before fighting again. </summary>
    public bool IsAvoidingFights => current?.kind == OrderKind.Move;

    /// <summary> The enemy we were told to attack, if there is one. </summary>
    public Entity OrderedTarget =>
        current?.kind == OrderKind.Attack && current.Value.IsPossible
            ? current.Value.target
            : null;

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
        navMeshAgent.stoppingDistance = movingData.StoppingDistance;
    }

    void OnDisabled()
    {
        movingTarget = null;
        Destroy(moveIndicator);
        GridPlane.singleton.Remove(gridPosition, entity);
        Destroy(navMeshAgent);
    }

    void showMoveTargetActive(bool active)
    {
        if (moveIndicator != null)
            moveIndicator.SetActive(active && entity.IsEnabled);
    }

    void Start()
    {
        gridPosition = GridPlane.singleton.Grid.WorldToCell(transform.position);
        GridPlane.singleton.Spawn(gridPosition, entity);

        if (current == null)
            setPlace(transform.position, transform.forward);
    }

    /// <summary> Forget all other orders, and do this. </summary>
    public void Execute(Order order)
    {
        if (!entity.IsEnabled)
            return;

        route.Clear();
        start(order);
    }

    /// <summary> Do this after everything else we have to do. </summary>
    public void AddToRoute(Order order)
    {
        if (!entity.IsEnabled)
            return;

        route.Add(order);
        if (!IsOrdered && !isOffRoute)
            startNext();
    }

    /// <summary> Forget all orders and stand still. </summary>
    public void Stop()
    {
        if (!entity.IsEnabled)
            return;

        route.Clear();
        startNext();
        setPlace(transform.position, null);
    }

    void start(Order order)
    {
        // This order replaces the enemy we were chasing.
        forgetEnemy();
        current = order;
        IsReturning = false;
        place = null;
        rememberProgress(Mathf.Infinity);

        // For an attack we walk to our own place around the enemy instead.
        if (order.kind != OrderKind.Attack)
        {
            navMeshAgent.SetDestination(order.Spot);
            updateMoveIndicator(order.Spot);
        }

        OnOrderChanged?.Invoke();
    }

    void forgetEnemy()
    {
        movingTarget = null;
        chasePosition = Vector3.positiveInfinity;
        isOffRoute = false;
        facing = null;
    }

    /// <summary> Go on with the next order, or stand still when there is none. </summary>
    void startNext()
    {
        if (route.Count > 0)
        {
            Order next = route[0];
            route.RemoveAt(0);
            start(next);
            return;
        }

        forgetEnemy();
        current = null;
        IsReturning = false;
        navMeshAgent.ResetPath();
        OnOrderChanged?.Invoke();
    }

    /// <summary>
    ///     Go back to our own orders if we were following an enemy, or to our
    ///     place when we had nothing to do.
    /// </summary>
    public void StopChasing()
    {
        if (!entity.IsEnabled || !isOffRoute)
            return;

        if (IsOrdered)
            start(current.Value);
        else if (route.Count == 0 && place != null)
            goBack(place.Value);
        else
            startNext();
    }

    void goBack(Vector3 spot)
    {
        start(Order.AttackMove(spot, placeFacing));
        place = spot;
        IsReturning = true;
    }

    /// <summary> From now on we belong here. </summary>
    void setPlace(Vector3 spot, Vector3? facing)
    {
        if (entity.entityData.Actor != EntityActor.player)
            return;

        place =
            Vector3.Distance(spot, transform.position) < closeToPlace
                ? spot
                : transform.position;
        placeFacing = facing;
    }

    bool hasArrived()
    {
        if (navMeshAgent.pathPending)
            return false;

        float closeEnough =
            route.Count > 0
                ? Mathf.Max(closeToRoute, current.Value.passingDistance)
                : closeToDestination;
        closeEnough = Mathf.Lerp(
            closeEnough,
            closeWhenBlocked,
            (secondsWithoutProgress - secondsUntilBlocked) / secondsToAccept
        );

        return navMeshAgent.remainingDistance
            <= navMeshAgent.stoppingDistance + closeEnough;
    }

    /// <summary> How long others have been standing in our way. </summary>
    float secondsWithoutProgress => Time.time - lastProgress;

    void updateProgress()
    {
        if (navMeshAgent.pathPending)
            return;

        // Unity only knows this distance for the last part of a path.
        float remaining = navMeshAgent.remainingDistance;
        bool isFar =
            float.IsInfinity(remaining)
            && float.IsInfinity(lastRemainingDistance);

        bool isCloser = isFar
            ? Vector3.Distance(transform.position, lastProgressPosition)
                > smallestProgress
            : remaining < lastRemainingDistance - smallestProgress;

        if (isCloser)
            rememberProgress(remaining);
    }

    void rememberProgress(float remaining)
    {
        lastProgress = Time.time;
        lastRemainingDistance = remaining;
        lastProgressPosition = transform.position;
    }

    void updateMoveIndicator(Vector3 dest)
    {
        moveIndicator = Game.InstantiateOrMove(
            movingData.MoveIndicatorPrefab,
            moveIndicator,
            dest
        );
    }

    /// <summary> Follow an enemy, wherever it goes. </summary>
    public void Chase(MovingTarget target)
    {
        movingTarget = target;
        isOffRoute = true;
        facing = null;
    }

    void FixedUpdate()
    {
        if (!entity.IsEnabled)
            return;

        updateSpeed();

        if (movingTarget.HasValue)
            chase(movingTarget.Value);
        else if (current != null && !isOffRoute)
            followOrder(current.Value);
        else if (facing != null)
            turnTo(facing.Value);

        SetMoving(navMeshAgent.velocity.magnitude > 0);

        updateGrid();
    }

    /// <summary> To an enemy, unless the player sent us to one far away. </summary>
    bool isRunning =>
        IsChasing
        && (
            OrderedTarget == null
            || entity.GetDistanceTo(OrderedTarget) < distanceToRun
        );

    void updateSpeed()
    {
        float pace = isRunning
            ? 1f
            : Mathf.Min(1f, SpeedLimit / movingData.MovementSpeed);

        navMeshAgent.speed =
            movingData.MovementSpeed * pace * entity.SpeedFactor;

        // Smaller steps, so the feet do not slide over the ground.
        if (entity.animator != null)
            entity.animator.speed =
                entity.SpeedFactor * Mathf.Max(pace, slowestSteps);
    }

    void chase(MovingTarget target)
    {
        if (target.entity == null || !target.entity.IsEnabled)
        {
            movingTarget = null;
            return;
        }

        if (entity.GetDistanceTo(target.entity) <= target.closeEnoughDistance)
        {
            // Stay here, so there is room for the others.
            if (navMeshAgent.hasPath)
                navMeshAgent.ResetPath();
            chasePosition = Vector3.positiveInfinity;
            return;
        }

        Vector3 spot = target.GetSpot();
        if (Vector3.Distance(spot, chasePosition) < smallestAdjustment)
            return;

        chasePosition = spot;
        navMeshAgent.SetDestination(spot);
        updateMoveIndicator(spot);
    }

    void followOrder(Order order)
    {
        updateProgress();

        if (!order.IsPossible)
            goToFallen(order);
        else if (order.kind == OrderKind.Attack)
            return;
        else if (hasArrived())
            arrive(order);
        // We are surrounded, so there is nothing left but to fight.
        else if (
            order.kind == OrderKind.Move
            && secondsWithoutProgress > secondsUntilSurrounded
        )
            start(Order.AttackMove(order.Spot));
    }

    /// <summary> The enemy we had to attack is gone, but still go to that place. </summary>
    void goToFallen(Order order)
    {
        if (route.Count > 0)
        {
            startNext();
            return;
        }

        // Everybody stays on their own side of it.
        Vector3 toUs = transform.position - order.Spot;
        start(
            Order.AttackMove(
                order.Spot + Vector3.ClampMagnitude(toUs, closeToFallen)
            )
        );
    }

    void arrive(Order order)
    {
        bool wasReturning = IsReturning;
        startNext();
        if (current != null)
            return;

        facing = order.facing;

        // Others can stand in the way for now, but it stays our place.
        if (!wasReturning)
            setPlace(order.Spot, order.facing);
    }

    void turnTo(Vector3 direction)
    {
        direction.y = 0f;
        if (direction == Vector3.zero)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(direction),
            movingData.AngularSpeed * Time.fixedDeltaTime
        );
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
