using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Describes a unit in words and numbers, for the player.
/// </summary>
public static class UnitText
{
    const string gold = "#FFD24A";
    const string quiet = "#B9BEC8";

    public static string Gold(int amount) =>
        $"<color={gold}>{amount} gold</color>";

    /// <param name="together"> How many come out of the building at once. </param>
    public static string Describe(SpawningData unit, int together)
    {
        Entity prefab = unit.EntityPrefab.GetComponent<Entity>();
        var lines = new List<string>
        {
            Gold(unit.UnitCost),
            unit.UnitData.Description,
            "",
        };
        float health = prefab.GetComponent<Health>().healthData.Health;
        lines.Add($"Health {number(health)}   {describeSpeed(prefab)}");
        lines.AddRange(getSkills(prefab));

        string amount = together == 1 ? "One comes" : $"{together} come";
        lines.Add(
            $"<color={quiet}>{amount} out every {unit.Cooldown:0.#} seconds."
                + $" Shift trains {Spawning.ManyUnits},"
                + " a right-click takes one back.</color>"
        );

        return string.Join("\n", lines);
    }

    /// <summary> What a unit on the map can do. </summary>
    public static string Describe(Entity unit) =>
        string.Join("\n", getSkills(unit)) + $"\n{describeSpeed(unit)}";

    static string describeSpeed(Entity unit) =>
        $"Speed {number(unit.GetComponent<Moving>().movingData.MovementSpeed)}";

    static IEnumerable<string> getSkills(Entity unit)
    {
        if (unit.TryGetComponent(out Fighting fighting))
        {
            FightingData data = fighting.fightingData;
            yield return $"Damage {number(data.Damage)} every {number(data.Cooldown)} s"
                + $"   Reach {number(data.Ranges.attack)} m";
        }

        if (unit.TryGetComponent(out Healing healing))
        {
            HealingData data = healing.healingData;
            yield return $"Heals {number(data.Amount)} every {number(data.Cooldown)} s"
                + $"   Reach {number(data.Range)} m";
        }
    }

    static string number(float value) => $"<b>{value:0.#}</b>";
}
