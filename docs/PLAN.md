# Smart Stacks: implementation plan
Goal: selected 1-slot and small barter items stack in SPT 5.0.1; never increase loot or change unit prices/weight.

- Resolve explicit item IDs against the live install, including near matches; reject special/quest items, resource/durability items, categories outside ordinary barter/info.
- Use native server metadata and OnLoad; modify only in-memory templates, preserve other mods' pre-existing stack settings.
- Keep vanilla stack maximum for loot-generation and generated flea stock by narrowly patching calls inside native loot/flea methods; preserve explicit configuration limits. Never change loot probabilities.
- Protect mixed FIR status for server-side merge/transfer; do not claim local in-raid behavior without client testing.
- Use config with category/item switches, multiplier, explicit IDs and diagnostics; no automatic profile edits.
- Build offline against installed .NET 10/Spt runtime. Test fresh isolated server, template values and native methods; document remaining client tests and manual safe unstack procedure before uninstall.
- Archive only own code/config/docs/DLL, no game binaries. No installation in C:\SPT, no publication or external calls.
