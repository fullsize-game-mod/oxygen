using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace FastVacuum
{
    public sealed class FastVacuumTool : DragTool
    {
        internal const string ID = nameof(FastVacuumTool);
        private int pressedCell = Grid.InvalidCell;
        private static readonly CellElementEvent VacuumEvent = new CellElementEvent(
            "FastVacuum", "使用快速真空工具清除气体", false, false);

        internal void ConfigureFrom(DragTool source)
        {
            // Only copy presentation assets, never the original tool's gameplay state.
            visualizer = source.visualizer;
            visualizerLayer = source.visualizerLayer;
            cursorOffset = source.cursorOffset;
            foreach (string fieldName in new[] { "cursor", "boxCursor", "areaVisualizer", "areaVisualizerTextPrefab" })
            {
                FieldInfo field = AccessTools.Field(typeof(DragTool), fieldName);
                if (field == null)
                    throw new System.MissingFieldException(typeof(DragTool).FullName, fieldName);
                field.SetValue(this, field.GetValue(source));
            }
            AccessTools.Field(typeof(DragTool), "areaColour").SetValue(this, new Color32(80, 210, 255, 100));

            var sourceHover = source.GetComponent<HoverTextConfiguration>();
            if (sourceHover != null)
            {
                var hover = gameObject.AddComponent<HoverTextConfiguration>();
                foreach (FieldInfo field in typeof(HoverTextConfiguration).GetFields(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    field.SetValue(hover, field.GetValue(sourceHover));
                hover.ToolNameStringKey = Mod.NameKey;
                hover.ActionStringKey = Mod.ActionKey;
                hover.ToolName = Mod.Name;
                hover.ActionName = Mod.Instruction;
            }
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            interceptNumberKeysForPriority = false;
            canChangeDragAxis = false;
        }

        protected override void OnActivateTool()
        {
            base.OnActivateTool();
            SetMode(Mode.Box);
            pressedCell = Grid.InvalidCell;
        }

        public override void OnLeftClickDown(Vector3 cursor_pos)
        {
            // PlayerController dispatches mouse-up only to tools that have focus.
            hasFocus = true;
            pressedCell = Grid.PosToCell(cursor_pos);
        }

        public override void OnLeftClickUp(Vector3 cursor_pos)
        {
            int cell = pressedCell;
            pressedCell = Grid.InvalidCell;
            if (cell == Grid.InvalidCell || cell != Grid.PosToCell(cursor_pos))
                return;

            RoomSelectionResult result = ClearRoom(cell, out int cleared);
            string message;
            switch (result)
            {
                case RoomSelectionResult.Ready:
                    message = cleared > 0 ? $"已清除整间房的气体（{cleared} 格）" : "房间内已无气体";
                    break;
                case RoomSelectionResult.TooLarge:
                    message = "连通区域超过 4096 格，请先用墙和门划分房间";
                    break;
                case RoomSelectionResult.NotEnclosed:
                    message = "房间未封闭或通向未探索区域，请先补齐边界";
                    break;
                default:
                    message = "请点击房间内部的空地";
                    break;
            }
            if (PopFXManager.Instance != null)
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Resource, message, null,
                    Grid.CellToPos(cell), 2f, false, true);
        }

        public override void OnRightClickDown(Vector3 cursor_pos, KButtonEvent e)
        {
            pressedCell = Grid.InvalidCell;
            base.OnRightClickDown(cursor_pos, e);
        }

        protected override void OnDeactivateTool(InterfaceTool new_tool)
        {
            pressedCell = Grid.InvalidCell;
            base.OnDeactivateTool(new_tool);
        }

        internal static RoomSelectionResult ClearRoom(int cell, out int cleared)
        {
            cleared = 0;
            RoomSelectionResult result = RoomSelection.Collect(cell, Grid.WidthInCells, Grid.HeightInCells,
                ClassifyRoomCell, out var cells);
            if (result != RoomSelectionResult.Ready)
                return result;

            // Complete room detection before making any simulation changes.
            foreach (int roomCell in cells)
                if (ClearGas(roomCell)) cleared++;
            return result;
        }

        private static RoomCell ClassifyRoomCell(int cell)
        {
            if (!Grid.IsValidCell(cell) || !Grid.IsActiveWorld(cell))
                return RoomCell.Outside;
            // Match the game's room boundaries, including mesh/airflow tiles and open doors.
            if (Grid.Foundation[cell] || Grid.Solid[cell] || Grid.HasDoor[cell])
                return RoomCell.Boundary;
            return Grid.IsVisible(cell) && Grid.Element[cell] != null
                ? RoomCell.Interior : RoomCell.Outside;
        }

        internal static bool ClearGas(int cell)
        {
            // Guard before indexing Grid, and confine changes to explored cells in this world.
            if (!Grid.IsValidCell(cell) || !Grid.IsActiveWorld(cell) || !Grid.IsVisible(cell) || Grid.Solid[cell])
                return false;
            Element element = Grid.Element[cell];
            if (element == null || !element.IsGas || element.IsVacuum)
                return false;

            // A replacement clears even trace masses; do not displace the gas into adjacent cells.
            SimMessages.ReplaceElement(cell, SimHashes.Vacuum, VacuumEvent, 0f, 0f, byte.MaxValue, 0);
            return true;
        }

        protected override void OnCleanUp()
        {
            if (visualizer != null)
                UnityEngine.Object.Destroy(visualizer);
            base.OnCleanUp();
        }
    }
}
