using System;
using KSerialization;
using LiquidResourceGenerator;
using UnityEngine;

namespace UniversalResourceGenerator
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class UniversalResourceGenerator : KMonoBehaviour, ISim200ms, ISingleSliderControl, ISidescreenButtonControl
    {
        private static readonly string[] ModeNames = { "固体资源", "液体资源", "气体资源", "食物原料", "植物收获物", "其他物品" };

        [Serialize] private ResourceMode mode;
        [Serialize] private float massRate = 1f;
        [Serialize] private float itemRate = 1f;
        [Serialize] private double pendingItems;
        [Serialize] private Tag pendingTag;

        private Filterable filter;
        private Operational operational;
        private PipeOutputs pipes;

        internal ResourceMode Mode => mode;
        private int NextMode => ((int)mode + 1) % ModeNames.Length;
        public string SidescreenTitle => "资源类型";
        public string SidescreenButtonText => ModeNames[(int)mode] + " → " + ModeNames[NextMode];
        public string SidescreenButtonTooltip => "点击切换类型并清空选择，再从列表选择产物。";
        public bool SidescreenEnabled() => true;
        public bool SidescreenButtonInteractable() => true;
        public int ButtonSideScreenSortOrder() => 0;
        public int HorizontalGroupID() => -1;
        public void SetButtonTextOverride(ButtonMenuTextOverride textOverride) { }

        public void OnSidescreenButtonPressed()
        {
            mode = (ResourceMode)NextMode;
            // 同一标签在不同模式可能分别按件或按质量生成，切换时要求重新确认。
            filter.SelectedTag = GameTags.Void;
            pendingItems = 0d;
            operational.SetActive(false);
            DetailsScreen.Instance.Refresh(gameObject);
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            filter = GetComponent<Filterable>();
            operational = GetComponent<Operational>();
            filter.onFilterChanged += OnSelectionChanged;
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            if ((uint)mode >= ModeNames.Length)
                mode = ResourceMode.Solid;
            massRate = ClampRate(massRate);
            itemRate = ClampRate(itemRate);
            if (double.IsNaN(pendingItems) || double.IsInfinity(pendingItems) || pendingItems < 0d)
                pendingItems = 0d;
            OnSelectionChanged(filter.SelectedTag);
            pipes = new PipeOutputs();
            pipes.Connect(GetComponent<Building>());
        }

        protected override void OnCleanUp()
        {
            filter.onFilterChanged -= OnSelectionChanged;
            pipes?.Disconnect();
            base.OnCleanUp();
        }

        private void OnSelectionChanged(Tag tag)
        {
            if (pendingTag != tag)
            {
                pendingTag = tag;
                pendingItems = 0d;
            }
        }

        private void OnCopySettings(object data)
        {
            var source = (data as GameObject)?.GetComponent<UniversalResourceGenerator>();
            if (source == null || source == this)
                return;
            // Filterable 负责复制标签，生产进度只属于当前建筑。
            mode = source.mode;
            massRate = source.massRate;
            itemRate = source.itemRate;
            pendingItems = 0d;
        }

        public void Sim200ms(float dt)
        {
            Tag tag = filter.SelectedTag;
            OnSelectionChanged(tag);
            float rate = GetSliderValue(0);
            operational.SetActive(operational.IsOperational && tag.IsValid && tag != GameTags.Void &&
                rate > 0f && dt > 0f && !float.IsInfinity(dt) && Produce(tag, rate * dt));
        }

        private bool Produce(Tag tag, float amount)
        {
            if (float.IsInfinity(amount) || amount <= 0f)
                return false;

            if (mode == ResourceMode.Gas || mode == ResourceMode.Liquid)
            {
                if (!Resources.SupportsElement(mode, tag))
                    return false;
                Element fluid = ElementLoader.GetElement(tag);
                return pipes.Output(fluid, amount, LiquidResourceSupport.GetOutputTemperature(fluid));
            }

            Vector3 position = transform.position + new Vector3(0f, 0.5f, 0f);
            if (!Grid.IsValidCell(Grid.PosToCell(position)))
                return false;
            Element element = ElementLoader.GetElement(tag);
            float temperature = element != null && element.tag == tag
                ? Math.Max(1f, Math.Min(293.15f, element.highTemp - 1f)) : 293.15f;
            if (mode == ResourceMode.Solid)
            {
                if (!Resources.SupportsElement(mode, tag))
                    return false;
                element.substance.SpawnResource(position, amount, temperature, byte.MaxValue, 0);
                return true;
            }

            GameObject prefab = Resources.GetPrefab(mode, tag);
            if (prefab == null)
                return false;
            if (mode == ResourceMode.Item)
            {
                // 装备、蛋等按完整件数实例化，限制异常长时间步的单次生成量。
                pendingItems += amount;
                int count = (int)Math.Min(100, Math.Floor(pendingItems + 0.000001d));
                for (int i = 0; i < count; i++)
                {
                    GameObject item = GameUtil.KInstantiate(prefab, position, Grid.SceneLayer.Ore);
                    item.GetComponent<PrimaryElement>().Units = 1f;
                    item.SetActive(true);
                }
                pendingItems = Math.Max(0d, pendingItems - count);
            }
            else
            {
                GameObject product = GameUtil.KInstantiate(prefab, position, Grid.SceneLayer.Ore);
                PrimaryElement primary = product.GetComponent<PrimaryElement>();
                primary.Mass = amount;
                primary.Temperature = temperature;
                product.SetActive(true);
            }
            return true;
        }

        private static float ClampRate(float value) => float.IsNaN(value) || float.IsInfinity(value)
            ? 1f : Math.Max(0f, Math.Min(100f, value));

        public string SliderTitleKey => "STRINGS.UI.UNIVERSALRESOURCEGENERATOR.RATE";
        public string SliderUnits => mode == ResourceMode.Item ? "件/s" : "kg/s";
        public int SliderDecimalPlaces(int index) => 1;
        public float GetSliderMin(int index) => 0f;
        public float GetSliderMax(int index) => 100f;
        public float GetSliderValue(int index) => mode == ResourceMode.Item ? itemRate : massRate;
        public void SetSliderValue(float value, int index)
        {
            if (mode == ResourceMode.Item)
                itemRate = ClampRate(value);
            else
                massRate = ClampRate(value);
        }
        public string GetSliderTooltipKey(int index) => "STRINGS.UI.UNIVERSALRESOURCEGENERATOR.RATE_TOOLTIP";
        public string GetSliderTooltip(int index) => $"{ModeNames[(int)mode]}：{GetSliderValue(index):0.0} {SliderUnits}，设为 0 暂停生产。";
    }
}
