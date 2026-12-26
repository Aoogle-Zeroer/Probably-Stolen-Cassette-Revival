# 从构建到发布

## 本地验证

安装 Git、PowerShell 7 和 .NET 10 SDK。完整测试使用本机合法安装的游戏提供的 Managed 目录。无需米塔源码或二进制。请在仓库根目录执行。

```powershell
pwsh -NoProfile -File Tests/Public.ps1
pwsh -NoProfile -File Tests/Verify.ps1 -GameDir "游戏安装目录"
```

将占位符替换为含 Probably Stolen_Data 的目录。也可以设置 PROBABLY_STOLEN_DIR 后省略参数。脚本会尝试常见 Steam 目录。直接使用 dotnet build 时需要传 GameDir 或设置该环境变量。

Public.ps1 使用 Git 索引选定文件并读取工作区内容。先暂存拟公开文件，再复核 git diff --cached。推送及拉取请求触发相同的只读检查。它验证公开路径、常见敏感内容、链接、技能登记、双语键、版本、包结构与校验值。云端没有游戏，无法替代本机验证。

Verify.ps1 分别编译 Debug 与 Release，运行内存回归，再以原版 ModScanner 核对权限和引用，检查 Harmony 目标签名，最后生成 artifacts 下的候选 ZIP。失败时不得将旧输出误当本轮成功。只写工作区，不启动或安装游戏。

## 迭代与交接

1. 从 [任务入口](../Tasks/README.md) 复制模板。已知流程复用现有证据，局部差异仅复查受影响入口，未知行为记录版本和最小实验。
2. 用失败的测试或可观察的实机反例描述问题。修改后保留原反例，同时覆盖不应触发的情况。修改 gameplay 时同步中英文提示并核对存读档。
3. 在任务里分开记录源码推断、离线结果、玩家反馈和未验证项。把可重复的新规则写回已有专项，保留适用版本与失效条件。完成后更新 PROJECT_CONTEXT 和任务索引。
4. 复查上一次问题能否只靠当前入口找到反例和验证命令。能找到就不重复抄写。

## 发布已验收版本

本地候选包与仓库根目录的已验收包分开。安装和实测独立进行。验收后保留测试过的 ZIP 原字节。重新压缩、编译路径和时间戳变化都会改变校验值。v0.3.3 保留原始构建调试目录信息，后续构建映射为 /src/Mod。

```powershell
pwsh -NoProfile -File Tests/Promote.ps1 -Package "已验收的 ZIP 路径" -ExpectedHash "实测包的 SHA-256"
```

命令只在本地新增版本包和 SHA256SUMS.txt 记录。版本必须与当前源码一致，已有版本禁止覆盖。更新首页链接及验收记录，暂存新文件并重跑 Public.ps1。发布前人工复核差异，发布后核对远端提交、匿名下载校验值和 Actions 结果。旧包保持只读。回退前先按首页说明清空两个槽。
