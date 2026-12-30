using KSerialization;
using UnityEngine;

namespace CritterCloningPod
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class CritterCloningPod : KMonoBehaviour, ISim200ms, ISingleSliderControl, ISidescreenButtonControl
    {
        internal const string QuantityKey = "STRINGS.UI.CRITTERCLONINGPOD.QUANTITY";
        [Serialize] private int quantity = 1;
        [Serialize] private int remaining;
        [Serialize] private float elapsed;
        [Serialize] private Tag batchTag;

        private Filterable filter;
        private Operational operational;
        private GameObject template;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            filter = GetComponent<Filterable>();
            operational = GetComponent<Operational>();
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            quantity = Cloning.Quantity(quantity);
            filter.onFilterChanged += Select;
            Select(filter.SelectedTag);
            if (remaining < 1 || remaining > Cloning.MaxBatch)
                Cancel();
        }

        protected override void OnCleanUp()
        {
            filter.onFilterChanged -= Select;
            base.OnCleanUp();
        }

        private void Select(Tag tag)
        {
            template = Critters.Resolve(tag);
            if (template == null || tag != batchTag)
                Cancel();
        }

        private void Cancel()
        {
            remaining = 0;
            elapsed = 0f;
            operational.SetActive(false);
        }

        private void OnCopySettings(object data)
        {
            var source = (data as GameObject)?.GetComponent<CritterCloningPod>();
            // Filterable 复制物种。只复制下一批数量，避免复制指令启动其他舱。
            if (source != null && source != this)
                quantity = source.quantity;
        }

        private bool SuitableCell(int cell)
        {
            if (template == null || !Grid.IsValidCell(cell) || Grid.Solid[cell])
                return false;
            bool swimmer = template.GetComponent<KPrefabID>().HasTag(GameTags.SwimmingCreature);
            return Cloning.Suitable(swimmer, Grid.IsLiquid(cell), Grid.IsNavigatableLiquid(cell));
        }

        public void Sim200ms(float dt)
        {
            if (remaining == 0)
                return;
            // 设置复制和加载顺序变化时，也不能把旧批次进度用于其他物种。
            if (filter.SelectedTag != batchTag)
            {
                Select(filter.SelectedTag);
                return;
            }
            int cell = Grid.PosToCell(transform.position);
            bool running = operational.IsOperational && SuitableCell(cell);
            operational.SetActive(running);
            var step = Cloning.Advance(remaining, elapsed, dt, running);
            elapsed = step.elapsed;
            if (!step.ready)
                return;

            var clone = GameUtil.KInstantiate(template, Grid.CellToPosCCC(cell, Grid.SceneLayer.Creatures),
                Grid.SceneLayer.Creatures);
            clone.SetActive(true);
            remaining = step.remaining;
            if (remaining == 0)
                Cancel();
            if (DetailsScreen.Instance != null && DetailsScreen.Instance.target == gameObject)
                DetailsScreen.Instance.Refresh(gameObject);
        }

        public string SidescreenTitle => "生物克隆";
        public string SidescreenButtonText => remaining > 0 ? $"取消克隆（剩 {remaining} 只）" :
            template == null ? "请先选择生物" : $"开始克隆 × {quantity}";
        public string SidescreenButtonTooltip
        {
            get
            {
                if (remaining == 0)
                    return "启动一批，完成后自动停机。水生生物需要液体，其他生物需要干燥的舱底。";
                string status = !operational.IsOperational ? "等待供电或启用" :
                    !SuitableCell(Grid.PosToCell(transform.position)) ? "舱底液体条件不符" : "克隆中";
                return $"{status}，当前进度 {elapsed:0.#} / {Cloning.Duration} 秒。取消或切换物种会清空进度。";
            }
        }
        public bool SidescreenEnabled() => true;
        public bool SidescreenButtonInteractable() => template != null;
        public int ButtonSideScreenSortOrder() => 0;
        public int HorizontalGroupID() => -1;
        public void SetButtonTextOverride(ButtonMenuTextOverride textOverride) { }

        public void OnSidescreenButtonPressed()
        {
            if (remaining > 0)
                Cancel();
            else if (template != null)
            {
                batchTag = filter.SelectedTag;
                remaining = quantity;
                elapsed = 0f;
            }
            DetailsScreen.Instance.Refresh(gameObject);
        }

        public string SliderTitleKey => QuantityKey;
        public string SliderUnits => "只";
        public int SliderDecimalPlaces(int index) => 0;
        public float GetSliderMin(int index) => 1f;
        public float GetSliderMax(int index) => Cloning.MaxBatch;
        public float GetSliderValue(int index) => quantity;
        public void SetSliderValue(float value, int index) => quantity = Cloning.Quantity(value);
        public string GetSliderTooltipKey(int index) => QuantityKey + "_TOOLTIP";
        public string GetSliderTooltip(int index) => $"下一批克隆 {quantity} 只，需通电 {quantity * Cloning.Duration} 秒。";
    }
}
