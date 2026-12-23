# Changelog

## 1.8.4
- Thief: with percentage lockpicking, looking away from the lock no longer cancels the attempt. Press Esc to cancel.
- Thief: higher chances. New setting Lockpicking/ChanceMultiplier (default 2): a normal pick on a typical lock at Lockpicking 10 goes from 25% to 50%.

## 1.8.3
- Smart Typewriter: the bike stall in the bazaar no longer sells it, and one already in its stock is removed. New setting Shop/ExcludeShops (default CycleStall).

## 1.8.2
- Scam Artist: the pause menu and other menus no longer stop reacting to clicks after using the scam ledger.
- Thief: the glove and shoe slots no longer get covered up again after a reload of the area, for example after waiting out a prison sentence.

## 1.8.1
- Thief: restocking a shop whose storage is full no longer drops the Thief items (Stealth Bags, Bolt Cutters, Lock Pick Sets, gloves, shoes) on the ground next to it every day. Only what fits is added.
- All the hotkeys of the pack (Sauna Assist, Thief, Bribery+, Scam Artist...) are ignored while you are typing in a text box, for example when writing a note. Sauna Assist and the pickpocket key are also ignored while a game menu is open.

## 1.8.0
- XP Tiers: crafting XP now goes, from most to least: **being drunk** > **a high fail chance** > **a failed craft** > **a successful craft**. Like the vanilla game, the riskier the craft the more you learn, but in clear steps. New setting DrunkBonus (default 1 = up to double XP when completely drunk, on top of the higher fail chance alcohol gives). New defaults: IgnoreDrunkness off, FailedMultiplier 2, SuccessMultiplier 1.5. Existing configs are moved to the new defaults once (ConfigVersion).
- Sauna Assist: the overheat guard now switches off the sauna's stove workstation (the game's own switch), not just the Sauna, so the stove stops burning fuel and the game's chain keeps the two in step. Before, the workstation stayed on, nothing could start the sauna again, and the sauna cooled down while looking on. New settings TurnStoveBackOn (default on) and ResumeAtPercent (default 0.6): when you are back in the sauna and your overheat has dropped to that level, the guard switches the stove on again, only if the guard was what switched it off.
- Sauna Assist: with TurnStoveOffAtLimit on, the stove was switched off whenever your overheat was at the guard level and you stood in the sauna's area, so a stove left running while you showered or slept (the shower can sit inside the sauna's area) was off when you came back and the sauna cooled down. It now switches the stove off only while your overheat is actually going up, never during sleep, and says so on screen when it does. New Debug > LogStoveChanges setting writes each stove on/off (and what caused it) to the BepInEx log.

## 1.7.7
- The crowbar now loses durability on a failed lock try instead of vanishing at random. New setting DurabilityLossPerFail (default 0.1 = a tenth of its full bar per failed try); it is used up only when the bar is empty. Tools without a durability bar still use BreakChance.

## 1.7.6
- Thief items are now stocked at One Stop Shop (tenement general store), Henning's hardware stall, the Bazaar General Trader and OS Mining Services. New setting Shops/ShopNames matches shops by name; the old O-Market default was removed (it has no trade window, goods are in containers). Existing configs: add the names above to ShopNames (new setting, so it picks up the default).

## 1.7.5
- Thief's Gloves and Soft-soled Shoes can now be worn with Use, double-click and quick-move (they were drag-only and showed "Not usable"). Using one again takes it off.

## 1.7.4
- Fix: the Thief wear slots were hidden under the game's striped "Disabled Slots" box and two "Not available" markers, so the gloves and shoes had nowhere to go. Those covers are now hidden while WearSlots is on.

## 1.7.3
- Fix: the Thief's Gloves and Soft-soled Shoes wear slots could be missing from the equipment column, because the game left those two spare slot objects switched off. They are now switched on.

