# Oxygen Not Included Mods

[简体中文](README.md) | English

This repository contains mods for **Oxygen Not Included**, with a separate source directory and installation package for each mod. Install and enable the mods you want independently.

## Mod list

| Mod | Overview | Documentation | Download |
| --- | --- | --- | --- |
| Adjustable Space Heater | Adds an independent Space Temperature Controller available from the start without research, with bidirectional −200 to 200°C control | [Usage, settings, and limits](AdjustableSpaceHeater/README.en.md) | [AdjustableSpaceHeater.zip](dist/AdjustableSpaceHeater.zip) |
| Super Air Conditioner | Cycles through connected gas cells up to 10 tiles from the building at up to 1 kg/s, without pipes | [Usage and range](SuperAirConditioner/README.md) (Chinese) | [SuperAirConditioner.zip](dist/SuperAirConditioner.zip) |
| Critter Cloning Pod | Clone 1–20 critters per batch with automation and automatic shutoff | [Usage and habitat requirements](CritterCloningPod/README.md) (Chinese) | [CritterCloningPod.zip](dist/CritterCloningPod.zip) |
| Universal Resource Generator | One building for solids, liquids, gases, food ingredients, harvests and items, with separate gas and liquid outputs | [Usage and save migration](UniversalResourceGenerator/README.md) (Chinese) | [UniversalResourceGenerator.zip](dist/UniversalResourceGenerator.zip) |
| Solid Resource Generator | Generates solid elements at 0–100 kg/s or pickupable items such as data banks at 0–100 items/s, with automation control | [Usage, resource support, and limits](SolidResourceGenerator/README.md) (Chinese) | [SolidResourceGenerator.zip](dist/SolidResourceGenerator.zip) |
| Liquid Resource Generator | Generates a selected liquid element into liquid pipes, with an adjustable 0–100 kg/s rate limited by pipe capacity and automation start/stop control | [Usage, pipe output, and limits](LiquidResourceGenerator/README.md) (Chinese) | [LiquidResourceGenerator.zip](dist/LiquidResourceGenerator.zip) |
| Food Resource Generator | Discovers item ingredients from loaded food recipes and generates them at 0–100 kg/s, with DLC, mod recipe, and automation support | [Usage, ingredients, and limits](FoodResourceGenerator/README.md) (Chinese) | [FoodResourceGenerator.zip](dist/FoodResourceGenerator.zip) |
| Plant Resource Generator | Discovers edible and nonfood crop harvests from loaded plants and generates them at 0–100 kg/s, with automation support | [Usage, harvests, and limits](PlantResourceGenerator/README.md) (Chinese) | [PlantResourceGenerator.zip](dist/PlantResourceGenerator.zip) |
| Food Power Generator | Outputs 1 W per kcal per serving for 10 seconds. Uses rot piles first (600 W). Supports automation. | [Fuel, conversion, and limits](FoodPowerGenerator/README.md) (Chinese) | [FoodPowerGenerator.zip](dist/FoodPowerGenerator.zip) |
| Fast Vacuum | Click inside a room to detect its walls and doors and remove all room gas, preserving liquids, solids, and buildings without dragging or sandbox mode | [Usage, scope, and limits](FastVacuum/README.md) (Chinese) | [FastVacuum.zip](dist/FastVacuum.zip) |
| 200/500 kW Wire Capacity | Raises Heavi-Watt wires and joint plates to 500 kW and other wires and bridges to 200 kW. All wires can run through walls and floor tiles | [Scope and installation](WireCapacity200kW/README.md) (Chinese) | [WireCapacity200kW.zip](dist/WireCapacity200kW.zip) |

See each mod's documentation for its version, settings, usage, and validation scope. In-game acceptance testing has not been completed; back up your saves before use. In-game mod names and custom strings are currently in Chinese.

## Installation

