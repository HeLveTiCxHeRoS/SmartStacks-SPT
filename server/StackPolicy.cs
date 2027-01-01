using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace SmartStacks;

public static class StackPolicy
{
    // Only explicitly configured children of these ordinary barter families may be enabled.
    // Walking the parent chain allows an appropriate custom barter item to be added manually.
    private static readonly HashSet<string> EligibleParents = new(StringComparer.Ordinal)
    {
        "57864ada245977548638de91", // Building materials
        "57864a66245977548f04a81f", // Electronics
        "57864a3d24597754843f8721", // Valuables
        "57864c322459775490116fbf", // Household
        "57864e4c24597754843f8723", // Flammable barter items
        "57864c8c245977548867e7f1", // Medical barter supplies (not usable meds)
        "57864bb7245977548b3b66c2", // Tools, restricted by size and durability
        "57864ee62459775490116fc1", // Batteries
        "5448ecbe4bdc2d60728b4568"  // Ordinary information items
    };

    private static readonly HashSet<TemplateItemProperties> ChangedProperties =
        new(ReferenceEqualityComparer.Instance);
    private static readonly Dictionary<MongoId, int> ChangedIds = [];

    public static bool ValidId(string id)
    {
        return id.Length == 24 && id.All(Uri.IsHexDigit);
    }

    public static int Scale(int value, double multiplier)
    {
        return Math.Clamp((int)Math.Round(value * multiplier, MidpointRounding.AwayFromZero), 1, 100);
    }

    public static bool IsEligible(TemplateItem item, Dictionary<MongoId, TemplateItem> templates)
    {
        TemplateItemProperties? properties = item.Properties;
        if (item.Type != "Item" || properties is null || properties.QuestItem ||
            properties.StackMaxSize != 1 || properties.Weight <= 0 ||
            properties.Width > 2 || properties.Height > 2 || properties.Weight > 1 ||
            properties.MaxResource > 0 || properties.Resource > 0 ||
            properties.Durability > 0 || properties.MaxDurability > 0 ||
            properties.MaxHpResource > 0 || properties.MaxRepairResource > 0 ||
            properties.Grids?.Any() == true || properties.Slots?.Any() == true ||
            properties.StackSlots?.Any() == true || properties.QuestConditions?.Any() == true)
        {
            return false;
        }

        MongoId parent = item.Parent;
        for (int depth = 0; depth < 32; depth++)
        {
            if (EligibleParents.Contains(parent.ToString()))
            {
                return true;
            }

            if (!templates.TryGetValue(parent, out TemplateItem? category) ||
                category.Parent == parent)
            {
                return false;
            }

            parent = category.Parent;
        }

        return false;
    }

    internal static void Register(MongoId id, TemplateItemProperties properties)
    {
        ChangedIds[id] = properties.StackMaxSize;
        ChangedProperties.Add(properties);
    }

    internal static void Clear()
    {
        ChangedIds.Clear();
        ChangedProperties.Clear();
    }

    // Only called inside selected generation methods, not normal inventory logic.
    public static int OriginalGenerationLimit(TemplateItemProperties properties)
    {
        return ChangedProperties.Contains(properties) ? 1 : properties.StackMaxSize;
    }

    public static bool TryGetLimit(MongoId id, out int limit)
    {
        return ChangedIds.TryGetValue(id, out limit);
    }

    public static bool IsProtected(MongoId id)
    {
        return ChangedIds.ContainsKey(id);
    }
}
