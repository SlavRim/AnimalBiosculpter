using JetBrains.Annotations;

namespace AnimalBiosculpter;

/// <summary>An animal waiting for a colonist to carry it to a pod and start a cycle.</summary>
public class AnimalCycleRequest : IExposable
{
    private Pawn? animal;
    private Thing? pod;
    private string? cycleKey;

    /// <summary>Used by the save system.</summary>
    public AnimalCycleRequest()
    {
    }

    public AnimalCycleRequest(Pawn animal, Thing pod, string cycleKey)
    {
        this.animal = animal;
        this.pod = pod;
        this.cycleKey = cycleKey;
    }

    public Pawn? Animal => animal;

    public Thing? Pod => pod;

    public string? CycleKey => cycleKey;

    public CompBiosculpterPod? PodComp => pod?.TryGetComp<CompBiosculpterPod>();

    public CompBiosculpterPod_Cycle? Cycle => cycleKey is null ? null : PodComp?.GetCycle(cycleKey);

    /// <summary>Whether the request can still be carried out, or should be dropped.</summary>
    public bool IsValid =>
        animal is { Destroyed: false, Dead: false, Spawned: true }
        && animal.Faction == Faction.OfPlayer
        && pod is { Destroyed: false, Spawned: true }
        && PodComp is { State: not BiosculpterPodState.Occupied }
        && Cycle is not null;

    public void ExposeData()
    {
        Scribe_References.Look(ref animal, nameof(animal));
        Scribe_References.Look(ref pod, nameof(pod));
        Scribe_Values.Look(ref cycleKey, nameof(cycleKey));
    }
}

/// <summary>
/// The animals queued for biosculpter cycles on a map. Colonists carry them in through
/// <see cref="WorkGiver_CarryAnimalToBiosculpterPod"/>.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class AnimalCycleRequests(Map map) : MapComponent(map)
{
    private const int PurgeIntervalTicks = 250;

    private List<AnimalCycleRequest> requests = [];

    public static AnimalCycleRequests? Of(Map? map) => map?.GetComponent<AnimalCycleRequests>();

    public bool Any => requests.Count > 0;

    /// <summary>The animals that are queued and still can be carried.</summary>
    public IEnumerable<Pawn> Animals => requests.Where(request => request.IsValid).Select(request => request.Animal!);

    public AnimalCycleRequest? ForAnimal(Pawn animal) => requests.Find(request => request.Animal == animal && request.IsValid);

    public AnimalCycleRequest? ForPod(Thing pod) => requests.Find(request => request.Pod == pod && request.IsValid);

    public void Add(Pawn animal, Thing pod, string cycleKey)
    {
        requests.RemoveAll(request => request.Animal == animal);
        requests.Add(new AnimalCycleRequest(animal, pod, cycleKey));
    }

    public void Remove(AnimalCycleRequest request) => requests.Remove(request);

    public override void MapComponentTick()
    {
        if (requests.Count > 0 && Find.TickManager.TicksGame % PurgeIntervalTicks == 0)
        {
            requests.RemoveAll(request => !request.IsValid);
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref requests, nameof(requests), LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            requests ??= [];
            requests.RemoveAll(request => request.Animal is null || request.Pod is null || request.CycleKey is null);
        }
    }
}
