# Changelog

版本规则：每次发版 **+0.01**（2.10 → 2.11 → 2.12 …）。

## 2.18 — 2026-12-02

- 关于里的显示屏说明改成通俗版「怎么知道我的屏要不要钳」：
  看参数页色域（100% sRGB 不用折腾；DCI-P3/AdobeRGB/>100% sRGB 值得钳；OLED 基本都广色域）
  型号不用对号入座，LUT 任何屏都能用，钳制看 GPU/OS
  常见系列参考：BOE NE173QHM/NE156QHM、AUO B173ZAN/B156ZAN、三星 OLED
## 2.17 — 2026-12-02

- 面板磁贴重做成自绘控件：圆角、悬停上浮 3px、投影、边框渐亮，按下有回弹
- 关于新增「支持的显示屏」：LUT 不挑面板；钳制需 GTX 10xx+/RX 400+/Intel 10 代+、Win10 2004+；已验证 BOE NE173QHM-NZ2；同系列 NE156QHM/NE173QHM、MSI GE76/GP76 可参考；型号不写死
- 关于里的档位数从 8 档修正为 7 档
- `--panel-shot` 支持悬停态预览
## 2.16 — 2026-12-02

- 修复：面板点其它档位时，蓝色选中框不动（ApplyMode 漏调 UpdateTiles）
- --panel-test 增加高亮跟随断言（切 movie 再切回 sRGB，校验高亮唯一）
## 2.15 — 2026-12-02

- 面板按系统 DPI 缩放（本机 150%，磁贴/按钮/文字不再截断）
- 调整磁贴内边距，中文标签完整显示
- 面板截图与图标预览入库：docs/panel.png、docs/icon.png
## 2.14 — 2026-12-02

- 7 档模式对标 MSI True Color：游戏玩家 / 抗蓝光 / sRGB / AdobeRGB / Display P3 / 文书处理 / 电影
- 新增面板窗口：7 个图标磁贴 + 开机自启 / 钳制随启 / 语言 / 重刷 / 颜色管理 / 钳制设置 / 关于
- 双击托盘图标打开面板；托盘菜单加「打开面板…」
- 新图标：红黄蓝三色科技狐狸头，7 个尺寸，内嵌 exe，托盘与窗口共用
- 新增 --panel-test 无头验证面板构建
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







