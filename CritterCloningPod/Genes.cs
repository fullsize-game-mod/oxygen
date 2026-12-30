using System;
using System.Collections.Generic;
using UnityEngine;

namespace CritterCloningPod
{
    internal enum Gene { None, Longevity, Digestion, Fertility, Yield, Tame, Immortal }

    internal static class Genes
    {
        internal const int DefaultChance = 20;
        internal static readonly Gene[] All = (Gene[])Enum.GetValues(typeof(Gene));

        internal static string Name(Gene gene) => gene switch
        {
            Gene.Longevity => "长寿",
            Gene.Digestion => "高效消化",
            Gene.Fertility => "快速繁殖",
            Gene.Yield => "超级代谢",
            Gene.Tame => "天生温顺",
            Gene.Immortal => "永生",
            _ => "无属性突变"
        };

        internal static string Description(Gene gene) => gene switch
        {
            Gene.Longevity => "寿命上限 +100%",
            Gene.Digestion => "热量消耗 −50%",
            Gene.Fertility => "繁殖进度增长速度 +100%",
            Gene.Yield => "同等进食量的排泄产量 +100%",
            Gene.Tame => "出生即驯化",
            Gene.Immortal => "停止衰老，仍会因饥饿、伤害等死亡",
            _ => "保留该物种的原有属性"
        };

        internal static Gene Roll(GameObject prefab, int chance, Func<int, int, int> range)
        {
            if (chance <= 0 || range(0, 100) >= chance)
                return Gene.None;

            // 按同族突变后的实际物种筛选，避免给没有对应机制的生物分配无效基因。
            var choices = new List<Gene>(6);
            if (prefab.GetDef<AgeMonitor.Def>() != null)
            {
                choices.Add(Gene.Longevity);
                choices.Add(Gene.Immortal);
            }
            var calories = prefab.GetDef<CreatureCalorieMonitor.Def>();
            if (calories != null)
            {
                choices.Add(Gene.Digestion);
                if (calories.diet?.infos != null && Array.Exists(calories.diet.infos,
                    food => food.producedConversionRate > 0f && food.producedElement.IsValid &&
                        food.producedElement != GameTags.Void))
                    choices.Add(Gene.Yield);
            }
            if (prefab.GetDef<FertilityMonitor.Def>() != null)
                choices.Add(Gene.Fertility);
            if (prefab.GetDef<WildnessMonitor.Def>() != null)
                choices.Add(Gene.Tame);
            return choices.Count == 0 ? Gene.None : choices[range(0, choices.Count)];
        }
    }
}
