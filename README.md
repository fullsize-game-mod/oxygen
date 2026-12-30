# 缺氧 Mod 集合

简体中文 | [English](README.en.md)

本仓库用于开发和分发《缺氧》（Oxygen Not Included）的 Mod。每个 Mod 使用独立的源码目录和安装包，可按需分别安装、启用。

## Mod 列表

| Mod | 功能简介 | 详细说明 | 下载 |
| --- | --- | --- | --- |
| 空间加热器温控 | 新增开局即可建造的独立空间温控器，无需研究，支持 −200～200°C 双向温控 | [使用、参数与限制](AdjustableSpaceHeater/README.md) | [AdjustableSpaceHeater.zip](dist/AdjustableSpaceHeater.zip) |
| 超级空调 | 无需管道，轮流调节机身外 10 格内连通的气体，循环流量最高 1 kg/s | [使用与循环范围](SuperAirConditioner/README.md) | [SuperAirConditioner.zip](dist/SuperAirConditioner.zip) |
| 生物克隆舱 | 选择物种，每批克隆 1～20 只，支持自动化暂停，完成后停机 | [操作与环境要求](CritterCloningPod/README.md) | [CritterCloningPod.zip](dist/CritterCloningPod.zip) |
| 万能资源生成器 | 一台建筑切换固体、液体、气体、食物原料、植物收获物和物品，气液独立管道输出 | [使用与旧存档迁移](UniversalResourceGenerator/README.md) | [UniversalResourceGenerator.zip](dist/UniversalResourceGenerator.zip) |
| 固体资源生成器 | 通电生成固体元素或数据磁盘等可拾取物品，固体 0～100 kg/s、物品 0～100 件/s，支持自动化启停 | [使用、资源范围与限制](SolidResourceGenerator/README.md) | [SolidResourceGenerator.zip](dist/SolidResourceGenerator.zip) |
| 液体资源生成器 | 新增通电生成指定液体元素并经液体管道输出的建筑，速度可调 0～100 kg/s，支持自动化启停 | [使用、管道输出与限制](LiquidResourceGenerator/README.md) | [LiquidResourceGenerator.zip](dist/LiquidResourceGenerator.zip) |
| 食物原料生成器 | 自动列出已加载食物配方使用的物品原料，通电生成，速度可调 0～100 kg/s，支持 DLC、其他 Mod 与自动化启停 | [使用、原料范围与限制](FoodResourceGenerator/README.md) | [FoodResourceGenerator.zip](dist/FoodResourceGenerator.zip) |
| 植物收获物生成器 | 自动列出已加载作物的食用和非食用收获物，通电生成，速度可调 0～100 kg/s，支持自动化启停 | [使用、收获物范围与限制](PlantResourceGenerator/README.md) | [PlantResourceGenerator.zip](dist/PlantResourceGenerator.zip) |
| 食物发电器 | 按每份食物的千卡数输出等值瓦数，持续 10 秒，优先消耗腐烂物（600 W），支持自动化启停 | [供料、换算与限制](FoodPowerGenerator/README.md) | [FoodPowerGenerator.zip](dist/FoodPowerGenerator.zip) |
| 快速真空 | 点击房间内部，自动按墙和门识别整间房并清除气体，保留液体、固体与建筑，无需框选或沙盒模式 | [使用、作用范围与限制](FastVacuum/README.md) | [FastVacuum.zip](dist/FastVacuum.zip) |
| 电线负荷 200／500 千瓦 | 高负荷线路上限为 500 千瓦，其他电线和线桥为 200 千瓦，所有电线可直接穿墙 | [适用范围与安装](WireCapacity200kW/README.md) | [WireCapacity200kW.zip](dist/WireCapacity200kW.zip) |

各 Mod 的版本、配置、使用方式和验证范围以对应目录中的说明为准。目前尚未完成游戏内验收，使用前请备份存档。

## 安装

1. 从上表下载需要的 Mod 安装包并解压，也可以复制 [dist/](dist/) 中对应的 Mod 文件夹。
2. 将整个 Mod 文件夹放入对应系统的本地 Mod 目录；`Local` 不存在时可手动创建。
3. 启动游戏，在 Mod 列表启用对应 Mod，按游戏提示重启。