1. Download and extract the packages you want from the table above, or copy the corresponding mod folders from [dist/](dist/).
2. Place each entire mod folder in your platform's local mods directory. Create `Local` if it does not exist.
3. Launch the game, enable the corresponding mods in the Mods menu, and restart when prompted.

| Platform | Local mods directory |
| --- | --- |
| Windows | `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\` |
| macOS | `~/Library/Application Support/unity.Klei.Oxygen Not Included/mods/Local/` |
| Linux | `~/.config/unity3d/Klei/Oxygen Not Included/mods/Local/` |

If Windows redirects Documents through OneDrive or another service, use the actual Documents location. With all mods installed, the layout should be:

```text
mods/Local/
├── AdjustableSpaceHeater/
│   ├── AdjustableSpaceHeater.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── CritterCloningPod/
│   ├── anim/assets/ccp_pod/
│   ├── CritterCloningPod.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── UniversalResourceGenerator/
│   ├── anim/assets/urg_chamber/
│   ├── UniversalResourceGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── SolidResourceGenerator/
│   ├── SolidResourceGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── LiquidResourceGenerator/
│   ├── LiquidResourceGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── FoodResourceGenerator/
│   ├── FoodResourceGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── PlantResourceGenerator/
│   ├── PlantResourceGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── FoodPowerGenerator/
│   ├── anim/assets/fpg_apple_mill/
│   ├── FoodPowerGenerator.dll
│   ├── mod.yaml
│   └── mod_info.yaml
├── FastVacuum/
│   ├── FastVacuum.dll
│   ├── mod.yaml
│   └── mod_info.yaml
└── WireCapacity200kW/
    ├── WireCapacity200kW.dll
    ├── mod.yaml
    └── mod_info.yaml
