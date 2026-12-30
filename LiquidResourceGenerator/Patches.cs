using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace LiquidResourceGenerator
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterGeneratorPatch
    {
        private static void Prefix()
        {
            ModUtil.AddBuildingToPlanScreen("Utilities", LiquidResourceGeneratorConfig.ID);
        }
    }

    [HarmonyPatch(typeof(FilterSideScreen), nameof(FilterSideScreen.IsValidForTarget))]
    internal static class GeneratorResourceSelectionPatch
    {
        private static void Postfix(FilterSideScreen __instance, GameObject target, ref bool __result)
        {
            // 仅让本建筑使用原版单选资源侧栏，不改动原有筛选器的显示规则。
            if (!__instance.isLogicFilter && target != null && target.GetComponent<LiquidResourceGenerator>() != null)
                __result = true;
        }
    }

    [HarmonyPatch(typeof(Filterable), nameof(Filterable.GetTagOptions))]
    internal static class GeneratorLiquidOptionsPatch
    {
        internal static void Postfix(Filterable __instance, ref Dictionary<Tag, HashSet<Tag>> __result)
        {
            if (__instance.GetComponent<LiquidResourceGenerator>() == null)
                return;

            // 单独构建完整元素列表，不把未发现元素写入原版可能共享的发现记录。
            // 与原版及其他生成器保持一致，不能继承被其他补丁移入普通分类的 Void 行。
            // 同一标签跨分类缓存会在侧栏刷新时引发回收池重复键异常。
            var options = new Dictionary<Tag, HashSet<Tag>>
            {
                [GameTags.Void] = new HashSet<Tag> { GameTags.Void }
            };

            foreach (Element element in ElementLoader.elements)
            {
                if (!LiquidResourceSupport.IsSupported(element.tag))
                    continue;

                Tag category = element.materialCategory.IsValid ? element.materialCategory : GameTags.Other;
                if (!options.TryGetValue(category, out var resources))
                {
                    resources = new HashSet<Tag>();
                    options.Add(category, resources);
                }
                resources.Add(element.tag);
            }
            __result = options;
        }
    }
}
