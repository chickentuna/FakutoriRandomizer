using System.Reflection;
using FakutoriArchipelago.Archipelago;
using HarmonyLib;

namespace FakutoriArchipelago;

[HarmonyPatch(typeof(Fire), "BlockAction")]
internal static class FirePatch
{
    static readonly FieldInfo EvolutionBlockField = AccessTools.Field(typeof(Fire), "EvolutionBlock");

    [HarmonyPrefix]
    static void Prefix(Fire __instance, ref BlockData __state)
    {
        __state = null;
        if (!ArchipelagoClient.Authenticated) return;

        var evolvedBlock = EvolutionBlockField.GetValue(__instance) as BlockData;
        if (evolvedBlock != null && (Plugin.UnlockedItemIds == null || !Plugin.UnlockedItemIds.Contains(evolvedBlock.blockId)))
        {
            __state = evolvedBlock;
            EvolutionBlockField.SetValue(__instance, null);
        }
    }

    [HarmonyFinalizer]
    static void Finalizer(Fire __instance, BlockData __state)
    {
        if (__state != null)
        {
            EvolutionBlockField.SetValue(__instance, __state);
        }
    }
}
