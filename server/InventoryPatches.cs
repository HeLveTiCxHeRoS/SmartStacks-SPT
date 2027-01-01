using HarmonyLib;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Inventory;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Enums;

namespace SmartStacks;

internal static class InventoryPatches
{
    private static InventoryHelper? inventoryHelper;

    internal static void Install(Harmony harmony, InventoryHelper helper)
    {
        inventoryHelper = helper;
        harmony.Patch(
            AccessTools.Method(typeof(InventoryController), nameof(InventoryController.MergeItem)),
            prefix: new HarmonyMethod(typeof(InventoryPatches), nameof(BeforeMerge)));
        harmony.Patch(
            AccessTools.Method(typeof(InventoryController), nameof(InventoryController.TransferItem)),
            prefix: new HarmonyMethod(typeof(InventoryPatches), nameof(BeforeTransfer)));
    }

    private static bool BeforeMerge(PmcData pmcData, InventoryMergeRequestData request, MongoId sessionID, ItemEventRouterResponse output)
    {
        return AllowTransfer(pmcData, request, request.Item, request.With, sessionID, null, output);
    }

    private static bool BeforeTransfer(PmcData pmcData, InventoryTransferRequestData request, MongoId sessionId, ItemEventRouterResponse output)
    {
        return AllowTransfer(pmcData, request, request.Item, request.With, sessionId, request.Count, output);
    }

    private static bool AllowTransfer(PmcData pmcData, InventoryBaseActionRequestData request, MongoId fromId,
        MongoId? toId, MongoId sessionId, int? requestedCount, ItemEventRouterResponse output)
    {
        if (toId is null || pmcData.Inventory?.Items is null)
        {
            return true;
        }

        var sourceItems = pmcData.Inventory.Items;
        var destinationItems = pmcData.Inventory.Items;
        if (request.FromOwner is not null || request.ToOwner is not null)
        {
            // Use the game's own owner resolution for transfers involving mail or scav inventory.
            var owners = inventoryHelper!.GetOwnerInventoryItems(request, fromId, sessionId);
            sourceItems = owners.From;
            destinationItems = owners.To;
        }

        Item? from = sourceItems?.FirstOrDefault(item => item.Id == fromId);
        Item? to = destinationItems?.FirstOrDefault(item => item.Id == toId.Value);
        if (from is null || to is null || from.Template != to.Template ||
            !StackPolicy.TryGetLimit(from.Template, out int limit))
        {
            return true;
        }

        if ((from.Upd?.SpawnedInSession ?? false) != (to.Upd?.SpawnedInSession ?? false))
        {
            return Reject(output, "Found-in-raid and non-found-in-raid items must stay in separate stacks.");
        }

        double available = from.Upd?.StackObjectsCount ?? 1;
        double destinationCount = to.Upd?.StackObjectsCount ?? 1;
        double transferCount = requestedCount ?? available;
        if (from.Id == to.Id || transferCount <= 0 || transferCount > available ||
            destinationCount + transferCount > limit)
        {
            return Reject(output, "Invalid stack quantity or configured stack limit exceeded.");
        }

        return true;
    }

    private static bool Reject(ItemEventRouterResponse output, string message)
    {
        output.Warnings ??= [];
        output.Warnings.Add(new Warning { Code = BackendErrorCodes.UnknownError, ErrorMessage = "Smart Stacks: " + message });
        return false;
    }
}
