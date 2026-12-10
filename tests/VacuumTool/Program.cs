using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using FastVacuum;

internal static class Program
{
    private static int checks;
    private static void Check(bool result, string message)
    {
        if (!result) throw new Exception(message);
        checks++;
    }

    private static void Main(string[] args)
    {
        Grid.Element = new[] {
            new Element { IsGas = true }, // Oxygen
            new Element { IsGas = true }, // A trace of any other gas
            new Element(), // Liquid
            new Element(), // Solid
            new Element { IsGas = true, IsVacuum = true },
            null,
            new Element { IsGas = true }, // Gas with a solid occupancy flag
            new Element { IsGas = true }, // Unexplored
            new Element { IsGas = true }  // Another world
        };
        Grid.Solid = new bool[9];
        Grid.Solid[6] = true;
        Grid.HiddenCell = 7;
        Grid.OtherWorldCell = 8;

        Check(FastVacuumTool.ClearGas(0), "Oxygen should be removed");
        Check(FastVacuumTool.ClearGas(1), "Trace gas should be removed without a mass threshold");
        Check(SimMessages.Calls.Count == 2, "One simulation message per gas cell");
        foreach (var call in SimMessages.Calls)
        {
            Check(call.Element == SimHashes.Vacuum && call.Mass == 0f, "Must replace with zero-mass vacuum");
            Check(call.DiseaseIndex == byte.MaxValue && call.DiseaseCount == 0, "No gas-borne germs remain");
        }
        foreach (int cell in new[] { -1, 9, int.MaxValue, 2, 3, 4, 5, 6, 7, 8 })
            Check(!FastVacuumTool.ClearGas(cell), "Must skip invalid, non-gas, solid, hidden or other-world cell: " + cell);
        Check(SimMessages.Calls.Count == 2, "Skipped cells must not enqueue simulation changes");
        Check(Grid.Element[0].IsGas && Grid.Element[1].IsGas, "Must use simulation messages instead of rewriting Grid directly");

        var controller = new PlayerController();
        var sourceObject = new UnityEngine.GameObject("ClearTool");
        var source = sourceObject.AddComponent<ClearTool>();
        source.visualizer = new UnityEngine.GameObject("original cursor");
        var hover = sourceObject.AddComponent<HoverTextConfiguration>();
        hover.ToolName = "搬运";
        hover.ActionName = "搬运物品";
        controller.tools = new InterfaceTool[] { source };
        RegisterVacuumToolPatch.Postfix(controller);
        RegisterVacuumToolPatch.Postfix(controller);
        Check(controller.tools.Length == 2 && controller.tools[0] == source, "Register once and preserve original tools");
        var tool = (FastVacuumTool)controller.tools[1];
        Check(tool.name == FastVacuumTool.ID && !tool.gameObject.activeSelf, "Tool must have the menu lookup name and start inactive");
        Check(tool.transform.parent == controller.transform, "Tool must belong to this controller's lifecycle");
        var vacuumHover = tool.GetComponent<HoverTextConfiguration>();
        Check(vacuumHover.ToolName == Mod.Name && vacuumHover.ActionName == Mod.Instruction, "Hover instructions must describe vacuuming");
        Check(hover.ToolName == "搬运" && hover.ActionName == "搬运物品", "Must not modify the original tool's hover configuration");

        var menu = new ToolMenu();
        var existing = ToolMenu.CreateToolCollection("挖掘", "dig", Action.Dig, "DigTool", "", false);
        menu.basicTools.Add(existing);
        RegisterVacuumMenuPatch.Postfix(menu);
        RegisterVacuumMenuPatch.Postfix(menu);
        Check(menu.basicTools.Count == 2 && menu.basicTools[0] == existing, "Add the menu entry once, preserving existing entries");
        Check(menu.basicTools.Last().tools.Single().toolName == tool.name, "Toolbar must activate the registered tool");

        var missingSource = new PlayerController { tools = Array.Empty<InterfaceTool>() };
        RegisterVacuumToolPatch.Postfix(missingSource);
        Check(missingSource.tools.Length == 0, "Missing base tool must not leave a partially configured tool");
        CheckRoomBehavior(tool);
        CheckKeyboardRegression(menu);
        Console.WriteLine("PASS: " + checks + " vacuum tool checks (game boundaries stubbed).");
    }

