using System;

namespace CritterCloningPod
{
    internal static class Cloning
    {
        internal const int MaxBatch = 20;
        internal const float Duration = 30f;

        internal const int DefaultMutationChance = 10;

        internal static int MutationChance(float value, int fallback = DefaultMutationChance) => float.IsNaN(value) || float.IsInfinity(value)
            ? fallback : (int)Math.Round(Math.Max(0f, Math.Min(100f, value)));

        internal static int Quantity(float value) => float.IsNaN(value) || float.IsInfinity(value)
            ? 1 : (int)Math.Round(Math.Max(1f, Math.Min(MaxBatch, value)));

        internal static bool Suitable(bool swimmer, bool liquid, bool navigable) =>
            swimmer ? liquid && navigable : !liquid;

        // 一次模拟最多释放一只，避免异常时间步瞬间清空整批。
        internal static (int remaining, float elapsed, bool ready) Advance(
            int remaining, float elapsed, float dt, bool running)
        {
            if (remaining < 1 || remaining > MaxBatch)
                return (0, 0f, false);
            if (!(elapsed >= 0f && elapsed < Duration))
                elapsed = 0f;
            if (!running || !(dt > 0f) || float.IsInfinity(dt))
                return (remaining, elapsed, false);
            float total = elapsed + dt;
            return total >= Duration ? (remaining - 1, 0f, true) : (remaining, total, false);
        }
    }
}
