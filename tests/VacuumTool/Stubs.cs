// These boundaries record requests; they do not simulate Unity input or ONI's simulation.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace UnityEngine
{
    public class Object { public string name; public static void Destroy(Object value) { } }
    public class Transform { public Transform parent; public void SetParent(Transform value, bool keepWorldPosition) { parent = value; } }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
    }
    public class GameObject : Object
    {
        public Transform transform = new Transform();
        public bool activeSelf;
        private readonly List<Component> components = new List<Component>();
        public GameObject(string value) { name = value; }
        public void SetActive(bool value) { activeSelf = value; }
        public T AddComponent<T>() where T : Component, new()
        {
            var component = new T { gameObject = this, name = name };
            components.Add(component);
            return component;
        }
        public T GetComponent<T>() where T : class => components.Find(c => c is T) as T;
    }
    public struct Color32 { public Color32(byte r, byte g, byte b, byte a) { } }
    public struct Vector3 { public int Cell; public Vector3(int cell) { Cell = cell; } }
    public static class Debug { public static void LogWarning(string message) { } }
}
namespace HarmonyLib
{
    public class Harmony { }
    public sealed class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) { } }
    public class CodeInstruction
    {
        public OpCode opcode;
        public object operand;
        public List<Label> labels = new List<Label>();
        public List<object> blocks = new List<object>();
        public CodeInstruction(OpCode opcode, object operand = null) { this.opcode = opcode; this.operand = operand; }
    }
    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name)
            => type.GetMethod(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        public static FieldInfo Field(Type type, string name)
        {
            for (; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }
    }
}
namespace KMod { public class UserMod2 { public virtual void OnLoad(HarmonyLib.Harmony harmony) { } } }
public static class Strings { public static void Add(string key, string value) { } }
public enum Action { Escape, Dig, Cancel, NumActions }
public class KButtonEvent
{
    // Model the real game's direct array lookup, including its out-of-range behavior.
    private readonly bool[] flags = new bool[(int)Action.NumActions];
    public int IsActionCalls;
    public KButtonEvent(params Action[] active) { foreach (Action action in active) flags[(int)action] = true; }
    public bool IsAction(Action action) { IsActionCalls++; return flags[(int)action]; }
}
public static class GameInputMapping
{
    public static int CompareCalls;
    public static bool CompareActionKeyCodes(Action left, Action right)
    {
        CompareCalls++;
        if (left == Action.NumActions || right == Action.NumActions) throw new InvalidOperationException("Unbound action");
        return left == right;
    }
}
public class InterfaceTool : UnityEngine.Component
{
    public UnityEngine.GameObject visualizer;
    public int visualizerLayer;
    public bool hasFocus;
    public object cursorOffset;
    protected object cursor;
    protected virtual void OnPrefabInit() { }
    protected virtual void OnActivateTool() { }
    protected virtual void OnCleanUp() { }
    protected virtual void OnDeactivateTool(InterfaceTool new_tool) { }
    public virtual void OnLeftClickDown(UnityEngine.Vector3 position) { }
    public virtual void OnLeftClickUp(UnityEngine.Vector3 position) { }
    public virtual void OnRightClickDown(UnityEngine.Vector3 position, KButtonEvent e) { }
    public void DeactivateTool(InterfaceTool tool) => OnDeactivateTool(tool);
}
public class DragTool : InterfaceTool
{
    private object boxCursor, areaVisualizer, areaVisualizerTextPrefab, areaColour;
    protected bool interceptNumberKeysForPriority, canChangeDragAxis;
    protected enum Mode { Box }
    protected void SetMode(Mode mode) { }
    protected virtual void OnDragTool(int cell, int distance) { }
}
public class ClearTool : DragTool { }
public class HoverTextConfiguration : UnityEngine.Component
{
    public string ToolNameStringKey, ActionStringKey, ToolName, ActionName;
}
public class PlayerController
{
    public InterfaceTool[] tools;
    public UnityEngine.Transform transform = new UnityEngine.Transform();
}
public class ToolMenu
{
    public class ToolInfo { public string toolName; public Action hotkey; }
    public class ToolCollection { public List<ToolInfo> tools = new List<ToolInfo>(); }
    public List<ToolCollection> basicTools = new List<ToolCollection>();
    public static ToolCollection CreateToolCollection(string text, string icon, Action action, string name, string tooltip, bool large)
    {
        var collection = new ToolCollection();
        collection.tools.Add(new ToolInfo { toolName = name, hotkey = action });
        return collection;
    }
    public void OnKeyDown(KButtonEvent e) { }
}
public class Element { public bool IsGas, IsVacuum; }
public static class Grid
{
    public const int InvalidCell = -1;
    public static int WidthInCells, HeightInCells;
    public static Element[] Element;
    public static bool[] Solid, Foundation, HasDoor;
    public static int HiddenCell, OtherWorldCell;
    public static bool IsValidCell(int cell) => cell >= 0 && cell < Element.Length;
    public static bool IsActiveWorld(int cell) => cell != OtherWorldCell;
    public static bool IsVisible(int cell) => cell != HiddenCell;
    public static int PosToCell(UnityEngine.Vector3 position) => position.Cell;
    public static UnityEngine.Vector3 CellToPos(int cell) => new UnityEngine.Vector3(cell);
}
public class PopFXManager
{
    public static PopFXManager Instance;
    public object sprite_Resource;
    public void SpawnFX(object sprite, string text, object transform, UnityEngine.Vector3 position,
        float lifetime, bool track, bool force) { }
}
public enum SimHashes { Vacuum }
public class CellElementEvent { public CellElementEvent(string id, string text, bool a, bool b) { } }
public static class SimMessages
{
    public record Request(int Cell, SimHashes Element, float Mass, byte DiseaseIndex, int DiseaseCount);
    public static readonly List<Request> Calls = new List<Request>();
    public static void ReplaceElement(int cell, SimHashes element, CellElementEvent ev, float mass, float temperature, byte diseaseIndex, int diseaseCount)
        => Calls.Add(new Request(cell, element, mass, diseaseIndex, diseaseCount));
}
