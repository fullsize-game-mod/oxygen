using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyVersion("1.2.2.0")]

namespace OxygenOnly20C
{
    public sealed class Mod : KMod.UserMod2
    {
        internal static Harmony HarmonyInstance { get; private set; }

        public override void OnLoad(Harmony harmony)
        {
            HarmonyInstance = harmony;
            base.OnLoad(harmony);
        }
    }

    public static class Rules
    {
        public const float OxygenTemperatureKelvin = 293.15f;
        private static readonly ConditionalWeakTable<ElementConverter, object> converters =
            new ConditionalWeakTable<ElementConverter, object>();

        public static bool IsTargetBuilding(string prefabId)
        {
            return string.Equals(prefabId, ElectrolyzerConfig.ID, StringComparison.Ordinal);
        }

        public static void ConfigurePressure(Electrolyzer instance, string prefabId)
        {
            if (IsTargetBuilding(prefabId)) instance.maxMass = float.PositiveInfinity;
        }

        // Called for the prefab and each spawned electrolyzer, including existing saves.
        // Keep oxygen's emission properties, adding hydrogen's mass to its generation rate.
        public static void Configure(ElementConverter converter)
        {
            if (ReferenceEquals(converter, null) || converter.outputElements == null)
                throw new InvalidOperationException("[OxygenOnly20C] Electrolyzer converter is missing.");

            ElementConverter.OutputElement oxygen = default(ElementConverter.OutputElement);
            float hydrogenRate = 0f;
            int count = 0;
            foreach (var output in converter.outputElements)
            {
                if (output.elementHash == SimHashes.Hydrogen)
                    hydrogenRate += output.massGenerationRate;
                if (output.elementHash != SimHashes.Oxygen) continue;
                oxygen = output;
                count++;
            }
            if (count != 1)
                throw new InvalidOperationException("[OxygenOnly20C] Expected one oxygen output; found " + count);

            // Repeated prefab/spawn calls do not add mass again: hydrogen is now absent.
            oxygen.massGenerationRate += hydrogenRate;
            oxygen.minOutputTemperature = OxygenTemperatureKelvin;
            oxygen.useEntityTemperature = false;
            converter.outputElements = new[] { oxygen };
            converters.GetValue(converter, delegate { return new object(); });
        }

        // Replace only the converter's creation-temperature calculation. Nothing touches
        // oxygen after it enters the simulation, so mixing and heat exchange remain normal.
        public static float CreationTemperature(float minimum, float input, ElementConverter converter)
        {
            object marker;
            return converters.TryGetValue(converter, out marker)
                ? OxygenTemperatureKelvin : Mathf.Max(minimum, input);
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class ConfigurePrefab
    {
        private static bool installed;

        private static void Postfix()
        {
            if (installed) return;

            // Compiling the building template touches room tags and caches their translated labels.
            var template = AccessTools.DeclaredMethod(typeof(ElectrolyzerConfig),
                nameof(ElectrolyzerConfig.ConfigureBuildingTemplate));
            Mod.HarmonyInstance.Patch(template,
                postfix: new HarmonyMethod(typeof(ConfigurePrefab), nameof(Apply)));
            installed = true;
            Debug.Log("[OxygenOnly20C] v1.2.2 registered the electrolyzer template patch after localization.");
        }

        private static void Apply(GameObject go, Tag prefab_tag)
        {
            if (!Rules.IsTargetBuilding(prefab_tag.Name)) return;
            Rules.Configure(go.GetComponent<ElementConverter>());
            Rules.ConfigurePressure(go.GetComponent<Electrolyzer>(), prefab_tag.Name);
        }
    }

    [HarmonyPatch(typeof(Electrolyzer), "OnSpawn")]
    internal static class ConfigureExistingBuilding
    {
        private static void Prefix(Electrolyzer __instance)
        {
            var prefab = __instance.GetComponent<KPrefabID>();
            if (prefab == null || !Rules.IsTargetBuilding(prefab.PrefabTag.Name)) return;
            Rules.Configure(__instance.GetComponent<ElementConverter>());
            Rules.ConfigurePressure(__instance, prefab.PrefabTag.Name);
        }
    }

    [HarmonyPatch(typeof(ElementConverter), "ConvertMass")]
    public static class CreationTemperaturePatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>();
            foreach (var code in instructions) codes.Add(new CodeInstruction(code));
            var max = AccessTools.Method(typeof(Mathf), "Max", new[] { typeof(float), typeof(float) });
            var field = AccessTools.Field(typeof(ElementConverter.OutputElement), "minOutputTemperature");
            int match = -1;
            for (int i = 2; i < codes.Count; i++)
            {
                if (!codes[i].Calls(max) || codes[i - 2].opcode != OpCodes.Ldfld ||
                    !Equals(codes[i - 2].operand, field)) continue;
                if (match != -1)
                    throw new InvalidOperationException("[OxygenOnly20C] Ambiguous temperature calculation.");
                match = i;
            }
            if (match == -1)
                throw new InvalidOperationException("[OxygenOnly20C] Unsupported converter temperature calculation.");

            var loadConverter = new CodeInstruction(OpCodes.Ldarg_0);
            loadConverter.labels.AddRange(codes[match].labels);
            codes[match].labels.Clear();
            loadConverter.blocks.AddRange(codes[match].blocks);
            codes[match].blocks.Clear();
            codes[match].operand = AccessTools.Method(typeof(Rules), "CreationTemperature");
            codes.Insert(match, loadConverter);
            return codes;
        }
    }
}
