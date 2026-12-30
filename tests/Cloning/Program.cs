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

var adult = new UnityEngine.GameObject();
Check(Genes.Roll(adult, 100, (_, _) => 0) == Gene.None, "没有适用的属性");
adult.Add(new AgeMonitor.Def());
adult.Add(new FertilityMonitor.Def());
adult.Add(new WildnessMonitor.Def());
var dietDef = new CreatureCalorieMonitor.Def();
adult.Add(dietDef);
for (int i = 0; i < 5; i++)
{
    var noProduct = Genes.Roll(adult, 100, (_, max) =>
    {
        if (max == 100) return 0;
        Check(max == 5, "无排泄产物时仅五个候选");
        return i;
    });
    Check(noProduct != Gene.Yield, "无排泄产物时排除超级代谢");
}
dietDef.diet.infos = new[] { new Diet.Info(new Tag("Coal"), 1f) };
Check(Genes.DefaultChance == 20 && Cloning.MutationChance(float.NaN, Genes.DefaultChance) == 20,
    "属性突变默认概率");
for (int chance = 0; chance <= 100; chance++)
{
    for (int roll = 0; roll < 100; roll++)
    {
        var gene = Genes.Roll(adult, chance, (_, max) => max == 100 ? roll : 0);
        Check((gene != Gene.None) == (roll < chance), $"属性概率 {chance}%");
    }
}
var pool = new System.Collections.Generic.HashSet<Gene>();
for (int i = 0; i < 6; i++)
    pool.Add(Genes.Roll(adult, 100, (_, max) => max == 100 ? 0 : i));
Check(pool.Count == 6 && !pool.Contains(Gene.None), "六种属性均可选");

static UnityEngine.GameObject NewClone()
{
    var go = new UnityEngine.GameObject();
    go.Add(new KPrefabID());
    go.Add(new KSelectable());
    go.Add(new AgeMonitor.Instance());
    go.Add(new CreatureCalorieMonitor.Instance());
    go.Add(new FertilityMonitor.Instance());
    go.Add(new WildnessMonitor.Instance());
    return go;
}

static void CheckAttribute(Klei.AI.AttributeInstance attr, float expected)
{
    if (expected == 0)
        Check(attr.Modifiers.Count == 0, "未命中的属性不变");
    else
        Check(attr.Modifiers.Count == 1 && attr.Modifiers[0].IsMultiplier &&
            attr.Modifiers[0].Value == expected, "倍率正确且不重复");
}

foreach (var gene in Genes.All)
{
    var clone = NewClone();
    GeneEffects.Mark(clone, gene);
    var loaded = NewClone();
    foreach (var tag in clone.GetComponent<KPrefabID>().Saved)
        loaded.GetComponent<KPrefabID>().AddTag(tag, true);
    foreach (var individual in new[] { clone, loaded })
    {
        GeneEffects.Apply(individual);
        GeneEffects.Apply(individual);
        var status = individual.GetComponent<KSelectable>().Items;
        Check(status.Count == 1 && status[0].Name.Contains(Genes.Name(gene)) &&
            status[0].Tooltip == Genes.Description(gene), "详情面板基因展示");
        var age = individual.GetSMI<AgeMonitor.Instance>().age;
        CheckAttribute(age.maxAttribute, gene == Gene.Longevity ? 1f : 0f);
        CheckAttribute(individual.GetSMI<CreatureCalorieMonitor.Instance>().calories.deltaAttribute,
            gene == Gene.Digestion ? -0.5f : 0f);
        CheckAttribute(individual.GetSMI<FertilityMonitor.Instance>().fertility.deltaAttribute,
            gene == Gene.Fertility ? 1f : 0f);
        Check(age.paused == (gene == Gene.Immortal) && age.value == (age.paused ? 0f : 10f), "永生");
        Check(individual.GetSMI<WildnessMonitor.Instance>().IsWild() == (gene != Gene.Tame), "驯化");
        float calories = 100f;
        GeneYieldPatch.Prefix(individual, ref calories);
        Check(calories == (gene == Gene.Yield ? 200f : 100f), "排泄换算");
    }
}
var natural = NewClone();
GeneEffects.Apply(natural);
float consumed = 5f;
GeneYieldPatch.Prefix(natural, ref consumed);
Check(natural.GetComponent<KSelectable>().Items.Count == 0 && consumed == 5f, "普通生物不受影响");
Console.WriteLine("属性概率、六种基因、状态展示、个体隔离与模拟读档检查通过");
