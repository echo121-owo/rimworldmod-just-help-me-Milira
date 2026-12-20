# Just Help Me Milira! / 派点米莉拉来！

好不容易和米莉拉成为盟友，却每次只叫来寥寥几个机械体？这个 Mod 让原版通讯呼叫的米莉拉援军优先派遣米莉拉族人，再用剩余预算派遣米粒安机械体。

## 功能

- 总援军点数倍率：**1–3，默认 1.5**，步长 0.1。
- 米莉拉真人数量上限：**0–5，默认 5**；设为 0 时只派机械体。
- 青年战士、近战百战先锋、远程百战先锋，在当前预算允许的候选中按相同权重抽取。
- 真人绕过原版单体点数曲线，但仍消耗整队预算。当前 Milira XML 中青年战士为 350 点，两种百战先锋各 500 点；代码读取实际 Def 费用，没有硬编码价格。
- 真人选完后，从米莉拉派系 Combat 编组中的机械体抽取剩余部队。重复单位合并，抽取权重相加；机械体也消耗同一预算，并保留 maxPerGroup 等游戏规则。
- 保留原版的装备生成、降落、协助战斗、离场、好感度消耗与冷却流程。

例如，原始预算 1000、倍率 1.5，倍率后是 1500 点，再接受游戏正常的到达方式等点数修正。实际编组预算允许时可派 3 名 500 点先锋，或 4 名 350 点青年战士；混合抽取会得到其他组合。上限为 5 不保证派满。真人越多，留给机械体的预算越少。

## 范围与依赖

支持 **RimWorld 1.7**，编译验证环境为 1.7.5041。需要 Harmony、Milira Race，以及 Milira Race 自身要求的依赖和 DLC。

只修改 `FactionDialogMaker.CallForAid` 中对 `Milira_Faction` 的原版通讯请求。随机友军事件、其他派系、敌方袭击、Royalty permit 和 Just Help For Me 的独立支援入口不在支持范围内。与其他修改同一生成入口的 Mod 尚未验证兼容。

设置保存在游戏的 Mod Settings 中，无需修改 Milira Race 原文件，不添加存档实体。

## 安装

将本目录复制到 RimWorld 的 `Mods/JustHelpMeMilira`，确保 `About/About.xml` 和 `Assemblies/JustHelpMeMilira.dll` 在该目录下。在 Mod 列表中放在 Harmony、Milira Race 后方并启用，重启游戏。

在游戏 `Options → Mod Settings → 派点米莉拉来！` 调整倍率和人数上限。

## 编译与检查

需要 .NET 10 SDK，以及游戏版本匹配的以下引用，放在 `References/`：

- `Assembly-CSharp.dll`
- `UnityStubs.dll`
- `0Harmony.dll`（Harmony 的 1.7 版本）

如 Compiler 提示额外依赖，放入 References 并在 csproj 增加对应引用。引用仅用于编译，不随 Mod 打包或提交到 Git。

```powershell
dotnet build Source/JustHelpMeMilira.csproj -c Release
dotnet run --project Tests/Tests.csproj -c Release
```

DLL 输出至 `Assemblies/`。纯预算测试覆盖预算、人数上限、真人优先和机械体补足；游戏内行为仍需运行验证。

也可以运行 `./build.ps1`，自动编译、运行预算测试，并生成 `.dist/JustHelpMeMilira-1.7.zip`。此安装包只包含 Mod 本身，不包含游戏引用 DLL、测试程序或构建缓存。项目的 NuGet.Config 禁用远程 package source，构建无需下载 NuGet packages。

如需检查本机游戏 API 和真实 Harmony 绑定，在明确授权游戏目录后运行：

```powershell
./build.ps1 -GameDirectory '你的 RimWorld 安装目录'
```

## 已完成验证

- 在本机 RimWorld 1.7.5041 引用上编译成功，0 warning、0 error。
- 127,209 项纯预算检查通过，覆盖不同预算、随机种子和人数上限。
- 20 项游戏 API、调用上下文、设置归一化和真实 Harmony 绑定检查通过。
- 尚未启动 RimWorld 做游戏内验收；降落、战斗、撤离和设置 UI 需要游戏内验证。

## 游戏内验收

1. 启用 Harmony、Milira Race、本 Mod 及必需依赖，确认启动 Log 无 Harmony Patch 报错。
2. 与米莉拉结盟，用原版通讯台呼叫军事援助；检查真人先入队，且 Log 中 `spent` 不超过 `Budget`。
3. 将人数上限设为 0，再次呼叫时应只有机械体；设为 1 时真人最多一名。
4. 检查其他派系通讯援军、随机友军事件与敌方袭击保持原流程。
5. 保存并重启，检查设置持久化。改变倍率后，下次请求生效。

该项目不会自动修改游戏安装、Workshop 文件或你的存档。
