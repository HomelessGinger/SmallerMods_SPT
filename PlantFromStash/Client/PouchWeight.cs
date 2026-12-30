using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace PlantFromStash;

/// <summary>The pouch itself weighs nothing already, this is for what's in it.</summary>
[HarmonyPatch(typeof(ContainerCollection), nameof(ContainerCollection.TotalWeight), MethodType.Getter)]
internal static class PouchWeightPatch
{
    private static readonly IntPtr Case = Il2CppClassPointerStore<SimpleContainer>.NativeClassPtr;

    private static void Postfix(ContainerCollection __instance, ref float __result)
    {
        // This runs for everything with something in it, weapons too, so sort out what isn't a case the quick way first.
        if (__result == 0 || IL2CPP.il2cpp_object_get_class(__instance.Pointer) != Case) return;
        if (__instance.StringTemplateId == ServerInfo.Pouch) __result = 0;
    }
}
