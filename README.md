# Defense Manager

One panel for the traps and barricades outside your home.

Keeping your outdoor defenses up means walking to each one and clicking through its menu. Defense Manager lists them all in one panel: repair every damaged one in one press, clear away the broken ones, or repair and remove them one by one. It can also switch your electrical defenses on and off for you: on during waves and while zombies are at the base, on only when a zombie comes near, or always on. And it can let the Mechanical Chainsaw and the High-Speed Chainsaw hit crawler zombies, which dodge them every time in the base game. Lower their dodge chance in the settings.

## Features

- **Panel key**: unbound by default. Set `PanelKey` in the config to open and close the panel from the keyboard at home in a loaded game, past the prologue. `Esc` or the close button in the top-right corner closes it. The key does nothing while you type in a text box.
- **HUD button**: a shield at the top of the tool column in the bottom-left corner of the screen, above the game's buttons there. It opens and closes the panel, and hovering it shows "Defense Manager" (with the panel key, if you set one) and "Repair or remove your outdoor defenses". It only shows at home in a loaded game past the prologue, so it is hidden on expeditions, and it hides with the rest of the column on the Layout screen.
- **Layout screen buttons**: while the game's Layout screen is open, three buttons sit at the top middle of the screen, styled like the other buttons on that screen: **Repair all (n)**, **Clear all broken (n)** and **Defense list** (with the panel key in brackets, if you set one). The first two do exactly what the panel's buttons of the same name do. Defense list opens the panel. When the buttons are greyed out, the reason shows under them. They can be turned off in the config.
- **Repair all (n)**: queues a repair for every damaged defense your materials cover (n is how many it would repair now). The character goes to the nearest one first, then the next nearest, so the round does not zigzag across the yard. A defense the remaining materials cannot cover is skipped and the round goes on to the next one they can.
- **Clear all broken (n)**: queues the removal of every broken defense, nearest first. A broken defense you already queued for repair is kept: you chose to fix it.
- **Yard tab**: your yard as its real grid of squares, row 1 against the house and the highest row at the road side, with the house's doors and windows along the wall. Each defense sits on the square it stands on, colored by its state (Broken, Damaged or Intact). A defense that covers more than one square shows on each of them. Squares you have not unlocked yet are marked with their Survival Points price. A defense on no square shows in a **Not on the grid** strip under the yard.
- **Repairs list**: beside the yard, every defense that needs repair is listed worst first under the **Repair all** button, each with its condition and repair cost. A defense already queued shows "Repair queued" or "Removal queued".
- **Click a defense** on the grid or in the list to see its name, where it stands, its condition, its repair cost, and a **Repair** and a **Remove** button. An electrical defense also shows whether its power is on and its power mode. **Back** returns to the list.
- **Ammo**: a defense that takes ammo or fuel shows how much is left out of its full load, how much you have at home, and a **Reload** button. **Reload all (n)** beside the yard fills every one that has room and that you have ammo for. Reloading works during waves too, as it does in the game.
- **Upgrades**: click a defense that can be upgraded to see what it turns into, how its stats change and what it costs. **Upgrade** asks once, then queues the same upgrade as the defense's menu. A damaged defense costs its repair on top, and comes out of the upgrade at full condition.
- **Stats**: every defense shows its numbers, such as attack, how often it strikes, range and power used per hit, with the next level's number beside each.
- **All defenses tab**: every defense you have, grouped by type, with a search box and filters: Needs repair, Broken, Low on ammo, Queued, Uses power and Can be upgraded. Each filter shows how many defenses it has.
- **Install from the panel**: click an empty square of yours and the panel lists the defense packages lying in your yard's package spots and, with [Package Bank](https://www.nexusmods.com/survivallog/mods/79) 0.5.0 or newer, the ones in the bank, with how many of each. **Install** sends the character to install that defense on the square, just like installing from the package. A package in the yard is used first. If there is none, one is taken out of the bank onto a free yard package spot and installed. With nothing to install, the panel tells you to use the Layout screen.
- **Buy and move from the panel**: off by default. Turn it on with `LayoutActions` under Panel in the config, or with **Buy and move from the panel** on the Settings tab. Then click a square that is not yours yet to see its price and your Survival Points. Press **Buy** and confirm once, and it is the same purchase as on the Layout screen. When a square can't be bought yet, Buy is greyed out and the reason shows: not enough Survival Points, the Defense level it unlocks at, a square that isn't next to one you own, or a zombie wave. Click a defense on the grid and press **Move**, then click one of your squares to plan the move there. To change your mind before you pick a square, press **Stop moving** or click the defense again. Installs and moves go into the same plan queue the Layout screen uses, so it shows them too. Planned ones show dashed on the grid and are listed under **Planned** beside the yard, each with a **Cancel**. During a zombie wave, Move waits unless `AllowDuringWaves` is on. Cancel always works.
- **Work during waves**: `AllowDuringWaves` in the config, or **Work during waves** on the Settings tab, lets you repair, remove, install and move defenses while a zombie wave is on, from the panel and from the game's menus and Layout screen. It is off by default, as in the base game. Robot repairs and expeditions still wait for the wave to end.
- **Unlocks from day one**: three settings, all off by default, give the house's door and window upgrades from the first day of a story run instead of on the game's days. `DoorUpgradesFromDayOne` gives the door's Advanced Repair and Advanced Reinforce with the Door Repair Kit and All-Purpose Strengthener recipes (day 2 and day 5 in the base game). `WindowUpgradesFromDayOne` gives the window's Advanced Repair, Advanced Reinforce and Reinforce Window with the Window Repair Kit and All-Purpose Strengthener recipes (days 13 and 14). `FortificationsFromDayOne` gives Reinforce Fortifications on doors and windows and lets the craft table make Fortification Reinforcement Components (day 54). Turning one off takes back what the mod gave, but never what the game has given by then. Endless runs already start with all of it, and so does the Veteran on his first day. Challenge and tutorial runs are left alone.
- **Click a row number** to see that row: how many defenses and squares of yours it has, what the rest cost, and **Repair row n (count)**, which repairs every damaged defense in that row the way Repair all does. Click a square that is not yours to see its price.
- **Buttons say why not**: a button that would be refused is greyed out and the reason shows under it: "Needs 3 more Wood", the game's reason, or "Repair queued: let it finish or cancel it first".
- **Remove without a confirmation box**: Remove queues the same removal as the defense's menu, but skips the confirmation box.
- **Short of materials**: when your materials do not cover every repair, a line under Repair all names each material you are short of as free / needed. Free is what you have left after the repairs already queued. Needed is what the other repairs would take.
- **Clear messages**: after each press a line says what was queued and what was left and why. Repair all names up to three defenses that are short of materials and exactly what each is missing. When the panel is closed, the message shows as a short pop-up instead.
- **Power modes for electrical defenses**: the mod switches each electrical defense's power for you, in one of four modes (see [Power modes](#power-modes)). Click one to see whether its power is on and to pick its own mode. The **Power** tab sets the mode for every defense of a type.
- **Targets**: choose who a defense attacks first when several zombies are in range: the nearest, crawlers, the biggest, the weakest or the fastest (see [Targets](#targets)). Click a defense to set that one, or use the **Targets** tab to set every defense of a type.
- **Settings tab**: the Layout screen buttons, the default power mode, the default target, the Proximity range, the crawler dodge chances, the device attack rate, Work during waves, Buy and move from the panel and the three Unlocks can be changed in the panel, and are saved to the config at once. The panel key shows there but is changed in the config.
- **Game hotkeys paused**: the game's hotkeys are off while the panel is open and come back when it closes, so keys you press in the panel do not reach the game.
- **Device attack rate**: `DeviceAttackRate` in the config sets how often defense devices strike. 2 strikes twice as often. A powered device uses power on every strike, so a faster rate uses more power. The default is 1, the normal rate.
- **Crawlers can be hit by the chainsaw**: in the base game crawler zombies always dodge the Mechanical Chainsaw and the High-Speed Chainsaw, so those blades never hit them. The Lethal Chainsaw hits them already. `CrawlerDodgeChance` and `ArmoredCrawlerDodgeChance` set the chance for each kind of crawler, from 0 (every hit lands) to 1 (they always dodge, like in the base game). The default is 1. Set 0.25 and they dodge it only a quarter of the time.
- **UI size**: with Exiled's Toolkit 0.51.0 or newer, its UI size setting (`UiScale`) draws the panel and its pop-up messages bigger or smaller, as far as the panel still fits on the screen. The HUD button and the Layout screen buttons keep the game's size, like the game's buttons around them. With Toolkit 0.11.0 or newer, Defense Manager's `UiScale` under Interface sets a size for this mod alone. At 0, the default, it follows the Toolkit's.
- **Log file**: every press and what came of it is written to `BepInEx\defense-manager.log`.

Every repair, reload, upgrade and removal is the same action the defense's menu queues, so walking, timing and material use work as usual. Only defenses outside your home are listed. Doors and windows are not touched.

With the Unlocks settings off, Defense Manager writes nothing into your save file. The Unlocks add the game's normal unlocks to the run, which the game saves, plus a marker for each so the mod knows what it gave. Power and target settings are kept outside the save, for each save, in `com.dev.survivallog.defensemanager.power.txt` and `com.dev.survivallog.defensemanager.targets.txt` in `BepInEx\config`. The repairs, reloads, upgrades and removals it queues are real: they use your materials and take defenses down, exactly as if you had used each defense's menu. You can remove the mod at any time. Your defenses stay as they are, and each electrical defense keeps the power state the mod last switched it to, because the game saves that switch.

## Hotkeys

| Key | What it does |
| --- | --- |
| `Esc` | Closes the panel. |

The panel key (`PanelKey`) is unbound by default: the HUD button opens the panel. Set a key in the config to open it from the keyboard too. It does nothing while you type in a text box.

The mod's panel, buttons and messages follow the game's language: English, Chinese, Korean, Japanese, Russian, French or Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's `Language` setting. Defense and material names, and the game's refusal reasons, come straight from the game.

## How it works

Repairs and removals join the end of your character's action queue, so actions you queued yourself stay and run first. Pressing Repair all or Clear all broken again while an earlier batch is still queued lines up only what that batch did not cover, and says how many are still queued from before. If the game is ever set to replace your queued actions instead of adding to them, and you have actions queued, a press does nothing but say "Finish or cancel your queued actions first.", so your actions are never thrown away.

Costs, the materials you have, and the game's repair check are all read at the moment you press. Repair all keeps back the materials the repairs already queued will need.

### Power modes

Each electrical defense runs in one of four modes:

- **Wave only**: on during zombie waves and while zombies are at the base, such as a stray one between waves, off otherwise.
- **Proximity**: on while a living zombie is within `ProximityRange` (15 m by default, measured along the ground), and off once no zombie has been in range for 10 minutes of game time.

Neither mode counts the few zombies that wander by the front door between waves. They never attack, and they join the next wave like any other zombie.
- **Always on**: always on.
- **Default**: the mod leaves the defense alone, and the game's power switch decides, as if the mod were not installed.

The mode comes from three levels, and the first one that has a setting wins:

1. **This defense**: picked when you click the defense on the grid. **Same as every (name) (mode)** means it has no setting of its own and follows its type.
2. **Its type**: picked on the **Power** tab, and shared by every defense of that type in this save. **Global (mode)** means the type has no setting and follows the global mode. The tab also lists every defense of that type set on its own, with **Follow the type** to clear its setting.
3. **Global**: `DefaultMode` in the config or **Default power mode** on the Settings tab, **Wave only** unless you change it.

The mode picked shows highlighted. A setting belongs to the defense's type and the spot it stands on, so a defense you take down and build again in the same place keeps it. A defense you upgrade keeps its own setting too. Each level is a type of its own on the Power tab, so a setting for the Electric Trap type does not carry over to the Reinforced Electric Trap.

The Electric Shield on Electric Traps and their upgrades only charges while the trap is on, and the Ammo Depot only refills your weapon stations while it is on. Set them to **Always on** if you want that between waves too.

The mod checks the defenses about twice a second whenever a game is loaded, with the panel open or closed and while you are away from home. It only switches a defense when its power is not already where the mode wants it, and each switch is written to the log with the reason. Only electrical defenses that are whole and working are switched: a broken one, or one the game counts as not working, is left as it is, and the panel says so when you click it. Settings are kept for each save, so a game is only switched once it has been saved.

### Targets

Every defense that has to choose between zombies can be told who goes first:

- **Nearest first**: the closest zombie.
- **Crawlers first**: crawlers before anything that walks.
- **Biggest first**: the zombie with the highest full health.
- **Weakest first**: the zombie with the least health left. A gun stays on the one it picked until it is dead or out of range.
- **Fastest first**: the quickest zombie.
- **Default**: the game picks, as if the mod were not installed.

When two zombies are equal, the nearer one goes first. Zombies the defense can never hit go last, such as crawlers for a chainsaw they always dodge.

It works like the power modes. A defense's own setting wins, then its type's setting on the **Targets** tab, then `DefaultTarget` in the config or **Default target** on the Settings tab. All of them start on Default. A defense you upgrade keeps its own setting.

The choice shows for guns and for defenses that can only hit a few zombies at a time. A defense that hits everyone in range has nothing to choose, so it isn't listed. The same goes for modded weapons that sweep an area or chain from zombie to zombie.

The game's guns have a button of their own in their menu, for Nearest First or Biggest First. That button works while the gun is on Default here. Any other choice here beats it. A zombie you mark for a gun by hand always goes first.

Range, damage, ammo and the time a gun takes to aim stay the same.

## Known issues and limits

- By default nothing can be repaired, removed or installed during a zombie wave, as in the base game. The panel says so and its buttons wait. Turn on `AllowDuringWaves` to work during waves.
- The Unlocks only give early what the game gives later. The story events still happen on their days. What they gave stays in the save if you remove the mod. Turning an Unlocks setting off in an endless run does nothing, since the mod never gives anything there.
- Install takes one defense at a time: while one is being installed, the next waits. It joins your action queue the same way an install from the package's menu does.
- On an expedition the panel, the HUD button and the Layout buttons are hidden and the panel key does nothing, since your defenses are back home. They come back when you return home.
- The game is paused while the Layout screen is open, so repairs and removals you queue there wait. The character starts on them when you leave Layout (or, if you had paused the game before opening Layout, when you unpause). The message after each press says so.
- The Layout buttons sit at the top middle of the screen. If they cover something you need on your screen size, turn them off with `LayoutControls` in the config. The HUD button and the panel key, if you set one, still work.
- If something else uses the materials before the character reaches a defense, the game decides what happens to that repair.
- Nearest is measured in a straight line from where the character stands. The path they walk can be longer.
- The walking order only applies to Repair all, Repair row and Clear all broken.
- Repair row counts a defense as in a row by the squares it covers, so a defense in the Not on the grid strip is only repaired by Repair all or by itself.
- A queued repair or removal cannot be cancelled from the panel. Cancel it from the game's action queue.
- Robot repair is not included.
- A removal you did not mean can be cancelled from the action queue before the character gets to it, like any other queued action. There is no confirmation box.
- A defense in any mode but Default is switched back to what its mode wants within a second if you flip its power by hand from its menu. Set it to Default to switch it yourself.
- Nothing is switched while the Layout screen is open or while the game locks its power switches.
- Repairing an electrical defense makes the game switch it on, which costs one tick of power even when its mode has the mod switch it off again straight after.
- Power and target settings belong to a save file. A game that carries on under a new save file name, such as after an ending or in endless mode, starts with no defense or type settings of its own.
- Target settings do nothing in a new game until it has been saved once.
- The power modes do not show, and nothing is switched, in a new game until it has been saved once.

## Requirements

- Survival Log 1.3.26018. Built for this version. A game update can break it until the mod is updated.
- The [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12), the BepInEx 6 (IL2CPP) build for the game.
- Optional: [Package Bank](https://www.nexusmods.com/survivallog/mods/79) 0.5.0 or newer. With it, the panel can install defenses straight from the bank.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.51.0 or newer. Defense Manager does not load without it. It keeps the panel key quiet while you type, shows results as toasts while the panel is closed, applies settings changed on the Mod Manager's Mods screen without a restart, lays out the HUD's tool buttons four high, in columns, when there are more than four, and its UI size setting sizes the panel.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `DefenseManager-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-DefenseManager/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/54).
4. Extract the zip into the game folder (the folder with `SurvivalLog.exe`). It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\DefenseManager.dll`

## Uninstall

Delete `DefenseManager.dll` from the `BepInEx\plugins` folder. For a clean slate, also delete `BepInEx\config\com.dev.survivallog.defensemanager.cfg`, `BepInEx\config\com.dev.survivallog.defensemanager.power.txt`, `BepInEx\config\com.dev.survivallog.defensemanager.targets.txt` and `BepInEx\defense-manager.log`.

Each electrical defense stays in the power state the mod last switched it to, because the game saves that switch. Switch any you want changed from the defense's menu.

## Configuration

Settings live in `BepInEx\config\com.dev.survivallog.defensemanager.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. Every setting changed on the Mods screen takes effect at once. All but `PanelKey` can also be changed on the panel's Settings tab, which saves to the same file and also takes effect at once. With Exiled's Toolkit 0.51.0 or newer, each world can keep its own value for every setting in Combat and Unlocks. Pick them for a new world in Customizable Difficulty, or change them for the world you are playing on the Mods screen. If the world has its own value for a setting, the panel's Settings tab changes it for that world only. Other settings change for every world. Each setting in the cfg file is explained in English and Simplified Chinese. See [CONFIG.md](CONFIG.md) for every setting.

## Troubleshooting

Tested on Survival Log 1.1.19611 with BepInEx `6.0.0-be.788`.

Check `BepInEx\LogOutput.log` for `===== Defense Manager 0.14.0 started, device attack rate 1`, followed by `key None, Layout controls on` and `power default WaveOnly, proximity range 15 m` (the words change with your settings, and a setting changed on the Mods screen writes its line again). The same lines, plus one line for every press saying what was queued and why anything was left, and one for every power switch with its reason, are in `BepInEx\defense-manager.log`, which survives restarts.

If an electrical defense is not switched, click it in the panel: a broken or not working defense is left alone, and a defense in Default mode is left to the game. If no defense shows power modes, look in `BepInEx\defense-manager.log` for a line about the power settings.

If the panel key does nothing, check that you set one in the config (it is unbound by default), that you are at home in a loaded game past the prologue, that you are not typing in a text box, and that no other mod uses the same key. The HUD button works either way.

If the Layout buttons do not show, check that `LayoutControls` is `true` in the config and that you are at home in a loaded game past the prologue. They can take a second to appear after Layout opens.

## Changelog

- 0.14.0: choose who your defenses attack first, for one defense, a type or all of them.
- 0.13.2: now in Spanish too. This is a machine translation. For Spanish you need Exiled's Toolkit 0.53.1 or later.
- 0.13.1: Reload is off while a defense waits for its upgrade.
- 0.13.0: a new look, Reload and Upgrade buttons, each defense's stats, and an All defenses tab with search and filters.
- 0.12.0: with `LayoutActions` on, buy squares, move defenses and cancel planned installs and moves from the panel's Yard tab.
- 0.11.0: each world can keep its own combat and unlock settings, and `DeviceAttackRate` takes effect at once, on the devices already built too.
- 0.10.0: three Unlocks settings give the door, window and Reinforce Fortifications upgrades from day one.
- 0.7.0: a new panel: the yard as its real grid of squares, Repair row, a Power tab for each type's power mode, a Settings tab, and a warm gold look.
- 0.6.0: settings can be changed on the Mod Manager's Mods screen without a restart (all but `DeviceAttackRate`). Works with Exiled's Toolkit 0.4.0 or newer, which is optional.
- 0.5.0: new config setting `DeviceAttackRate` sets how often defense devices strike.
- 0.4.0: the Mechanical Chainsaw now hits crawler zombies, which used to dodge it every time. They dodge it 25% of the time by default. New config settings `CrawlerDodgeChance` and `ArmoredCrawlerDodgeChance`.
- 0.3.3: Repair and Repair all no longer assume every repair costs 10 stamina. Repairs often cost less, so Repair all used to stop short. Now repairs are only held back when you have less than the 10 stamina a repair needs to start, and not at all when actions you queued run first. If your stamina runs out partway, the game refuses the rest.
- 0.3.2: the panel, the HUD button's tip, the Layout buttons and every message are now in Simplified Chinese when the game is.
- 0.3.1: Repair and Repair all now work. Before, every repair was refused as "can't be repaired right now" even when the game would allow the repair. Repair all also lines up only as many repairs as your stamina covers (each needs 10), so none are refused partway through.
- 0.3.0: power modes for electrical defenses (Wave only, Proximity, Always on, Default), set for each defense, for each type, or for all in the config. New config settings `DefaultMode` and `ProximityRange`.
- 0.2.2: plainer setting descriptions in the config file, now also in Simplified Chinese.
- 0.2.1: the panel, HUD button, Layout buttons and F7 are off on expeditions.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). You can also post in the Posts tab of the mod's Nexus Mods page. When reporting a bug, attach `BepInEx\LogOutput.log` and `BepInEx\defense-manager.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

A Survival Log wiki with detailed documentation for all of my mods is coming soon.

## Build

This is a BepInEx 6 IL2CPP plugin. It compiles against BepInEx and the game's IL2CPP interop assemblies, so a game install with BepInEx set up and started once is required. Those assemblies come from the game and are not part of this repo. The .NET 8 SDK is required.

```
dotnet build src/DefenseManager -c Release -p:GameDir="C:\path\to\Survival Log"
```

`GameDir` is the game folder. The default in the project file is a local path you will almost certainly need to override. The output DLL is at `src\DefenseManager\bin\Release\DefenseManager.dll`.

The unit tests cover the pure rules (which defenses each button acts on, the walking order, the material budget, the panel view, the Layout buttons, the messages, and the power modes and settings) and need nothing from the game:

```
dotnet test tests/DefenseManager.Tests
```

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).
