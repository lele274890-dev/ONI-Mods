# 缺氧 Mod

适用于《缺氧》U60-764961。

这是一组为《缺氧》（Oxygen Not Included）制作的玩家 Mod，按游戏构建号 `U60-764961` 编译。

## Mod 列表

| 模组 | 版本 | 功能 | 本体 | 资料片 | 下载 |
| --- | --- | --- | --- | --- | --- |
| [彩虹种子（彩色米虱木）](src/ColoredMealwood) | 2.1.2 | 十种彩色种子分别产出不同食材，枝头显示对应的果实贴图。收获倍率可在模组选项中调整。 | 是 | 是 | [下载](https://github.com/lele274890-dev/ONI-Mods/releases/tag/coloredmealwood-v2.1.2) |
| [黑曜石耐热管道](src/ObsidianHeatproofPipes) | 1.0.0 | 普通、隔热和导热的气管及液管可用黑曜石。黑曜石管体免于熔化和沸腾损伤，管内物质仍按原版规则相变。 | 是 | 是 | [下载](https://github.com/lele274890-dev/ONI-Mods/releases/tag/obsidian-heatproof-pipes-v1.0.0) |
| [透明地堡门](src/TransparentBunkerDoor) | 1.2.1 | 新增透明地堡门。门关闭时可让光到达下方，还会逐层挖掉正上方堆积的天然浮土。1.2.1 修正复制人手动操作门时的动画崩溃。 | 是 | 是 | [下载](https://github.com/lele274890-dev/ONI-Mods/releases/tag/transparent-bunker-door-v1.2.1) |
| [耐高温电线](src/IronGoldHeatproofWires) | 1.2.0 | 新增五档耐高温电线和配套接线件，以及耐高温信号线、信号线组和对应的桥。配方与原版一致，成品在高温中不会熔化。 | 是 | 是 | [下载](https://github.com/lele274890-dev/ONI-Mods/releases/tag/iron-gold-heatproof-wires-v1.2.0) |

不想逐个下载时，可以使用 [ModsLatest 合集包](https://github.com/lele274890-dev/ONI-Mods/releases/tag/ModsLatest)。

## 安装

1. 从 [Releases](https://github.com/lele274890-dev/ONI-Mods/releases) 下载需要的 Mod 压缩包。
2. 把解压得到的 Mod 文件夹放到 `文档\Klei\OxygenNotIncluded\mods\Local`。更新时完全退出游戏后覆盖同名文件夹。
3. 在主菜单的「模组」里启用对应 Mod，按提示重启游戏。

透明地堡门与原版地堡门一同由「超热锻造」解锁。已经建好的透明地堡门可随存档载入新版。

彩虹种子在游戏的模组列表里显示为「彩色米虱木」。有关品种和产量配置，请参阅[使用说明](src/ColoredMealwood/使用说明.md)。

耐高温电线的内部 ID 和文件夹名仍为 `IronGoldHeatproofWires`，用于兼容旧存档；游戏内显示名称为「耐高温电线」。

## 问题反馈

请通过 [GitHub Issues](https://github.com/lele274890-dev/ONI-Mods/issues) 反馈，尽量附上：

- 游戏版本和 Mod 版本
- 复现步骤
- `Player.log` 或截图

## 编译

安装 .NET SDK 8，使用你本机《缺氧》的程序集目录。以下命令以透明地堡门为例。

```powershell
dotnet build src/TransparentBunkerDoor/TransparentBunkerDoor.csproj -c Release '-p:GameManaged=C:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed'
```

构建结果中的 Mod DLL 与该目录的 `mod.yaml`、`mod_info.yaml` 一起放入本地 Mod 文件夹。

## 许可证与素材

- 本仓库的代码采用 MIT 许可证，见 [LICENSE](LICENSE)。
- 由作者原创的美术、动画和贴图采用 CC BY-NC-SA 4.0，见 [LICENSE](LICENSE) 中的素材说明。
- 《缺氧》原版游戏内容归 Klei Entertainment 所有，不在上述授权范围内。[Klei 玩家创作指南](https://support.klei.com/hc/en-us/articles/360029880791-Player-Creation-Guidelines) · [Mod 与 UGC 指南](https://support.klei.com/hc/en-us/articles/27787028069012-General-Mod-and-UGC-Guidelines)
- 彩虹种子使用 Peter Han 的 PLib，许可证见 [vendor/LICENSE-PLib.txt](src/ColoredMealwood/vendor/LICENSE-PLib.txt)。[PLib 项目](https://github.com/peterhaneve/ONIMods)
