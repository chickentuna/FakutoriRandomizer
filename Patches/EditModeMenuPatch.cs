using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.Models;
using FakutoriArchipelago.Archipelago;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace FakutoriArchipelago;

[HarmonyPatch(typeof(EditModeMenu))]
class EditModeMenuPatch
{
    public static Sprite MoneySprite;
    public static Sprite ManaSprite;
    public static Sprite StarPowerSprite;
    public static Sprite ArchipelagoSprite;
    public static Sprite ArchipelagoWhiteSprite;
    public static Sprite ArchipelagoSDFSprite;

    [HarmonyPatch("FillItems")]
    [HarmonyPostfix]
    static void PostFillItems(EditModeMenu __instance)
    {
        var currentLayerField = AccessTools.Field(typeof(EditModeMenu), "currentLayer");
        var currentLayer = (EditModeLayer)currentLayerField.GetValue(__instance);
        if (currentLayer != EditModeLayer.Machines)
        {
            return;
        }

        // Game has just filled the menu with the standard icons.
        var menuItemsField = AccessTools.Field(typeof(EditModeMenu), "menuItems");
        var menuItems = (List<SelectMenuItem>)menuItemsField.GetValue(__instance);
        var lib = AbstractSingleton<BlocksManager>.Instance.blocksLibrary;

        List<BlockData> machinesToKeepBecauseUnlocked = lib.machineBlocks.Where(blockData =>
            Plugin.UnlockedItemIds.Contains(blockData.blockId)
        ).ToList();
        List<ItemInfo> toAddToShop = BuildShopItemList(lib);

        // Remove everything from the shop
        int indexAtWhichToClear = 3;
        for (int i = menuItems.Count - 1; i >= indexAtWhichToClear; i--)
        {
            UnityEngine.Object.Destroy(menuItems[i].gameObject);
            menuItems.RemoveAt(i);
        }

        var AddItemMethod = AccessTools.Method(typeof(EditModeMenu), "AddItem",
            new Type[] {
                    typeof(Sprite),      // uiSprite
                    typeof(string),      // name
                    typeof(string),      // price
                    typeof(bool),        // showShadow
                    typeof(SelectionTool), // tool (base class of UnlockMachineBlockTool)
                    typeof(bool),        // isLocked
                    typeof(int)          // atIndex
            }
        );

        // Put unlocked machines back into the menu
        foreach (BlockData blockData in machinesToKeepBecauseUnlocked)
        {
            AddItemMethod.Invoke(__instance, new object[] {
                ProgressManagerPatch.BlockSprites[blockData.blockId],
                blockData.blockName,
                blockData.moneyValue.ToString(),
                true,
                new PlaceMachineBlockTool(blockData) as SelectionTool,
                false,
                -1
            });
        }

        // Put buyable things into the menu
        foreach (ItemInfo itemInfo in toAddToShop)
        {
            var (blockForSale, sprite) = CreateShopBlockData(itemInfo, lib);
            SelectionTool selectionTool = new UnlockMachineBlockTool(blockForSale);
            ProgressManagerPatch.ShopLocationIdFromBlockData.TryAdd(blockForSale, itemInfo.LocationId);

            AddItemMethod.Invoke(__instance, new object[] {
                sprite != null ? sprite : ProgressManagerPatch.BlockSprites[1],
                blockForSale.blockName,
                blockForSale.unlockCost.ToString(),
                true,
                selectionTool,
                true,
                -1
            });
        }
    }

    static List<ItemInfo> BuildShopItemList(BlocksLibrary lib)
    {
        var toAddToShop = new List<ItemInfo>();

        foreach (var kv in ProgressManagerPatch.ShopLocations)
        {
            long shoplocationId = kv.Key;
            ItemInfo itemInfo = kv.Value;

            if (ArchipelagoClient.session.Locations.AllLocationsChecked.Contains(shoplocationId))
            {
                continue;
            }

            if (itemInfo.Player.Name == ArchipelagoClient.ServerData.SlotName)
            {
                // Handle items 100X (filler items)
                if (itemInfo.ItemId >= Constants.Filler500GoldItemId)
                {
                    toAddToShop.Add(itemInfo);
                    continue;
                }

                // Skip the item if already owned
                if (Plugin.UnlockedItemIds.Contains(itemInfo.ItemId))
                {
                    continue;
                }

                BlockData blockForSale = lib.GetBlockDataById((int)itemInfo.ItemId);
                var unlockCostField = AccessTools.Field(typeof(BlockData), "UnlockCost");
                unlockCostField.SetValue(blockForSale, ProgressManagerPatch.BlockUnlockCosts[shoplocationId]);
                toAddToShop.Add(itemInfo);
            }
            else
            {
                toAddToShop.Add(itemInfo);
            }
        }

        return toAddToShop;
    }

