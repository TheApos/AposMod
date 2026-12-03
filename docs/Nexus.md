# Nexus Mods page

Published 2026-11-05: https://www.nexusmods.com/7daystodie/mods/13737 (version 1.6.0). Current file: 1.6.17 (2026-11-23, elite stars scale health and damage, stronger Explosive, elite banner; older files archived). GitHub release v1.6.17. Beta 2.0.0 (Weapon Mastery 2.0, 2026-11-28): Optional file "AposMod 2.0.0 BETA (Weapon Mastery 2.0)", file version 2.0.0-beta, added as a new file, not primary, "Update mod version" unticked (mod version stays 1.6.17); GitHub pre-release v2.0.0 (`--prerelease`); notes in release/notes-2.0.0.md. Current beta: 2.1.0 (2026-12-03, Mastery 2.1: minor skills, combat armor, Execution rework, new mastery window, red boosted damage numbers, knife fixes; release/notes-2.1.0.md). Before: 2.0.2 (2026-11-30, Drum Mag / Extended Mag fix; 2.0.1 had the effects for every weapon and the food fix): uploaded as "Update existing file" of the beta file + "Archive existing file", category Optional, "Update mod version" unticked; GitHub pre-release v2.0.1. Next betas the same way. The file description form keeps the old text when filled by script: select all and type it. When 2.0 becomes stable: upload it as an update of the main 1.6.17 file and remove / archive the beta file. GitHub release: `gh release create v<version> release/AposMod-<version>.zip --repo TheApos/AposMod --title "AposMod <version>" --notes-file <notes.md>` (notes file UTF-8 without BOM); first one was v1.6.6.
Nexus pre-fills the next version number (e.g. 1.6.5 after 1.6.4): check "File version" before saving.
Update: Files -> "Add file" (upload the zip into that file input), Upload type "Update existing file" + pick the current file, tick "Archive existing file" and "Update mod version to match", rename the display name, add a changelog, Save file. Build the zip fresh from the repo with forward-slash entry paths (ZipArchive + CreateEntryFromFile; .NET Framework ZipFile.CreateFromDirectory writes backslashes, as in 1.6.9) (ModInfo.xml, AposMod.dll, LICENSE as LICENSE.txt, Config, Icons, ItemIcons, UIAtlases, README.txt). Update the description from this file. The zip now includes LICENSE.txt.
Thumbnail: release/nexus_thumbnail.jpg (AI art, survivor vs 3-star elite); header banner: release/nexus_header.jpg (cropped to 3.5:1). Gallery also has English reference screenshots (release/reference_*.jpg). AI disclosure: Mod content AI-Generated, Media AI-Generated.
Permissions (2026-11-06): third-party content No; re-upload, conversion, monetisation Not allowed; modification and asset use Allowed (credit required); donation points with assets Allowed; note: code is MIT on GitHub (LICENSE).

Game: 7 Days to Die (domain `7daystodie`). Upload `AposMod-<version>.zip` (folder `AposMod/` with ModInfo.xml, AposMod.dll, Config, Icons, ItemIcons, UIAtlases, README.txt).

## Name (letters, numbers, spaces and _ ' ( ) . - only)
AposMod - Borderlands-style Weapon Traits and Loot

## Category
Gameplay

## Summary (short description)
Every weapon class gets its own Borderlands-style trait. Loot rolls random affixes, elite zombies (1-3 stars) drop Eridium for a forge that sharpens gear up to quality 10, weapons gain mastery and skill trees, perks get level-5 highlights, colored damage numbers. Needs -noeac (DLL).

