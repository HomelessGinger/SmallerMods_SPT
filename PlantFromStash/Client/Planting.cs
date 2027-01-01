using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Common;
using Il2CppInterop.Runtime;
using UnityEngine;
using Items = Il2CppSystem.Collections.Generic.IEnumerable<EFT.InventoryLogic.Item>;
using Models = Il2CppSystem.Collections.Generic.IEnumerable<EFT.ResourceKey>;
using LeftItem = EFT.InteractionContextHelper.__c__DisplayClass8_0;

namespace PlantFromStash;

/// <summary>
/// Planting something you don't have with you, with a stand-in. At the end, where the game takes the item out of your inventory, there's
/// nothing to take out, so these patches do the rest of that step without it. As the inventory doesn't change, there's nothing to tell
/// Fika's host.
/// </summary>
internal static class Planting
{
    /// <summary>Whether the game is working out what you can plant where you are.</summary>
    public static bool Looking { get; set; }

    /// <summary>The places where a stand-in is counting down.</summary>
    public static readonly HashSet<string> Busy = [];
}

/// <summary>
/// The game only loads the models of what the characters in a raid carry, and planting shows the marker's. So this adds them. Also with
/// everything switched off, as you can switch it on during the raid.
/// </summary>
[HarmonyPatch(typeof(Profile), nameof(Profile.GetAllPrefabPaths))]
internal static class ModelsPatch
{
    private static void Postfix(Profile __instance, ref Models __result)
    {
        if (__instance.Side == EPlayerSide.Savage || __result is null) return;
        try
        {
            var models = new Il2CppSystem.Collections.Generic.List<ResourceKey>();
            models.AddRange(__result);
            foreach (var id in ServerInfo.Models)
            {
                var item = Singleton<ItemFactory>.Instance.CreateItem(MongoID.Generate(true), id, null);
                // How it looks where it's placed, and in your hands while you do that.
                foreach (var model in new[] { item.Prefab, item.UsePrefab })
                {
                    if (!string.IsNullOrEmpty(model?.path)) models.Add(model);
                }
            }
            __result = models.Cast<Models>();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Couldn't load the models of the markers: {e}");
        }
    }
}

/// <summary>The last step of loading a raid, also with Fika.</summary>
[HarmonyPatch(typeof(GameWorld), nameof(GameWorld.OnGameStarted))]
internal static class RaidLoadPatch
{
    private static void Postfix(GameWorld __instance)
    {
        try
        {
            StandIns.Prepare(__instance);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Couldn't look for what you can plant from your stash: {e}");
        }
    }
}

/// <summary>What you can do at a place where a task wants something planted.</summary>
[HarmonyPatch(typeof(InteractionContextHelper), nameof(InteractionContextHelper.GetAvailableActions), typeof(GamePlayerOwner), typeof(PlaceItemTrigger))]
internal static class PlaceActionsPatch
{
    private static bool Prefix(PlaceItemTrigger __1)
    {
        // One is there already and counting down, so there's nothing to plant until that's over.
        if (Planting.Busy.Contains(__1.Id)) return false;
        Planting.Looking = Plugin.Infinite.Value || Plugin.FromStash.Value;
        return true;
    }

    private static void Finalizer() => Planting.Looking = false;
}

/// <summary>There, the game takes the first item you have that the task wants. This puts the free ones before your own, and the ones from your stash after them.</summary>
[HarmonyPatch(typeof(Inventory), nameof(Inventory.GetPlayerItems))]
internal static class CarriedItemsPatch
{
    private static void Postfix(ref Items __result)
    {
        if (!Planting.Looking || __result is null) return;
        try
        {
            var items = new Il2CppSystem.Collections.Generic.List<Item>();
            if (Plugin.Infinite.Value) foreach (var item in StandIns.Free()) items.Add(item);
            items.AddRange(__result);
            if (Plugin.FromStash.Value) foreach (var item in StandIns.FromStash()) items.Add(item);
            __result = items.Cast<Items>();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"You need to have it with you to plant something here: {e}");
        }
    }
}

