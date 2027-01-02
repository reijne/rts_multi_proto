using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CameraController : NetworkBehaviour
{
    public float moveSpeed = 10f;

    [Tooltip(
        "How much closer or further one scroll step goes. 1.22 covers the whole range in 12 steps."
    )]
    public float zoomPerStep = 1.22f;

    [Tooltip("How quickly the camera glides to the new height.")]
    public float zoomGlide = 12f;

    public float minY = 1f;
    public float maxY = 100f;
    public float zoomMovementSpeedMultiplier = 0.1f;

    [Tooltip("Also move when the cursor is at the edge of the screen.")]
    public bool moveAtScreenEdge = true;

    [Tooltip("How close to the edge that is, in pixels.")]
    public float screenEdgeSize = 12f;

    [Tooltip(
        "How far the middle of the screen stays from the edge of the map, for every meter the camera is up."
    )]
    public float mapMarginPerHeight = 0.6f;

    public static CameraController singleton { get; private set; }

    private new Camera camera;

    // The height we are zooming towards.
    private float targetHeight;

    // Where the camera goes by itself, at the end of the match.
    private Vector3? spotToShow = null;

    // How much the camera shakes now, in meters, and where it belongs.
    private float shake = 0f;
    private Vector3 restPosition;

    // How quickly it goes there.
    private const float showGlide = 3f;

    // Which way the keys move us, and how soon that is at full speed.
    private Vector2 keyInput = Vector2.zero;
    private const float secondsToFullSpeed = 0.33f;

    private const float secondsToShake = 0.6f;
    private const float strongestShake = 0.8f;
    private const float shakeDistance = 45f;

    public void Start()
    {
        if (Game.singleton.isMulti && !IsOwner)
        {
            // Make sure only the owning player uses the camera
            Destroy(gameObject);
            return;
        }

        singleton = this;

        // Get the camera that is a direct child of the CameraRig.
        camera = GetComponentInChildren<Camera>();
        camera.enabled = true;
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<WorldButtonRaycaster>();

        targetHeight = transform.position.y;
        restPosition = camera.transform.localPosition;
    }

    void Update()
    {
        if (Game.singleton.isMulti && !IsOwner || camera == null)
            return;

        if (PauseMenu.IsOpen)
            return;

        camera.transform.localPosition = restPosition;
        if (spotToShow.HasValue)
            glideTo(spotToShow.Value);
        else
        {
            move();
            zoomBy(Input.mouseScrollDelta.y);
        }
        glideToHeight();
        stayInsideMap();
        applyShake();
    }

    /// <summary> Shake because of something big, less when it is far away. </summary>
    /// <param name="strength"> In meters, when it is in the middle of the screen. </param>
    public void Shake(float strength, Vector3 spot)
    {
        float distance = Vector3.Distance(spot, Focus);
        float near = Mathf.InverseLerp(shakeDistance, 0f, distance);
        shake = Mathf.Min(Mathf.Max(shake, strength * near), strongestShake);
    }

    void applyShake()
    {
        if (shake <= 0.01f || !GameSettings.IsScreenShakeOn)
            return;

        camera.transform.localPosition += Random.insideUnitSphere * shake;
        shake *= Mathf.Exp(-4f / secondsToShake * Time.deltaTime);
    }

    /// <summary> The spot on the map that the player looks at. </summary>
    public Vector3 Focus => getMiddleOfScreen();

    /// <summary> Bring a spot on the map to the middle of the screen. </summary>
    public void LookAt(Vector3 spot)
    {
        Vector3 offset = spot - getMiddleOfScreen();
        offset.y = 0;

        transform.position += offset;
        stayInsideMap();
    }

    /// <summary>
    ///     Glide to a spot and stay there, whatever the player does.
    /// </summary>
    /// <param name="height"> Come down to this, when the camera is higher. </param>
    public void Show(Vector3 spot, float height)
    {
        spotToShow = spot;
        targetHeight = Mathf.Min(targetHeight, height);
    }

    // At the same speed, also when the time goes slower.
    void glideTo(Vector3 spot)
    {
        Vector3 offset = spot - getMiddleOfScreen();
        offset.y = 0f;
        transform.position +=
            offset * (1f - Mathf.Exp(-showGlide * Time.unscaledDeltaTime));
    }

    /// <summary> Bring a group to the middle of the screen. </summary>
    public void LookAt(IReadOnlyList<Entity> group)
    {
        if (group.Count == 0)
            return;

        Vector3 middle = Vector3.zero;
        foreach (Entity entity in group)
            middle += entity.transform.position / group.Count;

        // There may be nobody in the middle of a group that is split up.
        Entity closest = group[0];
        foreach (Entity entity in group)
            if (
                Vector3.Distance(entity.transform.position, middle)
                < Vector3.Distance(closest.transform.position, middle)
            )
                closest = entity;

        LookAt(closest.transform.position);
    }

    /// <summary> The spot on the ground that is in the middle of the screen. </summary>
    Vector3 getMiddleOfScreen()
    {
        Transform view = camera.transform;
        return view.position
            + view.forward * (view.position.y / -view.forward.y);
    }

    void stayInsideMap()
    {
        Bounds map = GridPlane.singleton.Bounds;
        float margin = mapMarginPerHeight * transform.position.y;

        Vector3 middle = getMiddleOfScreen();
        Vector3 inside = new Vector3(
            Mathf.Clamp(middle.x, map.min.x + margin, map.max.x - margin),
            middle.y,
            Mathf.Clamp(middle.z, map.min.z + margin, map.max.z - margin)
        );

        transform.position += inside - middle;
    }

    // Movement on the plane of existence.
    void move()
    {
        Vector2 wanted = GameKeys.GetCameraDirection();
        keyInput.x = speedUp(keyInput.x, wanted.x);
        keyInput.y = speedUp(keyInput.y, wanted.y);

        Vector3 input = new Vector3(keyInput.x, 0, keyInput.y);
        input = Vector3.ClampMagnitude(
            input + getScreenEdgeInput(Input.mousePosition),
            1f
        );

        float zoomMult = Mathf.Max(
            1,
            transform.position.y * zoomMovementSpeedMultiplier
        );

        transform.position +=
            zoomMult
            * moveSpeed
            * GameSettings.CameraSpeed
            * Time.deltaTime
            * input;
    }

    /// <summary> Starts and stops in a moment, and turns around at once. </summary>
    static float speedUp(float current, float wanted) =>
        Mathf.MoveTowards(
            current * wanted < 0f ? 0f : current,
            wanted,
            Time.deltaTime / secondsToFullSpeed
        );

    /// <summary> Which way to move, for a cursor at the edge of the screen. </summary>
    Vector3 getScreenEdgeInput(Vector2 cursor)
    {
        bool isOutside =
            cursor.x < 0
            || cursor.y < 0
            || cursor.x > Screen.width
            || cursor.y > Screen.height
            || Game.IsInBrowser && !BrowserPage.HasCursor;

        // Stay where we are while the player drags a box around units.
        if (
            !moveAtScreenEdge
            || !GameSettings.IsScreenEdgeOn
            || !Application.isFocused
            || isOutside
            || Input.GetMouseButton(0)
        )
            return Vector3.zero;

        return new Vector3(
            getEdgeDirection(cursor.x, Screen.width),
            0,
            getEdgeDirection(cursor.y, Screen.height)
        );
    }

    float getEdgeDirection(float position, float length)
    {
        if (position <= screenEdgeSize)
            return -1f;

        return position >= length - screenEdgeSize ? 1f : 0f;
    }

    void glideToHeight()
    {
        Vector3 pos = transform.position;
        pos.y = Mathf.Lerp(
            pos.y,
            targetHeight,
            1f - Mathf.Exp(-zoomGlide * Time.deltaTime)
        );
        transform.position = pos;
    }

    /// <summary> Zoom in (positive) or out (negative) by a number of scroll steps. </summary>
    void zoomBy(float steps)
    {
        // The scroll value is already the amount scrolled since the last frame,
        // so do not multiply it by the frame time.

        // TODO: Dynamically determine the min and max y based on the
        // current floor height
        targetHeight = Mathf.Clamp(
            targetHeight / Mathf.Pow(zoomPerStep, steps),
            minY,
            maxY
        );
    }
}
