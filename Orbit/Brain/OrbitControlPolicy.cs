using System;

namespace Orbit.Brain;

internal static class OrbitControlPolicy
{
    internal static bool IsSainLayer(string name) => name?.StartsWith("SAIN : ", StringComparison.Ordinal) == true;

    internal static bool IsCombatLayer(bool sainLoaded, string name, int priority, bool hasEnemy)
        => sainLoaded ? name is "SAIN : Combat Layer" or "SAIN : Squad Layer" : priority >= 40 && hasEnemy;

    internal static bool CombatBlocksPatrolPoll(bool combat, int selectedPriority, int patrolPriority)
        => combat && selectedPriority <= patrolPriority;

    // A wound / available medical item is a need, not an operation in progress.
    // A patrol keeps its route during its own treatment. Other controllers retain their medical hands.
    internal static bool CanTakeControl(bool dormant, bool sainCombat, bool underFire,
        float secondsSinceCombat, bool medicineUsing, bool medicalHands, bool cometLoaded = false, bool patrolTreatment = false)
        // BigBrain has already polled higher-priority combat layers this tick. Last tick's owner
        // and sticky under-fire memory must not strand the bot after all of them declined.
        => dormant || ((patrolTreatment || !medicineUsing && !medicalHands)
            && (cometLoaded || (!sainCombat && !underFire && secondsSinceCombat >= 15f)));
}

// Native danger layers may briefly return false between two avoidance actions.
// A quiet window prevents ORBIT from restarting the interrupted loot path in
// every gap. The native layer remains free to act throughout this window.
internal sealed class NativeDangerGrace
{
    private float last = float.NegativeInfinity;
    internal void Observe(float now) { last = now; }
    internal bool Blocks(float now) => now >= last && now - last < 3f;
}
