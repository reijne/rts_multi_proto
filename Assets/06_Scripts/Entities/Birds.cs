using UnityEngine;

/// <summary>
///     Now and then a few birds fly over the part of the map that the player
///     looks at.
/// </summary>
public class Birds : MonoBehaviour
{
    [Tooltip("Hidden until they fly.")]
    [SerializeField]
    Renderer[] birds = { };

    [SerializeField]
    float metersPerSecond = 7.5f;

    [Tooltip("Above the ground, but always well below the camera.")]
    [SerializeField]
    float height = 13f;

    [SerializeField]
    float secondsBeforeTheFirst = 8f;

    [SerializeField]
    float leastSecondsBetween = 20f;

    [SerializeField]
    float mostSecondsBetween = 45f;

    // They come and go outside of the screen.
    const float distance = 75f;

    // The camera looks from the south, so most of the time they cross the screen.
    const float mostDegreesFromSideways = 40f;
    const float mostMetersFromMiddle = 10f;
    const float mostOfCameraHeight = 0.45f;

    // In meters: how far they are from each other, and how far they drift.
    const float space = 2.6f;
    const float drift = 0.9f;

    // They flap a few times, and then they glide.
    const float flapHeight = 0.5f;
    const float glideHeight = 0.05f;
    const float secondsPerRest = 3.5f;

    static readonly int heightProperty = Shader.PropertyToID("_Height");
    static readonly int phaseProperty = Shader.PropertyToID("_Phase");

    /// <summary> Whether there are birds in the air now. </summary>
    public bool AreFlying { get; private set; } = false;

    Material[] materials;
    Vector3[] places;
    Vector3 start;
    Vector3 direction;
    int count;
    float flown;
    float nextFlight;

    void Start()
    {
        materials = new Material[birds.Length];
        places = new Vector3[birds.Length];
        for (int i = 0; i < birds.Length; i++)
        {
            // Everyone flaps at another moment.
            materials[i] = birds[i].material;
            materials[i].SetFloat(phaseProperty, i * 1.9f);
            birds[i].gameObject.SetActive(false);
        }

        nextFlight = Time.time + secondsBeforeTheFirst;
    }

    void OnDestroy()
    {
        foreach (Material material in materials)
            Destroy(material);
    }

    void Update()
    {
        if (AreFlying)
            fly();
        else if (Time.time >= nextFlight && CameraController.singleton != null)
            takeOff();
    }

    void takeOff()
    {
        CameraController camera = CameraController.singleton;
        float side = Random.value < 0.5f ? 90f : 270f;
        float turn = Random.Range(
            -mostDegreesFromSideways,
            mostDegreesFromSideways
        );
        direction = Quaternion.Euler(0f, side + turn, 0f) * Vector3.forward;

        Vector2 aside = Random.insideUnitCircle * mostMetersFromMiddle;
        Vector3 middle = camera.Focus + new Vector3(aside.x, 0f, aside.y);
        middle.y += Mathf.Min(
            height,
            (camera.transform.position.y - middle.y) * mostOfCameraHeight
        );
        start = middle - direction * distance;

        flown = 0f;
        count = Random.Range(3, birds.Length + 1);
        Quaternion rotation = Quaternion.LookRotation(direction);
        for (int i = 0; i < count; i++)
        {
            // The first one leads, the others follow on both sides of it.
            int row = (i + 1) / 2;
            float x = i % 2 == 0 ? row : -row;
            places[i] =
                rotation
                * new Vector3(
                    x * space + Random.Range(-0.6f, 0.6f),
                    Random.Range(-0.7f, 0.7f),
                    -row * space + Random.Range(-0.8f, 0.8f)
                );
            birds[i].transform.rotation = rotation;
            birds[i].gameObject.SetActive(true);
        }

        AreFlying = true;
        fly();
    }

    void fly()
    {
        flown += metersPerSecond * Time.deltaTime;
        if (flown > distance * 2f)
        {
            foreach (Renderer bird in birds)
                bird.gameObject.SetActive(false);
            AreFlying = false;
            nextFlight =
                Time.time
                + Random.Range(leastSecondsBetween, mostSecondsBetween);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            float wave = Mathf.Sin(Time.time * 0.6f + i * 2.1f);
            float rise = Mathf.Sin(Time.time * 0.9f + i * 1.3f);
            birds[i].transform.position =
                start
                + direction * flown
                + places[i]
                + new Vector3(0f, rise, wave) * drift;

            float effort = Mathf.Sin(
                Time.time * Mathf.PI * 2f / secondsPerRest + i * 0.8f
            );
            materials[i].SetFloat(
                heightProperty,
                Mathf.Lerp(
                    glideHeight,
                    flapHeight,
                    Mathf.InverseLerp(-0.4f, 0.1f, effort)
                )
            );
        }
    }
}
