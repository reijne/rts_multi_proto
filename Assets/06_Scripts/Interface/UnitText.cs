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
        lines.AddRange(getStrength(prefab));

        string amount = together == 1 ? "One comes" : $"{together} come";
        lines.Add(
            $"<color={quiet}>{amount} out every {unit.Cooldown:0.#} seconds."
                + $" Shift trains {Spawning.ManyUnits}.</color>"
        );

        return string.Join("\n", lines);
    }

    static IEnumerable<string> getStrength(Entity unit)
    {
        float health = unit.GetComponent<Health>().healthData.Health;
        float speed = unit.GetComponent<Moving>().movingData.MovementSpeed;
        yield return $"Health {number(health)}   Speed {number(speed)}";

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
