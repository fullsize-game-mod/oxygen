using System;
using System.Collections.Generic;
using UniversalResourceGenerator;
using UnityEngine;
using Generator = UniversalResourceGenerator.UniversalResourceGenerator;

static class UniversalChecks
{
    public static void Run()
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        ElementLoader.Elements.Clear();
        Assets.Prefabs.Clear();
        Assets.MissingPrefabs.Clear();
        GameUtil.Spawned.Clear();
        var iron = new Tag("Iron");
        var water = new Tag("Water");
        var steam = new Tag("Steam");
        var grain = new Tag("Grain");
        ElementLoader.Elements[iron] = new Element { tag = iron, IsSolid = true, highTemp = 1800 };
        ElementLoader.Elements[water] = new Element { tag = water, IsLiquid = true, lowTemp = 273, highTemp = 373 };
        ElementLoader.Elements[steam] = new Element { tag = steam, IsGas = true, lowTemp = 373, highTemp = 5000 };
        Assets.MissingPrefabs.Add(steam);
        var food = new GameObject();
        food.Components.AddRange(new object[] { new KPrefabID { PrefabTag = grain }, new Pickupable(),
            new Edible(), new PrimaryElement { MassPerUnit = 2 } });
        Assets.Prefabs[grain] = food;
        Assets.Prefabs[new Tag("Plant")] = new GameObject
        {
            Component = new Crop { cropVal = new CropVal { cropId = grain.Name, numProduced = 1 } }
        };
        var ingredient = new ComplexRecipe.RecipeElement { material = grain };
        ComplexRecipeManager.Get().recipes.Add(new ComplexRecipe { ingredients = new[] { ingredient }, results = new[] { ingredient } });

        var generator = new Generator();
        var filter = new Filterable();
        var power = new Operational { IsOperational = true };
        generator.Initialize(power, filter, new Building());
        filter.Initialize(generator);

        void Choose(ResourceMode mode, Tag tag)
        {
            if (generator.Mode != mode)
                generator.OnSidescreenButtonPressed();
            Check(generator.Mode == mode && !power.IsActive, "切换类型应停机");
            if (mode != ResourceMode.Solid)
                Check(filter.SelectedTag == GameTags.Void, "切换类型应清空原选择");
            Dictionary<Tag, HashSet<Tag>> options = null;
            GeneratorOptionsPatch.Postfix(filter, ref options);
            int count = 0;
            foreach (var tags in options.Values)
                foreach (var option in tags)
                    if (option != GameTags.Void)
                    {
                        Check(option == tag, "其他模式资源不应出现在列表中");
                        count++;
                    }
            Check(count == 1, "每种模式应只列出唯一匹配的测试产物");
            filter.SelectedTag = tag;
        }

        Choose(ResourceMode.Solid, iron);
        generator.SetSliderValue(2, 0);
        generator.Sim200ms(0.2f);
        Check(ElementLoader.Elements[iron].substance.TotalMass == 0.4f, "未接管也能产出固体");
        Choose(ResourceMode.Liquid, water);
        var liquid = Game.Instance.liquidConduitFlow;
        var gas = Game.Instance.gasConduitFlow;
        generator.Sim200ms(0.2f);
        Check(!power.IsActive, "无液管必须待机");
        liquid.Connected = true;
        generator.Sim200ms(0.2f);
        Check(liquid.Mass == 0.4f && gas.Mass == 0, "只向液管输出");
        Choose(ResourceMode.Gas, steam);
        generator.Sim200ms(0.2f);
        Check(!power.IsActive, "液管不能替代气管");
        gas.Connected = true;
        gas.Element = new Tag("Oxygen");
        gas.Mass = 0.2f;
        generator.Sim200ms(0.2f);
        Check(!power.IsActive && gas.Mass == 0.2f, "不能混入其他气体");
        gas.Mass = 0;
        power.IsOperational = false;
        generator.Sim200ms(0.2f);
        Check(!power.IsActive && gas.Mass == 0, "断电或红灯停机");
        power.IsOperational = true;
        generator.Sim200ms(1);
        Check(gas.Mass == 1 && gas.Temperature == 374 && liquid.Mass == 0.4f, "受管容限制并保持气态");
        generator.Sim200ms(0.2f);
        Check(!power.IsActive, "满管待机");

