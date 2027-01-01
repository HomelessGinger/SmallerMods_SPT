using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace PlantFromStash;

[BepInPlugin("com.homelessginger.plantfromstash", "homelessginger-PlantFromStash", "1.0.1")]
[BepInDependency("com.sptushonka.core")]
[BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null!;
    internal static ConfigEntry<bool> Infinite = null!;
    internal static ConfigEntry<bool> FromStash = null!;

    private readonly Harmony _harmony = new("com.homelessginger.plantfromstash");

    public override void Load()
    {
        Log = base.Log;
        FromStash = Config.Bind("Planting", "Plant from your stash", true,
            "On: if a task wants something planted that you don't have with you, it comes from your stash. You need to have it there, and it's gone afterwards.\n" +
            "What you have with you is used first. Items you've locked in your stash stay there.\n" +
            "Off: you need to have it with you, as usual. There's a weightless marker pouch for that, which Therapist sells if you set sellPouch to true in the server mod's config.json.");
        Infinite = Config.Bind("Planting", "Infinite markers", false,
            "On: the MS2000 Marker, WI-FI Camera, Signal Jammer, Radio repeater and Local network hacking device are free. You can plant them without having any, and if you do have some, they aren't used up.\n" +
            "Ordinary items, like a hose or a toolset, aren't free. You still need those.\n" +
            "Off: you need your own.");

        // Nothing is offered that you don't have with you unless the game can also be kept from looking for it in your inventory afterwards.
        if (Patch("models", typeof(ModelsPatch)) && Patch("leaving items", typeof(LeaveItemPatch)) && Patch("placing items", typeof(PlaceItemPatch)) && Patch("what you carry", typeof(CarriedItemsPatch)))
        {
            Patch("planting", typeof(PlaceActionsPatch));
            Patch("loading", typeof(RaidLoadPatch));
        }
        Patch("weightless pouch", typeof(PouchWeightPatch));
        Patch("closed pouch", typeof(PouchLookPatch));
        Patch("locked pouch", typeof(PouchLock.TakeOutPatch));
        Patch("locked pouch, menu", typeof(PouchLock.MenuPatch));
        Patch("locked pouch, hotkeys", typeof(PouchLock.HotkeyPatch));
        try
        {
            FikaHoldPatch.Apply(_harmony);
        }
        catch (Exception e)
        {
            Log.LogError($"Fika: when you join someone's raid, you need to have what you plant with you. {e}");
        }
    }

    /// <summary>Applies one patch class. If that fails, the log says so and the rest of the mod goes on without it.</summary>
    private bool Patch(string what, Type patch)
    {
        try
        {
            _harmony.CreateClassProcessor(patch).Patch();
            Log.LogInfo($"{what}: ready");
            return true;
        }
        catch (Exception e)
        {
            Log.LogError($"{what}: this game version changed something the mod needs. {e}");
            return false;
        }
    }
}
