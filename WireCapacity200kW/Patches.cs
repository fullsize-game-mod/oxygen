using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace WireCapacity200kW
{
    [HarmonyPatch(typeof(Wire), nameof(Wire.GetMaxWattageAsFloat))]
    internal static class WireCapacityPatch
    {
        private const float StandardMaxWatts = 200_000f;
        private const float HighWattageMaxWatts = 500_000f;

        private static void Postfix(Wire.WattageRating __0, ref float __result)
        {
            switch (__0)
            {
                case Wire.WattageRating.Max1000:
                case Wire.WattageRating.Max2000:
                case Wire.WattageRating.Max4000:
                    __result = StandardMaxWatts;
                    break;
                case Wire.WattageRating.Max20000:
                case Wire.WattageRating.Max50000:
                    __result = HighWattageMaxWatts;
                    break;
            }
        }
    }

    [HarmonyPatch]
    internal static class WirePlacementPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(WireHighWattageConfig),
                nameof(WireHighWattageConfig.CreateBuildingDef));
            yield return AccessTools.DeclaredMethod(typeof(WireRefinedHighWattageConfig),
                nameof(WireRefinedHighWattageConfig.CreateBuildingDef));
        }

        private static void Postfix(BuildingDef __result)
        {
            __result.BuildLocationRule = BuildLocationRule.Anywhere;
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class WireDescriptionPatch
    {
        private static void Postfix()
        {
            string effect = Strings.Get("STRINGS.BUILDINGS.PREFABS.WIRE.EFFECT");
            Strings.Add("STRINGS.BUILDINGS.PREFABS.HIGHWATTAGEWIRE.EFFECT", effect);
            Strings.Add("STRINGS.BUILDINGS.PREFABS.WIREREFINEDHIGHWATTAGE.EFFECT", effect);
        }
    }
}