## 1.7.2
- XP balance: failed attempts now teach again, and successes teach more. Settings:
  - XP Tiers: a failed craft pays FailedMultiplier 1.8 (was 0.3) and a success pays SuccessMultiplier 3 (was 2.5). A failure is worth about a third of a success per roll, close to the game's own split, so failing never beats succeeding.
  - Lockpick Learning: a broken pick pays FailureShare 0.5 (was 0.8) and opening the lock pays SuccessMultiplier 1.5 on top of the game's amount (new setting).
  - Stealth: a theft or lockpick that is seen now pays XpWhenSeenShare 0.3 of the normal XP (new setting, 0 = nothing as before). Unseen thefts pay 13 (was 10) and unseen lockpicks 20 (was 15).
  - Thief: pickpocket and shoplift Lockpicking XP is now a setting: LockpickingXpOnSuccess 0.05 (was 0.03) and LockpickingXpOnFailure 0.02 (was 0.01).
  - Existing config files keep their old numbers: delete the setting (or the .cfg) to get the new defaults.

## 1.7.1
- Fix: Thief recipes (Lock Pick Set, Master Lock Pick Set, Bolt Cutters, gloves, shoes, bag) could be missing from a crafting station after loading a save. A station builds its recipe list once when it loads, and one that loaded before the recipes were added never showed them. Stations in the scene now rebuild their lists when the recipes are added.
- Fix: the Expectation HUD was drawn on top of the pause menu and loading screens. It now hides on both. It also stays off while Pocket HUD's list shows your expectations.
- New (on by default): Expectation HUD. A small separate overlay with your expectation level (0-100), a bar, a rising/falling arrow and what the level currently adds to mood effects. It is its own drawing, so it works with the vanilla HUD and with HUD mods like UI Overhaul without touching them. Position (anchor and offset), size and opacity are settings; hidden while menus are open unless ShowInInventory is on. Switch off with ExpectationHud = false in the Skills Pack config.
- New (on by default): Health Regen. The game only heals you from items, treatments and some resting activities, so health never recovered on its own. Now it recovers slowly all the time (HealthPerGameHour, 1 by default) and twice as fast while sleeping (SleepMultiplier). No recovery while bleeding, while the game is taking health away over time, when satiety or hydration is under 20 or when you are exhausted (all settings). Turn it off with HealthRegen = false in the Skills Pack config.
- Thief: Soft-soled Shoes and Thief's Gloves are now worn. They use the two spare slots at the top of the equipment column (shoes first, gloves second), with their own slot pictures. Their effects (less noise, less heat, better pickpocket and shoplifting chances) only count while worn (WearSlots and WornOnly settings; turn WornOnly off to count them in the bag as before).
- Thief: each item has its own picture in the game's style (they used the pictures of the items they were copied from).
- Thief: the items are sold in item shops of the tenement zone and the bazaar (new Shops settings: ShopScenes and how many of each). Each in-game day a shop that is loaded and does not have them gets a few. The log lists every item shop it sees, so more can be added.

