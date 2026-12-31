# 模型与地图逐项评审清单

以 0.21.0 源码为准。这里的“模型”指 `Assets/Factions` 中按阵营与单位或建筑分类的**视觉资源组**，不是在线 AI 服务的模型名。共有 **87 组视觉资源**（堡垒 30、共振 28、帷幕 29），对应 **33 种资源名**；内置地图 **56 张**（旧版地图 13、图集地图 33、手工设计地图 10）。自定义和用户导入地图不计入。每项可在后续评审时填写意见。

## 视觉资源

资源组链接打开该组的代表图；完整源文件位于同一目录。空格表示该阵营没有对应资源组。

| # | 资源名 | 堡垒 Bastion | 共振 Resonance | 帷幕 Veil | 意见 |
|---:|---|---|---|---|---|
| 1 | Aegis | [Bastion](../Assets/Factions/Bastion/Aegis/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Aegis/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Aegis/shaped-v1.png) |  |
| 2 | Artillery | [Bastion](../Assets/Factions/Bastion/Artillery/hull-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Artillery/hull-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Artillery/hull-atlas-v1.png) |  |
| 3 | Barracks | [Bastion](../Assets/Factions/Bastion/Barracks/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Barracks/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Barracks/shaped-v1.png) |  |
| 4 | Base | [Bastion](../Assets/Factions/Bastion/Base/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Base/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Base/shaped-v1.png) |  |
| 5 | ChronoChamber | — | — | [Veil](../Assets/Factions/Veil/ChronoChamber/shaped-v1.png) |  |
| 6 | Corsair | [Bastion](../Assets/Factions/Bastion/Corsair/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Corsair/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Corsair/body-atlas-v1.png) |  |
| 7 | DroneBay | [Bastion](../Assets/Factions/Bastion/DroneBay/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/DroneBay/shaped-v1.png) | [Veil](../Assets/Factions/Veil/DroneBay/shaped-v1.png) |  |
| 8 | Engineer | [Bastion](../Assets/Factions/Bastion/Engineer/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Engineer/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Engineer/body-atlas-v1.png) |  |
| 9 | Factory | [Bastion](../Assets/Factions/Bastion/Factory/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Factory/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Factory/shaped-v1.png) |  |
| 10 | FieldEmitter | [Bastion](../Assets/Factions/Bastion/FieldEmitter/shaped-v1.png) | — | — |  |
| 11 | Harvester | [Bastion](../Assets/Factions/Bastion/Harvester/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Harvester/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Harvester/body-atlas-v1.png) |  |
| 12 | Hornet | [Bastion](../Assets/Factions/Bastion/Hornet/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Hornet/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Hornet/body-atlas-v1.png) |  |
| 13 | Infantry | [Bastion](../Assets/Factions/Bastion/Infantry/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Infantry/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Infantry/body-atlas-v1.png) |  |
| 14 | Kestrel | [Bastion](../Assets/Factions/Bastion/Kestrel/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Kestrel/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Kestrel/body-atlas-v1.png) |  |
| 15 | Lifter | [Bastion](../Assets/Factions/Bastion/Lifter/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Lifter/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Lifter/body-atlas-v1.png) |  |
| 16 | Marauder | [Bastion](../Assets/Factions/Bastion/Marauder/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Marauder/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Marauder/body-atlas-v1.png) |  |
| 17 | Medic | [Bastion](../Assets/Factions/Bastion/Medic/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Medic/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Medic/body-atlas-v1.png) |  |
| 18 | MissileSilo | — | — | [Veil](../Assets/Factions/Veil/MissileSilo/shaped-v1.png) |  |
| 19 | PhotonArray | [Bastion](../Assets/Factions/Bastion/PhotonArray/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/PhotonArray/shaped-v1.png) | [Veil](../Assets/Factions/Veil/PhotonArray/shaped-v1.png) |  |
| 20 | PowerPlant | [Bastion](../Assets/Factions/Bastion/PowerPlant/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/PowerPlant/shaped-v1.png) | [Veil](../Assets/Factions/Veil/PowerPlant/shaped-v1.png) |  |
| 21 | PrismTank | [Bastion](../Assets/Factions/Bastion/PrismTank/body-atlas-v1.png) | — | — |  |
| 22 | Radar | [Bastion](../Assets/Factions/Bastion/Radar/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Radar/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Radar/shaped-v1.png) |  |
| 23 | Refinery | [Bastion](../Assets/Factions/Bastion/Refinery/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Refinery/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Refinery/shaped-v1.png) |  |
| 24 | Rocket | [Bastion](../Assets/Factions/Bastion/Rocket/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Rocket/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Rocket/body-atlas-v1.png) |  |
| 25 | Sentinel | [Bastion](../Assets/Factions/Bastion/Sentinel/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Sentinel/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Sentinel/shaped-v1.png) |  |
| 26 | Shipyard | [Bastion](../Assets/Factions/Bastion/Shipyard/shipyard-v1.png) | [Resonance](../Assets/Factions/Resonance/Shipyard/shipyard-v1.png) | [Veil](../Assets/Factions/Veil/Shipyard/shipyard-v1.png) |  |
| 27 | SignalSpire | — | [Resonance](../Assets/Factions/Resonance/SignalSpire/shaped-v1.png) | — |  |
| 28 | Skyhammer | [Bastion](../Assets/Factions/Bastion/Skyhammer/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Skyhammer/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Skyhammer/body-atlas-v1.png) |  |
| 29 | StormConduit | [Bastion](../Assets/Factions/Bastion/StormConduit/shaped-v1.png) | — | — |  |
| 30 | Tank | [Bastion](../Assets/Factions/Bastion/Tank/hull-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Tank/hull-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Tank/hull-atlas-v1.png) |  |
| 31 | Tidebreaker | [Bastion](../Assets/Factions/Bastion/Tidebreaker/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Tidebreaker/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Tidebreaker/body-atlas-v1.png) |  |
| 32 | Turret | [Bastion](../Assets/Factions/Bastion/Turret/shaped-v1.png) | [Resonance](../Assets/Factions/Resonance/Turret/shaped-v1.png) | [Veil](../Assets/Factions/Veil/Turret/shaped-v1.png) |  |
| 33 | Wisp | [Bastion](../Assets/Factions/Bastion/Wisp/body-atlas-v1.png) | [Resonance](../Assets/Factions/Resonance/Wisp/body-atlas-v1.png) | [Veil](../Assets/Factions/Veil/Wisp/body-atlas-v1.png) |  |

