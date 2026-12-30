using System;
using System.Collections.Generic;
using FoodResourceGenerator;
using LiquidResourceGenerator;
using PlantResourceGenerator;
using SolidResourceGenerator;
using UnityEngine;

namespace UniversalResourceGenerator
{
    internal enum ResourceMode { Solid, Liquid, Gas, Food, Harvest, Item }

    internal static class Resources
    {
        internal static bool SupportsElement(ResourceMode mode, Tag tag)
        {
            switch (mode)
            {
                case ResourceMode.Solid: return SolidResourceSupport.IsSupported(tag);
                case ResourceMode.Liquid: return LiquidResourceSupport.IsSupported(tag);
                case ResourceMode.Gas:
                    // 气体直接注入管道，不要求存在可拾取的掉落实体。
                    Element gas = ElementLoader.GetElement(tag);
                    return gas != null && gas.tag == tag && gas.IsGas && !gas.IsVacuum &&
                        !gas.disabled && gas.substance != null && !float.IsInfinity(gas.lowTemp) &&
                        !float.IsInfinity(gas.highTemp) && Math.Max(1f, gas.lowTemp + 1f) <= gas.highTemp - 1f;
                default: return false;
            }
        }

        internal static GameObject GetPrefab(ResourceMode mode, Tag tag)
        {
            switch (mode)
            {
                case ResourceMode.Food: return FoodResourceSupport.GetPrefab(tag);
                case ResourceMode.Harvest: return PlantResourceSupport.GetPrefab(tag);
                case ResourceMode.Item: return ItemResourceSupport.GetPrefab(tag);
                default: return null;
            }
        }

        internal static Dictionary<Tag, HashSet<Tag>> Options(ResourceMode mode)
        {
            // 保留原版无选择行，重叠资源沿用各独立版的分类，避免侧栏回收同一行两次。
            var options = mode == ResourceMode.Item ? ItemResourceSupport.GetOptions() : new Dictionary<Tag, HashSet<Tag>>();
            options[GameTags.Void] = new HashSet<Tag> { GameTags.Void };

            void Add(Tag category, Tag tag)
            {
                if (!category.IsValid || category == GameTags.Void)
                    category = GameTags.Other;
                if (!options.TryGetValue(category, out var tags))
                    options[category] = tags = new HashSet<Tag>();
                tags.Add(tag);
            }

            switch (mode)
            {
                case ResourceMode.Food:
                    foreach (Tag tag in FoodResourceSupport.GetIngredients())
                        if (FoodResourceSupport.GetPrefab(tag) != null)
                            Add(GameTags.CookingIngredient, tag);
                    break;
                case ResourceMode.Harvest:
                    foreach (Tag tag in PlantResourceSupport.GetHarvests())
                        Add(PlantResourceSupport.GetCategory(tag), tag);
                    break;
                case ResourceMode.Item:
                    break;
                default:
                    foreach (Element element in ElementLoader.elements)
                        if (SupportsElement(mode, element.tag))
                            Add(element.materialCategory, element.tag);
                    break;
            }
            return options;
        }
    }
}
