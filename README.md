# 缺氧 Mod

这是一组为《缺氧》（Oxygen Not Included）制作的玩家 Mod，按游戏构建号 `U60-764961` 编译。安装包在 [Releases](../../releases) 页面。

| 模组 | 版本 | 功能 |
| --- | --- | --- |
| [彩虹种子（彩色米虱木）](src/ColoredMealwood) | 2.1.1 | 在食物压制器换取十种彩色米虱木种子。每种颜色有独立的产物、果实贴图和收获倍率。 |
| [黑曜石耐热管道](src/ObsidianHeatproofPipes) | 1.0.0 | 普通、隔热和导热的气管及液管可用黑曜石。黑曜石管体免于熔化和沸腾损伤，管内物质仍按原版规则相变。 |
| [透明地堡门](src/TransparentBunkerDoor) | 1.2.1 | 新增透明地堡门。门关闭时可让光到达下方，还会逐层挖掉正上方堆积的天然浮土。1.2.1 修正复制人手动操作门时的动画崩溃。 |
| [耐高温电线](src/IronGoldHeatproofWires) | 1.2.0 | 新增五档耐高温电线和配套接线件，以及耐高温信号线、信号线组和对应的桥。配方与原版一致，成品在高温中不会熔化。 |

## 安装

1. 从 [Releases](../../releases) 下载需要的 Mod 压缩包。
2. 把解压得到的 Mod 文件夹放到 `文档\Klei\OxygenNotIncluded\mods\Local`。更新时完全退出游戏后覆盖同名文件夹。
3. 在主菜单的「模组」里启用对应 Mod，按提示重启游戏。

透明地堡门与原版地堡门一同由「超热锻造」解锁。已经建好的透明地堡门可随存档载入新版。

彩虹种子在游戏的模组列表里显示为「彩色米虱木」。有关品种和产量配置，请参阅[使用说明](src/ColoredMealwood/使用说明.md)。

耐高温电线的内部 ID 和文件夹名仍为 `IronGoldHeatproofWires`，用于兼容旧存档；游戏内显示名称为「耐高温电线」。

## 编译

安装 .NET SDK 8，使用你本机《缺氧》的程序集目录。以下命令以透明地堡门为例。

```powershell
dotnet build src/TransparentBunkerDoor/TransparentBunkerDoor.csproj -c Release '-p:GameManaged=C:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed'
```

构建结果中的 Mod DLL 与该目录的 `mod.yaml`、`mod_info.yaml` 一起放入本地 Mod 文件夹。

## 素材与依赖

- 彩虹种子沿用《缺氧》的米虱木动画轨道，并附有十套果实贴图。《缺氧》原版游戏内容归 Klei Entertainment 所有。 [Klei 玩家创作指南](https://support.klei.com/hc/en-us/articles/360029880791-Player-Creation-Guidelines) · [Mod 与 UGC 指南](https://support.klei.com/hc/en-us/articles/27787028069012-General-Mod-and-UGC-Guidelines)
- 彩虹种子的模组选项使用 Peter Han 的 PLib。 [PLib 项目](https://github.com/peterhaneve/ONIMods) · [随附许可证](src/ColoredMealwood/vendor/LICENSE-PLib.txt)
