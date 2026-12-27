using System;
using System.Collections.Generic;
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

    float lastClick;
    Vector2? mouseDown;
    Vector2? mouseUp;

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

        lastClick = Time.time - 1;
    }

    void Update()
    {
        handleMouse();
        handleKeyboard();
    }

    void LateUpdate()
    {
        EntitySelectionDisplay.singleton.DrawForEntities(selection);
        EntitySelectionDisplay.singleton.DrawRoutes(selection);
    }

    void OnGUI()
    {
        showSelectionBox();
    }

    void handleMouse()
    {
        captureMousePositions();
        handleMouseRightClick();

        performMouseSelection();
    }

    void captureMousePositions()
    {
        bool isOnWorld = !Game.IsCursorOnInterface;

        // Double click.
        if (
            isOnWorld
            && Input.GetMouseButtonDown(0)
            && Time.time - lastClick < 0.5f
        )
        {
            // TODO: Add a filter for the clicked upon unit, selecting only that type.
            mouseDown = new Vector2(0, 0);
            mouseUp = new Vector2(Screen.width, Screen.height);
            return;
        }

        if (isOnWorld && Input.GetMouseButtonDown(0))
        {
            mouseUp = null;
            mouseDown = Input.mousePosition;
            lastClick = Time.time;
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
            Game.GetHit().ifJust(OrderSelection);
    }

    /// <summary> Send the selected units somewhere, and the ones buildings train. </summary>
    public void OrderSelection(Vector3 hit)
    {
        SoundPlayer.Play(Sound.Order);

        foreach (Entity entity in selection)
            if (entity.TryGetComponent(out Spawning building))
                building.SetGatheringPoint(hit);

        moveSelection(hit);
    }

    /// <summary> Shift adds the spot to the route of the units. </summary>
    void moveSelection(Vector3 hit)
    {
        Vector3 desiredLocation = GridPlane.singleton.Grid.GetCellCenterWorld(
            GridPlane.singleton.Grid.WorldToCell(hit)
        );

        desiredLocation.y = hit.y;
        int selectionCount = selection.Count;
        List<Moving> movingSelection = new List<Moving>();

        for (int e = 0; e < selectionCount; e++)
        {
            Entity ent = selection[e];

            if (ent.moving == null)
                continue;

            movingSelection.Add(ent.moving);
        }

        // We have no actual "moving" entities selected, abort mission!
        if (movingSelection.Count == 0)
            return;

        bool isNextInRoute =
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        moveSelectionInFormation(
            desiredLocation,
            movingSelection,
            isNextInRoute
        );
    }

    Vector3 getFormationOffset(
        int formationRadius,
        int indexInSelection,
        float unitSize
    )
    {
        int row = indexInSelection / formationRadius;
        int col = indexInSelection % formationRadius;

        float offsetX = (col - (formationRadius - 1) / 2f) * unitSize;
        float offsetZ = (row - (formationRadius - 1) / 2f) * unitSize;
        return new Vector3(offsetX, 0, offsetZ);
    }

    /// <param name="isNextInRoute"> Finish the current orders first. </param>
    void moveSelectionInFormation(
        Vector3 hit,
        List<Moving> movingSelection,
        bool isNextInRoute
    )
    {
        Vector3[] destinations = new Vector3[movingSelection.Count];
        int formationRadius = Mathf.CeilToInt(
            Mathf.Sqrt(movingSelection.Count)
        );

        // TODO: use unitSize _per_ unit to allow mixed formations.
        float unitSize = 1.5f * movingSelection[0].entity.size;

        for (int i = 0; i < movingSelection.Count; i++)
        {
            destinations[i] =
                hit + getFormationOffset(formationRadius, i, unitSize);
        }

        for (int i = 0; i < movingSelection.Count; i++)
        {
            if (isNextInRoute)
                movingSelection[i].AddToRoute(destinations[i]);
            else
                movingSelection[i].MoveTo(destinations[i]);
        }
    }

    void handleKeyboard()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            deselect();
            selection.Clear();
        }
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
        if (mouseDown == null || mouseUp == null || entities.Count == 0)
            return;

        Vector2 min = Vector2.Min(mouseDown.Value, mouseUp.Value);
        Vector2 max = Vector2.Max(mouseDown.Value, mouseUp.Value);
        mouseDown = null;
        mouseUp = null;

        Rect selectionRect = new Rect(
            min.x,
            Screen.height - max.y,
            max.x - min.x,
            max.y - min.y
        );

        List<Entity> inside = new List<Entity>();
        for (int i = 0; i < entities.Count; i++)
        {
            Entity entity = entities[i];
            Rect entityScreenRect = entity.GetScreenBoundsRect();
            if (entityScreenRect == null)
                continue;

            // Here we also allow inverse, meaning dragging direction does not matter.
            if (entityScreenRect.Overlaps(selectionRect, true))
                inside.Add(entity);
        }

        Select(inside, Input.GetKey(KeyCode.LeftShift));
    }

    /// <param name="keepCurrent"> Add to what is selected, instead of replacing it. </param>
    public void Select(IEnumerable<Entity> wanted, bool keepCurrent = false)
    {
        if (!keepCurrent)
        {
            deselect();
            selection.Clear();
        }

        foreach (Entity entity in wanted)
            if (entity.IsEnabled && !selection.Contains(entity))
                selection.Add(entity);

        select();
        playSelectionSound();
    }

    void playSelectionSound()
    {
        if (selection.Count == 0)
            return;

        bool isOnlyBuildings = selection.TrueForAll(
            entity => entity.IsBuilding
        );
        SoundPlayer.Play(
            isOnlyBuildings ? Sound.SelectBuilding : Sound.SelectUnits
        );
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
