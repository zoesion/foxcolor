# FoxColor

Windows 托盘色彩模式工具，给 MSI True Color 装不上、或者不好用的机器用。
单文件 C#（WinForms），无控制台、无安装程序，双击即用。

> 与 MSI 无关，只是参考了 True Color 的模式划分。使用风险自负。

![面板](docs/panel.png)

![自定义调色](docs/panel-adj.png)

## 功能

- **8 档模式**：游戏玩家 / 抗蓝光 / sRGB / AdobeRGB / Display P3 / 文书处理 / 电影 / 自定义
- **每档独立调色**：亮度、对比、伽马、红绿蓝、色温，切档时显示并记住各自的值
- **一键「恢复最佳设置」**：sRGB + 开钳制 + 清掉所有微调
- **色域钳制（可选）**：配合 [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases) 做真 sRGB / Display P3 / AdobeRGB 钳制；选 AdobeRGB/P3 时自动切 target
- **托盘常驻**：双击开面板，右键切模式；支持开机自启
- **自动重挂**：睡眠唤醒、解锁、显示设置变化、驱动重载后自动重新应用 LUT
- 中英文界面，`--lang en` 切换
- 单文件、便携、无需管理员

## 下载

到 [Releases](../../releases) 下载 `FoxColor.exe`（绿色版，双击运行，没有安装程序）。

想用色域钳制的话，再单独下载 `msovideo_srgb`（GPLv3，本项目不分发它），装到任意目录，FoxColor 会自动找到。

## 运行要求

- Windows 10 / 11（x64）
- .NET Framework 4.x（系统自带）
- 不需要管理员权限；所有设置写在 `%APPDATA%\FoxColor\` 和 HKCU
- 色域钳制需要独显直连或核显输出均可，但 `msovideo_srgb` 本身对驱动有要求，见它的说明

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

滑块的「值」就是实际参数：亮度/对比 50–150，伽马 70–130，RGB 80–120，色温 4000–10000K。

## LUT 和色域是两回事

- **LUT（gamma ramp）**：能改伽马、色温、亮度、对比、单通道增益 —— 面板的调色就是它。
- **色域**：sRGB / P3 / AdobeRGB 是色彩空间，LUT 改不了。要用 `msovideo_srgb` 的 ICC/MHC2 钳制，FoxColor 负责开/关和按模式切 target。

自动切 target 的做法：在 `msovideo_srgb` 的 `config.xml` 里补三个 preset（sRGB / P3 / Adobe），切档时用 `-preset=N` 重启工具。只有真正跨色域才会重启，切换时屏幕会黑 1–2 秒，属正常。

> 提示：AdobeRGB / P3 只有支持色彩管理的软件才显示正确；游戏和多数程序按 sRGB 输出，用 P3/Adobe 反而偏艳。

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
FoxColor.exe --panel-test / --adj-test / --target-test    自检
```

## 从源码构建

```powershell
# 需要 Windows 自带的 .NET Framework 4.x 编译器
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe `
  /win32manifest:app.manifest /win32icon:foxcolor.ico /resource:foxcolor.ico,foxcolor.ico `
  /out:FoxColor.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

或直接运行 `build.ps1`。

## 常见问题

**切换模式时屏幕黑一下？** 只有在 sRGB ↔ AdobeRGB ↔ Display P3 之间切时会重启钳制工具换 target，是它重建 ICC profile，1–2 秒。其他档是瞬切。

**抗蓝光偏暖？** 5500K 白点，正常。

**卸载？** 删掉 exe，托盘菜单关掉「开机自启」即可。没有安装程序，不写系统目录。

**改了 LUT 会不会伤屏？** 只是显示输出校正，不改硬件；重启/注销后系统会恢复。

## 许可

MIT（见 LICENSE）。`msovideo_srgb` 是独立的 GPLv3 项目，本项目只调用它，不包含其代码。

---

## English

FoxColor is a tiny tray-based color mode switcher for Windows, inspired by MSI True Color's modes. Single-file C# WinForms, no installer, portable.

- 8 modes with per-mode brightness / contrast / gamma / RGB / temperature
- Optional real gamut clamp (sRGB / Display P3 / AdobeRGB) via [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases)
- Tray, autostart, re-applies LUT after sleep/unlock/display changes
- No admin required; settings in `%APPDATA%\FoxColor\`

Download `FoxColor.exe` from Releases and run it. MIT licensed.