```

Do not place the ZIP itself in `Local` or nest a mod inside an extra folder with the same name.

## Building from source

Install [.NET SDK](https://dotnet.microsoft.com/download) 8 or later and use the game assemblies from your own Oxygen Not Included installation. Run all commands below from the repository root.

`GameManagedPath` must point to the `Managed` directory containing:

```text
Assembly-CSharp.dll
Assembly-CSharp-firstpass.dll
UnityEngine.dll
UnityEngine.CoreModule.dll
```

On Windows / Linux, this is usually `OxygenNotIncluded_Data/Managed` inside the game installation. On macOS, locate `Managed` inside the game's `.app` bundle. Replace the example path with your actual directory and build the mods you need:

```sh
dotnet build AdjustableSpaceHeater/AdjustableSpaceHeater.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build CritterCloningPod/CritterCloningPod.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build UniversalResourceGenerator/UniversalResourceGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build SolidResourceGenerator/SolidResourceGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build LiquidResourceGenerator/LiquidResourceGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build FoodResourceGenerator/FoodResourceGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build PlantResourceGenerator/PlantResourceGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build FoodPowerGenerator/FoodPowerGenerator.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build FastVacuum/FastVacuum.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
dotnet build WireCapacity200kW/WireCapacity200kW.csproj -c Release "-p:GameManagedPath=/absolute/path/to/Managed"
```

Alternatively, set the `ONI_MANAGED_PATH` environment variable. The first build needs internet access to restore the `Lib.Harmony.Ref` 2.4.2 compile-time reference. The game supplies runtime dependencies.

A successful build automatically updates `dist/<mod name>/` with the mod's DLL and two YAML files. The critter cloning pod, universal resource generator and food power generator also include a required `anim/` directory. Game, Unity, and Harmony DLLs are not included. The build **does not update ZIP archives automatically**: before distribution, compress each entire generated mod folder into its corresponding installation package.

## Running isolated checks

No game assemblies are required. The check projects target `net8.0`: use the .NET 8 SDK, or a newer SDK capable of building that target together with the .NET 8 runtime.

```sh
dotnet run --project tests/ThermalBehavior/ThermalBehavior.csproj -c Release
dotnet run --project tests/SolidGeneration/SolidGeneration.csproj -c Release
dotnet run --project tests/LiquidGeneration/LiquidGeneration.csproj -c Release
dotnet run --project tests/FoodGeneration/FoodGeneration.csproj -c Release
dotnet run --project tests/PlantGeneration/PlantGeneration.csproj -c Release
dotnet run --project tests/Cloning/Cloning.csproj -c Release
dotnet run --project tests/ResourceSidebar/ResourceSidebar.csproj -c Release
dotnet run --project tests/VacuumTool/VacuumTool.csproj -c Release
```

- `ThermalBehavior`: independent controller registration and configuration, plus heat-exchange direction, power budget, heat capacity, and temperature boundaries.
- `SolidGeneration`: isolated solid and item production checks, including data bank identity, whole equipment units, fractional progress, rates, settings, operating conditions, invalid inputs, and resource menus, using test doubles at game boundaries. Also covers all six universal generator modes and both pipe outputs.
- `LiquidGeneration`: isolated Liquid Resource Generator checks for production rate, pipe connection/blockage, buffer capacity, liquid temperatures, settings, and resource lists, using test doubles at game boundaries.
- `FoodGeneration`: isolated Food Resource Generator checks for item identity, mass/unit conversion, production rate, settings, unavailable ingredients, and resource lists, using test doubles at game boundaries.
- `PlantGeneration`: crop harvest discovery, nonfood harvests and harvest seeds, mass conversion, production settings, invalid prefabs, and menu isolation, using test doubles at game boundaries.
- `Cloning` checks batch size, habitat conditions, pausing, spawn timing and automatic shutoff.
- `ResourceSidebar`: shared category/recycle-pool modeling across vanilla and all four generators, including overlapping solid and food harvests, repeated refreshes, and menu switching.
- `VacuumTool`: whole-room and irregular-room detection, doors and airflow boundaries, liquid/vacuum connectivity, world edges, size limits, cancellation, gas removal requests, and tool registration isolation, using test doubles.

These checks do not replace in-game acceptance testing. Sidebar rendering, automation networks, actual save persistence, and DLC combinations still need in-game validation. See each mod's documentation for its detailed validation scope.

## Compatibility

All listed mods currently target `netstandard2.1`, reference Harmony 2.4.2, and declare `APIVersion: 2`. Fast Vacuum declares minimum build `744825`, and Wire Capacity declares `764025`. The other mods declare `718946`. These settings do not establish successful in-game testing on that build. After game updates, rebuild against the current game assemblies and validate in-game behavior.

## Project structure

```text
.
├── README.md                         # Chinese repository overview
├── README.en.md                      # English repository overview
├── AdjustableSpaceHeater/            # Space Heater mod source and documentation
├── CritterCloningPod/                # Critter Cloning Pod
├── UniversalResourceGenerator/       # Universal generator
├── SolidResourceGenerator/           # Solid generator mod source and documentation
├── LiquidResourceGenerator/          # Liquid generator mod source and documentation
├── FoodResourceGenerator/            # Food ingredient generator source and documentation
├── PlantResourceGenerator/           # Plant harvest generator source and documentation
├── FoodPowerGenerator/               # Food power generator source and documentation
├── FastVacuum/                       # One-click whole-room vacuum tool source and documentation
├── tests/
│   ├── ThermalBehavior/              # Thermal calculation checks
│   ├── SolidGeneration/              # Solid production checks
│   ├── LiquidGeneration/             # Liquid production and pipe boundary checks
│   ├── FoodGeneration/               # Food production and item boundary checks
│   ├── PlantGeneration/              # Plant harvest and item boundary checks
│   ├── Cloning/                     # Cloning batch checks
│   ├── ResourceSidebar/              # Cross-generator sidebar recycle-pool checks
│   └── VacuumTool/                   # Gas removal and tool registration checks
└── dist/                             # Installable folders and ZIP archives for each mod
```
