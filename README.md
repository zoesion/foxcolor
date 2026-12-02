# FoxColor

Windows 托盘色彩工具，替代 MSI True Color 的主要模式。
单文件 C#（WinForms），无控制台，开机自启，托盘常驻。

- 版本：V2.13（2026-12-02）
- 版本规则：每次发版 +0.01（2.10 → 2.11 → 2.12 …）
- 运行目录：`D:\AI\tools\foxcolor`
- 配置/日志：`%APPDATA%\FoxColor\`
- 面板：BOE NE173QHM-NZ2（EDID 0x0A69，17.1"，2560×1440 240Hz）
- 显卡/驱动：RTX 3080 Ti Laptop / 621.14

## 功能

| 菜单 | 说明 |
|---|---|
| 面板/显卡/ICC 行 | 只读状态，EDID + GetICMProfile 实时读取 |
| 8 档模式 | sRGB、广色域（原生）、暖色 6500K、冷色 9300K、护眼、游戏、电影、办公 |
| 恢复默认 | 清 LUT，回到恒等 |
| 校色配置（ICC） | 当前配置 + 已装列表 + 打开 Windows 颜色管理 |
| sRGB 真钳制 | 检测/启动/停止 msovideo_srgb（MHC2），可随 FoxColor 启动 |
| 开机自启 | HKCU\...\Run，`-minimize` |
| 钳制守护 | 每 60 秒检查 msovideo_srgb，没运行就拉起 |
| 语言 / Language | 中文 / English，立即生效并记住 |
| 关于 FoxColor | 用途说明：替代 MSI True Color、LUT+钳制原理、能力与限制 |
| 重刷 LUT | 手动重设，显示累计重刷次数 |

后台：3 秒看门狗回读 gamma ramp，被重置就重刷；监听唤醒、解锁、显示设置变化。

## 模式参数

| 模式 | gamma | 色温 | 亮度 | 对比 |
|---|---|---|---|---|
| sRGB | 1.00 | 6500K | 1.00 | 1.00 |
| 广色域（原生） | 1.00 | — | 1.00 | 1.00（恒等） |
| 暖色 6500K | 1.00 | 6000K | 0.99 | 1.00 |
| 冷色 9300K | 1.00 | 9300K | 1.00 | 1.02 |
| 护眼 | 1.05 | 5500K | 0.93 | 0.95 |
| 游戏 | 0.92 | 7000K | 1.00 | 1.12 |
| 电影 | 1.05 | 6800K | 0.98 | 1.10 |
| 办公 | 0.97 | 6500K | 1.02 | 0.96 |

LUT 只能调 gamma/色温/亮度/对比；色域钳制靠 msovideo_srgb（MHC2）。

## 编译

```powershell
.\build.ps1
# 或手动：
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ `
  /win32manifest:app.manifest /out:FoxColor.exe `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

## 命令行

```
FoxColor.exe                      托盘常驻
FoxColor.exe -minimize            同上（自启用）
FoxColor.exe --diag               自检，打印并写 diag.txt
FoxColor.exe --menu-test          无头验证菜单构建
FoxColor.exe --autostart on|off   开机自启
FoxColor.exe --clamp status|on|off  钳制工具检测/启动/停止
FoxColor.exe --clamp-auto on|off  随 FoxColor 启动钳制工具
FoxColor.exe --preset <id>        钳制工具 preset（none 清空）
FoxColor.exe --lang zh|en         切换界面语言
FoxColor.exe --about              打印「关于」全文
```

## 目录

```
FoxColor.cs     源码（单文件，~1600 行）
CHANGELOG.md    版本记录
app.manifest    DPI 感知清单
build.ps1       编译脚本
docs/           设计与验证记录
```

## 钳制与验证

- 钳制工具：msovideo_srgb 2.0.4（`D:\AI\tools\msovideo_srgb`），走 MHC2，不改 NVAPI 老接口。
- 当前系统 ICC：`[SDR] BOE0A69#5&33c114f2&b&UID4355.icm`（msovideo 生成，含 MHC2 标签）。
- 与 MSI 自带 `TrueColor_sRGB_6500.icm` 对比：原色完全一致、TRC 差 0.001%、白点 Δxy 0.0003。
- 详见 [docs/foxcolor-clamp-verify-20261202.md](docs/foxcolor-clamp-verify-20261202.md)。

## 已知限制

1. 只对主显示器生效；HDR 开启时系统忽略 LUT。
2. ICC 自动关联未实现（本机 WCS 接口返回成功但不改变默认配置），改用 colorcpl.exe 手动管理。
3. 真钳制依赖第三方 GPLv3 程序，独立进程调用，本仓库不含其代码。




