using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace PlantFromStash.Server;

/// <summary>What's in config.json. The file isn't in the download but made at the first start, so an update never replaces the player's own.</summary>
[Injectable(InjectionType.Singleton)]
public sealed class Settings
{
    private const string Defaults =
        """
        {
          // Restart the server and the game after changing something here.
          // Planting from your stash and infinite markers are switched on and off in the game: press F12 and look for Plant From Stash.

          // true: Therapist sells the marker pouch, for people who'd rather bring what they plant than have it come from their stash.
          // It weighs nothing, fits in a special slot and is locked during raids. A pouch you already have keeps working if you set this to false again.
          "sellPouch": false,

          // What Therapist wants for the pouch, in roubles.
          "pouchPrice": 500000,

          // The loyalty level you need with Therapist to buy it, 1 to 4.
          "pouchLoyaltyLevel": 1,

          // How many slots the pouch has, across and down. Empty it before you make it smaller.
          "pouchWidth": 10,
          "pouchHeight": 10,

          // What's free while infinite markers are on. Take out what you want to buy yourself.
          // If you add another item's ID, that one is free too. Items don't need to be in this list to come from your stash or the pouch.
          "items": [
            "5991b51486f77447b112d44f",   // MS2000 Marker
            "5b4391a586f7745321235ab2",   // WI-FI Camera
            "5ac78a9b86f7741cca0bbd8d",   // Signal Jammer
            "63a0b2eabea67a6d93009e52",   // Radio repeater
            "68e63a53371639e1e4004b6e"    // Local network hacking device
          ]
        }

        """;

    /// <summary>The same as in <see cref="Defaults"/>, for when the file can't be read.</summary>
    internal static readonly string[] Devices =
    [
        "5991b51486f77447b112d44f", "5b4391a586f7745321235ab2", "5ac78a9b86f7741cca0bbd8d", "63a0b2eabea67a6d93009e52", "68e63a53371639e1e4004b6e",
    ];

    private static readonly JsonSerializerOptions Lenient = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly Values _values;

    public Settings(TemplateTable templates, ISptLogger<Settings> logger)
    {
        _values = Read(logger);
        foreach (var id in _values.Items ?? [.. Devices])
        {
            if (!MongoId.IsValidMongoId(id) || !templates.Items.TryGetValue(new MongoId(id), out var item))
                logger.Warning($"[Plant From Stash] config.json: there's no item with the ID \"{id}\", so it's left out.");
            else if (item.Properties?.QuestItem == true)
                logger.Warning($"[Plant From Stash] config.json: \"{id}\" is something you find for a task, so it's left out.");
            else Items.Add(item.Id);
        }
    }

    /// <summary>The items that are infinite.</summary>
    public HashSet<MongoId> Items { get; } = [];

    /// <summary>If Therapist sells the pouch. The item itself is always there, or characters who have one couldn't be loaded.</summary>
    public bool SellPouch => _values.SellPouch;
    public int PouchPrice => Math.Max(1, _values.PouchPrice);
    public int PouchLevel => Math.Clamp(_values.PouchLoyaltyLevel, 1, 4);
    public int PouchWidth => Math.Clamp(_values.PouchWidth, 1, 10);
    public int PouchHeight => Math.Clamp(_values.PouchHeight, 1, 20);

    private static Values Read(ISptLogger<Settings> logger)
    {
        var file = Path.Combine(Path.GetDirectoryName(typeof(Settings).Assembly.Location)!, "config.json");
        try
        {
            if (!File.Exists(file)) File.WriteAllText(file, Defaults);
            return JsonSerializer.Deserialize<Values>(File.ReadAllText(file), Lenient) ?? new Values();
        }
        catch (JsonException e)
        {
            logger.Error($"[Plant From Stash] config.json has a mistake in line {e.LineNumber + 1}, so the default settings are used: {e.Message}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.Error($"[Plant From Stash] config.json can't be read or made, so the default settings are used: {e.Message}");
        }
        return new Values();
    }

    private sealed record Values
    {
        public bool SellPouch { get; init; }
        public int PouchPrice { get; init; } = 500000;
        public int PouchLoyaltyLevel { get; init; } = 1;
        public int PouchWidth { get; init; } = 10;
        public int PouchHeight { get; init; } = 10;
        public List<string>? Items { get; init; }
    }
}