## Description (BBCode)
```
[size=5][b]AposMod[/b][/size]
[i]Borderlands-style traits, loot and progression for 7 Days to Die V3.4[/i]

[b][url=https://theapos.github.io/AposMod/Reference.html]Full illustrated reference (English / Русский / Українська)[/url][/b] - every number, every perk, every weapon.

[b][color=#ffa500]Beta: AposMod 2.0 (Weapon Mastery 2.0)[/color][/b] is in [b]Optional files[/b] - per-class skill trees with ranks and capstones, a combat HUD, new effects. The main file stays 1.6.17. Back up your save before you try the beta. The reference page already describes 2.0.

[size=4][b]What it adds[/b][/size]
[list]
[*][b]A trait for every weapon class[/b] - knives regenerate you (Bloodsucker), clubs launch zombies (Home Run), sledgehammers cause an Earthquake, batons chain lightning, spears pierce, knuckles counter-punch, pistols go Headhunter, rifles ricochet, machine guns suppress, bows splinter, crossbows mark and pin, shotgun slugs knock back, grenades get a wide blast, early rocket launcher. Every trait scales with its perk.
[*][b]Elements and reactions[/b] - fire, shock and acid; two elements on one zombie trigger Explosion, Confusion or Miasma.
[*][b]Affixes[/b] - weapons from loot and traders roll random affixes (damage, fire rate, leech, extra bullet...). Higher quality = more and stronger affixes. Legendary weapons with fixed affix sets.
[*][b]Elite zombies[/b] - 1 to 3 stars with modifiers (Armored, Fast, Regenerating, Explosive, Vampiric, Burning, Electric, Acidic, Giant, Summoner), shown with icons above their head. They drop affixed weapons and Eridium.
[*][b]Eridium Forge[/b] - reroll, lock or add affixes, sharpen weapons and armor up to quality 10, buy legendaries.
[*][b]Weapon Mastery[/b] - every weapon levels up from kills (10 levels) and has a 20-node skill tree; you can take about half of it. Alt+K or the button in the item info panel.
[*][b]Perk and attribute highlights[/b] - every perk at max level and every attribute at level 10 gets its own feature (Rage, Shadow Strike, Hunter in the Dark, Vampire, Inventor...).
[*][b]Armor sets[/b] themed around play styles, and a [b]wardrobe[/b] with 3 outfits (Alt+1/2/3).
[*][b]Special arrows[/b] (acid, electric, serrated), bow auto-nock and an instant arrow wheel.
[*][b]Stealth rework[/b] - sleepers spawn asleep in place instead of rushing you on triggers.
[*][b]Colored damage numbers[/b] using the game's own 3D numbers (headshots, elements, kills), visible at long range.
[/list]

[size=4][b]Requirements and install[/b][/size]
[list]
[*]7 Days to Die [b]V3.4 (b6)[/b].
[*]The mod contains a DLL, so the game must run [b]without EasyAntiCheat[/b] (7DaysToDie.exe -noeac or the "no EAC" launch option).
[*]Unzip into [b]<game>/Mods/[/b] so you get [b]Mods/AposMod/ModInfo.xml[/b].
[*]Uses the game's own Harmony (Mods/0_TFP_Harmony, installed with the game).
[*]Works on new and existing saves. Single player tested.
[/list]

[size=4][b]Settings and commands[/b][/size]
Settings.xml is created in the mod folder on first run. Console (F1): [b]aposdmg[/b] (damage numbers), [b]aposaffix[/b], [b]aposelite[/b], [b]aposbow[/b].

[size=4][b]Languages[/b][/size]
English and Russian in game. Reference page in English, Russian and Ukrainian.

Source code: [url=https://github.com/TheApos/AposMod]github.com/TheApos/AposMod[/url]
```

## Description for 2.0 (when it becomes the main file)
Replace the Summary and the Description above with this. Remove the beta line and the "describes 2.0" remark.

Summary:
```
Every weapon class gets its own Borderlands-style trait and a two-branch mastery skill tree. Loot rolls random affixes, elite zombies (1-3 stars) drop Eridium for a forge that sharpens gear up to quality 10. Combat HUD, elemental reactions, perk highlights, colored damage numbers. Needs -noeac (DLL).
```

