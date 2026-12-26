# 磁带复兴

先读 PROJECT_CONTEXT.md 和当前 Tasks 记录。保留原版播放器与两块库存，修改前列出可观察结果和反例。只改本工程，测试不写游戏目录。独立构建不得依赖米塔源码、二进制或其 Skill。

本地 Skill 位于 .agents/skills。以本目录为工作区根时可按以下名称选用。

|任务|Skill|
|---|---|
|核对版本和原版方法|pom-investigate|
|实现最小功能与回归|pom-feature-create|
|编译、扫描和打包|pom-build-verify|
|单装和同装对照|pom-compatibility|
|品相收益与结算|pom-economy-test|

修改后运行 `pwsh -NoProfile -File Tests/Verify.ps1`。分别记录源码推断、离线断言和实机观察。

## 任务结束时的自检

按 [开发流程](docs/DEVELOPMENT.md) 与 [任务入口](Tasks/README.md) 记录失败反例、修改和验证。核对已知方法的适用版本，区分复用、局部差异和未知技术。将可复验的事实写入 Research，重复使用的操作规则更新到相应 Skill，单次样本只保留在任务。优先补现有专项。独立的新职责才新增 Skill 并同步登记、测试入口和交接文档。

发布使用 pom-build-verify。暂存后运行 Tests/Public.ps1，完整构建另跑 Tests/Verify.ps1。禁止将本机凭据、游戏文件、存档或备份提交。保留已验收 ZIP，开发包不得覆盖它。
