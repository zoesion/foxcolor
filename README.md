# FoxColor

**给 Windows 笔记本的 True Color 替代品**：绿色单文件、免安装，9 档色彩模式一键切，每档还能单独调亮度 / 对比 / 伽马 / RGB / 色温。想要真色域，再接上 `msovideo_srgb`。

[下载](../../releases) · [截图](#截图) · [和类似工具的区别](#和类似工具的区别) · [English](#english)

![License](https://img.shields.io/badge/license-MIT-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4)
![Version](https://img.shields.io/badge/version-2.33-green)

## 为什么做这个

MSI 笔记本的 True Color 经常装不上：换驱动、重装系统、Windows 11 大版本更新后，要么打不开，要么模式不生效。而现成的开源工具各有各的偏科：

- **ColorControl** 很强，但要安装、要理解配置档和触发规则，普通用户上手劝退；
- **LightBulb** 只做抗蓝光；
- **novideo_srgb / msovideo_srgb** 只做色域钳制，没有“一键切模式”的界面；
- **Twinkle Tray / Monitorian** 只管亮度。

所以 FoxColor 只做一件事：**像 True Color 那样，一排模式按钮，点一下就切，每档各自调色，绿色便携。**

## 适合谁 / 不适合谁

| 适合 | 不适合 |
|---|---|
| MSI 笔记本 True Color 坏了、装不上的 | 需要硬件校色、3D LUT、HDR 调色的（用 DisplayCAL / dwm_lut） |
| 想快速在游戏 / 看片 / 办公 / 夜间之间切 gamma 和色温的 | 需要按程序自动切配置档的（用 ColorControl） |
| 不想装厂商全家桶、不想给管理员权限的 | 需要多显示器各自一套模式的（当前只跟主屏） |
| 想真 sRGB / P3 / Adobe 色域，又不想碰驱动设置的 | 只有核显且驱动不支持 LUT 的机器 |

## 截图

![面板](docs/panel.png)

![自定义调色](docs/panel-adj.png)

## 功能

- **9 档模式**：游戏玩家 / 抗蓝光 / sRGB / AdobeRGB / Display P3 / 文书处理 / 电影 / 自定义 / 原生
- **每档独立调色**：亮度、对比、伽马、红绿蓝、色温；切档时显示并记住各自的值
- **一键「恢复最佳设置」**：sRGB + 开钳制 + 清掉所有微调
- **色域钳制（可选）**：配合 [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases) 做真 sRGB / Display P3 / AdobeRGB 钳制；选 AdobeRGB / P3 时自动切 target
- **托盘常驻**：双击开面板，右键切模式；开机自启
- **自动重挂**：睡眠唤醒、解锁、显示设置变化、驱动重载后自动重新应用 LUT
- 中英文界面，`--lang en` 切换
- 单文件、便携、无需管理员

## 下载

到 [Releases](../../releases) 下载 `FoxColor.exe`，双击运行，没有安装程序。

想用色域钳制的话，再单独下载 [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases)（GPLv3，本项目不分发它），解压到任意目录，FoxColor 会自动找到。

## 运行要求

- Windows 10 / 11（x64）
- .NET Framework 4.x（系统自带）
- 不需要管理员；设置写 `%APPDATA%\FoxColor\` 和 HKCU
- 色域钳制依赖 `msovideo_srgb` 和你的显卡驱动，见它的说明

## 模式说明

| 模式 | 亮度 | 对比 | 伽马 | 色温 | 说明 |
|---|---|---|---|---|---|
| 游戏玩家 | 100 | 112 | 92 | 7000K | 提对比、压伽马，暗部更清楚 |
| 抗蓝光 | 93 | 95 | 105 | 5500K | 暖白点、降亮度，夜里舒服 |
| sRGB | 100 | 100 | 100 | 6500K | 标准，LUT 恒等 |
| AdobeRGB | 100 | 100 | 100 | 6500K | 色域模式，靠钳制切 target |
| Display P3 | 100 | 100 | 100 | 6500K | 色域模式，靠钳制切 target |
| 文书处理 | 102 | 96 | 97 | 6500K | 略提亮、降对比，看文字 |
| 电影 | 98 | 110 | 105 | 6800K | 暖、对比强 |
| 自定义 | 100 | 100 | 100 | 6500K | 从恒等开始自己调 |
| 原生 Native | 100 | 100 | 100 | 面板原生 | **LUT 恒等 + 关钳制**，相当于 True Color 的 Gamer：原生广色域/白点直出 |

滑块的值就是实际参数：亮度/对比 50–150，伽马 70–130，RGB 80–120，色温 4000–10000K。

## LUT 和色域是两回事

- **LUT（gamma ramp）**：能改伽马、色温、亮度、对比、单通道增益 —— 面板调色用的就是它。
- **色域**：sRGB / P3 / AdobeRGB 是色彩空间，LUT 改不了。要用 `msovideo_srgb` 的 ICC/MHC2 钳制；FoxColor 负责开/关，并按模式切 target。

自动切 target 的做法：在 `msovideo_srgb` 的 `config.xml` 里补齐三个 preset（sRGB / P3 / Adobe），切档时用 `-preset=N` 重启工具。只有真正跨色域才会重启，切换时屏幕会黑 1–2 秒，属正常。

> 提示：AdobeRGB / P3 只有支持色彩管理的软件才显示正确；游戏和多数程序按 sRGB 输出，用 P3/Adobe 反而偏艳。

## 颜色配置（ICC）/ 华硕 GameVisual

设置 → **颜色配置（ICC）**：

- **FoxColor（模式 + 钳制）**：默认，用 LUT 切模式、用 msovideo 做色域钳制
- **外部 ICC**：把 .icm/.icc 放进 %APPDATA%\FoxColor\icc\，程序会自动扫描；也会扫描华硕的 C:\ProgramData\ASUS\GameVisual\（GameVisual 的 FPS/Racing/Cinema 等模式就是一堆 ICC）

选中外部 ICC 后，FoxColor 会：

1. 停掉钳制工具（避免它和外部 ICC 抢显示配置）
2. 把 LUT 归恒等（避免和 ICC 叠加造成双重伽马）
3. 把该 ICC 设为显示器默认配置
4. 切回「FoxColor（模式 + 钳制）」时恢复原状

> 用途：把华硕 GameVisual 的 FPS/Racing 配置、或别人给的校色文件直接套到这块屏上，和 FoxColor 自己的模式对比着用。

## 和类似工具的区别

| | FoxColor | MSI True Color | ColorControl | LightBulb | novideo_srgb |
|---|---|---|---|---|---|
| 免安装、单文件 | ✅ | ❌ 预装 | ❌ 安装 | ❌ 安装 | ✅ |
| 一键切模式 | ✅ 8 档 | ✅ 7 档 | ⚠️ 配置档/触发 | ❌ | ❌ |
| 每档独立调色 | ✅ | ⚠️ 部分 | ✅ | ❌ 仅色温 | ❌ |
| 真色域钳制 | ✅ 需 msovideo | ✅ | ❌ | ❌ | ✅ |
| 中文界面 | ✅ | ✅ | ❌ | ⚠️ 多语言 | ❌ |
| 按程序自动切 | ❌ | ❌ | ✅ | ❌ | ❌ |

## 命令行

```
FoxColor.exe                 启动（托盘）
FoxColor.exe -minimize       启动并隐藏面板
FoxColor.exe --diag          输出诊断信息
FoxColor.exe --about         打开关于窗口
FoxColor.exe --lang zh|en    切换语言
FoxColor.exe --set-mode <id> 预设下次启动的模式
FoxColor.exe --autostart on|off
FoxColor.exe --clamp status|on|off
FoxColor.exe --capture-ramp <csv>   导出当前 LUT（对比 True Color 用）
FoxColor.exe --ramp-info <csv>      分析 LUT 的亮度/伽马/增益
FoxColor.exe --dump-mode-ramp <mode> <csv>  导出某模式的目标 LUT（不写入）
FoxColor.exe --panel-test / --adj-test / --target-test    自检
```

## 从源码构建

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe `
  /win32manifest:app.manifest /win32icon:foxcolor.ico /resource:foxcolor.ico,foxcolor.ico `
  /out:FoxColor.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

或直接运行 `build.ps1`。

## 常见问题

**切换模式时屏幕黑一下？** 只有在 sRGB ↔ AdobeRGB ↔ Display P3 之间切时会重启钳制工具换 target，是它重建 ICC profile，1–2 秒。其他档是瞬切。

**抗蓝光偏暖？** 5500K 白点，正常。

**卸载？** 删掉 exe，托盘菜单关掉「开机自启」即可。没有安装程序，不写系统目录。

**隐藏钳制工具的托盘图标没立刻生效？** Windows 11 的托盘图标可见性由 explorer 管理：设置写入后，重启资源管理器或下次登录会完全生效；钳制工具下次重启时也会按新设置重新添加图标。

**MSI True Color 点模式没反应？** 常见原因是面板型号和 True Color 自带的数据对不上。例如 GE76 12UHS 原厂 QHD 240Hz 是 BOE09F9（NE173QHM-NZ1），如果换成了 BOE0A69（NE173QHM-NZ2，ROG/雷蛇同款），True Color 找不到对应 LUT 就会无响应。重装同版本也没用，除非 MSI 的包里带你这块屏的数据。

**改了 LUT 会不会伤屏？** 只是显示输出校正，不改硬件；重启/注销后系统会恢复。

## 许可

MIT（见 LICENSE）。`msovideo_srgb` 是独立的 GPLv3 项目，本项目只调用它，不包含其代码。

---

## English

A portable True Color alternative for Windows laptops: a tray app with 8 color modes, per-mode brightness / contrast / gamma / RGB / temperature, and optional real gamut clamp (sRGB / Display P3 / AdobeRGB) through [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases).

- Single-file exe, no installer, no admin
- Re-applies the LUT after sleep / unlock / display changes
- Chinese + English UI
- MIT licensed

Download `FoxColor.exe` from Releases and run it.

| | FoxColor | MSI True Color | ColorControl | LightBulb | novideo_srgb |
|---|---|---|---|---|---|
| Portable, single exe | ✅ | ❌ | ❌ | ❌ | ✅ |
| One-click modes | ✅ 8 | ✅ 7 | ⚠️ profiles | ❌ | ❌ |
| Per-mode tuning | ✅ | ⚠️ partial | ✅ | ❌ temp only | ❌ |
| Real gamut clamp | ✅ via msovideo | ✅ | ❌ | ❌ | ✅ |






