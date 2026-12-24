#if RW_1_5_OR_GREATER

using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CycleCompleted))]
public static class CompBiosculpterPod_CycleCompleted_Patch
{
    public static void Prefix(ref int ___tickEntered, CompBiosculpterPod __instance)
    {
        var occupant = __instance.Occupant;
        if (occupant is not null && occupant.RaceProps.Animal)
        {
            // The OG CompBiosculpterPod.CycleCompleted() will try to access
            // the occupant's drug policy if tickEntered is greater than
            // zero, regardless of whether there even is an occupant, which
            // throws an exception for animals. So we just set tickEntered
            // to 0 to bypass this.
            ___tickEntered = 0;
        }
    }
}

#endif
