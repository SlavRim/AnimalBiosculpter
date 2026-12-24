using HarmonyLib;
using JetBrains.Annotations;

namespace AnimalBiosculpter.Patches;

// Mirrors the vanilla logic for carrying downed colonists to a
// biosculpter pod, but for colony animals that fit in the pod, whether or
// not they are downed.
public static class CarryToBiosculpterUtility
{
    public static bool IsCarriableAnimal(Pawn pawn)
    {
        return AnimalPodUtility.IsPodAnimal(pawn);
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
                reason = AnimalPodUtility.ExplainMissingIngredients(reason, podComp, clickedPawn, cycle1, hauler);
                Log.Message($"[{BuildMetadata.ModName}] Carry {clickedPawn} to {podComp.parent} ({cycle1.Props.key}) with {hauler}: {reason}");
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

#if RW_1_6_OR_GREATER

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

#if !RW_1_6_OR_GREATER

// Before Rimworld 1.6 the vanilla carry options are added by
// FloatMenuMakerMap.AddHumanlikeOrders, which only looks at colonists and
// prisoners. Append the same options for colony animals under the click.
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.AddHumanlikeOrders))]
public static class FloatMenuMakerMap_AddHumanlikeOrders_Patch
{
    private static readonly TargetingParameters AnimalTargets = new()
    {
        canTargetPawns = true,
        canTargetBuildings = false,
        canTargetItems = false
    };

    public static void Postfix(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
    {
        foreach (var target in GenUI.TargetsAt(clickPos, AnimalTargets, thingsOnly: true))
        {
            if (target.Thing is Pawn animal && animal != pawn && CarryToBiosculpterUtility.IsCarriableAnimal(animal))
            {
                opts.AddRange(CarryToBiosculpterUtility.CarryOptions(pawn, animal));
            }
        }
    }
}

#endif
