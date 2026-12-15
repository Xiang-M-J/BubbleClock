# BubbleClock · 气泡时钟

一个轻量的 WPF 粒子时钟。原版由文字粒子动画改造而来，项目内部保留 TextShine 名称。本分支在原有 C# / WPF 项目上重新实现粒子绘制，并改进桌面界面和设置。

## 功能

- 彩色气泡组成时、分、秒，数字变化时平滑过渡。
- 北极光、珊瑚、星夜、经典四套配色。
- 每个数字 24–120 个粒子，默认 72；支持静态模式。
- 12/24 小时制、日期与星期、窗口置顶、面板和标题颜色。
- 支持窗口缩放、原生最小化/最大化/关闭，本地保存设置。
- 默认使用不透明原生窗口，以减少透明分层窗口的合成开销；旧版桌面透视效果未移植。

## 构建

Windows，Visual Studio 2022（.NET 桌面开发工作负载及 .NET Framework 4.8 targeting pack）。

打开 `TextShine.sln`，选择 Release / Any CPU，构建并运行。
也可在 Visual Studio Developer Command Prompt 中执行：

```bat
msbuild TextShine.sln /t:Build /p:Configuration=Release /p:Platform="Any CPU"
```

输出：`TextShine\bin\Release\TextShine.exe`。

## 性能设计

| 原版 | 本分支 |
|---|---|
| 680 个 Ellipse UI 控件 | 一个 FrameworkElement，默认绘制 464 个粒子 |
| 每粒子独立 Storyboard 与动画回调 | 一个 DispatcherTimer，集中绘制，目标 30 FPS |
| 每秒创建秒数粒子及文字几何 | 固定粒子数组；0–9 字形懒加载缓存；只更新改变的数字 |
| 每粒子随机分配画刷 | 20 个冻结画刷，主题内共享 |
| 最小化仍有定时器及动画 | 最小化暂停定时器，恢复时读取当前时间 |
| 固定透明无边框窗口 | 原生不透明、可缩放窗口 |

动画时间取自 Stopwatch；显示时间每次读取 DateTime.Now，不用计时器次数累计时间。静态模式只按秒刷新。不承诺固定实际帧率，亦未测量真实 CPU / 内存降幅。

## Windows 验证清单

- Release 构建；观察秒数、分/小时进位、日期变更和 12 小时制的 AM/PM。
- 缩放窗口，在 100% / 150% / 200% DPI 下检查数字及冒号。
- 测试动态/静态切换、全部主题及最小/最大粒子密度。
- 最小化至少 1 分钟，检查 CPU 占用；恢复时应立即同步当前时间。
- 保存设置并重启，确认主题、颜色、日期、置顶等保留；取消或恢复默认后取消不修改设置。
- 输入非法颜色不会关闭设置窗口。
- 使用同一 Windows 机器的 Release 构建，在相同窗口大小下比较旧版、新版默认、相同粒子数附近（每数字 108）、静态和最小化的 CPU、私有工作集、GC 分配率。记录至少 60 秒稳态，不将理论优化当作实测结果。

原版项目和历史保留于 master 分支；未引入外部依赖。另一个历史项目：[DigitalClock](https://github.com/Xiang-M-J/DigitalClock)。