/// <summary>For things you leave somewhere, such as cameras. This runs when the planting is over, whether you finished it or not.</summary>
[HarmonyPatch(typeof(LeftItem), nameof(LeftItem._GetAvailableActions_b__2))]
internal static class LeaveItemPatch
{
    // First, because a mod for stacks takes one off the stack right here, and the pouch has to know by then that it may.
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(LeftItem __instance, bool __0, out string? __state)
    {
        __state = null;
        var item = __instance.resultItem;
        if (!__0) return true;
        if (!StandIns.Contains(item))
        {
            __state = PouchLock.Allow(item);
            return true;
        }

        var used = StandIns.Use(item);
        // As if it was broken off: that closes the countdown and leaves the inventory alone.
        __instance._GetAvailableActions_b__2(false);
        if (!used) return false;
        __instance.owner.Player.PlantItemNetwork(item.StringTemplateId, __instance.itemTrigger.Id, true);
        // What the game does when the item is out of the inventory: check again what you can do here.
        __instance._GetAvailableActions_b__3(SuccessfulResult.New);
        Plugin.Log.LogInfo($"planted {item.StringTemplateId} at {__instance.itemTrigger.Id}");
        return false;
    }

    private static void Finalizer(string? __state) => PouchLock.Lock(__state);
}

/// <summary>
/// Placing something shows it in your hands first. In Fika a joined player asks the host before that, and it refuses, as it doesn't know
/// the stand-in. So with a stand-in, this uses the game's own way instead of Fika's, which stays on this computer. Only used with Fika.
/// </summary>
internal static class FikaHoldPatch
{
    private static readonly Type[] Arguments = [typeof(Item), typeof(Callback<IQuickUseItem>), typeof(bool)];

    private static IntPtr original;

    /// <summary>Does nothing without Fika.</summary>
    public static void Apply(Harmony harmony)
    {
        if (AccessTools.TypeByName("Fika.Core.Main.Players.FikaPlayer") is not { } fikaPlayer) return;
        original = (IntPtr)Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(AccessTools.Method(typeof(Player), nameof(Player.Proceed), Arguments)).GetValue(null)!;
        var fikas = AccessTools.DeclaredMethod(fikaPlayer, nameof(Player.Proceed), Arguments) ?? throw new MissingMethodException("Fika has changed");
        harmony.Patch(fikas, new HarmonyMethod(typeof(FikaHoldPatch), nameof(Prefix)));
        Plugin.Log.LogInfo("Fika: ready");
    }

    private static unsafe bool Prefix(Player __instance, Item __0, Callback<IQuickUseItem> __1, bool __2)
    {
        if (!StandIns.Contains(__0)) return true;

        // A normal call would end up in Fika's again, this one doesn't.
        var arguments = stackalloc IntPtr[] { __0.Pointer, IL2CPP.Il2CppObjectBaseToPtr(__1), (IntPtr)(&__2) };
        var error = IntPtr.Zero;
        IL2CPP.il2cpp_runtime_invoke(original, __instance.Pointer, (void**)arguments, ref error);
        Il2CppException.RaiseExceptionIfNecessary(error);
        return false;
    }
}

/// <summary>For things that go on a spot you choose and have to stay there for a while, such as markers. This runs when you've put it there.</summary>
[HarmonyPatch(typeof(Player.PlayerInventoryController), nameof(Player.PlayerInventoryController.SetupItem))]
internal static class PlaceItemPatch
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(Item __0, string __1, Vector3 __2, Quaternion __3, float __4, Callback __5, out string? __state)
    {
        __state = null;
        if (!StandIns.Contains(__0))
        {
            __state = PouchLock.Allow(__0);
            return true;
        }

        if (!StandIns.Use(__0))
        {
            __5?.Invoke(new FailedResult("Not in your stash any more").Cast<IResult>());
            return false;
        }
        Planting.Busy.Add(__1);
        var world = Singleton<GameWorld>.Instance;
        var player = world.MainPlayer;
        // Only to look at: nobody can take it, as that would be a free one, and one that Fika's host doesn't know.
        foreach (var part in world.SetupItem(__0, player.Cast<IPlayer>(), __2, __3).GetComponentsInChildren<Collider>(true)) part.enabled = false;
        __5?.Invoke(SuccessfulResult.New);

        // The same as the game: when the time is up, the item goes away and the task counts it.
        MonoBehaviourExtensions.StartBehaviourTimer(StaticManager.Instance, __4, (Action)(() =>
        {
            Planting.Busy.Remove(__1);
            if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance.Pointer != world.Pointer || player == null) return;
            world.DestroyLoot(__0.Id);
            player.PlantItemLocalOnly(__0, __1);
            player.UpdateInteractionCast();
            Plugin.Log.LogInfo($"planted {__0.StringTemplateId} at {__1}");
        }));
        return false;
    }

    private static void Finalizer(string? __state) => PouchLock.Lock(__state);
}
