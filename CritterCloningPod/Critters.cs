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
