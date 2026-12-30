using System;
using System.Collections.Generic;
using Klei.AI;

namespace HarmonyLib
{
    internal class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string name) { } }
}

namespace Klei.AI
{
    internal record AttributeModifier(string Id, float Value, string Name, bool IsMultiplier);
    internal class AttributeInstance
    {
        public string Id => "Test";
        public List<AttributeModifier> Modifiers = new();
        public void Add(AttributeModifier modifier) => Modifiers.Add(modifier);
    }
    internal class AmountInstance
    {
        public AttributeInstance maxAttribute = new(), deltaAttribute = new();
        public float value = 10f;
        public bool paused { get; set; }
        public void SetValue(float amount) => value = amount;
    }
}

internal class AgeMonitor
{
    public class Def { }
    public class Instance { public AmountInstance age = new(); }
}
internal class WildnessMonitor
{
    public class Def { }
    public class Instance
    {
        private bool wild = true;
        public bool IsWild() => wild;
        public void Tame() => wild = false;
    }
}
internal class FertilityMonitor
{
    public class Def { }
    public class Instance { public AmountInstance fertility = new(); }
}
internal class CreatureCalorieMonitor
{
    public class Def { public Diet diet = new(); }
    public class Instance { public AmountInstance calories = new(); }
    public class Stomach { public void Consume(Tag tag, float calories) { } }
}
internal class Diet
{
    public record Info(Tag producedElement, float producedConversionRate);
    public Info[] infos = Array.Empty<Info>();
}

internal class GameScheduler
{
    public static GameScheduler Instance = new();
    public void ScheduleNextGameTick(string name, Action<object> apply, object data) => apply(data);
}
internal class KSelectable
{
    public List<StatusItem> Items = new();
    public bool HasStatusItem(StatusItem item) => Items.Contains(item);
    public void AddStatusItem(StatusItem item) => Items.Add(item);
}
internal enum NotificationType { Neutral }
internal static class OverlayModes { public static class None { public const int ID = 0; } }
internal record StatusItem(string Id, string Name, string Tooltip, string Icon, StatusItem.IconType Type,
    NotificationType Notification, bool Multiple, int Overlay, bool showWorldIcon)
{
    public enum IconType { Info }
}
