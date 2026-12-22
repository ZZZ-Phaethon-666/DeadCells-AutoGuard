# AutoGuard：死亡细胞自动招架与闪避

[English](#english)

![AutoGuard](src/AutoGuard/preview.jpg)

自动招架、自动闪避，几乎不会再被打中。

- **自动招架**：装备盾牌时，所有可格挡的攻击都会触发完美招架，不管从哪个方向来。眩晕、反击、反弹弹幕和盾牌词条都照常生效。
- **自动闪避**：没装盾牌，或者攻击无法格挡时，攻击会落空，角色同时翻滚。旁边是悬崖时不会往下滚。

三个开关都在游戏的 **选项 → Core Modding → 自动招架与闪避** 里，随时可以改。

## 安装

也可以在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860861549) 订阅。工坊模组需要用 DCCM 的 SteamStartShell 启动才会加载，设置方法见 [DCCM 文档](https://github.com/dead-cells-core-modding/core)。下面是手动安装，两种方式选一种就行。

本模组依赖 [DCCM（Dead Cells Core Modding）](https://github.com/dead-cells-core-modding/core)，只支持 Windows Steam 版，已在游戏 v35、DCCM 35.17.3 上测试。

> 游戏所在路径不能有中文，否则 DCCM 无法启动。

1. 安装 [.NET 11 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) 和 [VC++ 运行库](https://aka.ms/vc14/vc_redist.x64.exe)。
2. 在游戏根目录新建 `coremod` 文件夹，把 [DCCM 最新版](https://github.com/dead-cells-core-modding/core/releases/latest) 解压进去。
3. 下载 [AutoGuard 最新版](https://github.com/ZZZ-Phaethon-666/DeadCells-AutoGuard/releases/latest)，把压缩包里的 `AutoGuard` 文件夹放到 `coremod/mods/` 下，文件夹名不能改。
4. 打开 Steam，运行 `coremod/core/host/startup/DeadCellsModding.exe`。第一次启动要生成缓存，会慢一些。

主菜单左下角出现 `DCCM` 版本号，就说明加载成功了。建议先备份游戏目录里的 `save` 文件夹。

### 从 Steam 直接启动

默认情况下，在 Steam 里点“开始游戏”进的是原版，不会加载模组。想让它直接带上模组，在 Steam 库里右键游戏 → **属性 → 通用 → 启动选项**，填入下面这行。游戏装在别处的话，把路径换成自己的：

```text
"C:\Program Files (x86)\Steam\steamapps\common\Dead Cells\coremod\core\host\startup\DeadCellsModding.exe" %command%
```

想玩回原版，清空启动选项即可。

## 仍然会受伤的情况

- 中毒、流血、燃烧等持续伤害
- 岩浆，以及掉出地图
- 自己造成的伤害

## 关于成就

DCCM 运行时，成就和排行榜会停用。

## 编译

需要 .NET 11 SDK，并运行过 `coremod/core/mdk/install.ps1`。

```powershell
dotnet build src/AutoGuard -c Release
```

成品在 `src/AutoGuard/bin/Release/net11.0/output/AutoGuard`。

`tests/AutoGuard.SelfTest` 是自动测试模组：它会自己开新游戏，模拟各种攻击，再刷出 25 种敌人实战。把环境变量 `AUTOGUARD_TEST_BOSS` 设为 Boss 关卡名（如 `Bridge,Throne`）则改打 Boss。**它会覆盖存档，只能在单独复制的游戏目录里运行。**

---

## English

Automatic parry and dodge for Dead Cells.

- **Auto parry**: with a shield equipped, every blockable attack is perfectly parried from any direction. Stun, counter-attack, projectile reflection and shield affixes all apply.
- **Auto dodge**: without a shield, or against unblockable attacks, the attack misses and the hero rolls, but never off a ledge.

All three toggles are under **Options → Core Modding → AutoGuard**.

### Install

Also on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860861549). Workshop mods only load through DCCM's SteamStartShell; see the [DCCM documentation](https://github.com/dead-cells-core-modding/core). The steps below are for a manual install; you only need one of the two.

Requires [DCCM](https://github.com/dead-cells-core-modding/core) and the Windows Steam version. Tested with game v35 and DCCM 35.17.3. The game path must contain only ASCII characters.

1. Install the [.NET 11 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) and the [VC++ Redistributable](https://aka.ms/vc14/vc_redist.x64.exe).
2. Extract the [latest DCCM release](https://github.com/dead-cells-core-modding/core/releases/latest) into a `coremod` folder in the game directory.
3. Download the [latest AutoGuard release](https://github.com/ZZZ-Phaethon-666/DeadCells-AutoGuard/releases/latest) and put its `AutoGuard` folder in `coremod/mods/`, keeping its name.
4. With Steam running, start `coremod/core/host/startup/DeadCellsModding.exe`.

The `DCCM` version in the bottom-left corner of the main menu means it loaded. Back up the game's `save` folder first.

#### Launching from Steam

By default, Steam's Play button starts the original game without mods. To load them, right-click the game in your library → **Properties → General → Launch Options** and enter this line, adjusting the path if your game is installed elsewhere:

```text
"C:\Program Files (x86)\Steam\steamapps\common\Dead Cells\coremod\core\host\startup\DeadCellsModding.exe" %command%
```

Clear the launch options to go back to the original game.

### What still hurts

Damage over time, lava, falling out of the map and self-inflicted damage.

### About achievements

DCCM turns off achievements and leaderboards while it is running.

### Build

Needs the .NET 11 SDK and `coremod/core/mdk/install.ps1`. Run `dotnet build src/AutoGuard -c Release`.

`tests/AutoGuard.SelfTest` plays the game by itself to verify the mod. **It overwrites the save, so run it only on a separate copy of the game.**

## License

[MIT](LICENSE)
