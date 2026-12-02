# Changelog

版本规则：每次发版 **+0.01**（2.10 → 2.11 → 2.12 …）。

## 2.13 — 2026-12-02

- 新增「关于 FoxColor / About FoxColor」菜单：说明这是什么（替代 MSI True Color 的托盘调色工具）、为什么做（BOE NE173QHM-NZ2 广色域 + True Color 不认）、怎么调（LUT + msovideo_srgb MHC2）、能做什么、做不到什么、文件位置
- 新增 `--about` 命令行，输出同一份说明（中英文随语言设置）
- 说明窗口用只读文本框，可选中复制，不阻塞托盘
## 2.12 — 2026-12-02

- 新增语言设置：菜单「语言 / Language」中文 / English，立即生效，写入 config.txt 的 lang
- 新增命令行 `--lang zh|en`
- 菜单文案全部双语化（模式名、ICC、钳制、自启、重刷、退出）；tooltip 随语言切换
## 2.11 — 2026-12-02

- 版本号改为两段式，按 +0.01 递增
- 新增**钳制工具守护**：每 60 秒检查 msovideo_srgb，没运行就自动拉起（60 秒内不重复尝试，防崩溃循环）
- 托盘 tooltip 和菜单首行显示版本号（`FoxColor V2.11`）
- 仓库同步到 Gitea，附 release 附件 FoxColor.exe

## 2.10 — 2026-12-02（原 V2.1.0）

- 单实例互斥、UI 异常兜底、DPI 感知 manifest、菜单 Opening 重建
- msovideo_srgb 检测/启动/停止/随 FoxColor 启动（MHC2 钳制）
- 新增电影、办公两档模式（共 8 档）
- 钳制正确性验证：与 MSI `TrueColor_sRGB_6500.icm` 对比，原色一致、TRC 差 0.001%、白点 Δxy 0.0003


