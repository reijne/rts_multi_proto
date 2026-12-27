using UnityEngine;

/// <summary>
///     Makes a unit slow and blue for a while. Removes itself afterwards.
/// </summary>
public class Slowed : MonoBehaviour
{
    static readonly int baseColor = Shader.PropertyToID("_BaseColor");
    static readonly Color cold = new Color(0.35f, 0.7f, 1.5f);

    Entity entity;
    float until;

    public static void Apply(Entity entity, float speed, float seconds)
    {
        if (entity.IsBuilding)
            return;

        if (!entity.TryGetComponent(out Slowed slowed))
            slowed = entity.gameObject.AddComponent<Slowed>();

        slowed.until = Time.time + seconds;
        slowed.set(entity, speed);
    }

    void set(Entity entity, float speed)
    {
        this.entity = entity;
        entity.SpeedFactor = speed;

        if (entity.animator != null)
            entity.animator.speed = speed;

        tint(cold);
    }

    void tint(Color? color)
    {
        MaterialPropertyBlock values = null;
        if (color != null)
        {
            values = new MaterialPropertyBlock();
            values.SetColor(baseColor, color.Value);
        }

        foreach (var body in GetComponentsInChildren<SkinnedMeshRenderer>())
            body.SetPropertyBlock(values);
    }

    void Update()
    {
        if (Time.time < until && entity.IsEnabled)
            return;

        entity.SpeedFactor = 1f;
        if (entity.animator != null)
            entity.animator.speed = 1f;

        tint(null);
        Destroy(this);
    }
}
