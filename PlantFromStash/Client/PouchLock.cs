using Comfort.Common;
using Diz.LanguageExtensions;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace PlantFromStash;

/// <summary>
/// The pouch is locked during raids, so that it's no extra place for loot. The game itself keeps you from putting something in, as the
/// server half says so in the pouch's own properties. This is for the other way: things only come out when you plant them.
/// </summary>
internal static class PouchLock
{
    private const string Message = "The marker pouch is locked during raids";

    /// <summary>The IDs of what's being planted, as that goes through the same checks as taking it out.</summary>
    private static readonly HashSet<string> Planting = [];

    /// <summary>Something you have with you is about to be planted, so it may leave the pouch.</summary>
    /// <returns>What to give to <see cref="Lock"/> afterwards: the ID of a stack, as the rest of it stays in the pouch. Null for a single item.</returns>
    public static string? Allow(Item item)
    {
        Planting.Add(item.Id);
        return item.StackObjectsCount > 1 ? item.Id : null;
    }

    public static void Lock(string? stack)
    {
        if (stack is not null) Planting.Remove(stack);
    }

    /// <summary>From loading in until the raid is over. After that the game itself has to be able to take things out.</summary>
    private static bool InRaid => Singleton<AbstractGame>.Instance is { InRaid: true, Status: not (GameStatus.Stopped or GameStatus.Stopping or GameStatus.SoftStopping) }
                                  && Singleton<GameWorld>.Instance?.MainPlayer?.HealthController?.IsAlive == true;

    private static bool IsInPouch(ItemAddress? place)
    {
        // The outermost item is its own parent, so this has to stop there. The count is for anything else that goes round in circles.
        var last = IntPtr.Zero;
        for (var depth = 0; depth < 30 && place?.Container?.ParentItem is { } parent && parent.Pointer != last; depth++)
        {
            if (parent.StringTemplateId == ServerInfo.Pouch) return true;
            last = parent.Pointer;
            place = parent.CurrentAddress;
        }
        return false;
    }

    /// <summary>The game asks this before it moves, drops, swaps or splits an item.</summary>
    [HarmonyPatch(typeof(ItemManipulator), nameof(ItemManipulator.CanModifyItem))]
    internal static class TakeOutPatch
    {
        private static void Postfix(Item __0, ItemAddress __1, ItemController __2, ref Error __3, ref bool __result)
        {
            if (!__result || !IsInPouch(__1) || !InRaid || Planting.Contains(__0.Id)) return;
            // On Fika's host this also runs for what others do, and their own game has checked that already.
            if (__2?.Pointer != Singleton<GameWorld>.Instance.MainPlayer.InventoryController.Pointer) return;
            __3 = new StringError(Message);
            __result = false;
        }
    }

    /// <summary>What you can click in the menu of an item. Otherwise you could eat something without taking it out.</summary>
    [HarmonyPatch(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsInteractive))]
    internal static class MenuPatch
    {
        private static void Postfix(ItemContextInteractionsSwitcher __instance, EItemInfoButton __0, ref IResult __result)
        {
            if (__0 is EItemInfoButton.Inspect or EItemInfoButton.Examine or EItemInfoButton.Open || !IsInPouch(__instance._item?.CurrentAddress) || !InRaid) return;
            __result = new FailedResult(Message).Cast<IResult>();
        }
    }

    /// <summary>What you can put on a hotkey, and what's close enough to take into your hands.</summary>
    [HarmonyPatch(typeof(InventoryController))]
    internal static class HotkeyPatch
    {
        [HarmonyPostfix, HarmonyPatch(nameof(InventoryController.IsAtBindablePlace))]
        private static void Bindable(Item __0, ref bool __result) => __result = __result && !IsInPouch(__0?.CurrentAddress);

        [HarmonyPostfix, HarmonyPatch(nameof(InventoryController.IsAtReachablePlace))]
        private static void Reachable(Item __0, ref bool __result) => __result = __result && !IsInPouch(__0?.CurrentAddress);
    }
}
