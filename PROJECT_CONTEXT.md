# 当前阶段 POC-04

见 [验收表](Tasks/POC-04.md)。玩家已确认《磁带复兴》v0.3.3 本次实机验证通过。ModEntry 在原版播放器创建时追加两实体槽，按原版库存存取。Selection 定义曲目耗电、品相间隔及资格。Workshop 以两槽现状自动预约，开店只检查一次，锁定专用磁带槽，关店释放。营业日 D 使用后最早 D + 1 + 间隔日数再用同曲。

存档键 power_of_music:workshop.v1. 下的 attempt 为最后一次尝试日，paid、track、uid 为最后一次成功的日期、品相 ID 和原物实例，next1 至 next14 为各曲最早可用日。通过 ModHelper 使用当前存档数据，读档后只恢复锁，不重放扣电。旧版 assignment.v1 不再使用。

Trade 处理柜台报价、整单计次和批发。Effects 处理议价、指认、补给、垃圾场和机器。Showcase 在晨间顾客生成前检查 T12，按真实入队结果结算。存档沿用 workshop.v1，新增按日计数、机器与回流物品 ID、定向货位和当日入队结果。离线记录见 Tasks/POC-04.md。

## 维护入口

[任务与历史](Tasks/README.md) · [构建、验收和发布](docs/DEVELOPMENT.md) · [项目指令](AGENTS.md)

当前公开包 PowerOfMusic-0.3.3.zip，程序集及存档前缀保持不变。开发时优先复查交易分组与实际报价一致、米塔普通食物和专属约定价的边界、T12 目标顾客实际入队以及夜间跨档。以 Tests/Program.cs 为回归入口。未收到玩家反馈时仅报告离线状态。
