# Changelog

## 0.14.0

- New: choose who your defenses attack first: the nearest zombie, crawlers, the biggest, the weakest or the fastest. Set it for one defense when you click it, for a whole type on the new Targets tab, or for all of them with Default target on the Settings tab. It works for guns and for anything else that can only hit a few zombies at a time. Everything starts on Default, so nothing changes until you pick something.
- Made for Survival Log 1.3.26018.

## 0.13.2

- Now in Spanish too. This is a machine translation. For Spanish you need Exiled's Toolkit 0.53.1 or later.

## 0.13.1

- Fixed: Reload could be pressed on a defense that was queued for an upgrade. The upgrade replaces the defense, so that reload did nothing. The button is now off and says why, and Reload all skips it.

## 0.13.0

- A new look for the panel, matching Cooking Hub and Crafting Hub.
- New: defenses that take ammo or fuel show how much is left. Reload one, or press Reload all to fill every one you have ammo for.
- New: upgrade a defense from the panel. It shows what the upgrade costs and how each stat changes, and asks once before it starts.
- New: every defense shows its stats, such as attack, range and how often it strikes.
- New: an All defenses tab lists every defense by type, with a search box and filters.
- Needs Exiled's Toolkit 0.51.0 or newer.
- Made for Survival Log 1.3.25706.

## 0.12.16

- Made for Survival Log 1.3.25706.
- Fixed: on 1.3.25706, moving a turned Wire Mesh or Fuel Trench from the panel put it down unturned.

## 0.12.15

- Made for Survival Log 1.2.25264.
- Fixed: on 1.2.25264, buying a yard square from the panel and showing the yard grid no longer worked. Squares you have picked on the Layout screen stay picked when you buy one from the panel.

## 0.12.14

- Made for Survival Log 1.2.24806.
- The Korean, Japanese, Russian and French translations now come with this mod. Before, they came with Exiled's Toolkit. Get Exiled's Toolkit 0.47.0 or later with this version.

## 0.12.13

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.38.0 or newer.
- In Chinese, lists of packed defenses and of short materials use the Chinese list comma, and the note on an empty square no longer puts a space between its two sentences.

## 0.12.12

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.38.0 or newer.
- A square that costs 1 Survival Point says "1 Survival Point" where it said "1 Survival Points".

## 0.12.11

- Made for Survival Log 1.2.24510.
- Much less lag with a lot of defenses while the panel or the Layout bar is open. The mod asks the game far less each second, and the panel only redraws the parts that changed.
- Switching electrical defenses on and off costs less with a lot of defenses too. With every power mode set to Default, the mod skips that check entirely.

## 0.12.10

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.38.0 or newer.
- Cleaned up how the mod keeps its text, so it can be translated. Nothing you see changes.

## 0.12.9

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.34.0 or newer.
- Cleaned up how the mod keeps its text, so it can be translated. Nothing you see changes.

## 0.12.8

- Made for Survival Log 1.2.24330.
- A defense that covers more than one square now shows on each of them on the Yard tab. Repair row counts it in every row it reaches, and the panel no longer tries to install on a square under it.
- Fixed: a defense you upgrade now keeps the power mode you set for it, instead of switching to its type's mode.
- Wave only and Proximity no longer count the zombies that wander by the front door between waves. They never attack, and before this they kept those defenses on all day.
- The crawler dodge chances also cover the new High-Speed Chainsaw, which crawlers dodge every time in the base game. The Lethal Chainsaw already hits them.
- Fixed: on a Veteran run, turning an Unlocks setting off no longer takes away the door and window upgrades his story gives him on day 1.

## 0.12.7

- Made for Survival Log 1.2.24311.
- Square prices on the Yard tab now count your discounts, the same as the Layout screen.
- A square that isn't next to one you own shows why it can't be bought yet, since the game now only sells squares next to yours.
- Fixed: the device attack rate was lost on devices from a loaded save and on devices that got a part put in or taken out.

## 0.12.6

- The power check makes less garbage for the game to clean up.
- Made for Survival Log 1.1.21671.

## 0.12.5

- The Unlocks settings are checked when a save loads, when a trip starts and when you change one, instead of every 5 seconds.
- Made for Survival Log 1.1.21671.

## 0.12.4

- Fixed: after loading another character's save, the Yard tab could keep showing the last home's grid until the game was restarted.
- Made for Survival Log 1.1.21671.

## 0.12.3

- Fixed: the Yard tab showed no grid when playing as the Female College Student or the Warehouse Manager. It only knew the Wage Slave's yard.
- The Warehouse Manager's yard wraps round a corner of the warehouse, so the grid shows that shape, with blank space where the warehouse stands. Its rows follow the lines of squares, so the row panel there doesn't say how far a row is from the house.
- The door and window above the grid are now the ones on the wall facing the yard, in every home.
- Made for Survival Log 1.1.20719.

