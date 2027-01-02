# 巫师 Mod — 上下文快照

> **用途**：新会话或上下文压缩后，读这一份即可接手，不必回翻对话历史。
>
> **配套文档**：
> - `reference/README.md` —— **知识库说明**：反编译产物/教程/Wiki/资源解包各自的来源与用途，
>   以及"写新内容时该去哪查"的流程
> - `HANDOVER.md` —— 美术与文案交接（要给美术/文案看的东西）
> - `README.md` —— 环境与构建；`design.md` —— 卡牌设计定稿
>
> 最后更新：第四阶段（**卡牌 34/34 全部实现**）。

---

## 0. 一句话现状

框架与角色机制（含最难的「冻结」）已全部完成并实测通过；**65 张卡全部实现并已构建部署**；
29 个能力、**9 个遗物**、**3 瓶药水**、**65 张卡牌**已实现。卡图与遗物/药水图标均已补齐真美术。
已发布 **v0.5.3** 到创意工坊（item 3807136195）。
剩余：先古对话补充键、以及若干待清理的诊断日志。
遗物实现要点见 `RELICS-REFERENCE.md`。

---

## 1. 工程位置

| 项 | 值 |
|---|---|
| 工作区 | `D:\Projects\STS2\Wizard` |
| 游戏 | `D:\SteamLibrary\steamapps\common\Slay the Spire 2`（v0.111.0） |
| BaseLib | 创意工坊 3.4.7 |
| 观者 mod（参考范本） | 创意工坊 1.5.10 |
| 反编译产物 | `reference/decompiled/{game,BaseLib,Watcher}` |
| 构建 | `.\build.ps1` |

Shell 是 **Windows PowerShell 5.1**（不是 pwsh 7）。

---

## 2. ⚠️ 构建链路（**先读这一节**）

### 2.1 曾经的"改了但游戏里没变"——两个根因，都极隐蔽

**根因 A：GDRE 是 GUI 子系统程序，PowerShell 重定向对它静默失败。**

```powershell
& gdre_tools.exe ... *> $log    # → 退出码(空)  生成=False  日志=0字节
cmd /c "... > $log"             # → 退出码=0    生成=True
```

后果：**`--pck-create` 从来没真正执行过**，`build\Wizard.pck` 一直是若干轮之前的旧文件；
脚本读它的哈希、又和同样陈旧的部署文件"校验通过" → **旧 pck 被当成新产物部署，脚本还报成功**。

**已修**：`Invoke-NativeCapture` 改用 `cmd /c` 重定向。

**根因 B：GDRE 不覆盖已存在的输出文件。**

**已修**：打包前先 `Remove-Item` 旧 pck，并在打包后校验**时间戳必须是本轮**。

### 2.2 部署目标 = 游戏目录 **`mods\Wizard`**（优先级高于工坊，且不受 Steam 影响）

**三处候选全部实测过，只有这一处适合日常迭代：**

| # | 目录 | 游戏会加载？ | 稳定性 | 用途 |
|---|---|---|---|---|
| ① | `...\common\Slay the Spire 2\mods\Wizard` | ✅ **会，且优先级高于工坊** | 普通本地目录，**Steam 不碰** | ✅ **本脚本部署到这里** |
| ② | `...\workshop\content\2868840\3807136195` | ✅ 会（无 ① 时） | ❌ Steam 管理的缓存，**写入会被覆盖回已发布版本** | 订阅者下载到的内容 |
| ③ | `ModUploader\WizardWorkspace\content` | ❌ 不会 | ✅ 稳定 | 官方上传器的"素材源"，正式发布时用 |

**① 优先于 ② 的实测依据**（`godot.log`，两份同时存在时）：
```
Found mod manifest file ...\common\Slay the Spire 2\mods\Wizard\Wizard.json
Looking for mods to load from Steam Workshop mod 3807136195 in ...\3807136195
...
Loading assembly DLL ...\common\Slay the Spire 2\mods\Wizard\Wizard.dll   ← 用了 mods 这份
```

**② 会被覆盖的实测证据**：
```
10:42  脚本写入 ② 成功，三道哈希校验全过   dll 919E1607 / pck 9FAF7D05
10:46  Steam 把它覆盖回"已发布版本"        dll 52C6DBBB / pck 082ACCE8
10:49  启动游戏 ⇒ 加载的是旧包 ⇒ 修复"没生效"
```

> ⚠️ **这三种形态共同点：脚本自报的哈希校验全部通过。**
> 哈希只证明"目标文件等于构建产物"，**从不证明游戏会加载它**。
> 判断真正生效，**唯一权威依据是 `godot.log` 的 `Loading assembly DLL` 那一行**。

**正式发布流程**（只在需要让订阅者/联机队友拿到新版本时走）：
```
build.ps1 → 复制到 ③ → 运行 ModUploader.exe → Steam 同步到 ②
```

### 2.2b 同名 mod 两份并存：**`mods` 那份胜出**（这是优点，不是坑）

这是"改了却没生效"的**第三个**根因，比前两个更隐蔽 ——
因为这个目录游戏**确实会读**，只是**优先级高于工坊**。

**实测证据**（`godot.log`，两份同时存在时）：
```
15: Found mod manifest file ...\common\Slay the Spire 2\mods\Wizard\Wizard.json
16: Looking for mods to load from Steam Workshop mod 3807136195 in ...\3807136195
17: Found mod manifest file ...\3807136195\Wizard.json
...
83: Loading assembly DLL ...\common\Slay the Spire 2\mods\Wizard\Wizard.dll   ← 用了这份
84: Loading Godot PCK    ...\common\Slay the Spire 2\mods\Wizard\Wizard.pck
94: Finished mod initialization for '巫师' (Wizard).      ← 只初始化一次
```

两份同名 mod（同 `id`）**不会被跳过或报错**，游戏静默挑「游戏目录」那份。

**这个优先级是我们要利用的特性**：正因为 `mods` 那份胜出，
把开发版放进 `mods\Wizard` 就能**盖住工坊上的已发布版本**，
改完立即生效、不必上传 —— 这就是 §2.2 选它作为部署目标的原因。

> ⚠️ 反过来说：**如果 `mods\Wizard` 里留的是一份陈旧副本，
> 它就会盖住工坊上的新版本**。这正是曾经踩过的坑 ——
> 当时部署目标被改到别处，`mods\Wizard` 变成了"永久陈旧的孤儿"，
> 于是"新美术/新代码不生效，而三道哈希校验全部通过"。
> **现在部署目标就是它，所以不会再有孤儿。**

> 📌 **通用教训（比具体路径更重要）**：
> **"部署成功"≠"生效"**。已踩过三种形态：
> ① 写到没人读的地方；
> ② 写对了地方但**优先级输给另一份**（同名抢占）；
> ③ 写对了地方但**被 Steam 覆盖回已发布版本**（工坊缓存，见 §2.2）。
>
> 判断部署是否真正生效，**唯一权威依据是 `godot.log` 的 `Loading assembly DLL` 那一行**——
> 它明明白白写出游戏最终加载的是哪个文件。改完部署链路后，
> **务必启动一次游戏并把这一行读出来核对**，不要只看脚本自报的哈希。
> （路径写错会静默造出一个空目录，而 MakeDir+Copy 一路绿灯）。

### 2.2c 用 IL 验证"修复真的编译进去了"

比读源码更硬的证据：**直接反编译部署出去的那个 dll**，
确认改动确实在 IL 里（源码对 ≠ 产物对，构建链此前已多次坑过）。

本机可用 `Mono.Cecil` 做一次性校验（临时工程，用完即删）：

```powershell
# 建临时工程
mkdir D:\Projects\STS2\_ilcheck; cd D:\Projects\STS2\_ilcheck
dotnet new console -o . --force
dotnet add package Mono.Cecil
# Program.cs 里用 AssemblyDefinition.ReadAssembly(dll) 打印目标方法的 IL
dotnet run -- <dll路径> <类型名> <方法名>
```

实例（交流电叠层修复的验收）：

```
--- Wizard.Scripts.Powers.AlternatingCurrentPower::get_StackType ---
  0000: ldc.i4.1  <<< 常量 1        ← PowerStackType.Counter = 1（Single = 2）
  0001: ret

--- .../<AfterDamageGiven>d__11::MoveNext ---
  call PowerModel::get_Amount()          ★
  ldc.i4.1
  call System.Math::Max(Int32,Int32)     ★
  call PowerCmd::Apply<CurrentOverflowPower>(...)  ★
```

> `PowerStackType`：`None=0, Counter=1, Single=2`。
> 所以 `ldc.i4.1` 就是 `Counter` —— 一眼可判。

### 2.3 部署校验（三道，缺一不可）

```
① Wizard.dll  ：.godot\mono\temp\bin\Debug\Wizard.dll  vs  mods\Wizard\Wizard.dll
② Wizard.pck  ：build\Wizard.pck                        vs  mods\Wizard\Wizard.pck
③ pck 时间戳  ：必须晚于本次打包开始时间
```

> ⚠️ 曾把 dll 源路径写成 `bin\Debug\Wizard.dll`（那里**没有文件**），
> 于是 `Test-Path` 为假、**整段校验被静默跳过**。实际产物在
> `.godot\mono\temp\bin\Debug\Wizard.dll`。
>
> ⚠️ **这三道只证明"写对了目标"**，不证明"游戏真的加载了它"。
> 最终确认要么读 `godot.log` 的 `Loading assembly DLL` 那一行，
> 要么用 §2.2c 的 IL 校验直接看产物。

### 2.4 硬性纪律

- **构建前必须关闭游戏**：`Wizard.dll` 与 `Wizard.pck` 会被游戏进程锁住，
  复制失败 → 出现"pck 是新的、dll 是旧的"这种**最难排查**的半更新状态。
- **构建后必须独立复核**（不要只信脚本自报）：

  ```powershell
  $mods = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\Wizard'
  $b  = 'build\Wizard.pck'; $d = "$mods\Wizard.pck"
  $bd = 'src\.godot\mono\temp\bin\Debug\Wizard.dll'; $dd = "$mods\Wizard.dll"
  (Get-FileHash $b).Hash  -eq (Get-FileHash $d).Hash
  (Get-FileHash $bd).Hash -eq (Get-FileHash $dd).Hash
  ```

- **只有想让订阅者/联机队友拿到新版本时才需要发布**（§2.2）：
  复制到 `ModUploader\WizardWorkspace\content` → 跑 `ModUploader.exe`。
  日常自测**不需要**上传 —— 游戏读的是 `mods\Wizard`。

- **`build.ps1` 的 UTF-8 BOM：现在只是"兼容保险"，不再是硬性要求。**
  （2026-09-28 起终端已升级到 **PowerShell 7**，`$PSVersionTable.PSVersion` = `7.6.6`。
  PS7 默认就按 UTF-8 读脚本，BOM 有无都能正确解析中文。）

  > 📌 **历史**：此前用 PowerShell **5.1**，它按 ANSI 读无 BOM 的脚本，
  > 于是中文全部乱码、脚本直接解析失败（`edit` 工具每次改这个文件都会吃掉 BOM，
  > 累计踩坑 5 次）。那个时代必须先补回 BOM 才能跑。
  >
  > 现在 `.\build.ps1` 直接跑即可，**不必**再套 `powershell -File`。
  > BOM 保留着也无害（PS7 会跳过它），所以没特意删。

  只有在**明确要退回 `powershell.exe`(5.1)** 时才需要补 BOM：

  ```powershell
  $p = Resolve-Path build.ps1
  $t = [IO.File]::ReadAllText($p, [Text.UTF8Encoding]::new($false))
  [IO.File]::WriteAllText($p, $t, (New-Object Text.UTF8Encoding($true)))
  ```

- **不要单独删 `src\.godot\imported`**：PCK 里装的就是那些 `*.ctex` 导入产物。
  删了 GDRE 会打包失败；要清连 `build\` 一起清，然后重跑一次 `--import`。

### 2.5 清缓存要重跑两步

```powershell
Remove-Item build -Recurse -Force
& $GodotExe --headless --path src --import     # 重建 .godot/imported
.\build.ps1
```

---

## 3. 内容进度

### 3.1 总览

| 类别 | 已完成 | 目标 |
|---|---|---|
| 卡牌 | **62**（全部） | 62 |
| 遗物 | **9**（魔法卷轴 / 死海古卷 / 恒温炉 / 铅咒板 / 火漆密函 / 温暖蜡烛 / 巫术百科 / 鎏金天平 / 三原素） | 9 |
| 药水 | 1 个占位 | 4 |
| 能力 (Power) | 22 | — |
| 先古对话 | 9 位 × 3 套 | — |
| 角色机制 | 法术伤害 / 燃烧 / 麻痹 / 电流外溢 / 冻结 / 寒冷 / 法术增益 | 已定稿 |

### 3.2 已实现卡牌（54 = 全部）

基础 4：`StrikeWizard` `DefendWizard` `Fireball` `CalmMind`
火焰 12：`FlameSpark` `BlazingFlame` `SterilizeByFire` `BurningSoul` `WatchFire` `Determination`
　　　　`PyroJudgment` `Pyromaniac` `Flashburst` `BurnToAshes` `BlazingPunch` `DoubleRicochet`
雷电 8：`LightningBolt` `Circulation` `AlternatingCurrent` `LightningFall` `StaticCharge`
　　　　`Screen` `ElectromagneticWave` `Puncture`
寒冰 6：`IceWall` `Superconduct` `IceShard` `IceArmor` `ClearWorld` `ColdWave`
奥术 19：`ManaDrain` `Recollection` `Asceticism` `MagicalIndex` `Concentrate`
　　　　`HealingSpell` `DarkMysticism` `Divination` `TruthParty` `OmniscientForm` `Intimidate`
　　　　`Bookmark` `Endnote` `ForgetMeNot` `TidyUp` `QuickChant` `ManaCondense` `MindFlow`
　　　　`PurifySin`
状态 1：`Amnesia`（`StatusCardPool` + `CardRarity.Status`，**不进巫师卡池**）
先古 2：`Sunset`（火焰）`AncientFragment`（奥术）
衍生 2：`Ponder` `Epiphany`（`TokenCardPool` + `CardRarity.Token`）

> 分类口径：**先古 2 张、状态 1 张单列**（不重复计入火焰/奥术），
> 因此 4+12+8+6+19+1+2+2 = **54**。与 `design.md` 的统计表一致。

> 📌 **2026-10-04 新增 4 张**：`TidyUp`（整理）`DoubleRicochet`（弹射）
> `QuickChant`（快速咏唱）`ManaCondense`（魔力凝聚），
> 另有新能力 `TemporarySpellPowerPower`。
> **2026-10-08 新增 1 张**：`MindFlow`（心流，X 费）。
> 这 5 张的卡图后来都已换成真美术。

**全部 65 张都有卡图**（`images/cards/{类名}.png`，1000×760）；

> 📌 **换卡图后必须让 Godot 重新导入**（2026-10-01 踩到）：
> 直接覆盖同名 png 后，`src\.godot\imported\<名>.png-<hash>.ctex` 可能**仍是旧图** ——
> 判据是 `ctex` 大小：占位图只有几 KB，真图是数百 KB。
> 若构建后 pck 没变大、`ctex` 还是小的，就**删掉这对 `.ctex`/`.md5`** 再重跑 `build.ps1`：
>
> ```powershell
> Get-ChildItem "src\.godot\imported" |
>   Where-Object { $_.Name -match "^<卡名>\." } | Remove-Item -Force
> ```
>
> 参照值：`Screen.png`(1.47MB 源) → 1121552 B；`ColdWave.png`(0.94MB) → 782476 B。

> ⚠️ **禁书目录已改名**：`IndexOfForbiddenBooks` → **`MagicalIndex`**（英文名 "Magical Index"）。
> 改名连带三处：类名、卡图文件名（`MagicalIndex.png`）、本地化键（`WIZARD-MAGICAL_INDEX.*`）。
> 漏改任何一处都会表现为"卡图丢失"或"标题显示成键名"。

### 3.3 未实现内容

**卡牌已全部实现（41/41）。** 剩余工作见 §3.1 表格的非卡牌行：
遗物还差 6 个、药水还差 3 个、先古对话的 `firstVisitEver` / `ANY` 键。

### 3.3b 本批（第三批 4 张新增 + 冰霰调整）的实现要点

| 卡 | 关键决策 |
|---|---|
| `Flashburst` | 「虚无」直接进 `CanonicalKeywords`（**不参与升级**，所以不像「高温消毒」那样用 `RemoveKeyword`）。**纯伤害牌，不挂 `BurnPower` 悬停**——它不给燃烧，挂了会误导 |
| `Intimidate` | 格挡给自己 + 麻痹给敌人 ⇒ `TargetType.AnyEnemy`。**不实现 `ISpellCard`**（不造成伤害，流派标记无意义），与「冰之城墙」「禁书目录」同做法 |
| `Screen` | 电流外溢挂在**被打的敌人**身上（对照「雷光」），所以对每个敌人各自 `PowerCmd.Apply`；`TargetType.Self`（只是选目标不需要点敌人） |
| `ElectromagneticWave` | 群体伤害用 `TargetingAllOpponents`（1 段，不涉及 `WithHitCount`）。**先伤害后抽牌**；**没有可行目标时整张牌不生效（抽牌也不给）** —— 照抄原版「扫荡射线」`SweepingGaze`，判据 `GetOpponentsOf(...).Any(IsAlive)` 与引擎 `AttackCommand` 同源 |
| `IceShard` | 段数 2(3) → **3(4)**，每段伤害与寒冷层数不变（`RepeatVar` 基数 2→3，升级仍 `UpgradeValueBy(1)`） |

**升级效果（第三批）**：

| 卡 | 升级 |
|---|---|
| `Flashburst` | 伤害 18 → 24 |
| `Intimidate` | 格挡 6 → 8（麻痹层数不变） |
| `Screen` | 格挡 5 → 7；电流外溢 1 → 2 |
| `ElectromagneticWave` | 伤害 7 → 8；抽牌 1 → 2 |

> **命名冲突检查**：4 个类名（`Flashburst` / `Intimidate` / `Screen` / `ElectromagneticWave`）
> 均已对 `reference/decompiled/game/` 全量检索，**无同名原版类型**。
> ⚠️ `Screen` 一词在原版出现 500+ 次，但**全是 `ScreenContext` / `NScreen*` 之类的前缀**，
> 没有独立的 `Screen` 类型 —— 我们的 `Wizard.Scripts.Cards.Screen` 不会产生歧义。

### 3.4 本批（第二批 9 张）的实现要点

| 卡 | 关键决策 |
|---|---|
| `PyroJudgment` | `AfterSideTurnStart(side==Player && participants.Contains(Owner))`；`SetAmount(Amount+1)` 不走 `ModifyAmount`（避免惊动层数变更钩子） |
| `Pyromaniac` | 订阅静态 `WizardEvents.BurnApplied`；`AfterApplied` 里 `-=` 再 `+=` 保证幂等；`AfterRemoved` **与** `AfterCombatEnd` 都要退订 |
| `AlternatingCurrent` | `AfterDamageGiven` + `SpellProps.Resolve(props, cardSource)==SpellSchool.Lightning` + `TotalDamage>0` + `_resolving` 防重入 |
| `LightningFall` | 段数**按敌人各自算**，所以逐个敌人单独 `DamageCmd`，**不能用** `TargetingAllOpponents`（它只接受一个共享 HitCount） |
| `TruthParty` | 先上燃烧再读最高层数（否则自己刚上的 2 层永远不算）；张数 = **最高燃烧的一半（向上取整）**；选牌用 `FromHand(prompt, 0, max)` 的 **min=0** 表达"最多"（**可以一张都不选**） |
| `ForgetMeNot` | 从**消耗牌堆**取牌（`PileType.Exhaust`）；选牌用 `FromCombatPile(prompt, **min=1**, max)` —— 与「真理派对」相反，**至少选 1 张** |
| `Divination` | 「否则」实现为**先判定有无技能牌**：有→强制选 1（min=max=1），无→直接弃光手牌，不给选择界面 |
| `OmniscientForm` | `AfterPowerAmountChanged` 里用 `HashSet<ModelId>` 记录本回合已给过的负面效果种类，`AfterSideTurnStart(side==Player)` 清空 |
| `Sunset` | **先伤害后上燃烧**（否则本次伤害会吃到自己刚施加的 5 层）；每段伤害 = `CalculationBase + ExtraDamage × 施放瞬间场上最高燃烧` |
| `AncientFragment` | `ModifyDamageMultiplicative` 返回 `1 + 0.25×种类数`（**加算**：1.25/1.5/1.75/2.0） |
| `LightningFall` | 段数 = `1 + 全体敌人负面效果种类的并集`（对每个敌人同一段数） |

**升级效果（第二批）**：

| 卡 | 升级 |
|---|---|
| `AlternatingCurrent` | 获得「固有」词条（`AddKeyword`）。能力叠层 = 每次给的电流外溢层数（见 §6.24） |
| `AncientFragment` | 获得「固有」词条（`AddKeyword`）。**费用恒为 2，不降费** |
| `Sunset` | 段数 3 → 4（`Repeat.UpgradeValueBy(1)`） |
| `PyroJudgment` | 燃烧 3 → 4（`PowerVar` 默认升级 +1） |
| `Pyromaniac` | 法术增益 1 → 2 |
| `LightningFall` | 伤害 8 → 11 |
| `Divination` | 抽牌 3 → 4 |
| `TruthParty` | 燃烧 2 → 3 |
| `OmniscientForm` | 抽牌 1 → 2 |

> ⚠️ **「升级加词条」的写法必须照抄原版**（「杂耍」`Juggling` / 「独白」`Monologue`）：
> 初始**不**在 `CanonicalKeywords` 里声明该关键字，`OnUpgrade()` 里
> `AddKeyword(CardKeyword.Xxx)`。
> **本地化文案里不要手写「（固有）」「（保留）」** —— 关键字由引擎渲染成卡面词条，
> 升级后标签自动出现，手写会重复。
>
> 反面教材：`AlternatingCurrent` / `AncientFragment` 初版把「固有」写进了
> `CanonicalKeywords`（当成"初始就有"），于是变成**未升级也有固有、升级反而无事发生**；
> `AncientFragment` 还错用了 `EnergyCost.UpgradeBy(-1)` 降费
> （那是普通卡「修行」`Asceticism` 的处理，先古卡不该降费）。

> 两处设计歧义（如需改动都是单行）：`AncientFragmentPower` 用复利 `1.25^N`
> （备选线性 `1 + 0.25×N`）；`OmniscientFormPower` 在负面效果**层数未变化**时
> 不触发（`PowerCmd` 只在偏移非 0 时发钩子，属已知限制）。

---

## 4. 已实现资产清单

### 4.1 能力（`src/Scripts/Powers/`，共 21 个）

机制类：`BurnPower` `ChillPower` `ParalysisPower` `SpellPowerPower` `CurrentOverflowPower`
　　　　`FreezePower` + `FreezeRegistry`（非 Power，是冻结查询表）

卡牌授予类（第一批）：`FrostWallPower` `SuperconductPower` `CirculationPower`
　　　　`BurningSoulPower` `ConcentratePower` `RecollectionPower` `AsceticismPower`

卡牌授予类（第二批 9 张卡带来的 5 个）：
`PyroJudgmentPower` `PyromaniacPower` `AlternatingCurrentPower`
`OmniscientFormPower` `AncientFragmentPower`

另有 `BurnImmunityPower`（「纵火狂」附带，与 PyromaniacPower 一同实装）、
`ColdWavePower`（「大寒波」，用 `BeforeCardPlayed`，见 §6.26）、
`AmnesiaPower`（「失忆」，用 `ModifyHandDraw` 削抽牌，见 §6.32）。

> 全部 21 个都有 64 + 128 图标（`images/powers/{snake_case}_power[_big].png`）。
> 注意 **Power 不需要 `[Pool]`**（只有卡/遗物/药水必需），
> 与已正常工作的一批保持了一致 —— 别"顺手补上"。

### 4.2 遗物（`src/Scripts/Relics/`）

- `ArcaneRelicModel` —— 基类，**修了 mod 遗物图标路径**（见 §6.6）
- `SpellScroll` 魔法卷轴 —— 初始遗物，战斗开始时把 1 张「思索」加入手牌
- `DeadSeaScrolls` 死海古卷 —— `Ancient`，把 1 张「顿悟」加入手牌

### 4.3 遗物资源结构（照抄观者 mod）

```
images/relics/{name}.png                                    85×85 大图标
images/relics/{name}_outline.png                            轮廓版
images/atlases/relic_atlas.png                              图集（85×85 网格）
images/atlases/relic_outline_atlas.png
images/atlases/relic_atlas.sprites/{name}.tres              AtlasTexture + Rect2
images/atlases/relic_atlas.sprites/{name}_outline.tres
```

### 4.4 本地化键数（中英各一份，数量一致）

| 文件 | 键数 |
|---|---|
| `localization/{zhs,eng}/cards.json` | 65 |
| `localization/{zhs,eng}/powers.json` | 54 |
| `localization/{zhs,eng}/relics.json` | 6 |

> ⚠️ 每新增一张卡/一个能力/一个遗物，**中英两边都要加**，键名规则见 §9。
> 漏加的表现是卡名/效果栏显示成原始键名（如 `cards.WIZARD-XXX.title`）。
>
> 快速自检（应输出「仅zhs=无 仅eng=无」）：
>
> ```powershell
> foreach ($f in @("cards","powers")) {
>   $z = Get-Content "src\Wizard\localization\zhs\$f.json" -Raw -Encoding UTF8 | ConvertFrom-Json
>   $e = Get-Content "src\Wizard\localization\eng\$f.json" -Raw -Encoding UTF8 | ConvertFrom-Json
>   $zk = $z.PSObject.Properties.Name; $ek = $e.PSObject.Properties.Name
>   "[$f] zhs=$($zk.Count) eng=$($ek.Count) 仅zhs=$(($zk|?{$ek -notcontains $_}) -join ',') 仅eng=$(($ek|?{$zk -notcontains $_}) -join ',')"
> }
> ```

---

## 5. 调试入口

- 日志：`%APPDATA%\SlayTheSpire2\logs\godot.log`
- 游戏内控制台（`~`）：`card <ID>` · `power <ID> <amount> <target>`（**0 = 玩家，1+ = 敌人**）
- 已植入诊断日志前缀（**定型后应清理**）：
  `[Wizard/Burn]` `[Wizard/Asceticism]` `[Wizard/Freeze]` `[Wizard/Particles]`

---

## 6. 引擎行为速查（**全是踩过的坑**）

### 6.1 升级改「词条」→ 用 AddKeyword / RemoveKeyword

```csharp
// 升级【添加】词条 —— 原版「独白」Monologue、原版「杂耍」Juggling
public override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

// 升级【移除】词条 —— 原版「蜃景」Mirage
public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
public override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
```

> **文案里一个字都不要写升级提示** —— 关键字由引擎渲染成卡面词条，升级后标签自动出现/消失。
>
> ❌ 我曾自造 `private bool _upgraded` + `CanonicalKeywords` 返回不同集合，
> 行为虽对但偏离惯例，还逼得往描述里手写「（升级移除消耗）」—— 那才是多余且易错。

**⚠️ 别把「升级才有的词条」写成"初始就有"** —— 这是本 mod 实际犯过的错：

```csharp
// ❌ 错：写进 CanonicalKeywords → 未升级就已经有固有，升级反而无事发生
public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];
protected override void OnUpgrade() { }   // 空实现

// ✅ 对：初始什么都不声明，升级时才加
protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
```

自查：若某张非"初始套牌"的卡在 `CanonicalKeywords` 里列了 `Innate` / `Retain`，
先确认它**未升级时就该有**该词条；否则一律挪进 `OnUpgrade()`。
（`Sunset` 的 `Ethereal`、`OmniscientForm` 的 `Ethereal` 属"初始就有"，留在 `CanonicalKeywords` 是对的。）

### 6.2 升级改「非词条」→ 才用 `{IfUpgraded}`

```
"WIZARD-DARK_MYSTICISM.description": "将随机的{IfUpgraded:show:升级过的|}攻击、技能、能力牌各1张…"
```

### 6.3 `PowerCmd.ModifyAmount` 是**赋值**，不是累加

```csharp
power.SetAmount(power.Amount + (int)modifiedOffset);
```

同一批结算里若被**并发**调用多次，各自读到同一个旧 `Amount`，
后算出的 delta 会**覆盖**先算的 —— 这就是「燃烧锁层」的真凶。

**判据来自实测日志**（两怪战斗、同回合观火→火球术）：
```
施加前: 层数=1 请求=2
  取高值: 实例#1C4385A 现有=1 期望=2 delta=1   ← 算对了
  取高值: 实例#1C4385A 现有=1 期望=1 delta=0   ← 又算一次，读数仍旧
施加后: 层数=1（期望 2）                        ← delta=0 覆盖了 delta=1
```

**解法**：`BurnPower.ApplyAbsolute` —— 在 `SemaphoreSlim` 内完成「读现状 → 算差值 → 写入」，
后进入者读到新值、算出 0 差值后**直接返回不写入**。
`SpellCmd.ApplyBurn` 一律走这个入口。

### 6.4 `AfterCombatVictory` 对 **Power 不触发**

`CombatManager.EndCombatInternal` 的真实顺序：

```
:1315  Hook.AfterCombatEnd        ← 能力还在 ✓
:1324  player2.AfterCombatEnd()   ← 内部 RemoveAllPowersInternalExcept()，能力被清空
:1326  Hook.AfterCombatVictory    ← 能力已没了，为 Power 重写的钩子永不触发
```

引擎注释写"通常应该用 `AfterCombatVictory`"，但对**能力**是陷阱。
**要在战斗结束时做事的能力，用 `AfterCombatEnd`。**

### 6.5 弃牌堆弹回手牌 → `CardPileCmd.Add`（移动）

```csharp
await CardPileCmd.Add(card, PileType.Hand);   // 移动 —— 原版「好勇斗狠」AggressionPower
```

`CreateDupe()` 是**复刻**，用于"自动打出一张副本、原件留在弃牌堆"（原版「历史课」HistoryCourse）。
用错会变成"手牌和弃牌堆各一张"，洗牌后弃牌堆那张被洗回抽牌堆 → 看起来"重复的牌莫名消失"。

### 6.6 mod 遗物图标默认永远找不到

`RelicModel.IconBaseName => Id.Entry.ToLowerInvariant()`，而 mod 的 Entry 是
`{命名空间}-{类名}`（**带连字符**）→ 引擎去找 `wizard-spell_scroll.png`，文件名对不上。

**解法**（`ArcaneRelicModel` 基类，与观者 `WatcherRelicModel` 一致）：
去掉命名空间前缀，用**类名 snake_case** 作为文件名。

症状是启动日志刷 `Missing sprite 'wizard-wizard_starter_relic'`，遗物栏图标空白。

### 6.7 能力/卡牌图标路径约定

- 卡图：`res://Wizard/images/cards/{类名}.png`（`WizardCardModel` 自动推导）
- 能力图标**必须成对提供**：`CustomPackedIconPath`(64×64) + `CustomBigIconPath`(128×128)
  —— 是两个独立路径，只给一个另一处空白
- 能力图集：`res://Wizard/images/powers/{name}_power.png` / `_big.png`

### 6.8 每个模型类都必须带 `[Pool]`

`CustomCardModel` / `CustomRelicModel` / `CustomPotionModel` 的**每一个**子类都要
`[Pool(typeof(对应池子))]`，否则游戏在 `ModelDb.Init` 抛异常、**启动中止**（致命弹窗）。
初始遗物也必须带。池子类和角色类不需要。

### 6.9 衍生牌用 TokenCardPool

```csharp
[Pool(typeof(TokenCardPool))]
public class Ponder : ... : base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
```

原版「燃料」`Fuel`、「仆从打击」`MinionStrike`、观者「奇迹」`Miracle` 都是这个组合。
放进自己的卡池会让它出现在奖励/商店/图鉴里。

### 6.10 卡面动态值

```csharp
protected override IEnumerable<DynamicVar> CanonicalVars =>
[
    new CalculationBaseVar(0m),
    new CalculationExtraVar(1m),
    new CalculatedEnergyVar().WithMultiplier((CardModel _, Creature? target) => 按目标算),
];
```

- 值 = `CalculationBase + CalculationExtra × 倍率`
- **未指定目标时倍率函数应返回 0** → 卡面显示基础值
- 引擎在悬停/拖拽目标时调 `DynamicVar.UpdateCardPreview`（`CardModel.cs:1479`）
- 能量版 `CalculatedEnergyVar` 是自造的（引擎没有），在 `src/Scripts/Cards/Vars/`
- ⚠️ `{CalculatedEnergy:energyIcons()}` **≠** `{Energy:energyIcons()}`，后者与目标无关

#### 6.10.1 让卡面那个数字**实时算**（伤害）

需求形如「造成 5 点伤害，每段额外造成等量于场上最高燃烧的伤害」，
要让卡面的「5」变成算完的最终值。**照抄原版「欺凌」`Bully` / 「撕碎」`Rend`**：

```csharp
new DamageVar(5m, ValueProp.Move | SpellProps.For(School)),   // 卡面基础值 + 携带流派标记
new CalculationBaseVar(5m),                                    // ← 真正的基础伤害
new ExtraDamageVar(1m),                                        // ← 每 1 单位倍率加几点
new CalculatedDamageVar(ValueProp.Move | SpellProps.For(School))
    .WithMultiplier(FieldState.HighestBurn),                   // ← 倍率 = 场上最高燃烧
```

- 文案用 **`{CalculatedDamage:diff()}`**（不是 `{Damage:diff()}`），卡面即最终值
- 「额外造成 N 点」的 N 就是 `ExtraDamageVar`；`CalculationBase + ExtraDamage × 倍率`
  —— 即"**直接加进前一句的数值**"，不是独立第二段伤害
- ⚠️ **`DamageVar` 里那个数字从此是"死"的**，升级时若只改它、
  不改 `CalculationBase`，卡面与实际伤害就会脱节。两处都要改
- ⚠️ `ExtraDamageVar` 是 `CalculatedDamageVar.GetExtraVar()` 的**硬依赖**
  （缺了会 `KeyNotFoundException`），即使文案里不显示它也必须声明
- ⚠️ 不要自己写 `new CalculatedVar(...)`：`CalculatedDamageVar` 额外做了
  附魔加成与 `Hook.ModifyDamage` 的卡面预览，自己写会丢这些

#### 6.10.2 ⚠️ `Attack(CalculatedDamageVar)` 会丢法术流派标记

`DamageCmd` 有两个重载：

| 重载 | 行为 |
|---|---|
| `Attack(decimal damagePerHit)` | `DamageProps` 默认 `ValueProp.Move`，可用 `WithValueProp(...)` 覆盖 |
| `Attack(CalculatedDamageVar)` | 走 `_calculatedDamageVar`，**不设置 `DamageProps`** |

`AttackCommand`（`AttackCommand.cs`）里 `DamageProps` 与 `_calculatedDamageVar` 是**两个独立字段**，
且 `DamageProps` 没有公开 setter、只能靠 `WithValueProp`。

于是本 mod 的 `SpellProps.Fire/Lightning/Ice` 标记位**过不去**
（`ChillPower` / `SuperconductPower` / `SpellPowerPower` 全读执行期的 `props`）→ 法术加成静默失效。

**结论**：需要法术流派标记时，**用 `Attack(decimal)` 重载 + `WithValueProp`**，
把值自己算出来传进去：

```csharp
decimal damagePerHit = DynamicVars.CalculatedDamage.Calculate(null);
await DamageCmd.Attack(damagePerHit)
    .WithValueProp(ValueProp.Move | SpellProps.For(School))
    .FromCard(this, cardPlay)      // ← 会自动填 Attacker（AttackCommand.cs:229）
    ...
```

效果与重载版一致，但流派标记不丢。代价是绕开了重载里的"中间值取整"逻辑，
所以**伤害值必须保证是整数**（本 mod 的数值都是整数，安全）。

### 6.10.3 「场上的 X」= 含玩家自己

统一走 `src/Scripts/Spells/FieldState.cs`。

⚠️ **踩过的坑**：写"场上最高燃烧"时直觉会用
`CombatState.GetOpponentsOf(Owner.Creature)` —— 那只是**敌人**。
但「高温消毒」会给玩家自己上燃烧，所以玩家身上的层数也是"场上的"。
正确取法是 **`ICombatState.Creatures`**（`CombatState.cs`：`_allies.Concat(_enemies)`）。

倍率函数在**非战斗**场合（卡牌库预览）也会被调用，那时没有棋局，
必须返回 0 让卡面显示基础值 —— 所以 `FieldState.HighestBurn` 返回 `decimal`
（`WithMultiplier` 委托签名是 `Func<CardModel, Creature?, decimal>`，
返回 `int` 会 **CS0407**），另提供 `TryHighestBurn(out int)` 给需要整数层数的场合。

### 6.11 只在战斗中显示的卡面括号

引擎已注入条件变量（`CardModel.cs:1379-1387`）：

| 变量 | 含义 |
|---|---|
| `InCombat` | 战斗中 |
| `IsTargeting` | 已指定目标 |
| `OnTable` | 在 Hand/Play 牌堆 |
| `TargetType` | 目标类型 |

```
"…获得1{energyPrefix:energyIcons(1)}。{InCombat:\n（获得{CalculatedEnergy:energyIcons()}）|}"
```

原版 15+ 张卡都用这个（`BARRAGE` `BODY_SLAM` `FINISHER` `GOLD_AXE`…）。

### 6.12 百分比格式化

| 指令 | 公式 | 配对值 | 适用 |
|---|---|---|---|
| `percentMore()` | `(v-1)×100` | `1.5` | 受伤/伤害**增加** |
| `percentLess()` | `(1-v)×100` | `0.5` | 受伤/伤害**减少** |

- **`%` 号要自己写在文本里**：原版是 `[blue]{DamageDecrease:percentLess()}%[/blue]`
- 选错方向会显示成 `-50`
- 例：`SplashRatio = 0.5`（造成 50% 伤害）→ 用 `percentLess()`

### 6.13 燃烧特例

- **不可叠加、取层数最高值**、每回合不衰减
- 施加一律走 `SpellCmd.ApplyBurn`（内部走 `BurnPower.ApplyAbsolute`），
  **不要**直接 `PowerCmd.Apply<BurnPower>`
- 应用动作本身算数 → 无论层数是否变化都无条件触发 `WizardEvents.BurnApplied`
  （引擎的 `AfterPowerAmountChanged` 在 `offset == 0` 时不发，见 `PowerCmd.cs:247`）

### 6.14 冻结的实现要点

- 登记点：**敌人回合结束**（敌人出手后、回合真正结束前），读到的 `NextMove` 是刚执行的招
- 掉层点：同一分支、**紧跟登记之后**
- 拦截：Harmony Prefix on `MonsterModel.RollMove`，反射写 `NextMove`，`return false`（不推进状态机）
- **登记活得比能力久** → 绝不能用 `HasPower` 判断登记有效性（曾因此让 1 层完全失效）
- **必须每回合重新登记** → 加"已有登记就跳过"的优化会让 N 层退化成 1 层
- 眩晕 `STUNNED` 必须放行

### 6.15 Harmony 补丁应用

`Entry.ApplyPatches` **逐个类** `CreateClassProcessor(type).Patch()` + 各自 try/catch。
**不能直接 `PatchAll`** —— 一个补丁解析失败会抛异常、中断整个 `Initialize`
（表现为"改了但毫无变化"）。

- `Patch()` 返回**空列表**表示"类解析到了但一个方法都没打上"（静默无效），要当失败报出
- **Harmony 无法解析 Godot 的 virtual 生命周期方法**（如 `_Ready`）→ 补丁目标要挑
  **类型唯一、非虚、签名无歧义**的方法
- 启动日志里的 `[Wizard] 补丁已应用：…` 与"补丁汇总"必须看

### 6.16 能量表盘 `_particles` 为 null → 战斗开局不抽牌

`NParticlesContainer._particles` 是 `[Export]` 字段、C# 里没初始化式，
而 `Restart()`/`SetEmitting()` 无条件访问 `_particles.Count` → NRE。
该 NRE 出现在 `CombatManager.SetupPlayerTurn` 的 `ResetEnergy()` 里、**抽牌之前**，
掀掉整个 turn loop。

**已修**：`Patches/ParticlesContainerGuard.cs`（Prefix on `Restart`/`SetEmitting`，
反射补空数组）。

### 6.17 先古替换：**用 BaseLib 的扩展点，不要自己写 Harmony**

⚠️ **本节早期结论（"需要给两张静态表写 Harmony 补丁"）已被推翻。**
BaseLib 3.4.7 已经自己给那两张表打好补丁了，mod 侧只要实现三个扩展点：

| 需求 | 扩展点 | 写在哪 |
|---|---|---|
| 初始**牌**换先古牌（古老牙齿） | `ITranscendenceCard` | **被替换的那张初始牌**上 |
| 初始**遗物**换升级遗物（欧洛巴斯之触） | `CustomRelicModel.GetUpgradeReplacement()` | **初始遗物**类上 |
| 尘封魔典给哪张卡 | `ITomeCard` | **被给予的那张先古牌**上 |

```csharp
// ① 古老牙齿：火球术 → 落日
public class Fireball : WizardSpellCard, ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<Sunset>();
}

// ② 欧洛巴斯之触：魔法卷轴 → 死海古卷
public class SpellScroll : ArcaneRelicModel
{
    public override RelicModel? GetUpgradeReplacement() => ModelDb.Relic<DeadSeaScrolls>();
}

// ③ 尘封魔典给「远古残章」
public class AncientFragment : WizardCardModel, ITomeCard
{
    public CharacterModel TomeCharacter => ModelDb.Character<WizardCharacter>();
}
```

**BaseLib 内部是怎么接的**（读 BaseLib 反编译产物确认）：

| BaseLib 补丁 | 手法 |
|---|---|
| `ArchaicToothTranscendenceUpgradesPatch` | 对原版 `ArchaicTooth.TranscendenceUpgrades` 静态属性加 **`[HarmonyPostfix]`**，扫描 `ModelDb.AllCards` 里所有 `ITranscendenceCard` 并进 `__result` |
| `StarterUpgradePatches` | 对 `TouchOfOrobas.GetUpgradedStarterRelic` 加 **`[HarmonyPrefix]`**：初始遗物若是 `CustomRelicModel`，取 `GetUpgradeReplacement()`（**返回 null 才回落**到原版硬编码表 → `Circlet`） |
| `DustyTomePatch` | 对 `DustyTome.SetupForPlayer` 加 **`[HarmonyPrefix]`**：扫所有 `ITomeCard` 按 `TomeCharacter` 归组，**该角色有一组就直接接管**（返回 false，原版逻辑整段跳过） |

> **「尘封魔典只给远古残章」正是靠 ③ + ① 一起成立的**：
> ③ 让巫师这组里只有「远古残章」，随机池退化成唯一解；
> ① 让「落日」进了 `TranscendenceCards`，从而被原版筛选条件
> `!ArchaicTooth.TranscendenceCards.Contains(c)` 排除。
> 两条路径互不干扰，**不需要单独去"把落日移出魔典池"**。

> 📌 **缓存时机不成问题**：`TranscendenceUpgrades` 那段扫描有 `if (_customTranscendence == null)` 的一次性缓存，
> 但它只在**游戏内**（先古选项 / 魔典生成）首次访问，那时 `ModelDb` 早已初始化完毕。
> 若日后发现扫不到新卡，才需要考虑这个缓存。

**原版那两张表的原始结构**（供排查用，`ArchaicTooth.cs:26`、`TouchOfOrobas.cs:29`）：
两者都是**表达式体属性**（每次访问新建字典，不是 `static readonly` 字段）——
所以补丁必须挂 getter 或改写返回值，不能"拿引用改一次"。
`ArchaicTooth` 的判定链是
`GetTranscendenceStarterCard`（卡组里第一个命中该表的牌）→ `AfterObtained` → `CardCmd.Transform`，
且替换时会**继承初始牌的升级状态**（`if (starterCard.IsUpgraded) CardCmd.Upgrade(...)`）与 `Enchantment`。

> ⚠️ 由此推得：初始套牌里是**未升级**火球术，所以这样换出来的「落日」**不带升级**。
> 要改的话得在自己的 `GetTranscendenceTransformedCard` 里主动 `CardCmd.Upgrade`。

---

### 6.18 施加动作 vs 数值变化：用 `BeforePowerAmountChanged`

两个钩子的**实际**行为（别只看名字）：

| 钩子 | 何时发 | 位置 |
|---|---|---|
| `BeforePowerAmountChanged` | **无条件**发（施加动作本身） | `PowerCmd.cs:231`（ModifyAmount）、`PowerCmd.cs:124`（Apply） |
| `AfterPowerAmountChanged` | **仅当 `modifiedOffset != 0`** | `PowerCmd.cs:247`（有 `if` 守卫） |

⚠️ `AfterPowerAmountChanged` 的 XML 注释写的是"after a power's amount is changed"，
看起来像"每次施加都发"，但**实现里有 `if ((int)modifiedOffset != 0)`** ——
"敌人已有 3 层易伤、再给 3 层"这种层数不变的施加**不会**触发它。

**所以凡语义是"施加动作本身算数"的效果**（例：「全知形态」按**种类**计数，
同种类只需种一次），都必须用 `BeforePowerAmountChanged`。

**两个分支的初始化时机不同，这是最坑的地方**：

```csharp
// Apply 分支（新建实例）：此时 power.Owner 还是 null！
//   要等 ApplyInternal(target, ...) 才赋值
await Hook.BeforePowerAmountChanged(combatState, power, amount, target, applier, cardSource);

// ModifyAmount 分支（已存在的实例）：power.Owner 已有值
await Hook.BeforePowerAmountChanged(combatState, power, offset, owner, applier, cardSource);
```

→ **不要用 `power.Owner` 判断阵营**，要用钩子显式传进来的 `target`（接受者）。
签名：`BeforePowerAmountChanged(PowerModel power, decimal amount, Creature target, Creature? applier, CardModel? cardSource)`。

另外记得滤掉 `amount <= 0`：递减/移除也会走这个钩子，那不算"施加"。

### 6.19 普通字段要自己处理存档与克隆

`OmniscientFormPower._appliedThisTurn` 是个 `HashSet<ModelId>` 普通字段 ——
**不在存档里，也不会自动清空**。Save&Load 会克隆能力实例，
于是重进后那些种类仍被认为"本回合已给过" → 本回合剩余时间再也无法触发。

修法：重写 `AfterCloned()` 里 `Clear()`（字段是 `readonly`，只能 `Clear()` 不能重新赋值）。

```csharp
protected override void AfterCloned()
{
    base.AfterCloned();
    _appliedThisTurn.Clear();
}
```

> 取舍：清空是**安全**方向 —— 最坏情况只是同一种类在本回合被重复触发一次，
> 而"该触发却不触发"是硬失效。凡"每回合/每场战斗"的临时状态都按这个原则处理。

### 6.20 让卡面显示「额外结算 N 次」

照抄原版「终结技」`Finisher`：

```csharp
// ① 声明一个 CalculatedVar（不是 CalculatedDamageVar —— 这个不是伤害）
new CalculatedVar("CalculatedHits")
    .WithMultiplier((CardModel card, Creature? _) => 数出次数),

// ② 读取
int hits = (int)((CalculatedVar)DynamicVars["CalculatedHits"]).Calculate(target);

// ③ 文案：包在 InCombat 里，非战斗不显示
// zhs: …{InCombat:\n（额外结算{CalculatedHits:diff()}次）|}
// eng: …{InCombat:\n(Resolves {CalculatedHits:diff()} additional {CalculatedHits:plural:time|times})|}
```

`{CalculatedHits:plural:time|times}` 是英文复数（见 §6.12）。
与 `{CalculatedDamage:diff()}` 的区别：这个渲染的是**普通数字**，不是伤害值。

⚠️ **`CalculatedVar` 有硬前置变量，漏了会在"创建卡牌"时崩**：

```
ERROR: KeyNotFoundException: The given key 'CalculationBase' was not present in the dictionary.
  at DynamicVarSet.get_CalculationBase()
  at CalculatedVar.GetBaseVar()
  at CalculatedVar.UpdateValues()
  at CalculatedVar.SetOwner()
  at DynamicVarSet.InitializeWithOwner()
  at CardModel.DeepCloneFields()
  at AbstractModel.MutableClone_Patch1()
  at CardModel.ToMutable()
  at CombatState.CreateCard(...)
  at DevConsole...CardConsoleCmd.Process_Patch1(...)
```

`CalculatedVar.SetOwner` → `UpdateValues` → `GetBaseVar()` 会去取
`DynamicVars.CalculationBase`，所以**即使卡面根本不显示这两个值，也必须声明**：

```csharp
new CalculationBaseVar(0m),     // ← 倍率算式的"基数"
new CalculationExtraVar(1m),    // ← 每单位倍率加多少
new CalculatedVar("CalculatedHits").WithMultiplier(...),
```

原版「终结技」`Finisher` 同样声明了这两个。

> ⚠️ 这个崩溃**只在 `ToMutable()` 时爆**（所以是"控制台加卡/进战斗时崩"，
> 而游戏启动时不崩）—— 因为 `InitializeWithOwner` 是在 `DeepCloneFields` 里跑的。
> 静态检查看不出来，必须实际加一张进战斗。

### 6.21 `TargetType.Self` 的群体攻击牌拿不到预览目标

**症状**：卡面动态值（`CalculatedVar` 倍率）在手里和拖拽时**都**算不出来，
永远显示 `CalculationBase` —— 而实际伤害是对的。

**根因**（`NCard.cs:872` 取 `_previewTarget ?? Model.CurrentTarget`）：

| 路径 | 触发条件 | 会设预览目标吗 |
|---|---|---|
| `SingleCreatureTargeting` | `AnyEnemy` / `AnyAlly` | ✅ `Connect(CreatureHovered)` → `SetPreviewTarget` |
| `MultiCreatureTargeting` | 其余（含 **`Self`**、`AllEnemies`） | ❌ 只调 `ShowMultiCreatureTargetingVisuals()` |

原版「欺凌」`Bully` 是 `AnyEnemy`，所以"手里显示基础值、拖出来显示动态值"
是天然的；而「落日」是 `Self`（"对所有敌人"靠 `TargetingAllOpponents`，
不需要选目标），**引擎从不给它设预览目标** → 倍率恒返回 0。

**修法**：`Patches/SelfTargetingPreviewPatch.cs` —— 前缀拦
`NCardPlay.ShowMultiCreatureTargetingVisuals`（鼠标拖进 Play Zone 时触发），
对 `TargetType.Self` **且** `CardType.Attack` 的牌补
`SetPreviewTarget(HittableEnemies[0])`。

- 必须用**前缀**：原方法紧接着就 `UpdateVisuals(...)`，之后补目标就晚了
- 只补 `Self + Attack`，避免影响纯自增益牌（它们的倍率若对 target 敏感，
  补目标反而会显示错误预览）
- `CardNode` 是 `protected` 属性，用 `AccessTools.Property` 取

> 打了这个补丁后，`CalculatedVar` 的倍率函数就能**用 `target != null`
> 判断"是否处于拖拽瞄准态"** —— 即 `FieldState.HighestBurnForPreview` 的写法。

### 6.22 自定义角色场景：`GetNode<T>` 的**类型**不匹配会静默毁掉 `_Ready`

**症状**（联机专属）：火堆选完选项后卡住、**选项不消耗 → 可无限重复选**。
单人局完全正常。

**日志里有两个异常，第二个才是误导人的那个**：

```
① ERROR: System.InvalidCastException: Unable to cast object of type 'Godot.Control'
          to type 'MegaCrit.Sts2.Core.Nodes.Combat.NSelectionReticle'.
     at Godot.Node.GetNode[T](NodePath path)
     at NRestSiteCharacter._Ready()

② ERROR: System.NullReferenceException
     at NRestSiteCharacter.ShowSelectedRestSiteOption(RestSiteOption option)
     at NRestSiteRoom.OnAfterPlayerSelectedRestSiteOption(...)
```

**根因链**：`NRestSiteCharacter._Ready()` 开头是**无保护**的一串取节点：

```csharp
_controlRoot      = GetNode<Control>("ControlRoot");
Hitbox            = GetNode<Control>("%Hitbox");
_selectionReticle = GetNode<NSelectionReticle>("%SelectionReticle");  // ← ①抛在这
_leftThoughtAnchor  = GetNode<Control>("%ThoughtBubbleLeft");         // ← 没执行到
_rightThoughtAnchor = GetNode<Control>("%ThoughtBubbleRight");        // ← 没执行到
```

① 抛异常 → **`_Ready` 整段中止** → 两个思维气泡锚点保持 `null`；
② 处 `GetRestSiteOptionAnchor()` 返回 null → `null.GlobalPosition` → NRE。

**为什么只有联机暴露**：`OnAfterPlayerSelectedRestSiteOption` 第一行就是
`if (_runState.Players.Count <= 1) return;` —— 单人局根本不走这条路径。

**修法**：`%SelectionReticle` **必须是原版场景的实例**，不能是裸 `Control`：

```
[ext_resource type="PackedScene" path="res://scenes/ui/selection_reticle.tscn" id="3_wizreticle"]
[node name="SelectionReticle" parent="ControlRoot" instance=ExtResource("3_wizreticle")]
```

原版 `scenes/rest_site/characters/*.tscn` 的 5 个角色场景全都是 `instance=` 写法。

> ⚠️ **引用时不要带 uid**。原版那条是
> `uid="uid://bgy88bk44xxvk" path="res://scenes/ui/selection_reticle.tscn"`，
> 但那个 uid 的映射在**原版 pck** 里，mod 的 pck 没有 ——
> Godot 解析 `ExtResource` 时 uid 优先于 path，跨 pck 可能解析失败。
> 观者 mod 引用同一场景时用的是**纯 path**，照它写。

> 📌 **通用教训**：给自定义角色写 `CustomXxxPath` 场景时，
> 凡是 `_Ready` 里以 `GetNode<T>("%X")` 取用的节点，
> **只要 T 是具体的 C# 类型（而不是 `Control`）就必须 `instance=` 原版场景**。
> 而且 `_Ready` 没有 try/catch —— 任何一处类型不符都会让**其后所有**初始化静默失效，
> 报错点与出错点可能隔着几十行，极易误判。

---

### 6.23 多人不同步事故（2026-09-24，**已定位，非代码 bug**）

> **✅ 根因（用户确认）：两台机器的 mod 版本不一致。**
> 当天最后一次改动动过「凝神」`ConcentratePower`，
> 一方跑了新代码、另一方跑了旧代码，于是两人的 `凝神` 效果不同 ——
> 客户端每次消耗给的法术增益比主机多 1。
>
> 这正好解释了下面所有"代码上说不通"的现象：
> **同一份静态代码不可能产生 ±1 的差值**，
> 因为 `ConcentratePower.Amount = 2` 时它一次给 +2、给不出 +1。
> 差值只能是"两侧跑的不是同一份实现"。
>
> 📌 **通用教训**：`HandshakeManager` 只校验它认为"gameplay relevant"的 mod
> **版本号 / 哈希**；两边的 mod 只要版本号相同（或校验口径不一致），
> 代码内容不同也不会被拦下。**改完代码后必须确认联机双方都换成新包。**

> 日志：`%APPDATA%\SlayTheSpire2\logs\godot.log`。事故行：15931 / 15945（首次）、
> 18668 / 18753（复现）。结果都是主机 `SteamHost` 主动踢掉客户端，
> `Disconnecting peer 76561199508841737, reason: StateDivergence`，回主菜单。

#### 6.23.1 引擎的校验和机制

- `ChecksumTracker.GenerateChecksum(context, action)`：每次动作结束（以及回合阶段切换）
  生成一个**递增 id** 的校验和。客户端发给主机，主机逐 id 比对，
  不等就 `StateDivergence` → 踢人（`ChecksumTracker.cs:203-215,151`）。
- 校验和的内容是 `NetFullCombatState`：**生物 HP/格挡/能力(id+Amount)**、
  玩家 能量/星星/金币/5 个牌堆/**遗物/药水/RNG 计数器**、
  `nextChoiceIds` / `nextRewardIds` / `lastExecutedActionId` / `lastExecutedHookId`。
- ⚠️ **能力只算 `Amount`，不算 `DynamicVars`**（`NetFullCombatState.cs:409-416`）。
  所以"只改了展示用 DynamicVar"不会报不同步，**改了 `Amount` 才会**。
- 主机会把**双方的完整状态转储**打进日志（`LOCAL STATE DUMP` / `REMOTE STATE DUMP`），
  这是定位此类问题的第一手证据 —— **先读转储再猜**。

#### 6.23.2 两次事故的确证事实

| 项 | 第一次 | 第二次（稳定复现） |
|---|---|---|
| 分叉点校验和 id | **375** | **83** |
| 上下文 | `PlayCardAction CARD.WIZARD-WATCH_FIRE index 54` | `PlayCardAction CARD.WIZARD-WATCH_FIRE index 37` |
| 本地(主机)哈希 | `3298334217` | `889416099` |
| 远端(客户端)哈希 | `4083867009` | `261472741` |
| 前一个 id | 374 双方一致（凝神） | 81/82 双方一致（凝神 / 防御） |

| 项 | 值 |
|---|---|
| 主机 / 客户端 | `76561199385623943` / `76561199508841737` |
| 双方角色 | **都是** `CHARACTER.WIZARD-WIZARD_CHARACTER`（双巫师） |
| 游戏 / 分支 | `v0.111.0` / `PublicBeta`，Hash `2211597704`（**双方一致**） |
| 模组差异 | 主机多一个 `QuickSLButton-0.1.0`（非 gameplay），`HandshakeManager` 明确放行 |

**两次都是两份状态转储逐行比对后，唯一差异只有一行**（脚本 diff，153 行全等）：

```
第一次  主机 : Power POWER.WIZARD-SPELL_POWER_POWER Amount: 19
        客户端: Power POWER.WIZARD-SPELL_POWER_POWER Amount: 20
第二次  主机 : Power POWER.WIZARD-SPELL_POWER_POWER Amount: 12
        客户端: Power POWER.WIZARD-SPELL_POWER_POWER Amount: 13
```

**完全相同**的部分（因此可以排除）：

- 双方 HP / MaxHP / 格挡
- 全部其它能力（含 `CONCENTRATE_POWER Amount: 2`、`PYROMANIAC_POWER`、
  `VIGOR_POWER`、`ANCIENT_FRAGMENT_POWER` …）
- 所有敌人的全部能力（含 `BURN_POWER`、`CHILL_POWER`、`PARALYSIS_POWER`）
- 5 个牌堆的**每一张牌**（含 `Keywords`、`Energy Cost` 覆盖、`Floor`）
- 遗物、药水、金币、能量
- **全部 RNG 计数器** → **不是 RNG 分叉**
- `Choice IDs` / `Reward IDs` / `Last executed action ID`

#### 6.23.3 为什么"±1"这个数字就是根因的指纹

`法术增益` 只有两个来源：

1. `CalmMind.OnPlay` → `Apply<SpellPowerPower>(…, 1)` —— 固定 **+1**
2. `ConcentratePower.AfterCardExhausted` → `Apply<SpellPowerPower>(…, max(Amount,1))`

事故当下 `CONCENTRATE_POWER Amount = 2`（两份转储都证实），
**一次触发应该给 +2**。可是两边只差 **1**。

> 这个 ±1 无法用"同一份代码在两侧跑出不同结果"解释：
> 要么它给 2、要么它不给，**给不出 1**。
> 唯一自洽的解释就是 **两侧执行的是不同版本的 `凝神`**
> —— 旧版每次给 1、新版按层数给 2。用户随后确认正是如此。

`Hook.AfterCardExhausted` 的唯一调用点是 `CardCmd.Exhaust`（`CardCmd.cs:246`）；
打出带 `Exhaust` 词条的牌会走到它（`CardModel.cs:1992-1999`）。
`ConcentratePower` 当时确实正常触发（否则 `SpellPower` 不会同时增长）。

#### 6.23.4 排查过程中排除掉的方向（留作参考，**均非本次根因**）

- **RNG 分叉** —— 全部 RNG 计数器逐位相同，排除。
- **`SpellCmd.ApplyBurn` 的"条件短路"** —— `BurnPower.ApplyAbsolute` 在
  `现值 >= 请求值` 时直接 return、不碰引擎（日志里就是"现值=3 请求=1 无需改动"）。
  这确实会让**引擎钩子的派发次数取决于当前层数**，是 lockstep 的通用隐患，
  但本次两侧层数相同、短路行为对称，所以**不是本次根因**。
- **`WizardEvents.BurnApplied` 是 static 事件、订阅者是能力实例** ——
  退订漏一次会让调用列表长度两侧不同。本次两侧 `VIGOR_POWER` 完全一致，排除。
- **`SpellIgnoresStrengthPatch` 等 Harmony 补丁** —— 本次日志未见相关差异。

#### 6.23.5 结案结论

**这不是 mod 的代码 bug，是联机双方 mod 版本不一致。**
不需要改任何游戏逻辑。

> 📌 **操作要求**：改动任何卡牌/能力代码后，
> **联机双方必须同步替换 `Wizard.dll` + `Wizard.pck`**，
> 否则 `凝神` 这类"实现被改过的效果"会以 ±1 的形式累积成不同步并断线。
> 排查此类问题的最快路径：**先 diff 两份状态转储**（`LOCAL` / `REMOTE STATE DUMP`），
> 差异落在哪个 `Power` / 哪个牌堆上，就直接指向对应的那部分代码。

### 6.24 ⚠️⚠️ 能力「不可叠层」的固定病根：`StackType` 与 `Amount` 脱节

**这是本 mod 出现频率最高的一类 bug（已犯 5 次）。**
症状都是同一句话：**"开两张 XX，效果还是只有一张。"**

#### 6.24.1 三种病态写法（都表现为"不可叠层"）

```csharp
// ① 声明 Single —— 引擎直接拒绝累加，永远只有 1 层
public override PowerStackType StackType => PowerStackType.Single;

// ② 声明 Counter（层数确实在累加），但效果里硬编码常量、从不读 Amount
public override PowerStackType StackType => PowerStackType.Counter;
...
await PowerCmd.Apply<SomePower>(ctx, target, 1m, Owner, null);   // ← 写死 1m
```

② 最阴险：**能力图标上的数字会从 1 变成 2、看起来"叠上了"，
但实际效果完全没变** —— 白白累加一个不起作用的数字。

```csharp
// ③ 【2026-10-04 新增】读了 Amount、循环也对，但循环里施加的是"取高值"型效果，
//    且每次只请求 1 —— 于是 N 次请求被取高值吃成 1 次。
public override PowerStackType StackType => PowerStackType.Counter;
int hits = Amount;                       // ✅ 读了 Amount
for (int i = 0; i < hits; i++)           // ✅ 循环 N 次
{
    await CreatureCmd.Damage(...);        // ✅ 伤害叠加正确
    await SpellCmd.ApplyBurn(ctx, target, 1m, Owner, null);   // ❌ 每次只请求 1 层
}
```

③ 的隐蔽之处：**伤害是对的**（所以"伤害没问题"会让人以为整体没问题），
只有"取高值"型的效果（燃烧）不对 ——
`BurnPower.ApplyAbsolute` 里 `current >= desired` 时直接返回，
所以**请求 1 层 N 次，结果仍是 1 层**。

> 📌 **实测记录**：3 张「燃烧之魂」+「火球术」，伤害正确但燃烧只到 2 层。
> 日志逐条对得上：
> ```
> 第1段 ① 请求1 → 写入1    ② 请求1 → 无需改动  ③ 请求1 → 无需改动
> 第2段 ④⑤⑥ 请求1 → 全部"无需改动"（现值仍 1）
> 火球术 ⑦ 请求2 → 1 -> 2    ← 火球术自己的 2 层把结果盖成 2
> ```
> 修法：循环里改成请求 `hits` 层。

> 🔍 **判据**：循环里"每次施加"的那个量，必须**随 `Amount` 缩放**。
> 若某效果是"取高值/不叠加"型（燃烧、以及一切 `ApplyAbsolute` 语义的东西），
> 那么"循环 N 次、每次 +1"**等价于只加 1 次** ——
> 此时应当**一次请求 N**，而不是循环 N 次各请求 1。
> 换句话说：**叠加要靠"请求量"承载，不能靠"请求次数"承载。**

#### 6.24.2 唯一正确写法：把值直接放进 `Amount`，让引擎累加

```csharp
public override PowerStackType StackType => PowerStackType.Counter;
private decimal PerTrigger => Math.Max(Amount, 1);   // 兜底，避免为 0 时退化成"不触发"

await PowerCmd.Apply<SomePower>(ctx, target, PerTrigger, Owner, null);
```

引擎的叠加本来就是**加算 offset**（`PowerCmd.ModifyAmount` → `SetAmount(Amount + offset)`，
见 §6.3），所以"打第二张"天然让 `Amount` 由 1 变 2，**不需要自己维护任何变量**。

> ⚠️ 不要另建一个 `DynamicVar` 当"真实值"、再在 `AfterPowerAmountChanged` 里同步 ——
> 那是 §6.10 那套"展示用变量"的做法，用在**效果值**上会引入两类新问题：
> 存档/克隆后不同步（§6.19）、以及"图标数字和实际效果对不上"。
> **效果值就该是 `Amount` 本身。**

#### 6.24.3 已修复清单（改动都是单点：`Single`→`Counter` 或 `1m`→`Amount`）

| 能力 | 原病态 | 修法 |
|---|---|---|
| `AncientFragmentPower` | `Single` | → `Counter`，`1 + 0.25×Amount×种类数` |
| `FrostWallPower` | `Single` | → `Counter`，冻结/寒冷按 `Amount` 缩放 |
| `ConcentratePower` | `Counter` 但写死 `1m` | → 按 `Amount` 给层 |
| `PyromaniacPower` | `Counter` 但写死 `2m` | → `Amount` = 每次给的活力 |
| `AlternatingCurrentPower` | `Single` **且**写死 `1m` | → `Counter`，每次给 `Amount` 层 |
| `AsceticismPower` | `Single`（**2026-10-04 才修**，陈年 bug） | → `Counter`，每层各追加 1 组卡牌奖励 |
| `BurningSoulPower` | `Single`（**2026-10-04 修**，曾被我判为"合法的 Single"） | → `Counter`，每次攻击追加 `Amount` 段火焰伤害 + `Amount` 层燃烧 |

> 📌 **`AsceticismPower` 是第 6 次、也是最久没被发现的一次。**
> 它不涉及数值，只是"战斗结束后多给一组卡牌奖励"，
> 所以没有"数字对不上"这种显眼症状 —— 表现仅仅是
> **打两张「修行」也只给一组奖励**，很不容易注意到。
>
> **教训**：这个坑不只发生在"数值型"能力上。
> **只要效果的"量"随层数变化**（哪怕量是"几次"、"几组"、"几张"），
> 就必须 `Counter` + 读 `Amount`。
> 判据是 **"有没有'更强'的概念"**，而不是"有没有数字"。

#### 6.24.4 后续纪律

- 新增任何"可叠层"能力时，**先写 `StackType`，再立刻确认效果表达式里出现了 `Amount`**。
- 单纯"层数只影响显示、不影响效果"的能力，**不应该**声明 `Counter` ——
  那只会让人误以为它可叠层（用 `Single` 或 `None`）。
- **`Single` 的合法用途只有"二元开关"**：有/没有，没有"更强"的概念。
  本项目当前合法的 `Single` **只剩两个**（2026-10-04 起），
  改代码时若发现别的能力也想用 `Single`，先回答"它变强的方式是什么"：
  | 能力 | 为什么 `Single` 是对的 |
  |---|---|
  | `BurnImmunityPower` | 免疫是布尔状态，重复获得没有意义 |
  | `CirculationPower` | 效果固定（扩大电流外溢的候选池），不随层数缩放 |

  > 📌 **`BurningSoulPower` 曾是这张表里的第三个，2026-10-04 被移出。**
  > 当时的理由是"效果固定（每次攻击追加等量火焰伤害），不随层数缩放" ——
  > 听起来成立，但那是**把"当前实现"当成了"设计上限"**。
  > 用户随后明确："每次攻击追加 n 段，打一张为 1，后续打多张可叠层"
  > ⇒ 它有"更强"的概念，属于 `Counter`。
  >
  > **教训**：用 `Single` 前别只问"它现在的实现会不会随层数变"，
  > 要问 **"它是否**<b>应该</b>**随层数变"**。
  > 前者的答案会被现有代码带偏，后者才是设计意图。
- 回归验证：`grep` 所有 `StackType => PowerStackType.Counter` 的能力，
  逐个确认其效果路径读到了 `Amount`。可用下面这条粗筛：

  ```powershell
  Get-ChildItem src\Scripts\Powers\*.cs |
    Select-String -Pattern 'StackType => PowerStackType.Counter' -List |
    ForEach-Object { $_.Path }
  # 再对每个文件人工确认 Amount 是否出现在效果里（不是只在注释/Display 变量里）
  ```

---

### 6.25 X 费卡：`HasEnergyCostX` + `ResolveEnergyXValue()`

「焚尽」`BurnToAshes` 是本 mod 第一张 X 费卡。写法照抄原版
「串刺」`Skewer`（X 费攻击）、「挽歌」`Dirge`（X 费技能）、
「萎靡」`Malaise`（X 费 + 升级 X+1）。

**三件套，缺一不可：**

```csharp
// ① 声明 X 费 —— 引擎才会把费用显示成 X，并让 ResolveEnergyXValue() 可用
protected override bool HasEnergyCostX => true;

// ② 构造函数 baseCost 传 0（这是 X 费卡的"基数"，不是实际费用）
public BurnToAshes() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

// ③ OnPlay 里取值
int x = ResolveEnergyXValue();
```

> ⚠️⚠️ **绝不要自己去读能量**（如 `Owner.PlayerCombatState.Energy`）。
> `ResolveEnergyXValue()` 内部走的是
> `Hook.ModifyXValue(CombatState, this, EnergyCost.CapturedXValue)`
> （`CardModel.cs:1113-1124`），因此「化学X」`ChemicalX` 这类
> **"X 值 +N"的遗物会自动生效**。自己读能量会静默漏掉这些修正。
> 另外它捕获的是**打出那一刻**的 X，所以不要缓存到字段里跨回合用。

**升级写成 "X+1"**，用 `IsUpgraded` 分支而不是 DynamicVar：

```csharp
int x = ResolveEnergyXValue();
if (IsUpgraded) { x++; }      // 照抄 Malaise.cs:34-38
...
protected override void OnUpgrade() { }   // 无 DynamicVar 可升，留空
```

对应本地化写 `X{IfUpgraded:show:+1}`（原版「萎靡」就是这个写法）：

| | 文案 |
|---|---|
| zhs | `给予全体敌人X{IfUpgraded:show:+1}层[gold]燃烧[/gold]。` |
| eng | `Apply X{IfUpgraded:show:+1} [gold]Burn[/gold] to ALL enemies.` |

> 为什么不用 `{IfUpgraded:show:X+1\|X}` 那种写法：
> 两种在引擎里都能工作，但 `X{IfUpgraded:show:+1}` 与「萎靡」逐字一致，
> 升级前后都有 X，读者一眼能看出"X 在，只是 +1"。

**验收方式**：用 §2.2c 的 IL 校验直接确认产物里
`get_HasEnergyCostX` 返回 `ldc.i4.1`（true），
且 `OnPlay` 状态机里依次出现
`ResolveEnergyXValue()` → `get_IsUpgraded()` → 两个效果调用。

---

### 6.26 打出牌时的钩子时序：`BeforeCardPlayed` **先于**伤害结算

决定"某个效果是**先挂上**还是**后挂上**"的唯一依据。
「大寒波」<see cref="ColdWave"/> 就是靠这个让本回合的攻击**当次**吃到寒冷加成。

**引擎里"打出一张牌"的顺序**（`CardModel.Play`）：
```
await Hook.BeforeCardPlayed(combatState, cardPlay);   // CardModel.cs:1926
...
Task task = OnPlay(branchingPlayerChoiceContext, cardPlay);  // :1933  ← 伤害在这里结算
await branchingPlayerChoiceContext.AssignTaskAndWaitForPauseOrCompletion(task);
...
await Hook.AfterCardPlayed(combatState, choiceContext, cardPlay);   // :1965
```

| 钩子 | 相对伤害 | 典型用途 |
|---|---|---|
| **`BeforeCardPlayed`** | **之前** | 需要"当次就生效"的增益/减益（「大寒波」挂寒冷） |
| `AfterCardPlayed` | 之后 | 需要读"这张牌结算结果"的效果（原版「湮灭」`Oblivion` 结算末日） |
| `AfterCardPlayedLate` | 更晚 | 要排在所有 `AfterCardPlayed` 之后 |

> ⚠️ **别用 `AfterCardPlayed` 去挂"本次伤害要吃到的加成"** ——
> 那时伤害已经结算完了，只有**之后**的牌能吃到，与设计预期差一张牌。
> 这是"看着对、实际差一拍"的典型错误，光看牌面文案看不出来。

**参考实现**：
- 原版「腐蚀波」`CorrosiveWavePower` → `AfterCardDrawn`
  （抽牌即上毒，同样在"牌的结算"之前，所以当次也吃得到）
- 原版「湮灭」`OblivionPower` → `BeforeCardPlayed` **记计划** +
  `AfterCardPlayed` **结算**（用内部 `Dictionary<CardModel,int>` 记住
  "这张牌打出前有几层"）
- 本 mod「大寒波」`ColdWavePower` → `BeforeCardPlayed` 里**立刻 apply**。
  **不需要** `Oblivion` 那本字典，因为 apply 没有延后：
  在 `OnPlay` 之前读到的 `Amount` 就是"这张牌生效前"的层数。

#### 6.26.1 ⚠️⚠️ "这张牌不吃自己提供的加成" ≠ "完全跳过这张牌"

这是「大寒波」实测踩到的坑，**很容易想当然写错**。

**错误写法**（第一版）：
```csharp
if (cardPlay.Card is ColdWave) return;   // ❌ 让「大寒波」完全不触发寒冷
```
想当然的理由是"防止自触发"，但语义错了。

**正确语义**：卡牌提供的加成对它**自己**不生效，但**此前已生效的层数仍然生效**。
期望时序（经用户实测确认）：

| 动作 | 应触发寒冷 | 之后能力层数 |
|---|---|---|
| 打大寒波 A | **0 层**（此时能力还不存在） | 1 |
| 打大寒波 B | **1 层**（来自 A） | 2 |
| 打大寒波 C | **2 层**（来自 A+B） | 3 |

**实现上不需要任何特殊分支**：因为 `BeforeCardPlayed` 在该牌的 `OnPlay`
（把层数加进 `Amount`）**之前**执行，直接读 `Amount` 读到的就是"打之前"的层数 ——
"排除自己、保留过往"自动成立。

> 📌 **通用教训**：需要"排除自身贡献"时，
> 优先找**读取时机天然就在自身生效之前**的钩子，
> 而不是加一个"遇到自己就整个跳过"的分支 ——
> 后者会把"自身贡献"和"自身这个动作"一起丢掉。

---

### 6.27 「本场战斗实际生效了多少」→ 读 `CombatHistory`（⚠️ 要数"施加动作"见 §6.27.1）

「巨焱拳」<see cref="BlazingPunch"/> 一开始要"本场战斗中给予的燃烧层数总和"。
如果口径是"**实际生效的层数**"，那**引擎已经在记录了**，直接读历史即可：

```csharp
using MegaCrit.Sts2.Core.Combat.History.Entries;

CombatManager.Instance.History.Entries
    .OfType<PowerReceivedEntry>()
    .Where(e => e.Power is BurnPower && e.Applier == self)   // 只算"我给的"
    .Sum(e => e.Amount);                                     // 只含实际写入的层数
```

**范本**：原版「死亡之门」<c>DeathsDoor</c>（同一个姿势，只是用 `Any` 问
"本回合给过末日吗"）：

```csharp
CombatManager.Instance.History.Entries.OfType<PowerReceivedEntry>()
    .Any(e => e.HappenedThisTurn(base.CombatState) && e.Power is DoomPower
           && e.Applier == base.Owner.Creature);
```

**`PowerReceivedEntry` 的字段**（`Entries/PowerReceivedEntry.cs`）：
| 字段 | 含义 |
|---|---|
| `Power` | 被施加的能力**实例**（可用 `is BurnPower` 判类型） |
| `Amount` | 本次**实际写入**的层数 |
| `Applier` | 施加者（`Creature`），用它筛"我给的" |
| （基类）`HappenedThisTurn(state)` | 是否发生在当前回合 |
| （基类）`HappenedLastPlayerTurn(player)` | 是否发生在该玩家上个回合 |

> ✨ **`Amount` 天然只含"实际生效"的层数**：`PowerCmd.ModifyAmount` 只在
> `modifiedOffset != 0` 时才调 `History.PowerReceived`（<c>PowerCmd.cs:242-243</c>）。
> 所以燃烧"取高值"导致没有真正加层时，历史里**不会**有那一条 ——
> 正是设计要的"给予的燃烧层数"口径（没加上去的不算）。

> ⚠️⚠️ **但"只含实际生效"正是「巨焱拳」最终**不**用历史表的原因**（2026-10-01 改）：
> 设计要的口径是"**施加动作**计数"——
> 怪身上已有 2 层燃烧，再打「观火」施加 1 层，层数不变，**但必须计 1**。
> 历史表里没有这条（`offset == 0` 不记录），事后根本无法区分
> "没施加"与"施加了但被取高值吃掉"。
> **所以"取高值导致无变化"的场景必须用累加器，不能用历史表。**
> 详见 §6.27.1。

**卡面直接显示这个总值，不再另起括号**（2026-10-01 改动）：
用引擎自带的 `CalculatedDamageVar`（`CalculatedVar` 的子类），
它的算式就是通用形式 `CalculationBase + ExtraDamage × 倍率`：

```csharp
new CalculationBaseVar(4m),          // 印刷伤害
new ExtraDamageVar(1m),              // ⚠️ 不是 CalculationExtraVar！见 §6.29
new CalculatedDamageVar(ValueProp.Move | SpellProps.For(School))
    .WithMultiplier((CardModel card, Creature? _) => TotalBurnAppliedThisCombat(card)),
```

于是 `n = 4 + 本场累计**施加**的燃烧`，手里直接看到计算后的值，
文案写 `{CalculatedDamage:diff()}`，**结算也走同一个**
`DynamicVars.CalculatedDamage.Calculate(target)` ——
展示与结算天生一致，不会出现"显示一个数、打出来另一个数"。

> ⚠️ **`CalculatedVar` 在非战斗时倍率自动归零**
> （`Calculate` 里有 `CombatManager.Instance.IsInProgress` 判断），
> 所以卡组/奖励界面显示的就是印刷伤害，不需要自己写兼容分支。

---

### 6.27.1 需要"施加动作"计数（而非"实际生效"）时的正解：常驻累加器 + 战斗开始清零

`WizardEvents.BurnApplied` **已经在语义上做对了**：
它由 `SpellCmd.ApplyBurn` 在**所有分支上无条件**触发，
携带的是**请求层数**（不是最终层数），且 `ApplyBurn` 是全部燃烧来源的唯一收口
（`SpellCmd.cs:67-70`）。引擎的 `AfterPowerAmountChanged` 反而做不到
（`offset == 0` 时不发）。

**难的不是"怎么计数"，而是"在哪里复位"。** 两步：

**① 常驻订阅**（不能像「纵火狂」那样靠能力生命周期，因为
"这张牌还没入手时施加的燃烧"也要算）：

```csharp
// Entry.Initialize() 里调一次
BurnTally.Subscribe();          // -= 再 +=，幂等（照抄 PyromaniacPower.AfterApplied）
```

**② 战斗开始清零** —— 卡牌侧拿不到这个钩子，所以用 Harmony 补丁挂在
引擎唯一的"战斗开始"入口上：

```csharp
[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class BurnTallyResetPatch
{
    private static void Postfix() => BurnTally.Reset();
}
```

> 💡 **为什么挂 `BeforeCombatStart`**：它是引擎里唯一的战斗开始入口
> （`Hook.cs:311`），在它之前不可能有本场战斗的燃烧施加 ——
> 清在这里既不会漏也不会误清。
>
> 💡 **失败模式是安全的**：Postfix 只做 `Reset()`。
> 万一补丁没打上（`Entry.ApplyPatches` 会逐个打印成功/失败），
> 最坏结果是**计数跨战斗偏多**，而不是崩溃或数据损坏。
> 所以改完务必看日志里的 `补丁已应用：BurnTallyResetPatch -> 1 个方法`。

**按施加者分表，用 `ConditionalWeakTable` 而不是 `Dictionary`**：
后者会**永久持有** `Creature` 引用，把已离场的敌人/玩家留在内存里。
弱表让条目随对象回收自动消失（值用 `StrongBox<decimal>` 包一层，
因为 `decimal` 是值类型、不能直接当 `TValue`）。

> 📌 **一句话选型**：
> - 要"**实际生效了多少**" → 读 `CombatHistory`（`PowerReceivedEntry`）
> - 要"**施加了多少次/多少层（含被取高值吃掉的）**" → 常驻累加器 + 战斗开始清零

---

### 6.28 「升级 = 多个数值各 +1」（不改词条、不加费用）

「禁书目录」<see cref="MagicalIndex"/> 2026-09-28 的设计改动：
升级**不再移除「消耗」**，而是四种负面效果各 +1 层。

```csharp
protected override void OnUpgrade()
{
    DynamicVars[VulnerableKey].UpgradeValueBy(1m);
    DynamicVars[BurnKey].UpgradeValueBy(1m);
    DynamicVars[ParalysisKey].UpgradeValueBy(1m);
    DynamicVars[ChillKey].UpgradeValueBy(1m);
}
```

> ⚠️⚠️ **不要以为 `PowerVar` 会自己涨。**
> `PowerVar<T>` 继承 `DynamicVar`，而 `DynamicVar` **没有任何**
> "升级步长"机制 —— `UpgradeValueBy` 就是个纯加法
> （`DynamicVar.cs:143-147`：`BaseValue += addend`）。
> 原版也**没有**"一张牌多个 PowerVar 一起升级"的范本可抄。
>
> 所以多值升级必须**逐个显式列出**。要核对升级是否漏项，
> 最省事的办法是数 IL 里 `UpgradeValueBy` 的调用次数：
> 见 §2.2c 的 Mono.Cecil 校验法（`OnUpgrade` 应有 N 次调用，N = 变量个数）。

**"改词条" vs "改数值"是两条不同的路**，别混：
| 升级内容 | 写法 | 范本 |
|---|---|---|
| 加/去**关键字** | `AddKeyword` / `RemoveKeyword` | 原版「杂耍」「蜃景」，见 §6.1 |
| 改**数值** | `UpgradeValueBy` | 绝大多数卡 |
| 改**费用** | `EnergyCost.UpgradeBy(±n)` | 原版 60 张牌 |

---

### 6.29 ⚠️⚠️ `CalculatedDamageVar` 要 `ExtraDamageVar`，**不是** `CalculationExtraVar`

**同一个词根、不同子类，配套变量就不同 —— 声明错了游戏能正常启动、构建也全绿，
只在"卡面刷新"那一刻爆炸。** 2026-10-01 实际踩到。

| 用什么 | 必须配套声明 | 运行时读的键 |
|---|---|---|
| `CalculatedVar`（基类，「降雷」的 `CalculatedHits`） | `CalculationBaseVar` + **`CalculationExtraVar`** | `CalculationExtra` |
| `CalculatedDamageVar`（伤害卡，「巨焱拳」「落日」） | `CalculationBaseVar` + **`ExtraDamageVar`** | `ExtraDamage` |
| `CalculatedEnergyVar`（自定义，见 `ManaDrain`） | `CalculationBaseVar` + `CalculationExtraVar` | `CalculationExtra` |

**原因**：`CalculatedVar.GetExtraVar()` 默认返回 `DynamicVars.CalculationExtra`，
但 **`CalculatedDamageVar` 把它重写成了 `DynamicVars.ExtraDamage`**
（`CalculatedDamageVar.cs` 末尾）。

**症状**（只在把卡放进手牌/拖拽时触发，因为那时才 `UpdateCardPreview`）：
```
System.Collections.Generic.KeyNotFoundException:
  The given key 'ExtraDamage' was not present in the dictionary.
   at DynamicVarSet.get_ExtraDamage()
   at CalculatedDamageVar.GetExtraVar()
   at CalculatedVar.Calculate(Creature target)
   at CalculatedDamageVar.UpdateCardPreview(...)
   at CardModel.UpdateDynamicVarPreview(...)
   at NCard.UpdateVisuals(...)
```
**表现**：控制台 `card WIZARD-XXX hand` 加不进去、卡牌库里点开就报错，
而**其他所有牌都正常** —— 极具误导性，容易怀疑 `[Pool]`、注册或 pck。

> 📌 **为什么构建期发现不了**：`CalculationExtra`/`ExtraDamage` 的取值只在
> `UpdateCardPreview` 里发生，编译与 IL 校验都看不到"运行时字典里有没有这个键"。
> **静态能查的只有"声明了哪些变量"** —— 所以新增/改动 `Calculated*Var` 卡时，
> 务必用 §2.2c 的 IL 法确认 `CanonicalVars` 里的变量**类型名**对不对：
> ```
> newobj ...CalculationBaseVar
> newobj ...ExtraDamageVar          ← 伤害卡要的是这个
> newobj ...CalculatedDamageVar
> ```
>
> 🔍 **最省事的自查**：`new CalculatedDamageVar(` 旁边必须有 `new ExtraDamageVar(`；
> `new CalculatedVar(` 或 `new CalculatedEnergyVar(` 旁边必须有 `new CalculationExtraVar(`。

---

### 6.30 ⚠️ 给**玩家自己**上原版减益 → 引擎会自动"多留一个回合"

**症状**：打出「决心」<c>Determination</c> 后，自身的易伤/脆弱**下个回合不掉层**，
要等到**下下个回合**才掉 1 层。

**根因**在 `PowerCmd.Apply`（<c>PowerCmd.cs:148-151</c>）：

```csharp
if (target.Side == CombatSide.Player && power.Type == PowerType.Debuff)
    power.SkipNextDurationTick = true;      // ← 引擎自动吞掉第一次掉层
```

而 `VulnerablePower` / `FrailPower` / `WeakPower` 都只在
`AfterSideTurnEnd(side == Enemy)` 里 `TickDownDuration`（后者会看这个 skip 标志）。
两个"一回合"叠加，实际就是**两个回合**：

| 时点 | 易伤层数 |
|---|---|
| 回合 N 打出「决心」 | 1（引擎已置 `skip = true`） |
| **回合 N+1 开始** | **1** ← 玩家察觉"没掉层" |
| 回合 N+1 敌方回合结束 | skip 吞掉 → 仍 1 |
| **回合 N+2 开始** | **1** |
| 回合 N+2 敌方回合结束 | → 0 |

**这是引擎的刻意设计**（`SkipNextDurationTick` 的注释：
*"skipping the first tick if a monster applied the power to the player"*），
原版诅咒「羞耻」`Shame` / 「怀疑」`Doubt` 也**显式**把实例的
`SkipNextDurationTick` 再设一次 `true`，等于确认这个语义。

**要让减益"下个自己回合开始就掉"**（= 只覆盖本回合），
把那个标志撤销回 `false` 即可 —— 让"本回合之后的那个敌方回合结束"正常 tick 一次：

```csharp
VulnerablePower? vulnerable = await PowerCmd.Apply<VulnerablePower>(...);
FrailPower?      frail      = await PowerCmd.Apply<FrailPower>(...);

// 撤销引擎对"玩家侧减益"自动加的那次跳过
vulnerable.SkipNextDurationTick = false;
frail.SkipNextDurationTick = false;
```

改完的时序：

| 时点 | 易伤层数 |
|---|---|
| 回合 N 打出「决心」 | 1 |
| 回合 N 敌方回合结束 | tick → 0 |
| **回合 N+1 开始** | **0** ✅ 正是设计期望 |

> 📌 **要点**：`PowerCmd.Apply<T>()` **有返回值**（`Task<T?>`），
> 拿它就能直接改实例标志 —— 不需要 `GetPower<T>()` 再查一次，也不用反射。
>
> ⚠️ **只影响"给自己上减益"的牌**。给**敌人**上易伤/虚弱
> （如「清净世界」`ClearWorld`、「击穿」`Puncture`、「禁书目录」`MagicalIndex`）
> **不受影响** —— 那个自动 skip 只在 `target.Side == Player` 时加，
> 而且敌人侧的减益本来就该在自己的回合结束时正常 tick。
>
> 🔍 **想数"到底几个回合"**时，别只看 `SkipNextDurationTick`，
> 要连 `AfterSideTurnEnd(side == Enemy)` 这个**触发时机**一起算 ——
> 两者相乘才是玩家感知到的持续回合数。

#### 6.30.1 为什么这里**必须**和 `Shame`/`Doubt` 反着做（设计口径）

⚠️ **不要"为了跟原版一致"把它改回去。** 两者表面同类，实际语义相反。
判据是**这张牌是什么时候打出的**：

| | 「羞耻」`Shame` / 「怀疑」`Doubt` | 「决心」`Determination` |
|---|---|---|
| 牌的类型 | **诅咒**（凭空塞进卡组） | 普通技能，**玩家主动打出** |
| 打出的时机 | **自己回合结束时**才结算 | **自己回合内**打出 |
| 若沿用 skip（多留一回合） | ✅ 必要 —— 见下 | ❌ 惩罚会多延续一整个"能感知"的回合 |
| 正确口径 | **继承到下回合** | **下回合开始就掉** |

**诅咒为什么必须 skip**：`Shame` 给脆弱、`Doubt` 给虚弱，而
**脆弱/虚弱只在"玩家回合"才有意义**（它们影响玩家打出的牌）。
诅咒是在**回合结束时**才生效的 —— 若这 1 层不继承到下个玩家回合，
那"打出的当回合"已经过去、下回合又没有，这层效果<b>等于根本不存在</b>。
所以 skip 是让诅咒**从"没用"变成"有用"**。

**决心为什么必须不 skip**：「决心」在**自己回合内**打出，玩家**当回合接下来的
出牌就已经吃到脆弱**了（脆弱影响的是玩家打出的牌）——
也就是说这层惩罚**在打出的那一刻就已经兑现**，不需要靠"继承"来体现价值。
而它给的**易伤**又与脆弱/虚弱不同：**易伤在怪物回合才有意义**。
所以：

- 打出当回合：玩家自己后续的牌吃**脆弱** → 惩罚已兑现
- 紧接着的**敌方回合**：玩家吃**易伤** → 惩罚继续兑现
- 到**下个自己回合开始**：这一层的价值已经用尽 → 该掉了

**"复数张决心会顺延"正是这套口径的自然结果**：
每打 1 张就多 1 层，而每层各自需要一个回合边界才会掉一层 ——
所以连打 N 张就是 N 个回合的惩罚尾巴。
**这不是 bug，是设计**：想只吃一回合的惩罚，就只打一张。

> 📌 **一句话判据**：自伤减益该不该"下回合开始就掉"，
> 看的是**这份惩罚在打出的当回合是否已经兑现**。
> - 已兑现（决心：当回合的脆弱 + 紧随的敌方回合易伤）→ **不 skip**
> - 未兑现，且效果只在玩家回合有意义（Shame/Doubt 的脆弱/虚弱）→ **要 skip**
>
> 另注：脆弱/虚弱/易伤**三者触发时机不同** ——
> 脆弱与虚弱影响"玩家打出的牌"，易伤影响"怪物打出的牌"。
> 判断持续回合数时，必须把**效果的生效侧**和**掉层的触发侧**分开算。

---

### 6.31 操作**任意**牌堆的通用姿势（含消耗牌堆）

**结论：引擎把六个牌堆统一抽象成 `PileType`，所以"操作弃牌堆/消耗牌堆"
与"操作抽牌堆"是同一套调用，只需换一个枚举值。原版与 BaseLib 都支持。**

```csharp
public enum PileType { None, Draw, Hand, Discard, Exhaust, Play, Deck }
//                            1     2      3        4
```
（枚举值已用 IL 实测确认：`ldc.i4.4` 就是 `Exhaust`。）

**取牌 → 放回手牌**（「勿忘我」`ForgetMeNot` 用的就是这套）：

```csharp
// ① 拿到牌堆对象（扩展方法，任何 PileType 都能取）
CardPile exhaust = PileType.Exhaust.GetPile(owner);

// ② 从该牌堆选牌（CardSelectCmd.FromCombatPile 收的是 CardPile，与牌堆种类无关）
List<CardModel> taken = (await CardSelectCmd.FromCombatPile(
    choiceContext, exhaust, owner,
    new CardSelectorPrefs(SelectionScreenPrompt, take))).ToList();

// ③ 放回手牌
await CardPileCmd.Add(taken, PileType.Hand);
```

> 📌 **范本**：这一段与「顿悟」`Epiphany`「从抽牌堆取牌」**完全同构**，
> 而 `Epiphany` 照抄的是原版「许愿」`Wish` / 「疏浚」`Dredge`。
> 换句话说：**原版没有"直接操作弃牌堆的卡"不等于做不到** ——
> 引擎层面牌堆是统一抽象的，只是没有原版卡去用而已。

**往任意牌堆塞新牌**（凭空生成的牌，如状态牌）：

```csharp
CardModel card = CombatState.CreateCard<Amnesia>(owner);   // 造实例
CardCmd.PreviewCardPileAdd(                                // 让玩家看见它飞过去
    await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Discard, owner));
```
范本：原版「黏糊糊」`GunkUp`（往弃牌堆塞 `Slimed`）、「愤怒」`Anger`。

> ⚠️ **`AddGeneratedCardToCombat` vs `CardPileCmd.Add` 别用混**：
> - **凭空造的**新牌 → `AddGeneratedCardToCombat`（会往战斗历史写 generated 记录）
> - **已存在**的牌换牌堆（如从消耗牌堆取回手牌）→ 普通 `CardPileCmd.Add`
>
> 判定标准是"这个实例是不是刚造出来的"，不是"目标牌堆是哪个"。

> ⚠️ 取回手牌**必须先算手牌空位**（`CardPile.MaxCardsInHand - Hand.GetPile(owner).Cards.Count`），
> 并 `Math.Min` 到牌堆现有张数 —— `Add` 超限会丢牌，选牌数超过牌堆张数会卡住选牌界面。

---

### 6.32 状态牌 / 诅咒牌怎么注册（不进角色卡池）

**两道保险，缺一不可：**

```csharp
[Pool(typeof(StatusCardPool))]                       // ① 牌池用 StatusCardPool
public class Amnesia : WizardCardModel
{
    public override bool CanBeGeneratedInCombat => false;   // ② 禁掉战斗内随机生成
    public override int MaxUpgradeLevel => 0;               // ③ 状态牌不可升级

    public Amnesia() : base(1, CardType.Status, CardRarity.Status, TargetType.Self) { }
}
```

| 机制 | 作用 |
|---|---|
| `[Pool(typeof(StatusCardPool))]` | 不进 `WizardCardPool`，所以**不出现在奖励/商店/图鉴**（原版 `Burn`/`Dazed`/`MindRot` 都在这个池） |
| `CanBeGeneratedInCombat => false` | 阻止"战斗中随机生成卡牌"的效果产出它（照抄原版 `MindRot`） |
| `MaxUpgradeLevel => 0` | 状态牌不可升级（照抄 `Burn`/`MindRot`） |
| `CardType.Status` + `CardRarity.Status` | 卡面边框与稀有度显示 |

> ⚠️ **不要给状态牌挂 `[Pool(typeof(WizardCardPool))]`** —— 那会让它进奖励池。
>
> 📌 **`CardRarity.Token` 是给"衍生无色牌"的**（`Ponder`/`Epiphany`，用 `TokenCardPool`），
> 与状态牌不是一回事：Token 牌是角色机制的一部分（初始遗物产出），
> 状态牌是负面牌。两者的池、稀有度、能否生成都不同。

> 🔍 **费用给多少**：本站的状态牌是**可打出的**（设计写"打出后…消耗"），
> 所以给 1 费 + `CardKeyword.Exhaust`。
> 对照原版：`Burn` 是 `Unplayable`（费用 `-1`），`MindRot` 是被选中后直接生效（费用 `-1`）。
> **照设计写，别照抄原版的费用。**
>
> ⚠️ **`ExtraHoverTips` 里挂 `FromKeyword(Exhaust)` 不等于卡牌拥有该词条。**
> 2026-10-03 实际踩到：`Amnesia` 只写了 hover tip、忘了
> `CanonicalKeywords`，于是卡面**不显示「消耗」**、打出后也不消耗。
> 两者是**两件事**：
> - `CanonicalKeywords` → 真正的词条（引擎会据此消耗该牌，并把词条画在卡面上）
> - `ExtraHoverTips` → 只是鼠标悬停时弹出的说明条目

---

### 6.33 从消耗牌堆捞回来的牌，**词条保留**、但**临时费用已经用掉了**

（2026-10-03 查证 + 用户实测修正）

问：「暗黑神秘学」印出来的牌是 0 费 + 带「消耗」，
若把它**打出去**（于是进了消耗牌堆），再用「勿忘我」捞回来，那些特性还在吗？

**分两种特性，结论不同：**

| 特性 | 捞回来还有吗 | 为什么 |
|---|---|---|
| **「消耗」词条** | ✅ **有** | 词条挂在实例上，且**没有过期机制** |
| **0 费** | ❌ **没了，恢复原费** | 费用修饰符的过期条件含 `WhenPlayed`，而这张牌**已经打出过了** |

**链路上"实例不克隆"这一点是确定的**（三段证据）：

1. **消耗时进堆的是原实例，不是克隆**
   `CardCmd.Exhaust` → `CardPileCmd.Add(card, PileType.Exhaust, …)`（`CardCmd.cs:244`）
2. **`CardPileCmd.Add` 不克隆**——核心重载只是校验后把**同一批实例**挪进新牌堆。
   全文件唯一的克隆分支是 `PileType.Deck`（还要 `RunState.ContainsCard` 判定），
   战斗内牌堆之间的移动**不经过**它。
3. 所以实例上的一切（词条、升级、附魔、费用修饰符）**都随实例走**。

**那 0 费为什么还是会没？**因为问题不在"保不保留"，而在**修饰符已经被消费掉了**：

```csharp
// SetToFreeThisTurn() → EnergyCost.SetThisTurnOrUntilPlayed(0)
_localModifiers.Add(new LocalCostModifier(cost, LocalCostModifierAbsolute,
    LocalCostModifierExpiration.EndOfTurn | LocalCostModifierExpiration.WhenPlayed, reduceOnly));
//                                                      ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
//                                                      EndOfTurn 或 WhenPlayed，先到先得
```
（`CardEnergyCost.cs:197-203`）

⚠️ **关键：`WhenPlayed` 在"打出的那一刻"就触发** —— 也就是
**在它被消耗、进消耗牌堆之前**，那个 0 费修饰符就已经被清掉了。
所以捞回来的实例，费用早就恢复原样了，跟"跨不跨回合"无关。

> ❌ **不要写成"同回合捞回来仍是 0 费"** —— 那是错的（曾是这里的错误结论）。
> 正确说法：**已经打出过的牌，其 `UntilPlayed` 类费用修饰符一律已失效。**

> 📌 **设计口径（用户 2026-10-03 确认，刻意维持现状）**：
> 「暗黑神秘学」**就是只给一次免费打出的机会**；
> 想捞回来复用，就得付原本的费用。这在逻辑上是自洽的，
> **不是 bug，不要"顺手修"**。

> 📌 **启示**：做"从某个牌堆取回"的效果前，先确认**牌堆存的是实例还是原型**。
> 战斗内的六个牌堆都是实例；只有 `Deck`（房间之间的卡组）走克隆，
> 所以"战斗内的改动不会污染卡组里的原型"（`PileType.cs` 的 `Deck` 注释明确写了这点）。
>
> 但**实例保留 ≠ 效果保留** —— 还要看那个效果**自己有没有过期/消费机制**
> （`UntilPlayed`、`ThisTurn`、`ThisCombat` 等）。两者要分开判断。

---

### 6.34 「每当施加 X 时」必须走**统一收口**（2026-10-04，为「弹射」而建）

**症状**：想做"每当施加寒冷时……"的效果，却发现无从挂载。

**病因**：寒冷当时有 **4 个各自为政的施加点**，全都直接
`PowerCmd.Apply<ChillPower>(...)`：
`IceShard` / `MagicalIndex` / `ColdWavePower` / `FrostWallPower`。
没有任何单一位置能代表"发生了一次施加"。

**正解**：像燃烧那样建一个收口 + 一个事件。

```csharp
// SpellCmd
public static async Task ApplyChill(ctx, Creature target, decimal amount, Creature? applier, CardModel? source)
{
    if (amount <= 0m || !target.IsAlive) return;
    await PowerCmd.Apply<ChillPower>(ctx, target, amount, applier, source);
    await WizardEvents.RaiseChillApplied(target, applier, amount);   // 无条件
}
public static async Task ApplyChillToAll(...)   // 逐个 await

// 订阅方（「弹射」的返回手牌逻辑）
WizardEvents.ChillApplied -= OnChillApplied;   // 先减后加 = 幂等
WizardEvents.ChillApplied += OnChillApplied;
```

**关键点：**
- **事件无条件触发**，与 `BurnApplied` 一致。语义是"**施加动作**本身算数"，
  与层数最终变成多少无关。引擎的 `AfterPowerAmountChanged` 做不到
  （`offset == 0` 时不发，见 §6.24 与 `PowerCmd.cs:247`）。
- **燃烧与寒冷在此处不同**：燃烧是"取高值"（要走 `BurnPower.ApplyAbsolute` 的锁内读改写），
  寒冷是可累加的 `Counter`，直接 `Apply` 即可。**别照抄那边的层数逻辑。**
- **改施加点时务必改成走收口**，否则新的施加点会静默地不触发事件。
  现存 4 处已全部改完（`ApplyChill` ×3、`ApplyChillToAll` ×1）。

### 6.35 「从弃牌堆返回手牌」的判据：`Pile.Type == PileType.Discard`

观者 mod「疾风连击」`FlurryOfBlows` 的写法，「弹射」`DoubleRicochet` 照抄：

```csharp
if (Pile is not { Type: PileType.Discard }) return;   // ★ 这一个判据管两件事
await CardPileCmd.Add(this, PileType.Hand);
```

这一个判据**同时**解决两个问题：

1. **只在"已经进弃牌堆"时才回手** —— 手牌里/已消耗的都不该被拉回来。
2. **不会与「大寒波」形成无限连** —— 这是设计明确要求的（用户原话：
   "不能刚打完就立刻弹回手，而必须再打一张牌才会弹回手"）。
   打出的牌在结算期间位于 **`PileType.Play`**，不是 `Discard`；
   而「大寒波」用 `BeforeCardPlayed`（§6.26：**先于** `OnPlay` 与伤害结算），
   那一刻本牌还在 `Play` 堆里 ⇒ 判据为假 ⇒ **不弹回**。
   只有本牌结算完进了弃牌堆、**再打一张牌**触发寒冷时才满足判据。

> ✅ **IL 已核实**：`get_Pile` → `get_Type` → `ldc.i4.3`(Discard) → `brfalse`；
> 返回目标 `ldc.i4.2`(Hand) → `CardPileCmd::Add`。

#### 6.35.1 ⚠️ 只有上面那条判据**还不够**：必须再加"每回合限 1 次"

**2026-10-06 补充。** 上面那条判据只能挡住"**同一张牌**自我循环"，
挡不住"**多张牌接力循环**"：

> **1 张「大寒波」+ 2 张「弹射」= 无限。**
> 「大寒波」在**每张牌打出前**都给一次寒冷（`BeforeCardPlayed`），于是：
> 打出 A → A 进弃牌堆 → 打出 B → *B 的 `BeforeCardPlayed` 触发寒冷* ⇒ **A 弹回** →
> 打出 A → *A 的 `BeforeCardPlayed` 触发寒冷* ⇒ **B 弹回** → 打出 B → …
> 两张牌互相把对方捞回来，判据每次都为真。

所以设计加了一条限制（`design.md`："（每回合限1次）"），实现是**每张牌各自**
一个"本回合是否已弹回"的标志：

```csharp
private bool ReturnedThisTurn { get; set; }

// 触发点里
if (ReturnedThisTurn) return;            // ★ 限次
...
await CardPileCmd.Add(this, PileType.Hand);
ReturnedThisTurn = true;                 // 只在**成功回手之后**才记数

// 玩家回合开始时重置
public override Task AfterSideTurnStart(CombatSide side,
    IReadOnlyList<Creature> participants, ICombatState combatState)
{
    if (side == CombatSide.Player && participants.Contains(Owner.Creature))
        ReturnedThisTurn = false;
    return Task.CompletedTask;
}

// ⚠️ 存档/读档后也要重置（与 OmniscientFormPower 同一个坑）
protected override void AfterCloned()
{
    base.AfterCloned();
    ReturnedThisTurn = false;
    _returning = false;
}
```

**三个要点：**
- **是"每张牌各自一次"，不是"整场战斗每回合共 1 次"** ——
  2 张「弹射」每回合仍可各弹 1 次，只是无法互相接力成无限。
- **记数要放在 `CardPileCmd.Add` 成功之后**。放在前面的话，
  手牌满等提前 `return` 的分支会白白消耗掉这次机会。
- **`AfterCloned` 必须清**（§6.19 那一类坑）：普通字段不进存档、
  克隆后保留，不清就会导致"读档后本回合再也弹不回来"——
  这是**硬失效**；而多弹一次只是小失衡，所以清空是安全的方向。

> ✅ **IL 已核实**：`AfterSideTurnStart` 里有
> `Player::get_Creature` → `Enumerable::Contains` → `set_ReturnedThisTurn`；
> `AfterCloned` 里也有 `set_ReturnedThisTurn`。

**另外两道保险**（都要留）：
- `applier != Owner.Creature` 时跳过 —— 别人给敌人上寒冷不该让我回手。
- `_returning` 重入标志 + 手牌已满（`MaxCardsInHand`）则跳过。

### 6.36 临时属性 + **可被净化固化**：`Type` 故意设成 `Debuff`

「快速咏唱」（本回合获得 N 点法术增益）照抄原版
「热修复」`Hotfix` / 「预判」`Anticipate` 的机制（真身是
`TemporaryFocusPower` / `TemporaryDexterityPower`）：

```csharp
// ① BeforeApplied：先把属性真正加上
await PowerCmd.Apply<SpellPowerPower>(new ThrowingPlayerChoiceContext(),
    target, amount, applier, cardSource, silent: true);

// ② AfterSideTurnEnd：移除自己，再把同样的量扣回去
int amount = Amount;
await PowerCmd.Remove(this);                              // ⚠️ 先移除自己
await PowerCmd.Apply<SpellPowerPower>(ctx, Owner, -amount, Owner, null);
```

**引擎顺序已核实**：`PowerCmd.Apply` 里是
`await power.BeforeApplied(...)` → `power.ApplyInternal(...)`，
所以"先加属性、再挂上自己"成立。

> ⚠️ **扣回时必须先 `PowerCmd.Remove(this)` 再扣属性**。
> 反过来的话，"扣属性"可能又触发 `AfterPowerAmountChanged` 造成重复扣减。

#### 6.36.1 ⚠️ `Type => PowerType.Debuff` 是**刻意的**，别"修正"它

按直觉，一个**纯收益**的临时增益应该标 `Buff`。但这里必须标 `Debuff`：

「高温消毒」`SterilizeByFire` 的实现是
```csharp
List<PowerModel> debuffs = self.Powers.Where(p => p.Type == PowerType.Debuff).ToList();
foreach (var d in debuffs) await PowerCmd.Remove(d);
```
—— **"移除所有负面效果"= 移除所有 `Type == Debuff` 的能力**。

于是把它标成 `Debuff`，玩家就能用「高温消毒」**提前摘掉这颗临时标记**；
而"扣回属性"的代码就在 `AfterSideTurnEnd` 里、随它一起消失 ——
**临时的法术增益就变成了永久的**。这是设计要的玩法（"用净化把临时增益固化"），
所以改代码时不要因为"效果明明是纯收益"而把它改成 `Buff`。

> 同类注意：「燃烧」「寒冷」这些 debuff 也是 `Debuff`，
> 「高温消毒」会一并摘掉（那是它本来的用途）。

---

## 7. 未决事项

1. **诊断日志待清理** —— 见 §5（现仅剩 `[Wizard/Burn]`、`[Wizard/Freeze]`、`[Wizard/Particles]`）。
2. **若干数值待用户确认** —— 见 `HANDOVER.md`。
3. **遗物还差 6 个、药水还差 3 瓶**。
4. **先古对话的 `firstVisitEver` / `ANY` 键**。
5. **🅿️ 已封存：「法术伤害是否享受活力」** —— 见 §7.1（作者与报错玩家**均无法复现**，2026-09-25 暂停）。
6. **🅿️ 已封存：CombatSolver 无法模拟「降雷」** —— 见 §7.2（外部 mod 兼容性问题）。

### 7.1 已封存：「法术伤害不享受活力」报告

**状态：已于 2026-11-09 找到根因并修复** —— 见 §31（`VigorTrackingPatch`）。
原记录保留在下方存档。

**状态（存档）：暂停，不处理。** 作者本地与报错玩家**都无法复现**。

**静态分析结论（重要，避免以后重复排查）：**
mod 侧**没有任何**阻止活力生效的代码 ——
- 4 个 Harmony 补丁里只有 `SpellIgnoresStrengthPatch` 涉及伤害加算，
  而它**只拦 `StrengthPower.ModifyDamageAdditive`**，不碰 `VigorPower`；
- `VigorPower.ModifyDamageAdditive` 的闸门是 `props.IsPoweredAttack()`
  （= `Move && !Unpowered`），而本 mod 所有伤害牌都带 `ValueProp.Move`
  （`ValueProp.Move | SpellProps.For(School)`）⇒ **判定为真**；
- `dealer` = `card.Owner.Creature`（`FromCard` 设置），与能力拥有者相同；
- 加算钩子会被调用（`CreatureCmd.Damage` 传 `ModifyDamageHookType.All`）。

即：**代码上活力应当生效**。游戏自身文案也是"你的下一张**攻击牌**伤害增加"，
而火苗/降雷/电磁波都确实是 `CardType.Attack`。

**唯一已证实的异常**见 §7.2（CombatSolver 报错），但**无法证明**二者相关。

**若将来要重启排查**，需要的材料：
1. 报错玩家的**日志级别调到 Debug** 后再复现一次
   —— 现有日志是 INFO 级，**完全没有伤害数值**
   （`DamageResult` / `TotalDamage` / `damage dealt` 命中数均为 0），
   所以"是否吃到活力"从日志**无法判定**；
2. 或临时重新加回诊断补丁：`[HarmonyPatch(typeof(VigorPower), nameof(VigorPower.ModifyDamageAdditive))]`
   的 Prefix/Postfix，各打一行含
   `card / props / isSpell / isPoweredAttack / owner==dealer / vigor层数 / 实际加算值`
   —— 能一眼区分"没被调用 / 被闸门挡了 / 确实生效了"。
   （该补丁曾作为 `VigorProbePatch.cs` 存在，2026-09-25 已删除。）

### 7.2 已封存：CombatSolver 无法模拟「降雷」

**状态：暂停。** 这是**外部 mod 的兼容性问题**，不是本 mod 的 bug
（本 mod 单机、联机均正常）。

**现象**（报错玩家日志 `godot2026-09-25T12.35.27.log`，共 **112 次**）：
```
CombatSolver.IncompatibleGameplayModException:
  Unsupported gameplay combat extension card WIZARD-LIGHTNING_FALL:
  calculated variable has no branch-local specification from mod 巫师（Wizard）.
  位于 CombatPredictionDynamicVarExtensions.InvokeCalculate(CalculatedVar, ...)
配套 CombatSolver.SearchTransitionException: 搜索动作回放失败 ... → 整条路线搜索中止
（同一个 GameAction 以 AggregateException 结束）
```

**精确定位**：112 次报错**全部**指向 `WIZARD-LIGHTNING_FALL` 一张卡
（用精确匹配核对过；早前用宽正则得到的"31 张卡"是**误判** ——
那个正则在捕获 CombatSolver 的**镜像登记**日志）。

**推断的成因**：「降雷」的 `CalculatedVar("CalculatedHits")` 倍率函数是
`CountDebuffKindsAcross(card)` —— 本 mod 的**私有静态方法**，内部走
`card.CombatState` / `GetOpponentsOf` 读**实时棋局**。
CombatSolver 要在**它自己的预测分支**里求值这个公式，解析不到，于是抛错。

旁证：CombatSolver 自带的
[COMBAT_HOOK_COVERAGE.md](https://github.com/Torch1230/CombatSolver/blob/main/docs/COMBAT_HOOK_COVERAGE.md)
有一节就叫「**分支内计算变量**」，记着 `含 CalculatedVar 的卡牌：43 / 缺少分支内公式：0`
—— 说明它**明确要求** mod 卡的 `CalculatedVar` 提供"分支内公式"。

**若将来要修**：需要先拿到 CombatSolver 对"分支内公式"的接口约定
（其 `docs/` 里没写，可能要直接问作者 <https://github.com/Torch1230/CombatSolver>）。
届时对照的同名原版卡：`Finisher` / `Flechettes` / `Barrage` / `FlakCannon`
（它们同样用 `CalculatedHits` + `WithMultiplier`）。

> 顺带：`WIZARD-BURN_TO_ASHES`（焚尽）在那局里被打了 8 次、工作正常，
> 说明新卡本身没问题。

> ✅ 已完成（不再列在此处）：
> - 先古替换 —— 走 BaseLib 扩展点，见 §6.17（**不需要 Harmony**）
> - 先古卡池归属 —— 「落日」由 `ITranscendenceCard` 自动排除出尘封魔典池

---

## 8. 建议的推进顺序

> 卡牌与卡图**均已完结（41/41）**，下面只剩非卡牌工作。

1. **遗物**：还差 6 个（现有：魔法卷轴 / 死海古卷）；含 OROBAS 注入补丁
2. **药水**：还差 3 瓶（现有 1 个占位）
3. **先古对话**：补 `firstVisitEver` / `ANY` 键
4. **清理诊断日志**（`[Wizard/Burn]` `[Wizard/Freeze]` `[Wizard/Particles]`）
5. 可选：§7.2 的 CombatSolver 兼容性（需先拿到对方的"分支内公式"约定）

---

## 9. 内容 ID 与文件名约定（写错就不显示）

`Id.Entry = "{命名空间首段大写}-{类名 UPPER_SNAKE}"`（**连字符是 Entry 的一部分**）

| 项 | 约定 |
|---|---|
| 卡图 | `images/cards/{类名}.png` |
| 遗物图标 | `images/relics/{类名 snake_case}.png` |
| 本地化键 | `WIZARD-{类名UPPER_SNAKE}.title` / `.description` |
| 例 | `MagicalIndex` → `WIZARD-MAGICAL_INDEX.title` |

> ⚠️ **改卡牌英文名（类名）时要同步改三处**，漏一处就会出问题：
> ① 类名 —— 决定 `ModelId.Entry`
> ② 卡图文件名 —— `CustomPortraitPath` 是按 `GetType().Name` 拼的（`WizardCardModel`）
> ③ 本地化键 —— `WIZARD-{类名UPPER_SNAKE}.*`
>
> 实例：`IndexOfForbiddenBooks` → `MagicalIndex` 用了这三步，
> 并顺手删掉旧 `.import` 与 `.godot/imported/` 下的旧 `ctex`
> （`.import` 里写死了旧的 `source_file`/`dest_files`，留着会被 `--import` 重新生成，
>   但删掉更干净、也避免误读）。

> ⚠️ 重命名卡牌类时，`WIZARD-RESOLVE` 这类键里的连字符**不是词边界**，
> 正则批量替换会漏掉，要单独处理。
> 另注意别误改 `SpellProps.Resolve()` —— 那是判定伤害法术流派的真实方法。

---

### 6.37 ⚠️⚠️ 「人工制品」会抵消施加，但**"施加动作"照样发生**（2026-10-13）

**症状（用户报告）**：怪物身上有 `ArtifactPower` 时，负面效果被抵消，
但「全知形态」「纵火狂」照样触发、「巨焱拳」照样计燃烧层数。
期望：**只有真的上到了才触发**。

**根因** —— 引擎的抵消是"把层数改成 0"，**不是**"让施加不发生"：

```csharp
// ArtifactPower.cs
public override bool TryModifyPowerAmountReceived(
    PowerModel canonicalPower, Creature target, decimal amount, ..., out decimal modifiedAmount)
{
    if (target != base.Owner) { modifiedAmount = amount; return false; }
    if (canonicalPower.GetTypeForAmount(amount) != PowerType.Debuff) { ... }
    if (!canonicalPower.IsVisible) { ... }
    modifiedAmount = 0m;                          // ★ 层数归零
    return true;
}
public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
    => await PowerCmd.Decrement(this);            // ★ 消耗一层
```

两个钩子都**照样派发**：
- `BeforePowerAmountChanged` 在抵消**之前**就发了；
- 本 mod 自建的 `WizardEvents.BurnApplied` / `ChillApplied` **完全绕过引擎**、无条件触发。

⇒ 所有"每当施加 X"的效果都会被骗。

**唯一正确判据**（收口在 `src/Scripts/Spells/DebuffUtil.cs`）：

```csharp
public static bool BlockedByArtifact(Creature? target)
    => target == null || target.HasPower<ArtifactPower>();
```

原版「不祥之灯」`UnsettlingLamp.cs:102` 也是这么判的（`target.HasPower<ArtifactPower>()`）。

**已加的拦截点（缺一不可）**：

| 位置 | 拦什么 |
|---|---|
| `SpellCmd.ApplyBurn` | 直接 return，**连 `BurnApplied` 事件都不发**（与"燃烧免疫"同一处理） |
| `SpellCmd.ApplyChill` | 同上（保护「弹射」的"施加寒冷时返回手牌"） |
| `BurnTally.Record` | 「巨焱拳」记账层再判一次（常驻单例，防绕过 `ApplyBurn` 的调用） |
| `OmniscientFormPower.ObserveDebuff` | **两条触发路径的唯一汇合点**，一处收口覆盖全部 |
| `PyromaniacPower.OnBurnApplied` | 「纵火狂」给活力前 |

**⚠️ 判据是"artifact"，不是"层数变了"** —— 两者是不同问题：
燃烧"取高值"，目标已有 2 层时再施加 1 层**层数不变但仍要计数**
（见 `BurnTally` 类注释）；被 artifact 抵消则**不计**。

> 若将来新增"每当施加 X"的效果，**必须**在收口处或自身入口加这道判据。

---

### 6.38 非战斗界面（火堆 / 商店 / 涅奥）**不是 `NCreature`**（2026-10-13）

做战败立绘时踩到：挂在 `NCreature.StartDeathAnim` 上的补丁在非战斗界面**永远不会触发**。

**为什么**：`CreatureCmd.KillWithoutCheckingWinCondition` 里是

```csharp
NCreature nCreature = NCombatRoom.Instance?.GetCreatureNode(creature);
if (nCreature != null) { deathAnimLength = nCreature.StartDeathAnim(...); }
```

非战斗场景 `NCombatRoom.Instance` 为 **null** ⇒ 整段跳过。

**三个界面的立绘载体毫无共同基类**：

| 界面 | 节点类 | 立绘节点名 | 当前贴图 |
|---|---|---|---|
| 战斗 | `NCreatureVisuals : Node2D` | `Visuals` | `wizard_battle.png` |
| 火堆 | `NRestSiteCharacter : Node2D` | `Visuals` | `wizard_rest_site.png` 的 `AtlasTexture`（坐姿） |
| 商店 | `NMerchantCharacter : Node2D` | `Icon` | `wizard_battle.png` |
| 涅奥 | （同战斗场景） | `Visuals` | `wizard_battle.png` |

⇒ 只能靠**节点名 + 当前贴图**识别。

**「放弃游戏」的唯一收口**：

```
RunManager.AbandonRun()  →  RunManager.GuaranteeKillAllPlayers()   // private async Task，无参
                          →  CreatureCmd.Kill(player.Creature, force: true)
                          →  KillWithoutCheckingWinCondition → StartDeathAnim（仅战斗房间）
```

⚠️ `GuaranteeKillAllPlayers` 是 **private**，`[HarmonyPatch]` 的目标名只能写**字符串**，
不能 `nameof`。

**对齐地面线用"画布底边"而不是硬编码像素偏移**：各场景 `scale` 不同
（战斗 0.6039 / 火堆 0.4384 / 商店 0.875），硬编码会各错各的。
保持 `position.y + H/2*scale` 不变即可（H = 该 Sprite 当前画的那整块画布高度）。

---

### 6.39 ⚠️⚠️ 自绘商人立绘（非 Spine）必须拦掉 `NMerchantCharacter` 的两个方法（2026-10-13）

**症状**：商店里点「放弃游戏」→ 立绘变成战败图，但**游戏卡死**。
⚠️ **正常逛商店完全没问题** —— 出问题的不是进入商店，是**结束游戏**。
（这条区分信息是定位的关键：它把范围从"进入"缩到了"结算"。）

#### 崩溃栈（实测日志）
```
ERROR: InvalidOperationException: Expected BoundObject to be a SpineSprite, but it is a Sprite2D!
   at NMerchantCharacter.PlayAnimation_Patch1(NMerchantCharacter this, String anim, Boolean loop)
   at NGameOverScreen.MoveCreaturesToDifferentLayerAndDisableUi()
   at NGameOverScreen.AfterOverlayOpened()
   at NRun.ShowGameOverScreen(SerializableRun serializableRun)
```

#### 根因：`NMerchantCharacter` 这两个方法**无条件**把第 0 个子节点当 SpineSprite
```csharp
// NMerchantCharacter.cs:45
public override void _Ready()
    => this.RunWhenSpineReady(new MegaSprite(GetChild(0)), ...);

// NMerchantCharacter.cs:53  —— 没有任何 null 保护
public void PlayAnimation(string anim, bool loop = false)
    => new MegaSprite(GetChild(0)).GetAnimationState().SetAnimation(anim, loop);
```

而结算界面**商店分支**会调它（`NGameOverScreen.cs`）：
```csharp
else if (NMerchantRoom.Instance != null)
    foreach (NMerchantCharacter v in NMerchantRoom.Instance.PlayerVisuals)
    {
        v.PlayAnimation("die");          // ← 崩在这里
        v.Reparent(_creatureContainer);
    }
```

#### ⚠️⚠️ 为什么"加个 `die` 动画"或"靠 BaseLib 守卫"都不可靠

BaseLib 有 `MerchantCharacterAnimPatch`，但两道前提**极易失配**：
```csharp
// ①
if (!NodeFactory.CreatedFromFactory(__instance)) return true;   // 放行原始方法
// ②
if (CustomAnimation.HasCustomAnimation(__instance)) return false;
```
- **①** `CreatedFromFactory` 只对走 `NodeFactory.CreateFromScene` 的节点为 true；
  而 `NMerchantRoom.cs:249` 是**自己**
  `PreloadManager.Cache.GetScene(path).Instantiate()`，**绕过了工厂** ⇒ false；
- **②** `HasCustomAnimation` 只保证"**有**个动画播放器"，
  **不保证里面真有那个动画名**。随后它还会试
  `PlayCustomAnimation(__instance, "Die", "die")`，
  播放器里没有 `die` 就返回 false ⇒ **原始方法照样执行 ⇒ 崩**。

> **实测踩坑**：第一版只放了一个"**空的** `AnimationPlayer`"（空 `AnimationLibrary`）——
> 等于没修。补一个真的叫 `die` 的动画**理论上**能修，但这条链路依赖 BaseLib
> 内部多个条件同时成立，**不可验证、不可靠**。

#### ✅ 正解：直接拦掉这两个方法，不依赖任何守卫
见 `src/Scripts/Patches/WizardMerchantGuardPatch.cs`：

```csharp
[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation))]
internal static class WizardMerchantPlayAnimationPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NMerchantCharacter __instance, string anim)
    {
        if (!WizardMerchantGuard.IsWizardMerchant(__instance))
            return true;                      // 别人的商人走原逻辑
        if (anim is "die" or "Die")
            WizardDeathSprite.SwapAll(__instance);   // 用战败贴图代替死亡动画
        return false;                          // ★ 永不执行原始方法
    }
}
```
`_Ready` 同理拦掉（我们不需要待机动画）。

⚠️ **Harmony 的 Prefix 返回 `false` 时，后续（更内层）的 Prefix 与原始方法都不执行** ——
所以哪怕 BaseLib 的 Prefix 也在同一方法上，也不会再走到崩溃路径。

#### ⚠️ 顺带弄清：为什么**涅奥界面不崩、只是不换图**
`NGameOverScreen` 里"既不在战斗、也不在商店、也不在火堆"那条 `else` 分支：
```csharp
NCreatureVisuals v = player.Creature.CreateVisuals();
_creatureContainer.AddChildSafely(v);
v.SpineAnimation.SetAnimation("die", loop: false);   // ← 不崩
```
因为 `SpineAnimationAccess` 是**显式 null-safe** 的（其类注释原文：
"Null-safe wrapper ... No-ops when the underlying MegaSprite is null"）：
```csharp
public void SetAnimation(string name, bool loop = true, int track = 0)
    => _sprite?.GetAnimationState().SetAnimation(name, loop, track);
```
我们的立绘是普通 `Sprite2D` ⇒ `SpineBody` 为 null ⇒
**这一句静默什么都不做** ⇒ 涅奥界面"不崩但保持站姿"。

**同一个结算流程，两条分支健壮性不同**，这就是"商店卡死、涅奥只是不换图"的原因。
修法是给 `MoveCreaturesToDifferentLayerAndDisableUi` 加 Postfix，
对 `%CreatureContainer` 里的立绘再跑一次 `SwapAll`（`CreateVisuals()` 是新实例，
立绘还是 `wizard_battle.png`，正好符合换图条件）。

> **方法论教训**：这一处前后错了 4 轮，根因都是**"看到日志里有 ERROR 就当成卡死的原因"**，
> 而没先验证"这个错误是否真在卡死的那条执行路径上"。
> 用户提供的**区分性观察**（"不点放弃就一切正常"）才是决定性的 ——
> 定位问题时应当主动去问这类能把范围一刀切开的观察，而不是急着宣布找到根因。

---

### 6.40 战败立绘：换图必须**严格限定只改巫师自己的节点**（2026-10-13）

第一版为了"不管当前是哪个界面都能找到立绘"，直接从 `SceneTree.Root` 全树遍历，
凡节点名叫 `Visuals`/`Icon` 的 `Sprite2D` 就换图。实测日志：
```
[Wizard] 放弃游戏：已替换 25 个战败立绘节点。   ← 涅奥（应为 1）
[Wizard] 放弃游戏：已替换 33 个战败立绘节点。   ← 火堆（应为 1）
[Wizard] 放弃游戏：已替换 40 个战败立绘节点。   ← 商店（应为 1）
```
后果：
1. **换错人** —— `Visuals`/`Icon` 这两个名字原版怪物/角色也用，
   且遍历会碰到**预加载缓存里的场景实例**（包括商人自己的立绘）；
2. **污染缓存** —— 换掉的是缓存里那个节点的贴图，影响后续实例化。

✅ **正解：三重过滤，缺一不可**（`src/Scripts/Patches/WizardDeathSprite.cs`）
```csharp
节点名 ∈ { "Visuals", "Icon" }
&& sprite.IsInsideTree()                        // 排除预加载缓存
&& 沿父链的 SceneFilePath 以 "res://Wizard/" 开头   // 权威判据：是不是巫师自己的场景
```
修好后日志每次都是 `已替换 1 个`，且路径正确。

**另外两点**：
- 换贴图用 `sprite.SetDeferred(Sprite2D.PropertyName.Texture, death)`，
  而不是直接赋值 —— 我们是在 Harmony 回调里改别的节点的可渲染属性。
- **地面线对齐要用"画布底边"而不是硬编码像素偏移**：
  各场景 `scale` 不同（战斗 0.6039 / 火堆 0.4384 / 商店 0.875），
  保持 `position.y + H/2*scale` 不变即可（H = 该 Sprite 当前画的那整块画布高度）。

---

### 6.41 ⚠️⚠️⚠️ 「人工制品」只能由**引擎**抵消 —— 绝不要在施加前自己拦（2026-10-13）

**症状（用户实测）**：
1. 「燃烧」不能使「人工制品」减少层数；
2. 「禁书目录」4 种负面效果只减 2 层人工制品；
3. 「禁书目录」打掉最后一层人工制品、只上了最后的寒冷时，仍会触发「纵火狂」。

**根因：三个现象是同一个错误造成的** ——
上一轮我在 `SpellCmd.ApplyBurn` / `ApplyChill` 里加了
`if (DebuffUtil.BlockedByArtifact(target)) return;`，想"避免被骗触发"。
但**「减一层人工制品」是引擎做的**：
```
PowerCmd.Apply:131   modifiedAmount = Hook.ModifyPowerAmountReceived(...)   // artifact 把 amount 改成 0
PowerCmd.Apply:156   await Hook.AfterModifyingPowerAmountReceived(...)      // ★ artifact 在这里 Decrement 自己
PowerCmd.ModifyAmount:246  同上（叠层路径）
```
我们**提前 return** ⇒ 整条路径都没跑 ⇒ ① 层数不减。
禁书目录 4 种里被我拦掉的那些同样没走到引擎 ⇒ ② 只减 2 层。

而 ③ 更微妙：`BlockedByArtifact` 判的是"**现在**有没有 artifact"，
但引擎在判定之后<b>立刻把那一层减掉了</b> ⇒
"打掉最后一层"这种情况查询返回 false ⇒ 被误判成"没被抵消" ⇒ 照样触发。

#### ✅ 正解：让引擎自己抵消，我们只判断"这次施加是否被引擎接受"

| 场景 | 用什么判据 | 为什么 |
|---|---|---|
| **非燃烧负面**（寒冷/易伤/麻痹…） | `AbstractModel.AfterPowerAmountChanged` | `PowerCmd.Apply:157` 是 `if (modifiedAmount != 0m)` —— 被抵消时**根本不发**。旧版用 `BeforePowerAmountChanged`（在抵消**之前**发）所以会误触发。 |
| **燃烧** | `WizardEvents.BurnApplied` 的 **`landed`** 参数 | 燃烧有"取高值"语义，`AfterPowerAmountChanged` 在"层数没变"时也不发，会漏触发。而 landed 必须由**施加方**在施加那一刻用快照算出 —— 那时还看得见 artifact。 |

**关键实现细节**（`BurnPower.ApplyAbsolute`）：
```csharp
int before = target.GetPowerAmount<BurnPower>();
bool blocked = target.HasPower<ArtifactPower>();     // ★ 在施加前抓快照
// …写入…
int after = target.GetPowerAmount<BurnPower>();
return new BurnApplicationResult(after > before);    // 被抵消 ⇒ false
```
⚠️ 注意"目标已有更高层燃烧、这次取高值没升上去"要返回 **true**
（那是设计口径："施加动作本身算数"，见 `BurnTally` 类注释）。

⚠️ `AfterPowerAmountChanged` **没有 `target` 参数**，接受者是 `power.Owner`。

#### ⚠️ 顺带发现：`BurnPower.TryModifyPowerAmountReceived` 的 early-return 会漏掉 artifact
```csharp
// 首次施加时 Owner 尚未绑定，直接放行。
if (burn.Owner == null || burn.Owner != target) { return false; }
```
`return false` = "不改数值"，但 artifact 的
`Hook.ModifyPowerAmountReceived` **照样会被调用**（它是独立的 Hook 遍历），
所以这一条不影响 artifact 减层 —— **前提是我们不要在更外层提前 return**。

#### 📌 判断准则（写进 `DebuffUtil` 的类注释）
> 只有调用点本身就是"施加动作的发起处"、且**不需要让引擎消耗 artifact 层数**时，
> 才可以用 `DebuffUtil.BlockedByArtifact`。
> 凡是"要被 artifact 抵消并减层"的施加，**一律不要提前拦**。

> **方法论教训（第二次同类错误）**：上一轮我把 `BlockedByArtifact` 当成"通用的
> artifact 判据"到处加，却没先弄清"**artifact 的层数是谁减的、在哪一步减**"。
> 加拦截之前必须先确认：**我要拦掉的那条路径里，还夹带了什么我需要的副作用。**

---

### 6.42 遗物要订阅自定义事件时，生命周期跟**遗物**（不是跟战斗）（2026-10-13）

**症状**：遗物「铅咒板」在目标已有高层数燃烧、再施加**低层数**燃烧时不触发。
期望触发。用户建议"与「全知形态」「纵火狂」对齐"。

**根因**：燃烧是"取高值"的（<c>BurnPower</c>），低层数施加<b>不改变层数</b> ⇒
引擎的 <c>if ((int)modifiedOffset != 0) await Hook.AfterPowerAmountChanged(...)</c>
（<c>PowerCmd.cs:247</c>）**根本不发**。
而铅咒板当时<b>只</b>挂了 <c>AfterPowerAmountChanged</c>，所以收不到通知。

**修法**：额外订阅 <c>WizardEvents.BurnApplied</c>（它就是为"施加动作本身算数"
而存在的，在 <c>SpellCmd.ApplyBurn</c> 里无条件触发），
并按事件带来的 <c>landed</c> 过滤。

> ⚠️ 两条路都会到（层数上升时引擎钩子 + 事件），靠同一个去重标志收敛成一次。

#### ⚠️⚠️ 但订阅的生命周期与能力**不同** —— 照抄会出 bug

| | 能力（`PyromaniacPower` / `OmniscientFormPower`） | 遗物（`CurseTablet`） |
|---|---|---|
| 生命周期 | 每场战斗**新建**、战斗结束被清空 | **持久**，一直在 <c>Owner.Relics</c> 里 |
| 订阅时机 | <c>AfterApplied(Creature?, CardModel?)</c> | <c>AfterObtained()</c> |
| 退订时机 | <c>AfterCombatEnd</c> + <c>AfterRemoved(Creature)</c> | **只在** <c>AfterRemoved()</c> |
| 钩子签名 | 带参数 | **无参** |

⚠️ **若照抄能力那样在 <c>AfterCombatEnd</c> 退订，第二场战斗就再也收不到事件了。**
遗物的订阅必须跟遗物本身同生共死。

⚠️ <c>RelicModel</c> 的钩子是
<c>AfterObtained()</c> / <c>AfterRemoved()</c>（<b>无参</b>），
不是能力那套带参签名 —— 写错了会 <c>CS0115: 没有找到适合的方法来重写</c>。

⚠️ 常驻订阅要防御"遗物还在、但 Owner 已不成立"（旧局结束、实例未回收、新局开始）：
在回调第一行判 <c>Owner?.Creature == null</c> 直接返回。

#### 验证证据
- <c>RelicCmd.cs:53</c> 与 <c>RunManager.cs:735</c> 都会调 <c>relic.AfterObtained()</c>
  ⇒ 拾起时订阅**可靠**（不必再挂 <c>AfterCombatStart</c> 兜底）。
- IL 核实：<c>CurseTablet::AfterObtained</c> 含 <c>add_BurnApplied</c>、
  <c>Unsubscribe</c> 含 <c>remove_BurnApplied</c>、
  <c>&lt;OnBurnApplied&gt;d__14</c> 读 <c>landed</c> 字段。

---

### 6.43 `CanBeGeneratedInCombat`：哪些牌不能战斗内生成（2026-10-19）

**机制**：`CardModel.cs:643` 的虚属性，默认 `true`；置 `false` 即从"战斗内生成"池里排除。

**唯一两个使用点**：
| 位置 | 作用 |
|---|---|
| `CardFactory.FilterForCombat`（`CardFactory.cs:159-162`） | 被 `GetDistinctForCombat` / `GetForCombat` 调用 |
| `CardFactory` 变形选项（`:203`，仅 `isInCombat == true`） | 战斗内变形 |

⇒ **不影响**普通卡牌奖励、商店、牌库、局外池。

**原版全名单**（26 处，其中卡牌 23 张 + 药水 3 种）：

| 类别 | 卡牌 |
|---|---|
| 局外收益·回复生命 | `NotYet`（时候未到） |
| 局外收益·生命上限 | `Feed`（狂宴） |
| 局外收益·药水 | `Alchemize`（炼制药水） |
| 局外收益·金币 | `HandOfGreed`（贪婪之手）、`Royalties`（王国资产） |
| 局外收益·卡牌奖励 | `TheHunt`（狩猎） |
| 其他功能牌 | `HiddenGem`（未掘宝石）、`Abundance`（富足）、`Nightmare`（夜魇）、`Eidolon`（幻景）、`Transfigure`（重构）、`NeowsFury`（涅奥之怒）、`FranticEscape`（狂乱逃离） |
| 不可打出的状态/诅咒类 | `AscendersBane`、`Disintegration`、`MindRot`、`Sloth`、`Soot`、`WasteAway` |
| 药水 | `FairyInABottle`、`FruitJuice`、`RegenPotion` |

> ⚠️ wiki 说法**大体正确但有两处偏差**：
> ① 「王国资产」是 `Royalties`（不是 `Abundance`，后者中文是「富足」）；
> ② 名单里还有 `HiddenGem`/`Abundance`/`Nightmare`/`Eidolon`/`Transfigure`/
> `NeowsFury`/`FranticEscape` 等"功能牌"，以及 6 张不可打出的状态牌 ——
> wiki 只列了"局外收益"那 7 张，其余未提。

**本 mod 对齐**：给「修行」`Asceticism`（战斗结束给卡牌奖励）与
「治疗术」`HealingSpell`（回复生命）加 `CanBeGeneratedInCombat => false`。

**受影响的生成源**（都走 `FilterForCombat`）：
- 「暗黑神秘学」`DarkMysticism`（`CardFactory.GetDistinctForCombat`，按 Attack/Skill/Power 各生成 1 张）
- 「封印信」`SealedLetter`（同上，只生成 Power 牌）

排除后池子仍充足：Skill 23→22、Power 11→10（Attack 无变化）。

---

### 6.44 「失忆」：`ModifyHandDraw` 只作用于**回合开始的 5 张**（2026-10-19）

**语义变更**：`Amount` 从"少抽几张（一次性）"改成"还要影响几个回合"，
每回合固定少抽 **1** 张。

**关键事实：`ModifyHandDraw` 全游戏只有一个调用点** ——
`CombatManager.SetupPlayerTurn` 里的
`Hook.ModifyHandDraw(state, player, 5m, out ...)`（`CombatManager.cs:902`），
紧接 `:921` 的 `CardPileCmd.Draw(handDraw)`。
**回合内的"抽 N 张"效果不经过这个钩子** ⇒ "回合开始时少抽"天然成立。

**时序**（行号已核对）：
```
:900  Hook.BeforeHandDraw
:902  Hook.ModifyHandDraw(5m)        ← 削减抽牌数
:903  Hook.AfterModifyingHandDraw
:921  CardPileCmd.Draw(handDraw)
:923  Hook.AfterPlayerTurnStart      ← 扣层（每回合恰一次）
```

⚠️ **扣层不能用 `AfterModifyingHandDraw`**：
`Hook.ModifyHandDraw`（`Hook.cs:1692-1716`）只在
`(int)num2 != (int)num`（数量真的变了）时才把 modifier 收进 `modifiers`；
`Hook.AfterModifyingHandDraw`（`:751-761`）只对 `modifiers` 里的模型回调。
于是"基础抽牌数已经是 0"（如同时中了原版「心灵腐化」）时
`Math.Max(0, 0-1) == 0` 没变 ⇒ 回调不触发 ⇒ **层数永远不减少，Debuff 卡在场**。

⇒ 改用 `AfterPlayerTurnStart`（`AbstractModel.cs:1320`）：在抽牌**之后**、
**每回合恰一次**、与数量是否变化无关。

**扣层方式**：`PowerCmd.Decrement(this)`（`PowerCmd.cs:184-187`），
与「模糊」`BlurPower`、「缓冲」`BufferPower` 同一写法。
`ModifyAmount` 末尾 `if (power.ShouldRemoveDueToAmount()) await Remove(power);`
（`:251-254`），而 `ShouldRemoveDueToAmount`（`PowerModel.cs:478-489`）
对非 `AllowNegative` 的计数型能力在 `Amount <= 0` 时返回 true
⇒ **归零自动移除，不需要手动 `Remove`**。

**IL 核实**（部署后 dll）：
```
ModifyHandDraw:            owner.Player 判定 → Amount>0 判定
                           → Math.Max(Decimal.Zero, count - Decimal.One)   ← 减 1，不是减 Amount
.cctor:                    CardsPerTurn = Decimal.One
<AfterPlayerTurnStart>:    get_Player → get_Amount → Flash → PowerCmd::Decrement
```

> ⚠️ `design.md:173` 仍是旧文案（"你在下个回合少抽1张牌"），
> 已在本轮报告中标注待用户自行更新。

---

### 6.45 战斗内改费：`SetThisCombat` 是"持续维持"的正确 API（2026-10-19）

**问题**：`Myth`「迷思」要把手牌耗能随机成 0–3 并**维持整场战斗**（可被后续效果覆盖）。

**答案**：`card.EnergyCost.SetThisCombat(cost)`（`CardEnergyCost.cs:238-244`），
它往 `_localModifiers` 里加
`LocalCostModifier(cost, Absolute, EndOfCombat)`。

**为什么够"持续"**：
- `GetWithModifiers`（`:109-115`）**按加入顺序**依次应用 `_localModifiers`
- `Absolute` 的语义是"把费用设为该值"（见 `LocalCostModifier` 类注释的分步示例）
  ⇒ **后加入的覆盖先加入的**
- 过期时机是 `EndOfCombat`

⇒ 结果正好是：换了回合仍在；再打一次「迷思」会被新值覆盖；
其它加/减费效果按其自身 modifier 语义参与计算。**不需要任何自定义状态字段。**

⚠️ **X 费牌必须跳过**：`EnergyCost.Canonical < 0` 表示费用为 X
（`ConfusedPower.cs:40-43` 就是这么判的）。给 X 费牌设绝对值会把 X 变成定值。

⚠️ 随机源用 `RunState.Rng.CombatEnergyCosts.NextInt(4)` —— 与「混乱」`ConfusedPower` 同一个流。
视觉反馈也照抄：`NCard.FindOnTable(card)?.PlayRandomizeCostAnim()`。

#### 与「混乱」`ConfusedPower` 的区别（用户明确要求）
| | 混乱（异蛇之眼） | 迷思 |
|---|---|---|
| 触发时机 | `AfterCardDrawn`（**每次抽到**时） | 打出时**遍历当前手牌** |
| 结果 | 之后每抽一次都可能再变 | 本次设定后固定，除非被再次改写 |

---

### 6.46 「每回合一张免费牌」：拆成**载体能力**才能真正在回合开始掉层（2026-10-19 定稿）

**用户方案（优于我最初的两版）**：

1. 新增**载体能力** `FreeThisTurnPower`（「本回合免费」，`Amount` = 本回合还剩几张免费牌）
   - 描述：`本回合你打出的第{Amount}张牌免费。`
   - **每打出一张牌 -1 层**
   - **玩家回合结束必然移除**（`Remove`，不能只靠归零自动移除）
2. `TelepathyPower`（通灵）的 `AfterEnergyReset` 里：
   - 先给玩家施加 **1 层** `FreeThisTurnPower`
   - **然后通灵自身 -1 层**

⇒ 通灵就**必然**每回合开始掉层 —— 当回合的效果已经沉降到独立载体上，
   载体被移除也轮不到通灵，反之亦然。

#### 为什么这个拆分是必须的

「本回合第 1 张牌免费」是**贯穿整个回合**的被动效果，而
`PowerCmd.Decrement` → `ModifyAmount(-1)` 末尾
`if (power.ShouldRemoveDueToAmount()) await Remove(power)`
（`PowerCmd.cs:251-254`），计数型能力 `Amount <= 0` 即移除
（`PowerModel.cs:478-489`）。
因此**同一个能力不可能既"回合开始掉层"又"整回合持续生效"** ——
最后一层掉的瞬间它就消失了。

拆成两个能力后两个诉求各自成立：
| | 通灵 | 载体「本回合免费」 |
|---|---|---|
| 寿命单位 | 回合 | **本回合内** |
| 掉层时机 | 回合开始（`AfterEnergyReset`） | 每打一张牌 |
| 移除时机 | 归零即移除 | **回合结束必然移除** |
| 作用 | 计时器 | 真正提供 0 费 |

#### 结算点：`AfterEnergyReset`（与「整理」一致）

```csharp
// EnergyNextTurnPower.cs:23-31（「整理」TidyUp 用的原版效果）
public override async Task AfterEnergyReset(Player player)
{
    if (player == base.Owner.Player)
    {
        await PlayerCmd.GainEnergy(base.Amount, player);
        await PowerCmd.Remove(this);
    }
}
```
⇒ 回合开始（能量重置那一刻）就是标准结算点。

#### 载体的实现要点

- **免费**：照抄 `VoidFormPower.cs:85-109`，重写
  `TryModifyEnergyCostInCombatLate` + `TryModifyStarCost`，都返回 `0m`。
  只对 `PileType.Hand` / `PileType.Play` 生效（同 `VoidFormPower.ShouldSkip`）。
- **掉层**：`AfterCardPlayed` → `PowerCmd.Decrement(this)`；
  **排除自动打出**（`IsAutoPlay`）与非本人的牌，只看同一次连击的最后一张。
- **回合结束移除**：`BeforeSideTurnEnd`（`participants.Contains(Owner)`）→ `PowerCmd.Remove(this)`。
  ⚠️ **不能只 `Decrement`**：若有没用掉的层数，它会残留到下一个回合，
  变成"跨回合累计"，与"本回合"语义冲突。

#### 时序

```
:898  Hook.AfterEnergyReset     ← 通灵：施加 1 层载体 → 自己 -1 层
:902  Hook.ModifyHandDraw(5m)
:921  CardPileCmd.Draw(...)
:923  Hook.AfterPlayerTurnStart
…出牌…                          ← 载体 TryModify*Cost → AfterCardPlayed 掉 1 层
回合结束                         ← 载体 Remove（无论用没用掉）
```

### 6.47 变化（Transform）的两个前置约束（2026-10-19）

`CardCmd.Transform`（`CardCmd.cs:374-409`）在下面两种情况会**抛异常**：

```csharp
if (!item.Original.IsTransformable)
    throw new InvalidOperationException("Can't transform … because it's un-transformable.");
if (replacement == null)
    throw new InvalidOperationException($"Attempting to transform un-transformable card …");
```

⇒ **调用前必须过滤 `IsTransformable`**（`CardModel.cs` 里：带 `Eternal` 且
在 `Deck` 堆时才是 false；手牌里的牌通常可变化）。
「泛灵论」是"变化**所有**手牌"，不筛会在遇到不可变化牌时整张卡报错。

**RNG 用 `RunState.Rng.CombatCardSelection`**（与 `EntropyPower` 一致）。

**"变化后给新牌上词条"**：`TransformToRandom` 返回 `CardPileAddResult`，
取 `.cardAdded` 才是新牌；顺序必须是"先变化、再 `CardCmd.ApplyKeyword`"。

**遍历前必须 `ToList()` 快照手牌** —— 变化会替换手牌元素。

---

### 6.48 「（保留）」在 design.md 里可以表示"升级才获得该词条"（2026-10-19）

`泛灵论 - 0 - 稀有 - 技能 （保留）抽1张牌。…`
这里的 `（保留）` **不是**升级数值，而是"升级后获得「保留」"。
⇒ `CanonicalKeywords` 留空，在 `OnUpgrade()` 里
`AddKeyword(CardKeyword.Retain)`（与「熵」`Entropy` 升级加「固有」同一写法）。
卡面文案**不写「保留」**（基础版没有该词条）。

> ⚠️ 读 design.md 时注意区分：括号里是**数字**就是升级数值，
> 是**词条名**就是"升级后获得该词条"。

---

### 6.49 「灼伤」（原版状态牌 `Burn`）≠ 本 mod 的「燃烧」减益（2026-10-21）

**命名冲突**：两者英文名**都是 "Burn"**，中文才区分。

| | 中文 | 英文 | 类型 | 代码 |
|---|---|---|---|---|
| 减益 | 燃烧 | Burn | `PowerModel` | `Wizard.Scripts.Powers.BurnPower` |
| 状态牌 | 灼伤 | Burn | `CardModel`（Status） | `MegaCrit.Sts2.Core.Models.Cards.Burn` |

⇒ 写代码时**必须用别名**区分，否则 `Burn` 到底指哪个完全靠猜：
```csharp
using BurnCard = MegaCrit.Sts2.Core.Models.Cards.Burn;
```
⇒ 悬停提示也要分开给（原版「超频」`Overclock` 就是这么做的）：
`HoverTipFactory.FromCard<BurnCard>()` + `HoverTipFactory.FromPower<BurnPower>()`。

**原版 `Burn`（灼伤）的规格**（`Burn.cs`）：
`CardType.Status` / `CardRarity.Status` / 基础费用 **-1** / `CardKeyword.Unplayable` /
`MaxUpgradeLevel => 0` / **回合结束时若在手牌中则受 2 点伤害**。

---

### 6.50 战斗中往牌堆塞牌：`AddGeneratedCardToCombat`（2026-10-21）

「决心」重做后要把 1 张「灼伤」放进**抽牌堆**。照抄原版「超频」`Overclock.cs:31-33`：

```csharp
CardModel burnCard = combatState.CreateCard<BurnCard>(Owner);
CardCmd.PreviewCardPileAdd(
    await CardPileCmd.AddGeneratedCardToCombat(burnCard, PileType.Draw, Owner));
await Cmd.Wait(0.5f);
```

三个要点：
1. **造牌用 `CombatState.CreateCard<T>(Player)`**（`ICombatState.cs:103`）——
   得到属于本次战斗的新实例。
2. **加牌用 `CardPileCmd.AddGeneratedCardToCombat`**（`CardPileCmd.cs:267`），
   **不要**用普通 `Add`：
   - 它会把"生成了这张牌"记进战斗历史；
   - 它会校验"牌不能已经属于某个牌堆"（否则抛 `InvalidOperationException`）；
   - 它要求是**战斗内牌堆**（`newPileType.IsCombatPile()`）。
3. `CardCmd.PreviewCardPileAdd(result)` + `Cmd.Wait(0.5f)` 给玩家看得见的反馈。

⚠️ `CardPilePosition` 枚举 = `{None, Bottom, Top, Random}`；
design.md 只写"加入你的抽牌堆"、未指定顶部 ⇒ 用默认 `Bottom`。

---

### 6.51 「决心」重做时删掉的旧机制（2026-10-21）

旧版「决心」（`给予自身 1 层易伤、1 层脆弱、3 层燃烧`）里有一段
`MakeDropNextTurn`：把 `VulnerablePower` / `FrailPower` 的
`SkipNextDurationTick` 从引擎默认的 `true` 改回 `false`，
让"自己给自己的减益"在下个自己回合开始就掉层。

**新版去掉了易伤与脆弱 ⇒ 这段整段删除。**
燃烧 `BurnPower` 不是 duration 型能力（`StackType.Counter`，回合开始结算伤害但**不衰减**），
不吃 `TickDownDuration` 那套规则，所以**不需要任何掉层修正**。

> 📌 保留这条记录是为了避免以后有人"重新实现"时把那段 hack 一起搬回来 ——
> 它只对 `Vulnerable`/`Frail`/`Weak` 这类 duration 能力有意义。

---

### 6.52 「全知形态」的"本回合"记忆改为**敌我双方回合开始都重置**（2026-10-21）

**旧行为**：只在**玩家**回合开始清空 `_appliedThisTurn`
（`side == Player && participants.Contains(Owner)`）。
⇒ "本回合"只覆盖玩家自己的回合，**敌人回合里施加的负面效果会被算作"已给过"**。

**问题场景**（用户提出）：
「冰之城墙」<see cref="FrostWallPower"/> 是"本回合敌人每攻击一次，
就给敌人 1 层冻结 + 2 层寒冷"—— 它的施加**发生在敌人回合**（敌人攻击时）。
若玩家在自己回合已经给过寒冷，敌人回合这次就不会触发「全知形态」的抽牌。

**新行为**：`AfterSideTurnStart` 里**无条件** `_appliedThisTurn.Clear()`。
"本回合" = **当前进行中的那一方的回合**。

⇒ 敌人回合开始会重新清空一次，于是敌人回合中途（被攻击后）施加的寒冷/冻结算作
"本回合第一次" ⇒ 照常给能量与抽牌。

#### ⚠️ 两个易错点

1. **不能保留 `participants.Contains(Owner)` 这半个条件**：
   `participants` 是"**正在开始回合的那一方**的生物"，
   敌人回合时里面全是敌人，永远不含玩家 ⇒ 保留它等于敌人回合仍不重置。
2. **可以无条件清空**：`Hook.AfterSideTurnStart`（`Hook.cs`）遍历
   **全部**战斗监听者（不分阵营），而本方法只在战斗中触发，
   清空一个纯内存 `HashSet` 没有任何副作用。

> 📌 **「熔火审判」`PyroJudgmentPower` 不要跟着改**：
> 它的 `AfterSideTurnStart(side = Player)` 是"每回合把应施加的燃烧层数 +1"，
> 属于**自身成长节奏**，与"本回合已给过哪些种类"的记忆无关。

**卡面文案无需改动**：能力文案是"每当你给予敌人**本回合**未给予过的一种负面效果时…"，
"本回合"在新口径下依然成立（只是从"玩家回合"扩展为"当前方回合"）。

**IL 核实**（部署后 dll）：
```
OmniscientFormPower::AfterSideTurnStart:
    ldarg.0
    ldfld  HashSet`1<ModelId> _appliedThisTurn
    callvirt HashSet`1::Clear()
    call   Task::get_CompletedTask()
```
—— 没有任何 `get_side` / `Contains` 调用。

---

### 6.53 build.ps1 的导入噪音过滤补一条 `EditorSettings`（2026-10-21）

`build.ps1` 会扫描 Godot `--import` 日志里以 `ERROR/Failed` 开头的行，
按 `$expectedMissing`（原版资源缺失，如 `res://src/`、`res://addons/mega_text/`）
与 `$expectedNoise`（headless 噪音）过滤。

本次构建冒出一条此前没见过的：

```
ERROR: Condition "!EditorSettings::get_singleton() || !EditorSettings::get_singleton()->has_setting(p_setting)" is true. Returning: Variant()
```

这是 **headless 模式下没有 `EditorSettings` 单例**导致的编辑器侧噪音，
与工程内容无关（pck 仍正常生成）。已在 `$expectedNoise` 补
`'EditorSettings::get_singleton'`，重新构建后恢复输出"资源导入完成"。

---

## 10.5 卡面文案的 `[blue]` 只用于「雷电伤害 / 寒冰伤害」（2026-10-21 用户纠正）

**用户原话**：「无论中英文，卡面文本本地化中的数字都不需要使用 `[blue]` 修饰，
用 `[blue]` 修饰的关键字只有"雷电伤害""寒冰伤害"。
用 `[blue]` 修饰数字是**悬停 buff 标识变量**的习惯，不要扩延到卡面文本。」

| 位置 | 数字要不要 `[blue]` |
|---|---|
| `localization/*/cards.json`（**卡面**） | ❌ **不要** |
| `localization/*/powers.json`（**悬停 / 能力文案**） | ✅ 要（那是标识变量的习惯） |

卡面里保留 `[blue]` 的只有两个**关键字**：
`[blue]雷电伤害[/blue]` / `[blue]寒冰伤害[/blue]`（英文 `[blue]Lightning damage[/blue]` / `[blue]Ice damage[/blue]`）。

> ⚠️ 我在 v0.3.5 及之前写过 `[blue]1[/blue]张手牌`、`[blue]2[/blue]层` 这类，
> 已由用户于 2026-10-21 手工全部修正（`cards.json` 中现为 0 处）。
> **以后的卡面文案：数字直接写，不加任何颜色标记。**

核查方法（应输出 0）：
```python
re.findall(r"\[blue\]\d", cards_json_text)
```

---

## 10.6 改工坊描述时，断言别硬编码引号样式（2026-10-21）

给 v0.3.6 写描述脚本时，一条"原有修复仍在"的断言写成
`"修复了遗物“铅咒板”" in desc` 而**失败** —— 实际文案用的是**直角引号**
`修复了遗物「铅咒板」在给予「燃烧」效果时结算异常的问题。`。

真正的安全性来自**行级多重集合比对**（`Counter(old) - Counter(new)` 必须为空、
`Counter(new) - Counter(old)` 必须恰等于本次要加的行）—— 那条断言当时是 **OK** 的，
证明没有任何行被删改。硬编码引号只是我自己写错的无关断言。

> 📌 经验：**内容正确性靠多重集合比对**；关键字断言只用来抽查语义，
> 别把不确定的**标点样式**写死进断言（中文弯引号 / 直角引号 / 全角括号都可能）。

---

## 11. 线上仓库（2026-10-21 建立）

**https://github.com/Traumere7/sts2mod-wizard**（**public**，默认分支 `main`）

首个提交 `9a310fb`「chore: 初始存档（v0.3.6）」，**607 个文件**
（src 594 / docs 10 / build.ps1 / design.md / .gitignore）。

### 11.1 未纳入版本库的内容

| 路径 | 原因 |
|---|---|
| `art/` `logs/` `reference/` | 用户指定排除（reference 有 3.2 GB） |
| `build/` | 内含 `Wizard.pck` **~106 MB**，**超过 GitHub 单文件 100 MB 硬上限**，推送必失败 |
| `src/.godot/` | Godot 导入缓存（~46 MB），可完全重新生成 |
| `*.pck` | 打包产物 |

### 11.2 ⚠️ 仓库级 `core.autocrlf=false` 是刻意设的

系统级 gitconfig（`C:/Program Files/Git/etc/gitconfig`）设了 `core.autocrlf=true`，
会把换行统一转换。而本工程**换行本来就混用**：
`.cs`/`.json`/`.md`(docs 里新建的) 是 LF，`build.ps1`/`design.md` 是 CRLF。
开着 autocrlf 会导致**每次 checkout 后一堆文件显示"已修改"**（假改动）。

⇒ 已设 `git config --local core.autocrlf false`，**存档保字节原样**。
验证方法：`git ls-files --eol <file>`，应满足 `i/…` 与 `w/…` 相同。

### 11.3 推送工具链

`gh` CLI 已登录（账号 **Traumere7**，token scope 含 `repo`），
走 HTTPS 推送，**不需要 SSH key、也不需要输入密码**。
仓库创建命令：`gh repo create sts2mod-wizard --private --source . --remote origin --push`

> 📌 根目录**没有 README.md** —— 所有原根目录文档（含 `README.md`）都已收进 `docs/`。
> 用户原本的说法是"readme 以外收进 docs"，若希望 README 回到根目录，把它移出来即可。

### 11.4 目录调整（2026-10-21 用户操作）

· `design.md` 移入 `docs/`（内容权威来源不变，路径变为 `docs/design.md`）
· `README.md` 放在**仓库根目录**（GitHub 首页渲染），已按项目现状重写

### 11.5 构建产物走 GitHub Release 附件（二进制不进仓库）

| | git 仓库 | Release 附件 |
|---|---|---|
| 单文件上限 | **100 MB**（硬限制，超了推送直接失败） | **2 GiB** |
| 克隆成本 | 计入 `git clone` | 不计入 |

⇒ `Wizard.pck`（~106 MB）**只能**作为 Release 附件分发。

> 📌 **发版刻意不自动化**（用户 2026-10-21 明确否决把它加进 `build.ps1`）：
> 代码通常要迭代好几次才打包发布一次，发版是**独立的一环**，
> 只由人判断时机后手动执行。**不要再提议给 `build.ps1` 加 `-Release` 之类的参数。**
**发布流程**（每次发版）：
1. 构建并部署（`build.ps1` 会自动提交源码）
2. 从 `…\Slay the Spire 2\mods\Wizard\` 取 `Wizard.dll` / `Wizard.json` / `Wizard.pck`
3. 打包：`Compress-Archive -Path <三件> -DestinationPath Wizard-v<ver>.zip`
4. 说明写到 `docs/releases/v<ver>.md`
5. `gh release create v<ver> Wizard-v<ver>.zip --title "v<ver>" --notes-file docs/releases/v<ver>.md`

⚠️ `gh release create --target <sha>` 会报 `Release.target_commitish is invalid` ——
**省略 `--target`** 即可（默认取默认分支当前提交）。

首个 release：**v0.3.6**，附件 `Wizard-v0.3.6.zip`（104.7 MB），
dll `BBCF409E` / json `0EA48CCB` / pck `12A4D7C7`。
已实测：下载回读 → 解压 → 三个文件 MD5 与部署目录完全一致。

### 11.6 build.ps1 第 5 步：自动提交

构建完成后自动 `git add -A` → `commit` → `push`：
· 参数 `-NoCommit` 可跳过
· 工作区干净则跳过
· 不是 git 仓库则跳过
· **commit/push 失败只打警告，绝不让构建失败**（`$ErrorActionPreference` 临时降为 Continue），
  因为 `$ErrorActionPreference = 'Stop'` 会把 git 的 stderr 包装成终止性错误
· 提交信息格式：`build: v<版本>（dll <8位> / pck <8位>）` + 变更清单

⚠️ **每次构建 dll/pck 的哈希都会变**（编译与打包含时间戳），
所以「工坊上那份是旧版本」的提示在没发版的构建里必然出现，属正常现象。

### 11.7 ⚠️ HTTPS 推送被网络阻断 ⇒ remote 改用 SSH（2026-10-21 实测）

构建时自动提交后推送失败，报错：
```
fatal: unable to access 'https://github.com/...':
  TLS connect error: error:0A000126:SSL routines::unexpected eof while reading
```
**排查结论**：
| 检查 | 结果 |
|---|---|
| `gh api`（Go 的 TLS 栈） | ✅ 正常 |
| `Invoke-WebRequest https://github.com` | ✅ HTTP 200 |
| `git push` HTTPS（OpenSSL） | ❌ TLS connect error |
| `git push` HTTPS（`http.sslBackend=schannel`） | ❌ schannel: failed to receive handshake |
| `ssh -T git@github.com` | ✅ `Hi Traumere7!` |

⇒ 是**网络层对 git 的 HTTPS 连接**做了干扰（其他客户端的 TLS 都正常），
不是 git 配置问题，重试 3 次均失败。**SSH key 已注册在 GitHub 上，可用**。

**解决办法**：
```powershell
git remote set-url origin git@github.com:Traumere7/sts2mod-wizard.git
git push --set-upstream origin main      # 已设为跟踪分支
```
已把 remote 永久改成 SSH。`build.ps1` 的推送失败提示里也加了这个兜底提示。

> 📌 以后若再遇到 `git push` 失败，**先试 SSH**，不要浪费时间调 `http.version` / `sslBackend`。

### 11.8 发版记录

| 版本 | 日期 | 主要改动 | 附件 |
|---|---|---|---|
| v0.3.6 | 2026-10-21 | 「决心」重做；「全知形态」记忆在敌人回合也重置 | `Wizard-v0.3.6.zip` |
| v0.3.7 | 2026-10-21 | 「净罪」每张给 2 点法术增益 + 2 点敏捷；升级改为降费 1→0 | `Wizard-v0.3.7.zip` |
| v0.3.8 | 2026-10-22 | 新增特殊事件「火山贤者」+ 特殊怪物「火山巨兽」（含精英音乐与专属背景） | `Wizard-v0.3.8.zip` |
| v0.3.9 | 2026-10-25 | 新增卡牌「镜像」「催化」；英文区域名词统一 [gold] | `Wizard-v0.3.9.zip` |
| v0.4.0 | 2026-10-25 | 「镜像」不再复制镜像自身；简介删去天火浩荡 / 引燃两行 | `Wizard-v0.4.0.zip` |
| v0.4.1 | 2026-10-25 | 修复多人「通灵」串号 + 「天火浩荡」无视燃烧免疫；简介「问题修复」整节换成这两条 | `Wizard-v0.4.1.zip` |
| v0.4.2 | 2026-10-28 | 新增「冰矢」「杰作」；简介英文去掉 [gold]/[blue] 颜色标签 | `Wizard-v0.4.2.zip` |
| v0.4.3 | 2026-10-30 | 新增卡牌「启示」+ 事件「秘仪之间」；「升级过的」加 gold | `Wizard-v0.4.3.zip` |
| v0.4.5 | 2026-10-31 | 平衡性调整：泛灵论/镜像/净罪/天火浩荡；镜像换卡图 | `Wizard-v0.4.5.zip` |
| v0.4.6 | 2026-11-02 | 替换美术开关+基建（简介**未改**，更新说明仅写"新增了部分拓展功能"）；选人界面去掉压暗遮罩 | `Wizard-v0.4.6.zip` |
| v0.4.7 | 2026-11-03 | 卡牌演出调整（借用原版特效/音效）+ 商店立绘独立；简介只在「其他」加一句 | `Wizard-v0.4.7.zip` |
| v0.4.8 | 2026-11-04 | 若干卡牌特效 + **繁体中文 / 日文本地化**（zht / jpn 各 10 个 json）；工坊 tag 增加 tchinese / japanese | `Wizard-v0.4.8.zip` |
| v0.4.9 | 2026-11-04 | 修复「腐化」附魔法术牌多扣「法术增益」层数血量（SpellProps.Resolve 兜底分支加攻击前置）；简介「问题修复」加一条、「其他」删前 4 条 | `Wizard-v0.4.9.zip` |
| v0.5.0 | 2026-11-08 | 新增 6 张卡（含全新「以太」伤害：三系并集）+ 1 张衍生牌；简介「新增卡牌」整段替换、总数 65→72 | `Wizard-v0.5.0.zip` |
| v0.5.2 | 2026-11-09 | 新增 3 张卡（孔雀之尾 / 创生 / 图书馆）；简介卡牌数 72→75、「新增卡牌」追加 3 条 | `Wizard-v0.5.2.zip` |
| v0.5.3 | 2026-11-09 | 修「纵火狂 × 燃烧之魂」活力结算；简介「问题修复」整节换成一句（中英同步） | `Wizard-v0.5.3.zip` |

每个版本的说明归档在 `docs/releases/v<版本>.md`（同时用作 `gh release create --notes-file`）。

#### 📌 附件校验：用 API 的 `digest` 代替“下载回来比对”

本机网络对 github 的 HTTPS **大文件下载**会中途断
（`wsarecv: An established connection was aborted by the software in your host machine`），
104 MB 的附件经常只下到 20 MB 左右。

⇒ 更稳的校验方式（**无需下载**）：

```powershell
gh api repos/<owner>/<repo>/releases/tags/v<ver> --jq '.assets[] | "\(.name) \(.size) \(.digest)"'
Get-FileHash <本地 zip> -Algorithm SHA256
```

GitHub 会返回附件的 `sha256:<hex>`；与本地哈希 + **精确字节数**一并比对，
即可证明远端与本地字节完全一致。v0.3.7 实测一致：
`sha256:0465552384…f036`，109,753,922 B。

> 小文件（如通过 `gh api .../contents/...` 取源码）不受影响，只有大附件下载会断。

---

## 12. 怪物系统（2026-10-22 首次实现：火山巨兽 + 火山贤者）

本项目第一个怪物与第一个"事件内战斗"。以下结论都经实测/IL 核实。

### 12.1 三件套：Monster / Encounter / Event

| 层 | BaseLib 基类 | 关键重写 |
|---|---|---|
| 怪物 | `CustomMonsterModel` | `MinInitialHp` / `MaxInitialHp` / `CreateCustomVisuals()` / `AfterAddedToRoom()` / `GenerateMoveStateMachine()` |
| 遭遇战 | `CustomEncounterModel` | `AllPossibleMonsters` / `IsValidForAct` / `GenerateMonsters()` / `ShouldGiveRewards` |
| 事件 | `CustomEventModel`（继承游戏 `EventModel`） | `GenerateInitialOptions()` / `IsShared` / `IsAllowed` |

注册是**自动**的：`CustomMonsterModel` / `CustomEncounterModel` / `CustomEventModel`
的构造函数都会往 `CustomContentDictionary` 注册，而
`Entry.Initialize()` 里的 `ScriptManagerBridge.LookupScriptsInAssembly` 负责实例化扫描到它们。
**不需要任何 `[Pool]` 之类的特性。**

### 12.2 单贴图怪物：场景与贴图尺寸

怪物视觉是一个 `.tscn`，**四个节点名必须完全一致且勾选 Access as Unique Name**：

```
VolcanicBeast (Node2D)
├── Visuals    Sprite2D     ← 怪物本体贴图
├── Bounds     Control      ← 命中框（宽度参与多怪排布：Sum(Bounds.Size.X)）
├── CenterPos  Marker2D     ← 血条/特效锚点
└── IntentPos  Marker2D     ← 意图图标位置
```

`CreateCustomVisuals()` 用 `NodeFactory<NCreatureVisuals>.CreateFromScene(path)`
（若场景自带脚本则改用 `CustomVisualPath`）。

⚠️ **`.tscn` 里不要写 `;` 注释** —— 原版 126 个怪物场景里一个都没有，
`load_steps` / `format` 之外的注释没有可靠先例，不值得冒险。

#### 贴图该多大（用户问过）

- 游戏基准分辨率 **1920×1080**（`project.godot` 的 `window/size/viewport_*`），
  且 `stretch/mode = canvas_items`
- `Sprite2D` **默认 1:1 按贴图像素绘制**（不缩放）
- 原版 **123 个怪物场景**的 `Bounds` 实测：
  - 高度 **中位 300 px**、25% 分位 201、75% 分位 367、范围 94~642
  - 宽度中位 274 px

⇒ **只给一张贴图时，直接画成"最终屏幕尺寸"最省事**：
**512×512 PNG**，怪物主体占画面 ~70–80%（≈360–400 px 高），四周留透明边，
场景里 `scale = 1` 即可 —— 本项目的占位贴图就是这么做的。

若要高分辨率源图：**1024×1024 + 场景里 `scale ≈ 0.4`**
（原版 `the_spear` 就是 1000×1000 @ scale 0.2755）。

Godot 4 不强制 2 的幂，但用 512/1024 对 mipmap 与压缩更友好。

### 12.3 怪物 AI：意图 + 状态机

```csharp
MoveState claw = new("FLAME_CLAW", FlameClawMove,
    new MultiAttackIntent(3, 4),   // 3 伤 × 4 段
    new DebuffIntent());
claw.FollowUpState = smash;
return new MonsterMoveStateMachine([claw, smash, eruption], claw);
```

- 意图构造：`SingleAttackIntent(int)`、`MultiAttackIntent(int dmg, int repeat)`、
  `DebuffIntent(bool strong=false)`、`BuffIntent()`、`StatusIntent(int count)`
- 招式方法签名固定 `async Task XxxMove(IReadOnlyList<Creature> targets)`
- 招式名进 `monsters.json` 的 `{ENTRY}.moves.{MOVE_ID}.title`

**动态数值要现读**：本项目的「喷火」层数决定给玩家多少燃烧，
出招时用 `Creature.GetPowerAmount<FireSpitPower>()`（`Creature.cs:596`），
不要缓存 —— 第 3 招会把它 +2。

### 12.4 战斗内塞状态牌进弃牌堆

照抄原版「超频」`Overclock`：

```csharp
CardModel burn = CombatState.CreateCard<Burn>(player);
await CardPileCmd.AddGeneratedCardToCombat(burn, PileType.Discard, player);
```

### 12.5 事件内触发战斗

```csharp
public override bool IsShared => true;              // ⚠️ 必须
EnterCombatWithoutExitingEvent<VolcanicBeastEncounter>(extraRewards, shouldResumeAfterCombat: false);
```

- ⚠️ **`IsShared` 必须为 true**：`EventModel.cs:573-576` 在非共享事件里直接抛
  `InvalidOperationException`。design.md 也写了"多人合作：是"。
- ⚠️ **不要把 `LayoutType` 设成 `EventLayoutType.Combat`**：
  `EventModel.cs:577-580` 禁止"Combat 布局 + 战后返回"，
  而本事件前面还有 3 个选项要显示。保持默认布局。
- 「后续文案 → 战斗按钮 → 进战斗」两步结构照抄 `DenseVegetation`：
  `SetEventState(文案, [Option(Fight, ...)])`。
- 关掉遭遇战自带奖励（`ShouldGiveRewards => false`），全部奖励走 `extraRewards`，
  否则会多出一份精英奖励。

### 12.6 ⚠️ `RelicReward(RelicModel, Player)` 必须传可变实例（2026-10-22 实测崩过）

```csharp
// ❌ 抛 CanonicalModelException: Canonical model of type TriaPrima used in incorrect place.
new RelicReward(ModelDb.Relic<TriaPrima>(), player);

// ✅
new RelicReward(ModelDb.Relic<TriaPrima>().ToMutable(), player);
```

`RelicReward..ctor(RelicModel, Player)` 内部会 `AssertMutable()`。
同一坑对 `RelicCmd.Obtain(...)` 也成立（`CONTEXT` 里「规则怪谈」已经是 `.ToMutable()`）。

> 判据：**凡把 `ModelDb.Xxx<T>()` 的结果交给"运行期数据"接口，先 `.ToMutable()`。**
> 但 `Monster<T>()` 在 `AllPossibleMonsters` 里**不要** ToMutable（那是静态声明），
> 只在 `GenerateMonsters()` 里 ToMutable —— 两者容易看反。

### 12.7 事件/怪物的本地化文件

新增两个此前不存在的文件（与 `cards.json` 同级）：

```
localization/{zhs,eng}/monsters.json      {ENTRY}.name / .moves.{ID}.title / .moves.{ID}.banter
localization/{zhs,eng}/encounters.json    {ENTRY}.title / {ENTRY}.loss
```

`{ENTRY}.loss` 是**死因文案**，`{character}` 由引擎注入。
事件仍在 `events.json`，键形如
`{ENTRY}.title` / `.pages.INITIAL.description` / `.pages.INITIAL.options.{OPT}.{title|description}`
/ `.pages.{OPT}.description` / `.loss`。

### 12.9 ⚠️ `ShouldGiveRewards = false` 会把事件的 `extraRewards` 一起吃掉

**现象**：事件战斗打赢后**什么都不弹、直接回地图**。

**根因**（`RewardsCmd.cs:20-36`）：

```csharp
if (encounter != null && !encounter.ShouldGiveRewards)
    rewardsSet = new RewardsSet(player).EmptyForRoom(room);   // 空集合
else
    rewardsSet = new RewardsSet(player).WithRewardsFromRoom(room);
```

而 `EnterCombatWithoutExitingEvent` 的 `extraRewards` 是挂在
`CombatRoom.ExtraRewards` 上、**只由 `WithRewardsFromRoom` 合并**的
（`RewardsSet.cs:99-102`、`EventCombatSynchronizer.cs:154-160`）。
⇒ 关掉 `ShouldGiveRewards` 等于**连自定义奖励一起关掉**。

**正确做法**：`ShouldGiveRewards` 保持默认 `true`，
改用下面的手段剔除不想要的默认奖励。

### 12.10 事件战斗的默认奖励怎么"精确控制"

`RewardsSet.GenerateRewardsFor`（`:206`）按 `RoomType` 决定默认奖励：

| RoomType | 默认奖励 |
|---|---|
| Monster | 金币（**仅当 `GoldProportion > 0`**）+ 药水判定 + 卡牌（普通权重） |
| Elite | 金币（**无条件**）+ 药水判定 + 卡牌（精英权重）+ **随机遗物** |
| Boss | 金币 + 药水判定 + 卡牌 |

⇒ 想要"事件精确给、不要默认遗物"时：
- 用 **`RoomType.Monster`**（没有默认遗物；卡牌是普通权重，正好对上
  design 的"一次普通卡牌奖励"）
- 重写 **`CalculateGoldProportion(CombatState) => 0f`** 抑制默认金币
  （只有 Monster 分支检查这个值，`:225`；原版 `GremlinMercNormal` 用过同一钩子）

⚠️ **药水判定无法按遭遇战关闭**（用的是玩家全局 `PlayerOdds.PotionReward`），
普通战斗本来就有，属于可接受残留。

### 12.11 ⚠️ 怪物视觉必须**同时**实现两个钩子

BaseLib 对 `MonsterModel` 有**两个** Harmony 补丁：

| 补丁 | 目标 | 读的自定义成员 |
|---|---|---|
| `BaseLib.Abstracts.CreateVisuals` | `MonsterModel.CreateVisuals` | `CreateCustomVisuals()` |
| `BaseLib.Abstracts.VisualsPath` | `MonsterModel.VisualsPath` | `CustomVisualPath` |

只实现 `CreateCustomVisuals()` 时，**战斗内**能正常显示，
但预加载/图鉴走 `VisualsPath` 会回落成默认路径
`res://scenes/creature_visuals/{modid}-{entry}.tscn`，日志里刷
`ERROR: Failed to load resource synchronously: ...`。

⇒ **两个都指到同一个 tscn**：
```csharp
public override string? CustomVisualPath => VisualsScenePath;
public override NCreatureVisuals? CreateCustomVisuals() =>
    NodeFactory<NCreatureVisuals>.CreateFromScene(VisualsScenePath);
```

### 12.12 ⚠️ `PowerModel.Owner` 的 getter 会 `AssertMutable()` —— 不能靠它切文案

**需求**：同一个「燃烧免疫」挂在玩家身上要写"你"，挂在怪物身上要写"火山巨兽"。

**失败的做法**：重写 `Title` / `Description`，在里面判 `Owner.Player == null`。
运行时直接崩：

```
CanonicalModelException: Canonical model of type BurnImmunityPower used in incorrect place
  at PowerModel.get_Owner()          ← ★ Owner 的 getter 第一行就是 AssertMutable()
  at BurnImmunityPower.get_Description()
  at PowerModel.GetDumbHoverTip(...)
  at HoverTipFactory.FromPower[BurnImmunityPower]()
  at Pyromaniac.get_ExtraHoverTips()  ← 卡牌悬停读的是 canonical 实例
```

**可用的做法**：**开子类**（本项目用 `MonsterBurnImmunityPower : BurnImmunityPower`）。

| 关注点 | 为什么子类可行 |
|---|---|
| 效果复用 | 全部继承，一行逻辑都不用重写 |
| 拦截仍然生效 | `SpellCmd.cs:63` 判的是 `target.HasPower<BurnImmunityPower>()`，而 `Creature.HasPower<T>` 是 `_powers.Any(p => p is T)` ⇒ **子类实例命中** |
| 文案自动独立 | `PowerModel.Description` 用 `Id.Entry + ".description"` 取键，子类有自己的 Entry ⇒ 天然另一套键，无需任何重写 |

> 📌 若确实要"同一个类两种文案"，只能用 `AbstractModel.IsMutable` 挡一层
> （canonical 时 `IsMutable == false`，不要去碰 `Owner`），但子类方案更干净。

### 12.13 怪物往玩家牌堆塞牌要有"演出"

裸 `AddGeneratedCardToCombat` 塞进去了但**玩家看不到**。参考原版：

```csharp
// 「史莱姆狂战士」SlimedBerserker.cs:70
await CardPileCmd.AddToCombatAndPreview<Slimed>(targets, PileType.Discard, 10, null);
```

`AddToCombatAndPreview`（`CardPileCmd.cs:1214-1252`）内部会逐张
`AddGeneratedCardToCombat` 后调 `CardCmd.PreviewCardPileAdd` + `Cmd.Wait(1f)`，
即"牌飞进牌堆 + 停留展示"的完整演出。
（「无厌沙虫」`TheInsatiable.cs:133-146` 是同一套做法的多目标手写版。）

### 12.14 事件选项"只显示一行"的写法

参考原版「灯火钥匙」`THE_LANTERN_KEY.pages.KEEP_THE_KEY.options.FIGHT`：

- eng：`.title = 'Fight'`、`.description = ''`（**空串**）
- zhs：只有 `.title = '战斗'`，**没有** description 键

`NEventOptionButton._Ready` 的渲染是
`[{gold|red}][b]{title}[/b][/…]\n{description}` ——
**description 为空 ⇒ 只剩一行**（标题本身已被引擎上成金色加粗）。

> 本项目在此基础上把标题也写成 `[gold]战斗[/gold]`（用户明确要求带 gold 修饰），
> 效果等同于引擎自动着色，多余但无害。

### 12.15 确认「事件限定怪物」不会出现在常规战斗节点

BaseLib 把自定义遭遇战注入某一幕的池子时，**唯一**判据是 `IsValidForAct`
（`AddActContent.cs:42-54`）：

```csharp
foreach (CustomEncounterModel encounter in CustomContentDictionary.CustomEncounters)
    if (!origResult.Any(e => e.Id.Equals(encounter.Id)) && encounter.IsValidForAct(__instance))
        yield return encounter;
```

⇒ 恒定返回 `false` 就等于**任何一幕都不会收录**。再确认两点：

- `CustomContentDictionary.CustomEncounters` 全局只有这一处消费；
- 怪物 `VolcanicBeast` 只被本遭遇战的 `GenerateMonsters()` 引用，
  `CustomMonsterModel` 不会把自己登记进任何怪物池。

⇒ 唯一入口是事件里的 `EnterCombatWithoutExitingEvent<VolcanicBeastEncounter>()`。

### 12.16 ⚠️ 战斗音乐由 `RoomType` 决定 —— 没有独立开关

音乐不是"换一首曲子"，而是**本幕曲目 + 一个 `Progress` 全局参数**：

```csharp
// NRunMusicController.cs:343-359
public void UpdateTrack()
{
    MusicProgressTrack track = GetTrack(_runState.CurrentRoom.RoomType);
    UpdateTrack("Progress", (float)track);      // update_global_parameter
}

// GetTrack(roomType):  Monster→Enemy(1)  Elite→Elite(6)  Boss→Elite(6)  Shop→Merchant(2) …
```

⇒ **想要"第 2 幕的精英战斗音乐"，只能把 `Encounter.RoomType` 设成 `Elite`。**

不可行的替代路径：

| 尝试 | 为什么不行 |
|---|---|
| `CustomBgm` | 只会 `update_music(整首曲子)`，丢掉本幕的 Progress 变体 |
| `UpdateMusicParameter` | 走另一个 proxy 通道（`update_music_parameter`），不是全局 `Progress` |
| `TriggerEliteSecondPhase` | 开头就 `if (RoomType != Elite) return`（`:387`） |
| 反射改 `_proxy` | 太脏，且升级易碎 |

⚠️ **代价**：`RoomType` 同时也是奖励开关。Elite 分支
（`RewardsSet.cs:232-238`）会**无条件**给「金币 + 一次卡牌 + 一件随机遗物」，
且卡牌用精英稀有度权重 ⇒ 事件侧只补"随机商店遗物"一项，
最终 **100 金币 + 2 件遗物 + 一次卡牌**（件数与 design 一致，
但第二件遗物不保证稀有、卡牌是精英权重）。

### 12.17 ✅ 自定义战斗背景（实验成功）：直接复用原版背景目录

**机制**（`EncounterModel.cs:288-308`）：

```csharp
if (HasCustomBackground) _backgroundAssets = CreateBackgroundAssetsForCustom(rng);  // 自己的
else                     _backgroundAssets = parentAct.GenerateBackgroundAssets(rng); // 本幕默认
// CreateBackgroundAssetsForCustom: new BackgroundAssets(Id.Entry.ToLowerInvariant(), rng)
```

`BackgroundAssets(string title, Rng rng)`（`Rooms/BackgroundAssets.cs`）读：

```
res://scenes/backgrounds/{title}/layers/                 ← 按 _bg_ 分组随机选层 + _fg_ 前景
res://scenes/backgrounds/{title}/{title}_background.tscn
```

⇒ 自定义遭遇战只要重写 BaseLib 的 `CustomEncounterBackground`，
**把 `title` 填成原版遭遇战的目录名**，就能直接借用原版背景资源 ——
不需要把美术搬进本 mod：

```csharp
public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, Rng rng)
{
    const string title = "waterfall_giant_boss";   // 原版目录名 = 遭遇战类名的小写
    if (!DirAccess.DirExistsAbsolute($"res://scenes/backgrounds/{title}/layers"))
        return null;                                // 缺了就回落本幕默认，别让战斗崩
    return new BackgroundAssets(title, rng);
}
```

⚠️ **目录不存在时 `BackgroundAssets` 构造函数会抛 `InvalidOperationException`**
（`"could not find directory " + text`），所以那层 `DirAccess` 判断是必须的。

📌 实测（2026-10-22）：日志出现
`[INFO] [Wizard] 火山巨兽使用自定义战斗背景：waterfall_giant_boss`，
说明原版目录在运行时可达、`BackgroundAssets` 构造成功。

原版可借用的背景目录（`res://scenes/backgrounds/` 下共 18 个）：
`ceremonial_beast_boss` `kaiser_crab_boss` `knowledge_demon_boss` `lagavulin_matriarch_boss`
`queen_boss` `soul_fysh_boss` `test_subject_boss` `the_insatiable_boss` `the_kin_boss`
`vantom_boss` `waterfall_giant_boss` `underdocks` `factory` `glory` `hive` `overgrowth`
`fake_merchant_event_encounter` `the_architect_event_encounter`

### 12.18 ⚠️ build.ps1 必须能在 **Windows PowerShell 5.1** 下跑（编码坑）

**现象**（用户每次构建第 5/5 步都出现）：
```
⚠ 自动提交异常（不影响构建结果）：传入的对象无效，应为“:”或“}”。 (143):
```

**根因**：`Get-Content $path -Raw` 在 **Windows PowerShell 5.1** 里**默认按 ANSI/GBK 解码**，
UTF-8 的中文变乱码，字节层面把 JSON 字符串搞坏 ⇒ `ConvertFrom-Json` 抛
`Invalid object passed in, ':' or '}' expected. (143)`。
（已用 `powershell.exe` 5.1 完整复现；同一行在 pwsh 7 下正常 —— 所以之前一直没暴露。）

**修法**：
1. `Get-Content` 显式 `-Encoding UTF8`；
2. 干脆不用 `ConvertFrom-Json`，直接正则取版本：
   `[regex]::Match($text, '"version"\s*:\s*"([^"]+)"').Groups[1].Value`；
3. 提交信息文件改用 `[System.IO.File]::WriteAllText(..., UTF8Encoding($false))` ——
   5.1 的 `Set-Content -Encoding UTF8` **会写 BOM**，BOM 会混进 git 提交信息。

📌 **两条通用纪律**：
- 读写任何含中文的文件，**永远显式 `-Encoding UTF8`**；
- `build.ps1` 本身必须**存成 UTF-8 with BOM**（5.1 靠 BOM 识别脚本编码，否则连
  脚本里的中文都会乱码）。本项目实测就是这么存的，改动时别把 BOM 弄丢。

✅ 修完后已用 `powershell.exe`（5.1）跑完整构建验证：
第 5/5 步正常输出 `✔ 已提交并推送`，提交信息首字节 `98,117,105`（无 BOM）。

### 12.19 自制战斗背景的完整三层结构

`BackgroundAssets(title, rng)` 只认 `res://scenes/backgrounds/{title}/`，
**不是** `res://Wizard/…`。所以自制背景要按下面三层放（本项目 `volcanic_beast` 为实例）：

```
src/scenes/backgrounds/volcanic_beast/volcanic_beast_background.tscn
    └─ 根 Control + 脚本 res://src/Core/Nodes/Rooms/NCombatBackground.cs（原版脚本，按路径引用）
    └─ 子节点 Layer_00 / Layer_01 / …（Control，unique_name_in_owner）
    └─ （可选）子节点 Foreground（只有提供 _fg_ 层时才需要）

src/scenes/backgrounds/volcanic_beast/layers/volcanic_beast_bg_00_a.tscn
    └─ 根节点直接是 TextureRect：锚点居中(anchors_preset=8, 四个 anchor=0.5)，
       offset 设为 ±1450 × ±700（≈2900×1400，对齐原版背景画布），
       texture = 贴图，expand_mode = 1，stretch_mode = 6（KEEP_ASPECT_COVERED）

src/Wizard/images/backgrounds/volcanic_beast/volcanic_beast_bg_00_a.png
    └─ 用户提供的 art/VolcanicBackground.png（2560×1200）
```

要点：
- **层场景的根节点必须是 Control 的子类**（`NCombatBackground.AddLayer` 做
  `Instantiate<Control>()`），所以直接拿 `TextureRect` 当根最省事；
- 层文件名必须含 `_bg_` 或 `_fg_`（`BackgroundAssets` 靠这个分类，否则抛异常）；
- 同一 `_bg_XX` 前缀的多个文件会被**随机选一个**（想做图层变体就加 `_b`/`_c`）；
- 不提供 `_fg_` 是安全的：`Rng.NextItem` 对空集合返回 `default`（null），
  `SetForegroundLayer(null)` 直接跳过 —— 此时背景场景里也就别放 `Foreground` 节点。

📌 实测日志：`[INFO] [Wizard] 火山巨兽使用自定义战斗背景：volcanic_beast`。

---

## 13. 2026-10-25 新增两张卡（镜像 / 催化）

### 13.1 「镜像」：ABCD → ABCD**DCBA** 的顺序怎么实现

需求（用户原话）："给玩家当前手牌抓一个快照，然后从最右侧开始、把快照的复制品依次加进去"，
期望结果 `ABCD` → `ABCDDCBA`。

⚠️ **`CardPileCmd.Add` 只有三种位置，没有"插入到索引 i"**
（`CardPileCmd.cs:505-511`）：

```csharp
CardPilePosition.Bottom => -1   // 追加末尾 = 手牌最右
CardPilePosition.Top    =>  0   // 插入开头 = 手牌最左
CardPilePosition.Random => 随机
```

⇒ **唯一正确组合：倒序遍历快照 + 每张 `Bottom` 追加到最右**：

```
初始  ABCD
加 D → ABCD D
加 C → ABCD D C
加 B → ABCD D C B
加 A → ABCD D C B A     ✅ ABCD DCBA
```

❌ 正序 + Bottom ⇒ `ABCD ABCD`；❌ 正序 + Top ⇒ `DCBA ABCD`。

#### ⚠️ 「镜像」牌自身永不参与复制（2026-10-25 用户要求，design.md 已同步）

design.md 现行文案：
`镜像 - 1（0） - 稀有 - 技能 将除“镜像”牌以外的，你所有手牌的复制品加入你的手牌。消耗。`

理由：**复制出来的「镜像」自己也能复制，两张镜像互相复制会无限增殖。**

实现：快照阶段按 `Id.Entry` 过滤掉本牌 ——
```csharp
string selfEntry = Id.Entry;                      // "WIZARD-MIRROR"
List<CardModel> snapshot = PileType.Hand.GetPile(Owner).Cards
    .Where(c => c.Id.Entry != selfEntry)
    .ToList();
```
用 `Id.Entry` 而不是写死字符串或 `is Mirror`：与 design 的“卡名”口径一致，
且以后改类名 / 条目名时不用同步改这里。

📌 顺序口径不变：手牌 `A / 镜像 / B` ⇒ 快照 `[A, B]` ⇒ 得到 `A 镜像 B B A`。

### 13.2 「手牌满了把复制品挤进弃牌堆」——引擎已经做了

`CardPile.MaxCardsInHand = 10`（`CardPile.cs:21`），
`CardPileCmd.Add` 内部（`:484-519`）：

```csharp
bool isFullHandAdd = cardPile.Type == PileType.Hand
                  && cardPile.Cards.Count >= CardPile.MaxCardsInHand;
if (isFullHandAdd) cardPile = CardPile.Get(PileType.Discard, card.Owner);  // 改投弃牌堆
...
if (isFullHandAdd && LocalContext.IsMe(card.Owner))
    ThinkCmd.Play(new LocString("combat_messages", "HAND_FULL"), ...);      // 弹"手牌已满"
```

⇒ 不需要自己判上限，**超出的复制品会自动进弃牌堆**（正好是设计要求）。

### 13.3 复制一张牌：`CardModel.CreateClone()`

照抄原版「夜魇」`Nightmare`：`original.CreateClone()` →
`CardScope.CloneCard(this)`（复制整张牌含升级等级）；
之后同样调 `CardCmd.ClearAffliction(clone)`，复制品不继承"折磨"类临时减益。

⚠️ `CreateClone()` 要求原牌在**战斗牌堆**里，否则抛
`"Cannot create a clone of a card that is not in a combat pile."`。

⚠️ **快照必须在加牌之前取**：否则会把刚加进去的复制品再复制一遍，指数爆炸。

### 13.4 「催化」：循环计数器用 `PowerInstanceType.Instanced`

需求：*"这种循环触发的效果不设置叠层逻辑，而是每开一张就再给予玩家一个该效果的 clone，
每个该种效果具有独立计数器"* —— 与原版「环绕轨道」`OrbitPower` 完全一致：

```csharp
public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;  // 每次 Apply 新实例
protected override object InitInternalData() => new Data();                     // 每实例私有计数
public override int DisplayAmount => Generated % Threshold;                     // 0→1→2→3→0
// 计数变化后 InvokeDisplayAmountChanged();
```

⇒ 打两张「催化」= 两个独立图标、各自数 4 张；生成第 4 张时两个都各给 1 点能量。

⚠️ **图标读数口径（2026-10-25 用户指定）**：显示的是"本循环已生成几张"，
即 `Generated % Threshold` —— `0 → 1 → 2 → 3`，再生成第 4 张时给能量并**回到 0**。
这与原版「环绕轨道」(`4 - spent % 4`，显示"还差几点")**刻意相反**，
`DisplayAmount` 里写清了这个差异。
（显示 0 不会移除能力：移除判据 `ShouldRemoveDueToAmount()` 读的是 `Amount`，固定 1。）

**触发钩子**：`AfterCardGeneratedForCombat(CardModel card, Player? creator)`
（同原版「创世之柱」`PillarOfCreationPower`）。
只有走 `CardPileCmd.AddGeneratedCardToCombat` 的加牌才算"生成"；
普通 `CardPileCmd.Add` 不算。

⚠️ **阈值不能放 `Amount`**：`Amount` 在本能力里是"每次给几点能量"（固定 1）。
阈值改由卡牌在 `PowerCmd.Apply` **之后**调 `SetThreshold(int)` 写入
（照抄 `NightmarePower.SetSelectedCard` 的"Apply 后再塞参数"模式），
并在 setter 里同步 `DynamicVars["Cards"].BaseValue`，让 `{Cards}` 显示 3/4。

### 13.5 顺带确认

- 「催化」图标没给素材 ⇒ 用占位工具生成
  （`reference/tools/make_catalyzation_power_icon.py`，环 + 奥术紫）。
- 卡面「催化」的能量图标用**静态**写法 `{energyPrefix:energyIcons(1)}`
  （每次固定 1 点、不随升级变化），不是随升级变化的 `{Energy:energyIcons()}`。

---

## 14. 文案与发布的两条硬规矩（2026-10-25）

### 14.1 区域名词要加 `[gold]`（中英都是）

用户 2026-10-25 指出：中文卡面的「手牌」按原版惯例要加 `[gold]`。
顺手做了**英文**侧的同类排查，并用原版数据定了口径：

| 表 | `[gold]` 区域名词 | 裸词 |
|---|---|---|
| zhs cards（手牌） | **110** | 8 |
| eng cards（Hand / Draw Pile / Discard Pile / Deck） | 110 / 39 / 22 / 4 | Hand 12、Draw Pile 5 |
| eng powers | **60** | 3 |
| eng events | **39** | 0 |
| eng relics | **100** | 5 |

⇒ **规则：`[gold]Hand[/gold]` / `[gold]Draw Pile[/gold]` / `[gold]Discard Pile[/gold]` /
`[gold]Deck[/gold]`，英文首字母大写、中英都要加。**

本次修了：
- 中文：`WIZARD-EPIPHANY` 里第一处「手牌」（用户漏改的一处）→ 现已 0 处裸词；
- 英文：14 张卡 + 2 条能力文案 + 3 条遗物文案；顺手把 `[gold]draw pile[/gold]` 等
  小写写法统一成大写。

**刻意不改**：`events.json` 里「规则怪谈」三条锁定理由的 `deck`
（`Requires a deck of … cards.`）—— 中文侧写「需要牌组数量…」同样没有 `[gold]`，
**两侧保持对称**；原版的 `[gold]Deck[/gold]` 多出现在"把牌加入你的牌组"这类动作语境。

📌 **复核脚本**：`reference/tools/fix_eng_zone_keywords.py`（cards+powers）、
`fix_eng_zone_keywords_rest.py`（其余表 + 全表复查）。

### 14.2 ⚠️ Steam 工坊描述上限是 **8000 字节**，不是 8000 字符

v0.3.9 首次上传失败：

```
Status: k_EItemUpdateStatusCommittingChanges
Status: k_EItemUpdateStatusInvalid
Error occurred while uploading to the workshop! Result: k_EResultInvalidParam
```

**已用对照实验确认**：

| 描述 | 结果 |
|---|---|
| v0.3.8：7652 B / 5636 字符 | ✅ 成功 |
| v0.3.9 初版：8037 B / 5923 字符 | ❌ `k_EResultInvalidParam` |
| v0.3.9 裁剪后：7996 B / 5882 字符 | ✅ 成功 |

⇒ 上限按 **UTF-8 字节** 计。中文 3 B/字，所以"字符数看着远没到"也会超。

**⚠️ 现状：描述已到天花板（7996 / 8000，仅余 4 B）**。
以后每次往简介里加内容，**必须先腾出等量空间**，可选做法：
1. 连续空行折叠（每次能省几字节）；
2. 收紧**英文**译文（英文是中文的对照翻译，压缩它不影响中文信息）；
3. 精简更新说明里更早的条目（如把已下线的旧条目删掉）。

⚠️ 上传失败时**不要**以为内容坏了 —— 先量描述字节数：
```powershell
(Get-Content .\WizardWorkspace\workshop.json -Raw | ConvertFrom-Json).description.Length  # 字符
```
（字节数用 Python：`len(desc.encode('utf-8'))`）

### 14.3 更新说明（changelog）有延迟，别急着断定没发上去

v0.3.9 上传成功后，工坊**描述页**很快更新，但
`/sharedfiles/filedetails/changelog/<id>` 页仍然显示 v0.3.8；
**约 2–3 分钟后**再抓就出现了 v0.3.9。
⇒ 核对 changelog 时至少重试 2 次、间隔 1 分钟以上。

### 14.4 ⚠️ 上传器的三个操作坑（2026-10-25 实测）

**(a) 不要用 `| Select-Object -First N` 截断 ModUploader 的输出**

`ModUploader.exe upload ... | Select-Object -First 3` 会在取够 N 行后**终止管道**，
连带把上传进程掐掉：表现为退出码 `-532462766`（= 0xE0434352 未处理异常），
且 `mod-uploader.log` 被截断或清空。

⇒ 要过滤输出，先把整段输出接进变量再过滤：
```powershell
$out = .\ModUploader.exe upload -w .\WizardWorkspace 2>&1
$out | Select-String -Pattern 'Successfully|Error occurred|Result:'
```

**(b) 最终状态行 `Status: k_EItemUpdateStatusInvalid` 是正常的**

它是“上传流程已结束”的状态回调，**成功时也会出现**。
判据只看最后一行：`Successfully uploaded ...` 还是 `Error occurred ...`。

**(c) 短时间内连续上传可能返回 `k_EResultFail`（暂态）**

该错误在 `Uploading ...` 之后**立刻**出现（没有任何 PreparingContent 进度行），
属于暂态失败，等 2–3 分钟重试即可。

⚠️ 与 `k_EResultInvalidParam` 区分清楚：后者发生在 **CommittingChanges** 阶段、
内容已经完整上传完 —— 那是**描述超过 8000 字节**（见 §14.2）。

---

### 14.6 工坊 tag（2026-11-04 补记）

`WizardWorkspace/workshop.json` 里有 `tags` 数组，**每项就是一个工坊 tag**：

```json
"tags": ["Characters", "Cards", "English", "schinese", "tchinese", "japanese"]
```

- 语言 tag 用 Steam 的**语言代码**：`English` / `schinese` / `tchinese` / `japanese`
  （页面上 `English` 与 `japanese` 会显示在 **Languages:** 分组，
  `schinese` / `tchinese` 显示在 **Tags:** 分组，名字分别是
  「Simplified Chinese」「Traditional Chinese」——两者都生效，只是分组不同）。
- 改了 tags 需要**重新 upload 一次**才会同步到工坊。
- 校验方式：抓 item 页面看 `class="workshopTags"` 区块，或看链接里的 `requiredtags[]=…`。

## 15. 两个 bug 的根因（2026-10-25 用户实测报告）

### 15.1 ⚠️「本回合免费」在多人下会串到别人身上 —— 漏了 `ShouldSkip` 的第一条

**症状**：多人游戏里玩家 A 身上有「本回合免费」（由「通灵」施加），
**玩家 B 的手牌也全部变 0 费**，而且 B 打牌不会消耗 A 的能力层数
（扣层那条另有 owner 判定），于是只要 A 不动，B 就能一直白打。

**根因**：`FreeThisTurnPower.ShouldSkip` 只抄了原版
`VoidFormPower.ShouldSkip` 的**后半段**（"手牌 / 打出区"判定），漏了**第一条**。
原版第一行就是：

```csharp
// VoidFormPower.cs:186-210
private bool ShouldSkip(CardModel card)
{
    bool flag = card.Owner.Creature != base.Owner;   // ★ 这一条漏了
    ...
}
```

**修法**：`ShouldSkip` 由 `static` 改成实例方法，并在最前面加：

```csharp
if (card.Owner?.Creature != Owner)   // ① 只管自己的能力拥有者的牌
    return true;
// ② 只有在手牌 / 正在打出的牌才显示 0 费
```

📌 **通用纪律**：任何 **"改别人卡牌 / 改全局数值"** 的能力或遗物钩子，
第一行都要判 **"这件事是不是发生在我身上"**。
本项目里做对了的例子：`SpellPowerPower.ModifyDamageAdditive`（`Owner != dealer → 0`）、
`AlternatingCurrentPower.AfterDamageGiven`（`dealer != Owner → return`）、
`CatalyzationPower.AfterCardGeneratedForCombat`（`creator.Creature != Owner → return`）、
`AmnesiaPower.ModifyHandDraw`（`player != Owner.Player`）。

### 15.2 ⚠️「天火浩荡」能给「免疫燃烧」的火山巨兽叠燃烧 —— 免疫判定放错了层

**症状**：对带「燃烧免疫」的「火山巨兽」使用「天火浩荡」，燃烧照样叠上去。

**根因**：免疫判定只写在 `SpellCmd.ApplyBurn`（设计上的"收口"），
但**收口 ≠ 唯一入口**：「天火浩荡」为了做"**加算**"（现值 + 增量，而不是取高值）
直接调 `BurnPower.ApplyAbsolute`，**绕过了** `SpellCmd.ApplyBurn` 那道检查。

**修法**：把判定**下沉**到真正的最低层收口 `BurnPower.ApplyAbsolute` 的开头：

```csharp
// desired <= 0 || !target.IsAlive 的判定之后
if (target.HasPower<BurnImmunityPower>())
    return new BurnApplicationResult(false);   // Landed = false
```

- `HasPower<BurnImmunityPower>()` 对子类 `MonsterBurnImmunityPower` 同样成立
  （`Creature.HasPower<T>` 内部是 `p is T`）；
- 返回 `Landed = false` ⇒ 「天火浩荡」不会再为免疫目标补发
  `WizardEvents.BurnApplied`，第二趟的 `burn.Trigger()` 也找不到
  `BurnPower`（免疫时该层已被清空），口径与 `SpellCmd.ApplyBurn` 一致。
- `SpellCmd.ApplyBurn` 里那道检查**保留**（它还要负责"连施加动作都不算"的语义）。

📌 **通用纪律**：拦截要放在**最低层的公共函数**上，而不是"看起来最像入口"的上层封装。
判断方法：搜一遍所有调用方（`grep Apply<BurnPower> / ApplyAbsolute / ApplyBurn`），
看有没有绕过上层封装的直连调用。

### 15.3 复核脚本

- 免疫：`BurnPower.ApplyAbsolute` 里现在同时有
  `HasPower<BurnImmunityPower>()` 与既有的 `HasPower<ArtifactPower>()`（IL 已核）。
- 多人：`FreeThisTurnPower.ShouldSkip` 里出现
  `CardModel::get_Owner()` → `Player::get_Creature()` 与 `PowerModel::get_Owner()` 的比较（IL 已核）。

> 2026-10-25 两个 bug 都是**已发布版本（v0.4.0）**里的问题；
> 修复只在本地构建（dll `45D53F12`），**尚未发版**。

---

## 16. 2026-10-28 新增两张卡（冰矢 / 杰作）

### 16.1 「冰矢」= 引燃的骨架 + 寒冷

`冰矢 - 1 - 普通 - 攻击 造成9（12）点寒冰伤害。如果敌人的意图是攻击，则给予1（2）层寒冷。`

结构完全照抄「引燃」`Ignite`（同一套"伤害 + 条件追加"骨架）：

| 环节 | 写法 |
|---|---|
| 法术伤害 | `DamageCmd.Attack(...).WithValueProp(ValueProp.Move | SpellProps.For(School))` |
| 意图判定 | `cardPlay.Target.Monster?.IntendsToAttack != true` ⇒ 直接 return |
| 追加效果 | `SpellCmd.ApplyChill(...)`（统一收口，不是裸 `PowerCmd.Apply`） |

⚠️ **意图判据必须用原版属性 `MonsterModel.IntendsToAttack`**：
它把 `Attack` 与 `DeathBlow` 都算作"要攻击"。
自己去比 `Intent` 枚举会漏掉 `DeathBlow`（大招/处决）。

升级两段都升：伤害 9→12（`DamageVar.UpgradeValueBy(3)`）、寒冷 1→2。

### 16.2 「杰作」的"跳过下个回合"= 一层能力，而不是立刻结束回合

`杰作 - 0 - 稀有 - 技能 获得3费。抽3（5）张牌。跳过你的下个回合。消耗。`

用户定的口径：*"每次使用给自己施加 1 层『跳过回合』，
描述『在你的下 n 个回合开始时，结束你的回合。』，每回合开始结算并掉层。"*

⚠️ **不要照抄「虚空形态」`VoidForm` 的"打出即结束回合"**：
`VoidForm.OnPlay` 里是 `PlayerCmd.EndTurn(Owner, canBackOut: false)`
——那是结束**当前**回合；本牌要跳的是**下个**回合，
所以只能交给能力在回合开始时结算。

### 16.3 ⚠️ 结束回合必须走 `PlayerCmd.EndTurn`，且它和回合开始钩子的时序是安全的

`SkipTurnPower.AfterPlayerTurnStart` 里做两件事：**先掉层、再结束回合**。

**(a) 为什么走官方路径**
同 `VoidForm.cs:26` 的 `PlayerCmd.EndTurn(player, canBackOut: false)`。
只有官方路径才会正常触发 `BeforeSideTurnEnd` / `AfterSideTurnEnd`、
正常走 `EndPlayerTurnPhaseOne/Two`、回合数照常 +1，
多人下也只把自己标记为"已结束"，不影响别人继续行动。
——这正是用户要求的技术口径。

**(b) 为什么在 `AfterPlayerTurnStart` 里结束回合不会重入**（`CombatManager.cs` 时序证据）
```
StartTurn():                                        // :727-733 先建好信号源
    turnState.EndTurnSignalSource = new TaskCompletionSource<EndTurnSignal>();
    await SetupPlayerTurn(...);   // :921 抽牌 → :923 Hook.AfterPlayerTurnStart(...)  ← 最后一句
AwaitTurnEndAndSwitchSides():                       // :635
    EndTurnSignal s = await endTurnSignalSource.Task;      // :656  在钩子之后才 await
    await AfterAllPlayersReadyToEndTurn(turnState, s);     // :672
```
在钩子里调 `EndTurn` ⇒ 只是提前把那个 TCS 设好结果，等到 await 时立刻返回 ⇒
正常进入回合结束流程。

**(c) ⚠️ 为什么先掉层再 EndTurn**
防止"回合开始的同步流程"重入后用旧层数再跳一次 → 无限跳过。
先掉层 = "这次跳过已经用掉了"，任何重入都不会重复生效。

### 16.4 ⚠️⚠️ 「跳过回合」的 `PowerType` 必须是 `None`，不能是 `Debuff`

原版「人工制品」`ArtifactPower.TryModifyPowerAmountReceived` 的判定是：
```csharp
if (target != base.Owner) { return false; }
if (canonicalPower.GetTypeForAmount(amount) != PowerType.Debuff) { return false; }
if (!canonicalPower.IsVisible) { return false; }
modifiedAmount = 0m;   // 直接归零
await PowerCmd.Decrement(this);
```
**只看目标、完全不看施加者**。所以标成 `Debuff` 的话，玩家身上只要还有人工制品，
自己打出的「杰作」就会把「跳过回合」整层吃掉 —— 代价凭空消失（稳定可白嫖的 bug）。
用 `None` 既躲开人工制品，也贴合"这是自己安排的待办事项"的语义。

### 16.5 卡面「跳过」是自定义关键词（手搓 `HoverTip`）

「跳过」不是原版 `CardKeyword` 枚举成员，所以：
1. 卡面里手写 `[gold]跳过[/gold]` 做视觉强调；
2. 悬停解释在 `MagnumOpus.ExtraHoverTips` 里**手搓**一个 `HoverTip`：
```csharp
new HoverTip(
    new LocString("cards", "WIZARD-MAGNUM_OPUS.skipKeyword.title"),
    new LocString("cards", "WIZARD-MAGNUM_OPUS.skipKeyword.description"))
```
`HoverTip(LocString title, LocString description)` 是 **public 构造函数**
（原版 `HoverTipFactory.Static` 内部也是这么 new 的，`HoverTipFactory.cs:153`）。

⚠️ `HoverTip` 构造时就会 `GetFormattedText()` ⇒ **两个键必须在 zhs/eng 两侧都存在**，
否则悬停时拿不到文本。

    跳过：在你的回合开始时，结束你的回合。

### 16.6 资产

- 卡图：`IceArrow.png` / `MagnumOpus.png`（用户提供，1000×760）；
- 「跳过回合」能力图标：用户没给 ⇒ 占位生成（沙漏 + 奥术紫）。

### 16.7 ⚠️ 排障记录：mod 在游戏里被禁用过一次（不是代码问题）

2026-10-28 验证时日志里出现
`Skipping loading mod Wizard, it is set to disabled in settings`，
当时 `settings.save` 里两条 Wizard 记录（`mods_directory` 与 `steam_workshop`）
的 `is_enabled` 都是 `false`（文件写于 2026-10-27 23:33）。
游戏退出时会把内存里的 mod 列表**回写**该文件；重启后即为 `true`，
mod 正常加载（11 个补丁）。
📌 **以后看到"补丁数 0"先查这个**：
```powershell
python -c "import json,os,pathlib; d=json.loads(pathlib.Path(os.environ['APPDATA'],'SlayTheSpire2','steam','<steamid>','settings.save').read_text(encoding='utf-8')); [print(m) for m in d['mod_settings']['mod_list'] if m['id']=='Wizard']"
```

### 14.5 ⚠️ 工坊简介的**英文**文案不要带 `[gold]` / `[blue]` 颜色标签

2026-10-28 用户指出：Steam 简介的英文条目里混进了 `[gold]` / `[blue]`，
在页面上会显示成裸标签。**中文条目一直是纯文本，没有问题。**

⇒ 规矩：**简介正文（中英都一样）只用结构标签** ——
`[b]` `[list]` `[*]` `[hr]` `[h1]` `[h2]` `[i]`；
**不要**用 `[gold]` `[blue]` `[orange]` `[purple]` 等颜色修饰符。
（颜色标签是**游戏内**卡面文案的东西，不属于工坊简介。）

📌 清洗脚本：`D:\Downloads\ModUploader-win-x64\strip_desc_colors.py`
它只处理“不含中文字符的行”，并校验：“中文行逐行完全一致”、“旧行剥掉颜色标签后逐字等于新行”、“结构标签计数不变”。

---

## 17. 2026-10-30 新增「启示 / Inspiration」

`启示 - 0 - 罕见 - 技能 从3张随机（升级过的）其他颜色的技能牌中选择1张加入你的手牌。消耗。`

### 17.1 结构照抄原版「类星体」`Quasar`

```csharp
List<CardModel> offered = CardFactory
    .GetDistinctForCombat(Owner, pool, 3, Owner.RunState.Rng.CombatCardGeneration).ToList();
if (IsUpgraded) CardCmd.Upgrade(offered, CardPreviewStyle.None);
CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(ctx, offered, Owner, canSkip: true);
if (chosen != null) await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
```

- `GetDistinctForCombat` 内部会 `CombatState.CreateCard` ⇒ 拿到的是**本次战斗的新实例**；
- 升级要升级**生成出来的实例**（`if (IsUpgraded)` 那段），不是改原型；
- 静默升级用 `CardPreviewStyle.None`（同「暗黑神秘学」），否则连弹三张预览；
- `canSkip: true` 照抄 Quasar（design 没提，原版同类"从 N 张选 1 张"都可跳过）。

### 17.2 「其他颜色」= 六个池子，**显式列出**

| 池类 | 颜色 | 角色 |
|---|---|---|
| `IroncladCardPool` | 红 | 铁甲战士 |
| `SilentCardPool` | 绿 | 静默猎手 |
| `DefectCardPool` | 蓝 | 故障机器人 |
| `RegentCardPool` | 橙 | 储君 |
| `NecrobinderCardPool` | 紫 | 亡灵契约师 |
| `ColorlessCardPool` | 灰 | 无色牌 |

⚠️ **不要用 `ModelDb.AllCardPools` 减去自己** —— 那会把 `CurseCardPool` /
`StatusCardPool` / `EventCardPool` / `TokenCardPool` / `QuestCardPool` /
`DeprecatedCardPool` 一起混进来（诅咒、状态、事件专属、衍生物、弃用牌都不该进"选择"）。

再 `.Where(c => c.Type == CardType.Skill)` 只取技能牌。

### 17.3 「生成守则」不用自己写黑名单 —— `FilterForCombat` 已经做了

`CardFactory.GetDistinctForCombat` 内部调 `FilterForCombat`（`CardFactory.cs:159-162`）：

```csharp
cards.Where(c => c.CanBeGeneratedInCombat
              && c.Rarity != CardRarity.Basic
              && c.Rarity != CardRarity.Ancient
              && c.Rarity != CardRarity.Event).Distinct();
```

用户点名要排除的几张牌，**原版自己就标了 `CanBeGeneratedInCombat => false`**：
`HandOfGreed`（贪婪之手）、`Alchemize`（炼制药水）、`Feed`（狂宴）、
`NotYet`（时候未到）、`Royalties`（王国资产）。
⇒ 只要走 `GetDistinctForCombat` 就自动符合守则。
**不要再手写黑名单**（原版以后新增的同类牌也会自动被排除）。

📌 全游戏目前共 22 张卡标了这个 false，可用
`grep "CanBeGeneratedInCombat => false"` 复核。

### 17.4 蓝（故障机器人）的球类牌：安全但无效

`PlayerCombatState.OrbQueue` 对**每个玩家**都会创建
（`PlayerCombatState.cs:137-139`，容量 = `player.BaseOrbSlotCount`），
而 `CharacterModel.BaseOrbSlotCount` 默认 `0`（`:101`），
`OrbQueue.TryEnqueue` 在容量 0 时**直接 `return false`**（`OrbQueue.cs:52-55`）
⇒ 巫师的牌池里出现充能类牌时，打出后安全地什么都不做，**不会抛异常**。

### 17.5 卡面文案：`{IfUpgraded:show:...}` 而不是改数值

design 的「随机（升级过的）」= 原版 `{IfUpgraded:show:...}` 语义。
直接照抄 Quasar 句式，只把"无色牌"换成"其他颜色的技能牌"：

    zhs: 从3张随机{IfUpgraded:show:升级过的|}其他颜色的技能牌中选择1张加入你的[gold]手牌[/gold]。
    eng: Choose 1 of 3 random{IfUpgraded:show: upgraded|} Skill cards of other colors to add into your [gold]Hand[/gold].

**「升级过的」加 `[gold]`**（与原版 Quasar 一致）：

    zhs: 从3张随机{IfUpgraded:show:[gold]升级过的[/gold]|}其他颜色的技能牌中选择1张加入你的[gold]手牌[/gold]。
    eng: Choose 1 of 3 random{IfUpgraded:show: [gold]upgraded[/gold]|} Skill cards of other colors to add into your [gold]Hand[/gold].

⚠️ **历史**：本 card 最初为了与本 mod 的「暗黑神秘学」保持一致而**没有**加 `[gold]`；
2026-10-30 用户要求"与原版对齐"⇒ **两张卡一起改成加 `[gold]`**（中英都改）。

### 17.6 备忘：用户自己发过一版（2026-10-28 21:54 / 22:04）

那次改动只有两处：
1. 把我给「跳过回合」生成的**占位图标换成正式美术**（`skip_turn_power*.png`）；
2. 英文悬停标题 `Skip` → `Skip your turn`。

并且**自己跑 `build.ps1` 并上传了工坊**（dll `CF300D28` / pck `9407E0B4`），
所以工坊当时那份**不等于** GitHub Release v0.4.2 里的产物
（release 是 `006841F7` / `112472B0`）。
⇒ 以后核对"工坊上那份是哪个版本"要看工坊缓存目录
`steamapps\workshop\content\2868840\3807136195\` 里文件的 MD5，别默认与 release 一致。

---

## 18. 2026-10-30 新增事件「秘仪之间 / LevelSecret」

`秘仪之间 - 任意阶段 - 单人 - 三个选项各给一件遗物（普通 / 罕见 / 稀有）`

### 18.1 出现条件：什么都不用重写

| design | 实现 |
|---|---|
| 出现阶段：任意阶段 | 不重写 `IsAllowed`（默认 `true`，`EventModel.cs:324-327`） |
| 多人合作：否 | 不重写 `IsShared`（默认 `false`，`EventModel.cs:81`） |
| 触发条件：无 | —— |

### 18.2 ⚠️ 遗物抽取：**必须自己分两步查**，`RelicFactory` 做不到"专属池优先"

**踩过的坑（用户实测报告）**：第一版用
`RelicFactory.PullNextRelicFromFront(player, rarity, filter)`，
结果玩家一件专属遗物都没有，抽出来的却全是通用遗物。

**原因**：它走的 `RelicGrabBag.Populate`（`RelicGrabBag.cs:69-90`）是：

```csharp
list = ModelDb.RelicPool<SharedRelicPool>().GetUnlockedRelics(...).ToList();
list.AddRange(player.Character.RelicPool.GetUnlockedRelics(...));
list.RemoveAll(r => !_rarities.Contains(r.Rarity));   // Common/Uncommon/Rare/Shop
... 按稀有度分桶后 UnstableShuffle(rng)                // ★ 打乱
```

⇒ 两个池子**混合后打乱**，"从队首取"取到谁纯看运气，**根本没有"专属池优先"这回事**。
（我最初把"合并"误读成了"专属优先"。）

**正确做法**（本类 `RollRelic`）：

1. `player.Character.RelicPool.GetUnlockedRelics(player.UnlockState)` 里筛
   `Rarity == rarity` + `IsAllowed(runState)` + **玩家未拥有**（`Relics.Any(o => o.Id == r.Id)`）；
2. 空 ⇒ `ModelDb.RelicPool<SharedRelicPool>()` 同样筛一遍；
3. 仍空 ⇒ `RelicFactory.FallbackRelic`（`Circlet`，原版兜底）。

随机源用 `EventModel.Rng`（每个事件独立、按玩家槽位播种，`EventModel.cs:134-138`）。

### 18.2b 选项上**直接写出遗物名字**

用户要求不要"获得一件随机普通遗物"这种模糊描述。做法照抄原版「滑脚木桥」
（`SlipperyBridge.cs:78,128-129`）：

```csharp
protected override IEnumerable<DynamicVar> CanonicalVars =>
[
    new StringVar("RelicFront"), new StringVar("RelicInner"), new StringVar("RelicDeep"),
];
// 生成选项时：
((StringVar)DynamicVars["RelicFront"]).StringValue = relic.Title.GetFormattedText();
```

文案里写 `获得[gold]{RelicFront}[/gold]。`。

**关键机制**：`DynamicVars` 是 **UI 渲染按钮时才注入**的
（`NEventOptionButton.cs:285-286`：`Event.DynamicVars.AddTo(Option.Description)` 等），
所以只要在 `GenerateInitialOptions` 里把 `StringValue` 设好即可。
⚠️ `RelicModel.Title` 是 `LocString`（不像 `CardModel.Title` 是 string），要 `GetFormattedText()`。

同时给选项挂 `HoverTipFactory.FromRelic(relic)` 悬停提示 +
`.WithRelic(mutable)`（后者是遗物图鉴归类用，`EventOption.cs:162-172`）。

⚠️ 三个遗物在 `GenerateInitialOptions` 里就 `ToMutable()` 好并存在字段里；
`RelicCmd.Obtain` 与 `WithRelic` 都要求可变实例（`AssertMutable`）。
`ToMutable()` 出来的实例按 `Id` 比对，`RelicGrabBag.Remove` 仍能正确剔除（它用 `r.Id == relic.Id`）。

### 18.3 收尾用 `SetEventFinished`，不是 `SetEventState`

三个选项都走同一句：

```csharp
SetEventFinished(L10NLookup($"{Key}.pages.RESULT.description"));
```

它内部就是 `SetEventState(description, Array.Empty<EventOption>())`（`EventModel.cs:478-481`），
即"显示这段文字 + 只剩离开按钮"，正好对应 design 的
「后续描述（三个选项都是）」，而且**不需要另写一个离开选项**。

### 18.4 文案特效：`[sine]` 是抖动

本 mod 事件文案支持的标记：`[red]` `[gold]` `[purple]` `[blue]` `[green]`，
以及两种"动效"：

| 标记 | 效果 | 原版用例 |
|---|---|---|
| `[jitter]…[/jitter]` | **剧烈抖动** | 「滑脚木桥」`[blue][jitter]暴雨倾盆[/jitter][/blue]` |
| `[sine]…[/sine]` | 轻微摆动（水波状） | 「滑脚木桥」`[purple][sine]阵阵狂风[/sine][/purple]` |

⚠️ **2026-10-30 用户纠正**：design 里说的"抖动（再加抖动效果）"是 **`[jitter]`**（剧烈），
不是 `[sine]`（轻微摆动）。本事件的「好玩意」已改成 `[gold][jitter]好玩意[/jitter][/gold]`。

本事件按 design 打了：红「不存在 / 不应存在 / 代价」、
金「好玩意」（带 `[sine]`）/「满载而归」、紫「房间 / 尘封许久 / 一切」。
`[gold]`/`[purple]` 等**只用于游戏内卡面/事件文案**，工坊简介里不用（见 §14.5）。

### 18.5 立绘是占位

`images/events/level_secret.png`（2560×1200，与另两张事件图同规格）由
`reference/tools/make_level_secret_art.py` 程序化生成：
拱门紫光 + 三级石台 + 卷轴/沙漏/圣杯（对应三档稀有度）。
⚠️ **占位素材**，有正式美术替换即可。

生成时的教训（写进脚本注释了）：前两版太暗、用了大量高斯模糊与暗角，
结果门光被压掉、石台糊成黑块 —— 占位图要**少光源、实心填充、颜色亮一档、不加暗角**。

### 18.6 事件总数 3

`火山贤者`（第二阶段）/ `尖塔规则怪谈`（第三阶段）/ `秘仪之间`（任意阶段）。
DevConsole 可用 `event WIZARD-LEVEL_SECRET` 直接触发。

---

## 19. 2026-10-31 三张牌平衡性调整（改了费用与升级词条）

design.md 改了这三行，实现随之调整。**三张牌都是"费用/升级词条"层面的改动，效果文本不变。**

| 牌 | 旧 | 新 |
|---|---|---|
| 泛灵论 `Animism` | `0` 费，升级**加「保留」** | **`1（0）` 费**，升级只**降费**，**去掉「保留」** |
| 镜像 `Mirror` | `1（0）` 费 | **一直 `0` 费**，升级**加「保留」** |
| 净罪 `PurifySin` | `1（0）` 费，升级降费 | **`1` 费**，升级**加「固有」**（不再降费）  ⚠️ 用户当天下班前又把它从 0 改回 1，以代码/design 为准 |

### 19.1 代码落点

| 牌 | `Cost` 常量 | `OnUpgrade()` |
|---|---|---|
| Animism | `1` | `EnergyCost.UpgradeBy(-1)`（删掉原来的 `AddKeyword(Retain)`） |
| Mirror | `0` | `AddKeyword(CardKeyword.Retain)`（删掉 `UpgradeBy(-1)`） |
| PurifySin | `1` | `AddKeyword(CardKeyword.Innate)`（删掉 `UpgradeBy(-1)`） |

`CanonicalKeywords` 都不含这两个升级词条（升级才加），只有原本的「消耗」。
「保留」「固有」由 `CanonicalKeywords`/`AddKeyword` 自动渲染，**不写进描述文本**，
所以三张牌的本地化文案本次**没有改动**。

### 19.2 IL 复核方法（费用与关键词都能从 IL 直接读出）

`CardKeyword` 枚举值：`None=0, Exhaust=1, Ethereal=2, Innate=3, Unplayable=4, Retain=5, Sly=6, Eternal=7`。

实测（部署后的 dll）：

```
Animism   .ctor: ldc.i4.1     OnUpgrade: UpgradeBy(-1)
Mirror    .ctor: ldc.i4.0     OnUpgrade: AddKeyword(ldc.i4.5)  → Retain
PurifySin .ctor: ldc.i4.0     OnUpgrade: AddKeyword(ldc.i4.3)  → Innate
```

📌 以后改费用/关键词，**先数 `ldc.i4` 再对枚举**，比肉眼读源码可靠。

### 19.3 中文卡面标点

镜像的中文文案在 design 里从「以外的**，**」改成了「以外的**、**」，
文案已与 design 对齐（`将除“镜像”牌以外的、你所有手牌…`）。

---

## 20. 2026-11-02 美术 A/B 两套切换：可行性**已实测通过**

### 20.1 结论先说

**可以做到**"工坊只发 A 版 + 设置里勾一下切到我私下发的 B 版"，
而且**不需要改任何美术路径代码** —— 因为 Godot 支持运行时再挂一个包、
用同名 `res://` 路径**覆盖**已挂载资源。

### 20.2 实测证据（2026-11-02，用 64×64 洋红假图冒充 B 版「镜像」）

```
[Wizard] [探测] alt 包: ...\mods\Wizard\WizardAlt.pck 存在=True
[Wizard] [探测] 挂载前(Ignore) Mirror = 1000x760     ← A 版基线
[Wizard] [探测] LoadResourcePack => True
[Wizard] [探测] 挂载后(Reuse)  Mirror = 64x64        ← ★ 游戏真正用的模式拿到 B 版
[Wizard] [探测] 挂载后(Ignore) Mirror = 64x64        ← 磁盘解析顺序也被改写
[Wizard] [探测] 对照 IceArrow = 1000x760             ← 未在覆盖包里的资源不受影响
```

⇒ 三条关键性质全部成立：**覆盖生效**、**游戏用的 `CacheMode.Reuse` 也吃到覆盖**、
**其它资源零影响**。日志无任何 `[ERROR]`/异常。

### 20.3 机制三件套

| 环节 | 事实 | 出处 |
|---|---|---|
| 游戏只挂一个 mod 包 | `ProjectSettings.LoadResourcePack(mods\Wizard\Wizard.pck)` | `ModManager.cs:822-828` |
| **但可再挂一个包并覆盖同名路径** | `Boolean ProjectSettings.LoadResourcePack(String pack, Boolean replaceFiles = True, Int32 offset = 0)` —— 默认就 replace | GodotSharp 实测签名 |
| 挂载时机的唯一要求 | **必须在任何美术资源被加载之前**；mod 初始化函数里调用即可（实测有效） | 本次实验 |

### 20.4 覆盖包（B 版 pck）怎么做

工具：`reference/tools/make_alt_art_pck.py <替换资源目录> [输出pck]`

流程（脚本已封装）：最小 `project.godot` → `godot --headless --import` →
**剔掉** `project.godot` / `icon.svg*` / `.godot/uid_cache.bin` /
`.godot/global_script_class_cache.cfg` / `.godot/editor/` / 孤儿 `icon.svg-*` 导入产物 →
`gdre_tools --pck-create` → `--list-files` 回读校验。

⚠️ **踩过的两个坑**：

1. **第一次打出来的包把 `project.godot`、`.godot/uid_cache.bin`、`.godot/editor/` 也装进去了**
   —— 这些会盖掉游戏/mod 的工程配置与资源 uid 缓存，必须剔除。
2. GDRE **不会覆盖已存在的输出文件**（老坑，见 build.ps1 注释）⇒ 打包前先删输出。

### 20.5 两个"意外的顺利"

- `.png` 的导入产物文件名 `<name>.png-<hash>.ctex` 里的 hash **只取决于源路径 + 导入参数**，
  与图片内容无关 ⇒ **A/B 两版同路径的 ctex 文件名完全一致**，覆盖是"同名同址覆盖"，非常干净。
- `.import` 里的 `uid://` 两边不同，但 Godot **按路径回退**解析，实测无副作用。

### 20.6 用户定下的方案（2026-11-02）

1. **工坊公开版**：代码里带"切换美术"的设置项，但**包里只有 A 版**；
   B 版由用户私下分发 `WizardAlt.pck`。
2. **B 版覆盖范围**：巫师所有**场景立绘**（封面/战斗/死亡/商店/火堆等）、
   各类**巫师图标**（头像、地图标记）、**所有卡图**。
   **不含**：遗物、事件、怪物的贴图。
3. **勾选后需重启生效** —— 设置项里要写明这句提示。
4. 朋友是 Steam 版，能往 `mods\Wizard\` 放文件。

### 20.7 待实现（下一步）

- [ ] `WizardArtConfig : SimpleModConfig`：`public static bool UseAltArt`（bool ⇒ 自动是复选框），
      `ModConfigRegistry.Register("Wizard", cfg)`，标签与提示文案（含"需重启"）
- [ ] `Entry.Initialize()` 里：`UseAltArt && File.Exists(<dll 同目录>/WizardAlt.pck)` ⇒
      `ProjectSettings.LoadResourcePack(alt, replaceFiles: true)`，并打一行日志
- [ ] 用户提供 B 版美术后，用 `make_alt_art_pck.py` 出包，附一页"放哪 + 勾哪里 + 重启"的说明
- [ ] 可选：`art_alt/` 源目录约定（`Wizard/images/cards/*.png` 结构），便于以后重新出包

---

## 21. 替换美术（B 包）功能：基建已落地（2026-11-02）

### 21.1 组成

| 位置 | 作用 |
|---|---|
| `src/Scripts/Config/WizardArtConfig.cs` | BaseLib `SimpleModConfig`，一个 `UseAltArt` 复选框（`[ConfigSection("Art")]`） |
| `src/Scripts/Entry.cs` → `MountAltArtPack()` | 读开关；开且文件在 ⇒ `ProjectSettings.LoadResourcePack(altPath, replaceFiles: true)` |
| `localization/{zhs,eng}/settings_ui.json` | 设置页文案：`WIZARD-ART.title` / `WIZARD-USE_ALT_ART.title` |
| `reference/tools/make_alt_art_pck.py` | 把「替换资源目录」打成可挂载覆盖包（含剔除工程文件、清单校验） |
| `reference/tools/make_test_alt_art.py` | 生成"可辨测试包"：A 版全量复制 + 5 张改成洋红大白 B |
| `docs/ALT_ART.md` | 给朋友的安装/回退/排障说明 |

### 21.2 关键实现细节（都是踩出来的）

- **标签键**：`ModConfig.GetLabelText` 查 `settings_ui` 表里的
  `{根命名空间大写}-{Slugify(属性名)}.title` ⇒ 我们的键是 `WIZARD-USE_ALT_ART.title`；
  分区名同理 `WIZARD-ART.title`。键缺失只会退化成属性名，不会崩。
- **配置文件**：`%APPDATA%\SlayTheSpire2\mod_configs\Wizard.cfg`（文件名取根命名空间 `Wizard`）。
- **挂载时机**：必须在任何美术资源加载之前 ⇒ 放在 `Entry.Initialize()` 里（ModManager 挂完本 mod
  的 pck 后立刻调用），实测此时挂载后 `CacheMode.Reuse` 也能读到覆盖版本。
- **容错**：文件缺失 / 挂载失败 / 抛异常，都只记一条日志并继续用 A 版，**绝不中止初始化**。
- **日志**：`美术：使用 mod 自带版本` / `美术：已挂载替换美术包 ...` /
  `美术：已开启替换美术，但没找到 ...`（`Entry.Logger` 自带 `[Wizard]` 前缀，消息里**不要**再写）。

### 21.3 覆盖包体积

76 张图（65 卡图 + 8 UI + 3 角色）的覆盖包约 **110 MB** —— 因为 godot 会把
**原始 png 与导入后的 ctex 一起打进包**（与正式包的口径相同）。
可行的瘦身做法（未采用，怕破坏一致性）：import 后删掉原始 png，只用 `.import` + `.ctex`，约 50 MB。

### 21.4 ⚠️ 排障教训：别用"杀进程 + 立刻改 cfg"来验证开关

验证开关时我反复 `Stop-Process` 强杀游戏、紧接着改 `Wizard.cfg`，出现了
"没勾选但文件里变成 True"的假象，一度误判成 BaseLib 的 bug。
加一个默认 `true` 的对照属性后，两个值都正确落盘，**证明没有这个 bug** ——
是残留的旧 cfg / 未完全退出的实例造成的。
⇒ 以后验证配置类功能：**先确认进程真的退出**，再改文件，并每次打印 `Test-Path`。

### 21.5 已集成进 build.ps1（2026-11-02）

`build.ps1` 从 5 步变 **6 步**，新增第 5 步「打包替换美术包（B 版，可选）」：

```
1/6 编译 C#
2/6 Godot import
3/6 打包 pck
4/6 部署
5/6 打包替换美术包（B 版，可选）   ← 新增
6/6 自动提交
```

- 源目录 `art_alt\`（**已加入 .gitignore**），工具 `reference/tools/make_alt_art_pck.py`
- 产物先落 `build\WizardAlt.pck` 做哈希校验，再复制到 `$ModDir\WizardAlt.pck`
- 跳过条件：`-SkipAltArt` / 源目录不存在 / 没有 png / 找不到 python / 缺工具
  ⇒ **跳过时不动已部署的 `WizardAlt.pck`**（别人装好的 B 包不会被顺手删掉）
- 与主 pck 一样做「产物必须是本轮刚写出来的」时间戳校验 + 部署后哈希复核

⚠️ **PS 5.1 兼容**：新步骤只用了 `@(...)`、`*> file`、`Get-Content -Tail`、
`-ne $null` 这类 5.1 就有的东西；**没有** `??` / 三元。
实测（`powershell.exe -File build.ps1`）两项都通过：
- 全量：`art_alt` 76 张 → `WizardAlt.pck` 113,426,692 B，部署后 MD5 `B62BCAC7` 与构建产物一致
- `-SkipAltArt`：打印「跳过（指定了 -SkipAltArt）」+「保留已有的替换美术包」，B 包时间戳未变

---

## 22. 2026-11-02 选人界面「矩形阴影」修复 + 离屏渲染验证法

### 22.1 症状与根因

用户截图报告：角色选择界面的大封面上有一块**明显的矩形阴影**（带笔直的边）。

根因在 `src/Wizard/scenes/wizard_bg.tscn` 的 `PanelShade` 节点：
它原本是一个 **`ColorRect`**（纯色块，`alpha 0.36`），
尺寸 `-260,-600 → 1600,677`（盖住大半个屏幕）。
`ColorRect` **画不出渐变** —— 而那段注释却写着"用 6 段 stop 逼近线性渐变"，
实际从未实现。于是屏幕上就是一块硬边半透明矩形。

📌 复核方法（不用进游戏）：对截图做"整列/整行平均亮度"的一阶差，
最大的两个突变正好落在该节点的**右边（root x=1600）和下边（root y=694）**上。

### 22.2 修法：`GradientTexture2D` + **铺满整个根节点**

```
[sub_resource type="Gradient" id="Gradient_shade"]
offsets = PackedFloat32Array(0, 0.42, 0.62)
colors = PackedColorArray(... 0.45, ... 0.18, ... 0)

[sub_resource type="GradientTexture2D" id="GradientTexture2D_shade"]
gradient = SubResource("Gradient_shade")
fill_from = Vector2(0, 0)
fill_to = Vector2(1, 0)

[node name="PanelShade" type="TextureRect" parent="."]
anchors_preset = 15      # 铺满父节点
anchor_right = 1.0
anchor_bottom = 1.0
texture = SubResource("GradientTexture2D_shade")
stretch_mode = 0         # SCALE
```

⚠️ **两个容易再踩的点**：

1. **`ColorRect` 做不了渐变**，想要渐变必须用 `TextureRect` + `GradientTexture2D`（或贴图）。
2. **渐变节点的矩形不能比可见区域小** —— 否则它自己的**下边/右边**又成了一条硬边。
   第一版我只把矩形缩到 `x -260..1080 / y -600..677`，结果底部仍有一条水平硬边（离屏渲染一眼看到）。
   正确做法是**铺满整个根节点**：选人界面的可见窗口是 root 的 `(0,0)-(1920,1078)`，
   而 root 是 `2560x1200` ⇒ 四条边全在屏幕外，任何窗口尺寸都不会露边。

### 22.3 ⭐ 可复用：把 Godot 场景**离屏渲染成 PNG** 来验证画面

改 UI/场景时不用进游戏也能看到结果（这次就是靠它发现第一版仍有硬边的）：

```gdscript
# src/_render_check.gd（用完即删）
extends SceneTree
func _initialize() -> void:
    var ps: PackedScene = load("res://Wizard/scenes/wizard_bg.tscn")
    var node: Node = ps.instantiate()
    root.add_child(node)
    for i in range(6):
        await process_frame
    await RenderingServer.frame_post_draw
    var img: Image = root.get_texture().get_image()
    img.save_png("D:/Projects/STS2/_render_wizard_bg.png")
    quit(0)
```

```powershell
# ⚠️ 不能加 --headless —— headless 下没有渲染结果
& 'D:\Godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe' `
    --path src --script res://_render_check.gd
```

产物是本项目默认窗口尺寸（1152x648）下的真实渲染，可直接看图判断。
📌 用完记得删掉 `src/_render_check.gd`（否则会被打进 pck）。

### 22.4 ⚠️ 附带教训：脚本改 `.gitignore` 时别假设换行

`.gitignore` 是 **LF**，而 `build.ps1` 是 CRLF。
我上一轮的脚本按 CRLF 拼锚点 ⇒ 静默没匹配上，却因为"写完又读了一遍也没断言"而打印成功，
结果 `art_alt/` 一直没被忽略、还被提交进了两个 commit（~110 MB 进了历史）。

- 现在的脚本改文本**一律先探测换行**（`if "\r\n" in s`），并在写完后**断言关键行存在**；
- `art_alt/` 已加入 `.gitignore` 并用 `git rm -r --cached art_alt` 取消跟踪；
- ⚠️ **历史里仍有那两个 commit 的素材**（远端仓库 ~75 MB）。要彻底清掉必须重写历史 + 强推。

### 22.5 最终结论（2026-11-02 晚，用户第二次反馈后）：**整块遮罩全部删掉**

第一版修法（把硬边 `ColorRect` 换成铺满全屏的 `GradientTexture2D`）在用户看来仍然不对：
"整个画面像被某个图形遮罩了一样，比原图暗一个亮度"。

⇒ 用户的期望是**选人界面就是原图效果**，不要任何压暗层。
于是把 `PanelShade` 节点连同两个 `Gradient` / `GradientTexture2D` 子资源**全部删除**，
`wizard_bg.tscn` 现在只有：

```
WizardBg (Control)
├── BgImage (TextureRect)   ← 唯一影响画面的节点，纯贴图
├── ash1   (CPUParticles2D) ← 奥术微粒（装饰，不是遮罩）
└── ash2   (CPUParticles2D)
```

`load_steps` 也退回 `2`。

📌 **教训**：屏幕级的"压暗/渐变/蒙版"一律先问用户要不要 ——
即使用渐变替代硬边矩形，只要覆盖面积大，人眼依然会觉得"整张图变暗了"。
需要文字可读性时，优先依赖原版自带的半透明信息面板，而不是自己叠一层。

📌 验证方式仍用 §22.3 的离屏渲染：渲染结果里除了 `BgImage` 与两组微粒，
**没有任何会改变颜色的节点**，即"原图效果"。

### 21.6 覆盖包的搜索位置（2026-11-02 晚：工坊订阅者也能用）

原实现只在 **DLL 同目录** 找 `WizardAlt.pck`。这带来一个现实问题：
只订阅工坊的玩家，DLL 在 `steamapps\workshop\content\2868840\3807136195\`，
那个目录由 Steam 管理（条目更新时可能清掉多余文件）；
而"只往 `mods\Wizard\` 丢一个 pck"是不行的 —— 游戏只在 `mods\Wizard` 有 `Wizard.json`
时才会把那里当成 mod，否则完全忽略该目录。

⇒ `MountAltArtPack` 现在按顺序搜索：

1. **DLL 同目录**（本地 `mods\Wizard\`；工坊目录也能读到，但不推荐）
2. **`%APPDATA%\SlayTheSpire2\WizardAlt.pck`**（`OS.GetUserDataDir()`）——
   **推荐给工坊订阅者**：用户目录，Steam 不碰，不用动任何 mod 文件

两个都没有时，会把**搜索过的完整路径**逐条写进日志（`美术：   - <path>`），方便让玩家自查。

实测（本机，包放在 `%APPDATA%\SlayTheSpire2\`，`mods\Wizard\` 里**没有** pck）：
```
[Wizard] 美术：已挂载替换美术包 C:/Users/32539/AppData/Roaming/SlayTheSpire2\WizardAlt.pck
11 个补丁；无错误
```

⚠️ 用 `OS.GetUserDataDir()` 而不是硬编码 `%APPDATA%`：Godot 的 user:// 目录就是它，
换平台/换用户都自动正确。

---

## 23. 2026-11-03 借用原版演出/音效（落日 / 天火浩荡 / 雷光 / 降雷）

原则：**不新增任何美术或音频资源**，全部直接调用原版游戏已有的 VFX / SFX。
所有"出处"都写在 `src/Scripts/Utils/WizardVfx.cs` 的注释里，方便以后对照原版改动。

### 23.1 落日 <c>Sunset</c> / 天火浩荡 <c>SkyfireRampage</c> —— 末日降临的演出

原版「末日降临」`EndOfDays.OnPlay` 的演出是一枚**大型魔法飞弹**砸在敌方半场中心：
```csharp
Vector2? sideCenterFloor = VfxCmd.GetSideCenterFloor(CombatSide.Enemy, base.CombatState);
if (sideCenterFloor.HasValue) {
    NLargeMagicMissileVfx vfx = NLargeMagicMissileVfx.Create(sideCenterFloor.Value, new Color("8c2447"));
    if (vfx != null) {
        NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(vfx);
        await Cmd.Wait(vfx.WaitTime);
    }
}
```
封装成 `WizardVfx.PlayLargeMagicMissile(combatState)`，两张牌在**结算之前** `await` 它：

| 卡 | 插入位置 |
|---|---|
| 落日 | 算完每段伤害之后、`DamageCmd.Attack` **之前** |
| 天火浩荡 | `CreatureCmd.TriggerAnim("Cast")` 之后、施加燃烧**之前** |

要点：
- 配色沿用末日降临的 `8c2447`（`WizardVfx.EndOfDaysTint`），换色只改一处；
- 飞弹节点**自带音效**，所以这两张牌不用另外传 SFX；
- 整段包在 `try/catch` 里：演出失败只记一条 `演出：大型魔法飞弹播放失败（不影响结算）`，绝不打断结算；
- `NCombatRoom.Instance == null`（非战斗场景）直接返回，避免留下孤儿节点。

### 23.2 雷光 <c>LightningBolt</c> / 降雷 <c>LightningFall</c> —— 闪电球激发的打击特效 + 音效

出处：原版故障机器人的闪电球 `LightningOrb.TriggerPassive` / `Evoke`
（`MegaCrit.Sts2.Core.Models.Orbs/LightningOrb.cs`）：
```csharp
foreach (Creature item in targets)
    VfxCmd.PlayOnCreature(item, "vfx/vfx_attack_lightning");
PlayEvokeSfx();                       // event:/sfx/characters/defect/defect_lightning_evoke
```
⇒ `WizardVfx` 里落成两个常量：

| 常量 | 值 | 来源字段 |
|---|---|---|
| `LightningOrbImpact` | `vfx/vfx_attack_lightning` | `ApplyLightningDamage` 里的 `VfxCmd.PlayOnCreature` |
| `LightningOrbEvokeSfx` | `event:/sfx/characters/defect/defect_lightning_evoke` | `protected override string EvokeSfx` |

两张牌都改成：
```csharp
.WithHitFx(WizardVfx.LightningOrbImpact, WizardVfx.LightningOrbEvokeSfx)
```
`AttackCommand.WithHitFx(vfx, sfx)` 的第二个参数在内部走 `SfxCmd.Play(HitSfx)`
（原版怪物攻击也这么用，如 `ByrdSwoop`）。

⚠️ **只传 vfx 不传 sfx 的话，音效仍是默认攻击音** —— 第一版就是这么漏的，
用户实测"只改了特效没改声音"才发现。以后借原版演出，**特效和音效要一起对**。

**降雷的"对每个敌人都生效"**：
`AttackCommand` 默认在多目标攻击时把命中特效**只播在敌方半场中心**一次
（`VfxCmd.PlayOnSide`），要逐目标播必须显式加
```csharp
.SpawningHitVfxOnEachCreature()
```
（源码注释原文："If this attack hits multiple creatures, this sets the hit VFX to spawn on each creature rather than on the side."）
音效则由 `SfxCmd.Play(HitSfx)` 在每次命中间隔里各播一次，与特效自然对齐。

---

## 24. 2026-11-03 原版演出/音效可借用清单

📄 见 **[`docs/VFX_SOURCES.md`](VFX_SOURCES.md)**（巫师卡牌 ↔ 原版特效/音效对照表）。

扫描口径（`reference/tools/scan_vanilla_vfx.py`，输出 `build/vfx-scan.txt`）：
- 596 张原版卡里 **221 张**有演出调用
- 卡牌用到 **17 种** `vfx/...` 资源字符串、**33 种**脚本化 `N*Vfx` 节点
- 卡牌里显式写死的音效事件只有 **7 条**（其余靠角色/球的音效库）

关键结论（实现时先看这三条）：
1. `WithHitFx(vfx)` 只改画面，**音效要一起给**（第二参数，内部走 `SfxCmd.Play`）。
2. 多目标攻击默认**只在场中央播一次**特效，要逐目标必须 `.SpawningHitVfxOnEachCreature()`。
3. `NFormVfx` 系列（恶魔/回声/虚空形态光环）绑原版角色 spine 骨骼，
   挂巫师自绘立绘上**必须先实测**再推广。

优先级建议与风险清单都在对照文档里，等用户勾选后再逐条实现。

---

## 25. 2026-11-03 商店立绘与战斗立绘解耦

### 25.1 改了什么

原来 `wizard_character_merchant.tscn` 的 `Icon` 节点直接引用
`res://Wizard/images/characters/wizard_battle.png` —— **商店复用战斗图**。
现在商店用**独立**的：

| 版本 | 文件 | 来源 |
|---|---|---|
| A（正式包） | `src/Wizard/images/characters/wizard_shop.png` | 由 `wizard_battle.png` **原样复制**一份（用户要求） |
| B（替换美术包） | `art_alt/Wizard/images/characters/wizard_shop.png` | 用户提供的专用商店图（198,731 B） |

场景改动只有一行：

```
- [ext_resource type="Texture2D" path="res://Wizard/images/characters/wizard_battle.png" id="2_wizmerchant"]
+ [ext_resource type="Texture2D" path="res://Wizard/images/characters/wizard_shop.png" id="2_wizmerchant"]
```

战斗场景 `wizard_character.tscn` 仍引用 `wizard_battle.png`，两者从此互不影响。

### 25.2 为什么 B 包能覆盖

Godot 的 `.ctex` 产物名 `<文件名>.png-<hash>.ctex` 里的 hash **只由源路径 + 导入参数决定，
与图片内容无关** —— 所以 A/B 两个包里这个名字完全一样：

```
wizard_shop.png-51c12b1111b6aec8bc2ad5c77ca37cc9.ctex
```
（实测确认 A、B 包内该名字一致 ⇒ 覆盖包能顶掉正式包里的图。）

### 25.3 两版构图差异（不是 bug）

| | 尺寸 | 人物包围盒 | 底边 |
|---|---|---|---|
| A（= 战斗图副本） | 512x768 | 369 x 574 | y=671 |
| B（专用商店图） | 512x768 | 272 x 519 | y=660 |

两张图**同尺寸**，所以场景里的 `scale 0.875` / `position (-7, -250.3)` 通用；
但 B 版人物的包围盒略小、底边高 11 px ⇒ 商店里 B 版看起来会**稍小一点、离地略高**（约 10 单位）。
如果以后要各自精调，只能给两版各做一个场景（B 包不能覆盖 `.tscn`？其实**可以** ——
覆盖包按 `res://` 路径覆盖，加一个同名 tscn 就会连场景一起覆盖）。

---

## 26. 2026-11-03 「荆棘反伤 0 点」的完整机制（结论：原版行为，不改）

### 26.1 现象

玩家攻击**棘刺蟾蜍**时，反伤显示 **0**，且蟾蜍身上荆棘图标显示 **−5 层**。

### 26.2 完整因果链（已逐条对照反编译源码 + 旧日志确认）

1. **荆棘只在"突出尖刺 → 尖刺爆炸"之间存在**
   `SpinyToad.SpikesMove` → 自身 `+5 ThornsPower`；
   `SpinyToad.ExplosionMove` → 造成伤害后 `PowerCmd.Apply<ThornsPower>(..., -5m, ...)`。
2. **第一次爆炸**：`Apply(-5)` 落在已有 5 层上 → `ModifyAmount` 减到 0
   → `PowerCmd.Apply` 返回 null、能力**被移除**。
3. **第二次爆炸**（我们的「冻结」让意图锁定在 `SPIKE_EXPLOSION_MOVE`，于是它重复这一招）：
   `Apply(-5)` 时**能力已不存在** → `PowerCmd.Apply` 走"新建实例"分支
   → `PowerModel.SetAmount(-5)`，而它的钳制是
   `Math.Clamp(amount, -999999999, 999999999)`
   ⇒ **负层数合法**，于是出现一个 `Amount = -5` 的全新 ThornsPower（图标显示 −5）。
4. **玩家此时攻击**：`ThornsPower.BeforeDamageReceived` →
   `CreatureCmd.Damage(dealer, base.Amount /* -5 */, Unpowered | SkipHurtAnim, ...)`
   → `Hook.ModifyDamage(...)` 的收尾是 **`return Math.Max(0m, num);`**
   ⇒ `modifiedAmount = 0`。
5. 显示规则（`CreatureCmd.Damage`）：
   `if (WasFullyBlocked) continue;` 完全不显示；
   `if (damage > 0 || (modifiedAmount == 0m && ...))` 才画数字
   ⇒ 因为 `modifiedAmount == 0`、格挡吸收也是 0（`Math.Min(Block, 0)`），
   所以正好走到"显示 0"这一支。

### 26.3 结论与决定

- **与我们 mod 无关**：全仓库 grep `Thorns` 零命中；链条里没有一处 mod 代码。
- 唯一与 mod 相关的**放大器**是「冻结」：它让敌人重复同一个招式，
  而"爆炸"是**消耗型**招式，重复执行就把自身的 5 层扣成 0、再扣成 −5。
- **用户决定（2026-11-03）：不为冻结加任何限制，维持现状** ——
  这是极少见的特例（需要同时满足：敌人招式里有"减少自身层数"、又被冻结锁定在同一招）。

### 26.4 顺带记下的两个原版细节

- `PowerModel.SetAmount` 允许负层数（只钳 ±999999999），所以"负 buff"是可能存在的；
- `Hook.ModifyDamage` 统一 `Math.Max(0, …)`，所以任何负伤害最终都变 0（不会变成治疗/加格挡）。

---

## 27. 2026-11-04 修：「腐化」附魔的法术牌会多扣「法术增益」层数的血

### 27.1 现象

任意造成法术伤害的牌被附魔 **「腐化」Corrupted**（事件 Symbiote 获得）后，
在拥有 N 层 **「法术增益」** 时打出：玩家掉 **2 + N** 点血（应为 2）。

### 27.2 根因：附魔自伤被误判成"法术伤害"

原版 `Corrupted.OnPlay`：
```csharp
await CreatureCmd.Damage(choiceContext, base.Card.Owner.Creature, 2m,
    ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
    base.Card, cardPlay);        // ← cardSource = 那张被附魔的牌
```

`SpellProps.Resolve(props, cardSource)` 的**回退分支**是"props 没有法术标记时看卡牌接口"：
```csharp
if (props.HasFlag(Fire)) …          // 有标记 → 直接判定，没问题
…
return cardSource.SchoolOf();       // ← 附魔自伤没有任何标记，但 cardSource 是法术牌 ⇒ 误判成法术
```
于是 `SpellPowerPower.ModifyDamageAdditive`（要求 `dealer == Owner` 且 `IsSpell`）
把 **2 点自伤**当成法术伤害，加上 `Amount` ⇒ 掉 2 + N。

### 27.3 修法：非攻击性伤害一律不算法术

```csharp
// SpellProps.Resolve
if (props.HasFlag(ValueProp.Unpowered)
    || props.HasFlag(ValueProp.Unblockable)
    || !props.HasFlag(ValueProp.Move))
{
    return SpellSchool.None;       // 能力/遗物/附魔/药水自伤、直接扣血、非攻击
}
return cardSource.SchoolOf();      // 只有"卡牌发起的攻击"才允许回退到卡牌接口
```

- 我们自己的法术伤害**一律显式带** `SpellProps.For(School)`，
  前面几个 `HasFlag` 就返回了，**根本不会走到回退分支** ⇒ 正常法术不受影响
  （已核对：法术牌里 18 处伤害调用全部带 `SpellProps`，唯一"没带"的是注释）。
- 同一处修复顺带修掉同类隐患：`AlternatingCurrentPower`（电流外溢）、
  `SuperconductPower`（超导）也都会先看 `Resolve`，以前附魔自伤同样会被当成雷电伤害。
- 全游戏只有 `Corrupted` 这一个附魔会做"cardSource=被附魔牌"的扣血
  （已 grep `Enchantments/**` 下所有 `CreatureCmd.Damage` 确认）。

### 27.4 排查方法（可复用）

1. 先找"谁的 props 里没有法术标记，但 cardSource 是法术牌"——
   即**附魔/关键词等以卡牌为 source 的附加伤害**；
2. `SpellProps.Resolve` 这类"标记优先、卡牌兜底"的判定，
   兜底分支必须**加上"这确实是一次攻击"的前置条件**，否则会被附属效果骗过。

---

## 28. 2026-11-08 新增 6 张卡 + 1 张衍生牌（含全新伤害类型「以太」）

> 设计稿：`docs/design.md`（「特殊伤害类型」+ 卡池 151~163 行、衍生牌 199 行）。
> 卡牌数 **65 → 71 张常规 + 1 张衍生（共 72 个卡牌类）**。

### 28.1 「以太」伤害：不是第四位，而是**三系并集**

设计原文：**「以太伤害：同时被视作火焰伤害、雷电伤害、寒冰伤害」**。

实现选择（关键决策）：

```csharp
// SpellProps
[CustomEnum] public static ValueProp Fire;
[CustomEnum] public static ValueProp Lightning;
[CustomEnum] public static ValueProp Ice;
public static ValueProp Aether => Fire | Lightning | Ice;   // ← 并集，不是新位
```

为什么**不**新开一个 `ValueProp` 位：

| 消费者 | 判断方式 | 若用独立位 | 用并集 |
|---|---|---|---|
| 寒冷 `ChillPower` | 火 or 雷 | 需手加"以太也算" | 自动 ✅ |
| 超导 `SuperconductPower` | 雷电 | 需手加 | 自动 ✅ |
| 电流外溢 `CurrentOverflowPower` | 雷电 | 需手加 | 自动 ✅ |
| 交流电 `AlternatingCurrentPower` | 雷电 | 需手加 | 自动 ✅ |
| 三原素 `TriaPrima` | 三系**各自**是否命中 | 需手加 | 自动 ✅ |
| 法术增益 `SpellPowerPower` | 是否法术 | 需手加 | 自动 ✅ |

新增一个位 = 六处都要补分支，漏一处就是隐性 bug；并集方案让既有逻辑天然成立。

### 28.2 但"取单一流派"的地方必须改成"问某一系"

`SpellProps.Resolve()` 只能返回**一个**流派（以太会返回 Fire，因为它是第一个命中的标记），
所以凡是**多系都可能命中**的判断都改用新加的：

```csharp
SpellProps.HasSchool(props, cardSource, SpellSchool.Lightning)   // 以太 → true
```

改造点：`ChillPower`、`SuperconductPower`、`CurrentOverflowPower`、
`AlternatingCurrentPower`、`TriaPrima`（三系各自独立点亮）、以及新卡「脆化」的
`EmbrittlementPower`（寒冰 ×2，以太也算寒冰）。

`SpellSchool` 另外加了 `Aether = 4` —— 那只是**卡面/接口层的流派标签**
（`ISpellCard.School`），真正的伤害判定永远走 `ValueProp` 标记位。

### 28.3 七张新牌的实现要点

| 卡（英文） | 费用 | 实现要点 |
|---|---|---|
| 第四元素 `TheFourthElement` | 1 - 稀有 - 能力 - 固有 | 给 `TheFourthElementPower`；该能力在 `AfterSideTurnStart(side=Player)` 生成 `Amount` 张「以太箭」进手牌（`CreateCard` + `AddGeneratedCardToCombat`，会被「催化」数到） |
| 以太箭 `AetherArrow` | 1 - 衍生攻击 - 保留/消耗 | `School => Aether`、`SpellProps.For(Aether)`；9 点固定伤害；`TokenCardPool` + `CardRarity.Token` |
| 魔力爆发 `ManaBurst` | 2(1) - 稀有 - 攻击 | 伤害 = **当前**法术增益层数（`CalculatedDamageVar` 实时显示）；**先伤害、后翻倍**；翻倍用"再施加等量层数"（走 `ModifyAmount`，保留钩子） |
| 速读 `SpeedRead` | 0 - 罕见 - 技能 - 固有 | **先抽牌、再判定**手牌；「保留」判定用 `card.Keywords`（合并后的词条），不是 `CanonicalKeywords` |
| 置换 `Displacement` | 1 - 罕见 - 技能 | 先读 `Block`（int）再 `LoseBlock`，再 `block / PerBlock(4→3)` 取整给法术增益 |
| 结晶 `Crystallization` | 1 - 罕见 - 技能 | 8(10) 格挡；用 `History.Entries.OfType<CardGeneratedEntry>()` + `HappenedThisTurn` 判定"本回合生成过卡牌"，是则再来一次 |
| 脆化 `Embrittlement` | 1 - 罕见 - 技能 | 群体麻痹 1(2) + 给自己挂 `EmbrittlementPower`（本回合寒冰伤害 ×2、`Single` 不叠层、玩家回合末移除） |

### 28.4 占位素材（待用户替换）

用户只提供了 6 张卡图。缺的两类由 `reference/tools/make_new_cards_assets.py` 生成：

- `images/cards/AetherArrow.png` —— 衍生牌卡图，用 `make_new_placeholders.card_portrait`
  生成的**占位图**（深色底 + 闪电符号 + "AETHER ARROW / PLACEHOLDER" 标签）。
- `images/powers/the_fourth_element_power(_big).png`、
  `images/powers/embrittlement_power(_big).png` —— 从**对应卡图中心正方形**裁剪缩放
  （64 / 128），配色与卡面一致。

### 28.5 本地化

`cards.json` 136 → **150** 键、`powers.json` 87 → **93** 键，**四语言（zhs/zht/jpn/eng）键集合完全一致**。
繁体沿用既有译法（魔法威力 / 麻痺 / 格擋 / 保留），日文沿用（魔法威力 / 麻痺 / ブロック / 保留）。

### 28.6 待验证（下次进游戏时重点看）

1. 「第四元素」每回合真的给 1 张以太箭（手牌满时的溢出行为）；
2. 「以太箭」是否同时吃**寒冷 / 超导**、触发**电流外溢**、让「三原素」一次点亮三系；
3. 「魔力爆发」卡面数字与实际伤害是否一致、翻倍是否为 ×2（不是 ×3）；
4. 「速读」抽到保留牌时是否给费；
5. 「置换」满格挡时的层数换算；
6. 「结晶」在生成过卡牌的回合是否给两次格挡；
7. 「脆化」只对**具有麻痹**的目标翻倍、且回合结束自动消失。

### 28.7 第一轮反馈修复（2026-11-08 下午）

| # | 问题 | 根因 / 修法 |
|---|---|---|
| ① | 第四元素 / 速读 的「固有」应当是**升级后**获得 | 原来写在 `CanonicalKeywords`（等于初始就有）；改成 `OnUpgrade` 里 `AddKeyword(CardKeyword.Innate)`，并从悬停提示移除（与「镜像」「净罪」的"升级才给词条"处理一致） |
| ② | 魔力爆发的卡连控制台都加不出来 | `CalculatedDamageVar` 的硬前置是 **`CalculationBaseVar` + `ExtraDamageVar`**，我错写成了 `CalculationExtraVar`（那是 `CalculatedVar` 的配套）⇒ 实例化时 `KeyNotFoundException 'ExtraDamage'`。改回 `ExtraDamageVar(1m)` |
| ③ | 结晶"总是 16 格挡" | 见下 28.8（实现本身在跑，怀疑是"起手遗物在回合 1 生成过卡牌"被合法计入）。已加**临时诊断日志** `[诊断/结晶]`，命中时会打印具体历史条目 |
| ④ | 以太箭应出现在手牌**最左侧** | 原来用 `AfterSideTurnStart`（抽牌之后）⇒ 卡排在最右；改成 `BeforeHandDraw`，照抄原版「哨卫模式」`SentryModePower` 的钩子 |

### 28.8 「结晶」为什么可能是 16 格挡（待日志确认）

判定用的是原版同款口径（`Supermassive` 也这么写）：
```csharp
CombatManager.Instance.History.Entries
    .OfType<CardGeneratedEntry>()
    .Any(e => e.Creator == Owner && e.HappenedThisTurn(combatState));
```
`HappenedThisTurn` 同时比对 `RoundNumber` + `CurrentSide` + **该玩家的 TurnNumber**，所以理论上
只统计"本回合"。

但本 mod 的**初始遗物「魔法卷轴」**在**战斗开始时**用
`CardPileCmd.AddGeneratedCardToCombat` 把「思索」塞进手牌
（`SpellScroll.cs:99`）—— 这条记录发生在**第 1 回合内**，
所以第 1 回合打「结晶」时判定为 true 是**正确**的（16 格挡）。

控制台加牌走的是 `CardPileCmd.Add`（`CardConsoleCmd.cs:67`），
**不写** `CardGeneratedEntry`，所以"控制台加牌"本身不会被计入。

⇒ 验证方法：**第 2 回合及以后、且本回合没有生成过任何卡牌时**再打「结晶」，应当是 8 点；
若那时仍是 16，日志里 `[诊断/结晶]` 会打印命中的具体条目，据此再修。

### 28.9 「以太」悬停提示 + 「如果」牌的金边亮起（2026-11-08）

#### (1) 自定义悬停提示「以太」

不是原版关键词/能力，所以自己拼 `HoverTip`（`src/Scripts/Spells/WizardTips.cs`）：

```csharp
public static IHoverTip Aether => new HoverTip(
    new LocString("cards", "WIZARD-AETHER.title"),
    new LocString("cards", "WIZARD-AETHER.description"));
```

文案放 `localization/{lang}/cards.json`（表名 `cards`，四语言各一条）：
「以太 / Aether —— 同时被视作火焰、雷电、寒冰三种类型的法术。」
挂在 **第四元素 / 以太箭 / 魔力爆发** 三张牌上。

#### (2) 金边亮起 = `ShouldGlowGoldInternal`

原版机制（`CardModel.cs:859`，`protected virtual bool`）：
```csharp
public bool ShouldGlowGold => ShouldGlowGoldInternal || (Enchantment?.ShouldGlowGold ?? false);
```
原版例子：`EvilEye`（本回合消耗过牌）、`DeathsDoor`（本回合施加过厄运）、
`GoForTheEyes`（任一敌人意图为攻击）。

本 mod 已挂的 4 张「如果」牌：

| 卡 | 亮起条件 |
|---|---|
| **结晶** `Crystallization` | 本回合生成过卡牌（复用 `GeneratedCardThisTurn()`） |
| **冰矢** `IceArrow` | 任一可命中敌人意图为攻击（照抄 `GoForTheEyes`） |
| **引燃** `Ignite` | 同上 |
| **速读** `SpeedRead` | **手上当前**有「保留」牌 |

⚠️ 「速读」有个刻意的口径差异：**结算**是"先抽 1 张再判定"，而**金边**只看"打出前手上是否已有保留牌"
（用户明确要求）。所以"抽上来的那张是保留牌"时不会预先亮边，但打出后仍会给费。

### 28.10 ⚠️ 本地化职责边界（用户 2026-11-08 明确）+ 一次事故

**规则**：本 Mod 的本地化，AI 只负责 **`zhs`（简体中文）** 与 **`eng`（英文）**；
**`zht`（繁中）与 `jpn`（日文）由用户自己维护，一律不要写。**

本次（新增 6 张卡）我越界写了 zht/jpn 的 22 条/语言（卡名+描述+能力文案+「以太」悬停），
内容如下（供用户斟酌，保留与否由用户决定）：

| 键 | zht | jpn |
|---|---|---|
| THE_FOURTH_ELEMENT.title | 第四元素 | 第四元素 |
| AETHER_ARROW.title | 以太箭 | エーテルの矢 |
| MANA_BURST.title | 魔力爆發 | 魔力爆発 |
| SPEED_READ.title | 速讀 | 速読 |
| DISPLACEMENT.title | 置換 | 置換 |
| CRYSTALLIZATION.title | 結晶 | 結晶 |
| EMBRITTLEMENT.title | 脆化 | 脆化 |
| AETHER.title | 以太 | エーテル |
| THE_FOURTH_ELEMENT_POWER.title | 第四元素 | 第四元素 |
| EMBRITTLEMENT_POWER.title | 脆化 | 脆化 |

（描述文案见 git 提交 `dbbfc8a` / `a885d65`。）

#### 事故：整文件换行被改（已修复）

`zht` / `jpn` 的 4 个 json 原本是 **LF**，而 `zhs` / `eng` 是 **CRLF**。
我当时的写入脚本一律用 `newline="\r\n"`，于是把 zht/jpn 的换行全换成了 CRLF
⇒ git 里 454 行被判定"改动"（内容其实没变）。
已用 `dbbfc8e`（chore(loc)）只还原换行、不动内容；现在 `git diff` 只剩**新增行**。

**教训**：改任何文本文件前先探测它自己的换行（`b"\r\n" in raw`），不要一律 CRLF。
本仓库不同目录的换行并不统一：`docs/*.md`、`build.ps1` 是 CRLF，`localization/zht|jpn` 是 LF。

#### 护栏

`reference/tools/add_new_cards_loc.py` 已加 `WRITABLE = ("zhs", "eng")` 白名单：
脚本即使用 CARDS/POWERS 里仍有 zht/jpn 的文案，也**只会写 zhs/eng**，其余跳过。

### 28.11 魔力爆发文案 + 第四元素悬停（2026-11-08）

#### (1) 「魔力爆发」卡面：卡组里按设计稿，战斗中多一行实时伤害

原版同款手法（两个都是既有卡牌的写法）：

| 需求 | 手法 | 出处 |
|---|---|---|
| 战斗里显示**实时**伤害 | `{CalculatedDamage:diff()}`（`CalculatedDamageVar` 的 multiplier 就是法术增益层数） | 「落日」`Sunset` |
| **只在战斗中**多写一行 | `{InCombat:\n（…）\|}`（SmartFormat 的条件分支） | 「降雷」`LightningFall` |

最终 zhs 文案：
```
对所有敌人造成等同于你的[purple]法术增益[/purple]层数的[blue]以太伤害[/blue]。
将你的[purple]法术增益[/purple]层数翻倍。{InCombat:
（造成{CalculatedDamage:diff()}点伤害。）|}
```
⇒ 卡组/图鉴里只有设计稿那两句；进战斗后底部多出「（造成 N 点伤害。）」，N 随法术增益实时变化。

#### (2) 「第四元素」悬停显示关联卡「以太箭」

与「勿忘我」显示「失忆」完全同款：

```csharp
protected override IEnumerable<IHoverTip> ExtraHoverTips =>
[
    WizardTips.Aether,
    HoverTipFactory.FromCard<AetherArrow>(),   // ← 悬停时把会生成的牌做成提示
];
```
（原版同类写法：`SentryMode` → `HoverTipFactory.FromCard<SweepingGaze>()`。）

### 28.12 第四元素 buff 文案格式 + 脆化叠层（2026-11-08）

#### (1) 第四元素 buff：卡名用 `[gold]` 而不是「」

`WIZARD-THE_FOURTH_ELEMENT_POWER.description / smartDescription`：
`将「以太箭」加入你的手牌` → `将[gold]以太箭[/gold]加入你的手牌`。
（卡面文本里对**本 mod 的卡名**统一用 `[gold]名称[/gold]` 修饰，与「手牌」等词一致。）

#### (2) 脆化：去掉 buff 悬停 + 改为可叠层

- 卡牌 `ExtraHoverTips` 只保留「麻痹」，**不再**弹「脆化」自己的解释（用户要求）。
- `EmbrittlementPower`：
  - `StackType`：`Single` → **`Counter`**；
  - 倍率：`2m` 常量 → **`1m + Amount`**（1 层 ×2、2 层 ×3、3 层 ×4 …）；
  - buff 文案改为"增加 N 倍"口径：
    - `description`：`…造成的寒冰伤害增加 1 倍。`
    - `smartDescription`：`…增加[blue]{Amount}[/blue]倍。`
    - eng：`is increased by 100%` / `is increased by [blue]{Amount}[/blue]00%`
- 卡面文案第二句（zhs/eng）：
  `变为2倍` → `增加一倍` / `is doubled` → `is increased by 100%`。

**zht / jpn**：本地化团队已在别的会话里把新卡条目补齐；用户随后明确授权
"脆化的 buff 文案和卡面文案直接改就行"，所以这 3 条（卡面描述 + buff 的
description / smartDescription）在繁中、日文也一并改成"增加 N 倍"口径：

| 语言 | 卡面第二句 | buff |
|---|---|---|
| zht | `…寒冰傷害[/blue]增加一倍。` | `增加 1 倍` / `增加[blue]{Amount}[/blue]倍` |
| jpn | `…属性ダメージが100%増加する。` | `100%増加する` / `[blue]{Amount}[/blue]00%増加する` |

（其他 zht/jpn 文案未动，换行仍保持它们原本的 **LF**。）


---

## 29. 2026-11-09 新增 3 张卡（孔雀之尾 / 创生 / 图书馆）

> 设计稿 `docs/design.md` 卡池 164~169 行。卡牌类 **72 → 75**。

### 29.1 孔雀之尾 `CaudaPavonis`（1 费 · 稀有 · 能力）

效果：**你每生成 1 张卡牌，就给予随机敌人 2(3) 层随机负面效果。**

| 部分 | 做法 | 依据 |
|---|---|---|
| 生成检测 | `AfterCardGeneratedForCombat(card, creator)` + `creator.Creature == Owner` | **照抄本 mod「催化」**`CatalyzationPower` |
| 随机敌人 | `player.RunState.Rng.CombatTargets.NextItem(存活敌人)` | 原版随机打怪的标准流 |
| 随机负面效果 | 七选一，**优先给目标还没有的**（<see cref="RandomDebuff"/>） | design.md 165 行 |
| 候选池 | 燃烧 / 麻痹 / 电流外溢 / 寒冷 / 冻结 / 易伤 / 虚弱 | 同上 |
| 施加收口 | 燃烧、寒冷走 `SpellCmd.ApplyBurn/ApplyChill`；其余 `PowerCmd.Apply` | 保持"每当施加燃烧/寒冷"的既有响应链 |
| 钩子里的 context | `new ThrowingPlayerChoiceContext()` | 原版「炮火」`ArsenalPower` 先例 |

**叠层（用户 2026-11-09 两轮定案）**：buff 描述写作
"你每生成 1 张卡牌，就给予随机敌人 2 层随机负面效果 **n** 次"，**n = 能力层数（`Amount`）**
⇒ `StackType = Counter`，每次触发循环 `Amount` 次。

⚠️ **未升级版与升级版是两个独立的能力模型**（不是同一个能力里改层数）：

| 卡 | 挂的能力 | 每次层数 |
|---|---|---|
| 未升级「孔雀之尾」 | `CaudaPavonisPower` | 2 |
| 升级「孔雀之尾」 | `CaudaPavonisUpgradedPower` | 3 |

原因：若共用一个模型，"先打未升级再打升级的"就必须定一条混乱的合并规则。
两个 `ModelId` ⇒ 两个 buff 图标各自叠层：
`两张未升级 = 一个图标 n=2`、`两张升级 = 另一个图标 n=2`、`各一张 = 两个图标各 n=1`。
两者本地化名称**都叫「孔雀之尾」**。

实现：公共逻辑在抽象基类 `CaudaPavonisPowerBase`（BaseLib 注册时会跳过 `abstract` 类型），
子类只声明 `LayersPerTrigger`（2 / 3）与图标；卡牌按 `IsUpgraded` 决定 `PowerCmd.Apply<哪一个>`。
卡面上的 `{Layers:diff()}`（2→3）只是**展示**，真正生效的层数由能力类决定。

**悬停解释**：`WizardTips.RandomDebuff` → `cards.json` 的 `WIZARD-RANDOM_DEBUFF.title/description`，
写明候选七种 + "优先给予未拥有的"。

### 29.2 创生 `Quickening`（1(0) 费 · 罕见 · 技能）

"从你的手牌中选最多 3 张牌变化。"

- 选卡：`CardSelectCmd.FromHand(ctx, Owner, new CardSelectorPrefs(prompt, 1, max), c => c.IsTransformable, this)`
  —— **与「勿忘我」同一套区间构造**（min=1 强制至少 1 张、max=3，自动 `RequireManualConfirmation`）。
  可变化牌不足 3 张时 max 自动降；一张都没有则不弹界面。
- 变化：`CardCmd.TransformToRandom(card, Owner.RunState.Rng.CombatCardSelection)`
  —— 与「变化」`Transmogrify`、「灵魂」`Animism` 一致。
- ⚠️ 必须按 `IsTransformable` 过滤：否则 `CardCmd.Transform` 会对不可变化的牌抛异常。
- 升级：只降费 1 → 0。

### 29.3 图书馆 `GreatLibrary`（3(2) 费 · 稀有 · 能力）

"保留。在你的回合开始时，额外抽 2 张牌。"

- 效果**照抄原版「机器学习」**：给玩家挂 `GreatLibraryPower`，它只重写
  `ModifyHandDraw(player, count) => count + Amount`（`Counter` 叠层，打两张每回合 +4）。
- 「保留」写在 `CanonicalKeywords` ⇒ **升级前后都有**（升级只降费 3 → 2）。
- 原版 `MachineLearning` 的升级是"加固有"，本牌按设计改成"降费"，**不要**照抄那一段。

### 29.4 本次清扫

- 「结晶」的临时诊断日志 `[诊断/结晶]` 已删除，恢复为直接的 `Any(...)` 判定。
- 繁中/日文的「第四元素」buff 卡名 `[gold]` 由用户手改完成，本次未动那两种语言。

### 29.5 本地化状态

`zhs` / `eng` 已写入 3 张卡 + 2 个能力 + 1 条悬停（cards 152→161、powers 93→99）。
`zht` / `jpn` **未写**（按职责边界由本地化团队维护，缺键回退英文）。

### 29.6 能力图标改为程序绘制（2026-11-09）

用户要求：**不要用卡图缩略**，像以前一样用程序画简笔画。

`reference/tools/make_peacock_library_icons.py`（复用 `make_new_placeholders.py` 的
`badge()` 深色圆底 + 同色描边，64 / 128 两版，直接 1x 绘制保持像素硬边）：

| 图标 | 图案 |
|---|---|
| `cauda_pavonis_power(_big)` | 三根扇形叠放的羽毛：左冰青 / 中奥术紫（最长、压在最上）/ 右旧金；每根有中轴、四对羽枝和"眼环"（亮色外环 + 主色内芯） |
| `cauda_pavonis_upgraded_power(_big)` | 同上（同图案 —— 两个 buff 同名同图标，靠层数区分） |
| `great_library_power(_big)` | 合上的立书：金色封面 + 左侧浅色书脊 + 底部页块 + 顶部垂下的紫色书签（V 形缺口）+ 右下小菱形 |

⚠️ 没做超采样：现有图标都是"像素边缘"风格，超采样会让这一批看起来比其它更"糊"。


---

## 30. 2026-11-09 capability buff 悬停提示补全（审计）

规则：**buff 描述里用 `[gold]` / `[purple]` 修饰的专有名词，必须同时挂上它的解释悬停**。

审计方式（一次性脚本，可重跑）：`reference/tools/add_missing_power_tips.py`
—— 抓 `powers.json` 的 zhs 描述里所有 `[gold]`/`[purple]` 词，对照各 `<Power>Power.ExtraHoverTips`
（含抽象基类继承），映射表见脚本里的 `TERM_TIP`。

本次补了 **11 个能力**（12 个模型，孔雀之尾两版共用基类）：

| 能力 | 缺的解释 | 补的悬停 |
|---|---|---|
| 孔雀之尾（未升级 / 升级两版） | 随机负面效果 | `WizardTips.RandomDebuff`（写在抽象基类，两版继承） |
| 脆化 | 麻痹 | `FromPower<ParalysisPower>()` |
| 电流循环 `CirculationPower` | 电流外溢 | `FromPower<CurrentOverflowPower>()` |
| 聚魔 `ConcentratePower` | 消耗 | `FromKeyword(CardKeyword.Exhaust)` |
| 喷火 `FireSpitPower` | 燃烧 | `FromPower<BurnPower>()` |
| 冰墙 `FrostWallPower` | 冻结 + 寒冷 | `FromPower<FreezePower>()` + `FromPower<ChillPower>()` |
| 魔力凝结 `ManaCondensePower` | 格挡 | `Static(StaticHoverTip.Block)` |
| 追忆 `RecollectionPower` | 消耗 | `FromKeyword(CardKeyword.Exhaust)` |
| 超导 `SuperconductPower` | 寒冷 | `FromPower<ChillPower>()` |
| 第四元素 `TheFourthElementPower` | 以太箭 | `FromCard<AetherArrow>()` |
| 快速咏唱 `TemporarySpellPowerPower` | 法术增益 | `FromPower<SpellPowerPower>()`（复审时补的最后一处） |

复审结果：**21 个描述含专有名词的能力，0 个缺解释**。

### 30.1 ⚠️「消耗」是**排除项**（2026-11-09 用户裁定）

原版「无惧疼痛」把这条口径写得很清楚：

| 层 | `ExtraHoverTips` |
|---|---|
| 卡 `FeelNoPain` | `FromKeyword(CardKeyword.Exhaust)` + `Static(Block)` |
| **buff `FeelNoPainPower`** | **只有 `Static(Block)`** —— 不含「消耗」 |

⇒ **buff 侧不重复解释「消耗」这个全局通用词条**（卡面才解释）。

据此撤掉两处（是上一轮审计加错的）：

- 凝神 `ConcentratePower`：只保留 `FromPower<SpellPowerPower>()`
- 回忆 `RecollectionPower`：整块 `ExtraHoverTips` 删除（本来只有「消耗」一条）

复审结果仍是 **0 个缺解释**（「消耗」不再计入）。`reference/tools/add_missing_power_tips.py`
的文档头已注明这条排除规则，避免下次又把它加回来。

### 30.2 更正 + 卡面口径（2026-11-09 晚间）

**更正上一轮的说法**：卡「凝神」`Concentrate` / 「回忆」`Recollection` 的悬停块**从来没有**被删过
（`git log -- src/Scripts/Cards/Concentrate.cs` 只有初始提交）；它们本来就**没有**「消耗」解释。
上一轮只动了 `src/Scripts/Powers/*`。用户看到"卡面提示没了"其实是因为原本就缺。

**最终口径（与无惧疼痛对齐）**：

| 层 | 消耗解释 |
|---|---|
| 卡 `Concentrate`（凝神） | ✅ 新加 `FromKeyword(CardKeyword.Exhaust)` |
| 卡 `Recollection`（回忆） | ✅ 新加（原本连 `ExtraHoverTips` 都没有） |
| buff `ConcentratePower` | ❌ 只留 `FromPower<SpellPowerPower>()` |
| buff `RecollectionPower` | ❌ 整块删除 |

顺手补的第三处：卡 `BlazingPunch` 描述里提到「燃烧」（伤害按本场已给予的燃烧层数），
而本 mod 其它 16 张燃烧牌都挂 `FromPower<BurnPower>()` ⇒ 补上。

#### 审计脚本要模拟引擎的**自动**悬停，否则会大量误报

`CardModel.HoverTips`（`CardModel.cs:953-989`）会**自动**追加：
- `GainsBlock == true` ⇒ `StaticHoverTip.Block`。而 BaseLib 的 `CustomCardModel`
  用 **`DynamicVars` 里有没有 `BlockVar` / `CalculatedBlockVar`** 自动推导 `GainsBlock`
  ⇒ 本 mod 的卡只要声明了 `BlockVar` 就自带格挡解释，**不需要**显式挂（上一轮审计误报了 6 张）。
- 每个 `Keywords` 词条 ⇒ `FromKeyword(keyword)`；其中 `Ethereal` 还会额外带 `Exhaust`。

修正后的审计（`reference/tools/add_missing_power_tips.py` 里的映射表同理）：
**卡面 0 处缺解释、buff 0 处缺解释**（「消耗」对 buff 侧排除）。


---

## 31. 2026-11-09 「法术伤害不享受活力」根因定位与修复

### 31.1 根因：`VigorPower` 的跟踪状态**从不清空**

原版 `VigorPower` 用一份私有状态只"认一次攻击"：

```csharp
private class Data { public AttackCommand? commandToModify; public int amountWhenAttackStarted; }

BeforeAttack(command):
    if (commandToModify != null) return;                  // ← ② 之后的攻击直接不跟踪
    ... commandToModify = command; amountWhenAttackStarted = Amount;
ModifyDamageAdditive(...):
    if (commandToModify != null && cardSource != null
        && cardSource != commandToModify.ModelSource) return 0;   // ← ③ 之后的攻击加 0
AfterAttack(command):
    if (command == commandToModify)
        ModifyAmount(-amountWhenAttackStarted);           // ← ① 只扣层数，**不清 commandToModify**
```

⇒ 只要**一次攻击结束时活力还有剩余层数**，`commandToModify` 就会一直指着上一张牌，
之后所有攻击都被 ②/③ 挡掉 ⇒ 「有活力层数，但伤害完全不加」。

### 31.2 为什么会"还有剩余层数"：纵火狂 × 燃烧之魂

- 「纵火狂」`PyromaniacPower` 在**每次燃烧落地**时给 4(6) 点活力；
- 「燃烧之魂」`BurningSoulPower` 在**每次攻击的每一段之后**追加伤害并施加燃烧
  ⇒ 活力是在**攻击命令执行过程中**被加上去的。

于是：攻击开始（跟踪 A，记下 4）→ 该段触发燃烧之魂 → 纵火狂 +4（层数 4→8）
→ `AfterAttack` 只扣 4（8→4）→ **层数没清零、`commandToModify` 仍是 A**
⇒ 之后每一张攻击牌（包括所有法术伤害牌）加算都是 0。
原版没有"攻击中给活力"的途径，所以这个坑在 vanilla 里不显形。

### 31.3 修法：`AfterAttack` 后清空"已完成的跟踪"

`src/Scripts/Patches/VigorTrackingPatch.cs`（Harmony Postfix）：

```csharp
if (tracked == command) { data.commandToModify = null; data.amountWhenAttackStarted = 0; }
```

- 通过反射读 `PowerModel._internalData` → `VigorPower.Data`；反射失败只记一条警告并放弃（不影响游戏）。
- `AfterAttack` 是 async，Postfix 在状态机首次挂起时跑；`-amountWhenAttackStarted` 在进 await **之前**
  已求值进实参，所以清空字段不会影响本次扣减。

### 31.4 临时探针（定位用，确认后删除）

三处各打一行 `[活力诊断]`：
- `BeforeAttack`：牌 / powered / 层数 / 跟踪中 ⇒ 本次会不会吃加成；
- `ModifyDamageAdditive`：牌 / 层数 / 实际加算值；
- `AfterAttack`：是否清空跟踪、剩余层数。

复现方式：身上有「纵火狂」+「燃烧之魂」，用任意攻击牌打一下（会追加燃烧），
然后看**下一张攻击牌**是否还能吃到活力；日志里应看到
`AfterAttack 已清空跟踪 ⇒ 下次攻击可以正常吃到活力`。

### 31.5 实测确认（2026-11-09 22:29 那场战斗的日志）

- `AfterAttack 已清空跟踪（剩余层数=12/36）` 出现 **7 次** ⇒ 原来的坑确实在同一场战斗里反复触发；
- `本次不会吃到加成` **0 次** ⇒ 修复后再没被旧跟踪状态挡住；
- 清空后的下一次攻击正常被跟踪，且「魔力爆发」（以太法术）拿到 `加算=24`。

⇒ 根因与修法均确认。定位用的 `[活力诊断]` 三处探针已删除，只保留修复逻辑
（`VigorTrackingPatch` 里写明反射失败的降级行为）。

### 31.6 以太（Aether）伤害牌改用"光辉"演出（2026-11-09）

原先「以太箭」「魔力爆发」用 `vfx/vfx_starry_impact`（紫色星光/烟雾），
用户要求改成"比较光辉、像光之力量"的效果。新增可复用素材：

| 素材 | 出处 | 观感 |
|---|---|---|
| `WizardVfx.GrandFinaleImpact(creature)` | 原版 `NGrandFinaleImpactVfx`（「终结技」） | 目标身上炸开**金色强光**，2s 自毁 |
| `WizardVfx.AdditiveFlash(VfxColor)` | 原版 `NAdditiveOverlayVfx`（`NHellraiserVfx` 的用法） | **整屏加法叠加闪光**（0.5 淡入 / 0.5 停留 / 0.5 淡出）；`Gold` 金光、`White` 白光 |
| `WizardVfx.GuidingStarSfx` | `event:/sfx/characters/regent/regent_guiding_star` | 清亮的"星光"音 |
| `WizardVfx.HyperbeamWindup` | `NHyperbeamVfx.hyperbeamAnticipationDuration` | 光束蓄力 0.5s（用于"先播演出再结算"） |

具体改动：
- **以太箭**：`Hyperbeam(self → target)` → `await Cmd.Wait(0.5)` → 命中 `GrandFinaleImpact` + 星光音；
- **魔力爆发**：`HorizontalLines(GoldTint, 1.2)` + `AdditiveFlash(Gold)` → `await Cmd.Wait(0.35)`
  → 每个敌人 `GrandFinaleImpact` + 星光音。

备选（若观感不合适，一行就能换）：
`vfx/vfx_sweeping_beam(+_impact)`（横向扫射光束，比 hyperbeam 更"铺开"）、
`vfx/vfx_cross_heal(_fullscreen)`（十字圣光）、`vfx/vfx_hyperbeam_impact`（纯亮爆点）、
`vfx/rare_glow_vfx`（金色光晕）、`vfx/whole_screen/horizontal_lines_vfx`（可任意染色的全屏光线）。

### 31.7 以太牌特效试装（2026-11-09 第二轮，用户指定素材）

用户要求"先移除全部特效，换成这几个看看"：

| 卡 | 演出 | 调用 |
|---|---|---|
| 以太箭 | 目标身上**十字圣光** `vfx/vfx_cross_heal` | `.WithHitFx("vfx/vfx_cross_heal")` |
| 以太箭 | **整屏圣光** `vfx/vfx_cross_heal_fullscreen` | `VfxCmd.PlayFullScreenInCombat(path, Owner.Creature)`（原版事件治疗全屏版 `PlayerFullscreenHealVfx` 用的就是它） |
| 魔力爆发 | **稀有卡金光** `vfx/rare_glow_vfx` | `.WithHitFx("vfx/rare_glow_vfx")`（原版 `NCardRareGlow` 的粒子场景） |

上一轮的光束 / 金色光爆 / 整屏加法闪光 / 星光音**全部移除**。
`WizardVfx` 里新加的那几个helper（`GrandFinaleImpact` / `AdditiveFlash` / `GuidingStarSfx` /
`HyperbeamWindup`）**保留备用**，目前没有卡在用。

⚠️ `vfx/rare_glow_vfx` 本是**卡牌稀有度光效**（`NCardRareGlow`，粒子节点按卡牌尺寸做），
作为战斗命中特效可能偏小/位置略偏 —— 这是"试装"，用户看效果后再定。

### 31.8 白+金星星冲击：**因 ExtResource id 被改而整场景加载失败**（2026-11-09 修复）

第一次生成的自制场景在游戏里**完全不显示**，日志只有一行：

```
[WARN] [Wizard] 演出：白+金星星冲击加载失败（res://Wizard/scenes/vfx/vfx_starry_impact_gold.tscn），回退到原版紫色
```

**根因**：生成脚本替换 `[ext_resource ...]` 时把 `id=` 也改掉了
（`id="2_l3th8"` → `id="sub_vfx_starry_impact_core"`、`id="1_8o3lp"` → `id="1_mat"`），
而节点里的 `instance=ExtResource("2_l3th8")` / `material = ExtResource("1_8o3lp")`
仍在引用**旧 id** ⇒ 场景解析失败 ⇒ `ResourceLoader.Load<PackedScene>` 返回 null
⇒ 走回退分支（紫色，而且回退是在伤害**之前**手动播的，时机也不好）。

**修法**：只替换 `path`（并去掉 `uid`），**原样保留 id**；脚本里加自检
"`ExtResource("x")` 引用集合 ⊆ `[ext_resource ... id=]` 定义集合"，四个组件 + 根场景全部通过。

**离线校验**（`Godot --headless` 直接 `ResourceLoader.load` 新场景）：
4 个 `.tscn` 全部 `CHECK OK`（在 mod 工程里 shader/贴图/C# 脚本当然找不到，
那些 ERROR 是脱离游戏本体运行的必然结果，不代表游戏内失败）。

### 31.9 「星光音」回归

回退紫色后连音效也没了（初版本身没有 sfx）。本次给两张卡补回命中音：

```csharp
.WithHitFx(null, WizardVfx.GuidingStarSfx)   // event:/sfx/characters/regent/regent_guiding_star
```

`null` vfx + 有 sfx ⇒ 引擎只在命中时播音、不再叠一个紫光（光效由我们手动播的白+金版负责）。


---

## 32. 2026-11-13 public-beta 大更新：兼容性评估

> 详细报告见 **`docs/BETA_2026-11-13_COMPAT.md`**（环境快照、变更规模、逐项证据、待验清单）。
> 本节只记"结论 + 踩到的坑"，方便以后同类升级复用流程。

### 32.1 一句话结论

破坏面很小：**1 个 `DynamicVar` 虚方法删除（影响 2 个自定义 Var）+ 1 个 `RelicFactory` 重载删除
+ 1 个特效资源移除**，均已修复；所有我们依赖的运行时钩子语义未变。

### 32.2 已修的三处 + 一处资源

| 类型 | 旧 | 新 | 修法 |
|---|---|---|---|
| 编译 | `DynamicVar.GetBaseValueForIConvertible()` 可重写 | **方法被删**，`IConvertible` 改取 `ShownValue => (int)PreviewValue` | 删掉 `IceArmorVar` / `HealingSpellHealVar` 里的重写（最终值本来就写在 `PreviewValue`） |
| 编译 | `RelicFactory.PullNextRelicFromFront(Player)` | **重载被删**，必须传 `Rng` | `PullNextRelicFromFront(player, Rng!)` |
| 资源 | `vfx/vfx_rock_shards` | **资源被删** | 改 `vfx/vfx_rock_shatter`（只用于建筑师攻击的观赏特效） |

### 32.3 反编译刷新流程（下次照做）

```powershell
dotnet tool install -g ilspycmd          # 若没有
ilspycmd -p -o reference/decompiled/game-new <game>/data_sts2_windows_x86_64/sts2.dll
# ⚠️ 先比对、后替换；旧树改名 game-2026-09-19 留档
```

**坑 1：ILSpy 版本不同会制造大量假变化**（`global::` 前缀、换行风格）。
比对前先归一化（去 `global::`、折叠空白），本次 2614 个"变化"里有 104 个是纯格式差异。

**坑 2：导出包里 `.png` 不存在**，只有 `.godot/imported/*.ctex` + `.png.import`。
用 pck 文件表校验资源引用时要对 `.png` 单独放行，否则全是假阴性。

**坑 3：`ValueProp` 新增了 `FromArrow = 0x20`** —— 我们的 `[CustomEnum]` 位由 BaseLib 在运行时
按"现有最大位"分配，会自动上移成 0x40/0x80/0x100；启动日志里
`KeyGenerator for enum ... ValueProp with starting value 64` 就是实证。
**永远不要硬编码 ValueProp 位值**（这条从 §20 起就写着，这次又救了一次）。

### 32.4 静态分析看不到、必须实机验的

1. FMOD 音效事件（`event:/sfx/...` 不在 pck 文件表里，删了只能靠听）；
2. 我们自制的**白+金星星冲击**场景在新版是否仍正常（依赖的 shader/贴图/scene 已静态校验存在）；
3. 旧存档能否继续（新版有 24 条存档迁移）；
4. 新版原版卡 `Amnesia`（状态牌）与我们「失忆」**英文名重复**（id 前缀不同、不会冲突），是否改名待定。

### 32.5 版本状态

本地构建已升到 **0.5.4**（beta 兼容构建，`dll 311B96E1`），**未上传工坊、未发 GitHub Release**。
工坊线上仍是 v0.5.3。


---

## 33. 2026-11-13 新卡「水银 / 永恒回响」开工前调研

> 详细报告：**`docs/RESEARCH_MERCURY_ETERNALECHO.md`**（含代码证据、原版参考、实现设计、待确认默认值）。

### 33.1 结论

三件事都可行：**局内附魔**、**两种生命周期**、**「即毁」作为引擎渲染词条**。

### 33.2 生命周期为什么能精确控制（核心机制）

- 战斗牌是卡组牌的**克隆**（`Player.PopulateCombatState` → `CombatState.CloneCard` → `card.DeckVersion = item`）；
- `CardModel.DeepCloneFields` 里 `Enchantment.ClonePreservingMutability()` ⇒ **每张战斗牌一份独立附魔实例**；
- `CardModel.ToSerializable` 会写 `Enchantment` ⇒ 对 **`DeckVersion`** 附魔 = 永久；对战斗克隆附魔 = 本场。

⇒ 水银只碰生成牌（`DeckVersion == null`）；永恒回响对"手牌 + `DeckVersion`"各附魔一份（永久），
临时牌只有手牌那份（本场）。

### 33.3 原版样板

| 需求 | 样板 |
|---|---|
| 迅速 Swift | `Models/Enchantments/Swift.cs`（`OnPlay` 抽 Amount 张；`AfterCardPlayed` 置 Disabled） |
| 复奏（重放 2） | `Models/Enchantments/Spiral.cs`：`EnchantPlayCount(original) => original + Times`；引擎 `playCount = GetEnchantedReplayCount() + 1` |
| 局外批量附魔 | `BlitzMerchant*`（新商人）/ `BeautifulBracelet` / `SpiralingWhirlpool` |
| 战斗中移除卡组牌 | `CardPileCmd.RemoveFromDeck(card, showPreview:false)`（`SwipePower` / `DeprecatedCard` 先例） |

### 33.4 「即毁」= BaseLib 自定义关键词（引擎渲染）

```csharp
[CustomEnum(null)]
[KeywordProperties(AutoKeywordPosition.After)]
public static CardKeyword Obliterate;
```

- BaseLib 在 `ModelDb.Init` 前分配位并注册；词条会自动进入卡面词条行；
- 本地化键 = **`WIZARD-OBLITERATE.title` / `.description`**（`card_keywords` 表，靠 BaseLib patch 的
  `GetLocKeyPrefix` 映射，**不是** `OBLITERATE.*`）；
- 行为需自己实现（引擎只内置 Exhaust/Ethereal）：`RemoveFromDeck(DeckVersion)`。

### 33.5 官方文案口径（避免再写错）

- 迅速（Swift）：`你第一次打出这张牌时，抽{Amount}张牌。` —— **设计稿卡面写的"迅捷"是笔误，用「迅速」**。
- 附魔描述风格：`这张牌获得[gold]重放[/gold][blue]N[/blue]。`
- 关键词风格：`消耗 / 在战斗结束前移除。`（title + description）


---

## 34. 2026-11-13 实装「水银 / 永恒回响」（+ 新附魔「复奏」+ 新关键词「即毁」）

> 调研报告：`docs/RESEARCH_MERCURY_ETERNALECHO.md`
> 卡牌数 75 → **77**；新增 1 个附魔、1 个引擎级关键词、2 张图标。

### 34.1 新增文件

| 文件 | 作用 |
|---|---|
| `Scripts/WizardKeywords.cs` | `[CustomEnum(null)] [KeywordProperties(AutoKeywordPosition.After)] CardKeyword Obliterate`（即毁） |
| `Scripts/Utils/CardObliteration.cs` | 即毁的**行为**：`CardPileCmd.RemoveFromDeck(playedCard.DeckVersion, showPreview:false)` |
| `Scripts/Enchantments/Reprise.cs` | `CustomEnchantmentModel`：`Times=2`，`EnchantPlayCount(original) => original + Times` |
| `Scripts/Cards/Mercury.cs` + `Scripts/Powers/MercuryPower.cs` | 每回合生成的前 N 张可附魔牌 → `Swift 2` |
| `Scripts/Cards/EternalEcho.cs` | 选 1 张手牌 → 复奏 2（手牌 + DeckVersion）；成功才即毁 |
| `images/enchantments/reprise.png` | 附魔图标（64×64，**透明底**，与官方附魔图标同规格） |
| `images/powers/mercury_power(_big).png` | 水银能力图标（深色圆底，程序绘制） |
| `localization/{zhs,eng}/enchantments.json`、`card_keywords.json` | **新表**：`WIZARD-REPRISE.*`、`WIZARD-OBLITERATE.*` |

### 34.2 关键实现口径（与调研一致）

- **水银**：`MercuryPower.AfterCardGeneratedForCombat` 只认自己生成的牌；`CanEnchant` 过滤
  （状态/诅咒/任务牌天然排除）；**不可附魔的生成牌不占名额**；每回合在
  `BeforeSideTurnStart(Player)` 清零；`Amount` = 每回合张数（多张相加，升级 +1）。
- **永恒回响**：手牌那份 + `picked.DeckVersion` 那份**各附魔一次** ——
  前者本场生效、后者永久（`CardModel.ToSerializable` 会把卡组牌的附魔写进存档）。
  临时牌（`DeckVersion == null`）只有手牌那份 ⇒ 仅本场。
- **边界**：手中无可附魔目标 ⇒ 正常打出、进 `PileType.None`（能力牌天然如此）、**不触发即毁**；
  只有真的附魔成功后才 `RemoveFromDeck`。
- **升级**：永恒回响 = `AddKeyword(CardKeyword.Retain)`（**不写进文案**，与「镜像」「燃烧之魂」一致）。
- **关键词本地化键**：`WIZARD-OBLITERATE.title/.description`（`card_keywords` 表）——
  BaseLib 用 `GetPrefix()+字段名大写` 拼键，**不是** `OBLITERATE.*`。
- 文案用「**迅速**」（原版 `SWIFT.title`），设计稿卡面写的"迅捷"是笔误（设计表格亦为"迅速"）。

### 34.3 本地化状态

`zhs` / `eng` 已写（cards +4、powers +3、enchantments +2、card_keywords +2）。
`zht` / `jpn` **未写**（职责边界）；这两张表在 zht/jpn 缺键 → 回退英文。
⚠️ **注意**：`enchantments.json` / `card_keywords.json` 是**本 mod 新增的两个表**，
以后加词条/附魔都要往这两个文件里写（别再只写 cards/powers）。

### 34.4 待实机验证

1. 水银：打一张后，每回合第一张生成牌是否带「迅速 2」图标与"第一次打出抽 2 张"；
   打两张是否前 2 张；生成**状态牌**时是否顺延不占名额。
2. 永恒回响：选牌界面（提示语用的是原版 `TO_ENCHANT`）、复奏是否真的**重放 2**（共打出 3 次）；
   卡组里的那张在**下一场战斗**是否仍有复奏。
3. 即毁：成功后卡组里这张牌**永久消失**；手中无目标时打出**不会**消失。
4. 关键词与附魔图标是否正常显示/悬停（`即毁` 应出现在描述之后，与「消耗」同位置）。
5. 存档往返：附魔过的卡组牌读档后是否保留复奏（避免 `SerializableEnchantment` 丢失）。

### 34.5 水银的两处小修（2026-11-13 用户反馈）

1. **卡面不挂自己能力的解释**：`Mercury.ExtraHoverTips` 去掉
   `HoverTipFactory.FromPower<MercuryPower>()`，只保留「迅速」附魔的解释
   （与「凝神 / 回忆」同一条"buff 不自我解释"的口径）。
2. **卡面文案按升级状态切换**（照「武装」`Armaments` 的写法）：

   | 语言 | 文案 |
   |---|---|
   | zhs | `你每回合生成的{IfUpgraded:show:前两张牌|第一张牌}获得附魔：[purple]迅速2[/purple]。` |
   | eng | `The {IfUpgraded:show:first 2 cards|first card} you create each turn {IfUpgraded:show:are|is} Enchanted with [purple]Swift 2[/purple].` |

   ⚠️ `{IfUpgraded:show:升级后|未升级}` 是 SmartFormat 的**平台条件**（本 mod 早已在用，见
   「暗黑神秘学」「启示」）；数值型则写作 `{IfUpgraded:show:X+1|X}`。
   改完后卡面不再出现 `{MercuryPower:diff()}`，但 `PowerVar<MercuryPower>` 仍保留
   （能力施加量与升级 +1 都靠它）。

### 34.6 附魔文案规范：对齐原版「华美手镯」（2026-11-13 用户要求）

原版 `BEAUTIFUL_BRACELET.eventDescription`（zhs）：
`为你[gold]牌组[/gold]中的随机[blue]{Cards}[/blue]张牌[gold]附魔[/gold]：[purple]迅捷{Swift}[/purple]。`

⇒ 规则（我们照抄）：

| 元素 | 写法 |
|---|---|
| 「附魔」二字 | `[gold]附魔[/gold]`（英文 `[gold]Enchant[/gold]` / `[gold]Enchanted[/gold]`） |
| 附魔名 | `[purple]迅速[/purple]` |
| 数字 | **引用变量**：卡写 `{Swift}`、能力写 `{Swift}`（= `MercuryPower.SwiftAmount`） |
| 中文名与数字之间 | **无空格**：`[purple]迅速{Swift}[/purple]` |

英文按原版英文遗物的排版（`[purple]Swift[/purple] [blue]{Swift}[/blue]`）——英文遗物本身是"紫名 + 空格 + 蓝数字"，
与中文的"紫名内嵌数字"不同；两种语言各按自己的官方排版对齐。

落地：
- `Mercury.CanonicalVars` 增加 `new DynamicVar("Swift", MercuryPower.SwiftAmount)`；
- `MercuryPower.CanonicalVars` 同样登记 `Swift`（buff 文案 `{Swift}` 才不会漏成字面量）；
- 副产物：`永恒回响` 的「附魔」也改成 `[gold]附魔[/gold]`；`复奏` 的描述沿用 `Spiral` 的
  `[gold]重放[/gold][blue]{Times}[/blue]` 排版（本来就是对的）。
- ⚠️ 教训：**卡面文案里出现的自定义变量必须在 `CanonicalVars` 里登记同名 `DynamicVar`**，
  否则会原样显示 `{Swift}`。

### 34.7 bug：永恒回响把附魔泄漏到卡组（2026-11-13 用户报告 → 已修）

**现象**：给"临时生成的「观火」"附魔复奏后，卡组里的「观火」也带上了复奏（违背"临时牌只在本场"）。

**存档证据**（`current_run.save` 的 `map_point_history[0]`）：
- 地图点 1：附魔记录 = FIREBALL（`floor_added_to_deck: 1`）→ 第一次「永恒回响」给了卡组里的火球 ✓ 正常；
- 地图点 4：附魔记录 = WATCH_FIRE（`floor_added_to_deck: 2`）→ 说明这一次 `CardCmd.Enchant`
  **作用在了一个已在 `PileType.Deck` 里的观火**上（只有 Deck 堆才会写 `cards_enchanted` 历史）；
- 同点卡牌奖励里的观火：`was_picked: false`、**没有 enchantment 字段** ⇒ 奖励牌本身没被附魔。

⇒ 结论：问题出在 `picked.DeckVersion` 这条"写回卡组"的分支 —— 某些生成路径会让**临时牌带着
`DeckVersion`**（或手牌来源难以分辨），于是写回了卡组原型。

**修法**（`EternalEcho.cs`）：判"临时牌"不再只看 `DeckVersion == null`，改为查**战斗历史**：
```csharp
bool generatedThisCombat = CombatManager.Instance.History.Entries
    .OfType<CardGeneratedEntry>()
    .Any(e => ReferenceEquals(e.Card, picked));
bool deckOrigin = !generatedThisCombat && picked.DeckVersion != null;
```
- 只要这张牌出现在本场战斗的 `CardGeneratedEntry` 里 ⇒ **一律按临时牌处理，绝不写回卡组**；
- 用 `ReferenceEquals` 判断，避免多张同名牌互相误判（与「结晶」同一套口径）；
- 加了诊断日志：`[永恒回响] 目标=… ｜本场生成=… ｜DeckVersion=… ｜写回卡组=…`；
- 若出现"临时牌带 DeckVersion"的引擎异常，额外打一条 `Warn` 便于追查。

### 34.8 两处补充（2026-11-13 用户要求）

1. **以太箭补上升级效果**：`OnUpgrade` → `DynamicVars.Damage.UpgradeValueBy(3m)`（**9 → 12**，
   与设计稿 `造成9（12）点以太伤害` 一致）。
   ⚠️ 之前的注释写"衍生牌不可升级"是**错的**：`CardRarity.Token` 只决定它不出现在奖励/商店/图鉴，
   局内仍可被升级类效果（如升级手牌的牌、随机升级遗物）升级，所以 `OnUpgrade` 不能留空。
   卡面用 `{Damage:diff()}`，升级后自动显示 12。

2. **永恒回响禁止局内生成**：加 `public override bool CanBeGeneratedInCombat => false;`
   （与「治疗术」「修行」同一口径）。该标记只影响 `CardFactory.FilterForCombat`
   （`CardFactory.cs:159-162`，被 `GetDistinctForCombat`/`GetForCombat` 调用），
   即把它从"战斗内随机生成 / 随机手牌 / 药水"的候选池里剔除；
   **卡牌奖励、商店、图鉴不受影响**。

---

## 35. 2026-11-13 发布 v0.5.4

> 版本号按用户指定用 **0.5.4**（此前本地调试版曾短暂标成 0.5.5，已改回）。

### 35.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.5.4`，`dependencies[BaseLib].min_version = **3.4.8**` |
| `Wizard.dll` | MD5 前 8 位 **`35A9B372`** |
| `Wizard.pck` | MD5 前 8 位 **`712B5C9D`** |
| `Wizard.json` | MD5 前 8 位 **`BF429831`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.5.4>（资产 `Wizard-v0.5.4.zip`，sha256 `7a410943…`） |
| 创意工坊 | item **3807136195**，更新时间 2026-11-13 13:31，file_size 147,229,767 B |
| 发布说明 | `docs/releases/v0.5.4.md` |

### 35.2 简介（workshop 描述）改动

- 卡牌数 **75 → 77**（中英各一处）；
- 「新增卡牌 / New cards」**追加**两张（该列表是**累积**的，沿用历史惯例，现共 11 条）：
  - 水银 / Mercury、永恒回响 / Eternal Echo；
- BaseLib 要求 **3.4.7 → 3.4.8**（中英各一处）——本版依赖 BaseLib 3.4.8 的 beta 分支补丁；
- `changeNote` → `v0.5.4 — …`（中英双语）；
- 字数 7,197 → **7,723 B**（上限 8000，**未超**，所以没有删「其他」里的旧条目）。
- 备份：`WizardWorkspace/workshop.json.v054`。

### 35.3 发布流程（复用的固定套路）

1. 改 `src/Wizard.json` 版本 → `build.ps1 -SkipAltArt -NoCommit` 部署；
2. 改 `WizardWorkspace/workshop.json`（描述 + changeNote）并备份；
3. 复制 dll/pck/json 到 `WizardWorkspace/content`；
4. **在 `D:\Downloads\ModUploader-win-x64` 目录下**执行 `ModUploader.exe upload -w .\WizardWorkspace`
   （⚠️ `-w` 路径相对 ModUploader 的工作目录，不是相对 workspace）；
5. 用 Steam Web API `ISteamRemoteStorage/GetPublishedFileDetails` 校验
   `time_updated / file_size / description`（页面 HTML 里的简介是 JS 动态加载的，直接 grep 抓不到）；
6. `gh release create v0.5.4 build/Wizard-v0.5.4.zip --notes-file docs/releases/v0.5.4.md`，
   再用 `gh release view --json assets --jq '.assets[].digest'` 与本地 sha256 对比。

### 35.4 本次发布实际带上的本地化更新（重要）

发布构建时工作区里**已有**本地化团队/用户的改动，因此 **v0.5.4 的 pck 已经包含它们**
（已逐项在 pck 字节里核对）：

| 文件 | 改动 | 是否在已发布 pck 里 |
|---|---|---|
| `zhs/powers.json` | 水银能力文案改为**紫色名 + 蓝色数字分开**：`[purple]迅速[/purple][blue]{Swift}[/blue]`（原版 `BEAUTIFUL_BRACELET.description` 的排版） | ✅ |
| `zht/cards.json`、`zht/powers.json` | 水银 / 永恒回响 / 水银能力 的繁中文本（`水銀`、`永恆回響`、`迅捷`…） | ✅ |
| `jpn/cards.json`、`jpn/powers.json` | 日文文本（`水銀`、`エターナルエコー`、`リプリーズ`…） | ✅ |
| `docs/local/*` | 本地化团队的术语表 / 进度 / 命名表 | （文档，不入 pck） |

⚠️ **注意**：`enchantments.json` / `card_keywords.json` 目前仍只有 `zhs` / `eng`，
所以繁中/日文下「复奏」「即毁」会**回退英文** —— 发布说明里已写明。

⚠️ **流程教训**：`git add -A` 会把工作区里**别人/用户正在改的本地化文件**一并提交。
以后发布提交前先 `git status` 确认，只 add 自己改的文件
（本次这些本地化改动确实属于 v0.5.4 的一部分，故保留在发布提交里，无需回滚）。

---

## 36. 2026-11-14 实装「节制 / 伟大法袍」

> 设计稿：`docs/design.md` 第 177 / 179 行。卡牌数 77 → **79**。

### 36.1 新增文件

| 文件 | 作用 |
|---|---|
| `Scripts/Powers/TemperancePower.cs` | 「节制」负面能力：本回合只能再打出 2 张牌（照抄原版 `EncorePower` 结构） |
| `Scripts/Cards/Temperance.cs` | 节制：抽 2(3) 张牌 + 施加「节制」；**已有则不施加**（不叠层、不刷新计数） |
| `Scripts/Powers/MagusRobePower.cs` | 伟大法袍：任何负面效果 → 按**给予的层数**给格挡（引擎钩子 + 燃烧事件双来源） |
| `Scripts/Cards/MagusRobe.cs` | 伟大法袍：1 费能力，升级给「固有」 |
| `images/powers/temperance_power(_big).png` | 天平图标（银+金，深色圆底，程序绘制） |
| `images/powers/magus_robe_power(_big).png` | 法袍剪影图标（紫色，深色圆底，程序绘制） |
| `reference/tools/make_temperance_magusrobe_icons.py` | 上述图标的生成脚本 |

### 36.2 「节制」的两处刻意差异（与「安可」不同，用户明确）

1. **不叠加、不刷新**：`Temperance.OnPlay` 先抽牌，再 `HasPower<TemperancePower>()` 判断；
   已有 ⇒ **完全不施加** ⇒ `Amount` 不变、`NumberOfCardsPlayedSinceApplied` 不重置。
   ⇒ 打完节制后**真的只能再打 2 张牌**。
2. **它是负面效果**（`PowerType.Debuff`）⇒ 可被「高温消毒」清掉，这是设计留的出口。

实现要点（照抄 `EncorePower`）：
- `PowerStackType.Counter`，`DisplayAmount = 剩余张数`；
- `ShouldPlay` 返回 false ⇒ `Hook.ShouldPlay` 会拦下**任何**牌（`CardCmd.Play:63` / `CardModel:1908`）；
- `cardsBeingPlayed` 记录"打出途中"的牌，重放不会错位；
- `AfterSideTurnEnd` 移除自己；
- ⚠️ `CanonicalVars` 里 `PlaysRemaining` 默认值必须是 **2**（不是 0），否则卡面悬停会显示"只能再打出 0 张牌"。

### 36.3 「伟大法袍」的计数口径

| 来源 | 覆盖 | 说明 |
|---|---|---|
| `AfterPowerAmountChanged` | 除燃烧以外的**所有**负面（易伤/虚弱/寒冷/麻痹/电流外溢，含其它 mod） | 判定照抄「铅咒板」：施加者=自己、目标=敌人、`IsVisible`、`GetTypeForAmount(amount)==Debuff`、排除 `ITemporaryPower`；燃烧在此**跳过** |
| `WizardEvents.BurnApplied` | **燃烧**（按**请求层数**） | 燃烧"取高值"，低层施加层数不变 ⇒ 引擎钩子不发；事件带 `landed`（被人工制品抵消=false） |

- **无触发上限**：每次施加都触发；两张法袍 ⇒ 每层 2 点格挡（`PerStackBlock = max(1, Amount)`）。
- 格挡走 `CreatureCmd.GainBlock(..., ValueProp.Unpowered, null)`，不受力量/敏捷影响。
- 订阅生命周期照抄「纵火狂」：`AfterApplied` 订阅、`AfterRemoved` + `AfterCombatEnd` 都退订。

### 36.4 本地化

`zhs` / `eng` 已写（cards +4、powers +6）。`zht` / `jpn` **未写**（职责边界，回退英文）。

### 36.5 待实机验证

1. 节制：打出后是否只能再打 2 张；第 2 张节制**不叠层、不刷新**；回合结束自动消失；
   被「高温消毒」清掉后恢复出牌；升级只变抽牌数（2→3）。
2. 伟大法袍：给高层燃烧的敌人再上低层燃烧**照样**给格挡且数值=给予层数；
   一次给多种负面（如「禁书目录」）是否多次触发；人工制品抵消时**不**给格挡；
   两张法袍是否每层 2 格挡；升级后是否固有。

### 36.6 卡面不挂「与自己同名」的能力悬停（2026-11-14 用户要求）

老问题、统一口径：**卡面悬停里不需要解释与卡名同名的能力**（那属于"buff 不自我解释"）。
本次去掉两处：

| 卡 | 去掉的悬停 |
|---|---|
| 节制 `Temperance` | `HoverTipFactory.FromPower<TemperancePower>()` |
| 伟大法袍 `MagusRobe` | `HoverTipFactory.FromPower<MagusRobePower>()` |

两张牌的 `ExtraHoverTips` 现在为空（直接删掉了 override），
效果说明由**卡面文案**与**能力图标自身的悬停**承担。
注：同名牌但**不同名**的能力仍要挂（例：某卡给自己挂的是别名的能力）。

---

## 37. 2026-11-14 发布 v0.5.5

### 37.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.5.5`（BaseLib `min_version` 仍为 3.4.8） |
| `Wizard.dll` | MD5 前 8 位 **`85773EF2`**（317,952 B） |
| `Wizard.pck` | MD5 前 8 位 **`55FD3108`**（149,632,644 B） |
| `Wizard.json` | MD5 前 8 位 **`EA35DAF5`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.5.5>，资产 `Wizard-v0.5.5.zip`（sha256 `9a0e33c1…`） |
| 创意工坊 | item 3807136195，更新于 2026-11-14 23:38，file_size 149,951,047 B |
| 发布说明 | `docs/releases/v0.5.5.md` |

### 37.2 简介改动（7,723 → **7,937 B** / 8000）

- 卡牌数 **77 → 79**（中英各一处）；
- 「新增卡牌 / New cards」追加两张（累积列表现共 **15** 条）：
  - 节制 / Temperance、伟大法袍 / Magus Robe；
- `changeNote` → `v0.5.5 — New cards: Temperance, Magus Robe.`（中英）；
- **超限后删掉的旧条目**（「其他」段，中英成对删除，共 3 组）：
  1. `Added an event: Level Secret` / `新增事件「秘仪之间」。`
  2. `Replaced the card art for Mirror.` / `更换了卡牌「镜像」的卡图。`
  3. `Adjusted the visual effects of some cards.` / `修改了部分卡牌演出效果。`
  —— 保留了"火山贤者/火山巨兽"与"繁中/日文本地化"这两条信息量更高的。
- 备份：`WizardWorkspace/workshop.json.v055`。

### 37.3 流程备注

- Steam Web API 校验偶尔会 `unexpected EOF`，需要**重试**（本次第 2 次才拿到数据）；
  判定标准依旧是 `file_size` 与三件套字节数之和一致、`description` 里出现新文案。
- 发布提交只 add 自己的文件（`docs/CONTEXT.md`、`docs/releases/v0.5.5.md`、`src/Wizard.json`），
  用户的 `docs/design.md` 保持未提交。

### 36.7 伟大法袍补挂「格挡」悬停（2026-11-15 用户指出）

**规矩（再次确认，项目统一口径）**：
1. 卡面文案里**出现**的词条/关键词，**都要**挂悬停解释；
2. ~~唯一例外是「消耗」~~ —— **该例外自 2026-11-13 更新起作废**：
   原版「无惧疼痛」`FeelNoPain` 现在也挂 `HoverTipFactory.FromKeyword(CardKeyword.Exhaust)` 了，
   所以「消耗」也照常解释（本 mod「回忆」「凝神」**早已挂**，见 2026-11-09 提交 `0d3ec6e`）；
3. **不挂与卡名同名的能力**（buff 不自我解释）。

**这次漏的**：`MagusRobe` 文案提到[gold]格挡[/gold]，但它自己**不获得格挡**（是能力触发给格挡），
所以引擎的 `GainsBlock` 自动补悬停不会生效 ⇒ 必须像「铅咒板」那样手动挂。

修法：
```csharp
protected override IEnumerable<IHoverTip> ExtraHoverTips =>
[
    HoverTipFactory.Static(StaticHoverTip.Block),
];
```

> 悬停文本走原版 `static_hover_tips` 表，**四种语言自动跟随**（不必按语言分别处理）；
> 已核对四语言卡面文案都含「格挡/Block/ブロック」。
>
> 排查提醒：`GainsBlock` 只会给"真的获得格挡"的卡自动补 Block 悬停；
> **只在文案里提到格挡、但自身不获得**的卡（遗物、能力卡）必须手动挂。

### 36.8 悬停覆盖全量审计（2026-11-15，运行期实测）

起因：用户指出「消耗不解释」的旧规范已随 2026-11-13 更新作废（原版「无惧疼痛」现在会解释消耗）。

**做法**：临时在 `ModelDb.Init` 后加一个诊断（已删除），把**全部 79 张卡**的
`CardModel.HoverTips` 真实列表打到日志，再与四语言文案里提到的关键词逐一比对。
证据留档：`reference/archive/hover-dump-2026-11-15.txt`（gitignore，仅本地）。

**结果：27 张"文案里提到关键词"的卡，全部已挂对应悬停，零缺口。**

| 关键词 | 涉及卡数 | 状态 |
|---|---|---|
| 消耗 Exhaust | 10（回忆、凝神、暗黑神秘学、占卜、尾注、顿悟、勿忘我、心流、思索、净罪、真理派对） | ✅ 全挂 |
| 格挡 Block | 14（含伟大法袍） | ✅ 全挂 |
| 保留 Retain | 2（书签、速读） | ✅ 全挂 |
| 虚无 Ethereal | 1（泛灵论） | ✅ 全挂 |
| 固有 Innate | 0 提到 | — |

实测样例（日志原文）：
```
[HOVER诊断] Recollection(回忆) 共 1 条：card_keywords.EXHAUST.title|消耗
[HOVER诊断] Concentrate(凝神) 共 2 条：POWER.WIZARD-SPELL_POWER_POWER|法术增益 ;; card_keywords.EXHAUST.title|消耗
[HOVER诊断] MagusRobe(伟大法袍) 共 1 条：static_hover_tips.BLOCK.title|格挡
[HOVER诊断] Temperance(节制) 共 0 条：      ← 文案里没有关键词，符合预期
```

**结论**：不需要再改代码；本次只更新了规矩文档与注释。
以后要复查可以用同样办法：临时挂 `ModelDb.Init` Postfix 打印 `card.HoverTips.Select(t => t.Id)`。

---

## 38. 2026-11-15「启示」改为「生成后获得 1 费」

> 设计稿：`design.md:149`。
> ⚠️ **本版是改稿**：最初的方案是"那张牌本回合耗能 -1"（照抄原版「教皇」`TheHierophant`
> 的 `EnergyCost.AddThisTurnOrUntilPlayed(-1)`），因为卡面文案太长，用户改为直接给费。

### 38.1 实现

```csharp
if (offered != null)
{
    ...三选一...
    if (chosen != null)
        await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);  // 先生成
}

await PlayerCmd.GainEnergy(EnergyGain, Owner);   // 最后加费（总是执行）
```

- 用 `PlayerCmd.GainEnergy`（与本 mod「速读」「迷思」一致），**不再动机卡牌的耗能**；
- 口径：**只要这张牌被打出就获得 1 费** —— 三选一点「跳过」也照给
  （用户 2026-11-15 修正：上一版写成"只有生成成功才给"，与期望不符）；
- 先结算生成、最后加费，保证"先得牌再得费"的顺序；
- 设计固定 1 费，升级不改变（升级仍然只影响"备选牌是升级过的"）。

### 38.2 文案

`zhs` / `eng` 已改（`zht` / `jpn` 属本地化团队，未动）：

| 语言 | 文案 |
|---|---|
| zhs | 从3张随机{IfUpgraded:show:[gold]升级过的[/gold]\|}其他颜色的技能牌中选择1张加入你的[gold]手牌[/gold]。\n获得{energyPrefix:energyIcons(1)}。 |
| eng | Choose 1 of 3 random{IfUpgraded:show: [gold]upgraded[/gold]\|} Skill cards of other colors to add into your [gold]Hand[/gold].\nGain {energyPrefix:energyIcons(1)}. |

> 能量表记用本 mod 惯例 `{energyPrefix:energyIcons(1)}`（与「速读」同款图标化写法），
> 句间用 `\n` 断行（与「速读」「迷思」一致）。

---

## 39. 2026-11-15 发布 v0.5.6

> 只含一项平衡性改动：**「启示」现在额外获得 1 费**（三选一点跳过也照给）。

### 39.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.5.6`（BaseLib `min_version` 仍为 3.4.8） |
| `Wizard.dll` | MD5 前 8 位 **`BAC8CAF6`**（317,952 B） |
| `Wizard.pck` | MD5 前 8 位 **`D40B0CB6`**（149,635,588 B） |
| `Wizard.json` | MD5 前 8 位 **`8B57E3AB`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.5.6>，`Wizard-v0.5.6.zip`（sha256 `f9d9fe99…`） |
| 创意工坊 | item 3807136195，更新于 2026-11-15 23:39，file_size 149,953,991 B |
| 发布说明 | `docs/releases/v0.5.6.md` |

### 39.2 简介改动（7,937 → **7,994 B** / 8000，只剩 6 B 余量）

用户要求：**只把「启示」的改动放进「平衡性调整」一节，其他不改**。

⇒ 两条极简写法（预算只有 63 B，长句式放不下）：

| 语言 | 新增行 | 字节 |
|---|---|---|
| eng | `[*]Inspiration gains 1 Energy.` | 30 |
| zhs | `[*]启示：获得1费。` | 25 |

⚠️ **下次再想往简介里加东西，必须先腾地方**（余量 6 B）：
删「其他」段旧条目（如「火山贤者/火山巨兽」那对 ≈149 B），
或者把早期冗长的「平衡性调整」条目改短。

- `changeNote` → `v0.5.6 — Inspiration now grants 1 Energy.`（中英）
- 备份：`WizardWorkspace/workshop.json.v056`

---

## 40. 2026-11-17 实装「未知海洋」事件四件套

> design.md：事件「未知海洋 / OceanUnknown」+ 遗物「水蓝之心 / AquaHeart」
> + 诅咒「梦魇 / Nightmare」+ 附魔「不朽 / Immortal」。
> 内容量：卡牌 79 → **80**；遗物 9 → **10**；附魔 2 → **3**；事件 3 → **4**。

### 40.1 四个新文件

| 文件 | 内容 |
|---|---|
| `Scripts/Events/OceanUnknown.cs` | 事件：第三阶段 + 卡组里至少有 1 张可附魔「不朽」的牌 |
| `Scripts/Relics/AquaHeart.cs` | 遗物：每打出一张**带附魔**的牌 → 对所有敌人造成 3 点伤害 |
| `Scripts/Cards/Nightmare.cs` | 诅咒：不可打出；**抽到它时**把一张复制品塞回抽牌堆 |
| `Scripts/Enchantments/Immortal.cs` | 附魔：去「消耗」「即毁」词条；**能力牌打出后进弃牌堆** |
| `Scripts/Utils/CardObliteration.cs` | 改：即毁执行前再判一次词条（词条被「不朽」去掉后不再移除卡组牌） |

### 40.2 各件的实现要点（原版参考）

| 需求 | 原版参考 | 关键 API |
|---|---|---|
| 事件给遗物 / 加诅咒 / 选牌附魔 | `GraveOfTheForgotten`（坟冢） | `RelicCmd.Obtain<T>(Owner)`、`CardPileCmd.AddCurseToDeck<T>(Owner)`、`CardSelectCmd.FromDeckForEnchantment(...)`、`CardCmd.Enchant<T>(card, 1m)` |
| 抽到某张牌时触发 | `Void`（诅咒） | `AfterCardDrawn(ctx, card, fromHandDraw)` + `card == this` 过滤 |
| 把复制品加入牌堆 | `Anger`（愤怒） | `CreateClone()` + `CardPileCmd.AddGeneratedCardToCombat(clone, PileType.Draw, Owner)` |
| 去掉「消耗」词条 | `SoulsPower`（灵魂之力） | `CanEnchant` 用 `GetKeywordsWithSources(KeywordSources.Local)`；`OnEnchant` → `CardCmd.RemoveKeyword` |
| **能力牌打出后不消失** | 无现成参考（独立调查） | `AbstractModel.ModifyCardPlayResultLocation`：把 `PileType.None` 改成 `PileType.Discard` |

关于最后一条：引擎给能力牌的落点写死在
`CardModel.GetResultLocationForCardPlay()`（`Type == Power ⇒ PileType.None`），
但官方留了钩子 `Hook.ModifyCardPlayResultLocation`（`CardModel.cs:2044` 调用，汇总
`AbstractModel.ModifyCardPlayResultLocation`）；`EnchantmentModel.ShouldReceiveCombatHooks`
会跟着自己那张牌走 ⇒ **附魔自己就能改落点**，不需要 Harmony。
`CardLocation` 是 `record struct`，直接改 `location.pileType` 再返回（原版 `CorruptionPower` 同款）。

**「不朽」去词条能跨存档**：读档时 `CardModel.FromSerializable` 会调
`Enchantment.ModifyCard()` → `OnEnchant()`，所以 `RemoveKeyword` 会在读档后重跑。

### 40.3 ⚠️ 踩坑：BaseLib 强制要求 `[Pool]`（曾导致启动失败）

第一版给 `AquaHeart` **没有**加 `[Pool]`（想照抄原版事件遗物 `ForgottenSoul` 的"无池"写法），
结果游戏直接**启动失败**：

```
System.Exception: Model Wizard.Scripts.Relics.AquaHeart
    must be marked with a PoolAttribute to determine which pool to add it to.
```

原因：BaseLib 的 `CustomContentDictionary.AddModel` 对**每个自定义模型**都强制读取
`PoolAttribute`，缺失即抛异常、中断模型注册。
⇒ **原版可以无池，BaseLib 自定义模型不行**。
修法：挂 `[Pool(typeof(WizardRelicPool))]`；因为稀有度是 `RelicRarity.Event`，
而随机遗物只掷 `Common/Uncommon/Rare`（`RelicFactory.RollRarity`）与 `Shop`（`RelicGrabBag`），
**Event 永远不会被掷到**，所以不会污染随机遗物。

### 40.4 素材

- `images/enchantments/immortal.png`（64×64 透明底，金无限环 + 蓝宝石，程序绘制）
- 遗物图集：`relic_atlas.png` / `relic_outline_atlas.png` **765×85 → 850×85**（第 10 格），
  新增 `relic_atlas.sprites/aqua_heart.tres` / `aqua_heart_outline.tres`（`Rect2(765, 0, 85, 85)`）
- 卡图 `Nightmare.png`、遗物图 `aqua_heart.png`/`_outline.png`、事件立绘 `OceanUnknown.png` 均为用户提供
- 生成脚本：`reference/tools/make_ocean_unknown_assets.py`（gitignore）

### 40.5 本地化

`zhs` / `eng` 已写（cards +2、relics +3、enchantments +2、events +8）。
事件文案按 design 的颜色规范上色（蓝海洋/紫暗夜/红天空/金助眠…，抖动用 `[sine]`）。
`zht` / `jpn` 未写（本地化团队）。

### 40.6 启动自检

✅ 12/12 补丁、0 异常、模型注册通过（修掉 Pool 之后）。
日志里只剩通用的 `Asset not cached: ...` 警告 —— 与**原版资源**（`scenes/cards/card.tscn`、
`images/enchantments/glam.png` 等共 29 条）同类，属正常预热提示。

### 40.7 待实机验证

1. **事件**：第三阶段能否刷到；卡组没有合法目标时**不出现**；两个选项与后续文案、
   颜色/抖动效果是否正确。
2. **不朽**：合法目标（带消耗 / 带即毁 / 能力牌）；附魔后词条消失；
   **能力牌打出后进弃牌堆**（可再次打出）；带「消耗」的牌不再消耗；
   「永恒回响」被附魔后**不再从卡组移除**；**存档→读档**后词条仍然是去掉的。
3. **梦魇**：抽到时塞一张复制品进抽牌堆（复制品再抽到会继续增殖）；不可打出。
4. **水蓝之心**：打出带附魔的牌时对全体造成 3 点（不受力量影响）；无附魔的牌不触发；
   图集图标显示正常。

### 40.8「梦魇」三处修正（2026-11-17 用户要求）

1. **加「永恒」词条**（原版 `CardKeyword.Eternal`，引擎渲染）：
   `CardModel.IsRemovable => !Keywords.Contains(Eternal)` ⇒ 牌组里无法被移除/变化。
   词条文案由引擎自动生成（`card_keywords.ETERNAL`：无法从你的牌组中移除或变化），不写进 description。
2. **加牌演出 + 抽牌堆计数即时刷新**（照抄「愤怒」`Anger` / 「超频」`Overclock`）：
   ```csharp
   CardPileAddResult r = await CardPileCmd.AddGeneratedCardToCombat(
       copy, PileType.Draw, Owner, CardPilePosition.Random);
   CardCmd.PreviewCardPileAdd(r);      // 飞牌动画 + 计数立刻更新
   ```
3. **⚠️ 抽牌堆为空时"先等系统洗牌，再补复制品"**（修一次抽 5 张出 5 张梦魇的连锁）：

   **原因**：`CardPileCmd.DrawInternal` 的循环是
   `ShuffleIfNecessary → 取牌堆顶 → 进手牌 → Hook.AfterCardDrawn`。
   在 `AfterCardDrawn` 里往**空**抽牌堆塞牌，塞进去的就是下一次循环的牌堆顶 ⇒ 必被立刻抽到。

   **修法**：抽到梦魇时若抽牌堆已空 ⇒ `_pendingCopies++` **挂起**，这次不塞牌；
   `CardPileCmd.Shuffle` 在**最后**才发 `Hook.AfterShuffle(choiceContext, shuffler)`
   （洗牌完成、牌已进牌堆之后）——我们在 `AfterShuffle` 里补进去，
   于是复制品落在**随机位置**（`CardPilePosition.Random`），不会被立刻抽到，
   之后照常继续后续抽牌。若本次再没有洗牌，就挂到下一次洗牌（字面意义的"等系统洗牌"）。
   `flush` 前先把 `_pendingCopies` 清零（`CreateClone()` 是 `MemberwiseClone`，会把该字段复制给复制品）。

   日志：`[梦魇] 抽牌堆为空，复制品挂起…` / `[梦魇] 系统洗牌完成，补上挂起的复制品…`。

### 40.9「梦魇」改稿：复制品改为进**弃牌堆**（2026-11-18 用户要求）

原因：进抽牌堆即使加了"抽牌堆为空时等系统洗牌再补"的特判，实战里仍会大量复制
（抽牌堆非空时塞进去的牌很快被同回合后续抽牌抽到）。

改动：
- `Nightmare.AfterCardDrawn`：复制品改为 `PileType.Discard`（原版「愤怒」`Anger` 同款），
  仍用 `CardCmd.PreviewCardPileAdd(result)` 做飞牌演出 + 弃牌堆计数即时刷新。
- **删掉**了 `_pendingCopies` 挂起机制与 `AfterShuffle` 补牌逻辑 —— 进弃牌堆天然不会连锁：
  复制品只能等下一次 `CardPileCmd.Shuffle`（洗牌把弃牌堆并进抽牌堆并打乱）或洗牌效果才回抽牌堆。
- 词条不变：`Unplayable` + `Eternal`。
- 文案（zhs/eng）：抽牌堆 → 弃牌堆。

---

## 41. 2026-11-18 发布 v0.5.7

> 本版内容：新事件「未知海洋」+ 遗物「水蓝之心」+ 诅咒「梦魇」+ 附魔「不朽」。

### 41.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.5.7`（BaseLib `min_version` 仍为 3.4.8） |
| `Wizard.dll` | MD5 前 8 位 **`A6C56D02`**（325,120 B） |
| `Wizard.pck` | MD5 前 8 位 **`2DB74423`**（158,503,876 B） |
| `Wizard.json` | MD5 前 8 位 **`7BF4EB09`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.5.7>，`Wizard-v0.5.7.zip`（sha256 `a6f28cad…`） |
| 创意工坊 | item 3807136195，更新于 2026-11-18 00:28，file_size 158,829,447 B |
| 发布说明 | `docs/releases/v0.5.7.md` |

### 41.2 简介改动（7,994 → **7,909 B** / 8000，余量 91 B）

按用户要求三件事：

1. **事件计数 3 → 4**（中英各一处：`4 special events` / `4 个特殊事件`）；
2. **「其他」整节重写**：删掉全部旧条目（火山贤者/火山巨兽、繁中/日本文案），只留一条：
   - eng `[*]Added a new event: Unknown Sea, along with its relic Aqua Heart and curse Nightmare.`
   - zhs `[*]新增事件「未知海洋」。另有相关遗物「水蓝之心」和诅咒牌「梦魇」。`
3. **「平衡性调整」里「启示」补完整**（不再是一句话）：
   - eng `[*]Inspiration - 0 - Uncommon - Skill Choose 1 of 3 random Skill cards of other colors to add to your Hand, then gain 1 Energy (even if you skip the choice).`
   - zhs `[*]启示 - 0 - 罕见 - 技能 从3张随机其他颜色的技能牌中选择1张加入你的手牌，然后获得1费（点跳过也照给）。`

**超字数处理**（按用户指示"从新增卡牌旧文本开始删"）：
删掉了**最旧的一条**（`The Fourth Element` / `第四元素`，128+132 B），
其余 12 条新增卡牌保留。删 1 条刚好压到 7,909 B。

- `changeNote` → `v0.5.7 — 新增事件「未知海洋」（及相关遗物与诅咒牌）。`（中英）
- 备份：`WizardWorkspace/workshop.json.v057`

### 41.3 内容量（简介里同步过）

卡牌 **79 → 80**（梦魇）、遗物 **9 → 10**（水蓝之心）、事件 **3 → 4**（未知海洋）；
附魔 3 个（复奏 / 不朽 + 原版迅速），能力数量不变（32）。

---

## 42. 2026-11-18「顿悟」加强（设计稿 208 行）

| 项 | 旧 | 新 |
|---|---|---|
| 选择手牌消耗 | 2 张 | **1 张**（`ExhaustCount` 2 → 1，固定不随升级变化） |
| 从抽牌堆取牌 | 1（2）张 | **2（3）张**（`CardsVar(1)` → `CardsVar(2)`，升级 +1 不变） |

改动位置：
- `Epiphany.ExhaustCount` = 1；`CanonicalVars` 的 `CardsVar(2)`；`OnUpgrade` 仍 `UpgradeValueBy(1m)`。
- 文案（zhs/eng）「选2张牌消耗 / Exhaust 2 cards」→「选1张牌 / Exhaust 1 card」（抽牌数仍用 `{Cards:diff()}` 自动跟随 2/3）。
- 类注释里的旧数值一并更新。

⚠️ `zht` / `jpn` 的「顿悟」文案仍是旧值（2 张），属本地化团队范围，未动。

---

## 43. 2026-11-18 发布 v0.5.8

> 只含一项平衡性改动：「顿悟」加强（消耗 2→1；抽牌堆取牌 1(2)→2(3)）。

### 43.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.5.8`（BaseLib `min_version` 仍为 3.4.8） |
| `Wizard.dll` | MD5 前 8 位 **`FEEDD2F8`**（325,120 B） |
| `Wizard.pck` | MD5 前 8 位 **`7A8964EF`**（158,504,164 B） |
| `Wizard.json` | MD5 前 8 位 **`CFFC6FDB`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.5.8>，`Wizard-v0.5.8.zip` |
| 创意工坊 | item 3807136195，更新于 2026-11-18 13:22，file_size 158,829,735 B |
| 发布说明 | `docs/releases/v0.5.8.md` |

### 43.2 简介（7,909 → **7,863 B**，余量 137 B）

- 「平衡性调整」新增两条：
  - eng `[*]Epiphany - 0 - Skill Exhaust 1 card instead of 2. Take 2(3) cards from your Draw Pile into your Hand instead of 1(2).`
  - zhs `[*]顿悟 - 0 - 技能 选择手牌消耗 2 张 → 1 张；从抽牌堆取牌 1（2）张 → 2（3）张。`
- 超限后按指示从「新增卡牌」删掉**最旧的一条**（`Mana Burst` / `魔力爆发`），其余保留。
- `changeNote` → `v0.5.8 — 「顿悟」加强…`（中英）
- 备份 `WizardWorkspace/workshop.json.v058`

> ⚠️ 简介余量只剩 137 B；下一次再往「平衡性调整」加条目时，
> 需要继续从「新增卡牌」删旧条目（目前剩 10 条）。

---

## 44. 2026-11-20 修「魔力凝聚」格挡吃了敏捷/脆弱

### 44.1 规范

**能力给予的格挡只由层数决定**，不吃「敏捷」加成、也不被「脆弱」削减。
原版参考：
- 无惧疼痛 `FeelNoPainPower`：`CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null)`
- 创世之柱 `PillarOfCreationPower`：同上

引擎判定：`ValuePropExtensions.IsPoweredCardOrMonsterMoveBlock()`
= `props.HasFlag(Move) && !props.HasFlag(Unpowered)`，
`DexterityPower` / `FrailPower` / `FastenPower` / `StretchPower` /
`MultiplayerScalingModel` 都在**为真时**才改格挡值。
⇒ 只传 `ValueProp.Unpowered`（不带 `Move`）即为固定值。

### 44.2 修复

`ManaCondensePower.BeforeSideTurnEndEarly` 里原先误用 `ValueProp.Move`
（= 视为"牌/攻击来源"）⇒ 敏捷加成与脆弱削减都会生效。
改为 `ValueProp.Unpowered`（2026-11-20）。

### 44.3 全量审计结果（能力 / 遗物）

| 来源 | 格挡属性 | 结论 |
|---|---|---|
| 魔力凝聚 `ManaCondensePower` | `Move` → **`Unpowered`** | ✅ 已修 |
| 伟大法袍 `MagusRobePower` | `Unpowered` | ✅ 本来就正确 |
| 铅咒板 `CurseTablet`（遗物） | `BlockVar(4m, Unpowered)` | ✅ 正确 |
| 其余 `GainBlock` 调用 | 都在**卡牌**里（`DynamicVars.Block` + `cardPlay`） | ✅ 卡牌格挡本就该吃敏捷/脆弱 |

> 注：`BurningSoulPower` / `BurnPower` / `CurrentOverflowPower` 里的 `Unpowered` 是**伤害**属性，与格挡无关。

---

## 45. 2026-11-22 实装「嬗变 / Transmutation」（替换原版"变化"）

> design.md 第 18~20 行。使用嬗变的卡：**幻化** `Transmogrify`、**泛灵论** `Animism`、**创生** `Quickening`。

### 45.1 实现方式

新增 `Scripts/Utils/Transmutation.cs`：
- **只重写"选谁"这一步**：自己挑好替代牌 → `new CardTransformation(original, replacement)`（指定替代，
  绕开原版 `CardFactory.GetFilteredTransformationOptions` 的稀有度规则）→ 交给 **`CardCmd.Transform(...)`**。
  落位顺序、`CardsTransformed` 历史、翻牌演出、牌组场景的 `ModifyCardBeingAddedToDeck` 全部沿用原版。
- **算作"生成"**：变换完成后再补 `CombatManager.Instance.History.CardGenerated(...)` +
  `Hook.AfterCardGeneratedForCombat(...)`（原版变化不发这两件事；「催化」「孔雀之尾」「结晶」会响应）。
- 升级 / 附魔不保留（与原版一致，替代牌是卡池原型新建的牌）。
- `CanTransmute(card) => card.IsTransformable`（`Eternal` 牌不可移除 ⇒ 不可嬗变）。

### 45.2 候选规则（含用户 2026-11-22 口头补充）

| 本源 | 候选卡池 | 稀有度 |
|---|---|---|
| 普通 / **基础(Basic)** | 本源自己的卡池（同颜色） | 普通 / 罕见 / 稀有 |
| 罕见 | 同上 | 罕见 / 稀有 |
| 稀有 | 同上 | 稀有 |
| **先古** | **无色** | **稀有**（design 特别要求） |
| 事件 / 衍生 | **无色** | 普通 / 罕见 / 稀有（原版口径） |
| **状态 / 诅咒** | 全部颜色（红/绿/蓝/橙/紫/**愚者**/无色/**巫师**）+ 事件牌 + 衍生牌 | 任意，但**排除 基础 & 先古** |

状态/诅咒额外过滤（"一定为正面牌、一定可打出"）：
`Type ∈ {Attack, Skill, Power}`、`Rarity ∉ {Basic, Ancient}`、无 `Unplayable`、
`CanBeGeneratedInCombat`、`IsAllowedInRun`、`Id != 本源`。
⇒ 懒惰/衰朽/瓦解/心灵腐化这类（状态/诅咒）自然出局；
**基础牌与先古牌按用户要求一律排除**（"这两种牌不应该在任何时候被生成"）。

> 局外收益牌（原版王国资产/贪婪之手/狂宴/狩猎，本 mod 修行/治疗术/永恒回响）都有
> `CanBeGeneratedInCombat => false`，所以被 `CanBeGeneratedInCombat` 一并排除。

### 45.3 文案与悬停

- 三张卡文案：变化 → **嬗变**（eng `Transform` → `Transmute`）。
- 新增两张文案表（zhs/eng）：
  - `static_hover_tips.json`：`WIZARD-TRANSMUTATION.title/.description`
    —— **不用**原版 `StaticHoverTip.Transform`（那是"变化"的解释，规则不同）。
  - `card_selection.json`：`WIZARD-TO_TRANSMUTE`（"选择要嬗变的牌"）
    —— **不用**原版 `TransformSelectionPrompt`。

### 45.4 启动自检

15/15 补丁、`card_selection.json` / `static_hover_tips.json` 四语言表已合并、**无缺失文案/异常**。

### 45.5 待实机验证

1. 幻化/创生：选牌提示是"嬗变"、悬停是嬗变解释；选中的牌变成**同颜色且稀有度不降**的牌。
2. 泛灵论：所有手牌被替换、新牌带「虚无」、**不会**出现基础/先古牌（普通牌 → 普通/罕见/稀有）。
3. 状态/诅咒（如可移除的诅咒）被嬗变 → 得到一张**可打出的正面牌**（不会得到基础/先古/状态/诅咒）。
4. 先古牌（落日/远古残章）被嬗变 → **无色稀有牌**。
5. 生成联动：嬗变出的牌能触发「催化」「孔雀之尾」「结晶」的"生成"计数。
6. 永恒牌（梦魇）不能作为嬗变目标（选牌时被过滤掉）。

---

## 46. 2026-11-22 两张卡的平衡调整（设计稿 152 / 184 行）

### 46.1 杰作 `MagnumOpus`

| 项 | 旧 | 新 |
|---|---|---|
| 升级获得能量 | 3（不变） | **3 → 5** |
| 升级抽牌 | 3 → 5 | 3 → 5（不变） |

实现：新增 `EnergyUpgrade = 2`，`OnUpgrade` 里
`DynamicVars[EnergyKey].UpgradeValueBy(EnergyUpgrade)` + 原有的 `DynamicVars.Cards.UpgradeValueBy(2)`。
卡面用 `{Energy:energyIcons()}`，升级后自动显示 5 个能量图标（不需要改文案）。

### 46.2 伟大法袍 `MagusRobe`

| 项 | 旧 | 新 |
|---|---|---|
| 升级效果 | 获得「固有」 | **每层负面效果的格挡 1 → 2** |

实现：`OnUpgrade` 从 `AddKeyword(CardKeyword.Innate)` 改为
`DynamicVars[PowerKey].UpgradeValueBy(1m)`（`PowerVar<MagusRobePower>` 1 → 2）。
卡面文案改为占位符：`你每给予敌人1层[gold]负面效果[/gold]，就获得{MagusRobePower:diff()}点[gold]格挡[/gold]。`
（升级后自动显示 **1（2）**；能力悬停的 smartDescription 本来就用 `{Amount}`，也自动跟随。）

> 设计稿第 184 行原文只写了"获得2点格挡"，容易误读成固定 2；
> 用户 2026-11-22 明确：**升级前 1 点、升级后 2 点**，设计稿已同步成「1（2）」。

---

## 47. 2026-11-22 发布 v0.6.0（嬗变 + 两张卡平衡 + 动效美术）

### 47.1 产物

| 项 | 值 |
|---|---|
| `Wizard.json` | `version = 0.6.0`（BaseLib `min_version` 仍为 3.4.8） |
| `Wizard.dll` | MD5 前 8 位 **`DA3C4037`**（363,520 B） |
| `Wizard.pck` | MD5 前 8 位 **`F9343C9A`**（162,572,804 B） |
| `Wizard.json` | MD5 前 8 位 **`AEB915B6`** |
| GitHub Release | <https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.6.0>，`Wizard-v0.6.0.zip` |
| 创意工坊 | item 3807136195，更新于 2026-11-22 18:25，file_size 162,936,775 B |
| 发布说明 | `docs/releases/v0.6.0.md` |

### 47.2 简介（7,761 → **7,914 B**，余量 86 B）

- **「平衡性调整」**追加两条：
  - `Magnum Opus` / `杰作`：升级后能量 3 → 5。
  - `Magus Robe` / `伟大法袍`：升级不再给固有，改为每层 2 点格挡（原 1 点）。
- **「其他」整节重写**（原 v0.5.7 的"未知海洋"条目被替换）：
  - 新增机制「嬗变」的完整说明 + 受影响卡牌（幻化/创生/泛灵论）。
  - 新增巫师动效美术。
- **超字数处理**：从「新增卡牌」删掉**最旧的 3 条**（速读 / 置换 / 结晶）；
  另外顺手修正了 3 条与新机制矛盾的旧条目：
  `Quickening`（Transform→Transmute）、`创生`（变化→嬗变）、
  `Magus Robe`/`伟大法袍`（"升级给固有" → "升级每层 2 格挡"）。
- `changeNote` → `v0.6.0 — 新增机制「嬗变」；平衡性调整；新增巫师动效美术。`
- 备份：`WizardWorkspace/workshop.json.v060`

### 47.3 备注

- 简介余量只剩 **86 B**；下次再往里加内容，需要继续删「新增卡牌」旧条目
  （现已从 15 条删到 10 条）。
- 本版包含用户的战斗动画 rig 工作（`TriggerAnim` 调用、`rig_a` 素材、骨骼版场景等），
  已随 v0.6.0 一起发布。

---

## 48. 2026-11-26 文档整理 / 交接

### 48.1 产出

| 文件 | 内容 |
|---|---|
| `docs/HANDOVER.md` | **重写**为交接文档：写卡工程实践 / Bug 调试手册 / 已定死的规范 / 目录地图 / 交接清单 |
| `docs/README.md` | 新增：文档索引与推荐阅读顺序 |
| `docs/archive/HANDOVER-2026-09-early.md` | 旧交接稿（2026-09，只讲占位美术替换）归档 |
| `README.md` | 更新过时信息：版本 0.6.0、游戏 0.113.1、BaseLib ≥ 3.4.8、
  卡牌 80 / 能力 36 / 遗物 10 / 附魔 2 / 事件 4；重写"未完成 / 已知缺口" |

### 48.2 新 HANDOVER 的定位

- **不是** CONTEXT 的替代：它只做"提炼 + 索引"，细节仍以 CONTEXT 对应章节为准（文中标了 § 号）。
- 三块重点（按用户 2026-11-26 的要求）：
  1. **写卡的工程实践**：落盘清单、最小骨架（`CalmMind`）、`DynamicVar` 对照表、
     `OnPlay` 常用 Cmd、升级两形态、法术牌、特殊牌池、文案规范、提交 checklist。
  2. **Bug 调试**：标准循环、日志信号表、反编译查证、临时诊断注入、离线验证，
     症状→根因→修法速查表（19 条），8 个经典案例复盘，以及"别急着修"的原版行为。
  3. **已定死的规范**：文案（design.md 唯一权威 / `[blue]` 仅雷电寒冰 / 升级 1（2））、
     悬停（提及即解释，同名 buff 除外）、数值（能力格挡必须 Unpowered）、
     生成/牌堆/移除、附魔生命周期、模型注册（`[Pool]` 必填）、协作边界、Git/发布纪律。
- **刻意忽略**：存档恢复、Steam 云同步事故等一次性环境问题（用户明确要求不写进交接）。

### 48.3 维护约定

- 新踩的坑继续写 **CONTEXT.md**（这是长期日志）；
- 若某类坑反复出现，再提炼进 **HANDOVER.md** 的速查表；
- `docs/README.md` 只做索引，不写内容。

---

## 49. 2026-11-26 平衡同步 + 五张新卡（白夜 / 电弧 / 薪柴 / 流火 / 灵光）

### 49.1 design.md 同步：两张只改文档，代码不动

design.md 这轮有两处是**把文档同步到现状**，不是新改动：

| 卡 | 文档新文案 | 代码现状 |
|---|---|---|
| 魔力爆发 `ManaBurst` | `2（1）` 费、无「消耗」 | 已是：`Cost = 2`、`OnUpgrade` 里 `EnergyCost.UpgradeBy(-1)`、无 `Exhaust` |
| 降雷 `LightningFall` | 无「虚无」 | 已是：2026-10-17 起就去掉了 `Ethereal`（类注释里留了记录） |

⇒ 这两张**没有改代码**，仅确认一致。

### 49.2 数值调整（4 张）

| 卡 | 项 | 旧 → 新 | 代码落点 |
|---|---|---|---|
| 火刑 `PyroJudgment` | 每回合初始燃烧 | 3(4) → **4(5)** | `PyroJudgmentPower.InitialBurnRate = 4`（升级 +1 不变） |
| 天火浩荡 `SkyfireRampage` | 费用 | 4 → **3** | `Cost = 3` |
| 天火浩荡 | 增加燃烧 | 10(12) → **7(9)** | `BurnToAdd = 7`（`UpgradeAdd = 2` 不变） |
| 天火浩荡 | 立刻结算 | 1 次 → **2 次** | 新增 `TriggerTimes = 2`，第二趟改成外层循环两次（燃烧 `Trigger` 不消耗层数，且每段重读 `GetPower` 并查存活） |
| 屏蔽 `Screen` | 格挡 | 5(7) → **7(10)** | `BlockVar(7m)`、升级 `+3m` |
| 书签 `Bookmark` | 格挡 | 7(9) → **9(11)** | `BaseBlock = 9m`（升级 +2 不变） |

### 49.3 五张新卡

| 卡 | 费 / 稀有 / 类型 | 实现要点 |
|---|---|---|
| 白夜 `WhiteNight` | 1 / 罕见 / 攻击（寒冰） | 两段**独立** `DamageCmd`：第一段必打；出牌瞬间记录 `target.GetPowerAmount<BurnPower>() > 0`，有燃烧且目标仍存活才打第二段并 `Apply<ChillPower>(2→3)`。升级：伤害 11→13、寒冷 2→3 |
| 电弧 `ElectricArc` | 1 / 罕见 / 攻击（雷电） | **先** `Apply<CurrentOverflowPower>(3→4)`，**再**打 7→9 雷伤 —— 这一发能吃到刚挂上的电流外溢 |
| 薪柴 `Kindling` | 1 / 稀有 / 能力 | `KindlingPower`（1→2）：`AfterDamageGiven` 里筛 `dealer == Owner`、`SpellProps.HasSchool(..., Fire)`、`result.TotalDamage > 0`、目标已有燃烧；加层用**天火浩荡同款** `BurnPower.ApplyAbsolute(现值 + Amount)` + 手动 `WizardEvents.RaiseBurnApplied`（用户 2026-11-26 明确要求"和天火浩荡同类型的增加燃烧方法"） |
| 流火 `Wildfire` | 3 / 罕见 / 攻击（火焰） | 群体 3 段（`TargetingAllOpponents` + `WithHitCount(3)`）。动态费用：覆写 `TryModifyEnergyCostInCombatLate`，用 `History.Entries.OfType<CardExhaustedEntry>().Count(Actor == Owner.Creature)` 现算，不缓存状态（同名牌/克隆/中途生成的副本天然一致）。升级：每段 6→7 |
| 灵光 `Flicker` | 0 / 普通 / 攻击（雷电） | 覆写 `AfterCardGeneratedForCombat`：`creator == Owner`、非自己、**且当前在抽牌堆或弃牌堆**（消耗堆不拉回，用户 2026-11-26 明确）；每 2 张 → `CardPileCmd.Add(this, Hand)` + `PreviewCardPileAdd`。计数在 `AfterCreated()` 归零（防克隆继承）。升级：5→7 |

**薪柴的递归安全**：燃烧结算伤害是 `Unblockable | Unpowered`、**不带** `SpellProps.Fire`，所以不会自己喂自己；`WizardEvents.BurnApplied` 的订阅者（纵火狂给活力、伟大法袍给格挡、诅咒石板、全知形态）都不产生火焰伤害。

### 49.4 美术 / 文案

- 卡图：用户已放好（`images/cards/{WhiteNight,ElectricArc,Kindling,Wildfire,Flicker}.png`）。
- 薪柴能力图标缺失，已用与其它能力图标一致的风格生成：
  `images/powers/kindling_power.png`(64) + `kindling_power_big.png`(128)
  （生成脚本 `reference/tools/make_kindling_power_icon.py`，不入库）。
- `zhs` / `eng` 各 +10 个卡牌键、+3 个能力键；天火浩荡文案「一次」→「两次」。

### 49.5 自检

- `dotnet build` 0 错误；`build.ps1` 部署成功（pck `7DAF0BF0` / dll `03D6585E`）。
- pck 字节核验：5 张卡图、薪柴能力图标、新文案均在包内。
- 启动自检：**19/19 补丁**、无 `Missing localization`、无异常。
  ⚠️ 当时用户的 `settings.save` 里所有 mod 都被禁用（`mod_settings.mod_list` 全 false），
  自检时**临时**把 `BaseLib` 条目置 true、跑完启动后**原样恢复**（`settings.save` 内容未留改动）。

---

## 50. 2026-11-26 微调：流火数值 / 白夜亮起 / 薪柴从 0 层起算

| # | 卡 | 改动 | 代码落点 |
|---|---|---|---|
| 1 | 流火 `Wildfire` | 每段 6(7) → **5(7)**（升级 +2，不再是 +1） | `DamageVar(5m)`、`UpgradeValueBy(2m)` |
| 2 | 白夜 `WhiteNight` | **只要有敌人身上有燃烧，手里的这张牌就金边亮起**（仿「冰矢」「引燃」） | 新增 `ShouldGlowGoldInternal => CombatState?.HittableEnemies.Any(e => e.GetPowerAmount<BurnPower>() > 0) ?? false` |
| 3 | 薪柴 `KindlingPower` | 目标**没有燃烧也生效**：视作已有 0 层，本次直接 +`Amount` 层（打两段火伤 ⇒ 2 层） | 删掉 `current <= 0` 的提前返回；`ApplyAbsolute(current + add)` 在 0 层时会新建燃烧（已确认实现） |

> 流火/白夜文案都用占位符（`{Damage:diff()}`），**未改本地化文件**。
> 白夜亮起只影响手牌表现，不改变收益判定（出牌瞬间仍按 `target.GetPowerAmount<BurnPower>() > 0` 决定第二段）。

---

## 51. 2026-11-26（二）design 改版：白夜改为上虚弱 / 流火改为"下次打出前减费"

### 51.1 白夜 `WhiteNight`

| 项 | 旧 | 新 |
|---|---|---|
| 伤害 | 11(13) | **11(14)**（升级 +3） |
| 有燃烧时 | 再造成一次伤害 + 寒冷 2(3) | **给予 2(3) 层虚弱 + 2(3) 层寒冷**（不再追加伤害） |

- 变量：`DamageVar(11m, Move|Ice)`、`PowerVar<WeakPower>(2m)`、`PowerVar<ChillPower>(2m)`。
- 升级：伤害 +3、虚弱 +1、寒冷 +1。
- 「有燃烧」条件仍在**出牌瞬间**读 `GetPowerAmount<BurnPower>() > 0`；目标被这一发打死则不再挂负面。
- 金边亮起逻辑保留（任一可命中敌人有燃烧即亮）。
- 文案（zhs/eng）：改为"如果敌人有燃烧，则给予 X 层虚弱和 Y 层寒冷"。

### 51.2 流火 `Wildfire`

| 项 | 旧 | 新 |
|---|---|---|
| 减费 | 本场战斗中每消耗 1 张牌永久 −1（直查 CombatHistory） | **每消耗 1 张牌 −1，直到这张牌被打出**（打出后恢复原价，需重新攒） |

- 实现照抄原版「火箭飞拳」`RocketPunch`：在 `AfterCardExhausted` 里
  `EnergyCost.AddUntilPlayed(-1)`（`LocalCostModifierExpiration.UntilPlayed`）。
- 每张副本各自累计（钩子对每张在战力牌堆里的牌都会触发，与火箭飞拳一致）。
- 删掉了上一版基于 `CombatHistory` 的 `TryModifyEnergyCostInCombatLate` 覆写。
- 注意：这是"局部费用修正"，和上一版的"整场持续减费"是**两种不同的语义**，
  `UntilPlayed` 的清理由引擎的 `AfterCardPlayedCleanup` 完成。
- 文案（zhs/eng）：改为"每当你消耗 1 张牌，此牌的耗能在下次打出前减少 1 费"。

### 51.3 自检

- `dotnet build` 0 错误；`build.ps1` 部署成功（pck `E08945C5` / dll `9FF3EC31`）。
- pck 字节核验：两张卡的新文案均在包内。
- 本次没有新增模型/能力，未再启动游戏做启动自检（签名由编译保证）。

---

## 52. 2026-11-26（三）灵光：回手时移除卡牌特写

问题（用户报告）：灵光 `Flicker` 被效果放入手牌时，会播放一次屏幕中央的卡牌**特写/飞牌**演出，没必要。

根因：回手用的是
<code>CardPileCmd.Add(this, PileType.Hand)</code> +
<code>CardCmd.PreviewCardPileAdd(result)</code>（照「梦魇」抄的），
后者会 `PreviewInternal(..., isAddingCardsToPile: true)` 在屏幕中央生成一张缩放卡再飞向牌堆。

修法：**去掉 `PreviewCardPileAdd`**，只保留 `CardPileCmd.Add`。
（没有用 `CardPreviewStyle.None` 是更干净：连"进堆预览"这一步都不进，直接从抽牌堆/弃牌堆回到手牌。）

---

## 53. 2026-11-26 发布 v0.6.1（5 张新卡 + 平衡 + B 版美术进工坊）

### 53.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.1` |
| `Wizard.dll` | MD5 `A517D3D4`（374,784 B） |
| `Wizard.pck` | MD5 `76C87ECF`（171,778,532 B） |
| `Wizard.json` | MD5 `A4D7AC22` |
| `WizardAlt.pck` | MD5 `0E2B7376`（137,304,004 B）—— **首次随工坊条目上传** |
| 工坊 | item 3807136195，19:35 更新，file_size **309,457,771 B**（≈295 MB，已含 B 包） |
| 简介 | **6,450 B** / 8000 |
| GitHub Release | v0.6.1（zip 仅 dll/json/pck，**不含 B 包**） |

### 53.2 简介改动（按用户要求）

- 「新增卡牌」与「平衡性调整」**旧内容全删**，重写为：
  - 新增卡牌：白夜 / 电弧 / 薪柴 / 流火 / 灵光（zhs + eng）。
  - 平衡性调整：屏蔽 / 火刑 / 书签 / 炽焰术 / 天火浩荡。
- 卡牌总数 **79 → 84**（沿用原口径；实际卡牌类 85 张、WizardCardPool 80 张）。
- `changeNote` → `v0.6.1 — 新增 5 张卡牌；平衡性调整。`
- 备份：`WizardWorkspace/workshop.json.v061`

### 53.3 B 版美术纳入工坊条目（2026-11-26 决定）

- 工坊条目目录是平铺结构（`Wizard.dll` / `Wizard.json` / `Wizard.pck` + 现在多一个 `WizardAlt.pck`），
  上传器把 `WizardWorkspace\content\` 里所有文件原样上传。
- 加载顺序（`Entry.MountAltArtPack`）：① **DLL 同目录** → ② `%APPDATA%\SlayTheSpire2\WizardAlt.pck`。
  工坊订阅者的 DLL 就在条目目录里 ⇒ B 包自动被找到。
- 游戏 `ModManager` 只挂 `modId + ".pck"`，多余的 `WizardAlt.pck` **不会**被自动挂载；
  玩家需在 mod 设置里勾「使用替换美术」并**重启**。
- ⚠️ 每次更新都必须把 `WizardAlt.pck` 放进 `content\` 再上传（Steam 会用新内容替换条目文件清单）。
- B 版目前**不含**白夜/电弧/薪柴/流火/灵光的 B 版卡图（`art_alt` 未放），使用 B 版时这 5 张回退 A 版。

---

## 54. 2026-11-27 燃烧机制重做（无来源火焰伤害 + 实时血条预测）+ 5 张卡数值/稀有度

### 54.1 燃烧：固定伤害 → 无来源火焰伤害（design.md 第 8 行）

**旧**：`CreatureCmd.Damage(..., Amount, Unblockable | Unpowered, dealer: null, cardSource: null)` ——
不吃任何加成（力量/易伤/寒冷/法术增益全不生效）。

**新**：新增 `BurnPower.BurnDamageProps = Unblockable | Move | SpellProps.For(SpellSchool.Fire)`，
`Trigger()` 用它结算；`dealer` / `cardSource` 仍为 **null**：

| 维度 | 效果 |
|---|---|
| `Move && !Unpowered` | 吃目标侧 `IsPoweredAttack()` 类加成（原版「易伤」×1.5） |
| `SpellProps.Fire` | 吃本 mod「寒冷」等按学派判定的倍率 |
| `dealer = null` | 不加力量；「燃烧之魂」「薪柴」「三原素」等只认 dealer 的效果不会被自己触发 |
| `Unblockable` | 仍然无视格挡（设计未要求改成可格挡，保留旧口径） |

已知副作用：原版"受到攻击伤害时"的效果大多检查 `dealer != null`（荆棘、火焰屏障、蜷缩…），
无来源燃烧不会触发它们；只按 `IsPoweredAttack()` / HP 损失判定的修正（硬化外壳、缓冲、无实体）会照常生效。

### 54.2 血条预测：改为"实际会掉的血"

`BurnPower.GetHealthBarForecastSegments` 不再取层数，改调 `PredictTriggerDamage`：

1. `Hook.ModifyDamage(..., ModifyDamageHookType.All, CardPreviewMode.None)` —— 完整修正链；
2. `Hook.ModifyHpLost(..., HpLossHookPhase.All)` —— 引擎注释明确说"伤害预览可用 All"；
3. 按 `Creature.LoseHpInternal` 的 `(int)` 截断取整。

**实时刷新**：新增 `BurnPower.AfterPowerAmountChanged` ——
该生物身上任何能力层数变化（上易伤/寒冷、掉层）都会 `RefreshHealthBar`。
（层数变化原本就在 `ApplyAbsolute` 里刷；这次补的是"层数没变、倍率变了"的情况。）
预测失败一律回退"层数即伤害"，不影响战斗。

### 54.3 五张卡的数值 / 稀有度

| 卡 | 改动 | 落点 |
|---|---|---|
| 纵火狂 `Pyromaniac` | 每次给予燃烧的活力 **4(6) → 6(8)** | `PowerVar<PyromaniacPower>(6m)`（升级 +2 不变） |
| 交流电 `AlternatingCurrent` | 稀有度 **稀有 → 罕见** | `CardRarity.Uncommon` |
| 回忆 `Recollection` | 费用 **1(0) → 0**；弹回张数 **固定 2 → 1(2)**（升级加张数） | `Cost = 0`、`CardsBack = 1`、`OnUpgrade` 改为 `PowerVar` +1 |
| 修行 `Asceticism` | 费用 **2(1) → 1**；**新增「虚无」**；升级改为**移除「虚无」** | `Cost = 1`、`CanonicalKeywords [Ethereal]`、`OnUpgrade → RemoveKeyword(Ethereal)` |
| 伟大法袍 `MagusRobe` | 稀有度 **罕见 → 稀有** | `CardRarity.Rare` |

> ⚠️ **修行升级口径是推断**：design 只写"1 费、（虚无。）本次战斗结束时额外获得 1 组卡牌奖励"，
> 没有写升级效果；按"带虚无的牌升级移除虚无"的通行做法实现，待用户确认。
>
> 文案无需改：费用/稀有度/词条都由引擎渲染，纵火狂与回忆的数值走 `{...:diff()}` 占位符。

### 54.4 自检

- `dotnet build` 0 错误；`build.ps1` 部署成功（pck `C965278B` / dll `9F9A04BF`）。
- 启动自检：**19/19 补丁**、无异常、无缺失文案。
- 未实机验证：燃烧吃易伤/寒冷后的实际数值、血条预测段长度、实时刷新时机（需战斗内测试）。

---

## 55. 2026-11-27（二）永恒回响改费 + 「消耗选择」时尾注/心流亮起

### 55.1 永恒回响 `EternalEcho`

| 项 | 旧 | 新 |
|---|---|---|
| 基础费用 | 1 | **2** |
| 升级 | 获得「保留」 | **费用 2 → 1**（不再给「保留」） |

- `Cost = 2`；`OnUpgrade` 从 `AddKeyword(Retain)` 改为 `EnergyCost.UpgradeBy(-1)`。
- 文案不变（费用由引擎渲染，且原文案本来就没写「保留」）。

### 55.2 「选择消耗的卡牌」时「尾注」「心流」金边亮起

**目标**：仿原版「奇巧」<c>Sly</c> 在"选择丢弃的卡牌"时边缘亮起 ——
本次让"被消耗有额外收益"的牌在 **`TO_EXHAUST`** 选牌界面亮起。

**原版机制**：
- 手牌金边由 `NHandCardHolder.ShouldGlowGold` 决定：
  ① `NPlayerHand.SelectModeGoldGlowOverride` 非空 ⇒ 用它；
  ② 否则退回 `CardModel.ShouldGlowGold`。
- `SelectModeGoldGlowOverride` 就是 `NPlayerHand._prefs.ShouldGlowGold`（`NPlayerHand.cs:518`）。
- 原版只在"丢弃"等少数选择里设置该谓词，**没有任何地方为 `TO_EXHAUST` 设置它**。

**实现**（`Patches/ExhaustSelectionGlowPatch.cs`）：
- 新增 `WizardCardModel.GlowsOnExhaustSelection`（默认 false），
  「尾注」`Endnote`、「心流」`MindFlow` 覆盖为 `true`。
- Harmony **Postfix** 挂在 `NPlayerHand.SelectModeGoldGlowOverride` 的 **getter** 上：
  原有谓词非空 → 不动；否则读私有字段 `_prefs`（`AccessTools.FieldRefAccess`），
  若 `Prompt` 是 `card_selection / TO_EXHAUST` ⇒ 返回
  `card is WizardCardModel w && w.GlowsOnExhaustSelection`。
- ⚠️ **没有**用 `CardSelectCmd.FromHand` + `ref` 前缀：那是 async 方法，
  ref 修改 struct 参数依赖状态机回写、行为不确定；
  改同步 getter 后读到的正是选牌时真正生效的 `_prefs`。
- 覆盖面：本 mod 的「占卜」「顿悟」「沉思」「真理派对」，以及原版「烙印」「燃契」
  「真言」「拾荒」等所有消耗选择。

### 55.3 自检

- `dotnet build` 0 错误；`build.ps1` 部署成功（pck `729D6C4C` / dll `80CF7C61`）。
- 启动自检：**20/20 补丁**（新增 `ExhaustSelectionGlowPatch -> 1 个方法`），无异常。
- 待实机验证：消耗选择界面里尾注/心流是否金边亮起；永恒回响 2 费/升级 1 费、无「保留」。

---

## 56. 2026-11-27（三）燃烧能力文案改为"无来源火焰伤害"（四语言）

按用户要求，**四种语言全部**更新 `WIZARD-BURN_POWER.description` / `.smartDescription`：

| 语言 | description | smartDescription |
|---|---|---|
| zhs | 在其回合开始时，受到等同于其层数的**无来源**`[orange]火焰伤害`。不可叠加… | …受到 `[blue]{Amount}[/blue]` 点**无来源**火焰伤害。不可叠加… |
| eng | At the start of its turn, takes `[orange]Fire damage` **with no source** equal to this amount. Does not stack… | …takes `[blue]{Amount}[/blue]` `[orange]Fire damage` **with no source**. Does not stack… |
| zht | 在其回合開始時，受到等同於其層數的**無來源**火焰傷害。不可疊加… | …受到 `{Amount}` 點**無來源**火焰傷害。不可疊加… |
| jpn | ターン開始時、付与された値に等しい**発生源のない**炎属性ダメージを受ける。重複しない… | …`{Amount}`の**発生源のない**炎属性ダメージを受ける。重複しない… |

- 保留原有的"不可叠加 / 取高值 / 不衰减"后半句与原有的回合开始时点。
- 「火焰伤害」按既有格式上 `[orange]`；`{Amount}` 保留 `[blue]`。
- ⚠️ `zht` / `jpn` 属本地化团队维护范围，本次是**应要求直接改**的；
  用词（"無來源" / "発生源のない"）如需按团队术语表微调，以团队为准。
- 构建：pck `A9510221`；pck 字节核验四语言新文案均在包内、旧文案已消失。

---

## 57. 2026-11-27 发布 v0.6.2（燃烧重做 + 消耗选牌亮起 + 平衡）

### 57.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.2` |
| `Wizard.dll` | MD5 `03243259`（377,344 B） |
| `Wizard.pck` | MD5 `8717FA5B`（171,799,524 B） |
| `Wizard.json` | MD5 `1E6BDA3B` |
| `WizardAlt.pck` | MD5 `0E2B7376`（137,304,004 B，沿用，随条目上传） |
| 工坊 | item 3807136195，01:28 更新，file_size **309,481,323 B**（≈295 MB，含 B 包） |
| 简介 | **7,516 B** / 8000 |
| GitHub Release | v0.6.2（zip 仅 dll/json/pck，不含 B 包） |

### 57.2 简介改动（按用户要求）

- **「其他」整节重写**（旧的两条"嬗变 / 动效美术"删除）：
  1. 重做燃烧机制：无来源火焰伤害 + 受易伤/寒冷影响 + 血条预测实时按实际伤害；
  2. 被消耗时有额外效果的牌（尾注/心流）在「选择消耗的卡牌」界面金边亮起。
- **「平衡性调整」追加 6 条**（原 v0.6.1 的 5 条保留）：
  永恒回响 / 纵火狂 / 交流电 / 回忆 / 修行 / 伟大法袍。
- 字数 6,450 → **7,516 B**，未超 8000 ⇒ 本次**没有删**「新增卡牌」条目。
- 顺手修掉新条目里的 Markdown 粗体（`**...**` → `[b]...[/b]`，工坊只认 BBCode）。
- 备份：`WizardWorkspace/workshop.json.v062`

### 57.3 备注

- 工坊条目已含 B 版美术，`content\` 里的 `WizardAlt.pck` 每次上传都要保留。
- GitHub Release 的 zip 仍不含 B 包（B 包只走工坊）。

---

## 58. 2026-11-28 新增 4 张卡（点灯 / 煅烧 / 烟花 / 火花）+ 火苗改名 Ember

### 58.1 火苗 `FlameSpark` → `Ember`（全链路改名）

| 项 | 旧 | 新 |
|---|---|---|
| 类 | `Cards/FlameSpark.cs` / `FlameSpark` | `Cards/Ember.cs` / `Ember` |
| 卡图（A 版） | `images/cards/FlameSpark.png` | `Ember.png`（`.import` 重新生成） |
| 卡图（B 版） | `art_alt/.../FlameSpark.png` | `Ember.png`（B 包已重建，MD5 `C93E67DE`） |
| 本地化键 | `WIZARD-FLAME_SPARK.*` | `WIZARD-EMBER.*`（**四语言**都改） |
| 英文名 | Flame Spark | **Ember** |

⚠️ `src/.godot/imported/` 里的陈旧 `FlameSpark.png-*.ctex` 会被打进 pck（第一次打包时验证过），
必须手动删除再重打 —— 已在构建后核验 pck 内不再含 `FlameSpark`。

### 58.2 四张新卡（英文名取自卡图素材文件名）

| 卡 | 费 / 稀有 / 类型 | 实现要点 |
|---|---|---|
| 火花 `Spark` | 0 / 衍生 / 攻击（火焰） | `TokenCardPool`；2(4) 火焰伤害；`CanonicalKeywords = [Exhaust]` |
| 点灯 `LightTheLamp` | 1 / 普通 / 技能 | 6(8) 格挡；**选 1 张手牌变化为火花**：`CardCmd.Transform` 指定替代（`CardTransformation(picked, spark)`），再 `Transmutation.RegisterAsGenerated` 补"生成"；候选按 `CanTransmute` 过滤，无候选不弹界面 |
| 煅烧 `Calcination` | 1 / 普通 / 攻击（火焰） | 8(11) 火焰伤害；**升级手牌中所有"本场战斗临时加入"的牌**：查 `CardGeneratedEntry` 引用相等 + `IsUpgradable` + **排除 `CardType.Status`**；`CardCmd.Upgrade` 只升战斗实例（照抄「军备」Armaments）⇒ 天然本场有效 |
| 烟花 `Fireworks` | 1 / 罕见 / 技能 | 添加 3(4) 张火花到手牌：`CreateCard<Spark>` × N → `AddGeneratedCardsToCombat(Hand)`（自动记生成）→ 飞牌演出 |

- 新文案 `WIZARD-*` 只加了 `zhs` / `eng`（`zht` / `jpn` 仍是团队范围，会回退英文）。
- 点灯的选牌提示新增 `card_selection` 键 `WIZARD-TO_SPARK`（zhs/eng）。
- `Transmutation.RegisterAsGenerated` 从 private 改为 **public**，供"变化成指定牌"的效果复用。

### 58.3 自检

- `dotnet build` 0 错误；完整构建（含 B 包）部署成功：pck `F2327635` / dll `1BAD89CB`。
- 启动自检：20/20 补丁、无异常、无缺失文案。
- pck 核验：4 张新卡图 + Ember 图 + 新文案 + `WIZARD-TO_SPARK` 均在；`FlameSpark` 旧图/旧键已清除。
- ⚠️ `zht` / `jpn` 的 `WIZARD-EMBER` 重命名是在团队**未提交的翻译改动**之上做的，
  提交时把那些待提交的翻译一并带上了（内容无误，仅提醒）。

---

## 59. 2026-11-28（二）置换改版 + 新卡「不灭 / Undying」

### 59.1 置换 `Displacement`

| 项 | 旧 | 新 |
|---|---|---|
| 移除格挡 | **全部** | **一半**（`block / 2`，向下取整） |
| 转换比例 | 每 4(3) 点格挡 → 1 层法术增益 | 每 **3(2)** 点 → 1 层 |
| 层数计算 | `block / per` | `removed / per`（只按"实际移除的那一半"算） |

文案同步：`移除你当前一半的格挡。每移除{PerBlock:diff()}点格挡，获得1层法术增益。`

### 59.2 不灭 `Undying`（1(0) 费 · 罕见 · 技能）

**卡**：打出 → 给玩家 1 层 `UndyingPower`；升级只降费 1→0。
**能力**：`下个回合开始时，获得 x 点能量 n 次`（n = 层数，x = 本回合生成的牌数）。

实现（`Powers/UndyingPower.cs` + `Spells/GenerationTally.cs` + `Patches/GenerationTallyPatches.cs`）：

1. **x 的来源 = 常驻累加器** `GenerationTally`（按 `Player.NetId` 分开计数）：
   - `GenerationTallyCountPatch`：`Hook.AfterCardGeneratedForCombat` 的 **Prefix** 里
     `creator != null && combatState.CurrentSide == CombatSide.Player` ⇒ +1
     （Prefix 保证能力在同钩子里读到已加 1 的值）；
   - `GenerationTallyResetPatch`：`Hook.BeforeSideTurnStart` 的 Prefix 里，玩家回合开始清零。
2. **"溯前 + 追后"**：能力 `AfterApplied` 抓一次（打出前已生成的算进去）；
   之后每次生成在 `AfterCardGeneratedForCombat` 再抓一次；值存 `_pendingEnergy` 并同步悬停
   变量 `{Generated}`。
3. **回合结束锁定**：`AfterSideTurnEnd`（玩家侧）置 `_locked = true`，
   之后不再改写 ⇒ 不会让"下一回合开始阶段"的生成把上一回合的终值覆盖。
4. **结算**：`AfterSideTurnStart`（玩家侧）：先 `PowerCmd.Remove(this)`，
   再 `for i in 0..Amount: PlayerCmd.GainEnergy(_pendingEnergy, player)`；
   **不管多少层，一次全部结算并清除**（Amount = 打出张数，Counter 叠加）。
5. 悬停：卡挂能量悬停（`base.EnergyHoverTip`）；能力挂 `StaticHoverTip.Energy`。

### 59.3 资产 / 文案

- 卡图与能力图标用户未提供 ⇒ 生成占位（`images/cards/Undying.png` 250×190、
  `images/powers/undying_power.png` 64 + `_big.png` 128，生成脚本 `reference/tools/make_undying_assets.py`，不入库）。
- 文案只加 `zhs` / `eng`（`zht` / `jpn` 回退英文，等团队补）。
- README 数量：卡牌 90、能力 38。

### 59.4 自检

- `dotnet build` 0 错误；部署成功（pck `824ED211` / dll `92D19C7A`）。
- 启动自检：**22/22 补丁**（新增 `GenerationTallyCountPatch` / `GenerationTallyResetPatch` 均已应用）、无异常、无缺失文案。
- pck 核验：不灭卡图/图标/文案、置换新文案均在包内。
- 待实机验证：打出前/后生成牌的数量是否都计入 x；两张「不灭」是否结算两次；
  结算后能力是否消失；置换只移除一半格挡且按 3(2) 换算。

---

## 60. 2026-11-28（三）嬗变"生成"双倍计数修复 + 不灭卡面加实时计数行

### 60.1 ⚠️ 修正：`CardCmd.Transform` 其实**自带**生成语义

用户报告：打出「不灭」后用「创生」嬗变 3 张，计数加了 **6**（双倍）。

根因（重新核对反编译源码）：

```csharp
// CardCmd.cs — Transform(IEnumerable<CardTransformation>, ...)
...
CombatManager.Instance.History.CardGenerated(combatState, replacement, replacement.Owner);
await Hook.AfterCardEnteredCombat(combatState, replacement);
...
// 方法末尾（CardCmd.cs:536-542）
await Hook.AfterCardGeneratedForCombat(cardAdded.CombatState, cardAdded, cardAdded.Owner);
```

⇒ Transform **既写 `CardGenerated` 历史、也发 `AfterCardGeneratedForCombat`**。
而 `Transmutation.TransmuteMany` 在 2026-11-22 实装时误以为它不发，额外调了
`RegisterAsGenerated(...)` 又补了一遍 —— 于是每个替代牌被数两次。
（§45 里"原版 CreateRandomCardForTransform 不记历史"的说法只对 `CardFactory` 那条旧路径成立，
对**我们实际使用的指定替代**路径不成立。）

**修复**：
- 删除 `Transmutation.RegisterAsGenerated`（及其调用）；
- 「点灯」不再手动补生成；
- 影响范围：嬗变类卡（幻化/创生/泛灵论）的生成计数恢复正常，
  「催化」「孔雀之尾」「结晶」「不灭」对嬗变牌的计数不再翻倍。

### 60.2 不灭：卡面新增「（本回合已生成 x 张牌）」

- 文案（zhs/eng）：在效果描述后追加
  `{InCombat:
（本回合已生成{GeneratedCards:diff()}张牌）|}`
  —— 与「降雷」「魔力汲取」同款"仅战斗内显示"的写法。
- 变量：`Undying.CanonicalVars` 加
  ```csharp
  new CalculationBaseVar(0m),
  new CalculationExtraVar(1m),
  new CalculatedVar("GeneratedCards")
      .WithMultiplier(static (card, _) => GenerationTally.Get(card.Owner)),
  ```
  （Base + Extra × 倍率；Base=0、Extra=1 ⇒ 值就是本回合生成数。）
- 实时刷新：`Undying.AfterCardGeneratedForCombat`（creator == Owner）与
  `AfterSideTurnStart`（玩家侧）里调 `RefreshDisplay()`：
  `NCard.FindOnTable(this, PileType.Hand)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal)`。
  找不到节点/不在手牌时静默跳过。

### 60.3 自检

- `dotnet build` 0 错误；部署 pck `7FB7D909` / dll `1A2CC5A6`。
- 启动自检：22/22 补丁、无异常、无缺失文案。
- pck 核验：新文案与 `GeneratedCards` 均在包内；`RegisterAsGenerated` 字样已消失。
- 待实机验证：用「创生」嬗变 3 张后不灭计数应为 3（不再 6）；
  卡面第二行数字随生成实时增长、下回合开始归零。

---

## 61. 2026-11-28 发布 v0.6.3（点灯/煅烧/烟花/不灭/火花 + 置换 + 修复）

### 61.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.3` |
| `Wizard.dll` | MD5 `40E69BB4`（387,072 B） |
| `Wizard.pck` | MD5 `06F9EBC5`（179,775,556 B） |
| `Wizard.json` | MD5 `79D6B6E8` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，22:10 更新，file_size **317,467,083 B**（≈302.8 MB，含 B 包） |
| 简介 | **7,754 B** / 8000 |
| GitHub Release | v0.6.3（zip 仅 dll/json/pck） |

### 61.2 简介改动

- 「新增卡牌」追加今天 5 张：点灯 / 煅烧 / 烟花 / 不灭 / 火花；
  为控字数从最旧条目删了 4 对（白夜 / 电弧 / 薪柴 / 流火），现剩「灵光 + 今天的 5 张」共 6 行。
- 「平衡性调整」追加置换 1 条（旧 11 条保留，共 12 条）。
- 卡牌总数保持 **84**——这是「可抽池」口径（WizardCardPool 84 张）。
  卡牌类总量 90（含 4 衍生 + 1 状态 + 1 诅咒），README/发布说明里用的是 90。
- `changeNote` → `v0.6.3 — 新增 5 张卡牌；置换调整。`
- 备份：`WizardWorkspace/workshop.json.v063`

### 61.3 本版包含的代码改动

- 新卡 5 张（点灯/煅烧/烟花/火花/不灭）+ 火苗改名 Ember；
- 置换改版（一半格挡、3(2) 兑换）；
- 不灭卡面实时计数行、嬗变"生成"双倍计数修复、烟花去特写、点灯/烟花挂火花悬停。

---

## 62. 2026-11-28（四）修复：白夜施加寒冷不走统一收口，导致「弹射」不弹回

**现象**（用户报告）：白夜满足"敌人有燃烧"条件、打出并给予寒冷后，
弃牌堆里的「弹射」`DoubleRicochet` 没有返回手牌。

**根因**：`WhiteNight.OnPlay` 里寒冷用的是裸 `PowerCmd.Apply<ChillPower>(...)`，
而本 mod 的"每当施加寒冷时"统一依赖
<see cref="WizardEvents.ChillApplied"/> —— 该事件只由
`SpellCmd.ApplyChill` / `ApplyChillToAll`（以及 `RandomDebuff`）触发。
裸 `PowerCmd.Apply` 不会发事件 ⇒ 「弹射」的 `OnChillApplied` 收不到。

**修复**：白夜改为 `SpellCmd.ApplyChill(choiceContext, target, amount, Owner.Creature, this)`。

**同类排查**：全仓库已无其它裸 `PowerCmd.Apply<ChillPower>`；
冰矢/冰霰/禁书目录/寒波/冰墙/随机负面都早已走统一收口。

自检：0 编译错误；部署成功；启动补丁数不变、无异常。
待实机验证：白夜给寒冷后，弃牌堆里的弹射应返回手牌（每回合仍限 1 次）。

---

## 63. 2026-11-28（五）弹射：两段伤害共享同一份「活力」

**现象**（用户报告）：「弹射」`DoubleRicochet` 吃「活力」<c>VigorPower</c> 时只有第一段（火焰）加伤，
第二段（雷电）吃不到。

**根因**：原版活力按 <c>AttackCommand</c> 记账 ——
<list type="number">
  <item><c>BeforeAttack</c> 记住第一条符合条件的攻击命令与当时的 <c>Amount</c>；</item>
  <item><c>ModifyDamageAdditive</c> 只对 <c>cardSource == tracked.ModelSource</c> 的伤害加算；</item>
  <item><c>AfterAttack</c> 在**该命令结束时**立刻 <c>PowerCmd.ModifyAmount(-amountWhenAttackStarted)</c> 清空。</item>
</list>
本牌是两次独立的 <c>DamageCmd</c>（火焰段/雷电段，各自带不同 <c>ValueProp</c>），
⇒ 第一段结束就把活力扣光，第二段自然是 0。

**修法（本牌局部）**：
<list type="number">
  <item>出牌开始时 <c>int vigor = Owner.Creature.GetPowerAmount&lt;VigorPower&gt;()</c> 记下当前活力；</item>
  <item>火焰段照常（自然吃、被引擎扣）；</item>
  <item>雷电段 <c>DamageCmd.Attack(LightningVar.BaseValue + vigor)</c> —— 手动把同一份加回去。</item>
</list>
这样保持原版"一次攻击只吃一次"的记账不变，只让本牌两段共享同一份加成
（用户口径：两段不同类型的伤害都属于"这一张卡的伤害处理"）。

⚠️ 其它"多段但不同 <c>DamageCmd</c>"的牌若以后出现，需要同样的局部处理；
目前只有本牌是真正两段独立命令（其余多命令卡都是 if/else 分支，同一次出牌只走一条）。

自检：0 编译错误；部署成功。待实机验证：有活力时两段都加算、且只扣一份活力。

---

## 64. 2026-11-28 发布 v0.6.4（问题修复）

### 64.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.4` |
| `Wizard.dll` | MD5 `482B7D17`（387,072 B） |
| `Wizard.pck` | MD5 `7F06D11B`（179,777,668 B） |
| `Wizard.json` | MD5 `AFBDF972` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，23:40 更新，file_size 317,469,195 B（≈302.8 MB，含 B 包） |
| 简介 | **7,879 B** / 8000 |
| GitHub Release | v0.6.4（zip 仅 dll/json/pck） |

### 64.2 简介改动

- 「问题修复」追加两条（中英）：
  1. 白夜给予寒冷时无法触发弹射回到手牌；
  2. 弹射只有第一段伤害享受活力加成。
- 为控字数删掉「新增卡牌」最旧的一对（灵光）——该节现在正好是 v0.6.3 的 5 张新卡。
- 顺手修正简介开头「燃烧」机制说明：旧文案写着"且不享受任何其他加成"，
  与 v0.6.2 的"无来源火焰伤害、会受易伤/寒冷影响"矛盾，已改为新口径。
- `changeNote` → `v0.6.4 — 问题修复。`
- 备份：`WizardWorkspace/workshop.json.v064`

### 64.3 本版代码改动（详见 §62 / §63）

- 白夜寒冷改走 `SpellCmd.ApplyChill`（发 `WizardEvents.ChillApplied`，弹射可响应）；
- 弹射雷电段手动加回同一份活力（两段同享）。

---

## 65. 2026-11-29 临时附魔术语 + 书签改附魔 + 新卡「魔刃」

### 65.1 新术语「临时附魔 / Temporary Enchantment」

design.md 引入：**仅在本场战斗中生效的附魔效果**。

- `WizardTips` 新增两条自建悬停（原版没有可复用的通用"附魔"静态提示，只有新手提示
  <c>ENCHANTMENT_FTUE_DESCRIPTION</c>）：
  - `WizardTips.Enchantment`（`WIZARD-ENCHANTMENT.*`）—— 附魔的通用解释；
  - `WizardTips.TemporaryEnchantment`（`WIZARD-TEMP_ENCHANTMENT.*`）—— 临时附魔。
- 涉及临时附魔的卡**同时挂三条**：原版具体附魔（`FromEnchantment<Swift/Steady>`）
  + 附魔通用解释 + 临时附魔：
  - 水银 `Mercury`：`FromEnchantment<Swift>(2)` + 两条；
  - 书签 `Bookmark`：`FromEnchantment<Steady>()` + 两条 + 格挡；
  - 魔刃 `MagicBlade`：附魔通用 + 临时附魔（它吃"任意附魔"，包括临时附魔）。

### 65.2 书签：改为临时附魔「稳定」`Steady`

- 效果从 `CardCmd.ApplyKeyword(card, Retain)` 改为
  `CardCmd.Enchant<Steady>(card, 1m)`（Steady 的 `OnEnchant` 就是加「保留」，本质等价）。
- 选牌过滤：`!Retain && steady.CanEnchant(card)`（已带保留 / 已有异种附魔的牌排除）。
- **生命周期保障**：手牌是战斗克隆；`CardCmd.Enchant` 只改传入实例
  （`card.EnchantInternal` + `FinalizeUpgradeInternal`，**不碰 `DeckVersion`**），
  所以战斗结束附魔随克隆一起消失。另加防御：`card.Pile is { Type: Deck }` 直接跳过。

### 65.3 水银：仅改文案与悬停

实际效果不变（仍是 `MercuryPower` 给战斗内生成的牌挂 Swift 2）。
文案改为"获得**临时附魔**：迅速2"；悬停补两条新术语。

### 65.4 新卡「魔刃」`MagicBlade`（1 费 · 普通 · 攻击 · 寒冰）

- 5(6) 点寒冰伤害；**若这张牌有附魔，伤害 ×3(5)**。
- "是否有附魔"判据照抄原版遗物「神秘打火机」`MysticLighter`：`cardSource.Enchantment != null`
  ⇒ 本牌用 `Enchantment != null`，不区分永久/临时附魔。
- 变量：`DamageVar(5)` + `IntVar("EnchantMultiplier", 3)`（升级 +1 伤害、+2 倍率）。
- ⚠️ **英文名是推断的**：design 只写了"魔刃"，本轮没有对应卡图素材/命名说明，
  暂定 `Magic Blade`（类 `MagicBlade`、键 `WIZARD-MAGIC_BLADE`）；用户若定下其它英文名再改。
- 卡图同样是**占位**（`reference/tools/make_magicblade_art.py` 生成 250×190 冰蓝刀刃）。

### 65.5 自检

- `dotnet build` 0 错误；部署 pck `B066A63A` / dll `BD126D87`。
- 启动自检：22/22 补丁、无异常、无缺失文案。
- pck 核验：魔刃卡图/文案、临时附魔术语、稳定、两条新悬停键均在包内。
- 待实机验证：书签给的「稳定」在战斗结束后消失（下一场不再保留）；魔刃有/无附魔的伤害倍率。

---

## 66. 2026-11-29（二）文案口径修正：去掉自建「附魔」解释、严格按 design 原话

1. **移除自建的「附魔」通用解释**（原版游戏没有「附魔」的可复用解释，用户明确不要）：
   `WizardTips.Enchantment` 与 `WIZARD-ENCHANTMENT.*` 文案键全部删除；
   水银 / 书签 / 魔刃 的悬停里同步去掉这一条。
   现在只保留：原版具体附魔的悬停（`FromEnchantment<Swift/Steady>`）+ 本 mod 的「临时附魔」。
2. **「临时附魔」描述**严格用用户原话：`仅在本场战斗中生效的附魔效果。`
3. **「魔刃」**文案直接用 design 原话（**句号后换行**，符合本 mod 文案规范）：
   `造成{Damage:diff()}点[blue]寒冰伤害[/blue]。\n有[gold]附魔[/gold]状态的这张卡造成的伤害变为{EnchantMultiplier:diff()}倍。`
4. **「书签」**的「稳定」加紫色修饰，与「水银」的「迅速」、「永恒回响」的「复奏」一致：
   `…添加[gold]临时附魔[/gold]：[purple]稳定[/purple]。`

自检：0 编译错误；部署 pck `00E701D4` / dll `7E74C83B`；启动无异常；
pck 核验新文案在、`WIZARD-ENCHANTMENT` 已消失。

---

## 67. 2026-11-29（三）魔刃：卡面伤害数字同步显示附魔倍率

**需求**：魔刃有附魔时，卡面上的伤害数值要**已经算进 3(5) 倍**。

**做法**：新增 `Cards/Vars/EnchantedBladeDamageVar.cs`（继承原版 `DamageVar`），
覆写 `UpdateCardPreview`：

```csharp
base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
if (card.Enchantment == null) return;
if (card.DynamicVars.TryGetValue(_multiplierKey, out DynamicVar? mult))
    PreviewValue *= mult.BaseValue;
```

- 原版 `DamageVar.UpdateCardPreview` 只处理"附魔系统的加算/乘算"和 `Hook.ModifyDamage`，
  不认识本牌自己的 ×3(5)，所以在基类算完之后再乘；
- 倍率从卡牌自己的 `EnchantMultiplier` 变量读 ⇒ 升级 3 → 5 自动生效；
- `MagicBlade.MultiplierKey` 改为 `public const`，供变量类引用。

**行为**：无附魔时卡面 5(6)；有附魔时卡面 15(30)，与实际结算一致。

自检：0 编译错误；部署成功；启动无异常。待实机验证：给魔刃附魔后卡面数字立刻变为 15/30 倍。

---

## 68. 2026-11-29（四）魔刃：倍率改为乘算钩子（卡面=结算，先加算后乘）

**现象**（用户实测）：1 层法术增益 + 脆化对麻痹敌冰伤翻倍时，
手里带「稳定」的魔刃拖出显示 **36**，实际结算 **32**。
卡面公式 `(5+1)×3×2`，实际 `(5×3+1)×2`。

**决策**（用户）：采用卡面口径 —— 魔刃基础值就是 5，附魔倍率是**最终乘算**，
不是把基础值变成 15。把结算对齐卡面。

**做法**：倍率不再写进攻击数值，而是覆写
`MagicBlade.ModifyDamageMultiplicative`：

```csharp
if (cardSource != this || Enchantment == null || !props.IsPoweredAttack()) return 1m;
return DynamicVars[MultiplierKey].BaseValue;   // 3(5)
```

- 引擎结算顺序（`Hook.ModifyDamageInternal`）：**先加算（法术增益/活力/力量），再乘算**；
  卡面的 `DamageVar.UpdateCardPreview` 走的也是 `Hook.ModifyDamage` ⇒ 两条路径天然一致；
- `OnPlay` 改回 `DamageCmd.Attack(DynamicVars.Damage.BaseValue)`（不再手动 ×倍率）；
- 删除上一轮的 `EnchantedBladeDamageVar`（预览不再需要自乘，否则会 ×9）；
- 例：法术增益 1 + 脆化 ×2 ⇒ (5+1)×3×2 = **36**，卡面与结算一致。

**验证依据**：`CombatState.IterateHookListeners` 遍历 `AllPiles`（含 Play 堆）
⇒ 打出的那张牌在结算期间也参与伤害钩子；卡在手里时同样参与，预览数值同步。

自检：0 编译错误；部署成功；启动无异常。待实机验证：同一场景卡面=结算=36。

---

## 69. 2026-11-29 发布 v0.6.5（新卡「魔刃」）

### 69.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.5` |
| `Wizard.dll` | MD5 `0B07C089`（389,120 B） |
| `Wizard.pck` | MD5 `D4319433`（181,293,700 B） |
| `Wizard.json` | MD5 `DF4EFD90` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，20:24 更新，file_size 318,987,275 B（≈304.2 MB，含 B 包） |
| 简介 | **7,937 B** / 8000 |
| GitHub Release | v0.6.5（zip 仅 dll/json/pck） |

### 69.2 简介改动

- 只在「新增卡牌」追加「魔刃 / Magic Blade」一条（中英）；
- 为控字数删掉最旧的一对（点灯 / Light the Lamp）；
- 其它章节（平衡性调整 / 问题修复 / 其他）一律不动（用户要求本次不提）。
- `changeNote` → `v0.6.5 — 新增卡牌：魔刃。`
- 备份：`WizardWorkspace/workshop.json.v065`

### 69.3 本版代码改动（v0.6.4 → v0.6.5 全部提交）

- 新卡「魔刃」`MagicBlade`（含自定义 `EnchantedBladeDamageVar` → 后改为乘算钩子）；
- 新术语「临时附魔」（`WizardTips.TemporaryEnchantment`）+ 水银/书签文案与悬停；
- 书签改为临时附魔「稳定」（`CardCmd.Enchant<Steady>`，只作用于战斗克隆）；
- 魔刃倍率改走 `ModifyDamageMultiplicative`（先加算后乘，卡面=结算）；
- 魔刃不再挂「临时附魔」悬停。

---

## 70. 2026-11-30 永恒回响：升级改为获得「保留」（不再降费）

design 改动：`永恒回响 - 2 - 稀有 - 能力 （保留。）选择你的1张手牌附魔：复奏。即毁。`
（费用固定 2；升级给「保留」）

实现（照「燃烧之魂」「镜像」/原版「独白」Monologue 的惯例）：

```csharp
protected override void OnUpgrade()
{
    AddKeyword(CardKeyword.Retain);
}
```

- 删除原来的 `EnergyCost.UpgradeBy(-1)`；
- 初始 **不** 在 `CanonicalKeywords` 里声明 Retain（`即毁` 仍在 CanonicalKeywords）；
- **文案不改**：词条由引擎渲染成卡面标签，升级后「保留」自动出现
  （不要在描述里手写"（保留）"—— 见 `BurningSoul` 类注释里的坑）。

自检：0 编译错误；部署 pck `FFDDCAF0` / dll `87B4DABE`；启动无异常。
待实机验证：升级后费用仍为 2，卡面多出「保留」词条；未升级时没有该词条。

---

## 71. 2026-12-04 启示 / 魔力爆发 改稿

### 71.1 启示 `Inspiration`：获得 1 费 → 选中牌耗能 -1

design：`从3张随机（升级过的）其他颜色的技能牌中选择1张加入你的手牌。那张牌在下次打出前耗能减少1[能量图标]。消耗。`

- 删除 `PlayerCmd.GainEnergy(1, Owner)` 与 `EnergyGain` 常量；
- 三选一**真的选中**时：`chosen.EnergyCost.AddUntilPlayed(-1)`
  （与「流火」<c>Wildfire</c> 同一机制，`LocalCostModifierExpiration.UntilPlayed`）；
- 点"跳过"⇒ 没有目标牌，也就没有减费（口径从"白给 1 费"变成"只减选中牌"）；
- 文案：`…加入你的手牌。\n那张牌在下次打出前耗能减少1{energyPrefix:energyIcons(1)}。`

### 71.2 魔力爆发 `ManaBurst`：基础带「消耗」，升级移除

design：`2 - 稀有 - 攻击 …将你的法术增益翻倍。消耗。（升级移除消耗。）`

- 费用固定 **2**（删除 `EnergyCost.UpgradeBy(-1)`）；
- `CanonicalKeywords => [CardKeyword.Exhaust]`；
- `OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust)`（照「修行」Asceticism）；
- 文案不动 —— 「消耗」由引擎渲染成卡面词条，升级后自动消失。

自检：0 编译错误；部署成功；启动无异常；pck 核验启示新文案在、旧文案已消失。
待实机验证：启示选中牌在下次打出前费用 -1（跳过则无）；魔力爆发未升级打出后进消耗堆，
升级后打出正常进弃牌堆。

---

## 72. 2026-12-04 五张卡改名（类名 / 键名 / 英文名 / 素材名）

用户要求批量改名，规则同「火苗 → Ember」：**类名、本地化键名、英文本地化、素材文件名全部同步**。

| 中文 | 旧类名 | 新类名 | 旧英文名 | 新英文名 |
|---|---|---|---|---|
| 脆化 | `Embrittlement` | `Embrittle` | Embrittlement | **Embrittle** |
| 结晶 | `Crystallization` | `Crystallize` | Crystallization | **Crystallize** |
| 置换 | `Displacement` | `Displace` | Displacement | **Displace** |
| 煅烧 | `Calcination` | `Calcine` | Calcination | **Calcine** |
| 魔力凝聚 | `ManaCondense` | `ManaCondensation` | Mana Condense | **Mana Condensation** |

**连带改名**（类名被 BaseLib 用作本地化键，必须一起改）：

| 旧 | 新 |
|---|---|
| `EmbrittlementPower` / `WIZARD-EMBRITTLEMENT_POWER.*` / `embrittlement_power*.png` | `EmbrittlePower` / `WIZARD-EMBRITTLE_POWER.*` / `embrittle_power*.png` |
| `ManaCondensePower` / `WIZARD-MANA_CONDENSE_POWER.*` / `mana_condense_power*.png` | `ManaCondensationPower` / `WIZARD-MANA_CONDENSATION_POWER.*` / `mana_condensation_power*.png` |

- 卡牌键：`WIZARD-EMBRITTLEMENT/CRYSTALLIZATION/DISPLACEMENT/CALCINATION/MANA_CONDENSE.*`
  → `WIZARD-EMBRITTLE/CRYSTALLIZE/DISPLACE/CALCINE/MANA_CONDENSATION.*`（**四语言**都改了，译文保留）。
- 英文标题：卡牌按上表；`EmbrittlePower` 的标题保留 "Embrittlement"（debuff 名词），
  `ManaCondensationPower` 标题改为 "Mana Condensation"。
- 素材：A 版卡图/能力图标改名并删旧 `.import`；B 版 `art_alt` 里存在的那两张
  （`Crystallization`、`Displacement`）改名；**B 包已重建**（MD5 `58A0A444`）。
- 清掉 `src/.godot`、`art_alt/.godot` 里 26 个旧名字的导入缓存（否则会被打进 pck）。

自检：0 编译错误；完整构建部署 pck `72D1B061` / dll `FD7F71F7`；启动 22/22 补丁、无异常、无缺失文案；
pck 核验：5 张新卡图 + 2 套新能力图标 + 新键均在，旧图/旧图标/旧键全部消失。

---

## 73. 2026-12-04（二）新卡「禁锢」「无动于衷」+ 复奏耗能 +2

### 73.1 禁锢 `Imprison`（0 费 · 稀有 · 技能 · 单体敌人）

design：`目标敌人失去2（3）点力量、2（3）点敏捷。`（**永久**，不是当回合移除）

- 直接用原版能力：`PowerCmd.Apply<StrengthPower>(ctx, target, -2m, …)`、
  `PowerCmd.Apply<DexterityPower>(ctx, target, -2m, …)`；
  两者都 `AllowNegative => true`，负层数即"永久降低"，且 `GetTypeForAmount`
  会把负数值显示成**减益**（红图标）；
- 减敏捷对格挡的作用：`DexterityPower.ModifyBlockAdditive` 覆盖"该生物自己获得的、
  带 `Move` 且非 `Unpowered` 的格挡" ⇒ 怪物防御意图实际少拿格挡，
  `Hook.ModifyBlock` 末尾 `Math.Max(0, …)` 保证最低到 0；
- 变量 `PowerVar<StrengthPower>(2)` / `PowerVar<DexterityPower>(2)`，升级各 +1 → 3。

### 73.2 无动于衷 `Apathy`（1 费 · 稀有 · 技能 · 自身）

design：`获得1（2）层缓冲。本回合内你的攻击牌耗能增加1费。`

- **缓冲**用原版 `BufferPower`（抵挡下一次失去生命），升级 1 → 2 层；
- 代价用新能力 `ApathyPower`（`Powers/ApathyPower.cs`）：
  - `PowerType.Debuff`（算负面效果）、`PowerStackType.Counter`；
  - `TryModifyEnergyCostInCombat`：拥有者自己的**攻击牌**费用 +1
    （照抄原版「借来的时间」`BorrowedTimePower`）；
  - 叠层/持续（用户明确）：打一次叠 1 层，描述"你的攻击牌耗能增加1费，持续 n 回合"，
    **拥有者回合结束时掉 1 层**（`PowerCmd.TickDownDuration`，归零自动移除）；
  - 悬停 `HoverTipFactory.ForEnergy(this)`；图标占位 `apathy_power.png/_big.png`。

### 73.3 复奏 `Reprise`：被附魔卡耗能 +2

design：`（复奏：这张牌获得重放2，其耗能增加2[能量图标]。）`

- `OnEnchant()` 里 `Card.EnergyCost.UpgradeBy(+2)` —— 与「特兹卡塔拉的余烬」
  （把费用改成 0）同一套写法，改的是**基础费用**，所以卡组/牌堆界面也显示 +2；
- 读档时 `ModifyCard()` 会重跑 `OnEnchant`，基础费用先按 canonical 重建再 +2，不会叠两次；
- 文案（`enchantments.json`）：`这张牌获得重放2，其耗能增加2费。`（zhs/eng 已更新；
  zht/jpn 仍是旧描述，等本地化团队同步）。

### 73.4 其它

- 「启示」文案按 design 改为"耗能减少 **1费**"（原来是能量图标写法）。
- 能力图标 `apathy_power` 目前是占位图（脚本 `reference/tools/make_apathy_assets.py`）。
- 卡图：`Imprison.png` / `Apathy.png` 为用户提供。

自检：0 编译错误；部署 pck `2B239C5B` / dll `FD439E54`；启动 22/22 补丁、无异常、无缺失文案；
pck 核验两张新卡图、能力图标、新文案/新键均在包内。README 卡牌数 93。

---

## 74. 2026-12-04（三）文案规范：费用用能量图标；无动于衷不挂同名解释

### 74.1 费用一律用能量图标

用户规范（复述已有约定）：**设计文档里写"费"的地方，游戏内文案一律用能量图标**。
本轮把新写的文案全部换成 `{energyPrefix:energyIcons(1)}`：

| 位置 | 新文案 |
|---|---|
| 启示 `WIZARD-INSPIRATION` | `…耗能减少1{energyPrefix:energyIcons(1)}。` |
| 无动于衷 `WIZARD-APATHY` | `…耗能增加1{energyPrefix:energyIcons(1)}。` |
| 无动于衷能力 `WIZARD-APATHY_POWER` | `…耗能增加1{energyPrefix:energyIcons(1)}…`（描述 + smart） |
| 复奏 `WIZARD-REPRISE` | `…其耗能增加{CostPenalty}{energyPrefix:energyIcons(1)}。` |

英文同步：`reduced by 1 {energyPrefix:energyIcons(1)}` /
`cost an additional {energyPrefix:energyIcons(1)}`（照原版「借来的时间」句式）。

图标格式（`EnergyIconsFormatter`）：`energyIcons(n)` 在 n=1..4 时直接重复 n 个图标、
>4 时显示"N"+1 个图标；所以数字由文案自己写、后面跟 `{energyPrefix:energyIcons(1)}`
（同「流火」`减少1{energyPrefix:energyIcons(1)}`）。

### 74.2 ⚠️ 一张卡不挂"与它同名效果"的解释（老约定）

「无动于衷」原先挂了 `HoverTipFactory.FromPower<ApathyPower>()`（同名减益），
按用户规范**移除**（同「凝神」「回忆」「水银」口径）。
现在它的悬停只剩：`BufferPower`（缓冲）+ 能量图标。

自检：0 编译错误；部署 pck `A48756D9` / dll `540EF1D0`；启动 22/22 补丁、无 LocException/缺失文案；
pck 核验：三处能量图标新文案在、旧"减少1费"已消失。

---

## 75. 2026-12-04 发布 v0.6.6（禁锢 / 无动于衷 + 启示/魔力爆发/永恒回响）

### 75.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.6` |
| `Wizard.dll` | MD5 `973E0068`（393,728 B） |
| `Wizard.pck` | MD5 `9EE9476B`（184,495,364 B） |
| `Wizard.json` | MD5 `2827DA3C` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，16:02 更新，file_size **322,193,547 B**（≈307.3 MB，含 B 包） |
| 简介 | **7,734 B** / 8000 |
| GitHub Release | v0.6.6（zip 仅 dll/json/pck） |

### 75.2 简介改动

- 卡牌数量：`84 → 87`（「可抽池」口径 = WizardCardPool 87 张；总卡牌类 93）。
- 「新增卡牌」追加：禁锢 / Imprison、无动于衷 / Apathy。
- 「平衡性调整」：**替换**旧的永恒回响条目（原来写"升级降费"）为新口径
  （升级给保留 + 复奏 +2 费），并追加启示、魔力爆发两条。
- 为控字数删掉「新增卡牌」里旧的 5 对（煅烧/烟花/不灭/火花/魔刃），
  现在该节只剩本次两张（7,734 B，余量 266 B）。
- 备份：`WizardWorkspace/workshop.json.v066`

### 75.3 本版包含的改动（v0.6.5 → v0.6.6）

- 新卡：禁锢 `Imprison`、无动于衷 `Apathy`（+ `ApathyPower` 占位图标）；
- 复奏 `Reprise`：`OnEnchant` 里 `Card.EnergyCost.UpgradeBy(+2)`（基础费用永久 +2）；
- 启示：获得 1 费 → 选中牌下次打出前耗能 -1；文案改能量图标；
- 魔力爆发：费用固定 2、基础带「消耗」、升级移除；
- 永恒回响：升级改为获得「保留」（`AddKeyword`），不再降费；
- 五张卡改名（脆化/结晶/置换/煅烧/魔力凝聚，含关联能力）；
- 无动于衷悬停去掉同名解释（一张卡不解释同名效果）。

---

## 76. 2026-12-05 心流：X 段格挡分别结算（附魔/敏捷每段都吃）

**现象**（用户报告）：心流附魔「灵巧」Nimble 后卡面从「6X」变「8X」，
但实际只多 +2 格挡（6X + 2），而不是每段都 +2（8X）。

**根因**：`MindFlow.OnPlay` 原来是 `GainBlock(系数 × X)` 一次性结算 ——
`Hook.ModifyBlock` 只跑一次，`Nimble.EnchantBlockAdditive` 自然只加一次；
而卡面 `BlockVar.UpdateCardPreview` 是对**系数**跑 `Hook.ModifyBlock`
（6 → 8），文字再乘 X ⇒ 预览口径是"每段 +2"。

**修法**：改成 `for i in 0..X` 每段 `GainBlock(系数, ValueProp.Move, cardPlay)`：

- 每段都过一遍 `Hook.ModifyBlock` ⇒ 附魔加算（灵巧）、敏捷、脆弱等
  与卡面「8X / 9X」完全一致；
- 第一段正常演出、其余 `fast: true`，避免 X 大时播 X 次动画。

自检：0 编译错误；部署 pck `5CABAD9D` / dll `947ACEA5`；启动 22/22 补丁、无异常。
待实机验证：X=3 + 灵巧 ⇒ 24 格挡（8×3），升级后 27（9×3）。

---

## 77. 2026-12-06 四项平衡调整

1. **魔力爆发 `ManaBurst`**：不再有「消耗」；**升级前后都带「虚无」Ethereal**，升级改为**降 1 费**（2 → 1）。
   实现：`CanonicalKeywords => [CardKeyword.Ethereal]`，`OnUpgrade() => EnergyCost.UpgradeBy(-1)`。
2. **薪柴 `Kindling`**：每次火焰伤害增加的燃烧层数 **1(2) → 2(3)**。
   实现：`new PowerVar<KindlingPower>(2m)`（升级仍 +1）；文案用 `{KindlingPower:diff()}` 自动跟随。
3. **复奏 `Reprise`**：被附魔卡耗能增加 **2 → 1**。
   实现：`CostPenalty = 1`（`OnEnchant` 里 `EnergyCost.UpgradeBy(CostPenalty)`）；
   附魔文案用 `{CostPenalty}` 自动跟随。
4. **置换 `Displace`**：稀有度 **罕见 → 普通**（`CardRarity.Uncommon → Common`）。

自检：0 编译错误；部署 pck `5713DC4B` / dll `BC460E6D`；启动 22/22 补丁、无异常。
待实机验证：魔力爆发升级后 1 费且带虚无；薪柴基础 2 层；复奏 +1 费；置换出现在普通稀有度。

---

## 78. 2026-12-06 新卡「狂澜 / Maelstrom」

design：`狂澜 - 6 - 稀有 - 攻击 依次造成10（13）点火焰伤害、10（13）点雷电伤害、10（13）点寒冰伤害。所有敌人具有的负面效果每有1种类，此牌的耗能减少2费。`

`Cards/Maelstrom.cs`：

- **三段伤害** = 三条独立 `DamageCmd`，各自带 `SpellProps.For(Fire/Lightning/Ice)`
  （火焰段吃寒冷、雷电段吃超导、寒冰段吃冰系加成）；
  第一段正常演出，后两段 `WithNoAttackerAnim()`（照「弹射」）。
- **三个 DamageVar**（`Damage` / `Lightning` / `Ice`，各 10，升级各 +3 → 13），
  卡面三段数字分别预览各自流派的加成。
- **动态费用**：卡牌覆写 `TryModifyEnergyCostInCombat`
  （同原版「抉择之肢」/「终曲」）——统计**所有存活敌人**身上 `PowerType.Debuff`
  的**种类数**（按 `PowerModel.Id` 去重），每种 -2 费，`Math.Max(0, …)` 保底；
  引擎支付与显示都走这个钩子，所以卡面费用实时变化。
- **活力**：与「弹射」同一处理 —— 出牌时记下活力，后两段手动补同一份
  （原版活力在第一段 `AfterAttack` 就扣光）。
- 文案：`WIZARD-MAELSTROM.*`（zhs/eng）；耗能改用能量图标。
- README 卡牌数 94。

自检：0 编译错误；部署 pck `8A88CDDA` / dll `8C3DF3C7`；启动 22/22 补丁、无异常；
pck 核验卡图/文案/键均在包内。待实机验证：敌人负面效果种类数 ×2 的减费显示与实际支付一致；
三段伤害顺序与流派加成正确。

---

## 79. 2026-12-07 修复：负力量/负敏捷不算「负面效果」的统计

**现象**（用户报告）：「禁锢」给的**负力量 / 负敏捷**不被「狂澜」「魔力汲取」等
"数负面效果种类"的效果认作负面状态。

**根因**：这些地方用的是静态 `power.Type == PowerType.Debuff`。
但 `StrengthPower` / `DexterityPower` 是 `AllowNegative` 的 **Buff**，
静态 `Type` 永远是 `Buff` —— 只有 **`GetTypeForAmount(带符号 Amount)`**
才会把负数判成 `Debuff`（引擎 UI 上红框用的也是同一判据）。

**修法**：`DebuffUtil` 新增统一判据：

```csharp
public static bool IsDebuff(PowerModel power)
    => power.GetTypeForAmount(power.Amount) == PowerType.Debuff;
```

替换全部"数种类"的调用点：

| 文件 | 用途 |
|---|---|
| `Cards/ManaDrain.cs` | 魔力汲取：目标身上负面种类数 → 能量 |
| `Cards/LightningFall.cs` | 降雷：所有敌人负面种类数 → 额外结算次数 |
| `Cards/Maelstrom.cs` | 狂澜：所有敌人负面种类数 → 费用 -2/种 |
| `Cards/SterilizeByFire.cs` | 高温消毒：移除自身负面效果 |
| `Powers/AncientFragmentPower.cs` | 远古残章：目标负面种类数 → 伤害乘区 |

另外 `Powers/OmniscientFormPower.cs` 的"这次施加是不是负面"改为
`power.GetTypeForAmount(amount) != PowerType.Debuff`（按**本次施加量**判），
负力量/负敏捷现在也会被「全知形态」计入"本回合新给过的负面种类"。

（`CurseTablet` / `Maleficarum` / `MagusRobePower` 早已用 `GetTypeForAmount(amount)`，无需改。）

自检：0 编译错误；部署 pck `564E1AB0` / dll `467994FE`；启动 22/22 补丁、无异常。
待实机验证：禁锢后狂澜费用按 +2 种负面下降；魔力汲取多给 2 能量；降雷多结算 2 次。

---

## 80. 2026-12-07 雷电关键词配色：blue → purple

**结论（用户问：blue 与 purple 之间有没有合法颜色）**：没有。

- 本地化里合法的颜色标签只有 8 个（`MegaCrit.Sts2.Core.RichTextTags` 的 `RichText*.cs`）：
  `aqua #2AEBBE` / `blue #87CEEB` / `gold #EFC851` / `green #7FFF00` /
  `orange #FFA518` / `pink #FF78A0` / `purple #EE82EE` / `red #FF5555` / `yellow #FFFA72`；
- `StsColors.darkBlue #67AEEB` 存在，但**没有对应的 RichText 标签类** ⇒ 文案里用不了；
- 原版文案也没有任何 `[color=...]` 十六进制写法（0 处），所以不走自定义色。

按用户指令"没有就换成 purple"，把**雷电**相关关键词从 blue 改成 purple：

| 语言 | 替换 |
|---|---|
| zhs | `[blue]雷电伤害[/blue]` / `[blue]雷电[/blue]` → purple（20 处） |
| eng | `[blue]Lightning damage[/blue]` / `[blue]Lightning[/blue]` → purple（20 处） |
| zht | `[blue]雷電傷害[/blue]` / `[blue]雷電[/blue]` → purple（19 处） |
| jpn | `[blue]雷[/blue]` → purple（19 处） |

（zht/jpn 只动了颜色标签，未改文字。）
**寒冰伤害**仍是 blue，未受影响。

自检：0 编译错误；部署 pck `5EC02131` / dll `47BB5DF7`；启动无 LocException。

---

## 81. 2026-12-07 雷电关键词配色：purple → aqua

用户最终定稿：所有语言的「雷电伤害」关键词用 **aqua**（`#2AEBBE`）。

| 语言 | 替换 |
|---|---|
| zhs | `[purple]雷电伤害[/purple]` / `[purple]雷电[/purple]` → aqua |
| eng | `[purple]Lightning damage[/purple]` / `[purple]Lightning[/purple]` → aqua |
| zht | `[purple]雷電傷害[/purple]` / `[purple]雷電[/purple]` → aqua |
| jpn | `[purple]雷[/purple]` → aqua |

代码注释（DoubleRicochet / Maelstrom）里的同色文本也同步为 aqua。
终态复查：四语言中雷电关键词 blue/purple 均为 0，aqua 为 20/20/19/19。
**寒冰伤害**仍为 blue，未受影响。

自检：0 编译错误；部署 pck `105989D4` / dll `653AD7C6`；启动无 LocException。

---

## 82. 2026-12-06 纵火狂偶发双倍活力：加去重兜底 + 诊断

**现象**（用户报告）：纵火狂有时一次施加燃烧给 **12** 点活力（应为 6），
在"低层数→高层数"和"高层数→低层数"两种施加下都可能出现。

**排查**：

- 现有唯一给活力的地方就是 `PyromaniacPower.OnBurnApplied`（全仓库仅此一处
  `Apply<VigorPower>`），因此双倍 = **同一次 BurnApplied 事件被响应了两次**；
- `SpellCmd.ApplyBurn` 对**一次调用**只 `RaiseBurnApplied` 一次；
  `PyromaniacPower.AfterApplied` 用 `-=` / `+=` 幂等订阅；
- 最可疑的是**读档/恢复（用户日志里有大量 QuickLoad）**：旧能力实例的
  **static 事件订阅**不会被清理，若恢复后其 `Owner` 与新实例是同一个 Creature，
  两个实例会同时响应同一次施加 ⇒ 活力翻倍。

**本次改动**（两层防御 + 诊断）：

1. `PyromaniacPower.AfterApplied`：先 `PurgeStaleSubscriptions()` ——
   清掉**同 Owner** 的其它纵火狂实例订阅；
2. `PyromaniacPower.OnBurnApplied`：`IsLiveInstance()` 检查
   （`Owner.GetPower<PyromaniacPower>()` 必须是自己），陈旧实例直接跳过；
3. `WizardEvents.RaiseBurnApplied`：派发前按 **Owner 引用去重**，
   同一 Owner 只保留最后一个纵火狂订阅者（多人各自 Owner 不同，不受影响），
   发生去重时打 WARN；
4. 诊断日志：每次真的给活力打
   `[Wizard/纵火狂] 给予活力 N（本次施加 M 层燃烧，target=…）`。

自检：0 编译错误；部署 pck `ED6CF80B` / dll `A45AC87E`；启动无异常。
**待验证**：请用户复现后查看日志 —— 若出现「同 Owner 的重复订阅」WARN，
说明根因即订阅泄漏；若每次施加都只有一条「给予活力」但仍观察到翻倍，
则需进一步查（例如多目标/多段施加本身算多次的设计口径问题）。

---

## 83. 2026-12-06 发布 v0.6.7（狂澜 + 魔力爆发改版）

### 83.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.7` |
| `Wizard.dll` | MD5 `A28D6D79`（398,336 B） |
| `Wizard.pck` | MD5 `F1971E86`（186,745,060 B） |
| `Wizard.json` | MD5 `169BF511` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，23:06 更新，file_size 324,447,851 B（≈309.4 MB，含 B 包） |
| 简介 | **7,855 B** / 8000 |
| GitHub Release | v0.6.7（zip 仅 dll/json/pck） |

### 83.2 简介改动

- 卡牌数量 87 → **88**（可抽池口径；总卡牌类 94）。
- 「新增卡牌」追加 **狂澜 / Maelstrom**。
- 「平衡性调整」**重写魔力爆发**条目为新口径（虚无 + 升级降费）。
- 为控字数删掉最旧的 3 对平衡条目（屏蔽 / 火刑 / 书签）。
- 其它改动（薪柴 / 复奏 / 置换 / 各类修复）按要求**不在简介里提及**。
- 备份：`WizardWorkspace/workshop.json.v067`

### 83.3 本版包含的改动（v0.6.6 → v0.6.7）

- 新卡：狂澜 `Maelstrom`（三段不同流派伤害 + 按敌人负面种类动态减费 + 活力三段共享）；
- 魔力爆发：移除消耗、带虚无、升级降 1 费；
- 薪柴 2(3)、复奏 +1 费、置换普通；
- 心流 X 段格挡修复；负力量/负敏捷算负面（DebuffUtil.IsDebuff）；
- 雷电关键词 aqua；纵火狂去重兜底与诊断日志。

---

## 84. 2026-12-11 适配原版 0.115.0：燃烧血条预测黄条失效

**现象**（用户报告）：原版更新后，燃烧的"下一回合预计伤害"黄条消失。

**原因**（重新反编译 `sts2.dll` 确认，版本 `v0.115.0`，commit `5b7e59a8`）：

- 原版改了 `Hook.ModifyHpLost` 的签名：新增 `DamagePreviewTiming timing` 参数（在 `HpLossHookPhase` 之前）：

```csharp
// 0.115.0
Hook.ModifyHpLost(IRunState runState, ICombatState? combatState, Creature target,
    decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource,
    DamagePreviewTiming timing, HpLossHookPhase phases, out IEnumerable<AbstractModel> modifiers)
```

- 我们旧版（按 0.107 编译）的 `BurnPower.PredictTriggerDamage` 仍按旧签名调用
  ⇒ 运行时会抛 `MissingMethodException`（JIT 解析方法体时就会抛出，**不在**我们自己的
  try/catch 覆盖范围内）⇒ BaseLib 的 `HealthBarForecastRegistry.AppendTypedSegments`
  捕获异常后**跳过该来源的全部段** ⇒ 黄条消失（日志里会有
  `[HealthBarForecast] Source ... failed` 的 WARN）。
- `NHealthBar` 本身在 0.115.0 **没有任何变化**（已 diff 新旧反编译源码确认），所以不是
  BaseLib 的 UI 补丁失效。

**修法**：给 `Hook.ModifyHpLost` 调用补上 `DamagePreviewTiming.Poison`
（燃烧与毒伤同属"目标回合开始时结算的 DoT"，原版毒伤预览也是 `DamagePreviewTiming.Poison`；
`HardenedShellPower` 只在 Poison 预览下按整层甲封顶，与燃烧实际结算时机一致）。

**反编译树更新**：旧的 `reference/decompiled/game` 改名 `game-2026-11-13` 留档，
新解出的 0.115.0 树放到 `reference/decompiled/game`（以后 diff 都以它为准）。

自检：重新编译 0 错误；部署 pck `5FF50092` / dll `49B1D97C`；启动 22/22 补丁、无异常
（BaseLib 3.4.9 的 287 个补丁也 0 failed）。
待实机验证：燃烧目标血条上重新出现黄色预测段，且数值与下一回合实际掉血一致。

---

## 85. 2026-12-11 发布 v0.6.8（燃烧伤害预测修复）

### 85.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.8` |
| `Wizard.dll` | MD5 `625DA87B`（398,336 B） |
| `Wizard.pck` | MD5 `11A1AC2B`（186,745,476 B） |
| `Wizard.json` | MD5 `556A5268` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，21:46 更新，file_size 324,448,267 B（≈309.4 MB，含 B 包） |
| 简介 | **7,883 B** / 8000 |
| GitHub Release | v0.6.8（zip 仅 dll/json/pck） |

### 85.2 简介改动

- 仅「问题修复」加一条（中英）：
  `修复了「燃烧」的伤害预测效果失效的问题。`
- 为控字数删掉最旧的 1 对平衡条目（炽焰术）。
- 备份：`WizardWorkspace/workshop.json.v068`

### 85.3 版本内容

- 适配原版 **0.115.0**：`Hook.ModifyHpLost` 新增 `DamagePreviewTiming` 参数，
  燃烧血条预测（黄条）恢复；详见 §84。

---

## 86. 2026-12-12 修复：远古残章错误放大了遗物的固定伤害

**现象**（用户报告）：「水蓝之心」的 3 点伤害会吃到「远古残章」的增伤乘区。

**根因**：`AncientFragmentPower.ModifyDamageMultiplicative` 只判了
`dealer == Owner`，没排除 `ValueProp.Unpowered`。
「水蓝之心」用 `CreatureCmd.Damage(..., ValueProp.Unpowered, ...)` 造成**固定 3 点**伤害，
原版语义里 `Unpowered` = "不受加算"（力量/活力），也应当**不被任何增伤乘区放大**；
但我们的乘区对 Unpowered 也返回了 >1 的倍率。

**修法**：

```csharp
if (!props.IsPoweredAttack())   // Move 且 !Unpowered
{
    return 1m;
}
```

- 与「活力」「法术增益」等加算的判据一致（它们也是看 `IsPoweredAttack()`）；
- 顺带把**燃烧**（`Unpowered | Move`，无来源）也排除在乘区之外（它本来就是固定口径）；
- 卡牌/法术伤害（`Move` 且非 `Unpowered`）照常吃增伤。

自检：0 编译错误；部署 pck `4A63C22E` / dll `BF06A723`；启动 22/22 补丁、无异常。
待实机验证：有水蓝之心 + 远古残章时，遗物伤害稳定为 3 点（不再变成 4/5/…）。

---

## 87. 2026-12-12 新增两张多人专属卡 + 魔刃/狂澜 数值调整

### 87.1 倾囊 `TakeItAll`（1 费 · 罕见 · 技能 · 队友单体 · MultiplayerOnly）

design：`将2（3）张随机牌添加到一位其他玩家的手牌中。那些牌在下次打出前耗能减少1费。`

- 卡池 = **目标玩家自己角色的卡池**：
  `target.Character.CardPool.GetUnlockedCards(target.UnlockState, target.RunState.CardMultiplayerConstraint)`
  → `CardFactory.GetDistinctForCombat(target, poolCards, 2, CombatCardGeneration)`；
- 卡牌 owner = 目标 ⇒ `AddGeneratedCardsToCombat(..., PileType.Hand, **Owner**)`
  自动进**目标的手牌**；
- **creator 统一算打出者**（用户 2026-12-12 敲定）⇒ 打出者的催化/创世之柱响应，接收者不响应；
- 每张生成牌 `EnergyCost.AddUntilPlayed(-1)`（下次打出前耗能 -1，0 费保底）；
- **塞手牌不播特殊演出** ⇒ 不调 `CardCmd.PreviewCardPileAdd`。
- 升级 2 → 3 张。

### 87.2 超电磁炮 `Railgun`（0 费 · 稀有 · 攻击 · 单体敌人 · MultiplayerOnly）

design：`造成8（10）点雷电伤害。给予1（2）层随机负面效果。将这张牌的复制品加入所有其他玩家的抽牌堆。消耗。`

- 雷电伤害：`Move | SpellProps.For(Lightning)`；
- 随机负面：复用 `RandomDebuff.Pick(target, Rng.Niche)` + `RandomDebuff.Apply(...)`
  （与「孔雀之尾」同一套；优先目标还没有的种类）；
- 复制品：对每个存活队友 `CreateCloneForPlayer(mate.Player)` —— **完整克隆**，
  升级状态/附魔实例都原样保留（用户明确）；
- 加入 **抽牌堆**（`PileType.Draw`，随机位置）+ `CardCmd.PreviewCardPileAdd(result, 2.2f)`
  播飞牌动画（用户明确：抽牌堆要播、手牌不播）；
- **creator = 打出者**（同 Largesse/GlimpseBeyond/Outrage）；
- 自带「消耗」；升级 8→10、随机负面 1→2 层。

### 87.3 魔刃 / 狂澜

- 魔刃：伤害 5(6) → **7(8)**（有附魔时 ×3(5) 不变）。
- 狂澜：费用 6 → **7**；每段伤害 10(13) → **7(11)**；
  文案改为"所有敌人的每一种类负面效果使此牌的耗能减少 2"。

### 87.4 其它

- 新卡文案只加 zhs/eng（zht/jpn 回退英文，等本地化团队补）。
- README 卡牌数 96（可抽池 90）。
- 两张新卡 `MultiplayerConstraint => MultiplayerOnly`（单人局不进奖励/生成池）。

自检：0 编译错误；部署 pck `15F47125` / dll `65DB469B`；启动 22/22 补丁、无异常、无缺失文案；
pck 核验两张新卡图/文案在包内。
待实机验证（需双人局）：倾囊给目标职业牌 + 减费；超电磁炮复制品带着升级/附魔进队友抽牌堆并播飞牌动画。

---

## 88. 2026-12-12 发布 v0.6.9（多人卡 + 狂澜/魔刃 + 水蓝之心修复）

### 88.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.6.9` |
| `Wizard.dll` | MD5 `F89C61C5`（402,432 B） |
| `Wizard.pck` | MD5 `93812BA3`（190,577,988 B） |
| `Wizard.json` | MD5 `F71E95DC` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，17:07 更新，file_size 328,284,875 B（≈313.1 MB，含 B 包） |
| 简介 | **7,839 B** / 8000 |
| GitHub Release | v0.6.9（zip 仅 dll/json/pck） |

### 88.2 简介改动

- 卡牌数 88 → **90**（可抽池口径；总数 96）。
- 「新增卡牌」追加：倾囊 / Take It All、超电磁炮 / Railgun。
- 「平衡性调整」追加：狂澜（6→7 费、每段 10(13)→7(11)）、魔刃（5(6)→7(8)）；
  并顺手把「新增卡牌」里 v0.6.7 的狂澜旧条目数值同步成新口径。
- 「问题修复」追加：水蓝之心 × 远古残章 伤害异常。
- 为控字数删掉最旧的 6 对平衡条目（天火浩荡 / 永恒回响 / 纵火狂 / 交流电 / 回忆 / 修行）。
- 备份：`WizardWorkspace/workshop.json.v069`

### 88.3 版本内容

- 新增两张多人专属卡（倾囊 / 超电磁炮），实现细节见 §87；
- 魔刃 7(8)、狂澜 7 费 / 7(11)；
- 远古残章不再放大 `Unpowered` 固定伤害（水蓝之心修复，见 §86）。

### 88.4 联机验证结论（代码级，见 CONTEXT 外的调研）

- 水银对「倾囊」生成的牌会响应（creator = 打出者），但受水银每回合名额限制；
- 超电磁炮复制品是完整克隆，升级/附魔（含迅速）原样保留；
  `EnchantInternal` 不会重跑 `OnEnchant`，不会二次加成。

---

## 89. 2026-12-13 修复：超电磁炮给自己也塞了复制品

**现象**（多人实机反馈）：「超电磁炮」卡面写"加入**所有其他玩家**的抽牌堆"，
实际却给包括打出者在内的所有玩家都加了一份。

**根因**：`CombatState.GetTeammatesOf(creature)` 的实现是
`GetCreaturesOnSide(creature.Side)` —— **包含自己**。
（原版 BladeSymphony / GlimpseBeyond / Outrage 用同一 API，因此它们连自己也算，
但那几张牌的文案本就写"所有玩家/队友"，与本牌"其他玩家"不同。）

**修法**：复制循环显式排除打出者：

```csharp
foreach (Creature teammate in combatState.GetTeammatesOf(Owner.Creature)
             .Where(c => c.IsAlive && c.IsPlayer && !ReferenceEquals(c, Owner.Creature)))
```

自检：0 编译错误；部署 pck `3AE13449` / dll `DB572C3D`；启动 22/22 补丁、无异常。
待实机验证：双人局打出超电磁炮，只有队友抽牌堆多出复制品，打出者自己不会。

---

## 90. 2026-12-13 design.md 数值微调（6 处）

| 卡 | 旧 | 新 | 改动 |
|---|---|---|---|
| 决心 `Determination` | 灼伤加入**抽牌堆** | 加入**弃牌堆** | `PileType.Draw` → `PileType.Discard`；zhs/eng 文案同步 |
| 屏蔽 `Screen` | 格挡 7(10) | 7(9) | 升级 +3 → +2 |
| 雷光 `LightningBolt` | 8(10) 雷电 | 9(11) | `DamageVar(8)` → 9（升级仍 +2） |
| 击穿 `Puncture` | 7(9) 雷电 | 8(10) | `DamageVar(7)` → 8（升级仍 +2） |
| 白夜 `WhiteNight` | 虚弱 2(3)、寒冷 2(3) | 1(2)、1(2) | 两个 `PowerVar` 基础值 2 → 1（升级仍 +1） |
| 超电磁炮 `Railgun` | 8(10) 雷电 | 7(9) | `BaseDamage` 8 → 7（升级仍 +2） |

- 卡面数字都走 DynamicVar，**无需改 loc**（决心除外：抽牌堆→弃牌堆，zhs/eng 已改；
  zht/jpn 的旧文案等本地化团队同步）。
- 同步了 6 个文件的类注释数值。

自检：0 编译错误；部署 pck `6A1AEA7F` / dll `7656073F`；启动 22/22 补丁、无异常、无缺失文案。

---

## 91. 2026-12-13 发布 v0.7.0（超电磁炮修复）

### 91.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` → `0.7.0` |
| `Wizard.dll` | MD5 `E8629D1C`（402,432 B） |
| `Wizard.pck` | MD5 `6A7B3ECF`（190,577,924 B） |
| `Wizard.json` | MD5 `8F58E238` |
| `WizardAlt.pck` | MD5 `0E2B7376`（沿用，随条目上传） |
| 工坊 | item 3807136195，21:19 更新，file_size 328,284,811 B（≈313.1 MB，含 B 包） |
| 简介 | **7,890 B** / 8000 |
| GitHub Release | v0.7.0（zip 仅 dll/json/pck） |

### 91.2 简介改动

- **只**在「问题修复」追加一条（中英）：
  `修复了「超电磁炮」会给打出者自己也加入复制品的问题。`
- 按要求**不写**平衡性调整。
- 为控字数删掉最旧的 1 对平衡条目（伟大法袍）。
- 备份：`WizardWorkspace/workshop.json.v070`

### 91.3 版本内容

- 超电磁炮复制循环显式排除打出者（§89）；
- 同时包含 §90 的 6 处 design 数值微调（简介未提及）。

---

## 92. 2026-12-13 B 版美术：工坊的 WizardAlt.pck 陈旧导致新卡回退 A 版

**现象**（用户报告）：B 版美术下只有「无动于衷」卡图回退成 A 版；
`art_alt/Wizard/images/cards/Apathy.png` 与 `.import` 都在、`.godot/imported` 里也有 ctex。

**根因**：不是卡图丢失，而是**工坊条目里的 `WizardAlt.pck` 陈旧**。

| 位置 | 大小 / MD5 | 时间 |
|---|---|---|
| 上传器 `content\WizardAlt.pck`（= 工坊内容） | 137,304,004 B / `0E2B7376` | 11/26 19:34 |
| 本次重建的 `build\WizardAlt.pck` | 143,363,044 B / `2E189F15` | 12/13 |

- `art_alt` 一共 51 张 B 版卡图；
- 旧 B 包缺 **7 张**：`Apathy / Crystallize / Displace / Ember / LightTheLamp / Maelstrom / TakeItAll`
  （都是 11/26 之后新增或改名的卡）；
- 新 B 包缺 0 张。

原因：11/26 之后所有发布构建都带 `-SkipAltArt`（跳过 B 包重建），而发布步骤只把
`Wizard.dll / Wizard.pck / Wizard.json` 复制进 `content\`，**从未覆盖 `content\WizardAlt.pck`**
⇒ 工坊一直分发 11/26 的旧 B 包 ⇒ 新卡在 B 版下找不到 `res://Wizard/images/cards/<Name>.png`，
只能回退到主 pck 的 A 版卡图（旧卡图都正常，所以看起来"只有这张不对"）。

**修法**：

1. 完整重建 B 包（`build.ps1` 不加 `-SkipAltArt`）→ `2E189F15`，51/51 覆盖；
2. 把新 B 包复制进 `WizardWorkspace\content\` 并重新上传 v0.7.0 条目；
   线上 `file_size` 328,284,811 → **334,343,851 B**（+6,059,040 B，正好是 B 包增量）；
3. **流程加固**：`build.ps1` 出 B 包后自动同步到 `$UploaderDir`（`-SkipAltArt` 时不动作），
   日志出现 `✔ 已同步 B 包到发布内容目录` 才算发布就绪；`docs/ALT_ART.md` 已补这条坑。

自检：完整构建 0 错误；本地部署 dll `50041A86` / pck `E23B680F` / alt `2E189F15`；
工坊条目已重新上传（23:57），file_size 334,343,851 B。

---

## 93. 2026-12-18 ACT IV 规划可行性调研

用户把「新内容：ACT IV」写进 `docs/design.md`（工作区，未提交），要求先做全面可行性调研。
产出：**`docs/ACT4_FEASIBILITY.md`**（详细报告，含各点源码索引）。要点：

- **流程**：BaseLib `CustomActModel` 可做自定义幕+自定义 `ActMap`，但 `CustomActModel(4)`（Index=3）会进普通选幕
  ⇒ 用 Index=-1 的隐藏幕，满足条件时运行时 append 到 `RunState.Acts` 再 `EnterAct(3)`；
  `EnterAct` 不重新 GenerateRooms，要自己先准备 RoomSet/GenerateRooms；固定线性 `ActMap` 自己写
  （BlitzActMap 式单列；最后 Boss 要放在 `BossMapPoint`，第一场「领袖」若是真 Boss 还需 patch `CreateRoom`/图标）。
- **建筑师**：原版是**事件** `TheArchitect`（不是 Boss），最后选项回调私有 `WinRun`。在此按持通行证分流最自然；
  ⚠️ 不能在事件选项任务里直接 await `EnterAct`（`EventRoom.Exit → AwaitPendingOptionTasks` 会自锁），要延迟到下一帧。
- **旧门扉缔造者 = Doormaker**：v0.105.0 beta / v0.107.1 被删；本地三棵反编译树+archive 都无旧战斗代码/资源
  （只剩 run_history 图标与迁移注释 `MONSTER.DOOR`）。**必须拿旧构建才能"不做机制修改"地移植**，且它有多个重做版本要锁定。
- **回血**：源码找不到入幕自动回血（`RunManager.EnterAct`/`AfterActEntered` 无 Heal）→ 设计前提需确认，否则自己显式回血。
- **前置事件**：原版事件池无优先级；`WAR_HISTORIAN_REPY` 是 LanternKey 任务牌经 `ModifyNextEvent` 强制召出
  ⇒ Harmony postfix `Hook.ModifyNextEvent` 在 Act3+单人+未访问+结果不是 WarHistorian 时换自定义事件；多人必须显式
  `Players.Count==1`（IsShared=false 不是多人排除！现有 OceanUnknown/RulesHorror 注释的假设不准确）。
  四选项锁定=`OnChosen==null`；随机移除 5 筛 `IsRemovable`；LoseMaxHp；梦魇=mod `WIZARD-NIGHTMARE`（非原版 Nightmare=夜魇）；
  随机遗物 `PullNextRelicFromFront(Owner, Rng)`；通行证=Event 稀有度无效果遗物（素材在，缺图集/tres/loc/代码）。
- **三只异变体**：杀戮最简单；遗忘的「褪色」需自定义 Affliction（BaseLib 无 CustomAfflictionModel，引擎 ModelDb 自动注册 POC）
  或兜底 `ExhaustOnNextPlay`；死亡=最复杂（阈值用 `ModifyHpLostAfterOsty*`、状态置位放 AfterCurrentHpChanged/AfterDamageReceived；
  X/Y 用 Amount 偏移+DisplayAmount（Apply 0 no-op、Data 会在 clone 丢）；要处理重入、敌方回合内 SetMoveImmediate 被 Roll 跳过；
  **`SpellPowerPower` 缺 AllowNegative→需先加**；13 状态牌硬编码 StatusCardPool 13 类（运行时池被 mod Amnesia 变 14）；
  失忆同名两版要确认）。
- 报告中列出 14 条待策划确认口径（回血、门扉旧版来源、第一场是否真 Boss、阈值边界、Y 多层、X 生成口径、
  模仿累计、永久、褪色/失忆、多人等）。

---

## 94. 2026-12-18 ACT IV 调研第二轮：Doormaker 快照 + 口径回填

用户答复了第一轮问题并给出 Doormaker 快照来源；报告续写 **`docs/ACT4_FEASIBILITY.md` §7**（顶部加了「以 §7 为准」提示）。要点：

- **Doormaker 快照**：创意工坊 `3747565151`（门扉Mod，作者 万恶的捣蛋猫，1.0.0，说明“V0.103”）。
  已归档原包到 `reference/archive/doormaker-mod/source/`，解包到 `reference/archive/doormaker-mod/`，
  反编译到 `reference/decompiled/DoormakerMod/`。
  - `Doormaker`（HP 489/A8 512；开门前 999999999 血 + 无限符号；DRAMATIC_OPEN→HUNGER→SCRUTINY→GRASP 循环；伤害 30/35、24/26、10/11×2；力量 +3/+4）
  - `DoormakerBoss`（Boss 房；BossNodePath 图标；BGM act3_boss_queen）；
  - `HungerPower`→给攻击/技能牌挂 `Devoured`(附加消耗)；`ScrutinyPower` 禁止额外抽牌；`GraspPower`→给所有牌挂 `Weighted`(打出失能)；
    `Devoured`/`Weighted` 两个 Affliction + overlay/shader；4 张怪物图、3 个 Power 图标、地图 boss 图标等全在包里。
  - 0.115 需改：`AfterDeath` 多一个 `CardModel? source` 参数；其余所用 API 均在；旧 enum cast 数值都对得上；
    不要移植 GloryDoormakerPatch/ModEntry；改 BaseLib CustomMonster/CustomEncounter 注册、资源路径改 `res://Wizard/...`、loc 重挂。
- **入幕回血** 找到源码：`AncientEventModel.BeforeEventStarted` → `amount = MaxHp - CurrentHp; if HasAscension(WearyTraveler) amount *= 0.8m; CreatureCmd.Heal(..., playAnim:false)`。
  第 4 幕没有先古之民也要照同一公式给**每个玩家**回一次。
- **真 Boss 房 + 图标 + Boss 奖励**：用原版 **双 Boss** 通道 `ActMap.SecondBossMapPoint` / `ActModel.SecondBossEncounter` / `SetSecondBossEncounter`：
  Doormaker 放 BossMapPoint，Death 放 SecondBossMapPoint；`NMapScreen` 会画两个 NBossMapPoint（用 encounter 的 BossNodePath 图标），
  `NRewardsScreen` 第一 Boss 后 `ProceedFromTerminalRewardsScreen` 回地图、第二 Boss 后才 SetLocalPlayerReady；`CombatManager` 只认 SecondBossMapPoint 记 WinTime。
  ⚠️ 地图像素布局：`NMapScreen.SetMap` 把两 Boss 点写死在最顶（-1980/-2280）；本设计 Boss 在中间 → 要在 Backroom 的 SetMap 后 patch 重排坐标/线。
  ⚠️ `RewardsSet.WithRewardsFromRoom` 对最后一幕 Boss 抑制奖励 → 要给 Doormaker 奖励需补 patch（标准 Boss 房奖励=金+药水判定+3卡，不含遗物）。
- **阈值锁血**：SkulkingColony 的 20/回合上限就是 `HardenedShellPower`（`ModifyHpLostBeforeOstyLate` 截断 + AfterDamageReceived 累加 + BeforeSideTurnStart 清零）。
  死亡=动态阈值版：返回 `Math.Min(amount, CurrentHp - 阈值)`，本回合锁血；阶段 latch 不回流；下一回合切阶段；边界按 `<=`（HP≤592→二阶段；≤296→三阶段）。
  Y 伤害 = `Move|Unpowered` + dealer null（可格挡；Vulnerable/Thorns/FlameBarrier 都只认 IsPoweredAttack，不吃）。
- **口径回填**：Y=抓层数，Y+=层数后立刻打一次新 Y；杀戮同样「玩家给负面事件后 +1 力量」；X 只算玩家自己生成（怪塞的不算）、Ethereal 消耗也算；
  模仿整场共池（Strength+SpellPower，mod 的）；遗忘每回合 6 张 0–5 循环；失忆用 WIZARD-AMNESIA；
  13 状态 = Beckon,Burn,Dazed,Debris,Infection,Sadness,Slimed,Soot,Toxic,Void,Wither,Wound + WIZARD-AMNESIA（**去掉 FRANTIC_ESCAPE**）；
  **多人不排除**（IsShared=false → 每人自由选；撤销上轮 Players.Count==1 的建议）；第4幕门槛 = **全员持 ThePass**；
 - 入口建议：最后选项持证走 `ActChangeSynchronizer.SetLocalPlayerReady()` → `EnterNextAct` 判 `VictoryRoom(TheArchitect)+全员持证+无 Backroom` → append Backroom 并 EnterAct(3)；
   Act4 Death 后同路径 `State.Act is Backroom` → `RunManager.WinRun()`（单人同一条路，需实机）。
 - 待定：本回合边界、Doormaker 显示名范围、Boss 奖励内容、模仿只计正向、临时力量到期、Artifact 计数等（报告 §7.8 7 条）。

---

## 95. 2026-12-18 ACT IV 工程路线规划 + 英文名/素材落位

- 产出 **`docs/ACT4_IMPLEMENTATION_PLAN.md`**：命名冻结、目标架构、里程碑 M0–M6、M1 最小核心任务清单、风险登记。
- **命名冻结（来自用户美术素材/art prompt）**：`VariantDemiseBoss`（`WIZARD-VARIANT_DEMISE_BOSS`）
  → 地图 `src/Wizard/images/map/placeholder/wizard-variant_demise_boss_icon.png`（352×300）+
  顶栏/历史 `src/Wizard/images/ui/run_history/wizard-variant_demise_boss.png`（88×88）；
  三只怪 `VariantSlaughter` / `VariantOblivion` / `VariantDemise`；遗物 `ThePass`（`the_pass.png`）；Act `Backroom`。
- 已把 `art/wizard-variant_demise_boss_icon.png`、`art/wizard-variant_demise_boss.png` 抄进正确路径；
  缺的 `_outline` 用 alpha 剪影生成占位（`…_icon_outline.png` 352×300、`…_outline.png` 88×88）。
- **用户新口径**（见 CONTEXT 94/规划 §3）：锁血每 side turn 重置、但「不死」X>0 的锁 1 血持续；
  模仿只计正向、临时力量也触发且不回扣；标准 Boss 房奖励；Doormaker 显示名全改占位名；
  13 状态池按新清单；Artifact 不落地不计、玩家给自身不计；**Doormaker 不上顶栏小图标，顶栏只显示 VariantDemiseBoss**。
- 路线：**M1 最小核心竖切**（事件+通行证 → 建筑师持证分流 → 隐藏 Backroom/5 节点地图/双 Boss（占位遭遇）→ 入幕回血 → WinRun）
  先走通；再 M2 精英战（杀戮+遗忘）→ M3 最终 Boss（死亡）→ M4 Doormaker 移植 → M5 UI/奖励/图标 → M6 回归发布。
- 本轮只做 M0 的素材落位 + 规划；**未开始 M1 代码**。

---

## 96. 2026-12-18 M1 最小核心竖切落地（编译/启动自检通过）

用户又给了 `art/backroom_background.png`（→ `src/Wizard/images/backgrounds/backroom_background.png`）、首事件图
`events/tickets_machine.png`、以及 `variant_demise.png`（1024×512，三阶段），并让开始 M1。

### 96.1 新增代码/资产

- `src/Scripts/Relics/ThePass.cs`（Event 稀有度无效果）；`relics.json` + relic 图集在末尾补了第 11 格
  （atlas 850×85→935×85，新 `the_pass.tres` / `the_pass_outline.tres`）。
- `src/Scripts/Events/TicketsMachine.cs`（事件内部名=艺术图定的 **TicketsMachine**）：4 选项 + 锁定（IsLocked=无回调）；
  `IsAllowed => false`（不进普通随机池，靠 hook）；本地化占位（zhs/eng）。
- `src/Scripts/Patches/Act4FlowPatches.cs`：3 个 Harmony 补丁 ——
  `Hook.ModifyNextEvent` postfix（Act3 + 未访问 + 非 WarHistorian → TicketsMachine）；
  `RunManager.WinRun` prefix（TheArchitect 最后继续、全员持 ThePass → SetLocalPlayerReady 并返已完成 Task）；
  `RunManager.EnterNextAct` prefix（ Architects → append Backroom+回血+EnterAct(3)；Backroom 后 → WinRun）。
- `src/Scripts/Acts/Backroom.cs`（CustomActModel, base(0)→Index=-1 隐藏幕；AllAncients/AllEvents/GenerateAllEncounters 空；
  map/rest 背景暂复用 glory）；`BackroomMap.cs`（Starting→Boss(Doormaker占位)→Rest→Shop→Elite→SecondBoss(VariantDemiseBoss占位)，
  单线；两 Boss 不在 Grid）。
- `src/Scripts/Encounters/VariantDemiseBoss.cs`、`VariantEliteEncounter.cs`、`Act4PlaceholderDoormakerEncounter.cs`
  （M1 占位，全借用 VolcanicBeast 当木桩；IsValidForAct=false）。
- `src/Scripts/Acts/Act4Flow.cs`（state 反射访问；AllPlayersHavePass=全 `Player.Relics is ThePass`；造 Backroom + RoomSet
  [Boss=Act4PlaceholderDoormaker…, SecondBoss=VariantDemiseBoss, elite=VariantElite…]；入幕回血失血×1 / A2 ×0.8 每玩家）。
- loc：新增 zhs/eng `acts.json`（WIZARD-BACKROOM）；events/relics/encounters 条目。
- 素材：`variant_demise.png` 按三阶段裁成 `variant_demise_phase1..3.png`（512×512，按 alpha 列窗口 0-352/352-656/656-1024 居中）；
  `tickets_machine.png` 作为事件立绘；backroom 背景已放但 M1 未接线（M5）。
  （原 variant_*.png / the_pass*.png 也一并纳入本次提交。）

### 96.2 自检

- `dotnet build` 0 errors（仅 nullable Owner/等 warning，与既有事件一致量级）。
- `build.ps1 -SkipAltArt -NoCommit` → pck `BBC5D60C` / dll `38C0462C`。
- 启动：**25/25 补丁成功**（原 22 + Act4EventInjectionPatch / Act4ArchitectGatePatch / Act4EnterNextActPatch），
  BaseLib 载入 ACT.WIZARD-BACKROOM，无 Missing localization / Exception。
- ⚠️ **实机流程尚未验证**（需 dev console 给 ThePass 或打一条 Act3 存档）：
  事件出现/选项、建筑师投票 → EnterNextAct 分支、入幕回血、5 节点、两 Boss Placeholder 战、WinRun、读档。
- M1 已知临时：地图上两 Boss 点位置/顶栏双 Boss 图标原版 double-boss 行为（M5 修）；休息处/商店原版文案；
  Boss 奖励仍被抑制（M5 开）；三怪与 Doormaker 都是 VolcanicBeast 占位。

### 96.3 修改的文件

见本次 commit（new: Acts/*, TicketsMachine, ThePass, 3 encounters, Act4FlowPatches, acts.json, 新图与 .import/.uid；
modified: relic atlas 2 张、zhs/eng events|relics|encounters、ACT4_IMPLEMENTATION_PLAN 命名改 TicketsMachine）。
未动用户 WIP：docs/design.md / docs/local / localization jpn|zht 等。

---

## 97. 2026-12-18 ACT IV M1 首测修复（地图排版/起始点/图标/读档）

用户实测反馈：事件正常；建筑师台词未改（确实没做，M1 不含自定义台词）；隐藏层节点线太长/画出地图外；
第一个节点是「?」图标，点进去黑屏。

### 97.1 根因（从 godot.log 确认）

- **黑屏 = 起始点 Unassigned**：进入 Act4 后 VisitedMapCoords 为空 → NMapScreen 把 StartingMapPoint（Unassigned）设为 Travelable；
  玩家点的「?」其实是起点 (3,0)，RollRoomTypeFor(Unassigned)=RoomType.Unassigned → CreateRoom 抛
  `Unexpected RoomType: Unassigned`（MoveToMapCoordAction (3,0) 异常）。
- **图标缺失**：我们没覆写 `BossNodePath` / `CustomRunHistoryIconPath`：EncounterModel 默认去找
  `res://animations/map/wizard-…_node_skel_data.tres(.png/_outline.png)` 与 `res://images/ui/run_history/wizard-…png`
  （都错路径），所以 Boss 节点显示 `?`，并有一串 Failed to load resource。
- **地图排版**：NMapScreen.LayOutPoints 公式面向 13+ 行标准图；我们只有 4 个 grid 点 → 行距极大，且双 Boss 点被原版写死在最顶
  (-1980/-2280 * spacingScale)，线跨越整图。
- **可走性硬编码**：NMapScreen.RecalculateTravelability 在双 Boss 模式下：第一 Boss 后直接 SecondBoss travelable；
  Grid 最后一行后直接 BossMapPoint travelable —— 与「Boss → Rest → Shop → Elite → SecondBoss」流程不符。
- **读档崩（新发现）**：实测读档 `RoomSet.FromSave` ArgumentNullException (source)：RoomSet 的 events / normalEncounters
  为空 → SerializableRoomSet 两个 list 因 `SaveIfNotCollectionEmptyOrNull` 被 JSON 省略 → 读档为 null → `.Select` 崩。

### 97.2 修复（`Act4UiPatches.cs` + 修改）

- 新增 `Act4StartingRoomTypePatch`：Backroom 里 `RollRoomTypeFor(Unassigned)` → RoomType.Map；
  `Act4Flow.EnterBackroomAsync` 在 EnterAct(3) 后自动 `EnterMapCoord(StartingMapPoint.coord)`（走一次空 MapRoom）：
  起点记入 visited，其子节点（BossMapPoint=Doormaker）成为 travelable。存档含起点后读档也能走同一路径。
- 新增 `Act4MapTravelabilityPatch`（postfix RecalculateTravelability）：BackroomMap 全部按 Children 算可走性
  （visited→Traveled；最后一个 visited 的 children → Travelable；无 visited 时起点 travelable）。
- 新增 `Act4MapLayoutPatch`（postfix NMapScreen.SetMap）：Backroom 自定义紧凑竖排（中心坐标）：
  Start (0,420) → Boss (0,245) → Rest (0,65) → Shop (0,-125) → Elite (0,-315) → SecondBoss (0,-500)；
  清掉旧线（_pathsContainer 子节点 + _paths）并用私有无参 DrawPaths 重建；已走路径的 Modulate/Scale 重上色。
- 新增 `Act4TopBarBossIconPatch`：private `get_ShouldOnlyShowSecondBossIcon` 在 Backroom 恒为 true
  ⇒ 顶栏只显示 SecondBoss（VariantDemiseBoss）的 88×88 图标，Doormaker 不上顶栏。
- 图标 override：`VariantDemiseBoss`：BossNodePath→`res://Wizard/images/map/placeholder/wizard-variant_demise_boss_icon`
  （BossNodeSpineResource=null，0.115 的 png 占位模式）、CustomRunHistoryIconPath → ui/run_history/wizard-variant_demise_boss.png(+_outline)。
  `Act4PlaceholderDoormakerEncounter` 用快照的 doormaker_boss 图标（地图 + run_history，4 张从 archive 拷到
  `src/Wizard/images/map/placeholder/doormaker_boss_icon.png` 等）。
- **读档崩**：`CreateBackroomModel` 的 RoomSet 现在 events 加 TicketsMachine、normalEncounters 加新占位的
  `Act4PlaceholderNormalEncounter`（RoomType.Monster，VolcanicBeast，IsValidForAct=false，地图上永远用不到）——只为让列表非空可被 JSON 存上。
- 建筑师台词未改（仍是原版台词）；自定义占位台词未做。

### 97.3 自检

0 编译错误；部署 pck `A70A9058` / dll `47607D89`；启动 29/29 补丁成功（新增 4 个 UI patch），无异常/缺失。
待用户实机：进入 Act4 无需点起点；地图竖排紧凑；第一节点显示 Doormaker 图标（Boss 图标），进战斗不再黑屏；
顶栏只显示 Death 小图标；存档/读档（含 Act4）不崩。若仍异常，看 godot.log 的 ERROR 行。

---

## 98. 2026-12-18 地图横坐标居中修复 + M2 精英战（杀戮 + 遗忘）开工

### 98.1 地图歪到最左外

`Act4UiPatches` 自定义 layout 的 x=0 是 1920×1080 layout 坐标系的左上角，不是中心。标准第 3 列中心 x=910
（460+3*150）。改为 x=910 并用私有 `NMapScreen.ToCenterAnchoredPosition(layout, _points.Size)` 适配实际容器。
（y 坐标沿用上次竖排 420/245/65/-125/-315/-500。）

### 98.2 M2 精英战（实现完毕，未实机验证）

- `Monsters/VariantSlaughter.cs`：HP 333/A8 366；`AfterAddedToRoom` 挂 `VariantSlaughterPower`；
  意图 FLAY（打5×4）→ HEX（2易伤/2虚弱/2脆弱）→ SMASH（打28 + 力量+2）→ FLAY；3 张图即 variant_slaughter.png；
  场景 `src/Wizard/scenes/monsters/variant_slaughter.tscn`（由火山巨兽模板替换）。
- `Powers/VariantSlaughterPower.cs`：AfterPowerAmountChanged（power.Owner==Owner、applier.IsPlayer、
  GetTypeForAmount(amount)==Debuff）→ PowerCmd.Apply<StrengthPower>(Owner,+1)；BurnPower 走 WizardEvents.BurnApplied(landed)；
  人工制品不落地不发 After ⇒ 不计；玩家给自身不计；重入闩。
- `Monsters/VariantOblivion.cs`：HP 333/366；挂 `VariantOblivionPower`；意图 AMNESIA（3 张 WIZARD-AMNESIA → 弃牌堆，站内预览）→
  STRIKE（24）→ GUARD（20 格挡 + 打12）→ AMNESIA。
- `Powers/VariantOblivionPower.cs`：BeforeSideTurnStart(Player) 清零；AfterCardPlayed 玩家出牌计数 `(n+1)%6`，
  DisplayAmount=_playedThisTurn；到 6 → `ModelDb.Affliction<Faded>().PickRandomTargets(owner.RunState.Rng, 手牌, 1)` →
  `CardCmd.Afflict<Faded>(card,1)`；AfterSideTurnEnd(Player) 清掉所有玩家 AllCards 上的 Faded。
- `Afflictions/Faded.cs`：AfflictionModel + ICustomModel（引擎 ModelDb 自动注册）；Attack/Skill、非 Unplayable、无 Exhaust/ExhaustOnNextPlay 才可附；
  HasExtraCardText=true；OnPlay → `await CardCmd.Exhaust(choiceContext, Card)`。loc 新建 zhs/eng afflictions.json；Model 注册成功
  （BaseLib 载入两份自定义 afflictions.json）。
- `Encounters/VariantEliteEncounter.cs`：改为两怪（杀戮 "first" / 遗忘 "second"）；CustomScenePath →
  `src/Wizard/scenes/encounters/variant_elite_encounter.tscn`（两个 Marker2D，坐标照 bowlbugs 双怪 ~1180/1520,695/710）。
- 占位 Power 图标：由 variant 立绘裁 64×64 / 128×128 生成 `variant_slaughter_power(_big).png` / `variant_oblivion_power(_big).png`。
- loc：monsters.json（两名 + moves title）、powers.json（两 Power）、afflictions.json（FADED）。

### 98.3 自检

- dotnet build 0 error；`build.ps1 -SkipAltArt -NoCommit` → pck `E06657B5` / dll `5FBA9C35`。
- 启动：29/29 补丁、无 ERROR/Missing；BaseLib 注册了两个新 monster scene；载入 eng/zhs afflictions.json。
- 待用户实测：地图节点居中；精英战两怪站位、意图；杀戮给负面 +1 力量（含易伤虚弱脆弱/其他来源）；
  遗忘每 6 张的手牌随机 Faded、Faded 打出后消耗、回合结束消除、每回合计数清零。
  ⚠️ Faded 在 OnPlay 里 CardCmd.Exhaust（playing card）这条路径为首次实装，若异常看 godot.log。
- 下一步：M3「异变体：死亡」。

---

## 99. 2026-12-18 M2 站位/缩放微调 + M3 异变体：死亡（实现，未实机验证）

### 99.1 M2 微调

- `VariantEliteEncounter.GenerateMonsters`：`VariantOblivion` 用 `"first"`（场景左侧 1180,695），`VariantSlaughter` 用 `"second"`（右侧 1520,710）。
- `variant_slaughter.tscn` / `variant_oblivion.tscn`：Visuals Sprite2D 加 `scale = Vector2(0.7, 0.7)`（缩小约 30%）；
  IntentPos y -395 → -455（意图图标上移）。Bounds 未动。
- 用户口径：其余 M2 内容基本无问题（说明 Faded/计数/位置 / 2 怪场景实机可用）。

### 99.2 M3 VariantDemise / VariantDemiseBoss（HP 888 / A8 909）

- `Monsters/VariantDemise.cs`：`AfterAddedToRoom` 挂 4 个 power：
  `VariantDemiseWardPower`（Stacks Single，Phase 1/2/3）、`VariantDemiseXPower`（Amount=值+1，DisplayAmount=Value）、
  `VariantDemiseYPower`（同偏移）、`VariantDemiseMimicPower`。
  状态机全用 ConditionalBranchState 读 `Ward.Phase`（不 SetMoveImmediate，除 P3 致命强制招）：
  - P1：`P1_1` → `P1_2` → `P1_3` → `P1_4` → `P1_2` …
    P1_1 给每玩家塞 13 种状态各 1 张进抽牌堆（creator:null）、打 36、99 易伤；
    P1_2 打 6×(2+X)；P1_3 清自身所有 debuff（按 Id 种数 +力量）→ 玩家 -3 力量/-3 敏捷/-3 集中/-3 SpellPowerPower；
    P1_4 打 31。
  - P2：`P2_2_FILL`（把随机状态牌填满玩家手牌，缺几张就补几张；然后力量 +1）→ R1 随机(P2_1_A/P2_3_A) → R2 随机(P2_1_B/P2_3_B) → P2_2_FILL。
    P2_1 打 3×(6+X)；P2_3 治疗 33 + 打 33。
  - P3：`P3_RANDOM` 随机 P3_1 / P3_2。P3_1 打 9×(RoundNumber + X)（T=CombatState.RoundNumber）；P3_2 打 99；
    P3_3（不死挡下致命一击时 `SetMoveImmediate(..., forceTransition:true)` 替换当前意图）：X<4 → 治疗 10X 并 X=0；否则 X-=4 并治疗 40。
  - `GenerateMoveStateMachine` 的 ConditionalBranch 为每阶段每招后面建：Phase==1 → 下一 P1；Phase==2 → P2_2_FILL；Phase>=3 → P3_RANDOM。
    阈值阶段在 Ward.Phase 里命中时立刻推进（只进不退，治疗不回退）；「下回合切阶段」= 下一次 RollMove（玩家回合开始）通过 conditional 选新阶段招。
    前一招已 Roll 好仍会用旧阶段招执行完这次敌方回合。
- `Powers/VariantDemiseWardPower.cs`：
  `ModifyHpLostBeforeOstyLate` 截断（P1 592/A8 606，P2 296/A8 303，P3 X>0 时最低 1，X=0 不锁）；
  `AfterCurrentHpChanged` 检测到达阈值（_phase=2/3、_lockedThisTurn=true）并调 `demise.OnPhaseChanged` 换阶段贴图；
  `BeforeSideTurnStart` 每 side turn 重置 `_lockedThisTurn`（用户口径），X>0 的锁 1 不重置（动态 floor=1）；
  P3 X>0 且真实伤害 amount>=CurrentHp → `_lethalBlocked=true` → AfterCurrentHpChanged 里 `ForcePhase3DesperationMove()`。
  （⚠️ 若致命一击发生在**敌方回合**（e.g. 荆棘），SetMoveImmediate 后下次玩家回合开始的 RollMove 可能先走 followup——已知潜在边角）
  `Phase` 只进不退。Ward StackType.Single。
- `Powers/VariantDemiseXPower.cs`（增生）：Value=Amount-1；`AfterCardGeneratedForCombat` creator!=null → AddAsync(+1)；
  `AfterPowerAmountChanged`：power.Owner==Owner、applier.IsPlayer、GetTypeForAmount(amount)==Debuff、且本 side turn HashSet<ModelId> 未记录该类型 Id → +1；
  BurnPower 由 WizardEvents.BurnApplied(landed) 补；`BeforeSideTurnStart` 清种类集合；`AfterCardExhausted` 玩家牌（含 Ethereal）计数 n%2，归零 → AddAsync(-1)；
  `Math.Clamp(Value+delta,0,20)`；`AddAsync` 通过 PowerCmd.ModifyAmount 写回（Amount 保持 ≥1）。
- `Powers/VariantDemiseYPower.cs`（仇恨）：Value=Amount-1；AfterPowerAmountChanged/BurnApplied → `Math.Abs(amount)` 层数 → ModifyAmount(+layers)
  → `CreatureCmd.Damage(ctx, applier, newValue, ValueProp.Move|ValueProp.Unpowered, dealer:null, cardSource:null, cardPlay:null)`；
  `BeforeSideTurnStart` 每 side turn 清零；`_resolving` 重入直接 return；target=applier 那名玩家。
- `Powers/VariantDemiseMimicPower.cs`（模仿）：AfterPowerAmountChanged：`power.Owner.IsPlayer`、amount>0、power 是 **StrengthPower 或本 mod SpellPowerPower**
  → `_pool += amount`，while >=2 → `_pool-=2` + 给 Owner(死亡) `PowerCmd.Apply<StrengthPower>(+1)`；整场累计，池共享，只正增量（负不扣；临时力量到期回扣不计）。
  DisplayAmount=(int)_pool；内部池不存档。⚠️ 法术增益路径要求 SpellPowerPower 支持负数：已给它加 `AllowNegative => true`。
- `Encounters/VariantDemiseBoss.cs` 改为真正的 `VariantDemise`；已存在图标 override 照旧。
- `Utils/Act4StatusPool.cs`：固定 13 种状态表（Beckon, Burn, Dazed, Debris, Infection, Sadness, Slimed, Soot, Toxic, Void, Wither, Wound + Wizard Amnesia；
  注意 Void 需全限定 `MegaCrit.Sts2.Core.Models.Cards.Void`，因为与关键字冲突）。P1_1 与 P2_2 用。
- `src/Wizard/scenes/monsters/variant_demise.tscn`（template 用 variant_demise_phase1.png）；阶段变化 `UpdateVisual(phase)` 尝试
  `NCombatRoom.Instance?.GetCreatureNode(Creature)?.Visuals?.GetCurrentBody() as Sprite2D` 换 phase2/3 图片（失败只 Warn）。
- 4 个 power 占位图标（64/128，从 phase1 图缩放）：ward/x/y/mimic。loc：monsters.json 加 VARIANT_DEMISE 名称与全部 moves.*.title；
  powers.json 加 4 个 POWER 的 title/description/smartDescription（X/Y 的 {Amount} 会读 DisplayAmount，对吗？PowerModel 文本 Amount 变量可能取 DisplayAmount，未实测）。

### 99.3 自检

- dotnet build 0 error；build → pck `D28329DA` / dll `349FF0B1`；启动 29/29 补丁、无 ERROR/Missing。
- 未实机进 M3 战斗（等待用户试玩）。待验证：阶段切换、阈值锁血、X/Y 事件、模仿池、P3 强制招与贴图、13状态池。

---

## 100. 2026-12-18 控制台测试入口（act 快捷进隐藏幕 + fight 新遭遇）

- 原版 `fight <id> [seed]` 可用，无需补丁：`FightConsoleCmd` 用 `new ModelId("encounter", arg.ToUpperInvariant())` 查 `ModelDb.GetById<EncounterModel>`，
  `EnterRoomDebug(..., encounterModel)` 会按 encounter.RoomType 进房。ID：
  - `fight WIZARD-VARIANT_ELITE_ENCOUNTER`（杀戮+遗忘；我方自定义双站 encounter scene 会加载）
  - `fight WIZARD-VARIANT_DEMISE_BOSS`（异变体：死亡）
  - `fight WIZARD-ACT4_PLACEHOLDER_DOORMAKER_ENCOUNTER`（M1 占位 Doormaker 木桩）
  - `event WIZARD-TICKETS_MACHINE`（事件）
  说明：fight 是调试用，绕过 IsValidForAct/进度；Boss 房进入可能按 Boss 房结算。
- 原版 `act 4` 之前不可用：`ActConsoleCmd` 用 `RunState.Acts.Count`（那时 3）限制 1..count；`act WIZARD-BACKROOM` 走 `SetActDebug + GenerateRooms`，
  会覆盖我们手工 RoomSet 且 Backroom 的 AllEncounters 为空→GenerateRooms 崩。
- 新增 `Patches/Act4ConsolePatches.cs`（`Act4ConsoleActPatch`，[HarmonyPatch(typeof(ActConsoleCmd), nameof(ActConsoleCmd.Process))] prefix）：
  - `act 4`：当 Acts.Count==3（还没追加 Backroom）→ 调 `Act4Flow.EnterBackroomAsync(RunManager.Instance, state)`：追加 Backroom → 回血 → EnterAct(3) → 进起点 MapRoom → 起点 visited。已追加后（count4）走原版 EnterAct(3)。
  - `act WIZARD-BACKROOM`（也接受 `act BACKROOM`）：始终等价于上面的 EnterBackroomAsync（幂等，不会走原版 GenerateRooms）。
  - 建议在非战斗界面（地图）用；`EnterAct` 内部会 FadeOut/ExitCurrentRooms。
- 打开控制台：NDevConsole 的 `_Input` 响应 ` quoteleft / apostrophe / asterisk / asciicircum / Shift+8`（即键盘左上 `` ` ``/`~` 键）；
  Modded 运行时 `shouldAllowDebugCommands = ... || ModManager.IsRunningModded()` 为真，debug 命令可用。
- Build: 0 error；pck `E279D8F7` / dll `90C95073`；启动 30/30 补丁成功（新增 1），无 ERROR/Missing。
- 未实机测试控制台输入（只静态核对 + 启动自检）。

---

## 101. 2026-12-18 计数器规范化 + 抽牌堆预览动画 + 实战新发现（休息处 Unexpected act / monster .name）

用户 M3 实测反馈后改：

### 101.1 计数器

- **坚不可摧** `VariantDemiseWardPower`：StackType 改 `Counter`，**Amount=当前阈值**（592/A8 606；阶段2 改为 296/A8 303，用 PowerCmd.ModifyAmount 写回）→ 图标直接显示阈值数字。
  `smartDescription` 用 `{Amount}`（悬停 = 当前阈值），`description` 写死两种阶段具体阈值（592/606、296/303）并说明「到达阈值进入下一阶段、随后被不死替换」。
  阶段现在由 Amount 反推（`Phase => Amount == ThresholdForPhase(1) ? 1 : 2`），不再依赖私有字段（中途读档不会丢阶段）。
- **坚不可摧 → 不死 替换**：新增 `Powers/VariantDemiseUndyingPower.cs`（标题 不死 / Undying，WIZARD-VARIANT_DEMISE_UNDYING_POWER，64/128 占位图标）；
  Ward 在阶段2命中 296/303 时 `PowerCmd.Apply<Undying>(1)` + `PowerCmd.Remove(this)`；`VariantDemise.Phase` 改为 `HasPower<Undying> ? 3 : Ward?.Phase ?? 1`。
  Undying 负责 X>0 时 floor=1 + 致命一击 `_lethalBlocked` → `demise.ForcePhase3DesperationMove()`（原 Ward 里的 P3 逻辑移到此处）。
  达阈值那个 side turn 余下伤害：Ward 先置 Undying 的 `SuppressThisSideTurn()`（BeforeSideTurnStart 清），承接「本回合不再受伤」。
- **X/Y 悬停 0 起**：PowerModel 的 `{Amount}` 是 raw Amount（我们的偏移让它显示1）→ 新增独立 DynamicVar `Value`（CanonicalVars: new DynamicVar("Value", 0m)），
  每次修改 `SyncValue()` 写 `DynamicVars["Value"].BaseValue = Value` + InvokeDisplayAmountChanged。loc 的 smartDescription 改用 `{Value}`，并从0起计数。
  重写 X/Y 描述（X：初始0上限20，生成1张牌+1、每回合首次一种新负面+1、每消耗2张牌-1；Y：初始0、每回合开始清零、每次给负面按层数加Y并立刻造成等量可格挡无来源伤害）
  description（非 smart）也写完整描述。图标仍用 DisplayAmount=Value，已从0开始。
- **模仿** `VariantDemiseMimicPower`：`_remainder` int 只取0/1（DisplayAmount=余数；DynamicVar Value 悬停同样显示 0/1）；
  收到正向力量/SpellPowerPower 增量：`total = _remainder + amount; gain = floor(total/2); _remainder=total%2;` → `PowerCmd.Apply<StrengthPower>(gain)` **一次**（不再 while 循环每2触发一次）。
  loc 写明余数含义/共用池/只计正向。

### 101.2 动画

- P1_1 往抽牌堆塞13张状态：`AddGeneratedCardsToCombat(...)` 的结果拿 `results`，若 `LocalContext.IsMe(player)`：
  `CardCmd.PreviewCardPileAdd(results, 1.2f, results.Count<=5 ? HorizontalLayout : MessyLayout); await Cmd.Wait(1f);`
  （照 CardPileCmd.AddToCombatAndPreview 的做法，多类型手写）。
- P2_2 往手牌填随机状态：只 AddGeneratedCardsToCombat，不 Preview（用户要求）。
- usings 加 `MegaCrit.Sts2.Core.Context` / `Nodes.CommonUi`。

### 101.3 用户 M3 实战日志中发现的额外 bug（已修）

- **Advanced 4 RestSite 报 `Unexpected act`**：NRestSiteCharacter._Ready 用 `Player.RunState.CurrentActIndex switch (0,1,2,_=>throw)` 选动画；Backroom CurrentActIndex=3 → 抛异常（休息处场景用 glory 动画）。
  新增 `Patches/Act4RestSitePatches.cs`（Act4RestSiteCharacterPatch）：NRestSiteCharacter._Ready prefix，在 Backroom 期间临时把 CurrentActIndex 设 2（选 glory_loop），用 _inside 防递归调用 `__instance._Ready()`，finally 还原；该文件内 CurrentActIndex 仅此一处读取。
- **monster .name 缺失**：新三怪只写了 `.title`，原版 Logger 反复 warn `WIZARD-VARIANT_DEMISE.name not found in monsters`。
  给 VariantSlaughter/VariantOblivion/VariantDemise 补 `WIZARD-*.name`（zhs+eng）。旧 VolcanicBeast 本来就有 .name。
- 用户实操：`act backroom`、DevConsole win、进休息处（触发 Unexpected act）、随后 `fight` VariantDemise 到 P1_1（日志截止，无其它 ERROR）。

### 101.4 自检 / 构建

- 编译 0 error。中间 build（加 RestSite/name/计数器/动画）pck `5CC3151A` / dll `2CE16052`：启动 31/31 补丁（新增 Act4RestSiteCharacterPatch），无 ERROR。
- 最终把 Ward.Phase 从字段改派生后再 build：pck `EC1A7212` / dll `39CDEA44`（build.ps1 校验通过；未再启动自检，改动仅是纯 getter）。补丁数应仍 31。
- 未实机验证新版计数器文案/动画/休息处（用户可测）；休息处补丁依赖临时改 RunState.CurrentActIndex，如 multiplayer 连续创建角色在单次 _Ready 不 yield，理论安全。

---

## 102. 2026-12-18 M4 Doormaker 移植 + M5 UI / 展示 / 奖励

（用户口径：商店“乱码” = 长度 3–7 的随机可显示 ASCII；火堆改的是默认提示那句“下一步该做什么”）

### 102.1 M4 Doormaker（从 v0.103 快照 DoormakerMod 移植）

- `Monsters/Doormaker.cs`（CustomMonsterModel）：
  HP 489 / A8 512（ToughEnemies），伤害/力量用 DeadlyEnemies（A9+）：Hunger 30→35、Scrutiny 24→26、Grasp 10×2→11×2、力量 +3→+4。
  `AfterAddedToRoom`: 记 `_originalHp=Creature.MaxHp` → `CreatureCmd.SetMaxAndCurrentHp(Creature, 999999999m)` → `HpDisplay = InfiniteWithoutNumbers`（开场无限血）。
  状态机：DRAMATIC_OPEN_MOVE → HUNGER_MOVE → SCRUTINY_MOVE → GRASP_MOVE → HUNGER_MOVE → …
  招式（逐快照）：DRAMATIC_OPEN 改回原血量、HpDisplay Normal、移除所有 power、SwapPhasePower<HungerPower>、贴图3、TalkCmd（WIZARD-DOORMAKER.moves.DRAMATIC_OPEN.speakLine，Purple/Forever）、音乐 `queen_progress`=1；
  Hunger 打 → ScrutinyPower → 贴图2；Scrutiny 打 → GraspPower → 贴图4；Grasp 打2次+力量 → HungerPower → 贴图3。
  `SwapPhasePower<T>` 按快照：移除 Hunger/Scrutiny/Grasp → PowerCmd.Apply<T>(1)。UpdateVisual 换 `door_maker_placeholder_{1..4}.png`（Sprite2D + tween scale 0.5→1 / 黑色→白色 1.2s，同快照）。
  `AfterDeath(ctx, creature, CardModel? source, ...)` 新签名；音乐参数 5f。
  Title 沿用默认（WIZARD-DOORMAKER.name = `□□□□□（已删除）` / 英文 `□□□□□ (Deleted)`；开场/开门后同一个名，不再走旧 DOOR.name）。
- `Encounters/DoormakerBoss.cs`（CustomEncounterModel，RoomType.Boss）：BossNodeSpineResource=null；BossNodePath=`res://Wizard/images/map/placeholder/doormaker_boss_icon`；
  CustomBgm=`event:/music/act3_boss_queen`；HasCustomBackground=false；GetCameraScaling=0.9f；GetCameraOffset=Vector2.Down*60；单怪 `Doormaker`（slot null，无需 encounter scene）；
  CustomRunHistoryIconPath/Outline 仍指向已拷的 doormaker_boss(.outline).png（防其它 UI 缺图；顶栏小图标仍被 Act4TopBarBossIconPatch 隐藏）。
- `Powers/HungerPower.cs`：Attack/Skill 牌获得 Devoured（CanAfflict Attack/Skill）；若本来没 Exhaust → `CardCmd.ApplyKeyword(Exhaust)` + `Devoured.AppliedExhaust=true`。
  AfterApplied 遍历各玩家 `PlayerCombatState.AllCards` 指定类型；AfterCardEnteredCombat 同；AfterRemoved 清 Devoured 并只还原自己加的 Exhaust。ExtraHoverTips=FromAffliction<Devoured>(Amount)。图标 hunger_power(.big)。
- `Powers/GraspPower.cs`：所有玩家牌获得 Weighted（AfterApplied/AfterCardEnteredCombat/Afflict），AfterRemoved 清 Weighted；ExtraHoverTips=ForEnergy(this)；图标 grasp_power。
- `Powers/ScrutinyPower.cs`：ShouldDraw(Player, fromHandDraw) 非手抽 → Flash + false；图标 scrutiny_power。
- `Afflictions/Devoured.cs` + `Weighted.cs`（+ICustomModel）：按快照；Weighted.OnPlay → PlayerCmd.LoseEnergy(Amount, Card.Owner)；HasExtraCardText；ExtraHoverTips。
  覆盖层：把快照 devoured.gdshader 拷到 `src/Wizard/shaders/afflictions/devoured.gdshader`；生成 `src/scenes/cards/overlays/afflictions/wizard-devoured.tscn` / `wizard-weighted.tscn`
  （AfflictionModel.OverlayPath = res://scenes/cards/overlays/afflictions/{Id.Entry.ToLowerInvariant()}.tscn → 必须放 src/scenes 下才能随 pck 成 res://scenes）。
  loc：WIZARD-DEVOURED/WIZARD-WEIGHTED；powers：WIZARD-HUNGER_GRASP_SCRUTINY(_POWER)；monsters 名字、moves.*.title、speakLine；encounters WIZARD-DOORMAKER_BOSS.title 都改成删除名。旧占位类 Act4PlaceholderDoormakerEncounter 保留供旧存档。
- 图标/图片：`src/Wizard/images/monsters/doormaker/door_maker_placeholder_1..4.png`（原 979×1419 等，场景 scale 0.2903 同快照几何）；三套 64/128 power 图标（由快照原图缩放）；`src/Wizard/scenes/monsters/doormaker.tscn`（无脚本 auto-convert：Visuals(scale .2903,pos 1,-278)/Bounds/CenterPos(5,-304)/IntentPos(4,-673)）。
- `Act4Flow.CreateBackroomModel` 改 `rooms.Boss = ModelDb.Encounter<DoormakerBoss>()`；新增 CreateBackroomRooms 共用。`AppendBackroom` 若已有 Backroom 且 `BossEncounter is Act4PlaceholderDoormakerEncounter` → `SetRooms(CreateBackroomRooms())` 迁移旧开发存档；
  `Act4ConsoleActPatch`：`act 4` 在 Acts.Count==3 **或旧占位需要迁移** 时走 EnterBackroomAsync（named `act WIZARD-BACKROOM` 同）。

### 102.2 M5 UI / 展示 / 奖励（新 `Patches/Act4M5Patches.cs`，共 11 个新 Harmony 类 → 总 42）

- **休息处文案** `Act4RestSiteHeaderPatch`：`NRestSiteRoom._Ready` postfix，state.Act is Backroom → `GetNodeOrNull<MegaLabel>("%Header").SetTextAutoSize(new LocString("acts","WIZARD-BACKROOM.restSitePrompt"))`。
  loc zhs =「太安静了。这里什么人都没有。」eng=“It's so quiet here. There is nobody at all.”（只换 Header 那句，不动选项）。
- **商人沉默** `Act4MerchantDialoguePatch`：`NMerchantDialogue.ShowRandom` postfix，Backroom → `_label.Text = "......."`。
  静音 `Act4MerchantSfxPatch`：Harmony prefix SfxCmd.Play(string,float)（带 typeof 参数定位重载）；Backroom 时 path 以 `event:/sfx/npcs/merchant/` 开头 → return false（欢迎/感谢/失望/被动语音全静）。
- **价格乱码**：`Act4ShopText.Gibberish(entry, "price")` 长度 3–7，字符池为可显示 ASCII 0x21–0x7E 去掉方括号/花括号/反斜杠（防 MegaLabel BBCode 误解析；不含空格）；种子 = entry.Id + GetHashCode + entry 类型 + purpose，确定性不闪。
  `Act4ShopPriceDisplay.Apply` 用 AccessTools 取 NMerchantSlot._costLabel → `SetTextAutoSize(乱码)`；postfix 分别挂 NMerchantCard / NMerchantRelic / NMerchantPotion / NMerchantCardRemoval 的 `UpdateVisual`（四个新 Harmony 类）。
  不碰 `MerchantEntry.Cost`、`EnoughGold`、`_costLabel.Modulate`（原颜色照旧，扣款真实）。
- **商品名乱码**：`Act4ShopCardTitlePatch`（NCard.UpdateTitleLabel postfix）：沿父级找 NMerchantCard，仅 Backroom 商店卡 → `_titleLabel.SetTextAutoSize(Gibberish(entry,"name"))`（不动 CardModel.Title，买下后正常）。
  `Act4ShopRelicTooltipPatch` / `Act4ShopPotionTooltipPatch`（CreateHoverTip prefix）：Backroom 时取 model.HoverTips，先 `NHoverTipSet.CreateAndShow(slot, tips)`，其中第一条 HoverTip 的 Title 反射改成同一 Gibberish("name")；然后复制原 alignment 逻辑（GetViewport 一半左/右 + private GetHoveredHitboxGlobalRect() 反射 + SetFollowOwner）。
  （用反射给 boxed HoverTip 的 private Title 赋值——未实机验证；若异常看 godot.log。）
- **第一个 Boss 奖励** `Act4FirstBossRewardsPatch`（RewardsSet.WithRewardsFromRoom postfix）：仅当 room.RoomType==Boss、State.Act is Backroom、CurrentMapPoint==Map.BossMapPoint、Map.SecondBossMapPoint!=null 且 Rewards 里还没有 GoldReward → 反射调用 private `GenerateRewardsFor(player, room)` 把标准 Boss 奖励加进 Rewards（金币 + 药水判定 + 3 选 1 卡；无 Boss 遗物）。第二 Boss（SecondBossMapPoint）不补，保持原版最终 Boss 抑制→继续→胜利。
- 之前 M1/M2/M3/M4 已自带：地图紧凑竖排、可走性、起始点、顶栏只显示 Death（NTopBarBossIcon patch）、图标路径。

### 102.3 自检

- dotnet build 0 error。
- 部署 pck `E115C46F` / dll `36232089`（build.ps1 校验通过）；启动 42/42 补丁成功，无 ERROR/Missing。
- 用 GDRE --list-files 验证 pck 确实含 res://scenes/cards/overlays/afflictions/wizard-{devoured,weighted}.tscn 与 Doormaker 资源。
- **未实机**：M4 战斗（Doormaker 无限血/开门/三 power/affliction overlay）、M5 休息处/商店/奖励、HoverTip 反射标题。待用户实测；问题看 godot.log。

---

## 103. 2026-12-18 修复：控制台重复 act 4 后 Boss 顺序/起点错误

用户实测：本局第二次（及以后）`act 4`，起点问号变成可点（而不是自动已访问）；点完问号再点 Doormaker 直接进 VariantDemise 战斗；
打完后能点休息处，但休息后不能去商店，又只能点开头问号。

### 103.1 根因（从用户存档 + godot.log 确认）

- `ActConsoleActPatch` 当时只在 `Acts.Count == 3`（还没追加 Backroom）或旧占位迁移时接管；第一次进幕后再 `act 4` 会落到原版 `ActConsoleCmd.NextAct(3)`：
  **只 EnterAct(3)，不调用我们的 `EnterBackroomAsync`** → 不会自动 `EnterMapCoord(start)`；EnterAct 内 `ClearVisitedMapCoordsDebug()` 把 visited 清空 → 起点“?”成为唯一 Travelable 的节点。
- 更关键：`RoomSet.bossEncountersVisited` 没重置（用户存档里已是 **5**）。`RoomSet.NextBossEncounter`：`bossEncountersVisited != 0 && SecondBoss != null → 返回 SecondBoss`。
  所以重置 visited 后再点 BossMapPoint(3,4) → `PullNextEncounter(Boss)` 拿到的是 SecondBoss「VariantDemiseBoss」而不是 Boss「DoormakerBoss」。
  （`eliteEncountersVisited` / `normalEncountersVisited` / `eventsVisited` 同理可能残留；本幕精英只有一个，模数恰好不显。）
- `map_point_history` 也残留多次重复轮：它是按 act 的 List，用 `GetHistoryEntryFor(location.coord.row)` 按行索引；多条旧轮/`MapRoom` 的 unassigned+map 历史条目造成错位。
  实机日志还有一次 `NMapPointHistoryHoverTip._Ready` 的 `ArgumentNullException: key`（hover 一个 `MapPointType.Unassigned + RoomType.Map` 的旧 entry → SaveUtil.EncounterOrDeprecated(null)）。
- 休息后不能去商店：`NMapScreen.Open()` 在 `IsOpen` 时 early return，可能没再走 RecalculateTravelability（另加一道保险 postfix）；同时上面的残留状态让整体顺序已乱。

### 103.2 修复

- `Act4Flow.EnterBackroomAsync`：
  1. `AppendBackroom`（含旧占位 → DoormakerBoss 迁移）后 `FindBackroomIndex`；
  2. 新增 `ResetBackroomProgress(state, index)`：`act.GetRoomsDebug()` 把 `bossEncountersVisited / eliteEncountersVisited / normalEncountersVisited / eventsVisited` 全置 0；
     通过反射 `_mapPointHistory`（List<List<MapPointHistoryEntry>>）**只清空本 act index 的历史**（不清前3幕）；
  3. `HealOnBackroomEntryAsync` → `EnterAct(backroomIndex)`（内部 ClearVisitedMapCoordsDebug→visited 空）→ 每次都 `EnterMapCoord(StartingMapPoint.coord)`（已保证 visited==0）→ 起点已访问→BossMapPoint(Doormaker) Travelable。
- `Act4ConsoleActPatch`：**只要 `arg == "4"` 且（Acts.Count==3 或已有 Backroom）就一律接管**，不再落原版 `NextAct(3)`；named `act WIZARD-BACKROOM/BACKROOM` 照旧。
- `Act4UiPatches`：把 `Act4MapTravelabilityPatch` 主体提成 `internal static bool Reapply(NMapScreen)`；原 RecalculateTravelability postfix 调它；
  新增 `Act4MapOpenRefreshPatch`（`NMapScreen.Open` postfix）→ 若 Map 是 BackroomMap 则再 Reapply + `RefreshAllPointVisuals()`：
  从休息处/商店回到地图时即使 Open early-return 没执行原版 recalc，也按当前 `VisitedMapCoords` 重算「已访问的最后一个点的 Children → Travelable」（休息处 → 商店）。
- 补丁数 42 → 43（Act4MapOpenRefreshPatch）。

### 103.3 自检 / 待测

- dotnet build 0 error；pck `B17DF93E` / dll `D46ED7D0`；启动 43/43 补丁、无异常。
- 待用户重测：同一局第二次 `act 4` → 起点自动已访问（问号无需点，也不显示为可选起点）；直接能点 Doormaker → 进 WIZARD-DOORMAKER_BOSS；
  boss 奖励→休息→Proceed 后能点商店→精英→VariantDemise；再次 act 4 能循环重置（Boss 计数归 0，历史清空）。
- 未实机验证修复后的完整循环。旧存档直接加载仍可能是已乱的 visited/计数；用新的 `act 4` 一次即可 ResetBackroomProgress 清掉。

---

## 104. 2026-12-18 真根因：RestSiteCharacter 补丁写 CurrentActIndex setter 清空 visited（火堆后只能回问号）

用户再次实测：act 4 → Doormaker（已正确）→ 火堆 → 交互（选卡）后，下一个可进入节点又变成开头问号，不是商店。
（§103 修的 RoomSet 计数/重进自动起点是对的，但没抓到这一条，所以火堆这步仍会复发。）

### 104.1 根因（存档 + godot.log 证实）

- 存档 `visited_map_coords = [start(3,0), boss(3,4)]`（**rest(3,1) 不见了**），但 `map_point_history[3]` 有
  `[unassigned(map), boss DOORMAKER, rest_site, unassigned(map)]`：
  说明点击休息处时确实执行了 EnterMapCoord(rest)，随后 visited 被清空；回地图只剩起点 Travelable，
  用户点了问号（开始新一轮 map 记录，From save 的 visited 就只剩 start,boss 重演）。
- 真凶是 M5 加的 `Act4RestSiteCharacterPatch`（原为了修 `Unexpected act`）：
  ```csharp
  int saved = state.CurrentActIndex;
  state.CurrentActIndex = 2;   // ← RunState.CurrentActIndex setter 的副作用！
  __instance._Ready();
  state.CurrentActIndex = saved; // 又一次 setter
  ```
  0.115 的 `RunState.CurrentActIndex` setter 在值变化时执行：
  `_visitedMapCoords.Clear(); ActFloor = 0; NextRoomId = 0; _currentActIndex = value;`
  → 进休息处（NRestSiteCharacter._Ready）第一次就把 visited（含 rest）清空；写回 3 又清一次。
  之后 NMapScreen.Open 的 RecalculateTravelability 看到 visited.Count==0 → 只把 StartingPoint 设 Travelable（问号）。
- 另外 bossEncountersVisited 在 Doormaker 后为 1，所以点问号 → 起点 EnterMapCoord → 可点 Doormaker → PullNextEncounter 又拉 SecondBoss（VariantDemise）——用户上一轮描述也一致。
- §103 的 Act4Flow 重置（重进 act4 时清 boss 计数/本幕历史/自动起点）仍是必要的（否则同局第二次 act4 拉第二 Boss）；它们没造成此 bug。

### 104.2 修复（`Act4RestSitePatches.cs`）

- **不再走 CurrentActIndex 属性 setter**。加 `FieldInfo CurrentActIndexField = typeof(RunState).GetField("_currentActIndex", NonPublic|Instance)`；
  `CurrentActIndexField.SetValue(state, 2)` → 调 `__instance._Ready()`（switch 读 backing field → 选 glory_loop）→ finally 写回原值（字段），
  **不触发 setter 的 _visitedMapCoords.Clear / ActFloor=0 / NextRoomId=0**。
- 已搜索 MOD 源码，只有这一处会对 RunState.CurrentActIndex 赋值；无其它清 visited 的路径。
- 保留 §103 的 Reentry 修复（Act4ConsoleActPatch 一律 EnterBackroomAsync；重置 boss/elite 计数+清本幕历史；EnterAct 后自动走起点）与 Act4MapOpenRefreshPatch。

### 104.3 自检

- dotnet build 0 error；pck `BE6841DB` / dll `FE3FBB93`；启动 43/43 补丁、无异常。
- 待用户重测：act 4 → 起点已访问 → Doormaker → 胜利/奖励 → 休息处（不再 Unexpected act 也不清 visited）→ 回地图商店 Travelable → 商店→精英→Death；
  再次 act 4 也按 §103 的 Reset 重新开始。
- 之前 §103 对“火堆后只能回起点”的“Open early-return”推测不是主因（保留了 Open postfix 作保险）。

---

## 105. 2026-12-18 修：死亡 Boss 把对玩家伤害清零；换上第4幕背景图

### 105.1 玩家伤害被格挡后/无格挡时都不掉血

- 根因：M3 的 `VariantDemiseWardPower.ModifyHpLostBeforeOstyLate` 在「阈值显示」重写时写成了：
  ```csharp
  if (target != Owner || amount <= 0m || _lockedThisTurn)
      return amount <= 0m ? amount : 0m;
  ```
  目标不是死亡（比如玩家）时也落进 `return 0m` → 伤害先扣了格挡，但**所有对玩家的 HP 伤害都被归零**。
  于是有格挡时只掉格挡，无格挡时也不掉血（VariantDemise 的所有攻击都走这个通用 HP-loss hook；Y 的无来源伤害不受 Ward 影响？它也是打玩家但当时 Y via CreatureCmd.Damage 不经过 Ward? 也受影响同理）。
- 修复：`if (target != Owner || amount <=0m) return amount;` 然后 `if (_lockedThisTurn) return 0m;` 再对 Owner 做阈值截断。
  ✅ 只有 Owner（死亡）自己的 HP 损失受阈值限制；其他目标原样放行。
  （`VariantDemiseUndyingPower.ModifyHpLost...` 已是 `target != Owner → return amount`，无需改。）
- dotnet build 0 error；pck `91302E2D` / dll `B67B460E`；43/43 启动无异常。

### 105.2 换上第4幕背景图

- 用户给的 `art/backroom_background.png`（2048×960，已在 `src/Wizard/images/backgrounds/backroom_background.png`）此前未接入。
- 新建 `src/Wizard/scenes/backgrounds/backroom/backroom_background.tscn`：
  root `Control` 挂原版 `res://src/Core/Nodes/Rooms/NCombatBackground.cs` 脚本，子节点 `Layer_00`（Control）；root 位置沿用 glory 的 -11,-18 偏移结构。
- 新建 `src/Wizard/scenes/backgrounds/backroom/layers/backroom_bg_00_a.tscn`：
  TextureRect（anchor center 0.5、同 glory layer 的 offset ±1440.77 × ±675.36（2880×1350 画幅，和 2048×960 同 2.1333 比例）、texture=backroom_background.png、expand_mode=1）。
- `Acts/Backroom.cs` 覆写 `protected override BackgroundAssets CustomGenerateBackgroundAssets(Rng rng)`：
  `new CustomBackgroundAssets("res://Wizard/scenes/backgrounds/backroom/backroom_background.tscn", new List<string>{ .../layers/backroom_bg_00_a.tscn }, null!)`
  → 所有 Backroom 战斗（Doormaker/精英/死亡；没有自定义背景的遭遇都走 Act.GenerateBackgroundAssets）使用这张图。
  （BaseLib CustomActModel 的默认 CustomGenerateBackgroundAssets 之前返回 `new BackgroundAssets("glory", rng)` → 还是第三幕背景。）
- pck 已验证包含新背景场景/贴图。启动自检无异常。**未实机看画面**。
- 注意：地图 Top/Mid/Bot 背景仍是 glory 复用图；本次只把用户说的「第4幕背景图」接到战斗背景。

---

## 106. 2026-12-18 第4幕战斗背景缩放 70% 并上移 60px

用户反馈：背景图比例太大，人物和怪都浮在空中；要求缩放30%并略上移（不行则上移≈角色高度）。

- 改 `src/Wizard/scenes/backgrounds/backroom/layers/backroom_bg_00_a.tscn`（anchor center 0.5 的 TextureRect）：
  原 offset ±1440.77 × ±675.36（2880×1350，即 glory 的画幅）→ **×0.7**：±1008.539 × ±472.752（2016×945）；
  中心再上移 60px → offset_left/right = ∓1008.539，offset_top=-532.752，offset_bottom=412.752。
  等比缩放不裁切（2048×960 仍 2.1333 比例）；上移 60 让墙脚线约从 y≈779 到 719，贴近角色/怪的脚底（遭遇站位 y≈695–710）。
- 未实机截图验证，等用户看效果（若还浮可继续调 offset 两值同时 -N）。
- 部署 pck `CB8B4B54` / dll `08408CC9`（build 0 error）。

---

## 107. 2026-12-20 S/L 防护：读档后 Map 变成 SavedActMap，地图 patch 的 BackroomMap 类型判断全部失效

用户：Doormaker 战中 save & load → 继续 → 改赢 Doormaker → 回地图显示紊乱，下一个可进入又变成最终 Boss（VariantDemise）。

### 107.1 根因（log + save 证实）

- 读档后 `RunManager.GenerateMap` 的 `SavedMapsToLoad.TryGetValue(CurrentActIndex)` 分支使用 `new SavedActMap(value)` → **State.Map 的运行时类型不是 BackroomMap**（而是 SavedActMap）。
- 我们 Act4 UI 补丁此前用 `state.Map is BackroomMap` / `SetMap(ActMap map) is BackroomMap` 做守卫 → 读档后所有地图补丁直接 return，全回退原版：
  · `Act4MapLayoutPatch`（紧凑竖排 + 重画路径）失效 → 节点回到原版 LayOutPoints 巨大坐标 → 显示紊乱；
  · `Act4MapTravelabilityPatch.Reapply` 失效 → 原版双 Boss 逻辑：最后访问 BossMapPoint(3,4) 后直接用 `_secondBossPointNode.State = Travelable`（→ VariantDemise），跳过休息处。
- 读档战斗本身是对的（log：Continue → Creating NCombatRoom … WIZARD-DOORMAKER_BOSS → win）；只是之后地图从 SavedActMap 实例走。
  `bossEncountersVisited` 在存档中为 0，读档重进 Doormaker 重建正常；win 后为1。
  （日志 2048 有 Godot `Handle is not initialized` native 栈，未见 C# 异常，未与地图问题关联。）
- 另：SavedActMap 的 children / 坐标 / BossMapPoint / SecondBossMapPoint 与 BackroomMap 保存自同一张图（visited [start,boss,second]，Hist 仅 2条是失败后点击 (3,5) 的后果）。

### 107.2 修复（`Act4UiPatches.cs`）

- `Act4MapTravelabilityPatch.Reapply`：守卫改 `if (state?.Act is not Backroom) return false;`，并用 `ActMap map = state.Map;`（不再要求 BackroomMap）。
- `Act4MapLayoutPatch.Postfix(NMapScreen, ActMap map)`：也取 `_runState`，守卫改 `state?.Act is Backroom`；不再看 map 类型。
  → 对 `BackroomMap` 与读档后的 `SavedActMap`（同样的 SavedActMap 结构和坐标）都执行自定义竖排、重画连线、已走路径着色；
  → 也都会走 `RecalculateTravelability`/`Open` 后的 Reapply：visited 最后点 + Children → Travelable（Boss→休息→商店→精英→SecondBoss）。
- 其它 state.Act is Backroom 守卫（StartingRoomType / TopBar / FirstBossRewards / RestSite / Shop）本就不依赖 Map 类型，自然在读档后继续生效。
- 重编译 0 error；部署 pck `F42DDF9E` / dll `0E5D61BA`；启动 43/43 无异常。
- 待用户重测：Doormaker 战中 save & quit → Continue → 赢 → 奖励 → 地图应为紧凑竖排且休息处 Travelable；休息→商店→精英→Death 正常。另建议在火堆后、商店后也 save/load 验证（同一 SavedActMap 守卫已覆盖）。

---

## 108. 2026-12-20 按 design.md 最新修改调整 VariantDemise 5 个意图

用户改了 docs/design.md（未提交 WIP）里死亡 Boss 的招式数值/效果；实现同步：

| 位置 | 旧 | 新（design.md） |
|---|---|---|
| P1_2 | 6×(2+X) | **3×(4+X)** |
| P2_1（含 P2_1_A/B 两份） | 3×(6+X) | **6×(3+X)** |
| P2_2 | 随机状态牌填满手牌 | **固定将 7 张随机状态牌加入玩家手牌**（仍 creator:null 不涨 X，不播特写），再 +1 力量 |
| P3_1 | 9×(当前回合数 T + X) | **12×(3+X)** |
| P3_2 | 固定 99 | **单次重击 = 10 × 当前回合数 T**（`SingleAttackIntent(Func<decimal>)` + `DamageCmd.Attack(10m * RoundNumber)`） |

- 只改 `Monsters/VariantDemise.cs`：意图显示构造函数与对应 Move 实现的数值必须同步改（P1_2 / P2_1 a,b / P3_1 / P3_2）：
  P1AttackWithX6 → Attack(3).WithHitCount(4+XValue)；P2AttackWithX3 → Attack(6).WithHitCount(3+XValue)；
  P3AttackWithTurnAndX → Attack(12).WithHitCount(3+XValue)；P3Attack99 → decimal damage=10m*(CombatState?.RoundNumber??1)。
  P2FillHand：`const int statusCardsToAdd=7`，去掉 missing/length 判断与 skip；每玩家 7 张（可重复）→ AddGeneratedCardsToCombat(PileType.Hand) → Strength+1。
- 其它 P1_1 / P1_3 / P1_4 / P2_3 / P3_3 及状态机/阈值/计数均未动（design 无改）。
- dotnet build 0 error；部署 pck `F3A87005` / dll `1666643E`；43/43 启动无异常。未实机打招式。

---

## 109. 2026-12-20 P1_1 顺序改（打36→易伤→状态牌）+ 换 higher 版背景图

### 109.1 P1_1 动作顺序（design 已改，之前只改了 5 条数值漏了这条）

design.md 当前：`1. 打36；给予玩家99层易伤；将所有13种状态牌各1张洗入玩家抽牌堆；`
- `VariantDemise.P1StatusBarrage` 重排：
  1. `DamageCmd.Attack(36)...`；
  2. 对所有存活 target `PowerCmd.Apply<VulnerablePower>(..., 99m, Creature, null)`；
  3. 最后遍历玩家：13 种状态各 1 张 → `AddGeneratedCardsToCombat(PileType.Draw, creator:null, Random)` → 本地玩家 `CardCmd.PreviewCardPileAdd(...)` + `Cmd.Wait(1f)`（特写保留）；
- p11 的 intent 显示数组也按新顺序：`SingleAttackIntent(36), DebuffIntent(), StatusIntent(13)`。

### 109.2 更高的背景图

用户给 `art/backroom_background_higher.png`（2048×1280，旧版 2048×960），因为上一版 70% 缩放后高度 945 不够，上下露黑。
- 拷到 `src/Wizard/images/backgrounds/backroom_background_higher.png`（新文件，旧 `backroom_background.png` 保留不引用）。
- `src/Wizard/scenes/backgrounds/backroom/layers/backroom_bg_00_a.tscn`：texture → higher 版；
  **宽度继续 70%**：左右 ±1008.539（2016 宽）。
  按新比例 1280/2048，高 = 2016×0.625 = 1260（半高 630）；仍上移 60 →
  offset_top = -690.337，offset_bottom = 570.337（2016×1260 覆盖 1920×1080，顶部余 150、底部余 30；不再露黑）。
  脚底与墙脚线的对位大约保持上一版（新图地面边界下移正好被增加的高度抵消：旧约 775，新约 780）。
- pck 验证包含新 png；dotnet build 0 error；部署 pck `B89F5A2C` / dll `7278E566`；启动 43/43 无异常。
- 未实机看效果（用户看后若位置仍需微调，改 offset_top/bottom 同加同减即可）。

---

## 110. 2026-12-20 背景再上移25px；导入两首 WAV BGM；商店卡牌描述+悬停解释乱码

### 110.1 背景

- `backroom_bg_00_a.tscn`：offset_top -690.337 → **-715.337**，offset_bottom 570.337 → **545.337**（整体上移25px；宽度/高度不变 2016×1260）。

### 110.2 两首 BGM（用户 /art/ACT4_COMMON.wav 173.64s、/art/ACT4_FINAL_BOSS.wav 159.0s，48kHz stereo）

- 拷到 `src/Wizard/audio/ACT4_COMMON.wav` / `ACT4_FINAL_BOSS.wav`；Godot 自动导入为 AudioStreamWAV，compress/mode=2（约6MB/首），
  把两个 `.import` 的 `edit/loop_mode` 改为 **2 (Forward)**，重导入后用 Godot headless 验证 `loop_mode=1`（AudioStreamWAV.Forward）、
  loop_end=8334719 / 7631999（=帧数-1），length 173.64 / 159.0 → 整曲循环。
- 新 `Scripts/Audio/Act4Music.cs`：CommonPath=`res://Wizard/audio/ACT4_COMMON.wav`，FinalBossPath=`.../ACT4_FINAL_BOSS.wav`；
  `Play(path)` 用 `BaseLib.Audio.ModAudio.PlaySoundInRun(new ModSound(path, SoundType.Music))`（BaseLib 的 AudioStreamPlayer，受 VolumeBgm 设置控制），
  保存 `_current`；同 path 不重启；`Stop()` 停止 + QueueFree；`IsActive`。
- 新 `Scripts/Patches/Act4MusicPatches.cs`（3 个新 Harmony 类 → 总 48）：
  - `Act4MusicPlayPatch`：prefix `NRunMusicController.PlayCustomMusic(string)`。若 customMusic 是我们两个 res:// WAV →
    先通过 Traverse `_proxy` 调 `"stop_music"` 停掉 FMOD 当前音乐，然后 Act4Music.Play(path)、return false。
    （原版 `_proxy.update_music` 走 FmodServer.check_event_path，不认识 res://；BaseLib 的 NAudioManager.PlayMusic patch 也不覆盖 NRunMusicController 的 proxy 路径，所以要自己拦。）
    若是别的（原版 FMOD）音轨 → Act4Music.Stop() 后走原版。
  - `Act4MusicUpdatePatch`：prefix `NRunMusicController.UpdateMusic()`。若 `_runState.Act is Backroom` → 停 FMOD + Act4Music.Play(CommonPath)、return false
    → Act4 地图/火堆/商店等默认都是 common（读档后 NRun._Ready 的 UpdateMusic 也一样）；非 Backroom 且我们的 WAV 活跃 → Stop + 用原版 `_currentTrack` 经 `PlayCustomMusic` 恢复原版 track。
  - `Act4MusicStopPatch`：postfix `NRunMusicController.StopCustomMusic()` → Act4Music.Stop()。
- 遭遇分配：`DoormakerBoss.CustomBgm = Act4Music.CommonPath`；`VariantEliteEncounter.CustomBgm = Act4Music.CommonPath`；
  `VariantDemiseBoss.CustomBgm = Act4Music.FinalBossPath`。→ 战斗中 CombatManager.StartCombatInternal 的 PlayCustomMusic 走我们的 prefix。
- 删掉 Doormaker 的旧 FMOD 参数调用（DramaticOpen 的 `UpdateMusicParameter("queen_progress",1f)` 与 AfterDeath 覆写里的 5f）——
  WAV 没有 FMOD `_musicEv`，保留会 `printerr("missing music track")`；AfterDeath 覆写整个删除。

### 110.3 商店卡牌描述与悬停解释乱码（同 Act4ShopText.Gibberish 3–7 可显示 ASCII 规则）

- 新 `Act4ShopCardDescriptionPatch`（`NCard.UpdateVisuals` postfix）：沿父级找 NMerchantCard → Backroom → 取 `_descriptionLabel`（MegaRichTextLabel）
  `SetTextAutoSize("[center]" + Gibberish(entry,"description") + "[/center]")`。只改 UI label，不改 CardModel 描述；购买后进牌组正常。
- 新 `Act4ShopCardTooltipPatch`（`NMerchantCard.CreateHoverTip` prefix）：Backroom + MerchantCardEntry.CreationResult →
  对 `CreationResult.Card.HoverTips` 每条 HoverTip 用反射同时替换 Title 和 Description 为独立确定性 Gibberish(entry, $"tip_title_{i}"/$"tip_desc_{i}")，
  然后 `NHoverTipSet.CreateAndShow` + `SetAlignment(GetHoveredHitboxGlobalRect(), HoverTip.GetHoverTipAlignment(__instance))` + SetFollowOwner。
  `Act4ShopTooltipText` 增加 `HoverDescriptionProperty`、`GetHitboxRect`、`GibberishTip`；遗物/药水原来只改主标题不变。
- 原卡牌名字（NCard.UpdateTitleLabel patch）、价格、商人对话等既有改动保持。

### 110.4 自检

- dotnet build 0 error；pck `513B9469` / dll `88AEFB03`；启动 48/48 补丁、无异常。
- 未实机听音乐/看商店；若 WAV 播不出来看 godot.log（BaseLib ModAudio/`update_music` 路径）。
- 新的 BGM 管理会影响 Act4 全部非战斗房间（common）。如果希望地图/商店播放别的音乐，需要再指定。

---

## 111. 2026-12-20 用户再次替换 backroom_background_higher.png，重新导入

- `art/backroom_background_higher.png` 更新（SHA256 E3ED084F66492244…，2048×1280，2,655,402 bytes，mtime 22:24:13）
- 拷到 `src/Wizard/images/backgrounds/backroom_background_higher.png`，build.ps1 --import 重导 ctex；尺寸/比例没变，所以 `backroom_bg_00_a.tscn` 的 2016×1260 / 上移25 offsets 不变。
- 用户还改了些无关文件（powers 图、jpn/zht cards、design 等）——**未提交**这些 WIP，只提交我们的背景图。
- 部署 pck `754F2AC6` / dll `1D374C07`；启动 48/48 无异常。

---

## 112. 2026-12-20 BGM 改为严格只在战斗内；再次重导背景

用户口径：音乐只在战斗里；进 Doormaker / 两个小异变体（精英）战斗时 **从头播 common**，战斗一结束立即停；第4层战斗外（地图/火堆/商店）**没有任何常驻 BGM**；进 VariantDemise 从头播 final_boss，战斗结束（胜/负）立刻停。

### 112.1 音乐生命周期修改

- `Audio/Act4Music.cs`：
  - `Play(path)` 现在**无条件先 Stop 再启动**（从头播；不再因同一路径 active 而 return）。
  - `Stop()` 改为 `player.Stop(); parent.RemoveChild(player);` **不要 QueueFree**：RemoveChild 同步触发 TreeExited → BaseLib ModAudio 的 `_activeMusic` 移除 + 对象池 enqueue；下一次同曲重新 GetPlayerForSound 可复用同一 AudioStreamPlayer 并从 0 播（若 QueueFree 则旧 player 在帧末前仍留在 _activeMusic，ModAudio 同名会返回 null，无法重播）。
  - 订阅 `CombatManager.Instance.CombatEnded += OnCombatEnded`（只订阅一次 `_combatEndedSubscribed`）→ 覆盖胜利（EndCombatInternal line1447）与失败（ProcessPendingLoss line1367）两条路；回调 `Act4Music.Stop()`。
- `Patches/Act4MusicPatches.cs` 的 `Act4MusicUpdatePatch.Prefix`（NRunMusicController.UpdateMusic）：
  - Backroom：**只 StopFmodMusic + Act4Music.Stop()，return false**（不再 Play common！）→ 进幕/读档/地图界面/火堆/商店都静音。
  - CombatManager.StartCombatInternal → PlayCustomMusic(encounter.CustomBgm) → 我们的 prefix：StopFmod + Act4Music.Play(path)（common / final_boss，从头）。
  - 战斗结束后 `CombatEnded` → Stop，`UpdateTrack()` 只改 global Progress 参数不会重新起音乐 → 回到无 BGM。
  - 其它非 Backroom、非我们的 PlayCustomMusic 逻辑保持 §110 的停/恢复。
- 遭遇的 CustomBgm 不变：DoormakerBoss=common，VariantEliteEncounter=common，VariantDemiseBoss=final_boss。Act4 默认音乐不再播 common（之前 §110 的默认 common 已按本次用户要求撤销）。
- 补丁数 48 不变（未新增 Harmony 类）。

### 112.2 背景再次重导

- 用户又换 `art/backroom_background_higher.png`：新 SHA256 1033FA7F716739DB…、2,669,947 bytes、mtime 22:53:14、仍 2048×1280。
- 拷到 `src/Wizard/images/backgrounds/backroom_background_higher.png`，build --import 重导；尺寸没变 → 2016×1260、上移25 offsets 不变。
- 只提交本背景图；用户其它 WIP（powers 图、jpn/zht cards、design 等）未动。

### 112.3 自检

- dotnet build 0 error；部署 pck `F50D9291` / dll `C35C1C4A`；启动 48/48 无异常。
- 未实机听：待用户验证 Doormaker/精英从头 common → 结束立刻无音乐（地图/火堆/商店静音）→ Demise final_boss → 胜/负都立即无音乐。若战斗结束仍有声音检查 CombatEnded 是否被触发 / godot.log。

---

## 113. 2026-12-20 恢复战斗胜利音效（FMOD CombatEnd stunt）；补商店遗物描述/删牌描述乱码

用户：停 BGM 把战斗胜利音效也弄没了（失败音效不确定）；商店遗物描述、删牌描述也要乱码。

### 113.1 胜利音效为什么没了 / 怎么恢复

- 原版没有独立「victory SfxCmd」：是 combat 胜利时 `CombatManager.EndCombatInternal` 末尾 `NRunMusicController.Instance?.UpdateTrack()`（line 1444）
  把 **当前 FMOD 音乐事件**的 global parameter `Progress` 设为 `MusicProgressTrack.CombatEnd (=7)` → 正在播的 act 音乐事件切到 CombatEnd 过场（胜利音效）。
  我们的 WAV 走 ModAudio、并且 PlayCustomMusic prefix 先 `_proxy.stop_music` → 没有活着的 FMOD 音乐事件，UpdateTrack 只改全局参数 → 没声音。
- 失败路径：`CreatureCmd` 玩家全死时 `RunMusicController.StopMusic()` 后 `NAudioManager.PlayMusic("event:/temp/sfx/game_over")` → 独立 FMOD 音效，不走我们的 patch、不受影响，不需要额外改。
  （ProcessPendingLoss 的 CombatEnded 我们不播 victory stinger，避免失败时误放胜利过场。）
- 新 `Act4Music`：
  - `Play` 同时订阅 `CombatWon`（设 `_combatWonPending=true`）与 `CombatEnded`；
  - `OnCombatEnded`: Stop WAV；若本场 won（CombatWon 触发过）→ `PlayVictoryStinger()`。
  - `PlayVictoryStinger`：取 controller `_runState`（Backroom）→ `NRunMusicController.ResolveMusic(null, act.BgMusicOptions, act.MusicBankPaths, state.Rng.Seed)` 得到 act3_a1/a2 的 Track+Bank
    → 反射调私有 `LoadActBank(bank, track)`（读档直接进 Act4 时 bank 可能没加载）→ `_proxy.Call("update_global_parameter","Progress",7f)` →
    `_proxy.Call("update_music", track)` → 写 `_currentTrack`；这是原版的 FMOD act 音乐事件，但 global Progress 一开始就是 CombatEnd → 只出过场，没有战斗 BGM。
    timer 12s 的兜底停止（`SceneTreeTimer`；epoch 避免误杀下一场）。
- 新 `Act4MusicUpdateTrackPatch`（prefix private `NRunMusicController.UpdateTrack(string,float)`，用类型数组选 overload）：
  - Backroom 且 `!CombatManager.Instance.IsInProgress` → `Act4Music.Silence()`（Stop WAV + proxy.stop_music）+ return false（禁止原版 UpdateTrack 给已经 ended 的 FMOD 换段继续响）。
  - 战斗内（IsInProgress true）放行原版（StartCombatInternal line634 设 Progress）。
  - 这使：胜利 line 1444 的 UpdateTrack 立即静 WAV（不设 7）→ line 1447 CombatEnded → stinger；进入地图/火堆/商店（RunManager line1307 的 UpdateTrack，非战斗）→ 立即停掉 stinger；12s timer 保证奖励界面停留过久也停。
  - 普通 `UpdateMusic` prefix 的 Backroom 分支改用 `Act4Music.Silence()`；PlayCustomMusic prefix 用 `Act4Music.StopFmodMusic`（helper 搬到 Act4Music）。
  - 新补丁类 1 个 → 总 50（另有商店 1 个，见下）。

### 113.2 商店遗物描述 / 删牌描述乱码

- `Act4ShopTooltipText.ShowWithGibberishTitle(slot, tips, gibberishString)` → **ShowWithGibberishText(slot, tips, MerchantEntry entry)**：
  对每条 HoverTip 调 `GibberishTip(tip,entry,index)`（Title + Description 都换 `Act4ShopText.Gibberish`，`tip_title_i`/`tip_desc_i`），首条 Title 仍用 `"name"` seed；
  `NMerchantRelic`、`NMerchantPotion` 的 CreateHoverTip prefix 改调这个 → 遗物/药水描述文本也乱码。
- 新 `Act4ShopCardRemovalTooltipPatch`（`NMerchantCardRemoval.CreateHoverTip` prefix）：Backroom 的 MerchantCardRemovalEntry →
  反射取 private `Title`/`Description` LocString，`description.Add("Amount", MerchantCardRemovalEntry.PriceIncrease)`（保留占位符）→ `new HoverTip(title,description)` →
  走 `ShowWithGibberishText` → 删牌服务标题+描述乱码，位置/对齐照原版（NMerchantSlot 的 hitbox、左右对齐）。
- 原卡牌描述 patch、卡牌悬停 tips patch、价格/名字 patch 不动。

### 113.3 自检

- dotnet build 0 error；pck `53A04BB2` / dll `88F7D512`；启动 50/50 补丁、无异常。
- 未实机听：胜利过场依赖 FMOD「新建事件时 Progress=CombatEnd」的行为；若没声/不对，需要再看 godot.log（`LoadActBank` 或 `update_global_parameter` 报错），或改为启动后再次设 Progress。

---

## 114. 2026-12-20 胜利音效仍无声：stinger 改为按原版顺序，先建事件(Progress=6)再切 CombatEnd(7)

- 用户反馈：`480e46a` 的 stinger 还是没声；最新 godot.log 无任何 FMOD/异常报错，日志只有战斗/奖励正常、MainMenu 退出；
  说明 `LoadActBank` 可能成功/没有异常，问题在 FMOD 事件启动状态。
- 重新比照原版顺序（NRunMusicController.UpdateMusic + CombatManager）：
  1. `update_music(track)` **先创建 event 并 start**（此时 global Progress 是本次战斗 StartCombatInternal line634 UpdateTrack 设的 `Elite=6`；第4幕 Boss 映射 GetTrack(Boss)=Elite，Elite 同样 6）；
  2. 再 `update_global_parameter("Progress", CombatEnd=7)` → FMOD 才会从 6→7 触发 CombatEnd 过场/胜利 jingle。
  - 上一版 `480e46a` 是**先设 7 再 update_music** → 新事件一开始就落在最终状态，没有从 Elite 切到 CombatEnd 的 transition → 可能无声。
- 改 `Act4Music.PlayVictoryStinger`：`proxy.Call("update_music", track)` → `proxy.Call("update_global_parameter","Progress",7f)` → 设置 `_currentTrack`；其它逻辑（LoadActBank、12s timer、胜利 only）不变。
- 加诊断 GD.Print 到 `/Wizard/Music/`：
  CombatWon、CombatEnded won=、UpdateTrack silence(Backroom,outside combat)、victory stinger: track、LoadActBank failed、stinger timer stop。
  下次用户试后 log 会明确走到哪一步、是否被后续 UpdateTrack 掐掉。
- dotnet build 0 error；部署 pck `CB8C7BCA` / dll `C0496BA5`；启动 50/50 无异常。未实机听。

---

## 115. 2026-12-20 胜利音效改为「静音的原版 FMOD 事件」；Demise P2_2 加塞牌图标；不死保底与诊断

### 115.1 胜利音效（第3次修，按 vanilla 时序保留完整事件）

- 用户反馈 `5a61809` 只听到一点尾音。日志（`[Wizard/Music]`）显示 CombatWon→silence→CombatEnded→stinger 启动 936/1027 都到了；第一次 950 进下一房间被 silence，第二次 1039 是 12s timer stop。说明并不是没启动，而是「新事件再切 Progress」出来的过场只有尾段。
- 改动：**战斗一开始另起一个原版 FMOD act 音乐事件，volume=0 全程静音跑着**（带完整播放进度），胜利时恢复 volume=1 并让原版 UpdateTrack 的 Progress 从 6→7 → 与 vanilla 完全同一事件/时序的 CombatEnd 过场。
  - `Act4Music.StartMutedVanillaMusicForCombat(controller)`：PlayCustomMusic prefix 在 Act4Music.Play(WAV) 之后调用；
    ResolveMusic(null, act.BgMusicOptions, act.MusicBankPaths, rng.Seed) → LoadActBank → `_proxy.update_music(track)` → `_proxy.update_global_parameter("Progress",0f)`（同原版 UpdateMusic） →
    `_proxy.Get("_musicEv").AsGodotObject()?.Call("set_volume", 0f)` 静音 → 记录 `_currentTrack`。随后 StartCombatInternal line634 UpdateTrack（IsInProgress=true）放行原版设 6(Elite)。
  - `Act4MusicUpdateTrackPatch`：Backroom && !IsInProgress 时若 `CombatWonPending`（CombatWon 在 line1440 已触发，早于 line1444 UpdateTrack）→
    `UnmuteCombatMusic(controller)`（把 `_proxy.Get("_musicEv")` 设 volume 1）+ return true 放行原版 UpdateTrack → 原版把 Progress 设 CombatEnd=7 → 完整胜利过场。
    若 not won → 原 `Silence()` + return false（不设置 7）。
  - `OnCombatEnded`：Stop WAV；won → `ScheduleStingerStop()`（12s SceneTreeTimer，epoch 复用 `_stingerEpoch`）; 不再「胜利后新建 FMOD 事件」。
  - `OnCombatWon` 设 `_combatWonPending=true` 并打印；`CombatWonPending` 公共只读；`OnCombatEnded` 开头读取后清零。
  - 旧 `PlayVictoryStinger` 已删除；LoadActBankMethod 仍用于静音事件启动。
  - 失败：不播 victory stinger；原版 game_over（CreatureCmd 独立 NAudioManager.PlayMusic）不受影响。
- 新日志：muted vanilla combat track started: <track>；unmute vanilla combat track for victory；victory stinger: ... timer armed；timer stop；UpdateTrack silence...
- 未实机验证（CUA 对该游戏的用户授权这次超时自动拒绝，未重试；仅 build+startup 自检）。待用户再试。

### 115.2 Demise P2_2 意图图标补全

- `VariantDemise.cs` p22：`new BuffIntent()` → **`new StatusIntent(7), new BuffIntent()`**（塞 7 张状态牌 + 强化；design 顺序）。P2_2 仍 `P2FillHand` 7 张随机状态进手牌 + Strength+1。

### 115.3 三阶段「不死」必挂 + 兜底 + 诊断

- 用户反馈三阶段不死 buff 不显示（X=0 时进入三阶段）。
- 保留原流程（Ward 阶段2命中阈值 → `PowerCmd.Apply<Undying>(1)` → SuppressThisSideTurn → NotifyPhaseChanged(3) → Remove Ward）。
- 在 `VariantDemiseWardPower`（using Godot）加 `[Wizard/Demise]` 诊断日志：
  `phase2→3 PowerCmd.Apply returned=<bool>, hasUndying=..., hp=..., x=...`；
  Ward 移除后 `hasUndying=..., ward=...`。
- **保底**：若 PowerCmd.Apply 后（或 Remove Ward 后）`Owner.HasPower<VariantDemiseUndyingPower>()` 仍为 false 且 `Owner.IsAlive`：
  `PowerModel fallback = ModelDb.Power<VariantDemiseUndyingPower>().ToMutable(); fallback.ApplyInternal(Owner, 1m);`
  并打印 fallback 日志 → 即使某些 hook 把 Apply 的 amount 归零/静默跳过，也保证三阶段必有不死实例。
  （`ModelDb.Power<T>().ToMutable()` 返回 PowerModel，不能赋给 VariantDemiseUndyingPower —— 已按 PowerModel 编译。）
- 未加 IsVisible 覆盖（PowerModel.IsVisible 对普通 enemy power 本就 true，Target 默认 null）。
- build 0 error；部署 pck `450CF943` / dll `9581F210`；50/50 启动无异常。未实机进 Demise 验证。

---

## 116. 2026-12-20 按 design.md 新写内容填文案 + 前置事件权重/遗物池 + 建筑师持证对话 + Demise 无死亡 VFX

design.md 本轮只改了 ACT IV 前置事件 / 通行证 / 休息处 / 建筑师 / 胜利结算几段（20 added lines）。

### 116.1 新增/更新文案（zhs + eng）

- `WIZARD-TICKETS_MACHINE.title`：zhs 转折点 / eng Checkpoint（旧 售票机/Ticket Machine）。
- `pages.INITIAL.description`：售票机的两段新描述（`[gold]`、`[sine][blue]“滋滋~~”[/blue][/sine]` 等 markup 照 design）。
- 选项标题：OPT1 你的智识 / Your Intellect；OPT2 你的鲜血 / Your Blood；OPT3 “会员专属” / “Members Only”；OPT4 离开不变。
- OPT3_LOCKED.description：`需要持有遗物[gold]尘封魔典[/gold]或[gold]欧洛巴斯之触[/gold]。`（以及英文名）。
- 四个后续页：REMOVED / MAX_HP / NIGHTMARE / LEAVE 的 description 按 design 新文替换；NIGHTMARE 原文有两处 BBCode 笔误（`[gold]会员优惠[gold]`、`[sine]…响声[sine]`）已按闭合 `[/gold]` / `[/sine]` 写。
- `WIZARD-THE_PASS.description` = 这件遗物没有效果。/ `flavor` = 来自一台奇怪的机器。带着它似乎能允许你去往某个“特别的地方”。（eng 同步）。
- `WIZARD-BACKROOM.restSitePrompt`：包 `[red]…[/red]`（zhs、eng）。
- 建筑师持证专属对话 (新 keys，`ancients` 表)：`THE_ARCHITECT.talk.WIZARD-THE_PASS.0-0..3.ancient` + 前 3 行的 `.next`=继续/Continue，文案照 design 的 ...... / ...你带着那个东西。 / ... / ...；只加 zhs/eng（jpn/zht 本来没这些 event/pass keys）。
- 胜利结算“点前进”即原版 `gameplay_ui.PROCEED_BUTTON`（zhs 已经是 前进），无需改。

### 116.2 新写规则/行为实现

- `TicketsMachine.PickWeightedRemovalCards`：把 `StableShuffle.Take(5)` 换成**按稀有度分组权重**抽 5 次：
  Rare|Ancient 同组 3.5、Uncommon 3.5、Common 2.0、其它可移除（Basic/诅咒等）归 1.0；
  每轮只把剩余非空组计入 pool，按权重选组，组内 `Rng.NextInt` 均匀选牌，然后移出本地 remaining；5 张选完才 `CardPileCmd.RemoveFromDeck(cards)`（一次删）。
  组权重不是逐张权重；未列稀有度(诅咒等)以 1.0 兜底。
- Option4：`RelicFactory.PullNextRelicFromFront(Owner, Rng)` (会 RollRarity 含 Rare) → **只 Common/Uncommon**：`Rng.NextBool()?Common:Uncommon`，先抽一档；若返回 `RelicFactory.FallbackRelic`（该档池空）再试另一档；再 Obtain(ToMutable())。
- `Act4FlowPatches` 新 `Act4ArchitectPassDialoguePatch` (HarmonyPrefix `TheArchitect.LoadDialogue`，新补丁总数 50→51)：
  若 `Act4Flow.AllPlayersHavePass(state)` → 用 `new AncientDialogue("", "", "", "")` 4 行专属对话替换 `_dialogue`（LineText=`THE_ARCHITECT.talk.WIZARD-THE_PASS.0-{i}.ancient`，Speaker=Ancient，前3行 NextButtonText 新 keys），return false。
  StartAttackers/EndAttackers 默认 None → 不出任何玩家/建筑师攻击动画；最后 CreateProceedOption (PROCEED→继续) → WinRun → RunManager.WinRun prefix gate → ACT IV。
  无证仍走原版对话/逻辑。
- `VariantDemise` 加 `public override bool ShouldFadeAfterDeath => false;`：按 design“不播放倒下动画”（跳过 NCreature.AnimDie 的 NMonsterDeathVfx death fade；依旧走正常胜利结算/前进）。
  （注意：这意味着伴生的 enemy_fade death sfx 也不会播；design 只提动画。）
- 之前 42c1877 的 Undying 兜底/诊断仍在；用户澄清不死图标其实显示，只是纯黑图标对比度问题，非 bug（用户自己要换色，不改逻辑）。

### 116.3 自检

- dotnet build 0 error；pck `EF95EF0C` / dll `83A46B5A`；启动 51/51 全部成功，Act4ArchitectPassDialoguePatch 已应用，无缺失本地化/异常。
- 未实机跑新文案/加权/Architect 对话；用户其它 WIP（design.md、undying power png）未提交。

---

## 117. 2026-12-21 澄清：其他特殊牌/诅咒与初始牌共享同一个 1.0 权重档（=1/10）

- 用户：选项1 的其它特殊牌和诅咒牌与初始牌合并到一个权重范围，即共享那个 1/10。
- **`TicketsMachine.RemovalWeightClass` 已经就是这个行为**：`_ => CardRarity.Basic` 把所有其它可移除稀有度（Curse/Event/Status/Quest/Token/None）和 Basic 映射成同一个 key；
  `PickWeightedRemovalCards` 的 `GroupBy(c => RemovalWeightClass(c.Rarity))` 把它们合成**一个** group，`RemovalWeight(Basic)=1.0` 只加一次。
  总权重 = 3.5(Rare+Ancient) + 3.5(Uncommon) + 2(Common) + 1(Basic+其它) = 10 → 这组合计占 1/10。
  不是每张/每种特殊牌各拿 1.0；纯函数逻辑未改（本轮只补了注释说明）。
- build 0 error；部署 pck `F4276EB1` / dll `20474082`；启动 51/51 无异常。

---

## 118. 2026-12-21 打磨：火堆红字 / Faded 复用 Tainted 叠层特效 / 遗忘·模仿·仇恨·增生文案重写

### 118.1 火堆 `[red]` 原文显示

- 原因：`Act4RestSiteHeaderPatch` 把表头写进 `MegaLabel`（继承 Label，不是 RichText），不会解析 BBCode。
- 修：locale `WIZARD-BACKROOM.restSitePrompt` zhs/eng 去掉 `[red]…[/red]`，改回纯文本；
  patch 在 SetTextAutoSize 后 `header.AddThemeColorOverride("font_color", new Color("FF5555"))`（game StsColors.red = #FF5555）。
  → 整句红色，不再出现字面标签。

### 118.2 褪色用原版 Tainted 的牌面特效

- 原版 Tainted 的视觉由 affliction overlay 场景提供：`res://scenes/cards/overlays/afflictions/tainted.tscn` →
  `res://scenes/vfx/ui/card/afflictions/tainted/vfx_ui_card_affliction_tainted.tscn`（紫色 vignette/glow + vfx_container）。
- 新增 `src/scenes/cards/overlays/afflictions/wizard-faded.tscn`（Faded 的 Id=WIZARD-FADED 对应的 OverlayPath），
  内容直接复用原版 tainted 的 vfx 子场景（Wrapper Control，anchors_preset=0，子实例 layout_mode=1）。
  没有复制 tainted.tscn 的 uid（避免与 vanilla uid 冲突）；外层 scene 由 Godot 重新给 uid。
- 已用 gdre 列 game pck 确认两个 vanilla 资源路径在已装版本存在；build pck 包含 wizard-faded.tscn。
  `AfflictionModel.HasOverlay` 现在为 true → `NCard.ReloadOverlay` 自动实例化给目标牌加同一视觉。

### 118.3 Buff 文案重写（zhs+eng，description 与 smartDescription 同步）

- **遗忘 `VariantOblivionPower`**：
  `玩家每打出6张牌，就给玩家手中的1张牌施加[gold]褪色[/gold]。本回合已打出{Value}张牌。`
  需要真实计数：之前 smart 写的 `{Amount}` 不对（那是 Amount，非 _playedThisTurn）。
  给该 power 新增 `Value => _playedThisTurn`、`ValueKey="Value"` 的 DynamicVar，`SyncValue()` 更新 DynamicVars[Value].BaseValue；
  AfterApplied 同步，BeforeSideTurnStart reset 0 → SyncValue，AfterCardPlayed 每张后 SyncValue（替换原 InvokeDisplayAmountChanged）。
  `DisplayAmount` 不变（0–5）。
- **模仿 VariantDemiseMimicPower**：`玩家每累积获得2点力量或法术增益，该敌人就获得1点力量。`（不再提余数/共享池/临时力量等；description/smart 同文）。计数 0/1 仍保留在图标但文案不引用。
- **仇恨 VariantDemiseYPower**：
  `玩家在回合内每次给予该敌人负面效果时，该敌人获得等量于其层数的[gold]仇恨[gold]，并立刻对玩家造成一次[gold]仇恨[gold]层数的可格挡伤害。[gold]仇恨[gold]每回合重置。当前层数为{Value}。`
  （沿用已有 Value DynamicVar=Amount-1；实时 0.. 层。）
- **增生 VariantDemiseXPower**：
  `玩家每生成1张卡牌，或每给予1次本回合内未给予过的负面效果，该敌人获得1层[gold]增生[gold]；玩家每消耗2张卡牌，该敌人失去1层[gold]增生[/gold]。[gold]增生[/gold]的上限为20层。该敌人的部分意图与能力和[gold]增生[/gold]的层数相关。当前层数为{Value}。`
（沿用已有 Value DynamicVar=Amount-1，实时 0..20。）
- 英文版对应重写为新文案（含 {Value}），其余 ward/undying 文案未动。

### 118.4 自检

- dotnet build 0 error；部署 pck `6E240894` / dll `3B5F60A8`；启动 51/51 无异常。
- gdre 确认 game pck 有 tainted overlay 资源、build pck 有 wizard-faded.tscn。未实机进精英/战斗验证 overlay/文案。

---

## 119. 2026-12-21 Oblivion {Value} 一直 0：AfterCardPlayed 漏了 SyncValue()

- 用户改写 `VARIANT_OBLIVION_POWER` 文案为 `已累计打出[blue]{Value}[/blue]张牌。`，但游戏一直显示白色 0。
- 根因（我的 bug）：上一轮给 VariantOblivionPower 加 DynamicVar 时，BeforeSideTurnStart / AfterApplied 调了 SyncValue，但 **AfterCardPlayed 里那行还是 `InvokeDisplayAmountChanged()`**（之前的 Python replace 缩进没匹配上，静默没改）→ 图标 DisplayAmount 变了，但 `DynamicVars["Value"].BaseValue` 一直是初始 0；格式化得到的是 `[blue]0[/blue]`。
- 修复：AfterCardPlayed 的 `_playedThisTurn = ... % 6;` 后改调 `SyncValue()`。现在每出牌都会更新 Value（0-5），回合开始 reset 也 Sync。description/smartDescription 都是用户改的带 [blue] 文案（git 里仅 zhs 工作区修改，未由我提交）；[blue] 在 rich text 里是 game 支持的语法，动态为 0→其他值应正常着色（0 时未验证实际着色，待用户确认）。
- 小检查：最新 godot.log 无 SmartFormat/异常；本次只改 VariantOblivionPower 的同步调用。
- dotnet build 0 error；部署 pck `9288EE21` / dll `FB98E701`；启动 51/51 无异常。

---

## 120. 2026-12-21 打磨：Faded/遗忘悬停关联 + 消耗 gold；Demise 胜利不再杀玩家播倒下动画；伟大法袍先于仇恨给格挡

### 120.1 Faded / Oblivion 悬停解释

- `Faded.ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)]`（using HoverTips）→ 褪色悬停里引用原版「消耗」关键字解释。
- `Faded` zhs description/extraCardText 的「消耗」改为 `[gold]消耗[/gold]`；eng `[gold]Exhaust[/gold]`。
- `VariantOblivionPower.ExtraHoverTips => HoverTipFactory.FromAffliction<Faded>(1)` → 遗忘 buff 的悬停有「褪色」解释（会带出它自己的消耗解释）。
-（Faded.cs 原为 LF 文件；编辑时保留 LF + 末尾原 CRLF，避免整文件换行 diff。）

### 120.2 打 Demise 胜利后“继续”的角色倒下动画

- 根因不在 Demise 的怪物死亡，而是 `RunManager.WinRun()`：OnEnded(victory) → `await GuaranteeKillAllPlayers()`（`CreatureCmd.Kill(player.Creature, force:true)`，玩家播死亡/倒下动画）→ ShowGameOverScreen。
- 新 `Act4Flow.WinRunStandingAsync(manager)`：只 `manager.OnEnded(isVictory:true)` + `NRun.Instance?.ShowGameOverScreen(result)`，**不调用 GuaranteeKillAllPlayers** → 角色保持站着直接胜利结算。
- 接入两处：`Act4ArchitectGatePatch`（RunManager.WinRun prefix）在 `state.Act is Backroom` 时直接返回该 Task；`Act4EnterNextActPatch` 的 Backroom 分支也改用它（原来 `__instance.WinRun()`）。
- 上一轮 `VariantDemise.ShouldFadeAfterDeath => false`（boss 死亡 VFX 关）保持（design“不播放倒下动画”针对领袖）；本轮额外解决玩家角色之后的倒下动画。
- WinRun 的其它路径/Abandon 仍原版。

### 120.3 伟大法袍格挡要早于仇恨伤害

- 普通负面 via engine Hook.AfterPowerAmountChanged：IterateHookListeners 先 allies（玩家 powers）后 enemies → MagusRobePower（玩家）已经先于 VariantDemiseYPower（敌人）执行。问题只在**燃烧**：`WizardEvents.BurnApplied` 按订阅顺序调用，Y 在开战时先订阅，MagusRobePower 后打出时追加→Y 的伤害先跑，伟大法袍格挡后到，格挡没用。
- 修 `WizardEvents.RaiseBurnApplied`：dedupe 完成后 `list = list.OrderBy(h => h.Target is MagusRobePower ? 0 : 1).ToArray();` → MagusRobePower 的处理器排到最前，先 await GainBlockForStacks，再轮到仇恨的 TriggerAsync damage（可被刚给的格挡吃）。其余订阅顺序稳定保留。
- 其它法术施加负面的顺序 unchanged。

### 120.4 自检

- dotnet build 0 error；部署 pck `9185376D` / dll `E24482E5`；启动 51/51 无异常。
- 未实机验证：看忘/褪色悬停、打 Demise 点继续是否站着进结算、燃烧施加减益时伟大法袍先给格挡再跳仇恨。

---

## 121. 2026-12-21 发布前多人安全审计（ACT IV）

用户口径：通行证各人可自由选拿/不拿；建筑师只有**全员**持证才进第四幕；第四幕可正常多人进入、后续节点照常全员投票，起点“?”必须静默跳过；触发型 buff 除“遗忘”每人独立外，其余（杀戮/仇恨/增生/模仿）全部全队共享触发。

### 121.1 已发现并修：遗忘此前是全局单实例（多人会合池计数）

- 旧：`VariantOblivion.AfterAddedToRoom` 用 `MonsterActions.ApplySelf<VariantOblivionPower>`，Applier=怪物；一个 `_playedThisTurn` → 多人时所有玩家出牌合在一起计数，且随机褪色用“最后一个出牌者”的手牌。
- 修（官方 OblivionPower 同款）：
  - `VariantOblivionPower.InstanceType => PowerInstanceType.InstancedPerApplier`；
  - `VariantOblivion.AfterAddedToRoom`：`foreach (Player player in CombatState.Players) await PowerCmd.Apply<VariantOblivionPower>(ctx, Creature, 1m, player.Creature, null)` —— 每人一份实例，Applier=该玩家；
  - `AfterCardPlayed` 仅当 `owner.Creature == Applier` 才推进自己的 `_playedThisTurn`，用该 owner 的手牌；
  - `BeforeSideTurnStart` 仅当 `side==Player && participants.Contains(Applier)` 清自己的计数（额外回合只影响 PlayersTakingExtraTurn）；
  - `AfterSideTurnEnd` 同样只清 participants 里自己的 Applier 的褪色（防额外回合误清别人）；
  - `IsVisibleInternal => Applier == null || LocalContext.IsMe(Applier)`：每名玩家只看到自己的「遗忘」图标/计数/悬停（悬停里的褪色/消耗解释照常）；
  - 动态 `Value`（{Value} 实时计数）如旧；每个实例各自一份 DynamicVars。
- 注意：`VariantOblivionPower` 的 `Applier` 从此是玩家不是怪物；`Type=Buff` 不会触发 MagusRobe（只认Debuff）。

### 121.2 已审计：其余触发型 buff 确实是「共享计数、公有触发」（未改逻辑）

- **杀戮 `VariantSlaughterPower`**：怪物身上单实例；`AfterPowerAmountChanged` 判 `power.Owner==Owner && applier.IsPlayer`（任意玩家都算），每次+1力量；BurnApplied 同样任意 player 的 landed burn → +1。共享。
- **增生 X `VariantDemiseXPower`**：怪物身上单实例；`AfterCardGeneratedForCombat` 不过滤玩家（任何玩家的生成+1）；`AfterCardExhausted` 任何玩家消耗都推同一个 `_exhaustProgress`（每2张 -1）；`AfterPowerAmountChanged` 的 `_debuffKindsThisTurn` HashSet 是共享本回合种类；`BeforeSideTurnStart` 每 side turn 清一次（多人玩家 side turn 是全员同一回合，符合“本回合”共享）。均共享。
- **仇恨 Y `VariantDemiseYPower`**：怪物身上单实例；`AfterPowerAmountChanged` 任意 `applier.IsPlayer` 给 Owner 上负面都进 `TriggerAsync`；BurnApplied 同样；Value 共享，每次累加；BeforeSideTurnStart 每 side turn 清一次 → 多人不按玩家分开重置。共享。
- **模仿 `VariantDemiseMimicPower`**：怪物身上单实例；AfterPowerAmountChanged 只判 `power.Owner.IsPlayer`（所有玩家的 StrengthPower/SpellPowerPower 正向增加都累积到同一 `_remainder`），floor total/2 → 敌 +力量。共享。
- 其它 buff（Ward/Undying）单实例在 Demise 身上，天然共享；Doormaker 的 Hunger/Grasp 本来就遍历 `Owner.CombatState.Allies` 所有玩家。

### 121.3 多人流程核对（未改 / 小补）

- **事件**：`TicketsMachine` 仍是 EventModel 默认 `IsShared=false`（未 override）→ 每人独立选项、可各自拿/不拿；`Act4EventInjectionPatch` 已无 Players.Count==1 限制。每人自己的 Option 给 `Owner` 自己的 ThePass。
- **建筑师门槛**：`Act4Flow.CanEnterAfterArchitect = CurrentActIndex==2 && CurrentRoom is TheArchitect && !HasBackroom && AllPlayersHavePass`。任意一人无证 → 全体 false → 大家走原版 WinRun 正常结局，不进第四幕。
- **对话**：Act4ArchitectPassDialoguePatch 只在 AllPlayersHavePass 时替换 LoadDialogue（每客户端各自读取同一 RunState，结论一致）。
- **全员投进幕票**：`TheArchitect.WinRun` → RunManager.WinRun prefix → `ActChangeSynchronizer.SetLocalPlayerReady()` → `VoteToMoveToNextActAction` 在各端执行 → 全员 ready 后 `MoveToNextAct` 每端调用 `EnterNextAct`（不是 host-only）→ 各端同样 append Backroom/回血/EnterAct → 一起进入。
- **起点“?”**：仍由 `EnterBackroomAsync` 在 EnterAct 后 `state.VisitedMapCoords.Count==0` 时**直接 `manager.EnterMapCoord(start)`（不走 MapSelectionSynchronizer 投票）** 静默跳过；各端都执行同一路径。
  本轮补充和原版无 Neow 自动起点完全一致的周边：`if (NRun.Instance != null) NMapScreen.Instance?.InitMarker(start.coord); await EnterMapCoord(start); NMapScreen.Instance?.RefreshAllMapPointVotes();`（新增 using MegaCrit.Sts2.Core.Nodes.Screens.Map）。
  EnterMapCoordInternal 末尾会 AfterMapLocationChanged → 重置多人 map votes；之后 Doormaker→休息→商店→精英→Demise 正常节点全部由原版 MapSelectionSynchronizer 投票（所有人选才走；失败/未投票不前进）。
- **地图**：`Act4MapTravelabilityPatch.Reapply` 用共享 `state.VisitedMapCoords` + Children；所有客户端同状态得到同一组可走点，不绕过投票。`Visit` 由原版 MoveToMapCoordAction 同步。
- **回血**：HealOnBackroomEntryAsync 的 `foreach state.Players` 每人各做 MaxHp-Current（WearyTraveler*0.8，与入幕回血同式），多人已覆盖。
- **奖励/UI/音乐**：Act4FirstBossRewardsPatch 的 RewardsSet 本身是 per-Player（RewardsCmd per player）→本补丁只对每个玩家各自的 set 补 GenerateRewardsFor；UI/Shop乱码/背景/音乐各自本地，无共享状态改动。地图布局/起点 RollRoomTypeFor 都是各端同一 shared state 计算。
- 未发现其它单机假设（除 UI LocalContext 预览）：局部日志已打印但未在真联机实测；需两台机器同包（Wizard.dll+pck 一致）。

### 121.4 自检

- dotnet build 0 error；部署 pck `344BFADD` / dll `2A9E2211`；启动 51/51 无异常。
- 未真机多人联机；本轮是代码级审计 + 修复。

---

## 122. 2026-12-21 发布 v0.7.5（第4幕「密室」）

### 122.1 发布产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` 0.7.0 → **0.7.5**；README 当前版本/内容量：**48 个能力 / 11 个遗物 / 5 个专属事件**（+第4幕前置事件） |
| `Wizard.dll` | 515,072 B，MD5 **C353AB3A**，SHA256 3A513DFA… |
| `Wizard.pck` | 298,304,772 B，MD5 **35565B61**，SHA256 A8EF8B7A… |
| `Wizard.json` | 416 B，MD5 **0EE99CC6** |
| `WizardAlt.pck` | 143,363,044 B，MD5 **2E189F15**（跟随默认 build 重建/B 包同步上传目录） |
| GitHub Release | https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.7.5 — `Wizard-v0.7.5.zip` 289,742,339 B / SHA256 `72e9270…1e08bb`（与 API digest 完全一致；zip 仅 dll/json/pck） |
| 工坊 | item 3807136195 上传成功；API file_size **442,183,339 B** = dll + json + pck + README + WizardAlt 精确和；time_updated **1797788612**（2026-12-21 01:43:32 +08） |
| 发布提交 | f9fe806（README/manifest/releases 文件）；CONTEXT 在本节后另有 doc-only commit |

### 122.2 文案改动（按要求只改“其他”）

- 新建 `docs/releases/v0.7.5.md`（双语），本版标题“新增第4幕「密室」”，**其他 / Other** 4 条：
  第4幕「密室」、前置事件「转折点」+遗物「通行证」（每人自由拿、全员持证才进）、新怪物（门扉缔造者、异变体：杀戮/遗忘/死亡）、第4幕新剧情线与胜利结局。
  内容量行 96 卡（90 抽池）/ 48 能力 / 11 遗物 / 3 药水 / 5 特殊事件 / 5 特殊怪物 / 9 先古。
- `WizardWorkspace/workshop.json`（**不在 git 仓库**）：**只重写了 `[b]Other[/b]` 与 `[b]其他[/b]` 两个段落的旧条目**为新的 Act4 双语各两条（为了 8000B 上限），并顺手把内容量数字 9→11 遗物 / 4→5 特殊事件 / 1→5 特殊怪物；
  `changeNote` 改为 bilingual v0.7.5 摘要；新简介 UTF-8 **7903 B**（<8000；旧 7890 很紧，释放旧 Other 文字后新增）。
  备份：`WizardWorkspace/workshop.json.v075`（旧 v070 保留）。
- 上传前已把 mods\Wizard 的 dll/json/pck+WizardAlt 复制到 WizardWorkspace\content 并校验 MD5 全部匹配；
  `ModUploader.exe upload -w ...\WizardWorkspace -i 3807136195` 退出 0，日志成功；Steam API result=1，title=巫师 / Wizard。
  （本机 Steam workshop cache 目录还是旧文件，但 API file_size 已是新值，说明服务器上传成功；本机仍被 mods\Wizard 的 v0.7.5 覆盖。）

### 122.3 构建/自检

- `build.ps1 -NoCommit`（**不带 SkipAltArt**，重建 B 包并自动同步 uploader 的 WizardAlt.pck）；0 编译错误；已部署 mods\Wizard、pck/dll 哈希匹配。
- 启动自检：51/51 补丁，无本地化缺失/异常；日志提示 local v0.7.5 > steam v0.7.0 而禁用旧工坊副本。
- GitHub release 创建成功，draft=false/prerelease=false，asset 大小/digest 与本地 sha256 完全一致；tag v0.7.5 指向 f9fe806（之后只追加 CONTEXT，不再动构建）。
- 根目录生成的 mod-uploader.log 是上传临时日志，已删除未入库。

---

## 123. 2026-12-21 检查点第三选项：梦魇 red + 卡解释悬停（四语言）

- `TicketsMachine.Option3()`：引入 `MegaCrit.Sts2.Core.HoverTips`，`IHoverTip[] nightmareTips = HoverTipFactory.FromCardWithCardHoverTips<WizardNightmare>().ToArray();`
  （与原版 Amalgamator / OceanUnknown 选项同款：卡面预览 + Nightmare 的完整关键词悬停）。
  可用/锁定分支都传入：`Option(ChooseOption3, T("OPT3"), D("OPT3"), nightmareTips)` / `LockedOption("OPT3_LOCKED", "INITIAL", nightmareTips)`。
- 四个语言（zhs / eng / jpn / zht）的 `WIZARD-TICKETS_MACHINE.pages.INITIAL.options.OPT3.description` 给梦魇套 `[red]…[/red]`：
  - zhs：将一张[red]梦魇[/red]加入你的牌组。获得[gold]通行证[/gold]。
  - eng：Add a [red]Nightmare[/red] to your deck. Obtain The Pass.
  - jpn：デッキに[red]悪夢[/red]を1枚加える。通行証を獲得する。
  - zht：將 1 張[red]夢魘[/red]加入你的牌組。獲得通行證。
- `dotnet build` 0 error；`build.ps1 -SkipAltArt -NoCommit` 部署 pck `B1493C66` / dll `74E04D70`；启动自检 51/51、无缺失/异常。
- 未改版本号/未重新发布（小调整，沿 v0.7.5 本地构建）。

---

## 124. 2026-12-21 多人第4幕进 Doormaker 黑屏：原版血量缩放只认 actIndex 0/1/2

- 最新 `%APPDATA%\SlayTheSpire2\logs\godot.log` 首个致命错误：
  `GameAction MoveToMapCoordAction ... MapCoord (3, 4) completed with exception: System.ArgumentOutOfRangeException: Invalid act index for HP scaling (Parameter 'actIndex') Actual value was 3.`
  调用链：`CombatState.CreateCreature` → `Creature.ScaleMonsterHpForMultiplayer` → `ScaleHpForMultiplayer` → `MultiplayerScalingModel.GetMultiplayerScaling(encounter, RunState.CurrentActIndex)`；`CombatRoom.StartCombat` 中断在 Doormaker 战前 → 黑屏卡死。之后日志刷的 1041 条 `Received message with length 70 and first byte 55...` 是动作失败后联机状态失配的后果，不是根因。
- 原版 `MultiplayerScalingModel.GetMultiplayerScaling` 只 switch 0/1/2，default 抛错；新增 Backroom 是 actIndex 3。
- 修：`Act4FlowPatches.cs` 追加 `Act4MultiplayerScalingPatch`（HarmonyPrefix `GetMultiplayerScaling`）：仅 actIndex==3 接管，Boss→1.3m、非 Boss→1.2m（对齐原版第三幕）；其余 actIndex 走原方法。
  该静态方法同时被 `Creature.ScaleHpForMultiplayer`、`MultiplayerScalingModel.ModifyBlockMultiplicative`（>2人）、`PowerModel.GetScaledAmountForMultiplayer` 调用 → 血量/格挡/启用缩放的能力一并覆盖。
- 自检：`dotnet build` 0 error；部署 pck `BB951BD0` / dll `691AC483`；启动 52/52 补丁（新增 `Act4MultiplayerScalingPatch -> 1 个方法`），无异常/缺失。未改版本号、未重新上传工坊；待联机复测 Doormaker 进门。

---

## 125. 2026-12-21 B 版删掉 Railgun 替换图：Godot 孤儿 imported ctex 仍在覆盖 A 版

- 现象：`art_alt\Wizard\images\cards` 已无 `Railgun.png`（也无 `Railgun.png.import`），但开 B 版美术仍显示已弃用的 Railgun 替换卡图。
- 根因：`art_alt\.godot\imported` 里残留孤儿 `Railgun.png-e99d48b0ac63d166ff9ea754b13a3ce2.ctex` + `.md5`。`make_alt_art_pck.py` 打包整个 `.godot/imported`；虽然 alt 没有对应 `.import`，但 A 版 `src/.godot/imported` 的 `.import` 指向**同一路径的 imported ctex**，B 包 `replaceFiles:true` 就会把 A 版解析到的纹理换成旧 B 图。Godot `--import` 不会自动删已删源图的旧 imported。
- 诊断核对：旧 `build/WizardAlt.pck` 列表 526 项 / imported 287（142 ctex + 145 md5），含 2 个 Railgun 文件；111 个当前 alt 源应有 111 ctex + 111 md5。旧缓存里另有 31 个孤儿 ctex + 34 个孤儿 md5（含 AetherArrow 等旧美术/参考图的已废 ctex）。
- 修：修改 `reference/tools/make_alt_art_pck.py`（**reference/ 被 .gitignore，不入库**）：Godot import 后扫描现存 `*.import` 里的 `res://.godot/imported/...` 引用（ctex 同时保留其同名 md5），删除所有未引用孤儿再打包。本次真删 **65** 个（31 ctex +34 md5），重建后 imported 222 / 总 461 项，Railgun 0；111 张当前 alt png 全在。`build/WizardAlt.pck` 143,363,044→**122,805,924 B**（−20,557,120 B），MD5 `2E189F15`→**09DFFC15**。
- 部署：已复制新 alt 到 `mods\Wizard\WizardAlt.pck` 和 `WizardWorkspace\content\WizardAlt.pck`（md5 均 09DFFC15）；未重新测/未上传工坊（主 pck/dll 仍 `BB951BD0`/`691AC483`）。启动自检仍 52/52、日志显示已挂载替换美术包、无异常。
- 文档：`docs/ALT_ART.md` 的“细节”已加该坑与自动清理说明。

---

## 126. 2026-12-21 Demise 转阶段阈值改为 MaxHp 的 2/3、1/3（多人缩放后不再写死）

- 旧：`VariantDemiseWardPower` 用常量 592/606、296/303（仅对应单人 888/909 血）。多人引擎 HP 倍率后 MaxHp 变 2308 等，阈值仍是 592/296，阶段比例错。
- 新：`ThresholdForPhase(int phase, int maxHp)`（阶段1=`maxHp*2/3`，阶段2=`maxHp/3`，int 向下取整；单人与旧值一致，例如 888→592/296、909→606/303；2人 2308→1538/769；A8 2人 2363→1575/787）。
  - `VariantDemise.AfterAddedToRoom` 传 `ThresholdForPhase(1, Creature.MaxHp)`（`CombatState.CreateCreature` 先 `ScaleMonsterHpForMultiplayer`，`AfterAddedToRoom` 由其后的 `AfterCreatureAdded` 调用 → MaxHp 已是缩放后总 HP）。
  - Ward 内新增实例重载 `ThresholdForPhase(phase)` 读 `Owner.MaxHp`；`Phase` 由 `Amount == Phase1 阈值` 反推（保留读档恢复逻辑），`AfterCurrentHpChanged` / 锁血 / ModifyAmount 全用动态阈值；删掉四个旧常量和 Ascension 引用。
  - 代码注释 + `docs/design.md` 的 592/296 段描述同步改为 2/3、1/3 MaxHp；四语言 `VARIANT_DEMISE_WARD_POWER.description` 也去掉 592/606/296/303，改成最大生命值 2/3→1/3 描述（`smartDescription` 的 `{Amount}` 原本动态，未改）。
- 自检：dotnet build 0 error；部署 pck `489AD05B` / dll `F305DDF3`；启动 52/52、无缺失/异常。未上传工坊。

---

## 127. 2026-12-21 Ward 描述改用 {Amount} 显示精确阈值

- 用户要求不要只写“最大生命值的 2/3 / 1/3”，要引用变量给精确值。
- 四语言 `WIZARD-VARIANT_DEMISE_WARD_POWER.description` 改为使用已有动态变量 `[blue]{Amount}[/blue]`（阶段1=2/3 MaxHp 的整数阈值；阶段2 切换后=1/3 MaxHp 阈值）；`smartDescription` 原本已用 `{Amount}`，未改。
- 例：zhs `当生命值降至 [blue]{Amount}[/blue] 或以下时，本回合不会再受到伤害。到达阈值后进入下一阶段，随后被「不死」替换。`；en/jp/zht 同步。
- 动态阈值逻辑仍为 §126（floor MaxHp*2/3 / MaxHp/3，Owner.MaxHp 已含多人缩放）。
- `build.ps1 -SkipAltArt -NoCommit` 部署 pck `A2B1D4F2` / dll `C344690C`；启动 52/52、无缺失/异常。

---

## 128. 2026-12-22 Demise：X 只看生成，Y 多人每人独立计数/结算

用户先改了 `docs/design.md`（当时未提交）：X 删掉“本回合未给予过的负面效果”增加；Y 加“每个玩家分别计数”。已按此实现，并在设计行补了“分别结算”。

### 128.1 增生 X（`VariantDemiseXPower`）

- 只由「玩家生成卡牌」+1（`AfterCardGeneratedForCombat` creator != null，原逻辑保留）；每消耗 2 张牌 -1（含 Ethereal），上限 20，下限 0，均不变。
- 删除整套给予负面效果计数：`_debuffKindsThisTurn`、`AfterPowerAmountChanged`、`OnBurnApplied`、`BeforeSideTurnStart`、`AfterApplied` 里的 WizardEvents 订阅、`AfterRemoved`/`AfterCombatEnd`/`Unsubscribe`、`_subscribed`。X 不再订阅 BurnApplied；`AfterApplied` 只保留 `SyncValue()`。
- 注意：全知形态/恶名圣物还在用“本回合新种类负面”的独立逻辑，未动。

### 128.2 仇恨 Y（`VariantDemiseYPower`）

- 原单实例共享计数 → `InstanceType => PowerInstanceType.InstancedPerApplier`；`VariantDemise.AfterAddedToRoom` 对 `CombatState.Players` 每名玩家 `PowerCmd.Apply<VariantDemiseYPower>(..., 1m, player.Creature, null)` 各挂一份（Applier=该玩家）。
- `AfterPowerAmountChanged` 和 `OnBurnApplied` 的 player 过滤改成 `applier == Applier` → 只响应自己给的负面；`TriggerAsync` 仍给同一个 applier 造成新 Y 值的可格挡伤害 → 每人独立计数、独立结算，不再互加/互打。
- `IsVisibleInternal => Applier == null || LocalContext.IsMe(Applier)`：各客户端只看到自己的仇恨图标/当前 Value；每实例 `_resolving` 独立。
- `BeforeSideTurnStart` 维持旧行为（每个 side turn 开始每实例清零自己的 Y）；数值/无来源伤害公式/上限不限均未改。

### 128.3 文案/文档/自检

- 四语言 `WIZARD-VARIANT_DEMISE_X_POWER.description` + `smartDescription` 删掉“或给予本回合未给过的负面”触发句；`..._Y_POWER` 两段改为“每名玩家分别累积/只对该玩家结算”的中英日繁表述。
- `docs/design.md` X/Y 两行按用户修改保留，Y 末尾改为“（每个玩家分别计数、分别结算）”。
- `dotnet build` 0 error；部署 pck `C9505DA2` / dll `7AA5C9AC`；启动 52/52、无缺失/异常。未上传工坊。

---

## 129. 2026-12-22 发布 v0.7.6（第四幕部分联机异常）

### 129.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` 0.7.5 → **0.7.6**；README 当前版本同步 0.7.6 |
| `Wizard.dll` | 513,536 B，MD5 **3FD4961E** |
| `Wizard.pck` | 298,299,620 B，MD5 **7F8336C8** |
| `Wizard.json` | 416 B，MD5 **F979279E** |
| `WizardAlt.pck` | 122,805,924 B，MD5 **09DFFC15**（未变；已随 build 再同步 uploader） |
| 工坊 | 上传成功；API time_updated 1797951611（2026-12-22 23:00:11），file_size **421,619,531** = 298,299,620+122,805,924+513,536+416+35 |
| 发布提交 | 6615dba（README/manifest/releases）；该提交后又有本 CONTEXT 提交 |
| GitHub Release | https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.7.6 — `Wizard-v0.7.6.zip` 289,741,082 B，SHA256 `E18A91630F1985C17746F8549FA1E2DCEF209CC79DE3798AC0B05A7BB261487E`，API digest 一致，draft=false/latest |
| 版本文案 | 新建 `docs/releases/v0.7.6.md`，中英各只写修复条：`修复了第四幕的部分联机异常问题。` / `Fixed some multiplayer issues in Act IV.` |

### 129.2 简介改动

- 按要求只在 `Bug fixes` / `问题修复` 列表首部各加一条（英 `Fixed some multiplayer issues in Act IV.`、中 `修复了第四幕的部分联机异常问题。`）；未逐项罗列本轮 0.7.5 后的多项修复。
- 新简介 UTF-8 **7999 B**（<8000）；changeNote `v0.7.6 — 修复了第四幕的部分联机异常问题。 / v0.7.6 — Fixed some multiplayer issues in Act IV.`；备份 `WizardWorkspace/workshop.json.v076`。
- 内容量数字沿用 v0.7.5（96 卡/48 能力/11 遗物/3 药水/5 特殊事件/5 特殊怪物/9 先古）。
- 自检：完整 build（含 alt）0 error，部署 pck 7F8336C8 / dll 3FD4961E，启动 52/52、无缺失/异常。

### 129.3 附件上传教训

- 本次 GitHub release 资产上传极慢（约 200-400 KB/s，290MB 实际 `time=2490.67s`）。最初 `gh release create` 创建 draft 后在传附件（无进度输出）12 分钟被我误判停滞并取消，随后 `gh release upload` 与 curl 300s 也因超时各重来；**大文件上传中途看不到进度，宽限要留够（至少 1 小时），不要中途 kill**。
- 最终用 `curl.exe --http1.1 -H "Expect:" --data-binary @build/Wizard-v0.7.6.zip https://uploads.github.com/.../assets?name=Wizard-v0.7.6.zip`（后台，max-time 3600）成功；再 `gh release edit v0.7.6 --draft=false --latest` 发布。下次可直接参照此 curl 方式，一次等完。

---

## 130. 2026-12-26 交流电重做：层数直接相加，电流外溢按层额外结算

### 130.1 设计口径（design.md 已由用户改）

- 交流电：1 费 · 罕见 · 能力；**电流外溢会额外结算 1（2）次**（未升级打出 +1，升级后打出 +2；层数直接相加）。
- 口径：`AlternatingCurrentPower.Amount = n`；每层电流外溢原本结算 1 次之外，**额外结算 n 次** → 总次数 = `CurrentOverflow.Amount × (1 + n)`。
  （用户描述中“3 层外溢 + 2 层交流电 → 3×2=6”按“额外次数”理解；原始每层 1 次仍照旧，总 9 次。）
- design.md 交流电条目下已补“交流电口径”注记。

### 130.2 代码

- `AlternatingCurrentPower`：重写为纯计数器（Buff / Counter，Amount=n），删除旧的 `AfterDamageGiven`（不再每次雷电伤害额外施加外溢）、`_resolving`、`ExtraHoverTips` 保留外溢悬停。无专属 hook，层数由引擎 `PowerCmd.Apply` 相加。
- `AlternatingCurrent`：`CanonicalVars` 增加 `PowerVar<AlternatingCurrentPower>(1m)`；`OnPlay` 用 `DynamicVars[nameof(AlternatingCurrentPower)].BaseValue` 施加；`OnUpgrade` 调 `UpgradeValueBy(1m)`（升级后 n=2）；**删掉旧的「升级获得固有」**（新设计 text 无此条）。
- `CurrentOverflowPower.AfterDamageReceived`：取 `dealer?.GetPower<AlternatingCurrentPower>()?.Amount ?? 0`，`totalResolutions = Amount * (1 + Math.Max(0, alternatingCurrent))`，按总次数逐个独立随机目标（每层基础 1 + 额外 n 次）；溅射仍沿用原 Unpowered / dealer null / 不加学派的防递归路径。
- 首次误把 `1（2）` 直接写进本地化卡面 → 用户指出；已改回标准动态变量：四语言 `WIZARD-ALTERNATING_CURRENT.description` 用 `{AlternatingCurrentPower:diff()}`（`PowerVar` + `UpgradeValueBy`），未升级显示 1 / 升级显示 2，不再出现括号字面量。
- 四语言 `ALTERNATING_CURRENT_POWER.description` / `smartDescription` 新文案：`[gold]电流外溢[/gold]会额外结算[blue]{Amount}[/blue]次。`；en/jp/zht 同步。

### 130.3 自检

- `dotnet build` 0 error；`build.ps1 -SkipAltArt -NoCommit` 部署 pck `00B0A73B` / dll `84232194`；启动自检 52/52、无异常/缺失。未改版本号、未上传工坊。

---

## 131. 2026-12-26 交流电多人口径修正：所有存活玩家层数相加（Accelerant 同款）

- 用户确认期望：一名玩家有交流电 → 全队所有人触发的电流外溢都额外结算；不同玩家分别持有 → 额外次数取所有玩家交流电层数之和，不只 dealer 自己。
- 原版参照：`PoisonPower.TriggerCount` 用 `Owner.CombatState.GetOpponentsOf(Owner).Where(c => c.IsAlive).Sum(a => a.GetPowerAmount<AccelerantPower>())`，不是看 poison 来源；Accelerant 本身只是挂在玩家身上的纯计数 Power。
- 修 `CurrentOverflowPower.AfterDamageReceived`：原来 `dealer?.GetPower<AlternatingCurrentPower>()?.Amount` → 改为
  `combatState.GetOpponentsOf(Owner).Where(c => c.IsAlive).Sum(c => c.GetPowerAmount<AlternatingCurrentPower>())`；
  `totalResolutions = Amount * (1 + Math.Max(0, alternatingCurrent))` 不变（所有层数合计 n 后每层额外 n 次；没照抄 Poison 的 `Min(Amount, ...)` 上限）。
- design.md 的口径注记补上“多人时 n 为所有存活玩家持有的交流电层数之和”。
- 自检：build 0 error；部署 pck `74AB7780` / dll `23D4FDD4`；启动 52/52、无异常/缺失。未改版本号/未上传工坊。

---

## 132. 2026-12-26 发布 v0.7.7（重做交流电）

### 132.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` 0.7.6 → **0.7.7**；README 当前版本同步 0.7.7 |
| `Wizard.dll` | 513,024 B，MD5 **607A224F** |
| `Wizard.pck` | 298,293,764 B，MD5 **1F86E388** |
| `Wizard.json` | 416 B，MD5 **07DF879A** |
| `WizardAlt.pck` | 122,805,924 B，MD5 **09DFFC15**（未变；build 仍重出并同步 uploader） |
| 工坊 | 上传成功；API time_updated 1798216605（2026-12-26 00:36:45），file_size **421,613,163** |
| 发布提交 | 974e3fc（README/manifest/releases）；CONTEXT 另提交 |
| GitHub Release | https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.7.7 — `Wizard-v0.7.7.zip` 289,739,554 B，SHA256 `44A538BDEA784FC07C088ED26DF8055403FD246A29F849D9578C50359FFB92E1`，API digest 一致，draft=false/latest |
| 版本文案 | 新建 `docs/releases/v0.7.7.md`：本版“平衡性调整”/Balance，写 `重做「交流电」：电流外溢会额外结算1（2）次。` / `Reworked Alternating Current: Current Overflow resolves 1 (2) additional time(s).` |

### 132.2 简介改动

- 英文 `Balance`、中文 `平衡性调整` 列表首部各加 AC 重做一条（即上句）。
- 从英中两个列表各删掉旧的 `Displacement` / `置换` 条（腾出字节）；新简介 UTF-8 **7883 B**（<8000）。
- changeNote: `v0.7.7 — 重做「交流电」：电流外溢会额外结算1（2）次。 / v0.7.7 — Reworked Alternating Current: Current Overflow resolves 1 (2) additional time(s).`
- 备份：`WizardWorkspace/workshop.json.v077`；内容量数字保持不变。
- 自检：完整 build 0 error，pck 1F86E388 / dll 607A224F，启动 52/52 无缺失/异常。
- 本次 GH 附件上传用 curl 后台一次成功：`HTTP 201 size_upload=289739554 time=69.88s`；随后 `gh release edit --draft=false --latest`。

---

## 133. 2026-12-27 小平衡：雷光电流外溢 1→2、点灯升级格挡 8→9

- design.md 已先改：`雷光 … 给予2层电流外溢`；`点灯 … 获得6（9）点格挡`。
- `LightningBolt.cs`：`new PowerVar<CurrentOverflowPower>(1m)` → `2m`；麻痹升级仍 1→2，电流外溢无升级变化；悬停/卡面变量自动变 2（四语言无需改字）。
- `LightTheLamp.cs`：`BlockVar(6m)` 不变；`OnUpgrade` 的 `DynamicVars.Block.UpgradeValueBy(2m)` → `3m`（6→9）；相关注释同步。卡面 `{Block:diff()}` 自动显示。
- 自检：dotnet build 0 error；`build.ps1 -SkipAltArt -NoCommit` 部署 pck `FE29AD18` / dll `E580B8E3`；启动 52/52。未改版本号、未上传工坊。

---

## 134. 2026-12-27 发布 v0.7.8（文本修复与平衡性微调）

### 134.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` 0.7.7 → **0.7.8**；README 当前版本同步 |
| `Wizard.dll` | 513,024 B，MD5 **0499FE07** |
| `Wizard.pck` | 298,293,764 B，MD5 **8699109A** |
| `Wizard.json` | 416 B，MD5 **5549716B** |
| `WizardAlt.pck` | 122,805,924 B，MD5 **09DFFC15**（build 重出并同步 uploader） |
| 工坊 | 上传成功；API time_updated 1798305186（2026-12-27 01:13:06），file_size **421,613,163** |
| 发布提交 | e2489f8（README/manifest/releases） |
| GitHub Release | https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.7.8 — `Wizard-v0.7.8.zip` 289,739,627 B，SHA256 `92DEF6BB1269F40E892A3C58B6661F51335F2751B1B091F1614E84E28BF90417`（API digest 一致），draft=false/latest |
| 版本文案 | 新建 `docs/releases/v0.7.8.md`；中英摘要均为“文本修复与平衡性微调。”的简短版 |

### 134.2 简介/简讯

- 用户要求 **不改简介**：description 仍 7883 B，SHA256 `a27897f4…` 与 v0.7.7 完全一致；未增删简介条目。
- 只改 `changeNote` → **`文本修复与平衡性微调。`**（精确原文，无英文/版本前缀）。
- 备份：`WizardWorkspace/workshop.json.v078`；内容量数字不变。
- 自检：full build 0 error，部署 pck 8699109A / dll 0499FE07 / json 5549716B；启动 52/52。
- GitHub 小插曲：`gh release create --draft` 后立刻按 tag 查 draft id 返回空，第一次 curl 拼出空 id URL 只得到 301（没传成）；随后 `gh release edit --draft=false` 发布，再用 `releases/tags/v0.7.8` 取 id `498659336` 上传成功（HTTP 201, 67.94s），digest 验证通过。当前 release 已公开且带附件。下次建 draft 后等一会或直接用发布后的 tags API。

---

## 135. 2027-01-01 巨焱拳改读全场燃烧合计；燃烧免疫缺口核对

### 135.1 巨焱拳（BlazingPunch / BurnTally）

- 旧：`TotalBurnAppliedThisCombat(card) => BurnTally.TotalFor(card?.Owner?.Creature)` —— 只计卡牌拥有者作为 applier 的燃烧，队友/怪物不算。
- 新：`BurnTally` 增加静态 `_combatTotal` / `TotalThisCombat`；`Record(applier, amount)` 仍保留按 applier 的 Totals 分项，但同时 `_combatTotal += amount`；`Reset()` 清 Totals 并归零 `_combatTotal`（仍在 BeforeCombatStart）。
- `BlazingPunch` `WithMultiplier((_,_) => TotalBurnAppliedThisCombat())`，`TotalBurnAppliedThisCombat()` 读 `BurnTally.TotalThisCombat`；不再用 Owner/施加者过滤。按 `BurnApplied` 的既有口径仍是「有效施加动作」（同层取高值未变也算 landed），**免疫/神器拦截不记**。
- 覆盖：自己/队友的燃烧、开局之前/战斗中任意玩家给的；**怪物给玩家**（火山巨兽 FlameClaw 走 SpellCmd.ApplyBurn，applier=怪物）也进入全场合计；玩家给自己（高温消毒等）也计。BurnTally 仍忽略 applier==null 且 amount<=0。
- 多人：BurnTally 是每客户端静态 accumulator，订阅全局 BurnApplied（所有客户端的确定性事件都会触发）；全场合计是大家相同值，不是各玩家分开存。

### 135.2 燃烧免疫缺口审计（当前实现已满足，未加代码）

- `SpellCmd.ApplyBurn` 在入口 `target.HasPower<BurnImmunityPower>()` 直接 return（含 MonsterBurnImmunityPower 子类），所以不调 ApplyAbsolute、不发 BurnApplied，也不动 Engine 钩子。
- 绕过 SpellCmd 的只有 `SkyfireRampage` / `KindlingPower`（为加算直接 `BurnPower.ApplyAbsolute`）；`ApplyAbsolute` 自己开头也检查 BurnImmunity → 返回 `BurnApplicationResult(false)`，这两个调用方都只在 `result.Landed` 时才手动 RaiseBurnApplied。
- 所有 `BurnApplied` 订阅者（BurnTally、OmniscientForm、MagusRobe、Pyromaniac、CurseTablet、VariantSlaughter、VariantDemiseY）都检查 `landed`；`OmniscientForm.AfterPowerAmountChanged` / `MagusRobe.AfterPowerAmountChanged` 都跳过 BurnPower，且免疫时根本不会发生 PowerCmd 调用，因此无“仅燃烧/负面效果”触发泄漏。
- 结论：无需为免疫再加补丁；新全局计数同样经由 BurnTally 的 `!landed` 过滤，不会把免疫尝试算给巨焱拳。

### 135.3 文案（遵守“zhs 不改”）

- `zhs` 巨焱拳 description 一字未改。
- `eng` 去掉 `you have applied` → `Deal additional damage equal to the total [gold]Burn[/gold] applied this combat.`；`zht` 去掉「你」→「額外造成等同於本場戰鬥中已施加的…」；`jpn` 原文无显式“你”，未动。设计文档加“巨焱拳口径”注记（所有实体；免疫尝试作废）。
- 自检：build 0 error；部署 pck `939627CF` / dll `00E0D83A`；启动 52/52、无缺失/异常。未改版本号、未上传工坊。

---

## 136. 2027-01-02 新卡「红化 / Rubedo」

- design.md 用户新增：`红化 - 2 - 稀有 - 攻击 消耗你的手牌中所有临时加入战斗的牌。每消耗1张牌，就对随机敌人造成7（10）点以太伤害。`
- 新 `src/Scripts/Cards/Rubedo.cs`：`WizardSpellCard` / `[Pool(WizardCardPool)]`，2 费稀有攻击 `TargetType.RandomEnemy`，`SpellSchool.Aether`，`DamageVar(7, Move|SpellProps.For(Aether))`，升级 `Damage.UpgradeValueBy(3)`（7→10）；美术路径自动取 `res://Wizard/images/cards/Rubedo.png`。`Rubedo.cs.uid` + `Rubedo.png.import` 已由 Godot import 生成；原 `Rubedo.png`（996,552 B）随卡提交。
- 临时牌判定：读 `CombatManager.Instance.History.Entries.OfType<CardGeneratedEntry>()`，对当前 `PileType.Hand` 快照按 **ReferenceEquals** 匹配（沿用 Calcine/EternalEcho 口径）。`AddGeneratedCardsToCombat` 与 `CardCmd.Transform` 都会写 CardGeneratedEntry ⇒ 玩家生成的牌、嬗变/变化替代牌、状态/衍生牌、怪物塞给玩家的状态牌都包含；纯换位的原卡组牌（无生成记录）不算。已在 design.md 补“红化口径”注记。
- 结算：先快照目标，`foreach await CardCmd.Exhaust` **全部消耗完**并统计 `result.success` 张数（不穿插伤害）；之后仅当 ex>0 且还有存活敌人，才 `DamageCmd.Attack(Damage).WithValueProp(Move|Aether).WithHitCount(ex).FromCard(this, cardPlay).TargetingRandomOpponents(combatState).Execute(choiceContext)`（同原版 FlakCannon：引擎每段独立随机选存活敌人，允许重复）。因此 `exhausted 张 → ex 次随机以太伤害`，不会烧一张打一下。
- 本地化：zhs 按 design 原文（首句 + `\n` + 第二句，`{Damage:diff()}` 驱动升级值，`[gold]以太伤害[/gold]`），eng 同步；只加 `WIZARD-RUBEDO.title/.description` 至 zhs/eng（未动 jpn/zht）。悬停：`WizardTips.Aether` + `HoverTipFactory.FromKeyword(CardKeyword.Exhaust)`。
- 自检：dotnet build 0 error；部署 pck `CAB3ED16` / dll `43C62177`；启动自检 52/52、无缺失/异常（当前 zhs 环境下无 Missing localization）。未改版本号、未上传工坊。

---

## 137. 2027-01-02 发布 v0.8.0（新卡红化 + 巨焱拳多人平衡）

### 137.1 产物

| 项 | 值 |
|---|---|
| 版本 | `src/Wizard.json` 0.7.8 → **0.8.0**；README 当前版本同步，卡牌数 **96→97**（卡池 90→91） |
| `Wizard.dll` | 515,584 B，MD5 **F630E1F0** |
| `Wizard.pck` | 300,039,364 B，MD5 **DCF747B3** |
| `Wizard.json` | 416 B，MD5 **3F1BCE4A** |
| `WizardAlt.pck` | 122,805,924 B，MD5 **09DFFC15**（build 重出并同步 uploader） |
| 工坊 | 上传成功；API time_updated 1798822442（2027-01-02 00:54:02），file_size **423,361,323** |
| 发布提交 | 72134a3（README/manifest/releases）；CONTEXT 另提交 |
| GitHub Release | https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.8.0 — `Wizard-v0.8.0.zip` 291,474,616 B，SHA256 `4019FF8486C2D27CCFA3AC34B2B72C8B980B3E413B89A2A5AF90B5C438132519`（API digest 一致），draft=false/latest |
| 版本文案 | 新建 `docs/releases/v0.8.0.md`：新卡“红化” + 平衡“「巨焱拳」现在在多人游戏中会计数所有玩家给予的燃烧层数。”；内容量 97 / 90→91 抽池 |

### 137.2 简介改动

- 内容量 90→**91 cards / 91 张卡牌**；README 96→97。
- `New cards` / `新增卡牌` 首部加红化/Rubedo 条（zhs 采用 design 原文，英文：Rubedo 2 Rare Attack …）。
- `Balance` / `平衡性调整` 首部加 `Blazing Punch now counts the Burn applied by all players in multiplayer.` / 用户指定原文 `「巨焱拳」现在在多人游戏中会计数所有玩家给予的燃烧层数。`
- 为控到 8000 B 内，从 `New cards` / `新增卡牌` 两个列表删掉最旧的 3 对条目（Imprison / Apathy / Maelstrom 及中译禁锢 / 无动于衷 / 狂澜）；新简介 UTF-8 **7660 B**。
- changeNote（bilingual）: `v0.8.0 — 新增卡牌「红化」；「巨焱拳」多人燃烧计数调整。 / v0.8.0 — New card Rubedo; Blazing Punch multiplayer Burn count adjustment.`
- 备份 `WizardWorkspace/workshop.json.v080`。
- 自检：full build 0 error；部署 pck DCF747B3 / dll F630E1F0 / json 3F1BCE4A；启动 52/52；工坊上传 API result=1。
- GitHub 附件上传：`gh release create --draft` 后 `gh release view --json databaseId` 取 506687216，curl 上传 63.48s（HTTP 201），再 `gh release edit --draft=false --latest`；digest 核对一致。

---

## 138. 2027-01-02 发布 v0.8.1（红化 1 费；清净世界 18(26)）

### 138.1 代码与产物

- design.md 用户改：红化 2→1 费；清净世界伤害 17（23）→18（26）。
- `Rubedo.cs`: `Cost = 2 → 1`（仅费用；伤害 7(10) 与其余不变）。
- `ClearWorld.cs`: `DamageVar(17m → 18m)`；`OnUpgrade` 的 `UpgradeValueBy(6m → 8m)` ⇒ 升级 26；代码注释同步。卡面 `{Damage:diff()}` 自动变。
- `src/Wizard.json` 0.8.0 → **0.8.1**，README 当前版本同步（卡牌数仍 97/91）。
- `Wizard.dll` 515,584 B / MD5 **15951C6D**；`Wizard.pck` 300,039,364 B / MD5 **BA0073C7**；`Wizard.json` 416 B / MD5 **39B27503**；`WizardAlt.pck` 122,805,924 B / **09DFFC15**（未变，build 重出并同步）；full build 0 error，启动 52/52。
- 发布提交 `55fc8eb`（代码+design+manifest+README+releases）；CONTEXT 另提交。

### 138.2 资料/工坊

- 新建 `docs/releases/v0.8.1.md`：只写三条平衡：红化费用 2→1；清净世界伤害 17（23）→18（26）。（英文同）
- 工坊简介按要求只做两处编辑：
  1. `Rubedo - 2 -` → `Rubedo - 1 -` / `红化 - 2 -` → `红化 - 1 -`（在“新增卡牌”条里）。
  2. 英文 `Balance` 首行 `Clear World - 2 - Rare - Attack Damage 17(23) -> 18(26).`、中文 `平衡性调整` 首行 `清净世界 - 2 - 稀有 - 攻击 伤害 17（23） → 18（26）。`
- 新简介 UTF-8 **7794 B**（<8000），没有删除其它旧条目。备份 `workshop.json.v081`。
- changeNote（bilingual）：`v0.8.1 — 红化费用 2→1；清净世界伤害 17（23）→18（26）。 / v0.8.1 — Rubedo cost 2→1; Clear World damage 17(23)→18(26).`
- 工坊上传成功：API time_updated 1798889592（2027-01-02 19:33:12），file_size 423,361,323，result=1。

### 138.3 GitHub Release

- https://github.com/Traumere7/sts2mod-wizard/releases/tag/v0.8.1；`Wizard-v0.8.1.zip` 291,474,607 B，SHA256 `9EF45C0C7E596E914F69C3FD66E9AFBB8C090FCF0DF8D6B62229807453F4775C`（API digest 一致）；draft=false/latest；curl 上传 55.88s。
