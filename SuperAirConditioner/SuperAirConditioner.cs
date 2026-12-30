using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;

[assembly: AssemblyVersion("1.2.0.0")]
namespace SuperAirConditionerMod
{
    public sealed class Mod : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            const string key = "STRINGS.BUILDINGS.PREFABS.SUPERAIRCONDITIONER.";
            Strings.Add(key + "NAME", "超级空调");
            Strings.Add(key + "DESC", "直接吸入周围气体，调温后排回房间，无需气体管道。");
            Strings.Add(key + "EFFECT", "从机身向外沿上下左右搜索 " + AirExchange.Radius + " 格，轮流吸入连通区域的气体，调温后优先送回吸气处。墙和液体会阻挡循环。\n\n可设置 −500～500°C；低于游戏最低温度的设定按 1 K（−272.15°C）处理。默认 20°C。\n\n耗电 240 瓦，循环流量最多 1 千克/秒。绿信号运行，红信号停机；未连接自动化线时正常运行。\n\n不改变气体种类和质量，不额外向建筑排热；排出后正常换热、相变。");
            Strings.Add("STRINGS.UI.UISIDESCREENS.SUPERAIRCONDITIONER.TITLE", "目标温度");
            Strings.Add("STRINGS.UI.UISIDESCREENS.SUPERAIRCONDITIONER.TOOLTIP", "可设置 −500～500°C，低温实际下限为 1 K（−272.15°C）。");
            base.OnLoad(harmony);
            Debug.Log("[SuperAirConditioner] v1.2.0 loaded; rotating intake, range " + AirExchange.Radius + " cells; no pipes; slider -500 to 500 C.");
        }
    }

    public class SuperAirConditionerConfig : IBuildingConfig
    {
        public const string ID = "SuperAirConditioner";
        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(ID, 2, 2, "airconditioner_kanim", 100, 120f,
                BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.ALL_METALS, 1600f,
                BuildLocationRule.OnFloor, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NOISY.TIER2, 0.2f);
            BuildingTemplates.CreateElectricalBuildingDef(def);
            def.EnergyConsumptionWhenActive = 240f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.Overheatable = false;
            def.ThermalConductivity = 5f;
            def.InputConduitType = ConduitType.None;
            def.OutputConduitType = ConduitType.None;
            def.PowerInputOffset = new CellOffset(1, 0);
            def.PermittedRotations = PermittedRotations.FlipH;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1));
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<LoopingSounds>();
            var storage = BuildingTemplates.CreateDefaultStorage(go, false);
            storage.capacityKg = TemperatureRules.BufferKg;
            storage.showInUI = true;
            storage.allowItemRemoval = false;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            var consumer = go.AddOrGet<ElementConsumer>();
            consumer.configuration = ElementConsumer.Configuration.AllGas;
            consumer.elementToConsume = SimHashes.Vacuum;
            consumer.consumptionRate = TemperatureRules.RateKgPerSecond;
            // The controller moves the sample point. Only draw from that cell.
            consumer.consumptionRadius = 1;
            consumer.storeOnConsume = true;
            consumer.showInStatusPanel = false;
            consumer.showDescriptor = false;
            consumer.ignoreActiveChanged = true;
            go.AddOrGet<SuperAirConditionerControl>();
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = new Tag(ID);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGetDef<PoweredActiveController.Def>().showWorkingStatus = true;
            Debug.Log("[SuperAirConditioner] Ambient prefab configured: no pipe ports, AllGas intake, 240 W, automation.");
        }
    }

    // Keep the component and serialized field names so existing targets survive updates.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SuperAirConditionerControl : KMonoBehaviour, ISingleSliderControl, ISim200ms, IGameObjectEffectDescriptor
    {
        [Serialize] private float targetCelsius = TemperatureRules.DefaultCelsius;
        private Storage storage;
        private ElementConsumer consumer;
        private Operational operational;
        private Rotatable rotatable;
        private KSelectable selectable;
        private Guid noGasStatus;
        private int intakeCell = Grid.InvalidCell;
        private readonly AirExchange exchange = new AirExchange();
        public float TargetCelsius { get { return TemperatureRules.Clamp(targetCelsius); } }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            targetCelsius = TemperatureRules.Clamp(targetCelsius);
            storage = GetComponent<Storage>();
            consumer = GetComponent<ElementConsumer>();
            operational = GetComponent<Operational>();
            rotatable = GetComponent<Rotatable>();
            selectable = GetComponent<KSelectable>();
            consumer.EnableConsumption(false);
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
            Subscribe((int)GameHashes.OperationalChanged, OnOperationalChanged);
        }
        private void OnOperationalChanged(object data)
        {
            if (!operational.IsOperational) Stop();
        }
        private void Stop()
        {
            consumer.EnableConsumption(false);
            operational.SetActive(false, false);
            SetNoGasStatus(false);
        }
        private void SetNoGasStatus(bool visible)
        {
            if (selectable != null)
                noGasStatus = selectable.ToggleStatusItem(Db.Get().BuildingStatusItems.NoGasElementToPump,
                    noGasStatus, visible, null);
        }
        private void OnCopySettings(object data)
        {
            var source = data as GameObject;
            if (source == null) return;
            var settings = source.GetComponent<SuperAirConditionerControl>();
            if (settings != null) targetCelsius = settings.TargetCelsius;
        }
        public void Sim200ms(float dt)
        {
            if (!(dt > 0f) || !operational.IsOperational) { Stop(); return; }
            int origin = Grid.PosToCell(gameObject);
            if (!Grid.IsValidCell(origin)) { Stop(); return; }
            var side = new CellOffset(1, 0);
            if (rotatable != null) side = rotatable.GetRotatedCellOffset(side);
            exchange.Scan(origin, side.x, intakeCell);
            int output = exchange.Outlet;
            if (output == Grid.InvalidCell) { Stop(); SetNoGasStatus(true); return; }
            float budget = TemperatureRules.RateKgPerSecond * dt;
            float emitted = 0f;
            // Native storage persists gas across red signals, blocked outlets and saves.
            // Copy the vanilla gas emission operation, subtracting only the emitted mass/germs.
            for (int i = 0; i < storage.items.Count && budget > 0f; i++)
            {
                var item = storage.items[i];
                if (item == null) continue;
                var element = item.GetComponent<PrimaryElement>();
                if (element == null || !element.Element.IsGas || !(element.Mass > 0f)) continue;
                var packet = TemperatureRules.TakePacket(element.Mass, element.DiseaseCount, budget, TargetCelsius);
                SimMessages.AddRemoveSubstance(output, element.ElementID, CellEventLogger.Instance.Dumpable,
                    packet.Mass, packet.Kelvin, element.DiseaseIdx, packet.Germs, true, -1);
                element.KeepZeroMassObject = true;
                element.Mass -= packet.Mass;
                element.ModifyDiseaseCount(-packet.Germs, "SuperAirConditioner.Emit");
                budget -= packet.Mass;
                emitted += packet.Mass;
            }
            int nextIntake = exchange.Intake;
            bool intake = TemperatureRules.CanIntake(operational.IsOperational, true, storage.MassStored(), dt)
                && nextIntake != Grid.InvalidCell;
            if (intake && nextIntake != intakeCell)
            {
                intakeCell = nextIntake;
                consumer.sampleCellOffset = Grid.CellToPosCCC(nextIntake, Grid.SceneLayer.Building) - transform.GetPosition();
                // EnableConsumption alone does not refresh an already enabled consumer.
                consumer.RefreshConsumptionRate();
            }
            consumer.EnableConsumption(intake);
            operational.SetActive(intake || emitted > 0f, false);
            SetNoGasStatus(nextIntake == Grid.InvalidCell && !(emitted > 0f));
        }
        public string SliderTitleKey { get { return "STRINGS.UI.UISIDESCREENS.SUPERAIRCONDITIONER.TITLE"; } }
        public string SliderUnits { get { return "°C"; } }
        public int SliderDecimalPlaces(int index) { return 1; }
        public float GetSliderMin(int index) { return TemperatureRules.MinCelsius; }
        public float GetSliderMax(int index) { return TemperatureRules.MaxCelsius; }
        public float GetSliderValue(int index) { return TargetCelsius; }
        public void SetSliderValue(float value, int index) { targetCelsius = TemperatureRules.Clamp(value); }
        public string GetSliderTooltipKey(int index) { return "STRINGS.UI.UISIDESCREENS.SUPERAIRCONDITIONER.TOOLTIP"; }
        public string GetSliderTooltip(int index)
        {
            return "设定：" + TargetCelsius.ToString("0.0") + "°C；实际出气：" +
                (TemperatureRules.OutputKelvin(TargetCelsius) - 273.15f).ToString("0.00") +
                "°C。循环范围为机身外 " + AirExchange.Radius + " 格，无需管道。绿信号运行，红信号停机。";
        }
        // U59 requests a list, while U60 provides one for the component to fill.
        public List<Descriptor> GetDescriptors(GameObject go)
        {
            var descriptors = new List<Descriptor>();
            CollectDescriptors(go, descriptors);
            return descriptors;
        }
        public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
        {
            var descriptor = new Descriptor();
            descriptor.SetupDescriptor("环境循环：" + AirExchange.Radius + " 格，1 千克/秒；目标 " + TargetCelsius.ToString("0.0") + "°C",
                GetSliderTooltip(0), Descriptor.DescriptorType.Effect);
            descriptors.Add(descriptor);
        }
    }
    public static class TemperatureRules
    {
        public const float MinCelsius = -500f;
        public const float MaxCelsius = 500f;
        public const float DefaultCelsius = 20f;
        public const float MinimumKelvin = 1f;
        public const float RateKgPerSecond = 1f;
        public const float BufferKg = 2f;
        public struct Packet { public float Mass; public float Kelvin; public int Germs; }
        public static float Clamp(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return DefaultCelsius;
            return Math.Max(MinCelsius, Math.Min(MaxCelsius, value));
        }
        public static float OutputKelvin(float celsius) { return Math.Max(MinimumKelvin, Clamp(celsius) + 273.15f); }
        public static bool CanIntake(bool operational, bool outletOpen, float stored, float dt)
        {
            return operational && outletOpen && dt > 0f && stored + RateKgPerSecond * dt <= BufferKg;
        }
        public static Packet TakePacket(float storedMass, int germs, float budget, float target)
        {
            float mass = Math.Max(0f, Math.Min(storedMass, budget));
            return new Packet { Mass = mass, Kelvin = OutputKelvin(target),
                Germs = storedMass > 0f ? Math.Min(Math.Max(germs, 0), (int)(Math.Max(germs, 0) * (double)mass / storedMass)) : 0 };
        }
    }
    [HarmonyPatch(typeof(GeneratedBuildings), "LoadGeneratedBuildings")]
    public static class PlanRegistration
    {
        public static void Prefix()
        {
            foreach (var plan in BUILDINGS.PLANORDER)
            {
                foreach (var entry in plan.buildingAndSubcategoryData)
                {
                    if (entry.Key != AirConditionerConfig.ID) continue;
                    ModUtil.AddBuildingToPlanScreen(plan.category, SuperAirConditionerConfig.ID, entry.Value,
                        AirConditionerConfig.ID, ModUtil.BuildingOrdering.After);
                    return;
                }
            }
            ModUtil.AddBuildingToPlanScreen("HVAC", SuperAirConditionerConfig.ID);
        }
    }
    [HarmonyPatch(typeof(Db), "Initialize")]
    public static class ResearchRegistration
    {
        public static void Postfix()
        {
            foreach (var tech in Db.Get().Techs.resources)
            {
                if (!tech.unlockedItemIDs.Contains(AirConditionerConfig.ID)) continue;
                if (!tech.unlockedItemIDs.Contains(SuperAirConditionerConfig.ID)) tech.unlockedItemIDs.Add(SuperAirConditionerConfig.ID);
                Debug.Log("[SuperAirConditioner] Research registered: " + tech.Id);
            }
        }
    }
}
