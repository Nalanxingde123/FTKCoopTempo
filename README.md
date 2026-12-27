# FTK Coop Tempo · 为了吾王联机动画加速

[中文](#中文) · [English](#english)　|　Windows · For The King (2018) · BepInEx 5

[**Releases**](https://github.com/Nalanxingde123/FTKCoopTempo/releases) · **[下载 v1.2.0 · Download ZIP](https://github.com/Nalanxingde123/FTKCoopTempo/releases/download/v1.2.0/FTKCoopTempo-v1.2.0.zip)**  
本 Mod 使用 AI 辅助制作。This mod was made with AI assistance.

## 中文

在《为了吾王》一代中，你可以加快走格、掷骰和攻击动作，同时让掷骰结果按原时长显示。支持单人、本地多人和在线联机。**联机时房主统一调速，每个人都可以自己选中文或英文。**

### 安装与首次使用

1. 每位玩家下载同一个 [v1.2.0 安装包](https://github.com/Nalanxingde123/FTKCoopTempo/releases/download/v1.2.0/FTKCoopTempo-v1.2.0.zip)，退出游戏。
2. 在 Steam 库右键 **For The King → 管理 → 浏览本地文件**，找到 `FTK.exe` 所在的文件夹。
3. 需要 BepInEx 5。尚未安装的玩家请先按 [游戏专用 BepInExPack 的说明](https://thunderstore.io/c/for-the-king/p/BepInEx/BepInExPack_ForTheKing/) 安装加载器。
4. 把压缩包里的 `BepInEx` 文件夹合并到游戏目录。确认从游戏目录开始的路径为 `BepInEx/plugins/FTKCoopTempo.dll`。
5. 从 Steam 启动游戏，进入地图后按 **F6**。联机时，房主先选「推荐」，点击「应用并同步」，等全员看到「已同步」再行动。队友可在面板里查看倍率。

![房主的中文调速面板，显示八项倍率及应用并同步按钮](docs/Host.png)

*面板预览由离线测试生成。实际游戏中的字体和尺寸可能略有不同。*

### 调整速度

| 按键 | 用法 |
| --- | --- |
| **F5** | 切换中文和英文，也可点击标题栏的语言按钮。自动记住本机选择，保留未应用的修改。 |
| **F6** | 打开面板。再次按下会关闭面板并放弃未应用的修改。 |
| **F7 / F8** | 降低或提高预设档位。面板打开时，要点击应用才生效。 |
| **F9** | 关闭或重新开启加速。 |

房主和本地玩家可以拖动滑条，或点击 **− / +** 每次调整 0.05 倍。**1.00×** 为原速。「我的设置」可调回上次保存的自定义倍率。打开面板不会暂停游戏。

| 动画 | 可调范围 | 推荐 |
| --- | --- | --- |
| 步行与潜行 | 1–2× | 1.50× |
| 船只与飞艇 | 1–2× | 1.50× |
| 回合面板 | 1–3× | 2.00× |
| 专注点飞入 | 1–2.5× | 1.50× |
| 普通掷骰 | 1–3× | 2.00× |
| 遭遇掷骰 | 1–3× | 2.00× |
| 结果停留 | 1–2.5× | 2.00× |
| 攻击动作 | 1–2× | 1.75× |

看不清掷骰结果时，把「结果停留」调回 **1.00×**，其余动画可以继续加速。攻击加速只在游戏允许快进时生效，可能短暂加快同时播放的其他动画。联机同步的是倍率，网络延迟和帧率仍会影响播放时机。

**一个人开联机房怎么试？** 按 F6，打开左下角「单人联机试调」，点击「应用并试调」。队友加入后会自动退出试调，等待全员确认。

**一直在等待确认？** 请全员进入地图，检查各自的 `BepInEx/LogOutput.log` 中是否有 `FTK Coop Tempo 1.2.0 loaded`，并确认 `BepInEx/config/local.ftk.cooptempo.cfg` 中的 `Online = true`。等待期间保持原速。

**卸载**　退出游戏，移走 `BepInEx/plugins/FTKCoopTempo.dll` 即可。

## 反馈和致谢

本 Mod 使用 AI 辅助制作，涉及代码、界面和文档。感谢参与试玩和反馈的玩家。v1.2.0 已通过 61 项离线检查，尚未完成多人实机联机验证。建议先用新局试走一格、掷骰并进行一场战斗。

欢迎通过 [GitHub Issues](https://github.com/Nalanxingde123/FTKCoopTempo/issues) 或发邮件到 <cranekele@gmail.com> 反馈问题。请提供版本、人数、房主或队友身份、面板状态和复现步骤。附日志前请隐去玩家名、房间信息和个人路径。

---

## English

Speed up movement, dice rolls and attacks in **For The King (2018)** while keeping roll results on screen long enough to read. Play solo, locally or online. **The host controls the party’s speeds. Each player chooses their own language.**

### Installation and first use

1. Every player should download the same [v1.2.0 ZIP](https://github.com/Nalanxingde123/FTKCoopTempo/releases/download/v1.2.0/FTKCoopTempo-v1.2.0.zip) and close the game.
2. In the Steam library, right-click **For The King → Manage → Browse local files**. Find the folder containing `FTK.exe`.
3. This mod requires BepInEx 5. If you need the loader, follow the [BepInExPack instructions for For The King](https://thunderstore.io/c/for-the-king/p/BepInEx/BepInExPack_ForTheKing/) first.
4. Merge the ZIP’s `BepInEx` folder into the game folder. Check that the file is at `BepInEx/plugins/FTKCoopTempo.dll` relative to the game folder.
5. Launch via Steam. Once on the map, press **F5** for English and **F6** to open the panel. Online, the host can select **Standard** and click **Apply & sync**. Wait until everyone sees **Synced** before moving. Guests can view the shared settings.

![Host panel in English with eight speed sliders and the Apply & sync button](docs/HostEN.png)

*This preview comes from an offline UI test. Fonts and sizes may vary in game.*

### Controls

| Key | Action |
| --- | --- |
| **F5** | Switch between Chinese and English, or click the language button in the title bar. Your choice is saved locally and pending edits are preserved. |
| **F6** | Open the panel. Press again to close it and discard unapplied edits. |
| **F7 / F8** | Step down or up one preset. With the panel open, apply the change to activate it. |
| **F9** | Turn acceleration off or back on. |

Hosts and local players can drag sliders or use **− / +** in steps of 0.05×. **1.00×** is normal speed. **My settings** recalls your last saved custom speeds. The panel leaves the game running.

| Animation | Range | Standard |
| --- | --- | --- |
| Walk & sneak | 1–2× | 1.50× |
| Boats & airships | 1–2× | 1.50× |
| Turn panel | 1–3× | 2.00× |
| Focus transfer | 1–2.5× | 1.50× |
| Normal rolls | 1–3× | 2.00× |
| Event rolls | 1–3× | 2.00× |
| Result display | 1–2.5× | 2.00× |
| Attacks | 1–2× | 1.75× |

If roll results disappear too quickly, set **Result display** to **1.00×** and leave the other speeds high. Attacks speed up only when the game allows fast-forwarding. Other animations playing at the same time may briefly speed up too. Online play synchronizes the settings. Frame rates and network delays can still affect timing.

**Alone in an online room?** Press F6, enable **Solo test** in the lower left and click **Apply & test**. When someone joins, the test ends and the mod waits for everyone to confirm.

**Still waiting for players?** Have everyone enter the map, look for `FTK Coop Tempo 1.2.0 loaded` in `BepInEx/LogOutput.log` and check that `Online = true` in `BepInEx/config/local.ftk.cooptempo.cfg`. The game runs at normal speed while waiting.

**To uninstall**, close the game and remove `BepInEx/plugins/FTKCoopTempo.dll`.

## Feedback and credits

This mod was made with AI assistance, including its code, interface and documentation. Thanks to everyone who playtests and shares feedback. Version 1.2.0 passed 61 offline checks. Live multiplayer testing is still pending. Try moving, rolling and fighting in a fresh game first.

Report problems on [GitHub Issues](https://github.com/Nalanxingde123/FTKCoopTempo/issues) or email <cranekele@gmail.com>. Please include your mod version, party size, role, panel status and steps to reproduce the problem. Remove player names, room details and personal paths from logs before sharing.
