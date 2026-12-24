using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod))]
[HarmonyPatch(nameof(CompBiosculpterPod.CannotUseNowPawnCycleReason))]
[HarmonyPatch([typeof(Pawn), typeof(Pawn), typeof(CompBiosculpterPod_Cycle), typeof(bool)])]
internal static class CompBiosculpterPod_CannotUseNowPawnCycleReason_Patch
{
    static void Postfix(Pawn hauler, Pawn biosculptee, CompBiosculpterPod_Cycle cycle, bool checkIngredients, CompBiosculpterPod __instance, ref string __result)
    {
        if (cycle is not CompBiosculpterPod_PleasureCycle || biosculptee.needs.mood is not null) 
            return;
        __result = Translations.AnimalBiosculpterNoPleasureCycle.Translate();
    }
}