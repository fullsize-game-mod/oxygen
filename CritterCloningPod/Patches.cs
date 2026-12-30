using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace CritterCloningPod
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterPodPatch
    {
        private static void Prefix()
        {
            ModUtil.AddBuildingToPlanScreen("Food", CritterCloningPodConfig.ID);
        }
    }

    [HarmonyPatch(typeof(FilterSideScreen), nameof(FilterSideScreen.IsValidForTarget))]
    internal static class CritterSelectionPatch
    {
        private static void Postfix(FilterSideScreen __instance, GameObject target, ref bool __result)
        {
            // 仅让本建筑使用原版单选资源侧栏，不改动原有筛选器的显示规则。
            if (!__instance.isLogicFilter && target != null && target.GetComponent<CritterCloningPod>() != null)
                __result = true;
        }
    }

    [HarmonyPatch(typeof(Filterable), nameof(Filterable.GetTagOptions))]
    internal static class CritterOptionsPatch
    {
        internal static void Postfix(Filterable __instance, ref Dictionary<Tag, HashSet<Tag>> __result)
        {
            var pod = __instance.GetComponent<CritterCloningPod>();
            if (pod != null)
                __result = Critters.Options();
        }
    }
}
