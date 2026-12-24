using AnimalBiosculpter.Patches;

namespace AnimalBiosculpter;

public class AnimalBiosculpter : Mod
{
    public static AnimalBiosculpter Instance { get; private set; } = null!;

    public AnimalBiosculpter(ModContentPack content) : base(content)
    {
        Instance = this;
        HarmonyPatcher.Apply();
        Log.Message($"[{BuildMetadata.ModName}] {BuildMetadata.Summary}.");
    }
}
