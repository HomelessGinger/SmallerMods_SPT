using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;

namespace PlantFromStash;

/// <summary>
/// The game shows what's in a special slot's item right next to the slot. For the pouch that covers the other special slots and doesn't fit
/// on the screen, so it's shown closed. Opening it gives it a window of its own, like any case.
/// </summary>
[HarmonyPatch(typeof(SearchableSlotView))]
internal static class PouchLookPatch
{
    [HarmonyPrefix, HarmonyPatch(nameof(SearchableSlotView.ShowContent))]
    private static bool Content(Item __0) => __0?.StringTemplateId != ServerInfo.Pouch;

    [HarmonyPrefix, HarmonyPatch(nameof(SearchableSlotView.TryShowSearchableItemView))]
    private static bool Grid(Item __0) => __0?.StringTemplateId != ServerInfo.Pouch;
}
