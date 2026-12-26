---
name: pom-investigate
description: 核验深空当铺游戏版本、播放器生命周期、接口和原版副作用时使用，仅适用于 PowerOfMusic 项目。
---

# 原版调用链调查

以包含 Mod/PowerOfMusic.csproj 的目录为工程根。

1. 从 Research/POC-01.md 对照游戏版本和 Managed 程序集 SHA-256。沿 PixelWindow.Show、ItemMouseDragHandler.EndDrag、ModHook 追到实际写入点。
2. 核对取消、停用、读档、旧窗口重开等出口。存储索引 0 与 1 须与当前版本相符。
3. 在 Research 记录方法签名、版本、反例和仍需实机确认的行为。只保留调查结论。

4. 遇到客源问题时沿真实开店路径核对生成、过滤、入队与扣电顺序。预览列表及总人数不能证明目标对象入队。变更版本后重查对应方法和补丁目标。
