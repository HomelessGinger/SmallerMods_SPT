using System.Text.Json.Nodes;
using SPTushonka.Common.Http;

namespace PlantFromStash;

/// <summary>What the server half's config.json says. Asked for once, the first time it's needed.</summary>
internal static class ServerInfo
{
    /// <summary>The ID of the marker pouch.</summary>
    public const string Pouch = "6b0c5d1e9a4f27c83e61d0a4";

    private static (List<string> Items, List<string> Models)? _info;

    /// <summary>The IDs of the items that are infinite: markers, cameras, jammers and so on. Empty if the server half doesn't answer.</summary>
    public static List<string> Items => Info.Items;

    /// <summary>The IDs of the items that you can see while they're planted.</summary>
    public static List<string> Models => Info.Models;

    private static (List<string> Items, List<string> Models) Info
    {
        get
        {
            if (_info is { } known) return known;
            try
            {
                var reply = JsonNode.Parse(RequestHandler.GetJson("/plantfromstash/info"))!;
                var info = (Ids(reply["items"]!), Ids(reply["models"]!));
                _info = info;
                return info;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"The server half of the mod didn't answer, so you need to have what you plant with you. Is it installed? {e.Message}");
                return ([], []);
            }
        }
    }

    private static List<string> Ids(JsonNode list) => [.. list.AsArray().Select(id => (string)id!)];
}
