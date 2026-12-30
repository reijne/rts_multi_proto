using UnityEngine;

/// <summary>
///     What you see of a building that is destroyed: it shakes, falls down in a
///     cloud of dust, and leaves some rubble behind.
///
///     Only to look at, for the match the building is already gone.
/// </summary>
public class FallingBuilding : MonoBehaviour
{
    [Tooltip(
        "Stays behind. Hidden until the crash, so it appears in the middle of the dust."
    )]
    [SerializeField]
    GameObject rubble;

    [Tooltip("The sound starts with creaking wood, and the crash comes then.")]
    [SerializeField]
    float secondsToShake = 2f;

    [SerializeField]
    float secondsToFall = 1.1f;

    [Tooltip("How much the camera shakes at the crash, in meters.")]
    [SerializeField]
    float cameraShake = 0.5f;

    // How far it moves before the crash, in meters and degrees.
    const float shaking = 0.07f;
    const float shakesPerSecond = 14f;
    const float sinking = 0.5f;
    const float leaning = 2.5f;
    const float leaningAtTheEnd = 11f;

    Transform looks;
    Vector3 leaningAxis;
    float height;
    float passed = 0f;

    /// <summary> Look like this building from now on. </summary>
    public void Take(Entity building)
    {
        looks = new GameObject("Looks").transform;
        looks.SetParent(transform, false);
        height = building.height;

        // It leans to any side.
        Vector2 side = Random.insideUnitCircle.normalized;
        leaningAxis = new Vector3(side.x, 0f, side.y);

        foreach (
            MeshRenderer part in building.GetComponentsInChildren<MeshRenderer>()
        )
            if (part.enabled)
                copy(part);
    }

    void copy(MeshRenderer part)
    {
        var shape = new GameObject(
            part.name,
            typeof(MeshFilter),
            typeof(MeshRenderer)
        );
        shape.layer = part.gameObject.layer;
        shape.transform.SetPositionAndRotation(
            part.transform.position,
            part.transform.rotation
        );
        shape.transform.localScale = part.transform.lossyScale;
        shape.transform.SetParent(looks, true);

        shape.GetComponent<MeshFilter>().sharedMesh =
            part.GetComponent<MeshFilter>().sharedMesh;
        shape.GetComponent<MeshRenderer>().sharedMaterials =
            part.sharedMaterials;
    }

    void Update()
    {
        if (looks == null)
            return;

        passed += Time.deltaTime;
        float falling = (passed - secondsToShake) / secondsToFall;
        if (falling >= 1f)
        {
            Destroy(looks.gameObject);
            looks = null;
            return;
        }

        if (falling > 0f && !rubble.activeSelf)
            crash();

        // Faster and faster, like everything that falls.
        float shakingPart = Mathf.Clamp01(passed / secondsToShake);
        float fallen = Mathf.Max(0f, falling);
        fallen *= fallen;

        looks.localPosition =
            getShake(shakingPart)
            + Vector3.down
                * Mathf.Lerp(sinking * shakingPart, height * 1.3f, fallen);
        looks.localRotation = Quaternion.AngleAxis(
            Mathf.Lerp(leaning * shakingPart, leaningAtTheEnd, fallen),
            leaningAxis
        );
    }

    Vector3 getShake(float strength)
    {
        float time = passed * shakesPerSecond;
        return new Vector3(
                Mathf.PerlinNoise(time, 0f) - 0.5f,
                0f,
                Mathf.PerlinNoise(0f, time) - 0.5f
            ) * (2f * shaking * strength);
    }

    void crash()
    {
        rubble.SetActive(true);
        if (FogOfWar.IsVisible(transform.position))
            CameraController.singleton.Shake(cameraShake, transform.position);
    }
}
