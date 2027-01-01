using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;

namespace PlantFromStash.Server;

/// <summary>What the client half asks for.</summary>
[Injectable]
public sealed class ModRouter(JsonUtil json, Settings settings, Plantable plantable, StashItems stash) : StaticRouter(json,
[
    // Once per game start.
    new RouteAction<EmptyRequestData>("/plantfromstash/info", (_, _, _, _, _) =>
        new ValueTask<string>(new JsonObject
        {
            ["items"] = Ids(settings.Items),
            ["models"] = Ids(plantable.Placed),
        }.ToJsonString())),

    // Once per raid, while it loads.
    new RouteAction<StashRequest>("/plantfromstash/stash", (_, request, player, _, _) =>
        new ValueTask<string>(new JsonArray([.. stash.Needed(player, request.Steps?.Where(id => MongoId.IsValidMongoId(id)).Select(id => new MongoId(id)).ToHashSet()).Select(one => new JsonObject { ["id"] = one.Item.Id.ToString(), ["kind"] = one.Item.Template.ToString(), ["count"] = one.Left })]).ToJsonString())),

    // For each item that's planted from the stash.
    new RouteAction<UseRequest>("/plantfromstash/use", (_, request, player, _, _) =>
        new ValueTask<string>(new JsonObject { ["used"] = MongoId.IsValidMongoId(request.Id) && stash.Use(player, new MongoId(request.Id)) }.ToJsonString())),
])
{
    private static JsonArray Ids(IEnumerable<MongoId> ids) => new([.. ids.Select(id => (JsonNode)id.ToString())]);
}

public sealed record StashRequest : IRequestData
{
    [JsonPropertyName("steps")] public List<string>? Steps { get; init; }
}

public sealed record UseRequest : IRequestData
{
    [JsonPropertyName("id")] public string Id { get; init; } = "";
}

/// <summary>
/// Listens in on the game's own requests at the start and end of a raid. SPT asks every router that knows an address, and this one has to
/// come before SPT's own, so that it can't get in the way of SPT's answer.
/// </summary>
[Injectable(TypePriority = 1)]
public sealed class RaidRouter(JsonUtil json, StashItems stash, SPTarkov.Common.Models.Logging.ISptLogger<RaidRouter> logger) : StaticRouter(json,
[
    new RouteAction<EmptyRequestData>("/client/match/local/start", (_, _, player, output, _) =>
    {
        stash.Forget(player);
        return new ValueTask<string>(output ?? "");
    }),
    new RouteAction<EmptyRequestData>("/client/match/local/end", (_, _, player, output, _) =>
    {
        try
        {
            if (stash.TakeOut(player) is > 0 and var count) logger.Info($"[Plant From Stash] took {count} planted item(s) out of the stash");
        }
        catch (Exception e)
        {
            // Whatever happens here, the raid has to be saved.
            logger.Error($"[Plant From Stash] couldn't take what was planted out of the stash: {e}");
        }
        return new ValueTask<string>(output ?? "");
    }),
]);
