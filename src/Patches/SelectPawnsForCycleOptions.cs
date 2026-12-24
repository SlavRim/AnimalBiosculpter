using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.SelectPawnsForCycleOptions))]
public static class CompBiosculpterPod_SelectPawnsForCycleOptions_Patch
{
    // A short-circuit call (enabling the cycle button) is answered by vanilla from its cache while the
    // cache is fresh. That cache already holds our result, so the postfix must leave it alone.
    public static void Prefix(CompBiosculpterPod_Cycle cycle, bool shortCircuit, Dictionary<CompBiosculpterPod_Cycle, CacheAnyPawnEligibleCycle> ___cachedAnyPawnEligible, out bool __state)
    {
        __state = shortCircuit
            && ___cachedAnyPawnEligible.TryGetValue(cycle, out var cache)
            && Find.TickManager.TicksGame < cache.gameTime + 2f;
    }

    public static void Postfix(CompBiosculpterPod_Cycle cycle, ref List<FloatMenuOption> options, bool shortCircuit, Dictionary<CompBiosculpterPod_Cycle, CacheAnyPawnEligibleCycle> ___cachedAnyPawnEligible, Pawn? ___biotunedTo, CompBiosculpterPod __instance, ref bool __result, bool __state)
    {
        if (__state)
        {
            return;
        }

        if (___biotunedTo is not null)
        {
            // A pod biotuned to an animal only takes that animal: replace vanilla's own entry, which would
            // send the animal in by itself.
            if (___biotunedTo.RaceProps.Animal)
            {
                BiotunedAnimal(___biotunedTo, cycle, options, shortCircuit, ___cachedAnyPawnEligible[cycle], __instance, ref __result);
            }
            return;
        }

        if (shortCircuit && __result)
        {
            return;
        }

        var pawns = __instance.parent.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        if (!shortCircuit)
        {
            var animals = pawns.Where(pawn => pawn.RaceProps.Animal).ToList();
            var tooBig = animals.Where(animal => !AnimalPodUtility.IsPodAnimal(animal)).Select(animal => $"{animal} (body size {animal.BodySize:0.##})").ToList();
            Log.Message($"[{BuildMetadata.ModName}] Cycle menu for {cycle.Props.key}: {animals.Count - tooBig.Count} animal(s) fit the pod; left out as larger than body size {AnimalPodUtility.MaxBodySize}: {(tooBig.Count == 0 ? "none" : string.Join(", ", tooBig))}.");
        }

        foreach (var pawn in pawns)
        {
            if (!AnimalPodUtility.IsPodAnimal(pawn))
                continue;

            var selectResult = AnimalPodUtility.TryMakeCycleOption(__instance, pawn, cycle, out var option, full: !shortCircuit);
            if (selectResult && shortCircuit)
            {
                ___cachedAnyPawnEligible[cycle].anyEligible = true;
                __result = true;
                return;
            }
            options.Add(option);
        }
        var anyEligible = options.Count > 0;
        ___cachedAnyPawnEligible[cycle].anyEligible = anyEligible;
        __result = anyEligible;
    }

    private static void BiotunedAnimal(Pawn animal, CompBiosculpterPod_Cycle cycle, List<FloatMenuOption> options, bool shortCircuit, CacheAnyPawnEligibleCycle cache, CompBiosculpterPod pod, ref bool result)
    {
        options.Clear();
        var eligible = false;
        if (animal.Spawned && animal.Map == pod.parent.Map && AnimalPodUtility.IsPodAnimal(animal))
        {
            eligible = AnimalPodUtility.TryMakeCycleOption(pod, animal, cycle, out var option, full: !shortCircuit);
            if (!shortCircuit && option.action is null)
            {
                // The cycle button runs the only entry as soon as the pod is biotuned, so it must do something.
                var reason = option.Label;
                option.action = () => Messages.Message(reason, pod.parent, MessageTypeDefOf.RejectInput, historical: false);
            }
            options.Add(option);
        }

        cache.anyEligible = eligible;
        result = eligible;
    }
}
