using TUNING;
using UnityEngine;

namespace UniversalResourceGenerator
{
    public sealed class UniversalResourceGeneratorConfig : IBuildingConfig
    {
        public const string ID = "UniversalResourceGenerator";

        public override BuildingDef CreateBuildingDef()
        {
            // 复用氧气扩散器的外观，不引入其耗藻、气压或供料逻辑。
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 1, 2, "mineraldeoxidizer_kanim",
                100, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.ALL_METALS, 1600f,
                BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER1, NOISE_POLLUTION.NONE, 0.2f);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 120f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.OutputConduitType = ConduitType.Liquid;
            def.UtilityOutputOffset = new CellOffset(0, 0);
            def.AddLogicPowerPort = false;
            // 自动化口放在上方格，与底部电源口分开显示。
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1));
            def.Overheatable = false;
            def.Floodable = false;
            def.AudioCategory = "HollowMetal";
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            // 原版 Filterable 保存、读取和复制选择；本 Mod 补齐未发现的元素与物品。
            go.AddOrGet<Filterable>().filterElementState = Filterable.ElementState.None;
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = new Tag(ID);
        }

        // 上格气口在预览、施工和建成后保持一致。
        internal static readonly CellOffset GasOffset = new CellOffset(0, 1);

        private static void AddGasPort(GameObject go)
        {
            go.AddOrGet<ConduitSecondaryOutput>().portInfo = new ConduitPortInfo(ConduitType.Gas, GasOffset);
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go) => AddGasPort(go);
        public override void DoPostConfigureUnderConstruction(GameObject go) => AddGasPort(go);

        public override void DoPostConfigureComplete(GameObject go)
        {
            AddGasPort(go);
            go.AddOrGet<LogicOperationalController>().unNetworkedValue = 1;
            go.AddOrGet<UniversalResourceGenerator>();
            go.AddOrGetDef<PoweredActiveController.Def>();
        }
    }
}
