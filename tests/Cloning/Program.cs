using System;
using CritterCloningPod;

static void Check(bool condition, string name)
{
    if (!condition)
        throw new Exception(name);
}

Check(Cloning.Quantity(float.NaN) == 1 && Cloning.Quantity(-2) == 1 &&
    Cloning.Quantity(4.8f) == 5 && Cloning.Quantity(21) == 20, "批量范围");
Check(Cloning.Suitable(true, true, true) && !Cloning.Suitable(true, true, false) &&
    !Cloning.Suitable(true, false, false), "水生环境");
Check(!Cloning.Suitable(false, true, true) && Cloning.Suitable(false, false, false), "非水生环境");
Check(Cloning.Advance(1, 29f, 5f, false) == (1, 29f, false), "暂停保留进度");
Check(Cloning.Advance(1, 29f, 1f, true) == (0, 0f, true), "恢复后完成");
Check(Cloning.Advance(2, 20f, 999f, true) == (1, 0f, true), "单步最多一只");
Check(Cloning.Advance(21, 29f, 1f, true) == (0, 0f, false), "异常批次");
Check(Cloning.Advance(2, float.NaN, float.PositiveInfinity, true) == (2, 0f, false), "异常时间");

// 以游戏的 200 ms 步长跑完两只，额外运行一轮不得继续生成。
var state = (remaining: 2, elapsed: 0f, ready: false);
for (int tick = 1; tick <= 450; tick++)
{
    state = Cloning.Advance(state.remaining, state.elapsed, 0.2f, true);
    Check(state.ready == (tick == 150 || tick == 300), $"释放时机 {tick}");
}
Check(state == (0, 0f, false), "批次结束");
Console.WriteLine("克隆批量、环境、暂停、释放及停机检查通过");

var original = Assets.Add("A", "Family");
var first = Assets.Add("B", "Family");
var second = Assets.Add("C", "Family");
Assets.Add("Other", "OtherFamily");
Assets.Add("Hidden", "Family", GameTags.HideFromSpawnTool);
Assets.Add("Aquatic", "Family", GameTags.SwimmingCreature);
Assets.Add("Robot", "Family", GameTags.Robot);
Assets.Add("Baby", "Family").Components[typeof(BabyMonitor.Def)] = new BabyMonitor.Def();
Assets.Add("Disabled", "Family").GetComponent<KPrefabID>().Enabled = false;
var variants = Critters.Variants(original);
Check(variants.Length == 2 && Array.IndexOf(variants, first) >= 0 && Array.IndexOf(variants, second) >= 0,
    "只保留其他同族、同环境且可用的成年变种");
var unknown = Assets.Add("Unknown", null);
Assets.Add("Unknown2", null);
Check(Critters.Variants(unknown).Length == 0, "缺失种族不能互相突变");
Check(Critters.PickClone(unknown, Critters.Variants(unknown), 100, (_, _) => throw new Exception()) == unknown,
    "无候选回退原种");
Check(Cloning.MutationChance(-1) == 0 && Cloning.MutationChance(101) == 100 &&
    Cloning.MutationChance(float.NaN) == 10 && Cloning.DefaultMutationChance == 10, "突变概率设置");

for (int chance = 0; chance <= 100; chance++)
{
    int mutated = 0;
    for (int roll = 0; roll < 100; roll++)
    {
        var result = Critters.PickClone(original, variants, chance, (min, max) => max == 100 ? roll : roll % max);
        if (result != original)
        {
            Check(result == variants[roll % 2], "变种索引");
            mutated++;
        }
    }
    Check(mutated == chance, $"突变概率 {chance}%");
}
Console.WriteLine("同族筛选、无候选回退和 0～100% 全部概率检查通过");
