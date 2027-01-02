using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EntityController : MonoBehaviour
{
    public static EntityController singleton { get; private set; }

    [SerializeField]
    /// <summary> The height of the box we select entities in. </summary>
    private float selectionHeight;

    public List<Entity> entities = new List<Entity>();

    // Private attributes that are guaranteed to exist.
    private List<Entity> selection = new List<Entity>();
    public IReadOnlyList<Entity> Selection => selection;

    // The only kind of the selection that listens, or nothing for everybody.
    EntityData kind = null;

    readonly DoublePress doubleClick = new DoublePress();
    Vector2? mouseDown;
    Vector2? mouseUp;

    // Nothing when the player is not sending units anywhere.
    OrderDrag drag;

    /// <summary> The key of every formation. </summary>
    public static readonly (GameKey key, FormationShape shape)[] Shapes =
    {
        (GameKey.Line, FormationShape.Line),
        (GameKey.Box, FormationShape.Box),
        (GameKey.Spread, FormationShape.Spread),
        (GameKey.Split, FormationShape.Split),
    };

    /// <summary> The attack key was pressed, so the next click is an attack. </summary>
    public bool IsChoosingAttack { get; private set; } = false;

    /// <summary>
    ///     The player chose which way a group looks: where it has to be, and the
    ///     direction of its front.
    /// </summary>
    public event Action<Vector3, Vector3> OnTurned;

    /// <summary> The enemy under the cursor, when we have units to attack it. </summary>
    public Entity EnemyUnderCursor { get; private set; }

    /// <summary> Whether a click now sends units to fight. </summary>
    public bool IsAttackClick =>
        hasUnits
        && (IsChoosingAttack || Game.IsAltDown || EnemyUnderCursor != null);

    bool hasUnits => units.Count > 0;

    /// <summary> The selected units that do what the player asks. </summary>
    List<Entity> units =>
        selection.FindAll(
            entity => entity.moving != null && IsListening(entity)
        );

    /// <summary> Whether the orders are for this one, when it is selected. </summary>
    public bool IsListening(Entity entity) =>
        kind == null || entity.entityData == kind;

    /// <summary> Add an `Entity` to the entire list of entities in this controller. </summary>
    public void Add(Entity entity)
    {
        entities.Add(entity);
    }

    /// <summary> Remove an `Entity` to the entire list of entities in this controller. </summary>
    public void Remove(Entity entity)
    {
        entities.Remove(entity);
        selection.Remove(entity);
    }

    /// <summary> Set this controller to be a singleton. </summary>
    void Awake()
    {
        if (singleton != null && singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        singleton = this;
    }

    void Update()
    {
        if (!Game.IsPlaying)
        {
            // Forget about a box that was not finished.
            EnemyUnderCursor = null;
            mouseDown = null;
            drag = null;
            return;
        }

        // The last one of that kind is gone.
        if (!hasUnits)
            kind = null;

        EnemyUnderCursor =
            hasUnits && !Game.IsCursorOnInterface
                ? findEntity(
                    EnemyController.singleton.Enemies,
                    Input.mousePosition
                )
                : null;

        handleMouse();
        handleKeyboard();
        March.UpdateAll();
    }

    void LateUpdate()
    {
        EntitySelectionDisplay.singleton.DrawForEntities(
            selection.FindAll(entity => !IsListening(entity)),
            Color.gray
        );
        EntitySelectionDisplay.singleton.DrawForEntities(
            selection.FindAll(IsListening)
        );
        EntitySelectionDisplay.singleton.DrawForEntities(
            getTargets(),
            Color.red
        );
        EntitySelectionDisplay.singleton.DrawRoutes(selection);
        showFormation();
    }

    /// <summary> Where everybody will stand, while the player turns the group. </summary>
    void showFormation()
    {
        Vector3? facing = drag?.GetFacing();
        List<Entity> units = this.units;
        if (facing != null && units.Count > 0)
            EntitySelectionDisplay.singleton.DrawFormation(
                Formation.GetSpots(
                    units,
                    toCell(drag.spot),
                    facing.Value,
                    Shape
                ),
                toCell(drag.spot),
                facing.Value
            );
    }

    /// <summary> The enemies we are sent to, and the one we can click on. </summary>
    List<Entity> getTargets()
    {
        var targets = new List<Entity>();
        if (EnemyUnderCursor != null)
            targets.Add(EnemyUnderCursor);

        foreach (Entity entity in selection)
        {
            Entity target =
                entity.moving == null ? null : entity.moving.OrderedTarget;
            if (target != null && !targets.Contains(target))
                targets.Add(target);
        }

        return targets;
    }

    void OnGUI()
    {
        showSelectionBox();
    }

    void handleMouse()
    {
        if (drag != null)
        {
            if (drag.IsReleased)
                finishDrag();
            return;
        }

        captureMousePositions();
        handleMouseRightClick();

        performMouseSelection();
    }

    void captureMousePositions()
    {
        bool isOnWorld = !Game.IsCursorOnInterface;

        if (isOnWorld && Input.GetMouseButtonDown(0))
        {
            if (IsChoosingAttack)
            {
                orderAtCursor(0);
                return;
            }

            if (doubleClick.Press() && selectWithDoubleClick())
                return;

            mouseUp = null;
            mouseDown = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
        {
            mouseUp = Input.mousePosition;
        }
    }

    void handleMouseRightClick()
    {
        if (
            Input.GetMouseButtonDown(1)
            && selection.Count > 0
            && !Game.IsCursorOnInterface
        )
            orderAtCursor(1);
    }

    /// <summary>
    ///     Attack the enemy under the cursor, or go to that spot as soon as the
    ///     player lets go of the button.
    /// </summary>
    void orderAtCursor(int button)
    {
        if (EnemyUnderCursor != null)
        {
            Attack(EnemyUnderCursor);
            return;
        }

        Game.GetHit()
            .ifJust(spot =>
            {
                drag = new OrderDrag(spot, button);

                // One thing at a time, so forget about a box.
                mouseDown = null;
            });
    }

    void finishDrag()
    {
        OrderSelection(drag.spot, drag.GetFacing());
        drag = null;
    }

    /// <summary> The unit or building that is drawn at this spot on the screen. </summary>
    static Entity findEntity(IReadOnlyList<Entity> choices, Vector2 cursor)
    {
        // Rectangles count from the top of the screen, and the cursor does not.
        var fromTop = new Vector2(cursor.x, Screen.height - cursor.y);
        Entity closest = null;
        float closestDistance = float.PositiveInfinity;

        foreach (Entity entity in choices)
        {
            if (
                entity.IsHidden
                || !entity.IsEnabled
                || !entity.TryGetScreenRect(out Rect onScreen)
                || !onScreen.Contains(fromTop)
            )
                continue;

            // Units go first, since they often stand in front of a building.
            float distance = Vector2.Distance(onScreen.center, fromTop);
            if (entity.IsBuilding)
                distance += Screen.width;

            if (distance < closestDistance)
            {
                closest = entity;
                closestDistance = distance;
            }
        }

        return closest;
    }

    /// <summary>
    ///     Whether a unit covers something else in the world, that is this far
    ///     from the camera.
    /// </summary>
    public bool HasUnitInFront(Vector2 cursor, float distance) =>
        isInFront(findEntity(entities, cursor), distance)
        || isInFront(
            findEntity(EnemyController.singleton.Enemies, cursor),
            distance
        );

    static bool isInFront(Entity unit, float distance) =>
        unit != null
        && !unit.IsBuilding
        && Vector3.Distance(
            Camera.main.transform.position,
            unit.transform.position
        ) < distance;

    /// <summary> Send the selected units to fight one enemy, until it is gone. </summary>
    public void Attack(Entity enemy)
    {
        IsChoosingAttack = false;
        playOrderSound();

        List<Entity> units = this.units;
        foreach (Entity entity in units)
        {
            // Healers follow the others, but stay behind them.
            Vector3 toUnit =
                entity.transform.position - enemy.transform.position;
            Order order =
                entity.fighting != null
                    ? Order.Attack(enemy)
                    : Order.AttackMove(
                        enemy.transform.position
                            + Vector3.ClampMagnitude(toUnit, healerDistance)
                    );

            give(entity.moving, order);
        }

        March.Start(units);
    }

    const float healerDistance = 9f;

    /// <summary> Shift adds an order, instead of replacing the others. </summary>
    static void give(Moving unit, Order order)
    {
        if (Game.IsShiftDown)
            unit.AddToRoute(order);
        else
            unit.Execute(order);
    }

    /// <summary> Send the selected units somewhere, and the ones buildings train. </summary>
    /// <param name="facing"> Where they look when they get there, if chosen. </param>
    public void OrderSelection(Vector3 hit, Vector3? facing = null)
    {
        bool isAttack = IsChoosingAttack || Game.IsAltDown;
        IsChoosingAttack = false;
        playOrderSound();

        foreach (Entity entity in selection)
            if (
                IsListening(entity)
                && entity.TryGetComponent(out Spawning building)
            )
                building.SetGatheringPoint(hit);

        moveSelection(hit, isAttack, facing);
        if (facing != null && hasUnits)
            OnTurned?.Invoke(hit, facing.Value);
    }

    static Vector3 toCell(Vector3 spot)
    {
        Grid grid = GridPlane.singleton.Grid;
        Vector3 middle = grid.GetCellCenterWorld(grid.WorldToCell(spot));
        middle.y = spot.y;
        return middle;
    }

    /// <summary>
    ///     Units fight the enemies they meet on their way, as long as there are
    ///     none around when they leave. Otherwise they are told to run away, or to
    ///     take another place in the fight, so then they go there first.
    /// </summary>
    /// <param name="isAttack"> Always fight on the way. </param>
    void moveSelection(Vector3 hit, bool isAttack, Vector3? chosenFacing)
    {
        Vector3 desiredLocation = toCell(hit);
        List<Entity> units = this.units;

        // We have no actual "moving" entities selected, abort mission!
        if (units.Count == 0)
            return;

        bool isNearEnemies = units.Exists(
            unit => unit.fighting != null && unit.fighting.IsNearEnemies
        );

        // The front looks at the enemy, also when we walk away from it.
        Vector3 facing =
            chosenFacing
            ?? (
                isNearEnemies
                    ? getEnemyDirection(units, desiredLocation)
                    : desiredLocation - getStart(units)
            );

        // Healers on their own do not stop for a fight either.
        bool isRunningAway =
            !isAttack
            && (
                isNearEnemies || units.TrueForAll(unit => unit.fighting == null)
            );

        // Whoever joined the group stands like the others.
        FormationShape shape = Shape;
        foreach (Entity unit in units)
            unit.moving.Shape = shape;

        var spots = Formation.GetSpots(units, desiredLocation, facing, shape);
        foreach (Entity unit in units)
            give(
                unit.moving,
                isRunningAway
                    ? Order.Move(spots[unit], facing)
                    : Order.AttackMove(spots[unit], facing)
            );

        if (isRunningAway)
            March.Leave(units);
        else
            March.Start(units);
    }

    /// <summary> How most of the units stand that get the next order. </summary>
    public FormationShape Shape =>
        units
            .GroupBy(unit => unit.moving.Shape)
            .OrderByDescending(same => same.Count())
            .Select(same => same.Key)
            .FirstOrDefault();

    /// <summary> Whether there is a group that can stand in some way. </summary>
    public bool HasFormation => units.Count > 1;

    /// <summary>
    ///     From now on the group stands like this. It starts with it right away,
    ///     where it is or where it was going.
    /// </summary>
    public void Arrange(FormationShape shape)
    {
        List<Entity> units = this.units;
        if (units.Count < 2)
            return;

        foreach (Entity unit in units)
            unit.moving.Shape = shape;
        playOrderSound();

        // They are busy with one enemy, so they stand like this after that.
        if (units.Exists(unit => unit.moving.OrderedTarget != null))
            return;

        bool isOnTheWay = units.TrueForAll(unit => unit.moving.IsOrdered);
        if (isOnTheWay)
            arrangeRoute(units, shape);
        else
            arrangeHere(units, shape);
    }

    void arrangeHere(List<Entity> units, FormationShape shape)
    {
        Vector3 front = Vector3.zero;
        foreach (Entity unit in units)
            front += unit.transform.forward;

        Vector3 middle = getMiddle(
            units.Select(unit => unit.transform.position).ToList(),
            front
        );

        // First take the new places, and then go on with the fight.
        bool isNearEnemies = units.Exists(
            unit => unit.fighting != null && unit.fighting.IsNearEnemies
        );
        if (isNearEnemies)
            front = getEnemyDirection(units, middle);

        foreach (
            var (unit, spot) in Formation.GetSpots(units, middle, front, shape)
        )
            unit.moving.Execute(
                isNearEnemies
                    ? Order.Move(spot, front)
                    : Order.AttackMove(spot, front)
            );

        March.Leave(units);
    }

    /// <summary> Every stop on the way, and the end of it. </summary>
    static void arrangeRoute(List<Entity> units, FormationShape shape)
    {
        List<List<Order>> routes = units
            .Select(
                unit =>
                    unit.moving.Route
                        .Prepend(unit.moving.CurrentOrder.Value)
                        .ToList()
            )
            .ToList();
        int stops = routes.Min(route => route.Count);

        for (int i = 0; i < stops; i++)
        {
            // Somebody who was further gets the last ones.
            List<Order> orders = routes
                .Select(route => route[route.Count - stops + i])
                .ToList();
            if (orders[0].kind == OrderKind.Attack)
            {
                for (int k = 0; k < units.Count; k++)
                    units[k].moving.AddToRoute(orders[k]);
                continue;
            }

            Vector3 front =
                orders[0].facing ?? orders[0].Spot - getStart(units);
            Vector3 middle = getMiddle(
                orders.Select(order => order.Spot).ToList(),
                front
            );

            foreach (
                var (unit, spot) in Formation.GetSpots(
                    units,
                    middle,
                    front,
                    shape
                )
            )
            {
                Order order =
                    orders[0].kind == OrderKind.Move
                        ? Order.Move(spot, front)
                        : Order.AttackMove(spot, front);
                if (i == 0)
                    unit.moving.Execute(order);
                else
                    unit.moving.AddToRoute(order);
            }
        }
    }

    /// <summary> Halfway from left to right, and from the front to the back. </summary>
    static Vector3 getMiddle(List<Vector3> spots, Vector3 front)
    {
        front.y = 0f;
        Quaternion turn =
            front.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(front)
                : Quaternion.identity;
        Quaternion back = Quaternion.Inverse(turn);

        var area = new Bounds(back * spots[0], Vector3.zero);
        foreach (Vector3 spot in spots)
            area.Encapsulate(back * spot);

        return turn * area.center;
    }

    /// <summary> Where the group will be when it starts with this order. </summary>
    static Vector3 getStart(List<Entity> units)
    {
        Vector3 start = Vector3.zero;
        foreach (Entity unit in units)
            start += getLastSpot(unit) / units.Count;

        return start;
    }

    static Vector3 getLastSpot(Entity unit)
    {
        Moving moving = unit.moving;
        if (!Game.IsShiftDown || !moving.IsOrdered)
            return unit.transform.position;

        return moving.Route.Count > 0
            ? moving.Route[moving.Route.Count - 1].Spot
            : moving.CurrentOrder.Value.Spot;
    }

    /// <summary> From a spot to the middle of the enemies around the group. </summary>
    static Vector3 getEnemyDirection(List<Entity> units, Vector3 from)
    {
        Vector3 middle = Vector3.zero;
        foreach (Entity unit in units)
            middle += unit.transform.position / units.Count;

        Vector3 enemies = Vector3.zero;
        int amount = 0;
        foreach (Entity enemy in EnemyController.singleton.Enemies)
        {
            if (
                enemy.IsHidden
                || Vector3.Distance(enemy.transform.position, middle)
                    > enemyDistance
            )
                continue;

            enemies += enemy.transform.position;
            amount++;
        }

        return amount > 0 ? enemies / amount - from : from - middle;
    }

    const float enemyDistance = 25f;

    void handleKeyboard()
    {
        if (GameKeys.IsPressed(GameKey.Home))
            goHome();

        // Buildings train a unit with the same key.
        bool isOnlyUnits =
            hasUnits
            && !selection.Exists(
                entity => entity.IsBuilding && IsListening(entity)
            );

        if (!isOnlyUnits)
            IsChoosingAttack = false;
        else if (GameKeys.IsPressed(GameKey.Attack))
            IsChoosingAttack = !IsChoosingAttack;
        else if (GameKeys.IsPressed(GameKey.Stop))
            stopSelection();

        if (isOnlyUnits)
            foreach (var (key, shape) in Shapes)
                if (GameKeys.IsPressed(key))
                    Arrange(shape);

        if (GameKeys.IsPressed(GameKey.NextKind))
            ChooseKind(Game.IsShiftDown ? -1 : 1);
    }

    /// <summary>
    ///     Only the next kind of units in the selection listens. After the last
    ///     kind everybody does.
    /// </summary>
    /// <param name="step"> 1 is the next one, and -1 the one before. </param>
    public void ChooseKind(int step)
    {
        var kinds = new List<EntityData> { null };
        foreach (Entity entity in selection)
            if (!entity.IsBuilding && !kinds.Contains(entity.entityData))
                kinds.Add(entity.entityData);

        // With one kind it makes no difference.
        if (kinds.Count <= 2)
            return;

        int next = kinds.IndexOf(kind) + step + kinds.Count;
        kind = kinds[next % kinds.Count];
        playSelectionSound();
    }

    /// <summary> Look at the base, and select the building that is its heart. </summary>
    void goHome()
    {
        List<Entity> buildings = entities.FindAll(
            entity => entity.IsBuilding && entity.IsEnabled
        );
        if (buildings.Count == 0)
            return;

        var area = new Bounds(buildings[0].transform.position, Vector3.zero);
        foreach (Entity building in buildings)
            area.Encapsulate(building.transform.position);
        CameraController.singleton.LookAt(area.center);

        // Without that one, any building that is left.
        EntityData home = buildings
            .Find(building => building.entityData.IsHome)
            ?.entityData;
        Select(
            buildings.FindAll(
                building => home == null || building.entityData == home
            )
        );
    }

    /// <summary> Take back the last thing we started, or else the selection. </summary>
    /// <returns> Whether there was anything to cancel. </returns>
    public bool Cancel()
    {
        if (drag != null)
        {
            drag = null;
            return true;
        }

        if (IsChoosingAttack)
        {
            IsChoosingAttack = false;
            return true;
        }

        if (kind != null)
        {
            kind = null;
            return true;
        }

        if (selection.Count == 0)
            return false;

        Select(new Entity[0]);
        return true;
    }

    void stopSelection()
    {
        foreach (Entity entity in units)
            entity.moving.Stop();
    }

    /// <returns> Whether there was something to select. </returns>
    bool selectWithDoubleClick()
    {
        Entity clicked = findEntity(entities, Input.mousePosition);
        if (clicked == null && !Game.IsAltDown)
            return false;

        SelectOnScreen(Game.IsAltDown ? null : clicked);
        return true;
    }

    /// <summary> Select all units that are in view. </summary>
    /// <param name="example"> Only select the same type as this one. </param>
    public void SelectOnScreen(Entity example)
    {
        Select(
            entities.FindAll(
                entity =>
                    isInView(entity)
                    && (
                        example == null
                            ? !entity.IsBuilding
                            : entity.entityData == example.entityData
                    )
            ),
            Game.IsShiftDown
        );
    }

    static bool isInView(Entity entity)
    {
        Vector3 inView = Camera.main.WorldToViewportPoint(
            entity.transform.position
        );
        return inView.z > 0f
            && inView.x >= 0f
            && inView.x <= 1f
            && inView.y >= 0f
            && inView.y <= 1f;
    }

    void showSelectionBox()
    {
        if (mouseDown == null || mouseUp != null)
            return;

        Vector2 currentMouse = Input.mousePosition;
        Vector2 start = mouseDown.Value;

        // Flip y axis for GUI (because GUI y=0 is at top of screen, Input y=0 is bottom)
        start.y = Screen.height - start.y;
        currentMouse.y = Screen.height - currentMouse.y;

        Vector2 topLeft = new Vector2(
            Mathf.Min(start.x, currentMouse.x),
            Mathf.Min(start.y, currentMouse.y)
        );

        Vector2 size = new Vector2(
            Mathf.Abs(start.x - currentMouse.x),
            Mathf.Abs(start.y - currentMouse.y)
        );

        Rect rect = new Rect(topLeft, size);
        GUI.Box(rect, GUIContent.none);
    }

    /// <summary> Select entities inside the box dragged with the cursor. </summary>
    void performMouseSelection()
    {
        if (mouseDown == null || mouseUp == null)
            return;

        Vector2 from = mouseDown.Value;
        Vector2 to = mouseUp.Value;
        mouseDown = null;
        mouseUp = null;

        if (Vector2.Distance(from, to) < clickDistance)
        {
            Entity clicked = findEntity(entities, to);
            Select(
                clicked == null ? new Entity[0] : new[] { clicked },
                Game.IsShiftDown
            );
            return;
        }

        Vector2 min = Vector2.Min(from, to);
        Vector2 size = Vector2.Max(from, to) - min;
        var box = new Rect(
            new Vector2(min.x, Screen.height - min.y - size.y),
            size
        );

        Select(findInBox(box), Game.IsShiftDown);
    }

    // A box smaller than this, in pixels, is a click with an unsteady hand.
    const float clickDistance = 6f;

    /// <summary>
    ///     The units that touch the box, or the buildings when it has no units.
    ///
    ///     Never both: when an army leaves its base, the units that the buildings
    ///     train should not follow it.
    /// </summary>
    List<Entity> findInBox(Rect box)
    {
        List<Entity> inside = entities.FindAll(
            entity =>
                entity.TryGetScreenRect(out Rect onScreen)
                && onScreen.Overlaps(box)
        );
        List<Entity> units = inside.FindAll(entity => !entity.IsBuilding);

        return units.Count > 0 ? units : inside;
    }

    /// <param name="keepCurrent"> Add to what is selected, instead of replacing it. </param>
    public void Select(IEnumerable<Entity> wanted, bool keepCurrent = false)
    {
        if (!keepCurrent)
        {
            deselect();
            selection.Clear();
            kind = null;
        }

        foreach (Entity entity in wanted)
            if (entity.IsEnabled && !selection.Contains(entity))
                selection.Add(entity);

        select();
        playSelectionSound();
    }

    /// <summary> Leave these out of the selection. </summary>
    public void Deselect(IEnumerable<Entity> unwanted)
    {
        foreach (Entity entity in unwanted)
            if (selection.Remove(entity))
                entity.Deselect();
    }

    void playSelectionSound()
    {
        if (selection.Count == 0)
            return;

        // Units go first, since they are the ones that get orders.
        Entity unit = hasUnits ? units[0] : null;
        Entity heard = unit != null ? unit : selection[0];
        SoundPlayer.Play(heard.entityData.SelectSound);

        if (unit != null)
            SoundPlayer.Say(unit.entityData.SelectVoice);
    }

    void playOrderSound()
    {
        SoundPlayer.Play(Sound.Order);

        if (hasUnits)
            SoundPlayer.Say(units[0].entityData.OrderVoice);
    }

    void performActionOnSelection(Action<Entity, int> performAction)
    {
        for (int i = 0; i < selection.Count; i++)
        {
            performAction(selection[i], i);
        }
    }

    void deselect()
    {
        performActionOnSelection((entity, _) => entity.Deselect());
    }

    void select()
    {
        performActionOnSelection((entity, _) => entity.Select());
    }
}
