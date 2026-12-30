using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
///     Counts what happens during a match, for the numbers at the end.
/// </summary>
public class MatchStats
{
    /// <summary> How things were at one moment of the match. </summary>
    public readonly struct Moment
    {
        public readonly float Seconds;
        public readonly int Army;
        public readonly int Enemies;
        public readonly int Gold;

        public Moment(float seconds, int army, int enemies, int gold)
        {
            Seconds = seconds;
            Army = army;
            Enemies = enemies;
            Gold = gold;
        }
    }

    public int UnitsLost { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;
    public int UnitsTrained { get; private set; } = 0;
    public float DamageDone { get; private set; } = 0f;
    public float DamageTaken { get; private set; } = 0f;
    public float Healed { get; private set; } = 0f;

    /// <summary> The most units the player had at the same time. </summary>
    public int BiggestArmy { get; private set; } = 0;

    /// <summary> The unit that beat the most enemies, or nothing. </summary>
    public string BravestName { get; private set; } = null;
    public int BravestCount { get; private set; } = 0;

    /// <summary> From the start of the match until now. </summary>
    public IReadOnlyList<Moment> Moments => moments;

    readonly List<Moment> moments = new List<Moment>();
    readonly Dictionary<Entity, int> beatenBy = new Dictionary<Entity, int>();

    // A long match remembers fewer moments of every minute.
    const int maximumMoments = 240;
    float secondsBetweenMoments = 1f;

    /// <summary> Remember how things are now, once in a while. </summary>
    public void Update(float seconds)
    {
        if (
            moments.Count > 0
            && seconds < moments[^1].Seconds + secondsBetweenMoments
        )
            return;

        Remember(seconds);
        if (moments.Count < maximumMoments)
            return;

        for (int i = moments.Count - 1; i > 0; i -= 2)
            moments.RemoveAt(i);
        secondsBetweenMoments *= 2f;
    }

    /// <summary> Remember how things are now. </summary>
    public void Remember(float seconds)
    {
        int army = countUnits(EntityController.singleton.entities);
        BiggestArmy = Mathf.Max(BiggestArmy, army);
        moments.Add(
            new Moment(
                seconds,
                army,
                countUnits(EnemyController.singleton.Enemies),
                ResourceController.singleton.GoldEarned
            )
        );
    }

    static int countUnits(IEnumerable<Entity> entities) =>
        entities.Count(entity => entity != null && !entity.IsBuilding);

    public void CountDeath(Entity unit)
    {
        if (unit.entityData.Actor == EntityActor.player)
            UnitsLost++;
        else
            EnemiesDefeated++;
    }

    public void CountTrained() => UnitsTrained++;

    public void CountHealing(float amount) => Healed += amount;

    /// <param name="damage"> Only what the target had left to lose. </param>
    /// <param name="attacker"> Can be nothing. </param>
    public void CountHit(Entity target, float damage, Entity attacker)
    {
        if (target.entityData.Actor == EntityActor.player)
        {
            DamageTaken += damage;
            return;
        }

        DamageDone += damage;
        if (attacker != null && !target.IsBuilding && !target.IsEnabled)
            countBeaten(attacker);
    }

    void countBeaten(Entity attacker)
    {
        beatenBy.TryGetValue(attacker, out int count);
        beatenBy[attacker] = ++count;
        if (count <= BravestCount)
            return;

        BravestCount = count;
        BravestName = attacker.entityData.DisplayName;
    }
}
