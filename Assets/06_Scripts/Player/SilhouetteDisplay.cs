using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Shows units in the color of their side while a building, a tree or a hill
///     is in front of them, so that we can still find them and select them.
/// </summary>
public class SilhouetteDisplay : MonoBehaviour
{
    public static SilhouetteDisplay singleton { get; private set; }

    [Tooltip("Keeps the color away from the parts that are not covered.")]
    [SerializeField]
    Material mask;

    [SerializeField]
    Material playerMaterial;

    [SerializeField]
    Material enemyMaterial;

    readonly List<Material> materials = new List<Material>();

    void Awake() => singleton = this;

    public void Add(Entity entity)
    {
        bool isPlayer = entity.entityData.Actor == EntityActor.player;

        foreach (Renderer body in getBodies(entity))
        {
            // More materials than the mesh has parts, so Unity draws the last
            // part once more with each of them.
            body.GetSharedMaterials(materials);
            materials.Add(mask);
            materials.Add(isPlayer ? playerMaterial : enemyMaterial);
            body.SetSharedMaterials(materials);
        }
    }

    public void Remove(Entity entity)
    {
        foreach (Renderer body in getBodies(entity))
        {
            body.GetSharedMaterials(materials);
            materials.RemoveAll(
                material =>
                    material == mask
                    || material == playerMaterial
                    || material == enemyMaterial
            );
            body.SetSharedMaterials(materials);
        }
    }

    /// <summary> What the unit is made of and carries, without its effects. </summary>
    static IEnumerable<Renderer> getBodies(Entity entity)
    {
        foreach (
            Renderer body in entity.GetComponentsInChildren<Renderer>(true)
        )
            if (body is SkinnedMeshRenderer || body is MeshRenderer)
                yield return body;
    }
}
