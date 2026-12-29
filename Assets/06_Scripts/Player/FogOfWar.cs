using System;
using UnityEngine;

/// <summary>
///     Covers the parts of the map that none of our units or buildings can see.
///
///     Places we never saw are black. Places we saw before are dark, and show the
///     land and the buildings, but no enemy units. The sea around the map is
///     always clear, otherwise the map seems to float in nothing.
/// </summary>
public class FogOfWar : MonoBehaviour
{
    public static FogOfWar singleton { get; private set; }

    [Tooltip("Draws the fog over everything in the world.")]
    [SerializeField]
    Material material;

    [Range(0f, 1f)]
    [SerializeField]
    float unexploredDarkness = 1f;

    [Range(0f, 1f)]
    [SerializeField]
    float exploredDarkness = 0.55f;

    [Tooltip("Over how many meters the vision fades out.")]
    [SerializeField]
    float softEdge = 3f;

    [Tooltip("How far a captured portal sees, in meters.")]
    [SerializeField]
    float capturePointVision = 20f;

    [SerializeField]
    float secondsToFade = 0.4f;

    /// <summary> How dark every square meter is, in the alpha channel. </summary>
    public Texture2D Texture { get; private set; }

    const float secondsBetweenLooks = 0.2f;

    // One cell is one square meter, and the area is a square around the map.
    // All of these go from 0 to 1.
    int size;
    float[] visible;
    float[] explored;
    float[] wanted;
    float[] darkness;
    byte[] pixels;

    Vector2 corner;
    float nextLook;
    Mesh screen;
    MaterialPropertyBlock shaderValues;
    CapturePoint[] capturePoints;

    void Awake() => singleton = this;

    void Start()
    {
        Bounds map = GridPlane.singleton.Bounds;
        size = Mathf.CeilToInt(Mathf.Max(map.size.x, map.size.z));
        corner =
            new Vector2(map.center.x, map.center.z) - Vector2.one * size / 2f;

        visible = new float[size * size];
        explored = new float[size * size];
        wanted = new float[size * size];
        darkness = new float[size * size];
        pixels = new byte[size * size];
        Array.Fill(darkness, unexploredDarkness);
        Array.Fill(pixels, (byte)(unexploredDarkness * 255f));

        Texture = new Texture2D(size, size, TextureFormat.Alpha8, false)
        {
            name = "FogOfWar",
            wrapMode = TextureWrapMode.Clamp,
        };

        capturePoints = FindObjectsByType<CapturePoint>(
            FindObjectsSortMode.None
        );
        screen = makeScreenMesh();

        shaderValues = new MaterialPropertyBlock();
        shaderValues.SetTexture("_FogTexture", Texture);
        shaderValues.SetVector(
            "_FogArea",
            new Vector4(corner.x, corner.y, 1f / size, 0f)
        );
        shaderValues.SetVector(
            "_MapArea",
            new Vector4(map.min.x, map.min.z, map.max.x, map.max.z)
        );
    }

    void OnDestroy()
    {
        Destroy(Texture);
        Destroy(screen);
    }

    /// <summary> Whether we see this spot now. Always true without fog of war. </summary>
    public static bool IsVisible(Vector3 spot) =>
        singleton == null
        || !singleton.isActiveAndEnabled
        || singleton.get(singleton.visible, spot) > 0.3f;

    /// <summary> Whether we have ever seen this spot. </summary>
    public static bool IsExplored(Vector3 spot) =>
        singleton == null
        || !singleton.isActiveAndEnabled
        || singleton.get(singleton.explored, spot) > 0.3f;

    float get(float[] cells, Vector3 spot)
    {
        int x = Mathf.FloorToInt(spot.x - corner.x);
        int y = Mathf.FloorToInt(spot.z - corner.y);
        bool isInside = x >= 0 && y >= 0 && x < size && y < size;

        return cells != null && isInside ? cells[y * size + x] : 0f;
    }

    void LateUpdate()
    {
        if (Time.time >= nextLook)
        {
            nextLook = Time.time + secondsBetweenLooks;
            look();
        }

        hideEnemies();
        fade();
        draw();
    }

    /// <summary> Find out what our units and buildings can see. </summary>
    void look()
    {
        Array.Clear(visible, 0, visible.Length);

        foreach (Entity entity in EntityController.singleton.entities)
            reveal(entity.transform.position, entity.entityData.VisionRange);

        foreach (CapturePoint point in capturePoints)
            if (point.Owner == EntityActor.player)
                reveal(point.transform.position, capturePointVision);

        for (int i = 0; i < wanted.Length; i++)
        {
            float remembered =
                unexploredDarkness
                + (exploredDarkness - unexploredDarkness) * explored[i];
            wanted[i] = remembered * (1f - visible[i]);
        }
    }

    void reveal(Vector3 from, float range)
    {
        Vector2 center = new Vector2(from.x, from.z) - corner;

        int firstX = Mathf.Max(0, Mathf.FloorToInt(center.x - range));
        int lastX = Mathf.Min(size - 1, Mathf.CeilToInt(center.x + range));
        int firstY = Mathf.Max(0, Mathf.FloorToInt(center.y - range));
        int lastY = Mathf.Min(size - 1, Mathf.CeilToInt(center.y + range));

        for (int y = firstY; y <= lastY; y++)
        {
            for (int x = firstX; x <= lastX; x++)
            {
                float distance = Vector2.Distance(
                    center,
                    new Vector2(x + 0.5f, y + 0.5f)
                );
                float amount = Mathf.Clamp01((range - distance) / softEdge);

                int cell = y * size + x;
                if (amount <= visible[cell])
                    continue;

                visible[cell] = amount;
                explored[cell] = Mathf.Max(explored[cell], amount);
            }
        }
    }

    void hideEnemies()
    {
        foreach (Entity enemy in EnemyController.singleton.Enemies)
        {
            Vector3 spot = enemy.transform.position;

            // We remember where buildings are.
            enemy.IsHidden = enemy.IsBuilding
                ? !IsExplored(spot)
                : !IsVisible(spot);
        }
    }

    /// <summary> Slowly change to what we see now. </summary>
    void fade()
    {
        float step = Time.deltaTime / secondsToFade;
        bool isChanged = false;

        for (int i = 0; i < darkness.Length; i++)
        {
            float difference = wanted[i] - darkness[i];
            if (difference == 0f)
                continue;

            if (difference > step)
                difference = step;
            else if (difference < -step)
                difference = -step;

            darkness[i] += difference;
            pixels[i] = (byte)(darkness[i] * 255f);
            isChanged = true;
        }

        if (!isChanged)
            return;

        Texture.SetPixelData(pixels, 0);
        Texture.Apply(false);
    }

    /// <summary> Only in the camera of the player, not in the editor window. </summary>
    void draw()
    {
        var settings = new RenderParams(material)
        {
            camera = Camera.main,
            matProps = shaderValues,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
        };
        Graphics.RenderMesh(settings, screen, 0, Matrix4x4.identity);
    }

    /// <summary> A rectangle that the shader puts over the whole screen. </summary>
    static Mesh makeScreenMesh()
    {
        var mesh = new Mesh { name = "Screen" };
        mesh.SetVertices(
            new Vector3[] { new(-1, -1), new(-1, 1), new(1, 1), new(1, -1) }
        );
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        return mesh;
    }
}
