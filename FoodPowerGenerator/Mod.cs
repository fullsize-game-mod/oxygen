using HarmonyLib;

namespace FoodPowerGenerator
{
    public sealed class Mod : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            Strings.Add("STRINGS.BUILDINGS.PREFABS.FOODPOWERGENERATOR.NAME", "食物发电器");
            Strings.Add("STRINGS.BUILDINGS.PREFABS.FOODPOWERGENERATOR.DESC", "把食物或腐烂物转化为电力，优先消耗腐烂物。");
            Strings.Add("STRINGS.BUILDINGS.PREFABS.FOODPOWERGENERATOR.EFFECT",
                $"复制人会搬入腐烂物，以及在侧栏勾选的食物。优先消耗腐烂物（600 W，1 kg/秒）。每份食物发电 {FoodPowerGenerator.SecondsPerServing} 秒，每份有多少千卡就输出多少瓦。接入电路后有燃料即运转；可用自动化红灯停机。");
            base.OnLoad(harmony);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterGeneratorPatch
    {
        private static void Prefix()
        {
            ModUtil.AddBuildingToPlanScreen("Power", FoodPowerGeneratorConfig.ID);
        }
    }
}
