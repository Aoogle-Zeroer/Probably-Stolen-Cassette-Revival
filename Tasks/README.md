# 任务入口

当前验收基线为 [POC-04 v0.3.3](POC-04.md)。历史记录按当时版本保留，后续说明优先。

|阶段|证据|
|---|---|
|原版接口与隔离|[POC-01](../Research/POC-01.md)|
|播放器和实体槽|[POC-02](POC-02.md)|
|预约、扣电与冷却|[POC-03](POC-03.md)|
|42 种经营效果和交易修正|[POC-04](POC-04.md)|
|公开维护|[构建和发布](../docs/DEVELOPMENT.md)|

新任务从 [任务模板](../Templates/Change.md) 开始。回归示例见 Tests/Program.cs 中的 hat price row、same buyer 和 no Mita breakdown。米塔专属交易保持隔离，帽子米塔购买原版食物允许叠加。前者和后者必须同时验证。
