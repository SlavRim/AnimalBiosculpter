using HarmonyLib;

namespace AnimalBiosculpter.Patches;

public static class HarmonyPatcher
{
    public static readonly Harmony Harmony = new(BuildMetadata.PackageId);

    public static void Apply() => Harmony.PatchAll(typeof(HarmonyPatcher).Assembly);
}
