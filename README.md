# WowheadParser for AzerothCore (WotLK 3.3.5)

[![Build WowheadParser](https://github.com/DesconCore/WowheadParser/actions/workflows/build-wowheadparser.yml/badge.svg)](https://github.com/DesconCore/WowheadParser/actions/workflows/build-wowheadparser.yml)

Extracts, parses and outputs SQL information from the WotLK section
of Wowhead (`https://www.wowhead.com/wotlk/...`) by a single ID,
range of IDs or a zone, generating SQL for **AzerothCore**
(`acore_world`).

This fork was adapted from AshamaneProject/WowheadParser, which
targeted Legion/BFA/Shadowlands retail TrinityCore. Black Market,
retail DB2 resources and retail-only tables (`npc_trainer`,
`item_sparse_locale`, `blackmarket_template`, `ChanceOrQuestChance`
loot columns, ...) were removed or replaced with their AzerothCore
equivalents (`trainer_spell`, `item_template_locale`, loot
`Entry/Item/Reference/Chance/...` columns).

## Current Support

- [x] Creature (template + model + health modifier, locale, faction,
      money, loot, pickpocketing, skinning, vendor, trainer,
      quest starter/ender, objective of)
- [x] Gameobject (template, locale, loot, herbalism, mining,
      quest starter/ender, objective of)
- [x] Item (template incl. required level/inventory type, locale,
      creates, loot, dropped by, sold by, contained in,
      disenchanting, prospecting, milling, reward from, objective of)
- [x] Quest (template, locale, starter/ender incl. gameobjects,
      serie, class, team)
- [x] Zone (fishing loot; zone mode lists creatures/objects/quests)

Supported WoW version: **3.3.5.12340 (Wrath of the Lich King)**.

## Using it

- The ID box accepts one ID (`2040`), several IDs (`3, 5, 9`), a
  range (`3-10`) or a pasted Wowhead URL
  (`https://www.wowhead.com/wotlk/object=2040/mithril-deposit`).
  Duplicates are removed.
- The entity and the checked options are remembered between runs.
  Inside an options list, **Ctrl+A** checks everything and
  **Ctrl+D** unchecks everything.
- While parsing, the Parse button becomes **Stop**: the entity
  being fetched finishes, the rest is skipped.
- Every generated file starts with the entity/locale/options used
  and ends with a summary line (processed / with SQL / empty /
  failed). Options that found no data on the page explain
  themselves as `--` comments instead of producing an empty file.
- SQL is saved in the `SQL` folder beside the exe; when parsing
  finishes the program offers to open the file.
- On startup the program quietly checks the latest GitHub Release
  of this repository and, when a newer version exists, offers to
  open the download page. Being offline or having no release yet
  is silent. The running version is shown in the window title.

## Notes before importing generated SQL

- The tool only writes `.sql` files; it never connects to a
  database. Review every file, back up `acore_world`, then import.
- Drop chances come from Wowhead user data (`count`/`outof`) and can
  differ from the stock AzerothCore tables. Raid difficulty variants
  are separate creature entries in AzerothCore; parse the exact
  entry you want.
- Vendor items that cost emblems/items are skipped with a comment,
  because the page does not give the `ItemExtendedCost` id and
  inserting them with `ExtendedCost = 0` would make them free.
- Trainer spells are generated with `TrainerId` = creature entry,
  plus `INSERT IGNORE` rows for `trainer` and
  `creature_default_trainer`. Check `trainer.Type`/`Requirement`
  and any existing default trainer by hand.
- Reward-from/objective-of only fill an empty first quest slot
  (`RewardItem1`/`RequiredItem1`/`RequiredNpcOrGo1`, gameobjects
  negative) and never overwrite stock rows; Wowhead does not give
  the slot, count or choice-vs-guaranteed, so review those by hand.
- Deletes only remove the exact key+item pairs being inserted, so
  unrelated custom rows survive.

## Screenshots

Design is not final *(is it ever?)*.

![Main Window](imgs/main.png)
![Creature Window](imgs/creature.png)

## Building

Open `WowHeadParser.sln` in **Visual Studio 2022** and build
(Debug or Release, Any CPU). The project targets
**.NET Framework 4.7.2** (WinForms), so the
".NET desktop development" workload with the .NET Framework 4.7.2
targeting pack is required. No NuGet restore is needed:
`Newtonsoft.Json.dll` is referenced directly from the project
folder.

The program version shown in the window title is stamped at
build time: a local build uses the newest Git version tag in
your clone (run `git fetch --tags` if a fresh release tag is
missing), a build without Git or tags uses the fallback
version from the project file, and a GitHub Actions release
build uses the release tag. That keeps the startup update
check from offering a version you already built yourself.

Alternatively, let GitHub compile it for you: **Actions** tab >
**Build WowheadParser** > **Run workflow** builds the program on
a GitHub Windows runner and gives back a ready-to-use zip as the
**WowheadParser-package** artifact (downloading artifacts needs
a GitHub login). Running it with a tag such as `v1.0.0`, or
pushing a `v*` tag, also publishes a GitHub Release anyone can
download. See [ACTIONS-BUILD.md](ACTIONS-BUILD.md).