    static (BlockData blockForSale, Sprite sprite) CreateShopBlockData(ItemInfo itemInfo, BlocksLibrary lib)
    {
        var BlockIdField = AccessTools.Field(typeof(BlockData), "BlockId");
        var NameKeyField = AccessTools.Field(typeof(BlockData), "NameKey");
        var UnlockCostField = AccessTools.Field(typeof(BlockData), "UnlockCost");

        if (itemInfo.Player.Name != ArchipelagoClient.ServerData.SlotName)
        {
            // Remote item
            var block = ScriptableObject.CreateInstance<BlockData>();
            BlockIdField.SetValue(block, (int)itemInfo.ItemId);
            UnlockCostField.SetValue(block, ProgressManagerPatch.BlockUnlockCosts[itemInfo.LocationId]);
            NameKeyField.SetValue(block, $"custom_{itemInfo.ItemDisplayName} ({itemInfo.Player.Name})");
            return (block, ArchipelagoSprite);
        }

        if (itemInfo.ItemId >= Constants.Filler500GoldItemId)
        {
            var block = ScriptableObject.CreateInstance<BlockData>();
            BlockIdField.SetValue(block, (int)itemInfo.ItemId);
            UnlockCostField.SetValue(block, ProgressManagerPatch.BlockUnlockCosts[itemInfo.LocationId]);

            Sprite sprite = null;
            if (itemInfo.ItemId == Constants.Filler500GoldItemId)
            {
                NameKeyField.SetValue(block, "custom_500 gold");
                sprite = MoneySprite;
            }
            else if (itemInfo.ItemId == Constants.Filler1000GoldItemId)
            {
                NameKeyField.SetValue(block, "custom_1000 gold");
                sprite = MoneySprite;
            }
            else if (itemInfo.ItemId == Constants.Filler500ManaItemId)
            {
                NameKeyField.SetValue(block, "custom_500 mana");
                sprite = ManaSprite;
            }
            else if (itemInfo.ItemId == Constants.FillerFullStarpowerItemId)
            {
                NameKeyField.SetValue(block, "custom_Full starpower");
                sprite = StarPowerSprite;
            }

            return (block, sprite);
        }

        var localBlock = lib.GetBlockDataById((int)itemInfo.ItemId);
        return (localBlock, ProgressManagerPatch.BlockSprites[localBlock.blockId]);
    }

    [HarmonyPatch("UnlockMachineAtIndex")]
    [HarmonyPrefix]
    static bool PreUnlockMachineAtIndex(EditModeMenu __instance, int atIndex)
    {
        var menuItemsField = AccessTools.Field(typeof(EditModeMenu), "menuItems");
        var menuItems = (List<SelectMenuItem>)menuItemsField.GetValue(__instance);

        BlockData data = (menuItems[atIndex].tool as UnlockMachineBlockTool).blockData;
        AbstractSingleton<CurrencyManager>.Instance.SpendCurrencies(data.unlockCost, 0, null);
        AbstractSingleton<SFXManager>.Instance.PlayUISfx(SFX.Menus.UnlockCurrency, 0f, null);
        UnityEngine.Object.Destroy(menuItems[atIndex].gameObject);
        menuItems.RemoveAt(atIndex);

        // I have just bought a check.
        if (ProgressManagerPatch.ShopLocationIdFromBlockData.TryGetValue(data, out long shopLocationId))
        {
            Plugin.DoCheck(shopLocationId);
        }
        else
        {
            Plugin.BepinLogger.LogWarning($"Problem! bought a {data.blockName} from the shop, but there was no associated shop location ID");
            Plugin.BepinLogger.LogWarning("ShopLocationIds:");
            foreach (var kv in ProgressManagerPatch.ShopLocationIdFromBlockData)
            {
                Plugin.BepinLogger.LogWarning($" - {kv.Key.blockName}: {kv.Value}");
            }
        }



        return false;
    }
}
