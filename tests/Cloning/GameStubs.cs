using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 仅模拟预制体查询，变种筛选和概率判定直接执行 Mod 源码。
internal readonly record struct Tag(string Name)
{
    public bool IsValid => !string.IsNullOrEmpty(Name);
}

internal static class GameTags
{
    public static readonly Tag Void = new("Void"), Creature = new("Creature"), Robot = new("Robot"),
        HideFromSpawnTool = new("Hidden"), SwimmingCreature = new("Swimmer");
}

internal class KPrefabID
{
    public Tag PrefabTag;
    public HashSet<Tag> Tags = new() { GameTags.Creature };
    public bool Enabled = true;
    public bool HasTag(Tag tag) => Tags.Contains(tag);
    public bool GetRequiredDlcIds() => Enabled;
    public bool GetForbiddenDlcIds() => false;
}

internal static class DlcManager
{
    public static bool IsCorrectDlcSubscribed(bool enabled, bool forbidden) => enabled && !forbidden;
}

internal class CreatureBrain { public Tag species; }
internal class MinionIdentity { }
internal class BabyMonitor { public class Def { } }

namespace UnityEngine
{
    internal class GameObject
    {
        public readonly Dictionary<Type, object> Components = new();
        public T GetComponent<T>() where T : class => Components.GetValueOrDefault(typeof(T)) as T;
        public T GetDef<T>() where T : class => GetComponent<T>();
    }
}

internal static class Assets
{
    private static readonly Dictionary<Tag, GameObject> Prefabs = new();
    public static GameObject TryGetPrefab(Tag tag) => Prefabs.GetValueOrDefault(tag);
    public static IEnumerable<GameObject> GetPrefabsWithComponent<T>() where T : class =>
        Prefabs.Values.Where(p => p.GetComponent<T>() != null);

    public static GameObject Add(string name, string species, params Tag[] tags)
    {
        var id = new KPrefabID { PrefabTag = new Tag(name) };
        id.Tags.UnionWith(tags);
        var prefab = new GameObject();
        prefab.Components[typeof(KPrefabID)] = id;
        prefab.Components[typeof(CreatureBrain)] = new CreatureBrain { species = new Tag(species) };
        Prefabs.Add(id.PrefabTag, prefab);
        return prefab;
    }
}
