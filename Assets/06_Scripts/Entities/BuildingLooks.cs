using UnityEngine;

/// <summary>
///     Copies how a building looks, without anything that makes it work. For
///     buildings that fall down, or that are not finished yet.
/// </summary>
public static class BuildingLooks
{
    /// <param name="building"> Does not have to be active. </param>
    /// <returns> A new object with all parts in it, below the parent. </returns>
    public static Transform Copy(Entity building, Transform parent)
    {
        Transform looks = new GameObject("Looks").transform;
        looks.SetParent(parent, false);

        foreach (
            MeshRenderer part in building.GetComponentsInChildren<MeshRenderer>(
                true
            )
        )
            if (part.enabled && isShown(part.transform, building.transform))
                copy(part, looks);

        return looks;
    }

    /// <summary> For example not the parts of a higher level. </summary>
    static bool isShown(Transform part, Transform building)
    {
        for (; part != building; part = part.parent)
            if (!part.gameObject.activeSelf)
                return false;

        return true;
    }

    static void copy(MeshRenderer part, Transform looks)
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
}
