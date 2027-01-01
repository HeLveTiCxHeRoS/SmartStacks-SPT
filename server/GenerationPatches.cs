using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Helpers.Ragfair;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace SmartStacks;

internal static class GenerationPatches
{
    internal static void Install(Harmony harmony)
    {
        MethodInfo replacement = AccessTools.Method(typeof(GenerationPatches), nameof(UseOriginalLimit));
        var transpiler = new HarmonyMethod(replacement);
        foreach (string name in new[] { "CreateItemPoolItem", "FindAndAddRandomItemToLoot", "GetRandomisedStackCount" })
        {
            Patch(harmony, typeof(LootGenerator), name, transpiler);
        }

        // Preserve normal flea listing quantity, including the configured
        // non-stackable count branch. Player offers are not patched.
        Patch(harmony, typeof(RagfairServerHelper), "CalculateDynamicStackCount", transpiler);
    }

    private static void Patch(Harmony harmony, Type owner, string name, HarmonyMethod transpiler)
    {
        MethodInfo target = AccessTools.Method(owner, name) ??
            throw new InvalidOperationException("Missing native generation method: " + name);
        harmony.Patch(target, transpiler: transpiler);
    }

    // Replace only calls to StackMaxSize in the specified generation functions.
    // The rest of the native branch, random selection and explicit limits stay intact.
    private static IEnumerable<CodeInstruction> UseOriginalLimit(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo getter = AccessTools.PropertyGetter(typeof(TemplateItemProperties), nameof(TemplateItemProperties.StackMaxSize));
        MethodInfo replacement = AccessTools.Method(typeof(StackPolicy), nameof(StackPolicy.OriginalGenerationLimit));

        int replaced = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(getter))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
                replaced++;
            }

            yield return instruction;
        }

        if (replaced == 0)
        {
            throw new InvalidOperationException("Native generation method changed; Smart Stacks disabled.");
        }
    }
}
