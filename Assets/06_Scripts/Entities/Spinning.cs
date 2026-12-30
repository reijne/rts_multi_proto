using UnityEngine;

/// <summary> Turns slowly, and goes up and down a little. </summary>
public class Spinning : MonoBehaviour
{
    [Tooltip("In degrees per second.")]
    [SerializeField]
    float speed = 18f;

    [Tooltip("In meters.")]
    [SerializeField]
    float height = 0.25f;

    const float secondsPerWave = 5f;

    Vector3 start;

    void Awake() => start = transform.localPosition;

    void Update()
    {
        float wave = Mathf.Sin(Time.time * Mathf.PI * 2f / secondsPerWave);
        transform.localPosition =
            start
            + transform.parent.InverseTransformVector(
                Vector3.up * wave * height
            );
        transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
    }
}
