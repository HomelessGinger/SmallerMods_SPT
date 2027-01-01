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
    /// <summary>What each player has used in the raid they're in, and how many of it, as mods can make these items stack.</summary>
    private readonly ConcurrentDictionary<MongoId, Dictionary<MongoId, int>> _used = new();

    /// <summary>What a player can plant for the tasks they have, also from cases in the stash. The ones to use first come first.</summary>
    /// <param name="open">The steps they still have to do, or null if their game couldn't tell.</param>
    /// <returns>The items, and how many there are left of each.</returns>
    public List<(Item Item, int Left)> Needed(MongoId player, HashSet<MongoId>? open) =>
        profiles.GetPmcProfile(player) is { } character ? Find(player, plantable.NeededBy(character, open)) : [];

    private List<(Item Item, int Left)> Find(MongoId player, HashSet<MongoId> kinds)
    {
        if (profiles.GetPmcProfile(player)?.Inventory is not { Items: { } all, Stash: { } stash }) return [];

        var byId = new Dictionary<string, Item>();
        foreach (var item in all) byId[item.Id.ToString()] = item;
        var parts = all.CountBy(item => item.ParentId ?? "").ToDictionary();
        var used = _used.GetValueOrDefault(player);
        var found = new List<(Item Item, int Left)>();
        foreach (var item in all)
        {
            if (!kinds.Contains(item.Template) || item.Upd?.PinLockState == PinLockState.Locked) continue;
            // Something that's in a grid has a place there. Without one it's part of something else, like the scope on a rifle.
            if (item.Location?.Value is not ItemLocation || !IsIn(stash.ToString(), item, byId)) continue;
            var left = Count(item);
            if (used is not null) lock (used) left -= used.GetValueOrDefault(item.Id);
            if (left > 0) found.Add((item, left));
        }
        // Rather a bare rifle than one with everything on it, and rather a bought item than one that was found in a raid.
        return [.. found.OrderBy(one => parts.GetValueOrDefault(one.Item.Id.ToString())).ThenBy(one => one.Item.Upd?.SpawnedInSession == true)];
    }

    /// <summary>Writes down that an item is planted, or one of a stack.</summary>
    /// <returns>Whether it was there to plant.</returns>
    public bool Use(MongoId player, MongoId item)
    {
        if (!Find(player, plantable.Items).Exists(found => found.Item.Id == item)) return false;
        var used = _used.GetOrAdd(player, _ => []);
        lock (used) used[item] = used.GetValueOrDefault(item) + 1;
        return true;
    }

    /// <summary>A raid starts. If the last one never ended, nothing of it was saved, so nothing was planted either.</summary>
    public void Forget(MongoId player) => _used.TryRemove(player, out _);

    /// <summary>The raid is over: takes what was planted out of the stash.</summary>
    /// <returns>How many items that were.</returns>
    public int TakeOut(MongoId player)
    {
        if (!_used.TryRemove(player, out var used) || profiles.GetPmcProfile(player) is not { } character) return 0;
        foreach (var (id, count) in used)
        {
            var item = character.Inventory?.Items?.Find(item => item.Id == id);
            if (item is not null && Count(item) > count) item.Upd!.StackObjectsCount -= count;
            else inventory.RemoveItem(character, id, player);
        }
        return used.Values.Sum();
    }

    private static int Count(Item item) => (int)Math.Max(1, item.Upd?.StackObjectsCount ?? 1);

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
