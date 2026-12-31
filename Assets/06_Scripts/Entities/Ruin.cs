using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     What is left of a building of the player. For gold it rises from the
///     ground again, as new: with full health, and at the first level.
/// </summary>
public class Ruin : MonoBehaviour
{
    static readonly List<Ruin> all = new List<Ruin>();

    /// <summary> Everything the player can rebuild now. </summary>
    public static IReadOnlyList<Ruin> All => all;

    public bool IsRebuilding { get; private set; } = false;

    /// <summary> How far it is, from 0 to 1. </summary>
    public float Progress => IsRebuilding ? passed / plan.Seconds : 0f;

    public int SecondsLeft => Mathf.CeilToInt(plan.Seconds - passed);
    public int Seconds => Mathf.RoundToInt(plan.Seconds);
    public int Cost => plan.Cost;
    public EntityData Type => building.entityData;

    /// <summary> Above the building, also while it still rises. </summary>
    public Vector3 Top =>
        transform.position
        + Vector3.up * (height * Mathf.Lerp(lowestTop, 1f, Progress));

    /// <summary> The building has to fall down first. </summary>
    public bool IsReady => falling.IsDown;

    // Above the rubble when it starts, as a part of the height.
    const float lowestTop = 0.35f;

    FallingBuilding falling;
    Transform parent;

    // A copy that waits until it is finished, with everything that this map
    // changed about it.
    Entity building;
    Rebuilding plan;
    float height;

    Transform looks;
    float passed;

    /// <param name="falling"> What we see of the building now. </param>
    public static void Leave(Entity building, FallingBuilding falling) =>
        falling.gameObject.AddComponent<Ruin>().take(building, falling);

    void take(Entity original, FallingBuilding falling)
    {
        this.falling = falling;
        parent = original.transform.parent;
        height = original.height;

        // Nothing in there starts, because the object around it is not active.
        var storage = new GameObject("Storage");
        storage.SetActive(false);
        storage.transform.SetParent(transform, false);
        building = Instantiate(
            original,
            original.transform.position,
            original.transform.rotation,
            storage.transform
        );
        building.name = original.name;
        building.GetComponent<Spawning>().ShowLevel();
        plan = building.GetComponent<Rebuilding>();
    }

    void OnEnable() => all.Add(this);

    void OnDisable() => all.Remove(this);

    /// <summary> Pay for it, and start. </summary>
    public void Rebuild()
    {
        if (IsRebuilding || !IsReady)
            return;

        if (!ResourceController.singleton.TrySpendGold(plan.Cost))
        {
            ResourceController.singleton.Refuse();
            return;
        }

        IsRebuilding = true;
        passed = 0f;
        looks = BuildingLooks.Copy(building, transform);
        rise();
        SoundPlayer.Play(Sound.Train);
    }

    /// <summary> Stop, and give the gold back. </summary>
    public void Cancel()
    {
        if (!IsRebuilding)
            return;

        IsRebuilding = false;
        Destroy(looks.gameObject);
        ResourceController.singleton.GiveBack(plan.Cost);
        SoundPlayer.Play(Sound.Click);
    }

    void Update()
    {
        if (!IsRebuilding || Match.singleton.IsOver)
            return;

        passed += Time.deltaTime;
        if (passed >= plan.Seconds)
            finish();
        else
            rise();
    }

    void rise() => looks.localPosition = (Progress - 1f) * height * Vector3.up;

    void finish()
    {
        IsRebuilding = false;
        building.transform.SetParent(parent, true);

        Vector3 middle =
            building.transform.position + Vector3.up * (height / 2f);
        if (plan.EffectPrefab != null)
            Instantiate(plan.EffectPrefab, middle, Quaternion.identity);
        SoundPlayer.Play(Sound.Upgrade);
        Announcement.Show(
            $"Your {Type.DisplayName.ToLower()} stands again!",
            News.Good
        );

        Destroy(gameObject);
    }
}
