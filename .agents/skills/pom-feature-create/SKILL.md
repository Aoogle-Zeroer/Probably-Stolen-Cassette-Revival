---
name: pom-feature-create
description: 实现磁带复兴播放器交互、物品资格、存档和经营功能并补充回归时使用，仅适用于 PowerOfMusic 项目。
---

# 播放器功能开发

以包含 Mod/PowerOfMusic.csproj 的目录为工程根。

1. 在 Tasks 明确一个可观察目标和应保持的原版行为。对照 PROJECT_CONTEXT.md 划定本次范围。
2. 先在 Tests/Program.cs 加正反例，再修改 Mod。以原物身份和位置复核资格，拒绝同名替代。新增事件必须配对退订。
3. 运行 Tests/Verify.ps1，补上满仓、停用、切档和重复触发的实机步骤。

4. 使用 Tasks/README.md 和 Templates/Change.md 记录证据。检查回归是否能被下一次修改直接复用，按 AGENTS.md 的分工更新专项。保留失败条件，禁止把离线模拟标记成玩家验收。
