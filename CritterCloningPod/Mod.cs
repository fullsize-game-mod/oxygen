using HarmonyLib;

namespace CritterCloningPod
{
    public sealed class Mod : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            const string prefix = "STRINGS.BUILDINGS.PREFABS.CRITTERCLONINGPOD.";
            Strings.Add(prefix + "NAME", "生物克隆舱");
            Strings.Add(prefix + "DESC", "只要有电，牧场就能迎来新居民。");
            Strings.Add(prefix + "EFFECT", "选择生物和数量后点击开始。每只默认有 10% 概率变为其他同族变种，另有 20% 概率获得属性基因。每只耗时 30 秒，工作功率 1200 W。水生生物需要舱底有可游动的液体。断电或自动化红灯暂停。");
            Strings.Add(CritterCloningPod.QuantityKey, "每批克隆数量");
            Strings.Add(CritterCloningPod.QuantityKey + "_TOOLTIP", "调整数量仅影响下一批。");
            Strings.Add("STRINGS.UI.CRITTERCLONINGPOD.SETTINGS", "克隆设置");
            Strings.Add(CritterCloningPod.MutationKey, "同族突变概率");
            Strings.Add(CritterCloningPod.MutationKey + "_TOOLTIP", "每只释放时独立判定，没有其他可用同族变种时生成原种。");
            Strings.Add(CritterCloningPod.GeneKey, "属性突变概率");
            Strings.Add(CritterCloningPod.GeneKey + "_TOOLTIP", "独立判定长寿、高效消化、快速繁殖、超级代谢、天生温顺或永生。");
            base.OnLoad(harmony);
        }
    }
}
