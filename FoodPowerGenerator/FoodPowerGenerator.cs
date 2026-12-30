using Klei;
using System;
using UnityEngine;

namespace FoodPowerGenerator
{
    public sealed class FoodPowerGenerator : Generator
    {
        internal const int JoulesPerKilocalorie = 10;
        internal const int JoulesPerRotKg = 600;
        internal static readonly Tag RotPileTag = new Tag(RotPileConfig.ID);
        internal const int SecondsPerServing = 10;
        private static StatusItem outputStatus;
        private float currentWatts;

        internal static float FoodWatts(float caloriesPerUnit)
        {
            return caloriesPerUnit / 1000f * JoulesPerKilocalorie / SecondsPerServing;
        }

        [MyCmpReq]
        private Storage storage = null;

        [SerializeField]
        internal Storage rotStorage;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            outputStatus ??= new StatusItem("FoodPowerOutput", "发电功率：{Watts} W",
                "当前生产周期的平均输出功率。", "", StatusItem.IconType.Info,
                NotificationType.Neutral, false, OverlayModes.Power.ID)
            {
                resolveStringCallback = (text, data) =>
                    text.Replace("{Watts}", ((FoodPowerGenerator)data).currentWatts.ToString("0.##"))
            };
            UpdatePowerStatus(false);
        }

        public override void EnergySim200ms(float dt)
        {
            base.EnergySim200ms(dt);
            // 只有可用电路才消耗燃料；额定功率不受其他发电机的调校加成影响。
            float joules = operational.IsOperational && CircuitID != ushort.MaxValue && dt > 0f
                ? GenerateFromFuel(dt)
                : 0f;
            bool active = joules > 0f;
            currentWatts = active ? joules / dt : 0f;
            if (active)
                GenerateJoules(joules, false);
            else
                ResetJoules();

            if (operational.IsActive != active)
            {
                operational.SetActive(active, false);
                UpdatePowerStatus(active);
            }
        }

        private float GenerateFromFuel(float dt)
        {
            // 同一周期切换燃料时共享剩余时间，避免两种功率叠加。
            double seconds = dt;
            double joules = ConsumeFuel(rotStorage, ref seconds);
            joules += ConsumeFuel(storage, ref seconds);
            return (float)joules;
        }

        private static double ConsumeFuel(Storage storage, ref double seconds)
        {
            double joules = 0d;
            // 整份消耗会从储存列表移除物品，倒序处理不会跳过下一份。
            for (int i = storage.items.Count - 1; i >= 0 && seconds > 0d; i--)
            {
                GameObject item = storage.items[i];
                if (item == null || !item.TryGetComponent(out PrimaryElement element))
                    continue;

                float units = element.Units;
                bool isRot = item.TryGetComponent(out KPrefabID prefab) && prefab.PrefabTag == RotPileTag;
                // 腐烂物每秒消耗 1 kg，食物按每份的热量定功率，堆叠只延长运行时间。
                double secondsPerUnit = isRot ? element.MassPerUnit : SecondsPerServing;
                float watts = isRot ? JoulesPerRotKg :
                    item.TryGetComponent(out Edible edible) ? FoodWatts(edible.FoodInfo?.CaloriesPerUnit ?? 0f) : 0f;
                if (!(units > 0f) || float.IsInfinity(units) ||
                    !(secondsPerUnit > 0d) || double.IsInfinity(secondsPerUnit) ||
                    !(watts > 0f) || float.IsInfinity(watts))
                    continue;

                double targetUnits = Math.Max(0d, units - seconds / secondsPerUnit);
                float remainingUnits = (float)targetUnits;
                // 份数只能存为 float；向上取到可表示的余量，避免扣掉超过本周期预算的食物。
                if (remainingUnits < targetUnits)
                    remainingUnits = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(remainingUnits) + 1);
                if (remainingUnits == units)
                    continue;

                double consumedUnits = (double)units - remainingUnits;
                double elapsed = consumedUnits * secondsPerUnit;
                seconds -= elapsed;
                joules += elapsed * watts;
                if (remainingUnits == 0f)
                {
                    storage.ConsumeIgnoringDisease(item);
                }
                else
                {
                    var disease = SimUtil.GetPercentOfDisease(element, (float)(consumedUnits / units));
                    element.Units = remainingUnits;
                    element.ModifyDiseaseCount(-disease.count, "FoodPowerGenerator");
                    storage.Trigger((int)GameHashes.OnStorageChange, item);
                }
            }
            return joules;
        }

        private void UpdatePowerStatus(bool active)
        {
            var status = Db.Get().BuildingStatusItems;
            selectable.SetStatusItem(Db.Get().StatusItemCategories.Power,
                active ? outputStatus : status.GeneratorOffline, this);
        }
    }
}
