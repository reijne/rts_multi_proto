using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Draws the units, the buildings and what the camera sees on the minimap.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class MinimapSymbols : MaskableGraphic
{
    [SerializeField]
    Minimap minimap;

    [SerializeField]
    Color playerColor = new Color(0.25f, 0.6f, 1f);

    [SerializeField]
    Color enemyColor = new Color(0.95f, 0.2f, 0.15f);

    [SerializeField]
    Color selectedColor = Color.white;

    [Tooltip("Units in a fight blink in this color.")]
    [SerializeField]
    Color fightingColor = new Color(1f, 0.85f, 0.2f);

    [SerializeField]
    float unitSize = 7f;

    [SerializeField]
    float buildingSize = 17f;

    [Tooltip("Places to capture, like the portal.")]
    [SerializeField]
    float capturePointSize = 15f;

    [Tooltip("What an arrow points at, on maps that explain something.")]
    [SerializeField]
    Color targetColor = new Color(1f, 0.8f, 0.25f);

    [SerializeField]
    float targetSize = 16f;

    [SerializeField]
    float lineWidth = 2f;

    const float edge = 1.5f;
    const float blinksPerSecond = 2f;
    const float targetsPerSecond = 0.9f;

    static readonly Color32 edgeColor = new Color32(15, 15, 20, 255);

    CapturePoint[] capturePoints = { };

    protected override void Start()
    {
        base.Start();
        capturePoints = FindObjectsByType<CapturePoint>(
            FindObjectsSortMode.None
        );
    }

    void Update()
    {
        // Everything moves, so draw it again.
        if (Application.isPlaying)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        if (!Application.isPlaying || EntityController.singleton == null)
            return;

        foreach (CapturePoint point in capturePoints)
            if (FogOfWar.IsExplored(point.transform.position))
                drawCapturePoint(mesh, point);

        foreach (Ruin ruin in Ruin.All)
            drawRuin(mesh, ruin);

        drawEntities(mesh, EnemyController.singleton.Enemies, enemyColor);
        drawEntities(mesh, EntityController.singleton.entities, playerColor);
        drawCamera(mesh, Camera.main);

        if (Pointer.singleton != null && Pointer.singleton.Target != null)
            drawTarget(mesh, Pointer.singleton.Target.Value);
    }

    /// <summary> Where the player has to go, with a line that closes in on it. </summary>
    void drawTarget(VertexHelper mesh, Vector3 target)
    {
        Vector2 spot = minimap.ToMinimap(target);
        float half =
            Mathf.Lerp(
                targetSize * 4f,
                targetSize,
                Mathf.Repeat(Time.unscaledTime * targetsPerSecond, 1f)
            ) / 2f;
        Vector2 up = Vector2.up * half;
        Vector2 right = Vector2.right * half;

        drawLine(mesh, spot + up, spot + right);
        drawLine(mesh, spot + right, spot - up);
        drawLine(mesh, spot - up, spot - right);
        drawLine(mesh, spot - right, spot + up);
        drawDiamond(mesh, spot, targetSize + 4f * edge, edgeColor);
        drawDiamond(mesh, spot, targetSize, targetColor);
    }

    void drawEntities(
        VertexHelper mesh,
        IReadOnlyList<Entity> entities,
        Color color
    )
    {
        bool isBlinking =
            Mathf.Repeat(Time.unscaledTime * blinksPerSecond, 1f) < 0.5f;

        foreach (Entity entity in entities)
        {
            if (entity.IsHidden)
                continue;

            Color shown = entity.IsSelected ? selectedColor : color;
            if (isBlinking && isInFight(entity))
                shown = fightingColor;

            Vector2 spot = minimap.ToMinimap(entity.transform.position);
            float size = entity.IsBuilding ? buildingSize : unitSize;

            drawSquare(mesh, spot, size + 2f * edge, edgeColor);
            drawSquare(mesh, spot, size, shown);
        }
    }

    static bool isInFight(Entity entity) =>
        entity.fighting != null && entity.fighting.IsFighting
        || entity.health != null && entity.health.IsUnderAttack;

    /// <summary> An outline around the ground that is on the screen. </summary>
    void drawCamera(VertexHelper mesh, Camera camera)
    {
        if (camera == null)
            return;

        Vector2 bottomLeft = getCorner(camera, 0f, 0f);
        Vector2 topLeft = getCorner(camera, 0f, 1f);
        Vector2 topRight = getCorner(camera, 1f, 1f);
        Vector2 bottomRight = getCorner(camera, 1f, 0f);

        drawLine(mesh, bottomLeft, topLeft);
        drawLine(mesh, topLeft, topRight);
        drawLine(mesh, topRight, bottomRight);
        drawLine(mesh, bottomRight, bottomLeft);
    }

    /// <summary> The ground in a corner of the screen, on the minimap. </summary>
    Vector2 getCorner(Camera camera, float x, float y)
    {
        Ray ray = camera.ViewportPointToRay(new Vector3(x, y));

        // Looking at the sky never reaches the ground.
        float down = Mathf.Max(0.05f, -ray.direction.y);
        return minimap.ToMinimap(
            ray.origin + ray.direction * (ray.origin.y / down)
        );
    }

    /// <summary> A building that is not there anymore, so only its edge. </summary>
    void drawRuin(VertexHelper mesh, Ruin ruin)
    {
        Vector2 spot = minimap.ToMinimap(ruin.transform.position);
        drawSquare(mesh, spot, buildingSize + 2f * edge, edgeColor);
        drawSquare(mesh, spot, buildingSize, playerColor);
        drawSquare(mesh, spot, buildingSize - 4f * edge, edgeColor);
    }

    void drawCapturePoint(VertexHelper mesh, CapturePoint point)
    {
        Vector2 spot = minimap.ToMinimap(point.transform.position);
        Color owner =
            point.Owner == EntityActor.player ? playerColor : enemyColor;

        drawDiamond(mesh, spot, capturePointSize + 4f * edge, edgeColor);
        drawDiamond(mesh, spot, capturePointSize, owner);
    }

    static void drawDiamond(
        VertexHelper mesh,
        Vector2 center,
        float size,
        Color32 color
    )
    {
        Vector2 right = Vector2.right * size / 2f;
        Vector2 up = Vector2.up * size / 2f;

        drawQuad(
            mesh,
            center - right,
            center + up,
            center + right,
            center - up,
            color
        );
    }

    static void drawSquare(
        VertexHelper mesh,
        Vector2 center,
        float size,
        Color32 color
    )
    {
        Vector2 right = Vector2.right * size / 2f;
        Vector2 up = Vector2.up * size / 2f;

        drawQuad(
            mesh,
            center - right - up,
            center - right + up,
            center + right + up,
            center + right - up,
            color
        );
    }

    void drawLine(VertexHelper mesh, Vector2 from, Vector2 to)
    {
        Vector2 along = (to - from).normalized * lineWidth / 2f;
        Vector2 side = Vector2.Perpendicular(along);

        // A little longer, to close the corners.
        from -= along;
        to += along;
        drawQuad(mesh, from - side, from + side, to + side, to - side, color);
    }

    static void drawQuad(
        VertexHelper mesh,
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d,
        Color32 color
    )
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector4.zero);
        mesh.AddVert(b, color, Vector4.zero);
        mesh.AddVert(c, color, Vector4.zero);
        mesh.AddVert(d, color, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
