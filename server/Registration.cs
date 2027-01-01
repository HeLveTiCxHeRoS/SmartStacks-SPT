using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace SmartStacks;

public sealed record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.helveticxheros.smartstacks";
    public string Name { get; init; } = "SmartStacks";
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

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 900)]
public sealed class SmartStacksRegistration(
    TemplateTable templates,
    ModHelper modHelper,
    InventoryHelper inventoryHelper,
    ISptLogger<SmartStacksRegistration> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        StackConfiguration? config;
        try
        {
            string directory = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            string path = System.IO.Path.Combine(directory, "config.json");
            config = JsonSerializer.Deserialize<StackConfiguration>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            logger.Error("Smart Stacks: Invalid or unreadable config.json. No changes applied. " + exception.Message, null);
            return Task.CompletedTask;
        }

        if (config is null || !config.Enabled)
        {
            logger.Info("Smart Stacks: Disabled; no templates changed.", null);
            return Task.CompletedTask;
        }

        if (config.Categories is null || config.CustomItems is null ||
            !double.IsFinite(config.GlobalMultiplier) || config.GlobalMultiplier < 0.1 ||
            config.GlobalMultiplier > 10 ||
            config.Categories.Any(category => category is null || category.Items is null))
        {
            logger.Error("Smart Stacks: Invalid categories or multiplier (expected 0.1 to 10). No changes applied.", null);
            return Task.CompletedTask;
        }

        var entries = new Dictionary<string, StackEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (StackCategory category in config.Categories)
        {
            foreach (StackEntry entry in category.Items)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.TemplateId))
                {
                    continue;
                }

                // Disabled category entries remain disabled even if they were configured earlier.
                entries[entry.TemplateId] = category.Enabled ? entry : new StackEntry
                {
                    TemplateId = entry.TemplateId,
                    Name = entry.Name,
                    Enabled = false
                };
            }
        }

        foreach (StackEntry entry in config.CustomItems)
        {
            if (entry is not null && !string.IsNullOrWhiteSpace(entry.TemplateId))
            {
                entries[entry.TemplateId] = entry;
            }
        }

        var replacements = new List<(MongoId Id, TemplateItem Original, TemplateItem Replacement)>();
        foreach (StackEntry entry in entries.Values)
        {
            if (!entry.Enabled)
            {
                continue;
            }

            if (!StackPolicy.ValidId(entry.TemplateId) || entry.StackSize is < 1 or > 100)
            {
                logger.Warning("Smart Stacks: Ignored invalid item or stack size: " + entry.Name, null);
                continue;
            }

            MongoId id = new(entry.TemplateId);
            if (!templates.Items.TryGetValue(id, out TemplateItem? item) ||
                !StackPolicy.IsEligible(item, templates.Items))
            {
                logger.Warning("Smart Stacks: Skipped missing, incompatible or already stackable item: " + entry.Name, null);
                continue;
            }

            int limit = StackPolicy.Scale(entry.StackSize, config.GlobalMultiplier);
            if (limit <= 1)
            {
                continue;
            }

            TemplateItem replacement = item with
            {
                Properties = item.Properties! with { StackMaxSize = limit }
            };
            replacements.Add((id, item, replacement));
        }

        if (replacements.Count == 0)
        {
            logger.Info("Smart Stacks: No eligible enabled items.", null);
            return Task.CompletedTask;
        }

        // Prepare every patch before modifying the template table. Unsupported SPT
        // versions or incompatible native methods fail with no stacking enabled.
        var harmony = new Harmony("com.helveticxheros.smartstacks");
        try
        {
            GenerationPatches.Install(harmony);
            InventoryPatches.Install(harmony, inventoryHelper);

            foreach (var entry in replacements)
            {
                StackPolicy.Register(entry.Id, entry.Replacement.Properties!);
                templates.Items[entry.Id] = entry.Replacement;
                if (config.DebugLogging)
                {
                    logger.Info("Smart Stacks: " + entry.Original.Name + " -> " +
                        entry.Replacement.Properties!.StackMaxSize, null);
                }
            }
        }
        catch (Exception exception)
        {
            foreach (var entry in replacements)
            {
                templates.Items[entry.Id] = entry.Original;
            }

            StackPolicy.Clear();
            harmony.UnpatchSelf();
            logger.Error("Smart Stacks: Initialisation failed; original templates restored. " + exception.Message, null);
            return Task.CompletedTask;
        }

        logger.Info("Smart Stacks: Enabled " + replacements.Count + " item templates.", null);
        return Task.CompletedTask;
    }
}
