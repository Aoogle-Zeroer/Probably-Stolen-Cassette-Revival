# 磁带复兴 · 能力边界

沿用原版播放器工厂补丁。使用原版开关店、读档、物品提示事件和 ModHelper 存档数据。经营电池用 PowerHelper.TryRemoveEnergy 一次性扣除，忽略持续输出带宽，先检总量再核对扣后值。只锁本 Mod 的经营磁带槽，额外用 maxSlotRemoveItemFunc 限制转出数量。通过 Harmony 修改交易、顾客生成、探索和夜间加工，复用原版过滤与支付流程，不直接读写外部文件。停用或降级前需先清空两个实体槽并保存。


## 项目技能与验证入口

|需求|技能|应当留下的证据|
|---|---|---|
|版本或原版接口变化|[pom-investigate](.agents/skills/pom-investigate/SKILL.md)|方法签名、真实调用时序与未验证项|
|功能与存档|[pom-feature-create](.agents/skills/pom-feature-create/SKILL.md)|先失败后通过的反例、存读和退出条件|
|品相平衡|[pom-economy-test](.agents/skills/pom-economy-test/SKILL.md)|报价、柜台实收、耗电和冷却对照|
|同装异常|[pom-compatibility](.agents/skills/pom-compatibility/SKILL.md)|普通交易和专属交易两组结果|
|构建、校验与发布|[pom-build-verify](.agents/skills/pom-build-verify/SKILL.md)|本地和公开检查、实测包哈希|

新方法先给出可复现反例，再更新对应技能与测试。补充任务链接，检查旧例能否继续通过。游戏端不连接 GitHub，也不自行安装更新。