## 0.12.2

- Clearer wording in the log.
- Made for Survival Log 1.1.20719.

## 0.12.1

- Clearer wording in the settings, the panel and the messages after each press.
- Made for Survival Log 1.1.20719.

## 0.12.0

- New: `LayoutActions` under Panel, off by default, lets you buy squares and move defenses from the panel's Yard tab. Turn it on in the config or with **Buy and move from the panel** on the Settings tab.
- Click a square that is not yours yet to see its price and your Survival Points. **Buy** asks once, then does the same purchase as the Layout screen. When a square can't be bought yet, the reason shows: not enough Survival Points, the Defense level it unlocks at, or a zombie wave.
- Click a defense and press **Move**, then click one of your squares to plan the move there.
- Installs and moves go in the same plan queue as the Layout screen. Planned ones show on the grid and in a **Planned** list beside the yard, each with a **Cancel**.
- Made for Survival Log 1.1.20719.

## 0.11.2

- `CrawlerDodgeChance` and `ArmoredCrawlerDodgeChance` now default to 1, like the base game, so crawlers keep dodging the Mechanical Chainsaw until you lower them. A value you already saved is kept.
- Setting a dodge chance back to 1 now makes crawlers dodge every time again, right away.
- Made for Survival Log 1.1.20719.

## 0.11.1

- Now uses Exiled's Toolkit for its shared parts, so it needs Exiled's Toolkit 0.19.0 or newer.
- Made for Survival Log 1.1.20719.

## 0.11.0

- Each world can keep its own combat and unlock settings: `CrawlerDodgeChance`, `ArmoredCrawlerDodgeChance`, `DeviceAttackRate`, `AllowDuringWaves`, `DoorUpgradesFromDayOne`, `WindowUpgradesFromDayOne` and `FortificationsFromDayOne`. With Exiled's Toolkit 0.17.0 or newer, pick them for a new world in Customizable Difficulty, or change them for the world you are playing on the Mod Manager's Mods screen. If the world has its own value for a setting, the panel's Settings tab changes it for that world only. Other settings change for every world. The Controls, Power and Interface settings are the same for every world.
- `DeviceAttackRate` now takes effect at once, from the Mods screen and from the panel's Settings tab, and reaches the defense devices already built.
- Made for Survival Log 1.1.20151.

## 0.10.0

- **Warning:** needs Exiled's Toolkit 0.12.0 or newer. Update the Toolkit first.
- New: three settings under Unlocks, all off by default, give the house's upgrades from the first day of a story run. `DoorUpgradesFromDayOne` gives the door's Advanced Repair and Advanced Reinforce with the Door Repair Kit and All-Purpose Strengthener recipes (day 2 and 5 in the base game). `WindowUpgradesFromDayOne` gives the window's Advanced Repair, Advanced Reinforce and Reinforce Window with the Window Repair Kit and All-Purpose Strengthener recipes (days 13 and 14). `FortificationsFromDayOne` gives Reinforce Fortifications and lets the craft table make Fortification Reinforcement Components (day 54). They can also be turned on in the panel's Settings tab.
- Turning one off takes back what the mod gave, but never what the game has given by then.
- Made for Survival Log 1.1.20151.

## 0.9.1

- The panel key is now unbound by default. Use the HUD button, or set a key in the settings.
- The panel key no longer opens or closes the panel while you type in a text box.
- Exiled's Toolkit 0.12.0 or newer is now required.
- Made for Survival Log 1.1.20151.

## 0.9.0

- New: install a packed defense from the panel. Click an empty square of yours on the Yard tab and it lists the defense packages lying in your yard and, with Package Bank 0.5.0 or newer, the ones in the bank. Install sends your character to install it there, just like installing from the package. A banked one is taken out onto a free yard package spot first.
- New: `AllowDuringWaves` under Combat, off by default. When on, defenses can be repaired, removed, installed and moved during a zombie wave, from the panel and from the game's menus and Layout screen. Robot repairs and expeditions still wait for the wave to end. It can also be turned on in the panel's Settings tab.
- Made for Survival Log 1.1.19611.

## 0.8.1

- Results shown while the panel is closed, such as a press on the Layout screen bar, are now Exiled's Toolkit toasts, so they appear beside the game's HUD and in the Notifications history.
- Exiled's Toolkit 0.11.0 or newer is now required.
- Made for Survival Log 1.1.19611.

## 0.8.0

