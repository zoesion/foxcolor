# 矩阵优化评估（为什么 FoxClamp 不做 OptimizeMatrix）

FoxClamp 的 MHC2 矩阵是**线性光下的纯数学解**：`目标色域 → 面板原生`。msovideo_srgb 默认还会跑一个迭代优化器（`OptimizeMatrix`，最多 10000 次），修正「矩阵在非线性空间被应用」带来的偏差。两者的矩阵系数最大差约 0.012。

这份文档记录：**要不要补这个优化、我们评估了什么、为什么最终没做。**

## 1. 评估方法

- 取两套矩阵：FoxClamp 生成的 `gen-srgb.icm`、msovideo 生成的 `target1.icm`（同一块 BOE0A69 面板）；
- 面板原生原色用 EDID（R 0.6797/0.3203，G 0.2617/0.6885，B 0.1504/0.0586，白点强制 D65）；
- 目标 sRGB 矩阵按标准原色 / D65；
- 对 60 个颜色（灰阶 10 级、RGB/CMY 各级、肤色、橙色、天空、暗色）：
  1. 输入编码值 → sRGB EOTF 线性化；
  2. 分别乘两套矩阵 → clip → 面板矩阵 → XYZ；
  3. 转 Lab，算两套结果之间的 ΔE00。
- 说明：绝对 ΔE（相对目标）受「负系数裁剪」影响，只用于相对比较；raw vs optimized 的差值在同一模型下可信。

## 2. 结果

| 颜色 | ΔE00（raw vs 优化） |
|---|---|
| 灰阶 10%–100% | 0.00–0.03 |
| 红色 100% | 0.25 |
| 绿色 100% | 0.50 |
| 蓝色 100% | 0.59 |
| 橙色 100% | **0.86（最大）** |
| 肤色 | 0.13–0.26 |
| **平均** | **0.20** |

人眼可辨阈值约 **1.0 ΔE**，最大 0.86、平均 0.20 都在“看不出”的范围。

## 3. 为什么没有直接复刻 msovideo 的优化器

- 按 msovideo 的算法在 Python 中复刻（伽马模型、白点、归一化、曲线顺序等变体都试了）；
- 最好情况下结果仍与 msovideo 的矩阵差 **0.008–0.016**，而整个修正量只有 **0.012**——误差和修正量同量级，说明模型没有对齐（依赖其内部矩阵约定/曲线细节）；
- msovideo_srgb 是 **GPLv3**，不能把它的代码抄进 MIT 的 FoxColor；
- 没有对齐的模型就上线，可能把颜色改差，而收益上限只有 0.86 ΔE。

## 4. 决定

- **保持纯数学矩阵，不引入迭代优化。**
- 与 msovideo 的差异 <0.86 ΔE，低于人眼阈值，日常不可见。
- 未来若做印刷/校色级需求，先用校色仪实测，再决定是否实现；也可做成默认关闭的实验开关。

## 5. 相关文档

- 评估原始记录：[foxcolor-matrix-eval-20261205.md](https://github.com/zoesion/foxcolor)（内部笔记，未入库）
- 钳制引擎说明：README「内置钳制（FoxClamp）」
- 模式/色域选择：[modes-guide.md](modes-guide.md)

---

## English summary

FoxClamp uses the exact linear-light matrix; msovideo_srgb additionally runs an iterative `OptimizeMatrix`. We measured the difference over 60 colors: **max ΔE00 0.86, mean 0.20**, below the ~1.0 just-noticeable threshold. Reproducing msovideo's optimizer independently did not converge to its output (0.008–0.016 coefficient mismatch vs a 0.012 total correction), and msovideo is GPLv3, so its code cannot be reused in this MIT project. Decision: keep the pure matrix; revisit only with a colorimeter or as an opt-in experimental flag.