    private static void CheckKeyboardRegression(ToolMenu menu)
    {
        var keyboardEvent = new KButtonEvent(Action.Dig);
        bool reproduced = false;
        try { keyboardEvent.IsAction(menu.basicTools.Last().tools.Single().hotkey); }
        catch (IndexOutOfRangeException) { reproduced = true; }
        Check(reproduced, "Reproduce the logged crash: an unbound toolbar action indexes past the event array");

        var isAction = typeof(KButtonEvent).GetMethod(nameof(KButtonEvent.IsAction));
        var original = new CodeInstruction(OpCodes.Callvirt, isAction);
        var label = default(Label);
        original.labels.Add(label);
        var block = new object();
        original.blocks.Add(block);
        var rewritten = UnboundToolKeyboardPatch.Transpiler(new[] { original }).Single();
        Check(ReferenceEquals(rewritten, original) && rewritten.labels.Single().Equals(label) && rewritten.blocks.Single() == block,
            "Input patch must retain branch labels and exception boundaries");
        Check(rewritten.opcode == OpCodes.Call && ((MethodInfo)rewritten.operand).Name == "MatchesAction",
            "Replace the instance array lookup with a stack-compatible static guard");

        // Execute the rewritten call, rather than just testing the helper in isolation.
        var method = new DynamicMethod("PatchedToolAction", typeof(bool), new[] { typeof(KButtonEvent), typeof(Action) }, typeof(Program).Module, true);
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(rewritten.opcode, (MethodInfo)rewritten.operand);
        il.Emit(OpCodes.Ret);
        var matches = (Func<KButtonEvent, Action, bool>)method.CreateDelegate(typeof(Func<KButtonEvent, Action, bool>));
        int lookups = keyboardEvent.IsActionCalls;
        Check(!matches(keyboardEvent, Action.NumActions) && keyboardEvent.IsActionCalls == lookups,
            "Patched menu must skip unbound actions without touching the array");
        Check(matches(keyboardEvent, Action.Dig), "Existing keyboard shortcuts must continue to match");
        Check(!matches(keyboardEvent, Action.Cancel), "Unpressed valid shortcuts must remain false");
        int matched = 0;
        foreach (var collection in menu.basicTools)
            foreach (var entry in collection.tools)
                if (matches(keyboardEvent, entry.hotkey)) matched++;
        Check(matched == 1, "A keyboard event must match the original tool without activating vacuum or crashing");

        var compare = new CodeInstruction(OpCodes.Call, typeof(GameInputMapping).GetMethod(nameof(GameInputMapping.CompareActionKeyCodes)));
        rewritten = UnboundToolKeyboardPatch.Transpiler(new[] { compare }).Single();
        method = new DynamicMethod("PatchedToolKeyComparison", typeof(bool), new[] { typeof(Action), typeof(Action) }, typeof(Program).Module, true);
        il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(rewritten.opcode, (MethodInfo)rewritten.operand);
        il.Emit(OpCodes.Ret);
        var compares = (Func<Action, Action, bool>)method.CreateDelegate(typeof(Func<Action, Action, bool>));
        int comparisons = GameInputMapping.CompareCalls;
        Check(!compares(Action.Dig, Action.NumActions) && !compares(Action.NumActions, Action.Dig) && GameInputMapping.CompareCalls == comparisons,
            "Unbound tools must not reach the key-binding lookup/assertion either");
        Check(compares(Action.Dig, Action.Dig) && !compares(Action.Dig, Action.Cancel), "Bound key comparison must be preserved");
        var unrelated = new CodeInstruction(OpCodes.Ldc_I4_0);
        Check(ReferenceEquals(UnboundToolKeyboardPatch.Transpiler(new[] { unrelated }).Single(), unrelated),
            "Unrelated input instructions must be preserved");
    }

    private static int Cell(int x, int y) => y * Grid.WidthInCells + x;

