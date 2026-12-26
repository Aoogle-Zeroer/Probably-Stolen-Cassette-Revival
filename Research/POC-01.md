# POC-01 · 隔离编译与补丁重叠调查

## 结论

单独引用游戏公开接口可以编译。负对照证明编译环境无法隐式取得外部合集类型。没有加载探针，没有实例化播放器或执行游戏方法，没有执行游戏内扫描器。此结果不证明正式 Mod 可加载，也不证明双装行为兼容。

## 可复核基线

|对象|证据|
|---|---|
|游戏|Steam App 4348910，appmanifest BuildID 27617545，1.0.2.2，Unity 2021.3.45f2，Mono Managed|
|工具|.NET SDK 10.0.404，netstandard2.1，本机 NETStandard.Library.Ref 2.1.0|
|游戏目录|由 GameDir 指定的本机目录|
|Assembly-CSharp.dll SHA-256|EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59|
|0Harmony.dll SHA-256|0267806BC231A2C5E536F69F6148F8788F66CF5A86A1D66822EC5CE7CE02278E|
|UnityEngine.CoreModule.dll SHA-256|E468E19789D608B41E2C7FE4F367C7082FECE7D1883F568E75870F6C5384CC86|
|对照 Mod|本机 mita_collection 0.5.0 F9 Review5，按旧工程 Tasks/FEATURE-04/F9-v7-review5.plan.sha256 重验 63/63，安装目录共 63 文件。非正式冻结版|
|对照 DLL SHA-256|E7FF9F003869947646650D2D391A963B49166A6C080F0B6AF800913D29FD99E8|

## 实际做过的测试

临时目录位于 %TEMP%/musicResearchPS/api-a3b24156a4a64e5ab99cbc7511f5262c。ApiCheck 为编译期探针，不实现 IMod，无安装、入口、运行测试或构建后复制。只将上述三个游戏库作为非复制引用，使用本地还原源和已缓存框架，关闭父目录 Directory.Build.props/targets 导入。未运行旧项目的构建目标。

|验证|结果|不能由此推断|
|---|---|---|
|Release 编译公开签名|成功，0 警告，0 错误|实际执行和 Mod 安全扫描是否通过|
|加入一个指向 MitaCollection.CollectionEntry 的负对照类型|预期失败 CS0246，退出码 1|其他运行时反射或字符串依赖不存在|
|将负对照从编译项移出后重编|成功，退出码 0，0 警告，0 错误|正式工程已有成品|
|PEReader 读取最终 AssemblyRef|仅 netstandard、Assembly-CSharp、0Harmony。CoreModule 用于编译解析，无直接 IL 引用|UI 完整实现无需其他 Unity 引用|
|输出枚举|ApiCheck.dll、ApiCheck.pdb、ApiCheck.deps.json，无任何游戏或第三方 DLL 被复制到输出|玩家发行包已经验证|

最终 ApiCheck.dll SHA-256 为 47684DB3FF6FCDEF769D1ED197AE1BC3E6C69CDC467859D7A7F15305072D447D。探针源码 SHA-256 为 0B095BE820A1826525AB20CC21C1E0C8A45A09BC2BBD6A1DC787CBD36D2D798C。临时目录可被系统清理，不能作为新工程依赖。

实测编译符号包括 IMod、HarmonyPatch 构造签名、MachineCassettePlayer.GetCassetteInventory、MachineryPanelRow.GetStorage/Add、GameItem.GetUniqueID、PowerHelper.CanDrawPowerSource/DrawPowerSource、StoreClient.sourceModId、CassetteHelper.GetOwnedCassetteIds、MachineProgressHelper.GetProgress、ModHelper.GetModData/SetModData，以及 ModHook.OnGenerateCustomerVeryEarly、OnCreateTooltipLate、OnGameLoadedLate、OnShutterClosedLate、OnGoingSleepEarly 的订阅和退订。Harmony 仅构造属性用于引用验证，未注册补丁。

## M-04 可行性

MachineryPanelRow.CollectStorage 遍历面板，MachineryPanel.CollectStorage 将内容交给 MachineryContainerUtils.Collect。只有 GraphNodeStorage 或递归实现 MachineryContainer 的内容会进入库存树。MachineryText、MachineryButton 的声明是显示控件，适合先验证状态面板。新增真实 GameSlotInventory 或把另一个 MachineryPanelRow 当作子内容都可能改树。不要因为外观看起来是空面板就假定无库存。

播放器第 0、1 个库存分别是原储存、播放网格。原型需记录打开前后完整节点集合、顺序、父子关系和两格内物品 ID，不能只比网格数。另查实际拖动是否先移出播放带、拖动取消是否换曲，若原移动先发生，需在拖动开始前识别指定操作。当前没有验证无损拖放。

## 已装 DLL 补丁交叉核对

通过 ilspycmd 静态检查 Review5 DLL，以下为 HarmonyPatch 类型和方法声明出现次数，不能直接当作运行时有效补丁数。仅用于定位复测范围。

|方法|声明数|直接风险|
|---|---:|---|
|GameItem.AccumulateFeatureStages|5|Market 被重复合算|
|GameItem.GetNegociatedValue|2|存在直接覆盖返回值和再次折价的后置处理|
|NegociationUIManager.AddFeatureSection|5|预览重复或顺序错误|
|PlayerStore.BuyItem / SellItem|3 / 2|可能拒绝成交，不能提前计次|
|BargainUIManager.OfferMarkup|4|对话和离场逻辑冲突|
|ShowcaseHelper.GetDisplayCaseType / GetDisplayCaseCustomer / CreateClientByStockType|各 2|特殊展示类别和顾客被覆盖或重复加入|

最关键的一处是 MitaItems 中 Quote 直接返回特殊货物约定价，Paid 在 BuyItem 前核对报价是否仍等于约定值，成交后还检查余额差、实际拥有和首次记录。若在通用估价处打九折，旧交易可能拒绝购买或不发放结果。ShortHairMitaMod 还有独立折价路径。两个展示柜扩展均使用原版展示方法。未在此版本找到直接使用 cassette_player 或 CASSETTE_TAG 的证据，不能据此推断全球交易或 UI 无冲突。

加载器 ModLoader 为每个 manifest.ID 分配 mod. 前缀的 Harmony 实例，在 Init 之前 PatchAll。禁用时调用 OnDisable 后按自身 Harmony ID 解除。ModHelper.ModDataKey 使用 modId 与冒号及键名组合。ModSourceHelper.MarkNewClients 仅标记钩子中新加入且来源为空值的对象。既有对象就地替换不能只靠来源字段识别。
