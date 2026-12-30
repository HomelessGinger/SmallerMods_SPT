using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace PlantFromStash.Server;

/// <summary>Everything that a task has you plant or leave somewhere, from the tasks themselves. So it has the tasks of other mods too.</summary>
[Injectable(InjectionType.Singleton)]
public sealed class Plantable(Settings settings, TemplateTable templates)
{
    private readonly Lazy<(HashSet<MongoId> Items, HashSet<MongoId> Placed, List<Step> Steps)> _found = new(() => Find(settings, templates));

    /// <summary>All of them, except for what you find during the raid for the task itself. Only ask for this when all mods are loaded.</summary>
    public HashSet<MongoId> Items => _found.Value.Items;

    /// <summary>The ones that show a model while you place them, so the game has to load it.</summary>
    public HashSet<MongoId> Placed => _found.Value.Placed;

    /// <summary>The ones that a player still needs.</summary>
    /// <param name="open">The steps they still have to do in tasks they can start or are doing, says their game. Null if it couldn't tell.</param>
    public HashSet<MongoId> NeededBy(PmcData player, HashSet<MongoId>? open)
    {
        // SPT can list someone's tasks too, but starts and finishes some on the way. So without the game's list, it's every step of what they've started.
        var started = (player.Quests ?? []).Where(task => task.Status == QuestStatusEnum.Started).Select(task => task.QId).ToHashSet();
        return [.. _found.Value.Steps.Where(step => open?.Contains(step.Id) ?? started.Contains(step.Task)).SelectMany(step => step.Items)];
    }

    private static (HashSet<MongoId>, HashSet<MongoId>, List<Step>) Find(Settings settings, TemplateTable templates)
    {
        HashSet<MongoId> items = [.. settings.Items], placed = [.. settings.Items];
        List<Step> steps = [];
        foreach (var task in templates.Quests.Values)
        foreach (var condition in task.Conditions?.AvailableForFinish ?? [])
        {
            var places = condition.ConditionType == "PlaceBeacon";
            if (!places && condition.ConditionType != "LeaveItemAtLocation") continue;
            var step = new Step(task.Id, condition.Id, []);
            foreach (var id in condition.Target?.List ?? (condition.Target?.Item is { } one ? [one] : []))
            {
                if (!MongoId.IsValidMongoId(id) || !templates.Items.TryGetValue(new MongoId(id), out var item) || item.Properties?.QuestItem == true) continue;
                step.Items.Add(item.Id);
                if (places) placed.Add(item.Id);
            }
            items.UnionWith(step.Items);
            steps.Add(step);
        }
        // The devices keep their model if they're taken out of config.json, as they can come from the stash then.
        foreach (var id in Settings.Devices) if (items.Contains(new MongoId(id))) placed.Add(new MongoId(id));
        return (items, placed, steps);
    }

    private sealed record Step(MongoId Task, MongoId Id, HashSet<MongoId> Items);
}
