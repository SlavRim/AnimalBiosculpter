using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

// Vanilla reports missing cycle ingredients with a message that says nothing about why. This only logs
// the reason, for colonists as well as animals, and changes nothing.
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.PrepareCycleJob))]
public static class CompBiosculpterPod_PrepareCycleJob_Patch
{
    public static void Prefix(Pawn hauler, Pawn biosculptee, CompBiosculpterPod_Cycle cycle, CompBiosculpterPod __instance)
    {
        Log.Message($"[{BuildMetadata.ModName}] Ordering {hauler} to put {biosculptee} in {__instance.parent} for {cycle.Props.key}.");
        var reason = AnimalPodUtility.ExplainMissingIngredients("Cannot find cycle ingredients.", __instance, biosculptee, cycle, hauler);
        if (reason != "Cannot find cycle ingredients.")
        {
            Log.Warning($"[{BuildMetadata.ModName}] {reason}");
        }
    }
}
