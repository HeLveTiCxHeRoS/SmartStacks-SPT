# Smart Stacks – Realistic Item Stacking

Version 1.1.0 | Author: HeLveTiCxHeRoS | SPT 5.0.1 only | MIT

**Public test candidate; not yet a Forge-ready release.** This is a local single-player server modification. It is not a Live Tarkov modification and contains no client plugin. Do not use on a valued profile until the in-game checks below have been completed.

## Test download

[SmartStacks 1.1.0 test ZIP](https://raw.githubusercontent.com/HeLveTiCxHeRoS/SmartStacks-SPT/v1.1.0-test/release/SmartStacks-1.1.0-SPT5-TEST.zip). Extract into a separate SPT 5.0.1 test installation; read the safety notes before installation.

[Build instructions](BUILD.md) | [Item list](SUPPORTED-ITEMS.md) | [Test status](docs/TEST-STATUS.md)

## What it does

Small, ordinary barter items can share one inventory stack. A carefully curated set of 66 item templates covers building materials, electronics, valuables, everyday items and non-consumable medical barter supplies. Each item has its own reasonable limit. The default sizes range from 2 to 10. The original dimensions, unit weight, prices and loot tables remain unchanged. Native loot and generated flea stack algorithms see the original stack limit for items changed by this mod. Existing stackable items, quest-specific items, keys, equipment, food, items with charges or durability and all weapon-related items remain untouched.

The server rejects mixed Found-in-Raid / non-Found-in-Raid merges and transfers for changed items, including normal inventory owner resolution for mail/scav transfers. A server-only mod cannot control the client's transient in-raid inventory operations; mixed-FIR behavior in a raid still requires verification. Never deliberately mix FIR and non-FIR stacks in a raid until verified.

## Installation (test profile recommended)

1. Stop the SPT game, launcher and server.
2. Back up your entire SPT profile directory before using a new inventory mod.
3. Extract the ZIP directly into the root of your separate SPT 5.0.1 installation. It contains SPT_Runtime/user/mods/SmartStacks.
4. Confirm SmartStacks.dll and config.json are together in that folder.
5. Start the local SPT server. The console should report how many item templates were enabled.
6. Restart the game client after changing configuration. Use the usual in-game inventory move/split controls on matching items.

Do not install another stacking modification that edits the same item templates without testing first.

## Configuration

Edit config.json only while the server and client are stopped. JSON property names are case-insensitive.

- Enabled: whole mod on/off. Read uninstall instructions before turning off.
- DebugLogging: log the name and changed limit for every enabled template.
- GlobalMultiplier: 0.1 to 10.0; final stack limits rounded and clamped to 1–100.
- Categories: each category has Name, Enabled and Items.
- Items: TemplateId, Name (English display name), Enabled, StackSize (1–100).
- CustomItems: explicit additional item entries (same format). Overrides an existing entry for the same ID; items are never auto-added by category.
- Already-stackable items and incompatible items are skipped rather than overriding another mod blindly. Custom items must be ordinary barter/info items under the supported categories, small (maximum 2×2), <=1 kg and without quest, storage, charge or durability data. Verify custom items individually.

An example custom entry uses the exact ID recorded in your local item database, the English item name and a chosen limit. The separate supported-items list shows every included ID. Reducing a limit or downgrading to 1.0.0 requires first splitting affected stacks to the new limit. Replacing config changes does not migrate existing stacks.

## Safe removal / disabling

Smart Stacks never rewrites, migrates or deletes existing profiles by itself. Therefore removing the mod while enlarged stacks are still in a profile is UNSAFE. A server using ordinary limits may not accept those stacks.

1. With Smart Stacks still enabled, collect any relevant incoming quest, merchant, insurance and other mail rewards. Finish pending flea listings, hideout productions and raids.
2. In each affected profile, use normal inventory split controls to turn affected stacks back into individual items (stack count 1), including equipment containers and any stash containers. If a stack cannot be split because there is not enough space, create more space first. Do not disable the mod or discard items just to make room.
3. For a lower configured limit, split to at most that limit instead. If unsure, split to individual items. Ensure all relevant existing stacks are compliant; back up the profile and config.
4. Stop the client/server, then remove only the SmartStacks folder or set Enabled to false and restart.
5. If anything looks incorrect, stop immediately and restore the matching backed-up profile, previous config and mod together.

A rollback to a profile from before installing this mod is another safe approach, but it loses any subsequent progress. A read-only checker is available in the separate source/tools folder to help locate remaining stacks without editing the profile. It is not an automatic migration.

## Compatibility

- Exact tested server version: SPT 5.0.1. No promises for other versions or Fika.
- No custom game assets, server files, external downloads or client injection.
- SVM: overlaps with stack and flea configuration are possible. Smart Stacks skips templates already stackable at its registration time. Disable redundant item-stacking settings. SVM can change global prices/loot independently. Version 1.0.0 passed server boot and native checks with SVM 2.3.1 (Noname preset); 1.1.0 uses the same runtime logic but the larger list has not been retested with SVM.
- Lots of Loot Redux: inspected installed binary for overlapping stack-related functions. It also controls loot quantities; version 1.0.0 passed server boot and native checks with the installed default preset; 1.1.0 interoperability and combined in-game behavior remain unverified.
- Quartermaster: eligible stock is still handled by the original trader mod. Per-item pricing was not changed by Smart Stacks; with Smart Stacks 1.0.0, both Easy 0.3.4 and Progression 0.1.1 each loaded 5,002 offers with no registration exceptions. Version 1.1.0 was tested separately without them. Complete purchase/sell/quest tests remain required.
- Other mods can alter the same templates after Smart Stacks starts; load order or late modification may change the results.

## Verification (what has and has not actually been tested)

See TEST-STATUS.md in the separate release folder. A dedicated empty SPT 5.0.1 server was used, not the normal game or existing profiles. No attached client test has been conducted yet. The native server's template and item events were tested; client in-raid stacking, HUD weight, full quest handover, hideout production, trader purchase/sale, flea offers, insurance/mail and actual profile restart remain release gates. Do not treat this build as a fully validated public release.

## Security and transparency

No telemetry, no update checks, no external network requests, no external system modification or automatic profile changes. The runtime reads only its own config and uses the local SPT server API. Harmony is provided by SPT; no external libraries are redistributed. The narrowly scoped server patches preserve vanilla generated loot/flea count and reject unsafe inventory merge/transfer quantities. Source is fully readable; exact build instructions are provided separately. The exact source is in this repository. VirusTotal scanning of the exact archive is still pending; the test build has not been submitted to Forge.

MIT License included.

