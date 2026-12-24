using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.SelectPawnsForCycleOptions))]
public static class CompBiosculpterPod_SelectPawnsForCycleOptions_Patch
{
    public static void Postfix(CompBiosculpterPod_Cycle cycle, ref List<FloatMenuOption> options, bool shortCircuit, Dictionary<CompBiosculpterPod_Cycle, CacheAnyPawnEligibleCycle> ___cachedAnyPawnEligible, Pawn? ___biotunedTo, CompBiosculpterPod __instance, ref bool __result)
    {
        var ticksGame = Find.TickManager.TicksGame;
        if (shortCircuit && ticksGame < ___cachedAnyPawnEligible[cycle].gameTime + 2f)
        {
            return;
        }

        if (___biotunedTo is null)
        {
            var pawns = __instance.parent.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            foreach (var pawn in pawns)
            {
                if (!pawn.RaceProps.Animal) 
                    continue;

                var select = AccessTools.Method(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.SelectPawnCycleOption),
                    [typeof(Pawn), typeof(CompBiosculpterPod_Cycle), typeof(FloatMenuOption).MakeByRefType()]);
                var selectParams = new object[] { pawn, cycle, null! };
                var selectResult = (bool)select.Invoke(__instance, selectParams)!;
                if (selectResult && shortCircuit)
                {
                    ___cachedAnyPawnEligible[cycle].anyEligible = true;
                    __result = true;
                    return;
                }
                options.Add((FloatMenuOption)selectParams[2]);
            }
        }
        var anyEligible = options.Count > 0;
        ___cachedAnyPawnEligible[cycle].anyEligible = anyEligible;
        __result = anyEligible;
    }
}