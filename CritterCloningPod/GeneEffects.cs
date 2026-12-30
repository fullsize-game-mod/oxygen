using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace CritterCloningPod
{
    internal static class GeneEffects
    {
        // 存档只记录个体的基因标签。读档后重新建立运行时属性和详情状态，不修改物种预制体。
        private static readonly Tag[] Tags = System.Array.ConvertAll(Genes.All, gene => new Tag("CCP_Gene_" + gene));
        private static readonly StatusItem[] Statuses = new StatusItem[Tags.Length];

        internal static void Mark(GameObject clone, Gene gene) =>
            clone.GetComponent<KPrefabID>().AddTag(Tags[(int)gene], true);

        internal static bool HasYield(GameObject owner) =>
            owner != null && owner.GetComponent<KPrefabID>()?.HasTag(Tags[(int)Gene.Yield]) == true;

        [HarmonyPatch(typeof(CreatureBrain), "OnSpawn")]
        private static class RestoreGene
        {
            private static void Postfix(CreatureBrain __instance)
            {
                var id = __instance.GetComponent<KPrefabID>();
                if (!id.HasAnyTags(Tags))
                    return;
                // 等各生物监视器初始化完毕，再读取个体的年龄、热量、驯化等状态。
                GameScheduler.Instance.ScheduleNextGameTick("CCP.ApplyGene", Apply, __instance.gameObject);
            }
        }

        internal static void Apply(object data)
        {
            var creature = data as GameObject;
            if (creature == null)
                return;
            var id = creature.GetComponent<KPrefabID>();
            int index = System.Array.FindIndex(Tags, tag => id.HasTag(tag));
            if (index < 0)
                return;
            var gene = (Gene)index;
            var selectable = creature.GetComponent<KSelectable>();
            var status = Statuses[index] ??= new StatusItem("CCP_Gene_" + gene,
                "克隆基因 · " + Genes.Name(gene), Genes.Description(gene), "",
                StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID,
                showWorldIcon: false);
            if (selectable == null || selectable.HasStatusItem(status))
                return;

            // 旧存档或第三方生物可能更改了监视器，不为缺失的属性显示已生效状态。
            switch (gene)
            {
                case Gene.Longevity:
                    if (!Modify(creature.GetSMI<AgeMonitor.Instance>()?.age?.maxAttribute, 1f, gene))
                        return;
                    break;
                case Gene.Digestion:
                    if (!Modify(creature.GetSMI<CreatureCalorieMonitor.Instance>()?.calories?.deltaAttribute, -0.5f, gene))
                        return;
                    break;
                case Gene.Fertility:
                    if (!Modify(creature.GetSMI<FertilityMonitor.Instance>()?.fertility?.deltaAttribute, 1f, gene))
                        return;
                    break;
                case Gene.Tame:
                    var wild = creature.GetSMI<WildnessMonitor.Instance>();
                    if (wild == null)
                        return;
                    if (wild.IsWild())
                        wild.Tame();
                    break;
                case Gene.Immortal:
                    var age = creature.GetSMI<AgeMonitor.Instance>()?.age;
                    if (age == null)
                        return;
                    age.SetValue(0f);
                    age.paused = true;
                    break;
            }
            selectable.AddStatusItem(status);
        }

        private static bool Modify(AttributeInstance attribute, float multiplier, Gene gene)
        {
            if (attribute == null)
                return false;
            attribute.Add(new AttributeModifier(attribute.Id, multiplier, Genes.Name(gene), true));
            return true;
        }
    }

    // 只调整胃中用于排泄换算的记录，不改变实际摄入热量、食物扣减或共享食谱。
    [HarmonyPatch(typeof(CreatureCalorieMonitor.Stomach), nameof(CreatureCalorieMonitor.Stomach.Consume))]
    internal static class GeneYieldPatch
    {
        internal static void Prefix(GameObject ___owner, ref float __1)
        {
            if (__1 > 0f && GeneEffects.HasYield(___owner))
                __1 *= 2f;
        }
    }
}
