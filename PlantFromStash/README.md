# Plant From Stash (+ Infinite Markers)

**Stop hauling quest items into raids.** When a task has you plant a marker, a camera or a toolset, leave it in your stash and plant it when you get there. It's used up like normal.

That's all it does at first. If you'd rather bring your own, you can switch on a weightless pouch that Therapist sells, and if you want it easier, infinite markers.

## What you get

- **From your stash (on at first).** Find or buy the item, leave it in your stash, and plant it when you get there. It's gone from your stash after the raid, like normal.
- **From the marker pouch (off at first).** Prefer to bring your own? Switch off planting from your stash and set `sellPouch` to `true` in `config.json`, and Therapist sells a 10x10 pouch for 500,000 roubles. It fits in a special slot, neither the pouch nor what's in it weighs anything, and it's locked during raids.
- **Infinite markers (off at first).** Want it easier? Switch it on, and markers, cameras and the other planting devices are free.
- **No free loot space.** Nothing goes into the pouch during a raid, and things only come out when you plant them.
- **For every task that has you plant something you can own**, from markers and cameras to hoses, toolsets and fuel tanks.
- **Your numbers.** If the pouch is for sale, its price, loyalty level and size, and the list of infinite items, are in one file.

## Infinite markers

Off at first. Switch it on in the F12 menu, and you can plant these five devices without owning any:

| Device | Tasks | For example |
|---|---|---|
| MS2000 Marker | 36 | Big Customer, Oil Run, Wet Job - Part 2 |
| WI-FI Camera | 10 | The Walls Have Eyes, Informed Means Armed |
| Signal Jammer | 4 | Signal - Part 3, Ill-Wisher |
| Local network hacking device | 3 | Wiring the Vessel |
| Radio repeater | 1 | Network Provider - Part 2 |

- **No limit.** Plant as many as your tasks want, in one raid or in many.
- **Nothing is used up.** If you do have some of these with you or in your stash, you keep them.
- **Only for planting.** You don't get the items themselves, so there's nothing to sell or to hand in for a task.
- **Ordinary items aren't free.** For a hose, a toolset, a figurine or a rifle you still need the real thing, from your stash, the pouch or your inventory.
- **You choose the list.** Delete a device from `items` in `config.json`, and you have to supply that one yourself. Add another item's ID, and that one is free too.

## Installing

Needs SPT 5.0.0 or a later 5.0 version, and no other mods.

1. Close the game and the SPT server.
2. Download `PlantFromStash-1.0.1.zip` from [Releases](https://github.com/HomelessGinger/SmallerMods_SPT/releases?q=PlantFromStash) and drag its `BepInEx` and `SPT_Runtime` folders into your SPT folder (the one with `EscapeFromTarkov.exe`).
3. Start the server. It should say `[Plant From Stash] ready`.

It works with characters you already have.

To uninstall, **first take everything out of your marker pouches and sell or throw away the pouches**, because SPT doesn't know them without the mod. Then close the game and the server, and delete `BepInEx/plugins/PlantFromStash` and `SPT_Runtime/user/mods/PlantFromStash`. Tasks you finished stay finished.

## Settings

**The switches.** Press F12 in the game and look for Plant From Stash.

| Switch | At first | On | Off |
|---|---|---|---|
| Plant from your stash | On | If you don't have what a task wants with you, it comes from your stash. | You need to have it with you, like in the normal game. The pouch is for this (`sellPouch` below). |
| Infinite markers | Off | The five devices above are free. | You need your own. |

**Everything else** is in `SPT_Runtime/user/mods/PlantFromStash/config.json`, which is made the first time the server starts. Restart the server and the game after changing it.

| Setting | What it does |
|---|---|
| `sellPouch` | `true`: Therapist sells the marker pouch. `false` at first. A pouch you already have keeps working either way. |
| `pouchPrice` | What Therapist wants for the pouch, in roubles. 500000 at first. |
| `pouchLoyaltyLevel` | The loyalty level you need with Therapist, 1 to 4. |
| `pouchWidth`, `pouchHeight` | How many slots the pouch has. 10 by 10 at first. Empty your pouches before you make them smaller. |
| `items` | What's free while infinite markers are on: the five devices at first. Delete a line to supply that one yourself, or add an item's ID to make it free. |

Updating the mod keeps this file.

## Good to know

- You still have to go to the right place, plant the item and wait there until the time is up. You only don't have to carry the item.
- With planting from your stash, only items for tasks you have or can start are used, and what you have with you comes first. Items you've locked in your stash stay there, and of several rifles it takes the one with the fewest parts on it.
- Things you find during a raid for a task itself, such as a letter you have to pick up and leave somewhere, work as usual.
- If the game crashes before the raid is over, you still have the item, and the task still wants it.
- A marker, jammer or repeater is visible while you protect it and disappears when it's done. Cameras don't show up after you leave them, and they don't in the normal game either.
- You can't pick a free marker up again.
- All five devices have been tested in raids, and so have a hose, a toolset, a lighter, a figurine, a rifle and an ammo pack from the stash. If something doesn't work for a task, please report it.
- Markers only weigh nothing in the pouch. Outside it they have their normal weight.
- You keep the pouch and what's in it when you die, if it's in a special slot. It shows as a closed case: drop items on it, or right-click it and choose Open.
- **Fika:** Tested with two players on Factory, both with the mod. The host and the player who joined could each plant for free, from their own stash and out of the pouch. That's all that was tested, so please report problems. Every player needs the mod, and so does the server. Other players can't see your free marker while you protect it.
- The mod makes no internet connections. It only talks to your own SPT server.

## Help and bug reports

Open an [issue](https://github.com/HomelessGinger/SmallerMods_SPT/issues) that starts with "Plant From Stash", with your SPT version, your other mods, the task, `BepInEx/LogOutput.log` and the text from the server window.

## Building

You need the .NET 10 SDK and an SPT 5.0.1 install that has been started at least once (BepInEx creates `BepInEx/interop` on the first start).

In this folder:

```
dotnet build Client -c Release -p:SptRoot="C:\SPT"
dotnet build Server -c Release -p:SptRoot="C:\SPT"
python package.py
```

`package.py` writes `PlantFromStash-1.0.1.zip`.

This makes a mod for the SPT version you have, or newer. To make one that also loads on an older version, add `-p:SptRefs="..."` with a folder that has that version's `SPT_Runtime/SPTarkov.*.dll` and `BepInEx/plugins/sptushonka/SPTushonka.Common.dll`. The releases are made with the ones of 5.0.0.

- `Client`: BepInEx plugin. Lets you plant without having the item with you, and makes the pouch weightless and locked during raids.
- `Server`: SPT server mod. Adds the pouch, sells it at Therapist if you want that, takes what you planted out of your stash and reads `config.json`.

## Credits

The items and their models belong to Battlestate Games and come from your own game. The code was written with AI assistance (Claude).

**Licence:** MIT