- New: `UiScale` under Interface sets the size of Defense Manager's windows by themselves, from 75% to 200%, apart from Exiled's Toolkit's UI size. At 0, the default, they follow the Toolkit's. Needs Exiled's Toolkit 0.11.0 or newer.
- Made for Survival Log 1.1.19611.

## 0.7.4

- The panel and its pop-up messages can be drawn bigger or smaller with the UI size setting of Exiled's Toolkit 0.10.0 or newer. A change shows at once, and the panel only grows as far as it still fits on the screen.
- The HUD button and the Layout screen buttons keep the game's size, like the game's buttons around them.
- Made for Survival Log 1.1.19611.

## 0.7.3

- Less lag when a wave starts or a save loads: defenses now turn on or off one at a time over a few frames instead of all in the same frame.
- Less stutter between waves: Wave only defenses now just check whether any zombie is around, instead of looking up where every zombie is.
- Less stutter while the panel is open: picking a defense or a row no longer redraws the top of the panel.
- Less stutter when you open the panel again: only the defenses that changed since you closed it are sent and redrawn.
- Less stutter in fights: the crawler dodge chances for the Mechanical Chainsaw are checked once a second instead of once a frame.
- Less stutter overall: the mod writes its log file in the background.
- Made for Survival Log 1.1.19611.

## 0.7.2

- Less lag: the game no longer freezes for a moment the first time the mod reads your defenses after a save loads.
- Less stutter: while the panel is open, each refresh redraws only the defenses that changed.
- Less stutter: the power check that runs twice a second skips defenses that use no power, and looks for zombies only when a power mode needs to know where they are.
- Less stutter on the Layout screen: the Repair all and Clear all broken buttons are redrawn only when their numbers change.
- Less stutter in fights: the crawler dodge chances for the Mechanical Chainsaw are checked at most once a frame instead of on every swing.
- Right after a save loads, the panel can show the first letter of a defense's name for a second until its picture is ready.
- Made for Survival Log 1.1.19611.

## 0.7.1

- Less stutter: the power check looks up each kind of defense's name once instead of twice a second.

## 0.7.0

- A new panel. Your yard shows as its real grid of squares, row by row out from the house, with each defense on the square it stands on, colored by its state. Squares you have not unlocked yet show their Survival Points price.
- Click a defense to see its condition, repair cost, Repair and Remove, and its power mode. Click a row number to see that row and repair everything in it with **Repair row**. Click an empty square to see whether it is yours.
- The side panel lists every defense that needs repair, worst first, under **Repair all**, and says which materials you are short of.
- A **Power** tab sets the power mode for each type of electrical defense, and lists the ones set on their own with a button to put each back on its type's mode.
- A **Settings** tab changes the Layout screen buttons, the default power mode, the Proximity range, the crawler dodge chances and the device attack rate from the panel.
- The panel follows the warm gold look of the game's newer screens.
- Made for Survival Log 1.1.19131.

## 0.6.1

- With Exiled's Toolkit 0.6.0 or later, the HUD button lines up neatly with other mods' buttons.
- After a game update, Mod Manager can tell you if this mod may need an update.
- Made for Survival Log 1.1.19131.

## 0.6.0

- Mod Manager's Mods screen links to this changelog.
- Settings changed on the Mod Manager's Mods screen take effect at once, except DeviceAttackRate, which takes effect at the next game start.
- Mod Manager's Mods screen shows the mod's name, description, category and links.
- Exiled's Toolkit 0.4.0 or newer is optional. With it, settings you change on the Mods screen take effect right away. Without it, they take effect the next time you start the game.

## 0.5.0

- New setting `DeviceAttackRate` sets how often defense devices strike: 2 strikes twice as often, 0.5 half as often. The default, 1, is the normal rate.
- A powered device uses power on every strike, so a higher rate uses more power.

## 0.4.0

- The Mechanical Chainsaw now hits crawler zombies. In the base game they dodge it every time. Now they dodge it 25% of the time by default.
- New settings `CrawlerDodgeChance` and `ArmoredCrawlerDodgeChance` set the chance for each kind of crawler, from 0 (every hit lands) to 1 (they always dodge, like in the base game).

## 0.3.3

- Repair all no longer stops short. It used to assume every repair costs 10 stamina, and repairs often cost less.
- Repairs are held back only when you have less than the 10 stamina a repair needs to start, and not at all when actions you queued run first.
- If your stamina runs out partway, the game refuses the rest.

## 0.3.2

- First release.
- One panel for the traps and barricades outside your home, opened with F7 or a HUD button.
- Repair all damaged defenses in one press, clear the broken ones, or repair and remove them one by one.
- Repair all and Clear all broken are also on the game's Layout screen.
- Electrical defenses can switch on only while zombies are at the base, only when zombies come near, or always.
