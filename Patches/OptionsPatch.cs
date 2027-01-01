using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FakutoriArchipelago;

[HarmonyPatch]
internal static class OptionsPatch
{
    static readonly Type OptionsMenuType = AccessTools.TypeByName("Fakutori.UI.Options.OptionsMenu");

    static readonly FieldInfo TabsComponentField = AccessTools.Field(OptionsMenuType, "TabsComponent");
    static readonly FieldInfo TabComponentsField = AccessTools.Field(typeof(Tabs), "TabComponents");
    static readonly FieldInfo TabItemsField = AccessTools.Field(typeof(Tabs), "tabItems");
    static readonly FieldInfo ControlsField = AccessTools.Field(typeof(UIWindow), "controls");

    static readonly FieldInfo InputFieldField = AccessTools.Field(typeof(ModalWindow), "InputField");
    static readonly FieldInfo PrimaryButtonField = AccessTools.Field(typeof(ModalWindow), "PrimaryButton");
    static readonly FieldInfo LabelTextField = AccessTools.Field(typeof(ModalWindow), "LabelText");
    static readonly FieldInfo TitleTextField = AccessTools.Field(typeof(ModalWindow), "TitleText");

    static MethodBase TargetMethod()
    {
        return AccessTools.Method(OptionsMenuType, "Start");
    }

    [HarmonyPostfix]
    static void AddArchipelagoTab(MonoBehaviour __instance)
    {
        try
        {
            var tabs = (Tabs)TabsComponentField.GetValue(__instance);
            var tabComponents = (Tab[])TabComponentsField.GetValue(tabs);
            var tabItems = (Tabs.TabItem[])TabItemsField.GetValue(tabs);
            if (tabs == null || tabComponents == null || tabItems == null
                || tabComponents.Length == 0 || tabItems.Length == 0)
            {
                Plugin.BepinLogger.LogWarning("OptionsPatch: tabs not initialized as expected; skipping.");
                return;
            }

            var newTab = UnityEngine.Object.Instantiate(
                tabComponents[0].gameObject, tabComponents[0].transform.parent).GetComponent<Tab>();
            newTab.name = "AP_Tab";

            var srcContainer = (RectTransform)tabItems[0].target.transform;
            var newContainer = UnityEngine.Object.Instantiate(
                srcContainer.gameObject, srcContainer.parent).GetComponent<RectTransform>();
            newContainer.name = "AP_TabContainer";
            foreach (Transform child in newContainer)
            {
                UnityEngine.Object.Destroy(child.gameObject);
            }

            var extendedTabs = new Tab[tabComponents.Length + 1];
            Array.Copy(tabComponents, extendedTabs, tabComponents.Length);
            extendedTabs[tabComponents.Length] = newTab;
            TabComponentsField.SetValue(tabs, extendedTabs);

            var modal = AbstractSingleton<UIManager>.Instance.modalWindow;
            var inputTemplate = (TMP_InputField)InputFieldField.GetValue(modal);
            var buttonTemplate = (Button)PrimaryButtonField.GetValue(modal);
            var labelTemplate = (TMP_Text)(LabelTextField.GetValue(modal) ?? TitleTextField.GetValue(modal));

            var controls = ControlsField.GetValue(__instance);

            var ui = newContainer.gameObject.AddComponent<ArchipelagoUI>();
            ui.Build(inputTemplate, buttonTemplate, labelTemplate, controls);

            var newItems = new Tabs.TabItem[tabItems.Length + 1];
            Array.Copy(tabItems, newItems, tabItems.Length);
            newItems[tabItems.Length] = new Tabs.TabItem("Archipelago", newContainer.gameObject);
            tabs.Init(newItems);

            Plugin.BepinLogger.LogInfo("OptionsPatch: added Archipelago settings tab.");
        }
        catch (Exception e)
        {
            Plugin.BepinLogger.LogError("OptionsPatch.AddArchipelagoTab failed: " + e);
        }
    }
}
