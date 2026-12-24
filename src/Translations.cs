namespace AnimalBiosculpter;

/// <summary>Translation keys used by the mod. Keys not defined by this mod are vanilla.</summary>
public static class Translations
{
    /// <summary>Shown when an animal can't take a pleasure cycle.</summary>
    public const string AnimalBiosculpterNoPleasureCycle = nameof(AnimalBiosculpterNoPleasureCycle);

    /// <summary>Shown when no colonist can carry an animal and its ingredients to the pod.</summary>
    public const string AnimalBiosculpterNoHauler = nameof(AnimalBiosculpterNoHauler);

    /// <summary>Menu entry text for an animal already queued for a cycle; choosing it cancels the queue.</summary>
    public const string AnimalBiosculpterQueued = nameof(AnimalBiosculpterQueued);

    /// <summary>Shown when the pod already has another animal queued.</summary>
    public const string AnimalBiosculpterPodQueued = nameof(AnimalBiosculpterPodQueued);

    /// <summary>Message when an animal is queued for a cycle. Arguments: ANIMAL, CYCLE.</summary>
    public const string AnimalBiosculpterQueuedMessage = nameof(AnimalBiosculpterQueuedMessage);

    /// <summary>
    /// Why an ingredient can't be used. Arguments: 0 ingredient, 1 needed, 2 on the map, 3 forbidden,
    /// 4 reserved by others, 5 unreachable, 6 usable.
    /// </summary>
    public const string AnimalBiosculpterIngredientDetail = nameof(AnimalBiosculpterIngredientDetail);

    public const string CarryToBiosculpterPod = nameof(CarryToBiosculpterPod);
    public const string CryptosleepCasketGuestsNotAllowed = nameof(CryptosleepCasketGuestsNotAllowed);
    public const string CryptosleepCasketGuestPrisonersNotAllowed = nameof(CryptosleepCasketGuestPrisonersNotAllowed);
    public const string BiosculpterCannotStartCycle = nameof(BiosculpterCannotStartCycle);
    public const string CannotCarryToBiosculpterPod = nameof(CannotCarryToBiosculpterPod);
    public const string NoBiosculpterPod = nameof(NoBiosculpterPod);
    public const string TooOld = nameof(TooOld);
}
