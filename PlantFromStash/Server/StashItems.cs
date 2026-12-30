using System.Collections.Concurrent;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace PlantFromStash.Server;

/// <summary>
/// Planting what's in your stash. During a raid it's only written down what you've used, and it goes out of the stash when the raid is over.
/// That's also when SPT saves what you planted, so if the game crashes in between, you have the item and the task still to do.
/// </summary>
[Injectable(InjectionType.Singleton)]
public sealed class StashItems(Plantable plantable, ProfileHelper profiles, InventoryHelper inventory)
{
    /// <summary>What each player has used in the raid they're in.</summary>
    private readonly ConcurrentDictionary<MongoId, HashSet<MongoId>> _used = new();

    /// <summary>What a player can plant for the tasks they have, also from cases in the stash. The ones to use first come first.</summary>
    /// <param name="open">The steps they still have to do, or null if their game couldn't tell.</param>
    public List<Item> Needed(MongoId player, HashSet<MongoId>? open) =>
        profiles.GetPmcProfile(player) is { } character ? Find(player, plantable.NeededBy(character, open)) : [];

    private List<Item> Find(MongoId player, HashSet<MongoId> kinds)
    {
        if (profiles.GetPmcProfile(player)?.Inventory is not { Items: { } all, Stash: { } stash }) return [];

        var byId = new Dictionary<string, Item>();
        foreach (var item in all) byId[item.Id.ToString()] = item;
        var parts = all.CountBy(item => item.ParentId ?? "").ToDictionary();
        var used = _used.GetValueOrDefault(player);
        var found = new List<Item>();
        foreach (var item in all)
        {
            if (!kinds.Contains(item.Template) || item.Upd?.PinLockState == PinLockState.Locked) continue;
            // Something that's in a grid has a place there. Without one it's part of something else, like the scope on a rifle.
            if (item.Location?.Value is not ItemLocation || !IsIn(stash.ToString(), item, byId)) continue;
            if (used is not null) lock (used) if (used.Contains(item.Id)) continue;
            found.Add(item);
        }
        // Rather a bare rifle than one with everything on it, and rather a bought item than one that was found in a raid.
        return [.. found.OrderBy(item => parts.GetValueOrDefault(item.Id.ToString())).ThenBy(item => item.Upd?.SpawnedInSession == true)];
    }

    /// <summary>Writes down that an item is planted.</summary>
    /// <returns>Whether it was there to plant.</returns>
    public bool Use(MongoId player, MongoId item)
    {
        if (!Find(player, plantable.Items).Exists(found => found.Id == item)) return false;
        var used = _used.GetOrAdd(player, _ => []);
        lock (used) return used.Add(item);
    }

    /// <summary>A raid starts. If the last one never ended, nothing of it was saved, so nothing was planted either.</summary>
    public void Forget(MongoId player) => _used.TryRemove(player, out _);

    /// <summary>The raid is over: takes what was planted out of the stash.</summary>
    public int TakeOut(MongoId player)
    {
        if (!_used.TryRemove(player, out var used) || profiles.GetPmcProfile(player) is not { } character) return 0;
        foreach (var id in used)
        {
            var item = character.Inventory?.Items?.Find(item => item.Id == id);
            if (item?.Upd is { StackObjectsCount: > 1 } stack) stack.StackObjectsCount--;
            else inventory.RemoveItem(character, id, player);
        }
        return used.Count;
    }

    private static bool IsIn(string stash, Item item, Dictionary<string, Item> byId)
    {
        // The count is only there so that a broken character with items inside each other can't keep this going forever.
        for (var depth = 0; depth < 50 && item.ParentId is { } parent; depth++)
        {
            if (parent == stash) return true;
            if (!byId.TryGetValue(parent, out item!)) return false;
        }
        return false;
    }
}
