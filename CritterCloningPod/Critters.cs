using System.Collections.Generic;
using UnityEngine;

namespace CritterCloningPod
{
    internal static class Critters
    {
        internal static GameObject Resolve(Tag tag)
        {
            if (!tag.IsValid || tag == GameTags.Void)
                return null;

            var prefab = Assets.TryGetPrefab(tag);
            var id = prefab?.GetComponent<KPrefabID>();
            // 选单和读档恢复使用同一限制，避免切换 DLC 后生成失效物种。
            if (id == null || id.PrefabTag != tag || !id.HasTag(GameTags.Creature) ||
                id.HasTag(GameTags.Robot) || id.HasTag(GameTags.HideFromSpawnTool) ||
                prefab.GetComponent<CreatureBrain>() == null || prefab.GetComponent<MinionIdentity>() != null ||
                prefab.GetDef<BabyMonitor.Def>() != null ||
                !DlcManager.IsCorrectDlcSubscribed(id.GetRequiredDlcIds(), id.GetForbiddenDlcIds()))
                return null;
            return prefab;
        }

        internal static GameObject[] Variants(GameObject original)
        {
            if (original == null)
                return System.Array.Empty<GameObject>();
            Tag species = original.GetComponent<CreatureBrain>().species;
            if (!species.IsValid || species == GameTags.Void)
                return System.Array.Empty<GameObject>();

            // 仅在选种或读档时建立候选列表，避免每个模拟步扫描所有生物。
            var source = original.GetComponent<KPrefabID>();
            var variants = new List<GameObject>();
            foreach (GameObject prefab in Assets.GetPrefabsWithComponent<CreatureBrain>())
            {
                var id = prefab?.GetComponent<KPrefabID>();
                if (id == null || id.PrefabTag == source.PrefabTag ||
                    prefab.GetComponent<CreatureBrain>().species != species ||
                    id.HasTag(GameTags.SwimmingCreature) != source.HasTag(GameTags.SwimmingCreature))
                    continue;

                // 沿用选单的成年、DLC 和隐藏对象限制，且只取当前注册的预制体。
                if (Resolve(id.PrefabTag) == prefab)
                    variants.Add(prefab);
            }
            return variants.ToArray();
        }

        internal static GameObject PickClone(GameObject original, GameObject[] variants, int chance,
            System.Func<int, int, int> range)
        {
            // 整数随机区间不含上界，确保 0% 永不突变，100% 有候选必突变。
            if (chance <= 0 || variants.Length == 0 || range(0, 100) >= chance)
                return original;
            return variants[range(0, variants.Length)];
        }

        internal static Dictionary<Tag, HashSet<Tag>> Options()
        {
            var creatures = new HashSet<Tag>();
            foreach (GameObject prefab in Assets.GetPrefabsWithComponent<CreatureBrain>())
            {
                var id = prefab?.GetComponent<KPrefabID>();
                if (id != null && Resolve(id.PrefabTag) != null)
                    creatures.Add(id.PrefabTag);
            }
            return new Dictionary<Tag, HashSet<Tag>>
            {
                [GameTags.Void] = new HashSet<Tag> { GameTags.Void },
                [GameTags.Creature] = creatures
            };
        }
    }
}
