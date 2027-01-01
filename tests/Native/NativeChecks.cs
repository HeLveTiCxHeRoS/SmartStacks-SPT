using System.Reflection;
using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Inventory;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Services;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace SmartStacksTests;

public sealed record TestMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.helveticxheros.smartstackstest";
    public string Name { get; init; } = "SmartStacksTest";
    public string Author { get; init; } = "HeLveTiCxHeRoS";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.1.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("5.0.1");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 50)]
public sealed class NativeChecks(
    TemplateTable templates,
    ItemHelper items,
    LootGenerator loot,
    RagfairServerHelper ragfair,
    InventoryController inventory,
    SPTarkov.Server.Core.Helpers.Profile.InventoryHelper inventoryHelper,
    SPTarkov.Server.Core.Utils.JsonUtil json,
    SPTarkov.Server.Core.Servers.SaveServer save,
    ISptLogger<NativeChecks> logger) : IOnLoad
{
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public Task OnLoadAsync(CancellationToken token)
    {
        // This assembly is for the dedicated disposable server only.
        if (!File.Exists(".smartstacks-test-only"))
        {
            throw new InvalidOperationException("Isolated test marker absent.");
        }

        using JsonDocument config = JsonDocument.Parse(File.ReadAllText("user/mods/SmartStacks/config.json"));
        using JsonDocument source = JsonDocument.Parse(File.ReadAllText("SPT_Data/database/templates/items.json"));
        bool enabled = config.RootElement.GetProperty("Enabled").GetBoolean();
        int checkedCount = 0;
        var prices = new List<string>();
        foreach (JsonElement category in config.RootElement.GetProperty("Categories").EnumerateArray())
        {
            foreach (JsonElement entry in category.GetProperty("Items").EnumerateArray())
            {
                string textId = entry.GetProperty("TemplateId").GetString()!;
                MongoId id = new(textId);
                var original = source.RootElement.GetProperty(textId).GetProperty("_props");
                TemplateItem current = templates.Items[id];
                int expected = enabled ? entry.GetProperty("StackSize").GetInt32() : 1;
                Require(current.Properties!.StackMaxSize == expected, "Wrong stack size: " + textId);
                Require(current.Properties.Weight == original.GetProperty("Weight").GetDouble(), "Weight changed: " + textId);
                Require((items.IsItemTplStackable(id) ?? false) == enabled, "Native stackability mismatch: " + textId);
                Require(current.Properties.StackMinRandom is null && current.Properties.StackMaxRandom is null,
                    "Original random stack values changed: " + textId);
                prices.Add(textId + "=" + items.GetItemPrice(id)?.ToString(System.Globalization.CultureInfo.InvariantCulture));
                var poolMethod = typeof(LootGenerator).GetMethod("CreateItemPoolItem",
                    BindingFlags.Instance | BindingFlags.NonPublic)!;
                var poolItems = (List<Item>)poolMethod.Invoke(loot, new object[] { id })!;
                Require(poolItems.Count == 1 && (poolItems[0].Upd?.StackObjectsCount ?? 1) == 1,
                    "Native item-pool count increased: " + textId);
                checkedCount++;
            }
        }

        logger.Info("SMARTSTACKS TEST: PRICE HASH " + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("|", prices)))), null);
        logger.Info("SMARTSTACKS TEST: verified " + checkedCount + " templates; enabled=" + enabled, null);
        MongoId nuts = new("57347c77245977448d35f6e2");
        MethodInfo create = typeof(LootGenerator).GetMethod("CreateItemPoolItem", BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo random = typeof(LootGenerator).GetMethod("GetRandomisedStackCount", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (int n = 0; n < 20; n++)
        {
            var generated = (List<Item>)create.Invoke(loot, new object[] { nuts })!;
            Require(generated.Count == 1 && (generated[0].Upd?.StackObjectsCount ?? 1) == 1,
                "Native item-pool loot count increased");
            int randomCount = (int)random.Invoke(loot, new object[] { templates.Items[nuts], new LootRequest { ItemStackLimits = [] } })!;
            Require(randomCount == 1, "Native random loot count increased");
            Require(ragfair.CalculateDynamicStackCount(nuts, true) == 1, "Native single flea offer count changed");
        }
        logger.Info("SMARTSTACKS TEST: 20 native loot and flea iterations passed.", null);

        if (enabled)
        {
            MongoId session = new("78e100000000000000000001");
            var one = new Item { Id = new("78e100000000000000000002"), Template = nuts, Upd = new() { StackObjectsCount = 2, SpawnedInSession = true } };
            var two = new Item { Id = new("78e100000000000000000003"), Template = nuts, Upd = new() { StackObjectsCount = 3, SpawnedInSession = false } };
            var profile = new PmcData { Inventory = new() { Items = [one, two] } };
            var output = new ItemEventRouterResponse { Warnings = [], ProfileChanges = [] };
            inventory.MergeItem(profile, new InventoryMergeRequestData { Item = one.Id, With = two.Id }, session, output);
            Require(output.Warnings?.Count == 1 && one.Upd.StackObjectsCount == 2 &&
                two.Upd.StackObjectsCount == 3, "Mixed FIR merge not safely rejected.");
            output = new ItemEventRouterResponse { Warnings = [], ProfileChanges = [] };
            inventory.TransferItem(profile, new InventoryTransferRequestData { Item = two.Id, With = one.Id, Count = 1 }, session, output);
            Require(output.Warnings?.Count == 1 && one.Upd.StackObjectsCount == 2 &&
                two.Upd.StackObjectsCount == 3, "Mixed FIR transfer not safely rejected.");
            logger.Info("SMARTSTACKS TEST: native mixed-FIR merge and transfer rejected without mutation.", null);
            // Test over-limit rejection with matching FIR states first.
            one.Upd.SpawnedInSession = true;
            two.Upd.SpawnedInSession = true;
            two.Upd.StackObjectsCount = 9;
            output = new ItemEventRouterResponse { Warnings = [], ProfileChanges = [] };
            inventory.MergeItem(profile, new InventoryMergeRequestData { Item = one.Id, With = two.Id }, session, output);
            Require(output.Warnings?.Count == 1 && two.Upd.StackObjectsCount == 9,
                "Over-limit merge was not rejected");
            two.Upd.StackObjectsCount = 3;

            profile.Id = session;
            Require(!save.ProfileExists(session), "Reserved test profile already exists");
            save.AddProfile(new SPTarkov.Server.Core.Models.Eft.Profile.SptProfile
            {
                ProfileInfo = new() { ProfileId = session },
                CharacterData = new()
                {
                    PmcData = profile,
                    ScavData = new() { Id = new MongoId("78e100000000000000000004"), Inventory = new() { Items = [] } }
                },
                SptData = new() { Version = "5.0.1" }
            });
            try
            {
                ItemEventRouterResponse FreshResponse()
                {
                    return new ItemEventRouterResponse
                    {
                        Warnings = [],
                        ProfileChanges = new()
                        {
                            [session] = new()
                            {
                                Items = new() { NewItems = [], ChangedItems = [], DeletedItems = [] }
                            }
                        }
                    };
                }

                output = FreshResponse();
                inventory.MergeItem(profile, new InventoryMergeRequestData { Item = one.Id, With = two.Id }, session, output);
                Require(output.Warnings?.Count == 0 && profile.Inventory!.Items.Count == 1 &&
                    profile.Inventory.Items[0].Upd!.StackObjectsCount == 5 &&
                    profile.Inventory.Items[0].Upd!.SpawnedInSession == true, "Same-FIR native merge did not preserve 5 items");
                Item combined = profile.Inventory.Items[0];
                MongoId newId = new("78e100000000000000000005");
                output = FreshResponse();
                inventory.SplitItem(profile, new InventorySplitRequestData
                {
                    SplitItem = combined.Id,
                    NewItem = newId,
                    Count = 2,
                    Container = new()
                    {
                        Id = "78e100000000000000000006",
                        ContainerName = "hideout",
                        Location = new ItemLocationOrIndex(new ItemLocation { X = 1, Y = 0 })
                    }
                }, session, output);
                Require(output.Warnings?.Count == 0 && profile.Inventory.Items.Count == 2 &&
                    profile.Inventory.Items.Sum(item => item.Upd?.StackObjectsCount ?? 1) == 5 &&
                    profile.Inventory.Items.All(item => item.Upd?.SpawnedInSession == true) &&
                    profile.Inventory.Items.Single(item => item.Id == newId).Upd!.StackObjectsCount == 2,
                    "Native split did not preserve quantity/FIR.");
                logger.Info("SMARTSTACKS TEST: native same-FIR merge 2+3 and split 5 into 3+2 passed.", null);
                output = FreshResponse();
                inventoryHelper.RemoveItemByCount(profile, newId, 1, session, output);
                Require(profile.Inventory.Items.Sum(item => item.Upd?.StackObjectsCount ?? 1) == 4 &&
                    profile.Inventory.Items.Single(item => item.Id == newId).Upd!.StackObjectsCount == 1,
                    "Native partial removal consumed the wrong number of items.");
                string serialized = json.Serialize(profile, false) ?? throw new InvalidOperationException("Serialization returned null.");
                PmcData restored = json.Deserialize<PmcData>(serialized)!;
                Require(restored.Inventory!.Items!.Sum(item => item.Upd?.StackObjectsCount ?? 1) == 4 &&
                    restored.Inventory.Items!.All(item => item.Upd?.SpawnedInSession == true),
                    "SPT JSON round-trip lost quantities or FIR state.");
                logger.Info("SMARTSTACKS TEST: native quantity removal and SPT JSON round-trip passed.", null);

            }
            finally
            {
                save.RemoveProfile(session);
            }

        }

        logger.Info("SMARTSTACKS NATIVE CHECKS PASSED", null);
        return Task.CompletedTask;
    }
}
