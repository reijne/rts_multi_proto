using UnityEngine;

/// <summary>
///     All trees of the map, so that we hear the wind when we look at them.
/// </summary>
public class Woods : MonoBehaviour
{
    [Tooltip("With this many trees around us, the wind is at full volume.")]
    [SerializeField]
    int treesForFullVolume = 12;

    [Tooltip("How far around us we count them, in meters.")]
    [SerializeField]
    float range = 16f;

    Vector3[] trees;

    void Awake()
    {
        trees = new Vector3[transform.childCount];
        for (int i = 0; i < trees.Length; i++)
            trees[i] = transform.GetChild(i).position;
    }

    /// <summary> How many trees are around a spot, from 0 to 1. </summary>
    public float GetDensity(Vector3 spot)
    {
        int amount = 0;
        foreach (Vector3 tree in trees)
        {
            // Seen from above, so the height does not matter.
            var offset = new Vector2(tree.x - spot.x, tree.z - spot.z);
            if (offset.sqrMagnitude < range * range)
                amount++;
        }

        return Mathf.Clamp01(amount / (float)treesForFullVolume);
    }
}
