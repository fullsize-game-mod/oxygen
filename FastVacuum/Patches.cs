using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace FastVacuum
{
    [HarmonyPatch(typeof(PlayerController), "OnPrefabInit")]
    internal static class RegisterVacuumToolPatch
    {
        internal static void Postfix(PlayerController __instance)
        {
            if (__instance.tools.Any(tool => tool is FastVacuumTool))
                return;
            DragTool source = __instance.tools.OfType<ClearTool>().FirstOrDefault();
            if (source == null)
            {
                Debug.LogWarning("[FastVacuum] ClearTool is unavailable; cannot register vacuum tool.");
                return;
            }

            // Configure on an inactive object before KMonoBehaviour initializes its visuals.
            var go = new GameObject(FastVacuumTool.ID);
            go.SetActive(false);
            go.transform.SetParent(__instance.transform, false);
            var vacuum = go.AddComponent<FastVacuumTool>();
            vacuum.ConfigureFrom(source);
            var tools = __instance.tools;
            Array.Resize(ref tools, tools.Length + 1);
            tools[tools.Length - 1] = vacuum;
            __instance.tools = tools;
            go.SetActive(true);
            go.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(ToolMenu), "CreateBasicTools")]
    internal static class RegisterVacuumMenuPatch
    {
        internal static void Postfix(ToolMenu __instance)
        {
            if (__instance.basicTools.Any(collection => collection.tools.Any(tool => tool.toolName == FastVacuumTool.ID)))
                return;
            __instance.basicTools.Add(ToolMenu.CreateToolCollection(
                Mod.Name, "icon_action_empty_pipes", Action.NumActions,
                FastVacuumTool.ID, Mod.Tooltip, false));
        }
    }
}
