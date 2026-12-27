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

    private new Camera camera;

    // The height we are zooming towards.
    private float targetHeight;

    public void Start()
    {
        if (Game.singleton.isMulti && !IsOwner)
        {
            // Make sure only the owning player uses the camera
            Destroy(gameObject);
            return;
        }

        // Get the camera that is a direct child of the CameraRig.
        camera = GetComponentInChildren<Camera>();
        camera.enabled = true;
        camera.tag = "MainCamera";

        targetHeight = transform.position.y;
    }

    void Update()
    {
        if (Game.singleton.isMulti && !IsOwner || camera == null)
            return;

        move();
        zoom();
    }

    // Movement on the plane of existence.
    void move()
    {
        Vector3 input = new Vector3(
            Input.GetAxis("Horizontal"),
            0,
            Input.GetAxis("Vertical")
        );

        float zoomMult = Mathf.Max(
            1,
            transform.position.y * zoomMovementSpeedMultiplier
        );

        transform.position += zoomMult * moveSpeed * Time.deltaTime * input;
    }

    void zoom()
    {
        // Zoom in and out using the mouse wheel, or touchpad.
        zoomBy(Input.mouseScrollDelta.y);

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
