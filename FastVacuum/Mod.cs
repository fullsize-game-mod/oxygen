using HarmonyLib;

namespace FastVacuum
{
    public sealed class Mod : KMod.UserMod2
    {
        internal const string Name = "快速真空";
        internal const string NameKey = "STRINGS.UI.TOOLS.FASTVACUUM.NAME";
        internal const string ActionKey = "STRINGS.UI.TOOLS.FASTVACUUM.ACTION";
        internal const string Instruction = "点击房间内部，清空整间气体";
        internal const string Tooltip = "点击房间内部，自动沿墙和门识别整间房，一次清除全部气体及其中的病菌。保留液体、固体、建筑和物品；无需框选、电力、复制人或沙盒模式。门即使打开也作为房间边界，关闭气密门可防止再次进气。";

        public override void OnLoad(Harmony harmony)
        {
            Strings.Add(NameKey, Name);
            Strings.Add(ActionKey, Instruction);
            base.OnLoad(harmony);
        }
    }
}
