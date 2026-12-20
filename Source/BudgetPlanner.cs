using System;
using System.Collections.Generic;

namespace JustHelpMeMilira;

internal delegate bool TryPickOption<T>(float remaining, List<T> chosen, bool human, out T result);

// Pure allocation logic: game-specific validity and random selection live in the adapter.
internal static class BudgetPlanner
{
    internal static List<T> Plan<T>(float budget, int humanLimit, TryPickOption<T> pick, Func<T, float> costOf)
    {
        if (!float.IsFinite(budget) || budget < 0f)
            throw new ArgumentOutOfRangeException(nameof(budget));
        var chosen = new List<T>();
        float remaining = budget;
        for (int count = 0; count < Math.Clamp(humanLimit, 0, 5); count++)
        {
            if (!pick(remaining, chosen, true, out T item)) break;
            Spend(item);
        }
        while (pick(remaining, chosen, false, out T item)) Spend(item);
        return chosen;

        void Spend(T item)
        {
            float cost = costOf(item);
            if (!float.IsFinite(cost) || cost <= 0f || cost > remaining)
                throw new InvalidOperationException("A selected unit has an invalid or unaffordable cost.");
            float next = remaining - cost;
            if (next >= remaining)
                throw new InvalidOperationException("The selected unit does not reduce the remaining budget.");
            chosen.Add(item);
            remaining = next;
        }
    }
}
