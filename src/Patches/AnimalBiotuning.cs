#if !RW_1_5_OR_GREATER

using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

// These patches make the biosculpter pod treat being biotuned to an animal
// the same as not being biotuned at all: animals don't benefit from
// biotuning, and shouldn't get the biotune gizmos or the biotuned tick
// behaviour. Only needed on Rimworld 1.4.
//
// Instead of transpiling the game's IL, the animal is hidden from the pod
// (biotunedTo = null) while the original code runs, then put back.
internal static class AnimalBiotuning
{
    internal static bool IsAnimalBiotune(CompBiosculpterPod pod) => pod.biotunedTo?.RaceProps.Animal is true;
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompTick))]
internal static class CompBiosculpterPod_CompTick_Patch
{
    static void Prefix(CompBiosculpterPod __instance, out Pawn? __state)
    {
        __state = null;
        if (!AnimalBiotuning.IsAnimalBiotune(__instance)) 
            return;
        __state = __instance.biotunedTo;
        __instance.biotunedTo = null;
    }

    // Finalizer, so the animal is restored even if the original throws.
    static void Finalizer(CompBiosculpterPod __instance, Pawn? __state)
    {
        if (__state is null)
            return;
        __instance.biotunedTo = __state;
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompGetGizmosExtra))]
internal static class CompBiosculpterPod_CompGetGizmosExtra_Patch
{
    static void Postfix(CompBiosculpterPod __instance, ref IEnumerable<Gizmo> __result)
    {
        __result = Hide(__instance, __result);
    }

    // The original is an iterator, so biotunedTo is read lazily on each
    // MoveNext: hide the animal around every step.
    private static IEnumerable<Gizmo> Hide(CompBiosculpterPod pod, IEnumerable<Gizmo> original)
    {
        using var enumerator = original.GetEnumerator();
        while (true)
        {
            var animal = AnimalBiotuning.IsAnimalBiotune(pod) ? pod.biotunedTo : null;
            if (animal is not null) pod.biotunedTo = null;
            bool hasNext;
            try
            {
                hasNext = enumerator.MoveNext();
            }
            finally
            {
                if (animal is not null) pod.biotunedTo = animal;
            }
            if (!hasNext) yield break;
            yield return enumerator.Current;
        }
    }
}

#endif