## 1.7.0
- New (experimental, on by default): Smart Typewriter. A Typewriter workstation that makes the same Paperwork recipes plus the certificate recipes (it has the Special modifier), about twice as fast, with better output quality (OutputQualityBonus), a much lower fail chance (FailChanceMultiplier 0.25; Forge Certificate about 16% instead of 80% before skill) and 10 crafts at the same time (Simultaneous).
- It costs 12000 RM (PriceRM) in the furniture shops of the tenement zone (Mobelmann Furnitures, Jonasson's Shop) and the bazaar (Commercial Furniture Shop, Flea Market). Shops carry it in their stock lists, so the game restocks it and Special Orders can order it.
- You also get its blueprint: a Typewriter, an Industrial Fuse, 4 Plastic Filament, 4 Copper Wire, 8 Electronic Waste, 1 Computer Parts, 2 Electronic Parts and 3 Electrical Components (MaterialSaving 20%), Electronics skill 5, 12 in-game hours. Recipe idea from a Discord player.
- Own 3D model made in Blender after a modern e-ink writing machine, in the game's worn style (CustomModel, FlipModel; the placement preview uses it too).
- Turn it off with SmartTypewriter = false in the Skills Pack config. A save with a Smart Typewriter in it needs the module switched on to load it. Every number is a setting.
- Made with AI assistance (Claude).

## 1.6.1
- Skill Scroll: fixed the bottom edge of the scrolling window. It was taken from the bottom of the whole screen, so nothing needed scrolling. It now uses the dark panel behind the skill list.

## 1.6.0
- New: Skill Scroll module. The Character tab now scrolls when you have more skills than fit (mouse wheel, drag, and a thin scroll bar that only shows when needed), so the last rows no longer fall off the bottom of the panel. Settings: WheelSpeed, ShowBar, BottomMargin. Own on/off switch in the Skills Pack config.

## 1.5.2
- Sauna Assist: new Smart mode (on by default). It works out the löyly for you from the game's own overheat formula: the highest level that still lets you stay StayMinutes (default 30 game minutes) before your overheat reaches the guard level. It follows your Sauna skill, the stove's temperature and the overheat you already have, so it rises as your skill rises. SmartMax (default 6) caps it. Turn Smart off to use the fixed Target instead. Farm mode still uses its own target.

## 1.5.1
- Sauna Assist: the sauna box no longer sits on top of the game's notifications in the top-left corner. It now starts at the left edge, 30% down the screen, and you can move it with the new HUD Left and HUD Top settings (percent of the screen).
- Pickpocket and shoplift keys are Delete (the 1.5.0 notes said P and L).

## 1.5.0
- Changed default keys that clashed with the game or other mods: Bribery+ ask key B is now Backspace (B is the game's Head Use), Scam Artist ledger F7 is now Keypad 0 (F7 is Player Shop; the game itself uses F11 and F12 for screenshots). Existing settings files keep your old key until you change it.

- New: Thief module. Six new items (Lock Pick Set, Master Lock Pick Set, Bolt Cutters, Stealth Bag, Thief's Gloves, Soft-soled Shoes) with recipes at the Machining and Sewing stations, and the Crowbar now opens locks. Lockpicking is a percentage roll with no minigame: the lock shows your real chance, the tool works by itself and better tools raise the chance, work faster, break less (bolt cutters and the crowbar are quick but loud). Heat: crimes build heat, which makes shops charge more and fences pay less and falls each day. Fences: traders who buy stolen goods pay more as you sell them stolen items. Pickpocketing (P, look at a person) and shoplifting (L, with a shop open). Gloves, shoes and the bag are carried or worn for their effects. Every number is a setting and the module has its own on/off switch. The new items reuse existing art.
- Made with AI assistance (Claude).

## 1.4.1
- XP Tiers: crafting XP now depends on how the craft went. In the vanilla game the XP of a craft grows with its fail chance, so a drunk crafter who fails a lot earned more than a sober one who succeeds. Now a successful craft pays more (SuccessMultiplier, 2.5) and a failed one less (FailedMultiplier, 0.3), and the fail chance used for XP ignores the alcohol in your blood (IgnoreDrunkness). New settings OutcomeXP, IgnoreDrunkness, SuccessMultiplier and FailedMultiplier under Recipes; OutcomeXP off gives back the vanilla behaviour.
- Made with AI assistance (Claude).

## 1.4.0
- New: Sauna Assist. Auto-löyly throws water on the stones for you while you are in a hot sauna and keeps the löyly at a level you set. The overheat guard stops throwing and warns you before the heat starts to hurt (it scales with your Sauna skill), and can switch the stove off. A small HUD shows temperature, löyly and overheat. Farm mode aims for a much higher löyly, so Sauna skill grows as fast as is safe. Insert toggles auto-löyly, End toggles farm mode (both can be changed). It never touches the sauna contest.
- Made with AI assistance (Claude).

## 1.3.5
- Fix: Bribery+ did nothing on game versions that lack the CharacterHeadController.PlayerMadeNoise method (it threw an error every time you pressed the ask key). It now skips that step when the method is missing.
- Made with AI assistance (Claude).

## 1.3.4
- Fix: the Bribery+ ask key (B) and the Scam Artist ledger key did nothing on non-English keyboard layouts (for example Russian), because the old Unity key check follows the typed letter. Hotkeys now also read the physical key, so B works on any layout. The log now shows the ask key and the keyboard layout at start-up.
- Made with AI assistance (Claude).

## 1.3.3
- Fix: lowering Woodcutting's MaxLevel no longer cuts your stored level. MaxLevel now only caps the effects; the stored level is kept.
- Fix: Woodcutting progress now also has the never-decreasing backup the other skills have (JuanBerta.Obenseuer.SkillsPack.progress.txt), so a missing, older or reset woodcutting.json cannot lose it.
- Fix: the progress backup file is replaced in one step, so it cannot be left missing if the game closes while it is written.
- Made with AI assistance (Claude).

## 1.3.2
- Woodcutting now levels up by XP like the game's own skills: 1000 XP per level (XpPerLevel), 10 XP for each axe hit (XpPerHit) and 40 XP each time a tree or log gives wood (XpPerWood). The Character tab shows your total XP, and the row appears from your first chop, with a message.
- Woodcutting: drinking makes some hits clumsy misses (DrunkMissChance) that do little but give 3x XP (DrunkMissXpFactor), and weaken your chopping and bonus wood (DrunkOutputLoss). Mushrooms raise your effective Woodcutting level while you are high (MushroomsBoostSkill).
- Old Woodcutting settings XpPerLevelStep and XpPerChop are replaced; your Woodcutting level and XP from 1.3.1 carry over (the XP now counts toward the 1000 XP levels).
- Made with AI assistance (Claude).

## 1.3.1
- Woodcutting now shows in the Character tab, with its level and progress to the next level, like the game's own skills. The Home key and its ShowSkillKey setting are gone.
- Made with AI assistance (Claude).

## 1.3.0
- New: Woodcutting skill (moved in from the separate Woodcutting mod). Chopping trees and logs with an axe levels it up to 10 by default (MaxLevel is a setting): the axe hits harder and swings faster, and each tree or log gives extra wood. Each save slot keeps its own level (Saves/<character>/woodcutting.json); press Home to see it. Own on/off switch, and a warning in the log if the separate Woodcutting.dll is still installed.
- Made with AI assistance (Claude).

## 1.2.3
- Bribery+: success odds rise faster with level (ExtraSuccessPerLevel 3%/level on top of the game's 3%, about 90% for a stranger at level 10, never above 95%) and rewards grow faster toward level 10 (RewardPerLevelSquared: 13.1x the level-1 reward at level 10 instead of 4.6x)

## 1.2.2
- Bribery+: if the game does not report the person you are looking at, the mod now looks straight ahead from the camera to find them, and when the ask key finds nobody it writes the reason to the log ("the cursor is free", "too far", "nobody in front of you"...), so a key that does nothing can be diagnosed.

## 1.2.1
- Fix: skill progress could be lost after a reload (a small load between the building and the street, a death, a load of an older save). Every custom skill (Scavenger, Haggling, Bribery+, Stealth, Scam Artist) now keeps a second copy of its XP in memory and in BepInEx/config/JuanBerta.Obenseuer.SkillsPack.progress.txt, and a load that brings back no data or less XP than that copy keeps the higher value. Progress only goes up; delete a line of that file to reset a character by hand.
- Fix: on the stable game build (0.5.08) a missing game method no longer stops the rest of a skill's patches: the one that does not exist is skipped with a warning in the log. Scavenger's extra finds are skipped there if the game has no Storage.AddItemAndReturnRemaining.

## 1.2.0
- New: XP Tiers. Recipe skill XP now scales with the value of the result compared with the other recipes of that skill (4 tiers, x1 / x1.5 / x2.5 / x4 by default, cutoffs and per-recipe overrides in its config), planting included. Mining, jobs, sauna, drinking and furniture blueprints give several times more XP (each has its own multiplier). Own on/off switch.

## 1.1.0
- New: Lockpick Learning. The game's Lockpicking skill grows faster from a lockpick that fails (FailureShare, 0.8 of a success instead of the game's 0.2), and faster again when you are drunk or high (ImpairedBonus, up to double). Own on/off switch like the other skills.

## 1.0.0
- First release: Scavenger 1.0.0, Haggling 1.0.0, Bribery+ 1.0.1, Stealth 1.0.1 and Scam Artist 1.0.6 in one DLL.
- New in Scam Artist: a frozen bank account unfreezes on its own after 7 in-game days (AutoUnfreezeDays, 0 = off). The ledger shows the countdown.
- On/off switch per skill in JuanBerta.Obenseuer.SkillsPack.cfg.
- Saves and each skill's settings carry over from the separate mods. Warns in the log if an old separate DLL is still installed.
