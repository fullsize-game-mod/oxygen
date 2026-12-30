namespace UniversalResourceGenerator
{
    internal sealed class PipeOutputs
    {
        private FlowUtilityNetwork.NetworkItem liquid;
        private FlowUtilityNetwork.NetworkItem gas;

        // 两个可选出口独立注册，避免未接管的出口让整台建筑停机。
        internal void Connect(Building building)
        {
            int bottom = building.GetUtilityOutputCell();
            int top = Grid.OffsetCell(Grid.PosToCell(building.gameObject), UniversalResourceGeneratorConfig.GasOffset);
            liquid = new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid, Endpoint.Source, bottom, building.gameObject);
            gas = new FlowUtilityNetwork.NetworkItem(ConduitType.Gas, Endpoint.Source, top, building.gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(bottom, liquid, true);
            Game.Instance.gasConduitSystem.AddToNetworks(top, gas, true);
        }

        internal void Disconnect()
        {
            if (liquid != null)
                Game.Instance.liquidConduitSystem.RemoveFromNetworks(liquid.Cell, liquid, true);
            if (gas != null)
                Game.Instance.gasConduitSystem.RemoveFromNetworks(gas.Cell, gas, true);
        }

        internal bool Output(Element element, float mass, float temperature)
        {
            var flow = element.IsGas ? Game.Instance.gasConduitFlow : Game.Instance.liquidConduitFlow;
            int cell = element.IsGas ? gas.Cell : liquid.Cell;
            // 按管道实际接收量生产，不缓存旧产物，也不覆盖管内其他元素。
            if (!flow.HasConduit(cell))
                return false;
            var contents = flow.GetContents(cell);
            if (contents.mass > 0f && contents.element != element.id)
                return false;
            return flow.AddElement(cell, element.id, mass, temperature, byte.MaxValue, 0) > 0f;
        }
    }
}
