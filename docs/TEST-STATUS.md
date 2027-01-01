# Smart Stacks 1.1.0 – test status (2027-01-01)

## Change and scope
Added 23 individually approved templates (total 66) and a Medical supplies category. The prior 43 items' IDs, names, sizes and enable flags are unchanged. The runtime C# matches 1.0.0 except version metadata; native generation safeguards are unchanged.

## Passed in a new isolated SPT 5.0.1 server (port 7001)
- Verified all 66 IDs and English names against the installed native database; previous 43 limits unchanged.
- Build .NET 10.0.405, no warnings/errors.
- With mod enabled: 66 native item templates stackable with configured limits; unchanged individual Weight and randomized stack parameters.
- Native LootGenerator.CreateItemPoolItem yielded one item for each of all 66 templates; 20 further native random loot and single-flea-offer iterations passed.
- Enabled and disabled server startup: 66 templates checked; disabled restores vanilla non-stackable limits on fresh test profile directory.
- Native prices identical enabled/disabled: C8E1DE685608C669469A52ADEB2E0590E372A993F88C081D7F95469D9A6D8855.
- Native mixed-FIR merge/transfer rejected with no mutation; invalid over-limit merge rejected; native same-FIR merge 2+3 ->5 and split 5 ->3+2 retained counts and FIR.
- Native partial quantity removal and SPT JSON round-trip passed.
- Test harness is not in the archive, no production profile was modified, server shut down on completion.
- Pairwise server tests with SVM 2.3.1, Lots of Loot Redux 5.0.0 and both Quartermaster variants were passed by 1.0.0; 1.1.0 with the expanded list has not repeated these runs. Do not claim full gameplay interoperability.

## Still required before release
Client tests for stash, raid, extraction, UI weight, FIR during raids, real crafting and quest handover, traders, flea, insurance/mail, save-to-disk/restart, safe uninstall with previously stacked items, and combined mod settings. No public repository or VirusTotal scan yet.

The old 1.0.0 test build is preserved. Do not downgrade while new items have been stacked; split them first.

Tested DLL SHA256: 5AB6F1A3470CD83BD0B712E9F08AF44B225D9B1C7E0B6CE3E2CC54DF9A64D9B5
