using System.Text.Json.Nodes;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.Quests;
using SPTushonka.Common.Http;

namespace PlantFromStash;

/// <summary>
/// The game wants an item to plant, so it gets a stand-in: a real one that isn't in any inventory. Some are free, the others stand for
/// something in your stash, which the server half takes out of there when the raid is over.
/// </summary>
internal static class StandIns
{
    /// <summary>The free ones that aren't planted yet, by the ID of what they are.</summary>
    private static readonly Dictionary<string, Item> FreeOnes = [];

    /// <summary>The same for the ones from the stash.</summary>
    private static readonly Dictionary<string, Item> StashOnes = [];

    /// <summary>What's in the stash, by the ID of what it is.</summary>
    private static readonly Dictionary<string, Queue<Pile>> Stash = [];

    /// <summary>The raid that <see cref="Stash"/> is for. The stash can't change during a raid, so asking once is enough.</summary>
    private static IntPtr _raid;

    public static IEnumerable<Item> Free()
    {
        foreach (var id in ServerInfo.Items) yield return Get(FreeOnes, id);
    }

    public static IEnumerable<Item> FromStash()
    {
        var world = Singleton<GameWorld>.Instance;
        // The stash isn't your scav's.
        if (world?.MainPlayer is not { } player || player.Side == EPlayerSide.Savage) yield break;
        // Only when it was switched on during the raid.
        if (_raid != world.Pointer) Load(world.Pointer, player);
        foreach (var (kind, piles) in Stash)
        {
            if (piles.Count > 0) yield return Get(StashOnes, kind);
        }
    }

    /// <summary>Gets everything ready while the raid is still loading, so there's nothing to wait for at the first place.</summary>
    public static void Prepare(GameWorld world)
    {
        _raid = IntPtr.Zero;
        if (!Plugin.FromStash.Value || world.MainPlayer is not { } player || player.Side == EPlayerSide.Savage) return;
        var time = System.Diagnostics.Stopwatch.StartNew();
        Load(world.Pointer, player);
        foreach (var kind in Stash.Keys) Get(StashOnes, kind);
        Plugin.Log.LogInfo($"{Stash.Values.Sum(piles => piles.Sum(pile => pile.Left))} item(s) in your stash can be planted for your tasks ({time.ElapsedMilliseconds} ms)");
    }

    public static bool Contains(Item? item) => item is not null && (IsIn(FreeOnes, item) || IsIn(StashOnes, item));

    /// <summary>It's about to be planted, so the next time needs a new one.</summary>
    /// <returns>False if it can't be planted, as it isn't in the stash after all.</returns>
    public static bool Use(Item item)
    {
        var kind = item.StringTemplateId;
        if (IsIn(FreeOnes, item)) return FreeOnes.Remove(kind);

        var pile = Stash[kind].Peek();
        if (--pile.Left <= 0) Stash[kind].Dequeue();
        StashOnes.Remove(kind);
        try
        {
            var reply = JsonNode.Parse(RequestHandler.PostJson("/plantfromstash/use", new JsonObject { ["id"] = pile.Id }.ToJsonString()))!;
            if ((bool)reply["used"]!) return true;
            Plugin.Log.LogError($"The server says that {kind} isn't in your stash any more, so it's not planted.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"The server didn't answer, so {kind} from your stash is not planted: {e.Message}");
        }
        NotificationManager.DisplayWarningNotification("Plant From Stash: couldn't get this from your stash");
        return false;
    }

    private static void Load(IntPtr raid, Player player)
    {
        _raid = raid;
        Stash.Clear();
        StashOnes.Clear();
        try
        {
            foreach (var item in JsonNode.Parse(RequestHandler.PostJson("/plantfromstash/stash", new JsonObject { ["steps"] = OpenSteps(player) }.ToJsonString()))!.AsArray())
            {
                var kind = (string)item!["kind"]!;
                if (!Stash.TryGetValue(kind, out var piles)) Stash[kind] = piles = new Queue<Pile>();
                piles.Enqueue(new Pile { Id = (string)item["id"]!, Left = (int?)item["count"] ?? 1 });
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"The server half of the mod didn't answer, so you can't plant from your stash in this raid. {e.Message}");
        }
    }

    /// <summary>
    /// The planting you still have to do for tasks you can start or are doing. The ones you can start count too, as some traders give you
    /// tasks during a raid.
    /// </summary>
    private static JsonArray? OpenSteps(Player player)
    {
        try
        {
            var steps = new JsonArray();
            var tasks = player.QuestController.Quests.GetEnumerator();
            var next = tasks.Cast<Il2CppSystem.Collections.IEnumerator>();
            while (next.MoveNext())
            {
                var task = tasks.Current;
                if (task.QuestStatus is not (EQuestStatus.AvailableForStart or EQuestStatus.Started or EQuestStatus.FailRestartable) || task.Conditions is not { } conditions) continue;
                foreach (var stage in conditions)
                {
                    if (stage.Key != EQuestStatus.AvailableForFinish) continue;
                    foreach (var step in stage.Value)
                    {
                        if (step.TryCast<ConditionZone>() is not null && !task.IsConditionDone(step) && !task.CheckConditionDone(step)) steps.Add(step.id.ToString());
                    }
                }
            }
            return steps;
        }
        catch (Exception e)
        {
            // The server knows by itself which tasks you've started.
            Plugin.Log.LogWarning($"Couldn't tell what you've planted already, so everything for the tasks you've started counts: {e.Message}");
            return null;
        }
    }

    private static Item Get(Dictionary<string, Item> from, string kind)
    {
        if (!from.TryGetValue(kind, out var item) || item.WasCollected) from[kind] = item = Singleton<ItemFactory>.Instance.CreateItem(MongoID.Generate(true), kind, null);
        return item;
    }

    private static bool IsIn(Dictionary<string, Item> ones, Item item) => ones.TryGetValue(item.StringTemplateId, out var ours) && ours.Id == item.Id;

    /// <summary>One place in the stash with something to plant. That's one item, unless a mod makes them stack.</summary>
    private sealed class Pile
    {
        public required string Id { get; init; }
        public required int Left { get; set; }
    }
}
