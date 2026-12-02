# FoxColor

Windows 托盘色彩工具，对标 MSI True Color 的主要模式。
单文件 C#（WinForms），无控制台，托盘常驻；带一个和 True Color 类似的面板窗口。

- 版本：V2.29（2026-12-02）
- 版本规则：每次发版 +0.01（2.13 → 2.14 → 2.15 …）
- 运行目录：`D:\AI\tools\foxcolor`
- 配置/日志：`%APPDATA%\FoxColor\`
- 面板：BOE NE173QHM-NZ2（EDID 0x0A69，17.1"，2560×1440 240Hz）
- 显卡/驱动：RTX 3080 Ti Laptop / 621.14
- 图标：红黄蓝三色科技狐狸头（`foxcolor.ico`，内嵌 exe）

## 面板（双击托盘图标打开）

菜单栏：模式 / 钳制 / 设置 / 帮助。8 个磁贴（含「自定义」），下方是当前模式的设置页，切模式时标题/数值跟着换。

![panel](docs/panel.png)

展开自定义调色：

![custom](docs/panel-adj.png)

```
FoxColor V2.14                                    BOE NE173QHM-NZ2 · 2560×1440 240Hz
┌────────┬────────┬────────┬──────────┬──────────┬──────────┬────────┐
│ 游戏玩家 │ 抗蓝光  │  sRGB  │ AdobeRGB │ Display P3│ 文书处理  │  电影   │
└────────┴────────┴────────┴──────────┴──────────┴──────────┴────────┘
☑ 开机自启   ☑ 真色域钳制   ☑ 随 FoxColor 启动钳制   语言：中文
[自定义调色] [恢复最佳设置] [重刷 LUT] [颜色管理]
```

点磁贴即切换，当前档高亮；鼠标悬停有上浮 + 阴影 + 边框渐亮动效；托盘菜单里也有同样 7 档。

## 图标

![icon](docs/icon.png)

红黄蓝三色科技狐狸头，7 个尺寸内嵌 exe，托盘 / 窗口 / 任务栏共用。

## 7 档模式

| 模式 | gamma | 色温 | 亮度 | 对比 | 说明 |
|---|---|---|---|---|---|
| 游戏玩家 Gamer | 0.92 | 7000K | 1.00 | 1.12 | 提亮中间调、加对比 |
| 抗蓝光 Anti-Blue | 1.05 | 5500K | 0.93 | 0.95 | 暖、暗、低压眼 |
| sRGB | 1.00 | 6500K | 1.00 | 1.00 | 恒等；配合钳制工具钳到 sRGB |
| AdobeRGB | 1.00 | 6500K | 1.00 | 1.00 | 原生广色域；真 Adobe 需钳制工具换 target |
| Display P3 | 1.00 | 6500K | 1.00 | 1.00 | 原生广色域；真 P3 需钳制工具换 target |
| 文书处理 Office | 0.97 | 6500K | 1.02 | 0.96 | 亮、平、适合读字 |
| 电影 Movie | 1.05 | 6800K | 0.98 | 1.10 | 暖、对比强 |
| 自定义 Custom | 1.00 | 6500K | 1.00 | 1.00 | 从零自己调 |

另有「恢复默认（清 LUT）」和「自定义」（从恒等开始自己调）。

### 各模式默认参数（设置页里显示的就是这些）

| 模式 | 亮度 | 对比 | 伽玛 | 色温 | RGB |
|---|---|---|---|---|---|
| 游戏玩家 | 100 | 112 | 92 | 7000K | 100/100/100 |
| 抗蓝光 | 93 | 95 | 105 | 5500K | 100/100/100 |
| sRGB | 100 | 100 | 100 | 6500K | 100/100/100 |
| AdobeRGB | 100 | 100 | 100 | 6500K | 100/100/100 |
| Display P3 | 100 | 100 | 100 | 6500K | 100/100/100 |
| 文书处理 | 102 | 96 | 97 | 6500K | 100/100/100 |
| 电影 | 98 | 110 | 105 | 6800K | 100/100/100 |
| 自定义 | 100 | 100 | 100 | 6500K | 100/100/100 |

滑块范围：亮度/对比 50–150，伽马 70–130，RGB 80–120，色温 4000–10000K。改动按模式存 config.txt。

## 其他功能

| 项 | 说明 |
|---|---|
| 面板识别 | EDID 读型号/分辨率/刷新率，显示在托盘 tooltip 和面板 |
| 开机自启 | HKCU\...\Run，`-minimize` |
| 钳制开关 | 面板/菜单开关；不用进 msovideo 界面 |
| 自动色域 | 自动补 sRGB/P3/Adobe 三个 preset；选 AdobeRGB/P3 时自动切 target |
| 恢复出厂设置 | sRGB 钳制 + 所有模式回默认参数 |
| 自定义调色 | 每个模式一页，显示该模式真实参数（亮度/对比/伽马/RGB/色温），可改；恢复本模式默认 |
| 恢复最佳设置 | sRGB + 开钳制 + 清掉所有微调 |
| 掉 LUT 重刷 | 3 秒看门狗 + 唤醒/解锁/显示变化事件 |
| 钳制守护 | 每 60 秒检查 msovideo_srgb，没运行就拉起 |
| 语言 | 中文 / English，立即生效并记住 |
| 关于 | 用途说明、LUT+钳制原理、能力与限制、**怎么判断我的屏要不要钳**、**游戏里要注意** |
| ICC | 显示当前配置 + 打开 Windows 颜色管理 |

## 编译

```powershell
.\build.ps1
# 或手动：
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ `
  /win32manifest:app.manifest /win32icon:foxcolor.ico `
  /resource:foxcolor.ico,foxcolor.ico /out:FoxColor.exe `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

## 命令行

```
FoxColor.exe                      托盘常驻
FoxColor.exe -minimize            同上（自启用）
FoxColor.exe --diag               自检，写 diag.txt
FoxColor.exe --panel-test         无头验证面板构建
FoxColor.exe --panel-shot <png>   面板截图
FoxColor.exe --panel-shot-adj <png>  展开调色面板截图
FoxColor.exe --adj-test           验证自定义调色应用/持久化
FoxColor.exe --menu-test          无头验证菜单并导出全文
FoxColor.exe --about              打印「关于」全文
FoxColor.exe --autostart on|off   开机自启
FoxColor.exe --clamp status|on|off  钳制开关（off 会恢复 sRGB 关联）
FoxColor.exe --clamp-auto on|off  随 FoxColor 启动钳制工具
FoxColor.exe --preset <id>        钳制工具 preset（none 清空）
FoxColor.exe --lang zh|en         切换界面语言
FoxColor.exe --set-mode <id>      预设下次启动的模式
```

## 目录

```
FoxColor.cs     源码（单文件，~2100 行）
app.manifest    DPI 感知清单
foxcolor.ico    图标（7 个尺寸，内嵌 exe）
build.ps1       编译脚本
CHANGELOG.md    版本记录
docs/           设计与验证记录
```

## 钳制与验证

- 钳制工具：msovideo_srgb 2.0.4（`D:\AI\tools\msovideo_srgb`），走 MHC2。
- 当前系统 ICC：`[SDR] BOE0A69#5&33c114f2&b&UID4355.icm`。
- 与 MSI `TrueColor_sRGB_6500.icm` 对比：原色完全一致、TRC 差 0.001%、白点 Δxy 0.0003。
- 详见 [docs/foxcolor-clamp-verify-20261202.md](docs/foxcolor-clamp-verify-20261202.md)。

## 已知限制

1. LUT 只调 gamma/色温/亮度/对比，改不了色域；AdobeRGB / Display P3 的真色域要在 msovideo_srgb 里换 target。
2. HDR 开启时 Windows 会忽略 LUT。
3. 只对主显示器生效。
4. ICC 自动关联未实现，用 Windows 颜色管理手动管。
5. 真钳制依赖第三方 GPLv3 程序，独立进程调用，本仓库不含其代码。