Description (BBCode):
```
[size=5][b]AposMod[/b][/size]
[i]Borderlands-style traits, loot and progression for 7 Days to Die V3.4[/i]

[b][url=https://theapos.github.io/AposMod/Reference.html]Full illustrated reference (English / Русский / Українська)[/url][/b] - every number, every skill tree, every HUD status.

[size=4][b]What it adds[/b][/size]
[list]
[*][b]A trait for every weapon class[/b] - knives regenerate you (Bloodsucker), clubs launch zombies (Home Run), sledgehammers cause an Earthquake, batons chain lightning, spears pierce, knuckles counter-punch, pistols go Headhunter, rifles ricochet, machine guns suppress, bows splinter, crossbows mark, shotgun slugs knock back, grenades get a wide blast, early rocket launcher.
[*][b]Weapon Mastery 2.0[/b] - kills level up the whole weapon class (1-25; all pistols and SMGs share one level). Every class has a two-branch skill tree with ranks, hybrid skills and a capstone with a downside; the skills grow the class trait. Alt+K or the button in the item info panel. Reset near the Eridium Forge.
[*][b]Combat HUD[/b] - stacks and cooldowns of the weapon in hand as arcs at the crosshair, a defence row by the toolbelt, speed bonuses summed up, statuses with seconds left above zombies and a reaction feed on the side.
[*][b]Elements and reactions[/b] - fire, shock and acid; two elements on one zombie trigger Explosion, Confusion or Miasma.
[*][b]Affixes[/b] - weapons from loot and traders roll random affixes (damage, fire rate, leech, extra bullet...). Higher quality = more and stronger affixes. Legendary weapons with fixed affix sets.
[*][b]Elite zombies[/b] - 1 to 3 stars with modifiers (Armored, Fast, Regenerating, Explosive, Vampiric, Burning, Electric, Acidic, Giant, Summoner), shown with icons above their head. They drop affixed weapons and Eridium.
[*][b]Eridium Forge[/b] - reroll, lock or add affixes, sharpen weapons and armor up to quality 10, buy legendaries, reset mastery skills.
[*][b]Perk and attribute highlights[/b] - every perk at max level and every attribute at level 10 gets its own feature (Shadow Strike, Hunter in the Dark, Vampire, Lucky Shot, Inventor...).
[*][b]Armor sets[/b] themed around play styles, and a [b]wardrobe[/b] with 3 outfits (Alt+1/2/3).
[*][b]Special arrows[/b] (acid, electric, serrated), bow auto-nock and an instant arrow wheel.
[*][b]Stealth rework[/b] - sleepers spawn asleep in place instead of rushing you on triggers.
[*][b]Effects and damage numbers[/b] - lightning arcs, shockwaves and quake rings; the game's own 3D damage numbers in colors (headshots, elements, kills, Backstab!), visible at long range.
[/list]

[size=4][b]Requirements and install[/b][/size]
[list]
[*]7 Days to Die [b]V3.4 (b6)[/b].
[*]The mod contains a DLL, so the game must run [b]without EasyAntiCheat[/b] (7DaysToDie.exe -noeac or the "no EAC" launch option).
[*]Unzip into [b]<game>/Mods/[/b] so you get [b]Mods/AposMod/ModInfo.xml[/b]. Remove the old AposMod folder first.
[*]Uses the game's own Harmony (Mods/0_TFP_Harmony, installed with the game).
[*]Works on new and existing saves; mastery progress from 1.x is converted, Grand Slam points are refunded. Back up your save before updating from 1.x. Single player tested.
[/list]

[size=4][b]Settings and commands[/b][/size]
Settings.xml is created in the mod folder on first run. Console (F1): [b]aposdmg[/b] (damage numbers), [b]aposhud[/b] (combat HUD on/off, size, position), [b]aposaffix[/b], [b]aposelite[/b], [b]aposbow[/b], [b]aposmastery[/b] and [b]aposfx[/b] (testing).

[size=4][b]Languages[/b][/size]
English and Russian in game. Reference page in English, Russian and Ukrainian.

Source code: [url=https://github.com/TheApos/AposMod]github.com/TheApos/AposMod[/url]
```