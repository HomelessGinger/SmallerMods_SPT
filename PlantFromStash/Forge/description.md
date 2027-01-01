**Stop hauling quest items into raids.** When a task has you plant a marker, a camera or a toolset, leave it in your stash and plant it when you get there. It's used up like normal.

That's all it does at first. Two extras are there if you want them: a **weightless pouch** for people who'd rather bring their own (it's locked during raids, so it can't carry loot), and **infinite markers** for people who want it easier. Click a picture to see it larger.



**FIKA:** Tested with two players on Factory, both with the mod. The host and the player who joined could each plant for free, from their own stash and out of the pouch. please let me know if any FIKA issues arise and I will try to look into them.

---



[![Protecting a marker on Factory](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/2-protect-the-marker.jpg)](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/2-protect-the-marker.jpg)

## Plant From Stash {.tabset}

### General

#### Three ways to plant

- **From your stash (on at first).** Find or buy the item, leave it in your stash, and plant it when you get there. It's gone from your stash after the raid, like normal.
- **From the marker pouch (off at first).** Prefer to bring your own? Switch off planting from your stash and set `sellPouch` to `true` in `config.json` (see Settings), and Therapist sells a 10x10 pouch for 500,000 roubles. It fits in a special slot, neither the pouch nor what's in it weighs anything, and it's locked during raids.
- **Infinite markers (off at first).** Want it easier? Switch it on, and markers, cameras and the other planting devices are free.
- **No free loot space.** Nothing goes into the pouch during a raid, and things only come out when you plant them.
- **For every task that has you plant something you can own**, from markers and cameras to hoses, toolsets and fuel tanks.
- **Switches.** Turn planting from your stash and infinite markers on or off at any time in the F12 menu.

[![The marker pouch during a raid](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/4-pouch.jpg)](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/4-pouch.jpg)

[![Placing a marker on a tank](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/1-place-a-marker.jpg)](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/1-place-a-marker.jpg)

#### Good to know

- **Needs SPT 5.0.0** or a later 5.0 version. No other mods needed.
- It works with characters you already have.
- You still have to go to the right place, plant the item and wait there until the time is up. You only don't have to carry the item.
- With planting from your stash, only items for tasks you have or can start are used, and what you have with you comes first. Items you've locked in your stash stay there, and of several rifles it takes the one with the fewest parts on it.
- Markers only weigh nothing in the pouch. Outside it they have their normal weight.
- You keep the pouch and what's in it when you die, if it's in a special slot. It shows as a closed case: drop items on it, or right-click it and choose Open.
- All five devices have been tested in raids, and so have a hose, a toolset, a lighter, a figurine, a rifle and an ammo pack from the stash. If something doesn't work for a task, please report it.
- The mod makes no internet connections. It only talks to your own SPT server.

### Infinite markers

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
- **You choose the list.** Delete a device from `items` in `config.json` (see Settings), and you have to supply that one yourself. Add another item's ID, and that one is free too.

### Settings

#### The switches

Press F12 in the game and look for Plant From Stash.

[![The switches in the F12 menu](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/3-settings.jpg)](https://raw.githubusercontent.com/HomelessGinger/SmallerMods_SPT/main/PlantFromStash/Images/3-settings.jpg)

- **Plant from your stash** (on at first): if you don't have what a task wants with you, it comes from your stash.
- **Infinite markers** (off at first): markers, cameras, jammers, repeaters and hacking devices are free. The Infinite markers tab has the details.

With both off, you need to have everything with you, like in the normal game. The pouch is for this: set `sellPouch` to `true` below.

#### The pouch and the items

They're in `SPT_Runtime/user/mods/PlantFromStash/config.json`, which is made the first time the server starts. Restart the server and the game after changing something. Updates keep the file.

| Setting | What it does |
|---|---|
| `sellPouch` | `true`: Therapist sells the marker pouch. `false` at first. A pouch you already have keeps working either way. |
| `pouchPrice` | What Therapist wants for the pouch, in roubles |
| `pouchLoyaltyLevel` | The loyalty level you need with Therapist, 1 to 4 |
| `pouchWidth`, `pouchHeight` | How many slots the pouch has. Empty your pouches before you make them smaller. |
| `items` | What's free while infinite markers are on. Delete a line to supply that one yourself, or add an item's ID to make it free. |

### Install & uninstall

#### Install

1. Close the game and the SPT server.
2. Open the zip and drag the `BepInEx` and `SPT_Runtime` folders into your SPT folder (the one with `EscapeFromTarkov.exe`).
3. Start the server. It should say `[Plant From Stash] ready`.

With Fika, every player needs the mod, and so does the server.

#### Uninstall

1. **Take everything out of your marker pouches, and sell or throw away the pouches.** SPT doesn't know them without the mod.
2. Close the game and the server.
3. Delete `BepInEx/plugins/PlantFromStash` and `SPT_Runtime/user/mods/PlantFromStash`.

Tasks you finished stay finished.

### Help

#### Bug reports

Post in the comments here or open an [issue on GitHub](https://github.com/HomelessGinger/SmallerMods_SPT/issues). Include:

- your SPT version
- your other mods
- the task
- `BepInEx/LogOutput.log`
- the text from the server window

#### Credits

The items and their models belong to Battlestate Games and come from your own game. The code was written with AI assistance.

**Licence:** MIT

{.endtabset}