| 系统 | 本地 Mod 目录 |
| --- | --- |
| Windows | `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\` |
| macOS | `~/Library/Application Support/unity.Klei.Oxygen Not Included/mods/Local/` |
| Linux | `~/.config/unity3d/Klei/Oxygen Not Included/mods/Local/` |

Windows 的文档目录若被 OneDrive 等重定向，以实际文档目录为准。以同时安装所有 Mod 为例，目录层级应为：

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

不要把 ZIP 文件直接放进 `Local`，也不要多套一层同名文件夹。

## 从源码编译

需要 [.NET SDK](https://dotnet.microsoft.com/download) 8 或更高版本，以及自己安装的《缺氧》游戏程序集。以下命令均在仓库根目录执行。

`GameManagedPath` 必须指向包含以下文件的 `Managed` 目录：

```text
Assembly-CSharp.dll
Assembly-CSharp-firstpass.dll
UnityEngine.dll
UnityEngine.CoreModule.dll
```

Windows / Linux 通常位于游戏安装目录的 `OxygenNotIncluded_Data/Managed`；macOS 需在游戏 `.app` 包内查找 `Managed`。将示例路径替换为实际路径，按需编译对应 Mod：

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

也可以通过环境变量 `ONI_MANAGED_PATH` 指定该目录。首次构建需要联网还原 `Lib.Harmony.Ref` 2.4.2 编译引用；游戏负责提供运行时依赖。

构建成功后自动更新 `dist/<Mod 名称>/`，其中包含对应 Mod 的 DLL 和两个 YAML 文件，生物克隆舱、万能资源生成器和食物发电器还包含必需的 `anim/` 目录，不包含游戏、Unity 或 Harmony DLL。构建**不会自动更新 ZIP**；发布前需将生成的整个 Mod 文件夹重新压缩为对应安装包。

## 运行独立检查

以下检查不需要游戏程序集。测试项目目标为 `net8.0`，需要 .NET 8 SDK，或可构建该目标的更高版本 SDK 配合 .NET 8 运行时。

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

- `ThermalBehavior`：独立空间温控器的建筑注册与配置，以及换热方向、功率预算、热容量与温度边界等检查。
- `SolidGeneration`：固体与物品的生产速率、数据磁盘与装备的完整件数、物品进度、运行条件、设置、无效输入和资源列表等独立检查，使用替身隔离游戏边界。另覆盖万能资源生成器的六种模式、切换、双管道和设置复制。
- `LiquidGeneration`：液体资源生成器的生产速率、管道连接与堵塞、缓冲容量、液态温度、设置与资源列表检查，使用替身隔离游戏边界。
- `FoodGeneration`：食物原料生成器的物品类型、质量与单位换算、生产速率、设置、缺失原料和资源列表检查，使用替身隔离游戏边界。
- `PlantGeneration`：植物收获物发现、非食用产物与收获种子、质量换算、生产设置、无效产物及菜单隔离检查，使用替身隔离游戏边界。
- `Cloning`：克隆数量、环境条件、暂停恢复、释放时机及自动停机。
- `ResourceSidebar`：执行四个生成器的资源菜单补丁，按当前游戏的分类缓存与回收池行为建模，检查与原版菜单反复切换、刷新时是否出现重复资源键，包含重叠收获物。
- `VacuumTool`：整间识别、不规则房间、门与透气边界、液体和真空连通、越界与大小上限、操作取消、气体清除消息和工具注册隔离检查，使用替身隔离游戏边界。

这些检查不能替代游戏内验收；侧栏显示、自动化网络、真实存档读写和 DLC 组合等仍需在游戏中确认。各 Mod 的详细验证范围见对应说明。

## 兼容性

当前各 Mod 均以 `netstandard2.1` 为目标框架，引用 Harmony 2.4.2，声明 `APIVersion: 2`。快速真空声明最低版本 `744825`，电线负荷 Mod 声明最低版本 `764025`，其余已收录的 Mod 声明最低版本 `718946`。这些配置不代表已在对应游戏版本完成实测。游戏更新后，应使用当前游戏程序集重新编译并进行游戏内验证。

## 项目结构

```text
.
├── README.md                         # 仓库中文总览
├── README.en.md                      # 仓库英文总览
├── AdjustableSpaceHeater/            # 空间加热器温控源码与详细说明
├── CritterCloningPod/                # 生物克隆舱源码与详细说明
├── UniversalResourceGenerator/       # 万能资源生成器源码与详细说明
├── SolidResourceGenerator/           # 固体资源生成器源码与详细说明
├── LiquidResourceGenerator/          # 液体资源生成器源码与详细说明
├── FoodResourceGenerator/            # 食物原料生成器源码与详细说明
├── PlantResourceGenerator/           # 植物收获物生成器源码与详细说明
├── FoodPowerGenerator/               # 食物发电器源码与详细说明
├── FastVacuum/                       # 一键整间真空工具源码与详细说明
├── tests/
│   ├── ThermalBehavior/              # 换热计算检查
│   ├── SolidGeneration/              # 固体资源生产检查
│   ├── LiquidGeneration/             # 液体资源与管道边界检查
│   ├── FoodGeneration/               # 食物原料生产与物品边界检查
│   ├── PlantGeneration/              # 植物收获物生产与物品边界检查
│   ├── Cloning/                     # 生物克隆批次检查
│   ├── ResourceSidebar/              # 跨生成器侧栏回收池检查
│   └── VacuumTool/                   # 真空清除与工具注册检查
└── dist/                             # 各 Mod 的可安装文件夹与 ZIP 包
```
