namespace AnimalBiosculpter;

/// <summary>
/// Rules for putting animals in biosculpter pods. Animals never enter the pod on their own: a colonist
/// collects the cycle ingredients, carries the animal and loads it, as vanilla does for downed colonists.
/// </summary>
public static class AnimalPodUtility
{
    /// <summary>The largest body size that fits in a pod: an adult human.</summary>
    public const float MaxBodySize = 1f;

    private static WorkTypeDef? basicWorkType;

    /// <summary>The "basic" work type: unskilled tasks every colonist can usually do.</summary>
    private static WorkTypeDef? BasicWorkType => basicWorkType ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("BasicWorker");

    /// <summary>Whether this is a colony animal the pod can take.</summary>
    public static bool IsPodAnimal(Pawn pawn)
    {
        return pawn.RaceProps.Animal && pawn.Faction == Faction.OfPlayer && pawn.BodySize <= MaxBodySize;
    }

    /// <summary>
    /// Whether the colonist may carry animals to pods: not incapable of hauling or basic work, and able to
    /// move and use their hands.
    /// </summary>
    public static bool CanHaul(Pawn colonist)
    {
        return !colonist.Downed
            && !colonist.IsQuestLodger()
            && !colonist.WorkTypeIsDisabled(WorkTypeDefOf.Hauling)
            && (BasicWorkType is null || !colonist.WorkTypeIsDisabled(BasicWorkType))
            && colonist.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
            && colonist.health.capacities.CapableOf(PawnCapacityDefOf.Moving);
    }

    /// <summary>
    /// Whether some colonist could carry <paramref name="animal"/> and the cycle's ingredients to the pod
    /// right now. When none can, <paramref name="reason"/> says why; with <paramref name="explain"/>, a missing
    /// ingredient is broken down into how many exist and what keeps them from being used.
    /// </summary>
    public static bool HasHauler(CompBiosculpterPod pod, Pawn animal, CompBiosculpterPod_Cycle cycle, out string? reason, bool explain = false)
    {
        reason = null;
        foreach (var colonist in pod.parent.Map.mapPawns.FreeColonistsSpawned.Where(CanHaul).OrderBy(colonist => colonist.Position.DistanceToSquared(animal.Position)))
        {
            if (!colonist.CanReserveAndReach(animal, PathEndMode.OnCell, Danger.Deadly)
                || !colonist.CanReach(pod.parent, PathEndMode.InteractionCell, Danger.Deadly))
            {
                continue;
            }

            var cannotUse = pod.CannotUseNowPawnCycleReason(colonist, animal, cycle);
            if (cannotUse is null)
            {
                return true;
            }
            reason ??= explain ? ExplainMissingIngredients(cannotUse, pod, animal, cycle, colonist) : cannotUse;
        }

        reason ??= Translations.AnimalBiosculpterNoHauler.Translate();
        return false;
    }

    /// <summary>
    /// Adds to the vanilla "cannot find cycle ingredients" <paramref name="reason"/> what is wrong with each
    /// ingredient as seen by <paramref name="colonist"/>. Other reasons are returned unchanged.
    /// </summary>
    public static string ExplainMissingIngredients(string reason, CompBiosculpterPod pod, Pawn biosculptee, CompBiosculpterPod_Cycle cycle, Pawn colonist)
    {
        if (cycle.Props.extraRequiredIngredients.NullOrEmpty() || pod.CanReachOrHasIngredients(colonist, biosculptee, cycle))
        {
            return reason;
        }

        var details = new List<string>();
        foreach (var ingredient in cycle.Props.extraRequiredIngredients)
        {
            int onMap = 0, forbidden = 0, reserved = 0, unreachable = 0, usable = 0;
            foreach (var thing in pod.parent.Map.listerThings.ThingsOfDef(ingredient.thingDef))
            {
                onMap += thing.stackCount;
                if (thing.IsForbidden(colonist))
                    forbidden += thing.stackCount;
                else if (!colonist.CanReserve(thing))
                    reserved += thing.stackCount;
                else if (!colonist.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly))
                    unreachable += thing.stackCount;
                else
                    usable += thing.stackCount;
            }

            details.Add(Translations.AnimalBiosculpterIngredientDetail.Translate(ingredient.thingDef.label, ingredient.count, onMap, forbidden, reserved, unreachable, usable));
        }

        return reason + " " + string.Join(" ", details);
    }

    /// <summary>
    /// Builds the pod's cycle menu entry for an animal. Choosing it queues the animal for a colonist to carry
    /// in (see <see cref="WorkGiver_CarryAnimalToBiosculpterPod"/>); choosing a queued animal cancels it.
    /// Returns whether the entry does something (queue or cancel); if not, it is greyed out with the reason.
    /// Without <paramref name="full"/> only the cheap checks run, which is enough to enable the cycle button.
    /// </summary>
    public static bool TryMakeCycleOption(CompBiosculpterPod pod, Pawn animal, CompBiosculpterPod_Cycle cycle, out FloatMenuOption option, bool full = false)
    {
        var requests = AnimalCycleRequests.Of(pod.parent.Map);

        var queued = requests?.ForAnimal(animal);
        if (requests is not null && queued is not null)
        {
            option = new FloatMenuOption(animal.Label + ": " + Translations.AnimalBiosculpterQueued.Translate(), () => requests.Remove(queued));
            return true;
        }

        var reason = pod.CannotUseNowPawnReason(animal) ?? pod.CannotUseNowPawnCycleReason(animal, cycle, checkIngredients: false);
        if (reason is null && requests?.ForPod(pod.parent) is not null)
        {
            reason = Translations.AnimalBiosculpterPodQueued.Translate();
        }
        if (reason is null && full)
        {
            // Leaves the reason empty when some colonist can do it. Costly, so it is left to when the menu is
            // actually shown, as vanilla leaves the ingredients to when the cycle is ordered.
            HasHauler(pod, animal, cycle, out reason, explain: true);
        }

        Action? action = null;
        if (reason is null && requests is not null)
        {
            action = () => CompBiosculpterPod.OrderToPod(cycle, animal, () => Queue(pod, animal, cycle, requests));
        }

        if (full)
        {
            Log.Message($"[{BuildMetadata.ModName}] Cycle menu for {animal} on {pod.parent} ({cycle.Props.key}): {(reason is null ? "can be queued" : reason)}");
        }

        option = new FloatMenuOption(animal.Label + (reason is null ? "" : ": " + reason), action);
        return action is not null;
    }

    private static void Queue(CompBiosculpterPod pod, Pawn animal, CompBiosculpterPod_Cycle cycle, AnimalCycleRequests requests)
    {
        if (requests.ForPod(pod.parent) is not null)
        {
            return;
        }

        requests.Add(animal, pod.parent, cycle.Props.key);
        Log.Message($"[{BuildMetadata.ModName}] Queued {animal} for {cycle.Props.key} on {pod.parent}.");
        Messages.Message(Translations.AnimalBiosculpterQueuedMessage.Translate(animal.Named("ANIMAL"), cycle.Props.label.Named("CYCLE")), pod.parent, MessageTypeDefOf.SilentInput, historical: false);
    }
}
