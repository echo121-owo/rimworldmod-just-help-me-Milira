using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace JustHelpMeMilira;

internal sealed class AidRequest
{
    internal readonly Faction Faction;
    internal bool BudgetApplied;
    internal AidRequest(Faction faction) { Faction = faction; }
}

internal static class AidContext
{
    internal const string FactionDefName = "Milira_Faction";
    internal const string RaceDefName = "Milira_Race";
    [ThreadStatic] internal static AidRequest? Current;

    internal static bool Matches(PawnGroupMakerParms parms) =>
        Current != null && Current.Faction == parms.faction && parms.groupKind == PawnGroupKindDefOf.Combat;
}

// Scope only the synchronous vanilla comms-console call. Restore even when the game throws.
[HarmonyPatch(typeof(FactionDialogMaker), "CallForAid")]
internal static class CallForAidPatch
{
    [HarmonyPrefix]
    private static void Prefix(Faction faction, out AidRequest? __state)
    {
        __state = AidContext.Current;
        AidContext.Current = faction.def.defName == AidContext.FactionDefName ? new AidRequest(faction) : null;
    }

    [HarmonyFinalizer]
    private static Exception? Finalizer(Exception? __exception, AidRequest? __state)
    {
        AidContext.Current = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(IncidentWorker_RaidFriendly), "ResolveRaidPoints")]
internal static class AidPointsPatch
{
    [HarmonyPostfix]
    private static void Postfix(IncidentParms parms)
    {
        AidRequest? request = AidContext.Current;
        if (request == null || request.Faction != parms.faction || request.BudgetApplied) return;
        MiliraAidMod.Settings.Normalize();
        parms.points *= MiliraAidMod.Settings.AidMultiplier;
        request.BudgetApplied = true;
    }
}

// Keep the normal game PawnGenerator and its equipment, ideology, arrival and lord logic.
// Replace only the list of unit kinds selected for this scoped reinforcement call.
[HarmonyPatch(typeof(PawnGroupMakerUtility), nameof(PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints))]
internal static class AidSelectionPatch
{
    [HarmonyPrefix]
    private static bool Prefix(float pointsTotal, PawnGroupMakerParms groupParms,
        ref IEnumerable<PawnGenOptionWithXenotype> __result)
    {
        if (!AidContext.Matches(groupParms) || AidContext.Current?.BudgetApplied != true) return true;
        if (!float.IsFinite(pointsTotal) || pointsTotal <= 0f) return true;

        bool seeded = groupParms.seed.HasValue;
        if (seeded) Rand.PushState(groupParms.seed!.Value);
        try
        {
            List<PawnGenOption> humans = HumanOptions();
            List<PawnGenOption> mechs = MechOptions(groupParms.faction.def);
            if (mechs.Count == 0)
            {
                Log.Warning("[Just Help Me Milira] No Milian mech options found; using vanilla generation.");
                return true;
            }
            List<PawnGenOptionWithXenotype> plan = BudgetPlanner.Plan<PawnGenOptionWithXenotype>(pointsTotal,
                MiliraAidMod.Settings.MaxMilira, Pick, item => item.Cost);
            __result = plan;
            int humanCount = plan.Count(item => item.Option.kind.race.defName == AidContext.RaceDefName);
            Log.Message($"[Just Help Me Milira] Budget={pointsTotal:0.##}, spent={plan.Sum(item => item.Cost):0.##}, Milira={humanCount}, Milians={plan.Count - humanCount}.");
            return false;

            bool Pick(float remaining, List<PawnGenOptionWithXenotype> chosen, bool human,
                out PawnGenOptionWithXenotype result)
            {
                List<PawnGenOption> pool = human ? humans : mechs;
                // Override only the single-unit curve. Still enforce affordability, xenotypes,
                // isFighter, maxPerGroup and other normal PawnGenOptionValid checks.
                List<PawnGenOptionWithXenotype> valid = PawnGroupMakerUtility.GetOptions(
                    groupParms, groupParms.faction.def, pool, pointsTotal, remaining, remaining,
                    chosen, chosen.Any(item => item.Option.kind.factionLeader));
                return valid.TryRandomElementByWeight(item => item.SelectionWeight, out result);
            }
        }
        catch (Exception exception)
        {
            // Planning has not spawned anything yet, so falling back cannot duplicate units.
            Log.Error("[Just Help Me Milira] Selection failed; using vanilla generation. " + exception);
            return true;
        }
        finally
        {
            if (seeded) Rand.PopState();
        }
    }

    private static List<PawnGenOption> HumanOptions()
    {
        var options = new List<PawnGenOption>();
        foreach (string name in new[] { "Milira_YoungWarrior", "Milira_Valkyr", "Milira_Artemis" })
        {
            PawnKindDef? kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind?.race?.defName == AidContext.RaceDefName && kind.isFighter && kind.combatPower > 0f)
                options.Add(new PawnGenOption { kind = kind, selectionWeight = 1f });
        }
        return options;
    }

    private static List<PawnGenOption> MechOptions(FactionDef faction)
    {
        return faction.pawnGroupMakers
            .Where(group => group.kindDef == PawnGroupKindDefOf.Combat)
            .SelectMany(group => group.options)
            .Where(option => option.kind?.race?.race?.IsMechanoid == true
                && option.Cost > 0f && float.IsFinite(option.Cost)
                && option.selectionWeight > 0f && float.IsFinite(option.selectionWeight))
            .GroupBy(option => option.kind)
            .Select(group => new PawnGenOption { kind = group.Key, selectionWeight = group.Sum(option => option.selectionWeight) })
            .ToList();
    }
}
