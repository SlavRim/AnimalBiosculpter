using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Building_GrowthVat), nameof(Building_GrowthVat.CanAcceptPawn))]
public static class Building_GrowthVat_CanAcceptPawn_Patch
{
    public static void Postfix(Pawn pawn, Building_GrowthVat __instance, ref AcceptanceReport __result)
    {
        if (!__result.Accepted && __result.Reason == "" && pawn.RaceProps.Animal && pawn.HomeFaction == Faction.OfPlayer)
        {
            if (pawn.ageTracker.Adult)
            {
                __result = Translations.TooOld.Translate(pawn.Named("PAWN"), pawn.ageTracker.AdultMinAge.Named("AGEYEARS"));
            }
            else
            {
                __result = true;
            }
        }
    }
}