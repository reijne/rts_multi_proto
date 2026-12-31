using UnityEngine;

/// <summary>
///     A crystal next to a magic gate, in the colour of whoever holds its
///     portal. A line of magic ties it to that portal, and brings it a new
///     colour.
/// </summary>
public class GateCrystal : MonoBehaviour
{
    [SerializeField]
    Renderer[] gems = { };

    [SerializeField]
    Light shine;

    [Tooltip(
        "Runs from the portal to this crystal. Not every crystal has one."
    )]
    [SerializeField]
    LineRenderer line;

    [Tooltip("How fast a new colour comes along the line.")]
    [SerializeField]
    float metersPerSecond = 45f;

    const float lineStrength = 1.3f;
    const float glowStrength = 0.9f;

    static readonly int colorProperty = Shader.PropertyToID("_BaseColor");
    static readonly int glowProperty = Shader.PropertyToID("_EmissionColor");
    static readonly int oldColorProperty = Shader.PropertyToID("_OldColor");
    static readonly int frontProperty = Shader.PropertyToID("_Front");
    static readonly int lengthProperty = Shader.PropertyToID("_Length");
    static readonly int strengthProperty = Shader.PropertyToID("_Strength");

    /// <summary> How long a new colour needs to get here. </summary>
    public float SecondsAway => line ? length / metersPerSecond : 0f;

    /// <summary> The colour of the crystal itself, not that of the line. </summary>
    public Color Color { get; private set; }

    Material gemMaterial;
    Material lineMaterial;
    Color newColor;
    float length;
    float front = 1f;

    void Awake()
    {
        // They change together.
        gemMaterial = new Material(gems[0].sharedMaterial);
        foreach (Renderer gem in gems)
            gem.sharedMaterial = gemMaterial;

        if (!line)
            return;

        lineMaterial = line.material;
        for (int i = 1; i < line.positionCount; i++)
            length += Vector3.Distance(
                line.GetPosition(i - 1),
                line.GetPosition(i)
            );
        lineMaterial.SetFloat(lengthProperty, length);
    }

    void OnDestroy()
    {
        Destroy(gemMaterial);
        Destroy(lineMaterial);
    }

    /// <summary> Has this colour from the start. </summary>
    public void Show(Color color)
    {
        newColor = color;
        paintGem();
        if (line)
            lineMaterial.SetColor(colorProperty, color * lineStrength);
    }

    /// <summary> Gets this colour as soon as it has come along the line. </summary>
    public void Change(Color color)
    {
        if (!line || !line.enabled)
        {
            Show(color);
            return;
        }

        lineMaterial.SetColor(oldColorProperty, newColor * lineStrength);
        lineMaterial.SetColor(colorProperty, color * lineStrength);
        newColor = color;
        setFront(0f);
    }

    /// <summary> 1 is a whole line, 0 is nothing anymore. </summary>
    public void FadeLine(float strength)
    {
        if (!line)
            return;

        line.enabled = strength > 0f;
        lineMaterial.SetFloat(strengthProperty, strength);
    }

    void Update()
    {
        if (front >= 1f)
            return;

        setFront(front + Time.deltaTime * metersPerSecond / length);
        if (front >= 1f)
            paintGem();
    }

    void setFront(float value)
    {
        front = Mathf.Clamp01(value);
        lineMaterial.SetFloat(frontProperty, front);
    }

    void paintGem()
    {
        Color = newColor;
        gemMaterial.SetColor(
            colorProperty,
            Color.Lerp(newColor, Color.white, 0.2f)
        );
        gemMaterial.SetColor(glowProperty, newColor * glowStrength);
        shine.color = newColor;
    }
}
