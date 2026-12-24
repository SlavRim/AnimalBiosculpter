#if RW_1_6_OR_GREATER

using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

// Mirrors the vanilla logic for carrying downed colonists to a
// biosculpter pod, but for colony animals.
public static class CarryToBiosculpterUtility
{
    public static bool IsCarriableAnimal(Pawn pawn)
    {
        return pawn.RaceProps.Animal && pawn.Faction == Faction.OfPlayer && pawn.Downed;
    }

    public static IEnumerable<FloatMenuOption> CarryOptions(Pawn hauler, Pawn clickedPawn)
    {
        if (!hauler.CanReserveAndReach(clickedPawn, PathEndMode.OnCell, Danger.Deadly, 1, -1, null, ignoreOtherReservations: true))
        {
            yield break;
        }
        var thing = CompBiosculpterPod.FindPodFor(hauler, clickedPawn, biotuned: true) ?? CompBiosculpterPod.FindPodFor(hauler, clickedPawn, biotuned: false);
        if (thing is null)
        {
            yield break;
        }
        var podComp = thing.TryGetComp<CompBiosculpterPod>();
        if (podComp is null)
        {
            yield break;
        }
        foreach (var cycle in podComp.AvailableCycles)
        {
            var cycle1 = cycle;
            var label = Translations.CarryToBiosculpterPod.Translate(clickedPawn.Named("PAWN"), cycle1.Props.label.Named("CYCLE"));

            if (clickedPawn.IsQuestLodger())
            {
                yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label + " (" + Translations.CryptosleepCasketGuestsNotAllowed.Translate() + ")", null, MenuOptionPriority.Default, null, clickedPawn), hauler, clickedPawn);
                yield break;
            }

            if (clickedPawn.GetExtraHostFaction() is not null)
            {
                yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label + " (" + Translations.CryptosleepCasketGuestPrisonersNotAllowed.Translate() + ")", null, MenuOptionPriority.Default, null, clickedPawn), hauler, clickedPawn);
                yield break;
            }

            var reason = podComp.CannotUseNowCycleReason(cycle1) ?? podComp.CannotUseNowPawnCycleReason(hauler, clickedPawn, cycle1);
            if (reason is not null)
            {
                yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(Translations.BiosculpterCannotStartCycle.Translate(cycle1.Props.label) + ": " + reason.CapitalizeFirst(), null, MenuOptionPriority.Default, null, clickedPawn), hauler, clickedPawn);
                yield break;
            }

            void action()
            {
                if (!podComp.CanAcceptOnceCycleChosen(clickedPawn))
                {
                    Messages.Message(Translations.CannotCarryToBiosculpterPod.Translate() + ": " + Translations.NoBiosculpterPod.Translate(), clickedPawn, MessageTypeDefOf.RejectInput, historical: false);
                }
                else
                {
                    podComp.PrepareCycleJob(hauler, clickedPawn, cycle1, JobMaker.MakeJob(JobDefOf.CarryToBiosculpterPod, clickedPawn, LocalTargetInfo.Invalid, podComp.parent));
                }
            }

            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, action, MenuOptionPriority.Default, null, clickedPawn), hauler, clickedPawn);
        }
    }
}

// In Rimworld 1.6 and later, the carry option is added by
// FloatMenuOptionProvider_CarryToBiosculpterPod, which skips pawns that
// are neither colonists nor prisoners. Append equivalent options for
// colony animals.
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(FloatMenuOptionProvider_CarryToBiosculpterPod), nameof(FloatMenuOptionProvider_CarryToBiosculpterPod.GetOptionsFor), new Type[] { typeof(Pawn), typeof(FloatMenuContext) })]
public static class FloatMenuOptionProvider_CarryToBiosculpterPod_GetOptionsFor_Patch
{
    public static void Postfix(Pawn clickedPawn, FloatMenuContext context, ref IEnumerable<FloatMenuOption> __result)
    {
        if (CarryToBiosculpterUtility.IsCarriableAnimal(clickedPawn) && context.FirstSelectedPawn is not null)
        {
            __result = __result.Concat(CarryToBiosculpterUtility.CarryOptions(context.FirstSelectedPawn, clickedPawn));
        }
    }
}

#endif
