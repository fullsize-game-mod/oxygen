using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace FastVacuum
{
    [HarmonyPatch(typeof(ToolMenu), nameof(ToolMenu.OnKeyDown))]
    internal static class UnboundToolKeyboardPatch
    {
        private static readonly MethodInfo IsAction = AccessTools.Method(typeof(KButtonEvent), nameof(KButtonEvent.IsAction));
        private static readonly MethodInfo CompareActions = AccessTools.Method(typeof(GameInputMapping), nameof(GameInputMapping.CompareActionKeyCodes));

        // NumActions is the game's "unbound" sentinel. TryConsume handles it, but the
        // tool menu's direct IsAction call indexes past KButtonEvent's action array.
        // Guard only the tool menu; leave all other input handling and mod actions intact.
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
                {
                    if (Equals(instruction.operand, IsAction))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = AccessTools.Method(typeof(UnboundToolKeyboardPatch), nameof(MatchesAction));
                    }
                    else if (Equals(instruction.operand, CompareActions))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = AccessTools.Method(typeof(UnboundToolKeyboardPatch), nameof(CompareBoundActions));
                    }
                }
                // Retain labels and exception blocks attached to the original instruction.
                yield return instruction;
            }
        }

        internal static bool MatchesAction(KButtonEvent input, Action action)
            => action != Action.NumActions && input.IsAction(action);

        internal static bool CompareBoundActions(Action left, Action right)
            => left != Action.NumActions && right != Action.NumActions && GameInputMapping.CompareActionKeyCodes(left, right);
    }
}
