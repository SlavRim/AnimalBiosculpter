using JetBrains.Annotations;
using Verse.AI;

namespace AnimalBiosculpter;

/// <summary>
/// Hauling work: a colonist collects the ingredients of a queued animal's cycle, carries the animal to the
/// pod and loads it. The animal is queued from the pod's cycle menu.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class WorkGiver_CarryAnimalToBiosculpterPod : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.OnCell;

    public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        var requests = AnimalCycleRequests.Of(pawn.Map);
        return requests is null || !requests.Any || !AnimalPodUtility.CanHaul(pawn);
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        return AnimalCycleRequests.Of(pawn.Map)?.Animals ?? [];
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        var job = MakeJob(pawn, t, out var failure);
        if (job is null && failure is not null)
        {
            LogRejection(pawn, t, failure);
        }
        return job is not null;
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        var job = MakeJob(pawn, t, out _);
        if (job is not null)
        {
            Log.Message($"[{BuildMetadata.ModName}] {pawn} will carry {t} to the biosculpter pod ({job.biosculpterCycleKey}), with {job.targetQueueB?.Count ?? 0} ingredient stack(s).");
        }
        return job;
    }

    private static readonly Dictionary<int, int> LastRejectionLog = [];

    /// <summary>Developer mode only: why a colonist skipped a queued animal, at most once every 10 seconds per colonist and animal.</summary>
    private static void LogRejection(Pawn hauler, Thing animal, string failure)
    {
        if (!Prefs.DevMode)
            return;

        var key = Gen.HashCombineInt(hauler.thingIDNumber, animal.thingIDNumber);
        var now = Find.TickManager.TicksGame;
        if (LastRejectionLog.TryGetValue(key, out var last) && now - last < 600)
            return;

        LastRejectionLog[key] = now;
        Log.Message($"[{BuildMetadata.ModName}] {hauler} skipped queued {animal}: {failure}");
    }

    private static Job? MakeJob(Pawn hauler, Thing thing, out string? failure)
    {
        failure = null;
        if (thing is not Pawn animal)
            return null;

        var request = AnimalCycleRequests.Of(hauler.Map)?.ForAnimal(animal);
        if (request?.PodComp is not { } pod || request.Cycle is not { } cycle)
            return null;

        if (!pod.CanAcceptOnceCycleChosen(animal))
        {
            failure = "the pod cannot accept it now (not waiting for a cycle, or no power)";
            return null;
        }

        var podReason = pod.CannotUseNowReason() ?? pod.CannotUseNowPawnReason(animal) ?? pod.CannotUseNowPawnCycleReason(hauler, animal, cycle, checkIngredients: false);
        if (podReason is not null)
        {
            failure = podReason;
            return null;
        }

        if (!hauler.CanReserve(animal) || !hauler.CanReserve(pod.parent))
        {
            failure = "the animal or the pod is reserved by someone else";
            return null;
        }

        if (!hauler.CanReach(animal, PathEndMode.OnCell, Danger.Deadly) || !hauler.CanReach(pod.parent, PathEndMode.InteractionCell, Danger.Deadly))
        {
            failure = "cannot reach the animal or the pod";
            return null;
        }

        pod.chosenExtraItems.Clear();
        if (!pod.CanReachOrHasIngredients(hauler, animal, cycle))
        {
            failure = AnimalPodUtility.ExplainMissingIngredients("cannot find cycle ingredients.", pod, animal, cycle, hauler);
            return null;
        }

        var job = pod.MakeCarryToBiosculpterJob(animal);
        pod.ConfigureJobForCycle(job, cycle, pod.chosenExtraItems);
        return job;
    }
}