        foreach (var mode in new[] { ResourceMode.Food, ResourceMode.Harvest })
        {
            Choose(mode, grain);
            generator.Sim200ms(0.2f);
            Check(GameUtil.Spawned[^1].GetComponent<PrimaryElement>().Mass == 0.4f, "按质量生成");
        }
        Choose(ResourceMode.Item, grain);
        Check(generator.SliderUnits == "件/s" && generator.GetSliderValue(0) == 1, "件数速度独立");
        generator.SetSliderValue(0.5f, 0);
        generator.Sim200ms(1);
        Check(GameUtil.Spawned.Count == 2, "不足一件保留进度");
        var copy = new Generator();
        copy.Initialize(power, new Filterable { SelectedTag = grain }, new Building());
        copy.Trigger((int)GameHashes.CopySettings, generator.gameObject);
        copy.Sim200ms(1);
        Check(copy.Mode == ResourceMode.Item && copy.GetSliderValue(0) == 0.5f && GameUtil.Spawned.Count == 2,
            "复制模式与速度但不复制进度");
        generator.Sim200ms(1);
        Check(GameUtil.Spawned.Count == 3 && GameUtil.Spawned[^1].GetComponent<PrimaryElement>().Units == 1, "按完整件生成");
        Choose(ResourceMode.Solid, iron);
        Check(generator.SliderUnits == "kg/s" && generator.GetSliderValue(0) == 2, "恢复质量速度");
        Console.WriteLine("PASS: universal generator modes, filters, independent ports, temperature, blocking, rates and copy.");
    }
}

// 管道替身仅模拟出口格、容量和接收量，真实管网调度需进游戏验证。
class TestFlow(int port)
{
    public bool Connected;
    public float Mass, Temperature;
    public Tag Element;
    public bool HasConduit(int cell) => Connected && cell == port;
    public (float mass, Tag element) GetContents(int cell) => (Mass, Element);
    public float AddElement(int cell, Tag element, float amount, float temperature, byte disease, int count)
    {
        float accepted = Math.Min(1 - Mass, amount);
        Mass += accepted;
        Temperature = temperature;
        Element = element;
        return accepted;
    }
}
class Game
{
    public static readonly Game Instance = new();
    public TestFlow gasConduitFlow = new(1), liquidConduitFlow = new(0);
    public FlowUtilityNetwork gasConduitSystem = new(), liquidConduitSystem = new();
}
enum Endpoint { Source }
enum ConduitType { Liquid, Gas }
class FlowUtilityNetwork
{
    public class NetworkItem
    {
        public int Cell;
        public NetworkItem(ConduitType type, Endpoint endpoint, int cell, GameObject parent) => Cell = cell;
    }
    public void AddToNetworks(int cell, NetworkItem item, bool endpoint) { }
    public void RemoveFromNetworks(int cell, NetworkItem item, bool endpoint) { }
}
class ComplexRecipeManager
{
    static readonly ComplexRecipeManager Instance = new();
    public static ComplexRecipeManager Get() => Instance;
    public List<ComplexRecipe> recipes = new();
}
class ComplexRecipe
{
    public class RecipeElement { public Tag material; }
    public RecipeElement[] ingredients, results;
}
class DetailsScreen
{
    public static readonly DetailsScreen Instance = new();
    public void Refresh(GameObject target) { }
}
public interface ISingleSliderControl : ISliderControl { }
public interface ISidescreenButtonControl { }
public class ButtonMenuTextOverride { }
namespace UniversalResourceGenerator
{
    static class UniversalResourceGeneratorConfig
    {
        public const int GasOffset = 1;
        public const string ID = "UniversalResourceGenerator";
    }
}