## 内置地图

每张地图链接到已生成的风景预览；另外还有出生点、中央区域两张视角图，文件名分别以 `-spawn`、`-center` 结尾。评审建议按地图编号反馈。

| # | 地图 | 来源 | 风景预览 | 意见 |
|---:|---|---|---|---|
| 00 | Ashen Crossing | 旧版 | [查看](../Assets/Previews/map-00-landmark.png) |  |
| 01 | Split Basin | 旧版 | [查看](../Assets/Previews/map-01-landmark.png) |  |
| 02 | Tidal Reach | 旧版 | [查看](../Assets/Previews/map-02-landmark.png) |  |
| 03 | Frontier Expanse | 旧版 | [查看](../Assets/Previews/map-03-landmark.png) |  |
| 04 | Iron Corridor | 旧版 | [查看](../Assets/Previews/map-04-landmark.png) |  |
| 05 | Tempest Coast | 旧版 | [查看](../Assets/Previews/map-05-landmark.png) |  |
| 06 | Glacier Strait | 旧版 | [查看](../Assets/Previews/map-06-landmark.png) |  |
| 07 | Canyon Pass | 旧版 | [查看](../Assets/Previews/map-07-landmark.png) |  |
| 08 | Bitumen Flats | 旧版 | [查看](../Assets/Previews/map-08-landmark.png) |  |
| 09 | Ashfall Atoll | 旧版 | [查看](../Assets/Previews/map-09-landmark.png) |  |
| 10 | Mesa Shelf | 旧版 | [查看](../Assets/Previews/map-10-landmark.png) |  |
| 11 | Mire Delta | 旧版 | [查看](../Assets/Previews/map-11-landmark.png) |  |
| 12 | Frost Summit | 旧版 | [查看](../Assets/Previews/map-12-landmark.png) |  |
| 13 | Orbital Freightlands | 图集 | [查看](../Assets/Previews/map-13-landmark.png) |  |
| 14 | Stormbreak Harbor | 图集 | [查看](../Assets/Previews/map-14-landmark.png) |  |
| 15 | Frostwatch Lakes | 图集 | [查看](../Assets/Previews/map-15-landmark.png) |  |
| 16 | Emerald Estuary | 图集 | [查看](../Assets/Previews/map-16-landmark.png) |  |
| 17 | Caldera Crown | 图集 | [查看](../Assets/Previews/map-17-landmark.png) |  |
| 18 | Sapphire Lake Cities | 图集 | [查看](../Assets/Previews/map-18-landmark.png) |  |
| 19 | Ironwood Frontier | 图集 | [查看](../Assets/Previews/map-19-landmark.png) |  |
| 20 | Glacier Sound | 图集 | [查看](../Assets/Previews/map-20-landmark.png) |  |
| 21 | Sunken Megalopolis | 图集 | [查看](../Assets/Previews/map-21-landmark.png) |  |
| 22 | Amber Dunes | 图集 | [查看](../Assets/Previews/map-22-landmark.png) |  |
| 23 | Five Rivers Republic | 图集 | [查看](../Assets/Previews/map-23-landmark.png) |  |
| 24 | Boreal Federation | 图集 | [查看](../Assets/Previews/map-24-landmark.png) |  |
| 25 | Coral Bastions | 图集 | [查看](../Assets/Previews/map-25-landmark.png) |  |
| 26 | Thunderhead Highlands | 图集 | [查看](../Assets/Previews/map-26-landmark.png) |  |
| 27 | Blackwater Refineries | 图集 | [查看](../Assets/Previews/map-27-landmark.png) |  |
| 28 | Verdant Coast | 图集 | [查看](../Assets/Previews/map-28-landmark.png) |  |
| 29 | Aurora Peninsula | 图集 | [查看](../Assets/Previews/map-29-landmark.png) |  |
| 30 | Red Mesa Reservoir | 图集 | [查看](../Assets/Previews/map-30-landmark.png) |  |
| 31 | Crown of Islands | 图集 | [查看](../Assets/Previews/map-31-landmark.png) |  |
| 32 | Greenheart Confluence | 图集 | [查看](../Assets/Previews/map-32-landmark.png) |  |
| 33 | Ashen Crossing Reforged | 图集 | [查看](../Assets/Previews/map-33-landmark.png) |  |
| 34 | Split Basin Reforged | 图集 | [查看](../Assets/Previews/map-34-landmark.png) |  |
| 35 | Tidal Reach Reforged | 图集 | [查看](../Assets/Previews/map-35-landmark.png) |  |
| 36 | Frontier Expanse Reforged | 图集 | [查看](../Assets/Previews/map-36-landmark.png) |  |
| 37 | Iron Corridor Reforged | 图集 | [查看](../Assets/Previews/map-37-landmark.png) |  |
| 38 | Tempest Coast Reforged | 图集 | [查看](../Assets/Previews/map-38-landmark.png) |  |
| 39 | Glacier Strait Reforged | 图集 | [查看](../Assets/Previews/map-39-landmark.png) |  |
| 40 | Canyon Pass Reforged | 图集 | [查看](../Assets/Previews/map-40-landmark.png) |  |
| 41 | Bitumen Flats Reforged | 图集 | [查看](../Assets/Previews/map-41-landmark.png) |  |
| 42 | Ashfall Atoll Reforged | 图集 | [查看](../Assets/Previews/map-42-landmark.png) |  |
| 43 | Mesa Shelf Reforged | 图集 | [查看](../Assets/Previews/map-43-landmark.png) |  |
| 44 | Mire Delta Reforged | 图集 | [查看](../Assets/Previews/map-44-landmark.png) |  |
| 45 | Frost Summit Reforged | 图集 | [查看](../Assets/Previews/map-45-landmark.png) |  |
| 46 | Willowbend Valley | 手工 | [查看](../Assets/Previews/map-46-landmark.png) |  |
| 47 | Cinder Boulevard | 手工 | [查看](../Assets/Previews/map-47-landmark.png) |  |
| 48 | Frostgate Pass | 手工 | [查看](../Assets/Previews/map-48-landmark.png) |  |
| 49 | Emberfall Caldera | 手工 | [查看](../Assets/Previews/map-49-landmark.png) |  |
| 50 | Sunwell Oasis | 手工 | [查看](../Assets/Previews/map-50-landmark.png) |  |
| 51 | Tidewrack Archipelago | 手工 | [查看](../Assets/Previews/map-51-landmark.png) |  |
| 52 | Ironjaw Strait | 手工 | [查看](../Assets/Previews/map-52-landmark.png) |  |
| 53 | Reedmere Delta | 手工 | [查看](../Assets/Previews/map-53-landmark.png) |  |
| 54 | Blackgold Yards | 手工 | [查看](../Assets/Previews/map-54-landmark.png) |  |
| 55 | Hexfall Continent | 手工 | [查看](../Assets/Previews/map-55-landmark.png) |  |
