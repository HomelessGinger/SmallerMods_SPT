using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace PlantFromStash.Server;

/// <summary>
/// The marker pouch: a case for what you plant for tasks, which fits in a special slot. The client half makes what's in it weigh nothing,
/// and keeps you from taking anything out of it during a raid.
/// </summary>
[Injectable(InjectionType.Singleton)]
public sealed class Pouch(Settings settings, Plantable plantable, TemplateTable templates, TradersTable traders, CustomItemService customItems)
{
    /// <summary>The client half has the same ID. Characters are saved with it, so it can never change.</summary>
    private static readonly MongoId Id = new("6b0c5d1e9a4f27c83e61d0a4");
    private static readonly MongoId Offer = new("6b0c5d1e9a4f27c83e61d0a6");
    private const string Grid = "6b0c5d1e9a4f27c83e61d0a5";

    /// <summary>The category of cases in the handbook.</summary>
    private const string Cases = "5b5f6fa186f77409407a7eb7";

    /// <exception cref="InvalidOperationException">SPT didn't take the item.</exception>
    public void Create()
    {
        var result = customItems.CreateItemFromClone(new NewItemFromCloneDetails
        {
            ItemTplToClone = ItemTpl.CONTAINER_SICC,
            NewId = Id,
            NewItemName = "item_container_marker_pouch",
            ParentId = BaseClasses.SIMPLE_CONTAINER,
            HandbookParentId = Cases,
            HandbookPriceRoubles = settings.PouchPrice,
            AddToFleaPriceDb = false,
            AddToWeaponShelf = false,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new()
                {
                    Name = "Marker pouch",
                    ShortName = "Markers",
                    Description = "A pouch for everything you plant or leave somewhere for tasks, from markers to toolsets. Fits in a special slot, and neither the pouch nor anything in it weighs anything. It's locked during raids: nothing goes in, and things only come out when you plant them.",
                },
            },
        }, typeof(Pouch).Assembly);
        if (!result.Success) throw new InvalidOperationException(string.Join(' ', result.Errors));

        var pouch = templates.Items[Id].Properties!;
        pouch.Width = 1;
        pouch.Height = 1;
        pouch.Weight = 0;
        pouch.CanSellOnRagfair = false;
        // It's for what you bring, not for what you find. The game has this one itself.
        pouch.CanPutIntoDuringTheRaid = false;
        // Like the marker itself: with Fika, others can't take it from your special slot when you're dead.
        pouch.Unlootable = true;
        pouch.UnlootableFromSlot = "SpecialSlot";
        pouch.UnlootableFromSide = [PlayerSideMask.Bear, PlayerSideMask.Usec, PlayerSideMask.Savage];
        pouch.Grids = [MakeGrid(pouch.Grids!.First())];
    }

    public void Sell()
    {
        var assort = traders[Traders.THERAPIST].Assort;
        assort.Items.Add(new Item
        {
            Id = Offer,
            Template = Id,
            ParentId = "hideout",
            SlotId = "hideout",
            Upd = new Upd { UnlimitedCount = true, StackObjectsCount = 999999 },
        });
        assort.BarterScheme[Offer] = [[new BarterScheme { Template = Money.ROUBLES, Count = settings.PouchPrice }]];
        assort.LoyalLevelItems[Offer] = settings.PouchLevel;
    }

    /// <summary>Lets everything that tasks have you plant into the pouch, also for tasks that other mods added.</summary>
    /// <returns>How many kinds of item that are.</returns>
    public int AcceptItems()
    {
        templates.Items[Id].Properties!.Grids!.First().Properties!.Filters = [new GridFilter { Filter = [.. plantable.Items], ExcludedFilter = [] }];
        return plantable.Items.Count;
    }

    /// <summary>Lets the pouch into every slot that takes a marker, also the ones that other mods added.</summary>
    /// <returns>How many slots that are.</returns>
    public int FitIntoSpecialSlots()
    {
        var count = 0;
        foreach (var slot in templates.Items.Values.SelectMany(item => item.Properties?.Slots ?? []))
        {
            foreach (var filter in slot.Properties?.Filters ?? [])
            {
                if (filter.Filter?.Contains(ItemTpl.SPECITEM_MS2000_MARKER) != true) continue;
                filter.Filter.Add(Id);
                count++;
            }
        }
        return count;
    }

    private Grid MakeGrid(Grid original) => original with
    {
        Id = Grid,
        Parent = Id,
        Properties = original.Properties! with
        {
            CellsH = settings.PouchWidth,
            CellsV = settings.PouchHeight,
            Filters = [new GridFilter { Filter = [.. settings.Items], ExcludedFilter = [] }],
        },
    };
}
