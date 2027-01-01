using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace PlantFromStash.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.homelessginger.plantfromstash";
    public string Name { get; init; } = "PlantFromStash";
    public string Author { get; init; } = "homelessginger";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.1");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public bool? IsBundleMod { get; init; } = false;
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; }
}

/// <summary>New items have to be there before SPT loads the characters, or it doesn't know what they carry.</summary>
[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public sealed class PouchLoader(Pouch pouch, Settings settings, ISptLogger<PouchLoader> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            pouch.Create();
            if (settings.SellPouch) pouch.Sell();
        }
        catch (Exception e)
        {
            logger.Error($"[Plant From Stash] couldn't add the marker pouch: {e}");
        }
        return Task.CompletedTask;
    }
}

/// <summary>Late, so that special slots and tasks added by other mods are there too.</summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1000)]
public sealed class PlantFromStashMod(Pouch pouch, Settings settings, ISptLogger<PlantFromStashMod> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var items = pouch.AcceptItems();
        var slots = pouch.FitIntoSpecialSlots();
        logger.Success($"[Plant From Stash] ready: {items} kinds of item can be planted from your stash, {settings.Items.Count} can be infinite. {(settings.SellPouch ? $"Therapist sells the marker pouch for {settings.PouchPrice} roubles" : "The marker pouch isn't for sale (sellPouch in config.json)")}, it fits in {slots} slots.");
        return Task.CompletedTask;
    }
}