    private static void Map(params string[] rows)
    {
        Grid.WidthInCells = rows[0].Length;
        Grid.HeightInCells = rows.Length;
        int length = Grid.WidthInCells * Grid.HeightInCells;
        Grid.Element = new Element[length];
        Grid.Solid = new bool[length];
        Grid.Foundation = new bool[length];
        Grid.HasDoor = new bool[length];
        Grid.HiddenCell = Grid.OtherWorldCell = -1;
        SimMessages.Calls.Clear();
        for (int y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != Grid.WidthInCells) throw new Exception("Invalid test map");
            for (int x = 0; x < Grid.WidthInCells; x++)
            {
                int cell = Cell(x, y);
                char kind = rows[y][x];
                Grid.Element[cell] = new Element { IsGas = kind != '#' && kind != '~', IsVacuum = kind == 'v' };
                Grid.Solid[cell] = kind == '#';
                Grid.Foundation[cell] = kind == 'A';
                Grid.HasDoor[cell] = kind == 'D';
                if (kind == '?') Grid.HiddenCell = cell;
                if (kind == 'X') Grid.OtherWorldCell = cell;
            }
        }
    }

    private static void CheckRoomBehavior(FastVacuumTool tool)
    {
        Map("#########", "#..#....#", "#..D....#", "#..#....#", "#########");
        int clicked = Cell(1, 1);
        tool.OnLeftClickDown(new UnityEngine.Vector3(clicked));
        Check(tool.hasFocus, "Mouse-down must request focus so PlayerController can dispatch the release");
        Check(SimMessages.Calls.Count == 0, "Mouse-down must not change the world");
        tool.OnLeftClickUp(new UnityEngine.Vector3(clicked));
        Check(SimMessages.Calls.Count == 6, "One click must clear every gas cell in the room");
        Check(SimMessages.Calls.All(call => call.Cell % Grid.WidthInCells < 3), "An open door must separate the adjacent room");
        tool.OnLeftClickUp(new UnityEngine.Vector3(clicked));
        Check(SimMessages.Calls.Count == 6, "A release without a press must not run again");

        Map("#######", "#.v~..#", "#.###.#", "#.....#", "#######");
        var result = FastVacuumTool.ClearRoom(Cell(2, 1), out int cleared);
        Check(result == RoomSelectionResult.Ready && cleared == 10, "Clicking vacuum must find the whole irregular room");
        Check(SimMessages.Calls.Count == 10 && SimMessages.Calls.All(call => !Grid.Element[call.Cell].IsVacuum && Grid.Element[call.Cell].IsGas),
            "Vacuum and liquid cells must connect the room without being changed");

        Map("#######", "#..~..#", "#######");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.Ready && cleared == 4, "Room search must reach gas on both sides of liquid");

        Map("#######", "#..A..#", "#######");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.Ready && cleared == 2, "Airflow/mesh foundations must separate rooms");

        Map("#####", "#.#.#", "##.##", "#.#.#", "#####");
        result = FastVacuumTool.ClearRoom(Cell(2, 2), out cleared);
        Check(result == RoomSelectionResult.Ready && cleared == 1, "Diagonal contact must not connect different rooms");

        Map("#####", "#..?X", "#####");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.NotEnclosed && cleared == 0 && SimMessages.Calls.Count == 0,
            "Unexplored connection must abort the entire operation before clearing any gas");
        Map("#####", "#...X", "#####");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.NotEnclosed && SimMessages.Calls.Count == 0, "Other-world connection must abort");
        Map(".....", ".....", ".....");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.NotEnclosed && SimMessages.Calls.Count == 0,
            "An open map edge must not wrap around or cause partial clearing");

        Map("#####", "#vvv#", "#####");
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.Ready && cleared == 0, "Already-vacuum room should be a successful no-op");
        result = FastVacuumTool.ClearRoom(0, out cleared);
        Check(result == RoomSelectionResult.InvalidCell && SimMessages.Calls.Count == 0, "Clicking a wall must do nothing");
        result = FastVacuumTool.ClearRoom(-1, out cleared);
        Check(result == RoomSelectionResult.InvalidCell, "Invalid click must not index the map");

        Map("#####", "#...#", "#####");
        clicked = Cell(1, 1);
        tool.OnLeftClickDown(new UnityEngine.Vector3(clicked));
        tool.OnRightClickDown(new UnityEngine.Vector3(clicked), new KButtonEvent());
        tool.OnLeftClickUp(new UnityEngine.Vector3(clicked));
        Check(SimMessages.Calls.Count == 0, "Right-click must cancel a pending operation");
        tool.OnLeftClickDown(new UnityEngine.Vector3(clicked));
        tool.DeactivateTool(null);
        tool.OnLeftClickUp(new UnityEngine.Vector3(clicked));
        Check(SimMessages.Calls.Count == 0, "Changing tools must cancel a pending operation");
        tool.OnLeftClickDown(new UnityEngine.Vector3(clicked));
        tool.OnLeftClickUp(new UnityEngine.Vector3(clicked + 1));
        Check(SimMessages.Calls.Count == 0, "Dragging across different cells must not vacuum multiple rooms");

        string border = new string('#', 66);
        string row = "#" + new string('.', 64) + "#";
        Map(new[] { border }.Concat(Enumerable.Repeat(row, 64)).Concat(new[] { border }).ToArray());
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.Ready && cleared == RoomSelection.MaxCells,
            "A sealed room at the size limit must be supported");
        border = new string('#', 67);
        row = "#" + new string('.', 65) + "#";
        Map(new[] { border }.Concat(Enumerable.Repeat(row, 64)).Concat(new[] { border }).ToArray());
        result = FastVacuumTool.ClearRoom(Cell(1, 1), out cleared);
        Check(result == RoomSelectionResult.TooLarge && cleared == 0 && SimMessages.Calls.Count == 0,
            "Oversized regions must abort before any simulation changes");
    }
}
