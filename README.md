# FoxColor

**给 Windows 笔记本的 True Color 替代品**：绿色单文件、免安装，9 档色彩模式一键切，每档独立调亮度 / 对比 / 伽马 / RGB / 色温；**内置 FoxClamp 真色域钳制**（sRGB / Display P3 / AdobeRGB），不再依赖第三方工具。

[下载](../../releases) · [截图](#截图) · [和类似工具的区别](#和类似工具的区别) · [English](README.en.md)

![License](https://img.shields.io/badge/license-MIT-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4)
![Version](https://img.shields.io/badge/version-3.12-green)

## English

**FoxColor** is a portable **True Color alternative for Windows laptops** — an **MSI True Color replacement** that keeps working when the vendor app is broken or missing.

- **9 color modes** with per-mode brightness, contrast, gamma, RGB gains and color temperature
- **Built-in FoxClamp gamut clamp** (sRGB / Display P3 / AdobeRGB) via ICC profiles with MHC2 tags generated from the panel's EDID — no msovideo_srgb required
- **Gamma ramp / LUT** control, HDR detection, auto-update, global hotkeys, tray resident
- **Single-file exe, no install, no admin rights**; Chinese and English UI; MIT licensed

Keywords: MSI True Color alternative, True Color replacement, color management, ICC profile, gamma ramp, gamut clamp, sRGB, Display P3, AdobeRGB, color temperature, laptop display, Windows 11, portable, tray app.

[Full English README →](README.en.md)

## 为什么做这个

MSI 笔记本的 True Color 经常装不上：换驱动、重装系统、Windows 11 大版本更新后，要么打不开，要么模式不生效（面板型号对不上时点了完全没反应）。现成的开源工具又各有偏科：

- **ColorControl** 很强，但要安装、要理解配置档和触发规则；
- **LightBulb** 只做抗蓝光；
- **novideo_srgb / msovideo_srgb** 只做色域钳制，没有模式界面；
- **Twinkle Tray / Monitorian** 只管亮度。

所以 FoxColor 做三件事：**一排模式按钮、每档独立调色、内置色域钳制**，绿色便携。

## 内置钳制（FoxClamp）

v3.0 起不再需要安装 msovideo_srgb：

1. 读显示器 EDID 的原生原色，白点按 D65；
2. 算「目标色域 → 面板原生」的 3×3 矩阵；
3. 自己生成 ICC v4 profile（rXYZ/gXYZ/bXYZ、TRC、chad、wtpt、lumi、MHC2）；
4. 安装并关联给当前显示器，Windows 在合成时做色域变换。

和 msovideo_srgb 生成的 profile 对比：原色/白点/TRC 误差 ≤ 0.0002，MHC2 矩阵误差约 1%（msovideo 默认还有一层迭代优化，视觉上基本无差）。

设置 → **钳制引擎** 可切换：

| 引擎 | 说明 |
|---|---|
| **FoxClamp（内置）** | 默认。无外部进程、无托盘图标，切 target 约 0.3–0.5 秒 |
| msovideo（外部） | 保留兼容；需要单独安装 msovideo_srgb |
| 关闭钳制 | 不做色域限制 |

## 适合谁 / 不适合谁

| 适合 | 不适合 |
|---|---|
| MSI 笔记本 True Color 坏了、装不上的 | 需要硬件校色、3D LUT、HDR 调色的（用 DisplayCAL / dwm_lut） |
| 想快速在游戏 / 看片 / 办公 / 夜间之间切 gamma 和色温的 | 需要按程序自动切配置档的（用 ColorControl） |
| 不想装厂商全家桶、不想给管理员权限的 | 需要多显示器各自一套模式的（当前只跟主屏） |
| 想要真 sRGB / P3 / Adobe 色域，又不想折腾驱动的 | 只有核显且驱动不支持 ICC/MHC2 的机器 |

## 截图

![面板](docs/panel.png)

![自定义调色](docs/panel-adj.png)

## 功能

- **9 档模式**：游戏玩家 / 抗蓝光 / sRGB / AdobeRGB / Display P3 / 文书处理 / 电影 / 自定义 / 原生
- **每档独立调色**：亮度、对比、伽马、红绿蓝、色温；切档时显示并记住各自的值
- **内置 FoxClamp 钳制**：sRGB / Display P3 / AdobeRGB，随模式自动切 target
- **原生模式**：LUT 恒等 + 关钳制，面板原生广色域直出（对应 True Color 的 Gamer）
- **一键「恢复最佳设置」**：sRGB + 开钳制 + 清掉所有微调
- **托盘常驻**：双击开面板，右键切模式；开机自启
- **自动重挂**：睡眠唤醒、解锁、显示设置变化、驱动重载后自动重新应用 LUT
- **设置 → 模式说明**：应用内列出 9 档参数和对应的 True Color 模式
- **更新体验**：下载进度/取消、跳过此版本、记得窗口位置
- **全局快捷键**：Ctrl+Alt+1..9 直接切 9 个模式（设置里可关）
- **钳制兜底**：内置 FoxClamp 失败时自动回退 msovideo，并托盘提示
- **HDR 检测**：HDR 开启时底部橙色提示 LUT 不生效，避免以为模式坏了
- **自动更新**：帮助 → 检查更新；启动时每天静默检查，发现新版本只在右上角显示琥珀色圆角标签（不弹窗），点它即可下载替换并重启；下载后校验 SHA-256，目录不可写时自动打开下载页
- **支持开发者**：内置赞赏码页面，完全自愿，不影响功能
- 中英文界面，`--lang en` 切换
- 单文件、便携、无需管理员

## 下载

到 [Releases](../../releases) 下载 `FoxColor.exe`，双击运行，没有安装程序。

内置钳制不需要额外软件。想用外部引擎（兼容模式）再装 [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases)。

## 运行要求

- Windows 10 / 11（x64）
- .NET Framework 4.x（系统自带）
- 不需要管理员；设置写 `%APPDATA%\FoxColor\` 和 HKCU
- 内置钳制需要显示器 EDID 带原色信息（绝大多数笔记本屏都有）；没有时退回 DCI-P3 近似

## 模式说明

| 模式 | 亮度 | 对比 | 伽马 | 色温 | 说明 |
|---|---|---|---|---|---|
| 游戏玩家 | 100 | 112 | 92 | 7000K | 提对比、压伽马，暗部更清楚 |
| 抗蓝光 | 93 | 95 | 105 | 5500K | 暖白点、降亮度，夜里舒服 |
| sRGB | 100 | 100 | 100 | 6500K | 标准，LUT 恒等 |
| AdobeRGB | 100 | 100 | 100 | 6500K | 色域模式，钳制切 Adobe target |
| Display P3 | 100 | 100 | 100 | 6500K | 色域模式，钳制切 P3 target |
| 文书处理 | 102 | 96 | 97 | 6500K | 略提亮、降对比，看文字 |
| 电影 | 98 | 110 | 105 | 6800K | 暖、对比强 |
| 自定义 | 100 | 100 | 100 | 6500K | 从恒等开始自己调 |
| 原生 Native | 100 | 100 | 100 | 面板原生 | LUT 恒等 + 关钳制，原生广色域直出 |

滑块的值就是实际参数：亮度/对比 50–150，伽马 70–130，RGB 80–120，色温 4000–10000K。

不确定用哪个模式/色域？看 [docs/modes-guide.md](docs/modes-guide.md)。

## LUT 和色域是两回事

- **LUT（gamma ramp）**：改伽马、色温、亮度、对比、单通道增益 —— 面板调色用的就是它。
- **色域**：sRGB / P3 / AdobeRGB 是色彩空间，LUT 改不了。FoxColor 内置的 FoxClamp 用 ICC + MHC2 做真正的色域变换。

> 提示：AdobeRGB / P3 只有支持色彩管理的软件才显示正确；游戏和多数程序按 sRGB 输出，用 P3/Adobe 反而偏艳。

## 命令行

```
FoxColor.exe                 启动（托盘）
FoxColor.exe -minimize       启动并隐藏面板
FoxColor.exe --diag          输出诊断信息
FoxColor.exe --lang zh|en    切换语言
FoxColor.exe --set-mode <id> 预设下次启动的模式
FoxColor.exe --engine msovideo|foxclamp|off   切换钳制引擎
FoxColor.exe --clamp status|on|off
FoxColor.exe --autostart on|off
FoxColor.exe --capture-ramp <csv>   导出当前 LUT
FoxColor.exe --ramp-info <csv>      分析 LUT
FoxColor.exe --dump-mode-ramp <mode> <csv>  导出某模式目标 LUT
FoxColor.exe --check-update   检查更新并输出结果
FoxColor.exe --clamp-gen <target> <csv>     生成 FoxClamp profile（调试卷）
```

## 从源码构建

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe `
  /win32manifest:app.manifest /win32icon:foxcolor.ico /resource:foxcolor.ico,foxcolor.ico `
  /out:FoxColor.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

或直接运行 `build.ps1`。

## 常见问题

**切换 sRGB / P3 / Adobe 会黑屏吗？** v3.0 不会：只换 ICC 关联，约 0.3–0.5 秒，不重启任何东西（外部 msovideo 引擎仍会重启工具）。

**还需要装 msovideo 吗？** 不需要。内置 FoxClamp 已经能做 sRGB/P3/Adobe 钳制；msovideo 只是兼容选项。

**抗蓝光偏暖？** 5500K 白点，正常。

**卸载？** 删掉 exe，托盘菜单关掉「开机自启」即可。没有安装程序，不写系统目录。

**MSI True Color 点模式没反应？** 常见原因是面板型号和 True Color 自带的数据对不上。例如 GE76 12UHS 原厂 QHD 240Hz 是 `BOE09F9`（NE173QHM-NZ1），如果换成了 `BOE0A69`（NE173QHM-NZ2），True Color 找不到对应 LUT 就会无响应。

## 和类似工具的区别

| | FoxColor | MSI True Color | ColorControl | LightBulb | novideo_srgb |
|---|---|---|---|---|---|
| 免安装、单文件 | ✅ | ❌ 预装 | ❌ 安装 | ❌ 安装 | ✅ |
| 一键切模式 | ✅ 9 档 | ✅ 7 档 | ⚠️ 配置档/触发 | ❌ | ❌ |
| 每档独立调色 | ✅ | ⚠️ 部分 | ✅ | ❌ 仅色温 | ❌ |
| 真色域钳制 | ✅ **内置** | ✅ | ❌ | ❌ | ✅ |
| 中文界面 | ✅ | ✅ | ❌ | ⚠️ 多语言 | ❌ |

## 路线图

- **多显示器支持**（暂缓）：每块屏独立的模式、调色和钳制 target。评估后暂不实现，设计和测试计划保留在 [docs/multimon-plan.md](docs/multimon-plan.md)。
- **矩阵优化**（已评估，不做）：和 msovideo 的 OptimizeMatrix 差异 <0.86 ΔE，低于人眼阈值；评估方法和结论见 [docs/matrix-optimization.md](docs/matrix-optimization.md)。

## 许可

MIT（见 LICENSE）。不再包含或依赖 msovideo_srgb 的代码；外部引擎仅作为可选兼容项调用。

---

## English

A portable True Color alternative for Windows laptops: 9 color modes with per-mode brightness / contrast / gamma / RGB / temperature, plus a built-in FoxClamp gamut clamp (sRGB / Display P3 / AdobeRGB) that generates ICC profiles from EDID — no third-party tool required.

- Single-file exe, no installer, no admin
- Built-in MHC2 profile generation, ~0.3–0.5 s target switching
- Re-applies the LUT after sleep / unlock / display changes
- Chinese + English UI, MIT licensed

Download `FoxColor.exe` from Releases and run it.






















