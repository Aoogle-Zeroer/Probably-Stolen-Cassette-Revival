---
name: pom-build-verify
description: 编译磁带复兴独立工程、回归测试、扫描权限并核验测试包内容时使用，仅适用于 PowerOfMusic 项目。
---

# 构建与包检查

以包含 Mod/PowerOfMusic.csproj 的目录为工程根。

1. 从工程根运行 `pwsh -NoProfile -File Tests/Verify.ps1`。非默认安装位置传 `-GameDir`。检查 Debug 和 Release 警告及断言输出。
2. 确认 ModScanner 无拒载、能力与 manifest 一致、引用没有米塔。检查 ZIP 顶层 power_of_music 和四项白名单。
3. 记录 SHA-256 与测试范围。构建产物留在 artifacts，安装和发布分别处理。

4. 发布前按 docs/DEVELOPMENT.md 比较实测包与候选包。Tests/Promote.ps1 只接收有验收哈希的新版本。不要重新压缩已验收包。检查暂存清单并运行 Tests/Public.ps1，分别说明本地结果、云端状态和实机证据。
