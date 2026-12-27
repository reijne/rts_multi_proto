using UnityEngine;
using UnityEngine.AI;

public class Moving : MonoBehaviour
{
    public MovingData movingData;
    public Entity entity { get; private set; }

    NavMeshAgent navMeshAgent;

    GameObject moveIndicator;
    MovingTarget? movingTarget;
    Vector3Int gridPosition;

    public bool IsChasing => movingTarget.HasValue;

    public bool IsWalking =>
        entity.IsEnabled
        && (navMeshAgent.pathPending || navMeshAgent.velocity.magnitude > 0.5f);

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
    }

    void OnDisabled()
    {
        removeMovingTarget(true);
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

        // This order replaces the enemy we were chasing.
        removeMovingTarget(false);

        navMeshAgent.SetDestination(dest);
        navMeshAgent.stoppingDistance = movingData.StoppingDistance;
        updateMoveIndicator(dest);
    }

    /// <summary> Stand still if we were following an enemy, other orders continue. </summary>
    public void StopChasing()
    {
        if (!entity.IsEnabled || !IsChasing)
            return;

        removeMovingTarget(false);
        navMeshAgent.ResetPath();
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

        if (movingTarget.HasValue)
        {
            Vector3 target = movingTarget.Value.entity.GetNearestPoint(
                transform.position
            );
            navMeshAgent.SetDestination(target);
            updateMoveIndicator(target);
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
