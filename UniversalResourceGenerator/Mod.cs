using HarmonyLib;

namespace UniversalResourceGenerator
{
    public sealed class Mod : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            const string prefix = "STRINGS.BUILDINGS.PREFABS.UNIVERSALRESOURCEGENERATOR.";
            Strings.Add(prefix + "NAME", "万能资源生成器");
            Strings.Add(prefix + "DESC", "切换资源类型后选择产物，无需原料或复制人操作。");
            Strings.Add(prefix + "EFFECT", "上格输出气体，下格输出液体，其余产物落在脚下。仅流体需要对应管道。工作耗电 120 W，自动化红灯停机。");
            Strings.Add("STRINGS.UI.UNIVERSALRESOURCEGENERATOR.RATE", "生成速度");
            Strings.Add("STRINGS.UI.UNIVERSALRESOURCEGENERATOR.RATE_TOOLTIP", "设为 0 暂停生产，液体和气体受管道容量限制。");
            base.OnLoad(harmony);
        }
    }
}
