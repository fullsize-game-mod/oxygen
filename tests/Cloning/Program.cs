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
