using KSerialization;
using UnityEngine;

namespace CritterCloningPod
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class CritterCloningPod : KMonoBehaviour, ISim200ms, ISliderControl, IMultiSliderControl, ISidescreenButtonControl
    {
        internal const string QuantityKey = "STRINGS.UI.CRITTERCLONINGPOD.QUANTITY";
        internal const string MutationKey = "STRINGS.UI.CRITTERCLONINGPOD.MUTATION";
        internal const string GeneKey = "STRINGS.UI.CRITTERCLONINGPOD.GENE";
        [Serialize] private int geneChance = Genes.DefaultChance;
        [Serialize] private int mutationChance = Cloning.DefaultMutationChance;
        [Serialize] private int quantity = 1;
        [Serialize] private int remaining;
        [Serialize] private float elapsed;
        [Serialize] private Tag batchTag;

        private Filterable filter;
        private Operational operational;
        private GameObject template;
        private GameObject[] variants = System.Array.Empty<GameObject>();
        private ISliderControl[] controls;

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
            mutationChance = Cloning.MutationChance(mutationChance);
            geneChance = Cloning.MutationChance(geneChance, Genes.DefaultChance);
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
            variants = Critters.Variants(template);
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
            // Filterable 复制物种。只复制参数，避免复制指令启动其他舱。
            if (source != null && source != this)
            {
                quantity = source.quantity;
                mutationChance = source.mutationChance;
                geneChance = source.geneChance;
            }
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

            // 逐只释放时判定，暂停、取消和切换物种不会提前消耗随机数。
            var result = Critters.PickClone(template, variants, mutationChance, Random.Range);
            var clone = GameUtil.KInstantiate(result, Grid.CellToPosCCC(cell, Grid.SceneLayer.Creatures),
                Grid.SceneLayer.Creatures);
            GeneEffects.Mark(clone, Genes.Roll(result, geneChance, Random.Range));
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

        public string SidescreenTitleKey => "STRINGS.UI.CRITTERCLONINGPOD.SETTINGS";
        public ISliderControl[] sliderControls => controls ??= new ISliderControl[]
        {
            this, new MutationControl(this, false), new MutationControl(this, true)
        };

        private sealed class MutationControl : ISliderControl
        {
            private readonly CritterCloningPod owner;
            private readonly bool attribute;
            internal MutationControl(CritterCloningPod owner, bool attribute)
            {
                this.owner = owner;
                this.attribute = attribute;
            }
            public string SliderTitleKey => attribute ? GeneKey : MutationKey;
            public string SliderUnits => "%";
            public int SliderDecimalPlaces(int index) => 0;
            public float GetSliderMin(int index) => 0f;
            public float GetSliderMax(int index) => 100f;
            public float GetSliderValue(int index) => attribute ? owner.geneChance : owner.mutationChance;
            public void SetSliderValue(float value, int index)
            {
                if (attribute)
                    owner.geneChance = Cloning.MutationChance(value, Genes.DefaultChance);
                else
                    owner.mutationChance = Cloning.MutationChance(value);
            }
            public string GetSliderTooltipKey(int index) => SliderTitleKey + "_TOOLTIP";
            public string GetSliderTooltip(int index) => attribute
                ? $"每只独立判定，有 {owner.geneChance}% 概率随机获得一个适用基因。可在生物详情查看效果。"
                : owner.template == null ? "选择生物后查看可用变种。" :
                owner.variants.Length == 0 ? "没有可用的同族变种，将生成原种。" :
                $"每只释放时有 {owner.mutationChance}% 概率突变，随机生成 {owner.variants.Length} 种同族变种之一。";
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
