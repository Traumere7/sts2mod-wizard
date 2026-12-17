# ACT IV 可行性调研

> 对象：`docs/design.md` 末尾「新内容：ACT IV」（2026-12-18 工作区版）
> ⚠️ **第二轮更新（2026-12-18）**：用户已答复多项口径并给出 Doormaker 快照来源，见文末 **§7**。与 §0–§6 冲突处，以 §7 为准（尤其：前置事件**不排除多人**、Doormaker 旧代码已找到、入幕回血已找到源码依据、锁血/双 Boss 方案有变动）。
>
> 依据：原版 **v0.115.0** 反编译树 `reference/decompiled/game`、**BaseLib 3.4.9** 反编译树
> `reference/decompiled/BaseLib`、旧版本树 `game-2026-11-13` / `game-2026-09-19`、`reference/archive`。
> 纯调研，未改任何设计/源码。结论用词：**可行** / **可行（需小 patch）** / **高风险** / **当前资料下不可行**。

---

## 0. 结论速览

### 0.1 流程 / 幕 / 房间

| 项 | 可行性 | 一句话结论 |
|---|---|---|
| 独立第 4 幕「密室 Backroom」+ 固定线性节点 | **可行（需 patch）** | BaseLib `CustomActModel.CustomCreateMap` 能做自定义幕+自定义 `ActMap`；但**不能用 `Index=3` 注册**（会进普通选幕），要隐藏幕运行时追加；幕、房间、遭遇队列的拼装要自己接。 |
| 三层 Boss 后「建筑师」处持通行证→进入 ACT IV | **可行（需 patch）** | 原版建筑师是**事件** `TheArchitect`（非 Boss）；其最后选项回调 `WinRun()` 是天然分流点。**不能在该选项任务里直接 await 切幕**（Event 的 `AwaitPendingOptionTasks` 会自锁），要延迟下一帧。 |
| 移植旧门扉缔造者 | **当前资料下不可行 / 高风险** | 旧 Boss 是 **Doormaker（门扉缔造者）**，v0.105.0 beta 起被删（v0.107.1 正式移除）。当前 3 棵反编译树（09-19、11-13、12-11）都是删除后，**本地没有任何旧战斗代码/资源**，只剩运行历史图标。需要先拿到删除前的旧构建（且有多个重做版本，需锁定「旧官方发布版」是哪一个）。 |
| 休息处文案 | **可行（低风险 UI patch）** | 原版无按幕文案；在 `NRestSiteRoom._Ready` postfix 里按当前幕改 Header 即可。`CustomRestSiteOption` 是加选项，不适合改文案。 |
| 商人沉默 + 商品名/价格乱码（结算不变） | **可行（一组 UI patch）** | 只改 UI 显示：`NMerchantDialogue.ShowRandom` 固定「.......」；各 `NMerchantSlot.UpdateVisual` 后把 `_costLabel` 换乱码；商店卡面标题只改 UI Label；**绝对不要动 `Cost`、`CardModel.Title`、静态 `MerchantRoom.Dialogue`**。 |
| 击杀最终领袖→继续→胜利结算 | **可行（需 patch 最终分支）** | Act IV 应是最后一幕，最终 Boss 要放在 `BossMapPoint` 且 `RoomType.Boss`。战后奖励界面的 `NProceedButton` → `EnterNextAct` 最后一幕分支里，若是 Backroom 改走 `RunManager.WinRun()`（原版会再进一次建筑师）。**不能**在 `AfterCombatVictory` 里直接 WinRun。 |
| 「进入时回复血量（同第2、3层）」 | **需确认（源码找不到）** | v0.115 的 `RunManager.EnterAct` / `ActModel` 入幕路径**没有治疗调用**，也没找到任何 `AfterActEntered` 的 Heal。这条设计前提可能是误记；如要实现得自己显式回血并定回多少。 |

### 0.2 前置事件 / 通行证

| 项 | 可行性 | 一句话结论 |
|---|---|---|
| Act3 首个普通事件必出（低于 `WAR_HISTORIAN_REPY`） | **可行（Hook 注入）** | 原版事件池没有优先级/权重；`WAR_HISTORIAN_REPY` 其实是 Act2 拿到 `LanternKey` 任务牌后由 `ModifyNextEvent` 强制召出的。用 Harmony postfix `Hook.ModifyNextEvent`：Act3 + 单人 + 未访问 + 最终结果不是 WarHistorian 时换成自定义事件即可（持钥匙则先让给它，第二个事件再出本事件）。 |
| 多人合作：否 | **可行（须显式写）** | `IsShared=false` ≠ 多人局不出现（那是"多人非共享事件：各人独立选"）。原版/BaseLib 都没有多人开关；必须在 `IsAllowed` **和**注入 hook 里都判断 `runState.Players.Count == 1`。 |
| 4 个选项 + 锁定条件 | **全部可行** | `EventOption.IsLocked` 就是回调为 null；BaseLib `LockedOption(...)` 给锁定 title/description。四个选项的 API 都有现成先例（详见 §2）。 |
| 选项 1 随机移除 5 张 | **可行（自己抽）** | 无现成"随机移除 N 张"API：筛 `IsRemovable`（仅排除 Eternal）→ 事件 `Rng` 洗牌取 5 → `CardPileCmd.RemoveFromDeck`（需自己保证可移除）。锁定按"可移除张数 > 5"。 |
| 选项 2 失去 15 最大生命 | **可行** | `CreatureCmd.LoseMaxHp(ctx, Owner.Creature, 15m, null)`，锁定 `MaxHp > 15`。 |
| 选项 3 加梦魇 + 遗物条件 | **可行，注意同名** | "梦魇" = 本 mod 的 `Wizard.Scripts.Cards.Nightmare`（诅咒，Eternal），**不是**原版英文类 `Nightmare`（中文"夜魇"，Silent 稀有牌）。遗物 = 原版 `DustyTome`（尘封魔典）/ `TouchOfOrobas`（欧洛巴斯之触），`Owner.GetRelic<T>()`。加牌用 `CardPileCmd.AddCurseToDeck<Wizard.Scripts.Cards.Nightmare>(Owner)`。 |
| 选项 4 离开、随机遗物 | **可行** | `RelicFactory.PullNextRelicFromFront(Owner, Rng).ToMutable()` + `RelicCmd.Obtain`；Event 稀有度不在随机池（不会 roll 到通行证）；"离开"必须是自己写且永不锁定。 |
| 遗物【通行证】无效果 | **可行** | `ArcaneRelicModel` + `[Pool(typeof(WizardRelicPool))]` + `Rarity => RelicRarity.Event`，不覆写任何钩子即可。素材 `the_pass*.png` 已放（256×256），还缺图集格/tres/import/代码/loc。 |

### 0.3 三只异变体

| 项 | 可行性 | 一句话结论 |
|---|---|---|
| 杀戮：HP/意图循环/给负面→+力量 | **可行** | `AfterPowerAmountChanged`（**After**，Artifact 抵消不发）+ `GetTypeForAmount(amount)==Debuff`；注意 mod 燃烧的 `WizardEvents.BurnApplied(landed)` 特例。按"次"不按层数计。 |
| 遗忘：每 6 张牌→随机手牌"褪色" | **可行，需 POC** | 计数用 `AfterCardPlayed`（此时牌还在 Play 堆，改手牌安全）。"褪色"= 新自定义 **Affliction**（BaseLib 无 CustomAfflictionModel，但引擎 `ModelDb` 会自动注册 mod 里的 `AbstractModel` 子类，需最小 POC）；`OnPlay` 里 `CardCmd.Exhaust(Card)`，回合末自己 ClearAffliction。兜底是 `CardModel.ExhaustOnNextPlay`（无显示）。 |
| 遗忘：失忆 / 抽牌堆状态 | **可行，需定名** | 原版有 `Amnesia`（知识恶魔 Token 牌，不入状态池）与 mod 的 `WIZARD-AMNESIA` 同名不同效果；"加 3 张失忆进弃牌堆"大概率指 mod 卡，须确认。 |
| 死亡：坚不可摧/不死 | **可行，高风险** | 阈值封顶必须用 `ModifyHpLostAfterOsty*`（**不能** `ModifyDamageCap` 做阈值）；同回合免伤再在 `ModifyDamageCap` 返 0。状态置位放 `AfterCurrentHpChanged`/`AfterDamageReceived`，**modifier 必须纯计算**（预览会重复调）。"不死"若还要防 Doom 等直杀需 `ShouldDie`（另说）；意图/阶段在敌方回合内被触发时会被下次 `RollMove` 跳过，要 pending 重申。 |
| 死亡：X【增生】/ Y【仇恨】/ 模仿 | **可行，口味待定** | 生成 `AfterCardGeneratedForCombat`、消耗 `AfterCardExhausted`、负面 `AfterPowerAmountChanged(+Burn事件)`；0 初值 Power 用 `Amount=值+1` + `DisplayAmount=Amount-1`（Apply 0 是 no-op；`Data` 在 clone/快照会丢，Amount 才持久）。Y 触发伤害要重入闩/队列（冰墙等会回上负面）。 |
| 死亡：清负面 + 永久减玩家 4 属性 | **部分可行，有前置 bug** | 力量/敏捷/集中原版 `AllowNegative=true`；**本 mod `SpellPowerPower` 目前没有 `AllowNegative`**（现有层数被 `ModifyAmount` 到 ≤0 会整条删除；新建 -3 反而保留）→ 必须先加 `AllowNegative => true`，或换实现。 |
| 死亡：阶段/随机意图/致命改意图 3 | **可行，有时序坑** | `SetMoveImmediate(state, forceTransition:true)`；玩家回合内触发可靠；**敌方回合内触发**（例如荆棘/冰墙反伤）会在下次 `RollMove` 被前进跳过 → 存 pending，在 Roll 之后重申（必要时小 patch）。 |
| 死亡：13 状态牌 / 填手牌 / T | **可行，口径要准** | "13 种"= 原版 `StatusCardPool` 的 13 张；**不能枚举运行时的 `StatusCardPool.AllCards`**（本 mod 的 Amnesia 加了 `[Pool(StatusCardPool)]`，会变 14）。T 用 `CombatState.RoundNumber`（非 `PlayerCombatState.TurnNumber`，额外回合会偏）。 |

---

## 1. 流程 / 幕 / 房间

### 1.1 原版结局流程（要改的骨架）

- `RunManager.EnterNextAct`（`MegaCrit.Sts2.Core.Runs/RunManager.cs:1395-1420`）：
  若 `CurrentActIndex >= Acts.Count - 1` → `EnterRoom(new EventRoom(ModelDb.Event<TheArchitect>()))`，否则 `EnterAct(index+1)`。
- **`TheArchitect` 是事件，不是 Boss**（`MegaCrit.Sts2.Core.Models.Events/TheArchitect.cs:32-60`；`LayoutType => EventLayoutType.Combat`；`CanonicalEncounter => TheArchitectEventEncounter`，画面里站着 `Architect` 怪物——它 9999 HP、只有 `NOTHING` 隐藏意图，纯演出）。
- 其最后选项（`PROCEED` / 「继续」）的回调是私有的 `TheArchitect.WinRun`（`TheArchitect.cs:331-371`）→ `RunManager.WinRun()`（`RunManager.cs:1422-1429`）→ `OnEnded(isVictory:true)` → GameOver 屏。
- 第三幕 Boss 击杀 → `CombatManager.EndCombatInternal` → `NCombatUi.OnCombatWon` → `CombatRoom.OfferRoomEndRewards` → `RewardsSet.Offer` → 空奖励界面 `NRewardsScreen` → `NProceedButton` → `NRewardsScreen.OnProceedButtonPressed` → `ActChangeSynchronizer.SetLocalPlayerReady()` → `MoveToNextAct()` → `EnterNextAct()` → 建筑师事件。
- 最后一幕最终 Boss 奖励被抑制（`RewardsSet.WithRewardsFromRoom` 的 `room.RoomType != Boss || CurrentActIndex < Acts.Count-1`），但仍显示空奖励界面的「前进」按钮。Act IV 的最终 Boss 也必须满足"最后一幕 + BossMapPoint + RoomType.Boss"才能拿到这套识别和 `WinTime` 记录。

### 1.2 把「第 4 幕」做成隐藏幕（推荐）

`BaseLib` 的 `CustomActModel`（`reference/decompiled/BaseLib/BaseLib.Abstracts/CustomActModel.cs`）能：
- 自动注册（构造函数 `CustomContentDictionary.AddAct`）→ 被 patch 进 `ModelDb.Acts`；
- 把 `ActModel.CreateMap` 重定向到虚方法 `CustomCreateMap(RunState, bool)`（:26-39, 346-349）——**可以返回任意 `ActMap`**；
- 贴图/背景/音乐/休息处背景/宝箱 scene 等虚属性；`IsUnlocked => true`，`IsDefault => false`。

**关键限制（必看）**：
1. `CustomActModel(4)` 会给 `Index=3`，而 `ModelDb.ActsByIndex` / `ActModel.GetRandomList` 会遍历所有索引组 ⇒ **普通每局都会变成四幕**（而且三层 Boss 不再是最后一幕）。**不要用 Index=3**。做法：构造 `base(0, autoAdd:true)` 得 `Index=-1`（或 override `Index => -1`），`Negative index` 不进 `ActsByIndex`；然后**只在满足条件时把它 append 到 `RunState.Acts`**，再 `EnterAct(3)`。
   - `RunState.Acts` 是 `IReadOnlyList<ActModel>`（private set），新建/读档实际是 `List`；追加要小心（推荐反射换属性值或使用底层 List，并做幂等 `Acts.All(a => a.Id != BackroomId)`）。
   - `EnterAct` 不会重新 `GenerateRooms`（房间在 `RunManager.GenerateRooms` 开局时为当时 Acts 里所有幕生成）。**append 后要自己显式准备新幕的 RoomSet/GenerateRooms**，再 `EnterAct(3)`。
   - `CustomActModel` 基类默认 `AllAncients` 只接受 Index 0/1/2（会抛异常），`BaseNumberOfRooms` 只特判 0/1/2。要 override `AllAncients => []`、`BaseNumberOfRooms` 等。三个 `Custom*BgPath` 指向的 `res://` 必须存在（可以复用现有幕资源）。
   - **不要在拿到通行证时就 append**：那会让第三幕 Boss 不再是最后一幕（给 Boss 奖励、改胜利流程）。只在"建筑师处确认进入"那一刻 append。
   - 卸载 mod 会使存档里 Backroom 的 Act Id 无法解析（mod 内容本来就有的通病）。

2. **固定 5 节点线性地图**：实现自己的 `ActMap`（可照 `BlitzActMap.cs` 的单列直连构造），`CustomCreateMap` 返回它：
   - `StartingMapPoint` → `(3,1)` → `(3,2)` RestSite → `(3,3)` Shop → `(3,4)` Elite → **`BossMapPoint` (3,5，不放进 Grid)**。每个中间点只连 child 一条线。
   - `BossMapPoint` 只应作为 `BossMapPoint` 存在；`NMapScreen` 会另加这张 Boss 节点。若把 Boss 节点放进 Grid 会重复 key。
   - 标准（非 Blitz）模式下节点之间仍需玩家点地图上的下一个点前进；若想"继续后自动送进下一个节点"，要仿 Blitz 的 `TryAdvanceToNextBlitzNode` 改 `Proceed`，另算。
   - **第一个「领袖战斗（门扉缔造者）」的图标问题**：原生 `MapPointType` 只有 Monster/Elite/Boss…，`NNormalMapPoint.IconName` 不支持 Boss（`ArgumentOutOfRangeException`）。要么接受它是 `MapPointType.Monster`（普通战奖励/成就/图标），要么在 `RunManager.CreateRoom` 打补丁把该节点变成真的 `CombatRoom(Door)Boss`。`RoomSet.FromSave` 只收 `normalEncounters` 的 Monster 与 `eliteEncounters` 的 Elite（`RoomSet.cs:160-166`）——**Boss 遭遇不能塞普通队列**，否则读档丢。
   - 精英是双怪：`CustomEncounterModel(RoomType.Elite)`，`GenerateMonsters()` 返回两只 `ToMutable()`；需显式两个 slot（或实测 null 自动分配）。
   - 最后 Boss：`RoomType.Boss` 的唯一遭遇放 `RoomSet.Boss`。

3. **进幕回血**：源码没有找到（见 §0.1）。若按设计要回血，在切幕 helper 里对每个玩家 `CreatureCmd.Heal(creature, maxHp - currentHp)`（或规定百分比）明确实现。

### 1.3 建筑师处分流（持通行证 → ACT IV）

- 最自然：在 `TheArchitect` 的最后选项回调（`WinRun` 私有方法，或 `TheArchitect` 的最终 `RunManager.WinRun()` 调用处）打补丁：
  - 持 `[ThePass]` 且还没有 Backroom 幕 → 不调原版 WinRun，安排"下一帧进入 ACT IV"；
  - 否则原版 WinRun。
- ⚠️ **不能在事件选项任务里直接 await `EnterAct`**：那个"继续"是普通 `EventOption`（`Chosen()` 被记入 `EventSynchronizer._pendingOptionTasks`）；`EnterAct → ExitCurrentRooms → EventRoom.Exit` 第一件事 `await AwaitPendingOptionTasks()`（会等当前这个任务）→ 循环等待死锁。做法：设 pending 状态 → 让当前 Chosen 返回 → `CallDeferred`/下一帧再 `EnterAct`；或把该选项设 `IsProceed=true` 走不追踪路径（不推荐）。
- 备选：在 `EnterNextAct` 最后一幕分支拦截——若持通行证，进入**自定义**的"建筑师外观+自定义对话"事件（`LayoutType=Combat`、`CanonicalEncounter=TheArchitectEventEncounter`），事件里再进 ACT IV。不改原 `TheArchitect`，但要多造一个事件+对话。
- 不要全局无条件 patch `RunManager.WinRun`（DevConsole 也调它）；限定上下文（当前房间/持证/Act 状态）。
- 若 `Acts` 没有 append Backroom，`EnterNextAct` 的 last-act 分支不会触发；流程要从建筑师直接跳。

### 1.4 休息处文案

- 原版 `NRestSiteRoom` 的 Header 固定来自 `rest_site_ui.PROMPT`（`Nodes/Rooms/NRestSiteRoom.cs:325`），**没有按幕配置**。
- 推荐：Harmony postfix `NRestSiteRoom._Ready`（或 options 刷新）→ 读取该房间的 run state（private `_runState` 字段，AccessTools），若 `Act is Backroom`，把 Header `MegaLabel.SetTextAutoSize("太安静了。这里什么人都没有。")`。读档重进也会走 `_Ready`，作用域天然只此幕。
- 不要改全局 loc key（会污染所有幕）。
- `CustomRestSiteOption` 是加选项的（需 hook `TryModifyRestSiteOptions`），不改这段文案；也要确认本幕的休息处还能用（照常回血/锻造？设计没说——若只是文案，保留全部选项）。

### 1.5 商店（沉默商人 + 乱码名/价，实际结算正常）

- 进入商店：`MerchantRoom.EnterInternal` → `MerchantSynchronizer.OnMerchantEntered` 生成每玩家的 `MerchantInventory.CreateForNormalMerchant`（真实商品+真价格）；UI 为 `NStandardMerchantRoom`/`NMerchantInventory`/`NMerchantSlot` 子类（Card/Relic/Potion/Remove）。
- **真实价格**：`MerchantEntry.Cost`（含 `Hook.ModifyMerchantPrice`），`EnoughGold => Cost <= Player.Gold`，购买在 `OnTryPurchaseUnsynchronized`/`OnTryPurchaseInternal` 里 `PlayerCmd.LoseGold(Cost)`。**不要改 `Cost`**。
- **真实名称**：卡牌 `CardModel.Title` 被购买后的牌直接带入牌组/共用；**不要改 Model.Title**。遗物/药水没有独立名字 Label，只在 hover tip。
- 实现为只影响 Act IV 的 UI patch：
  - `NMerchantDialogue.ShowRandom`（所有随机台词都汇聚于此）→ 在 Backroom 时直接设 `_label.Text = "......."`（或等价 LocString），不走原随机。若"沉默"还包括语音，另停 `merchant_welcome` / `merchant_thank_yous` / `merchant_disappointment` 音效。
  - 价格：`NMerchantSlot.UpdateVisual` 及 `NMerchantCard/Relic/Potion/CardRemoval.UpdateVisual` 的 postfix，把 `_costLabel` 文本换成按 entry Id 派生的确定性乱码（避免每次刷新闪变）。真实 `Cost`/`EnoughGold` 不变（欠钱颜色仍按真实计算）。
  - 名称：卡牌的最好在 `NCard.UpdateTitleLabel` postfix 里、仅当该 NCard 属于商店的 `NMerchantCard` 时替换 `_titleLabel` 显示；或 `NMerchantCard.UpdateVisual` 后处理。遗物/药水的名称只在 `CreateHoverTip` 的 `HoverTip.Title` 副本里改（不要改共享的 RelicModel/PotionModel）。
  - 作用域判断：`NMerchantSlot.Player.RunState.Act is Backroom`；`NMerchantDialogue` 无 state 字段，可从 `NRun.Instance`/当前房间取。
  - 不要改静态 `MerchantRoom.Dialogue`（全局）。
- 这组 patch 低侵入、不影响真实交易。若还想换商品清单（设计没说），是另一个话题（`SetMerchantInventory`）。

### 1.6 最终胜利

- 原版出处：`RunManager.EnterNextAct` 最后一幕 → 建筑师事件 → WinRun。所以 Act IV 最终 Boss 战后（`NRewardsScreen.OnProceedButtonPressed` → `ActChangeSynchronizer` → `EnterNextAct`）必须旁路：
  - 最小改法：`EnterNextAct` 的 last-act 分支里 `if (State.Act is Backroom) { await State...WinRun(); return; }`；或 prefix `NRewardsScreen.OnProceedButtonPressed` 在 Backroom 最终 Boss 时 `RunManager.WinRun()` 并禁用按钮。
  - 不要用 `AfterCombatVictory` 触发 WinRun（那时奖励/继续按钮还没出现，会打乱战斗清理/存档/成就生命周期）。
  - 不要给建筑师再出现一次机会。
- 前提：Act IV 已 append 且 `CurrentActIndex == Acts.Count-1`；最终 Boss 在 BossMapPoint 且 `Encounter.RoomType == RoomType.Boss`。否则 `NRewardsScreen` 不会走最终 Boss 的继续分支，`CombatManager.EndCombatInternal` 也不会记 WinTime。

### 1.7 移植旧「门扉缔造者」

- 旧 Boss 是 **Doormaker**（内部 Id `DOORMAKER`，中文「门扉缔造者」/「门扉制造者」）。证据：
  - `SerializableRunV15ToV16.cs:10`：`MONSTER.DOOR -> MONSTER.DEPRECATED_MONSTER (Door monster deleted in Doormaker rework)`；
  - `SharedMigrationHelper.cs:16` 映射表同样；
  - `CombatState.cs:262` / `ICombatState.cs:200` 只是旧注释提到 Doormaker；
  - 补丁说明 `reference/archive/game-recovery/localization/eng/patch_notes/2026_06_18.md` / `2026_05_07.md`：Doormaker removed，被 Aeonglass 取代；
  - 当前 `reference/archive/sts2-pck-files-2026-11-13.txt` 只剩 `images/ui/run_history/doormaker_boss*.png`（历史图标）；archive 实际有这两张 PNG。
- 三棵反编译树（2026-09-19 / 11-13 / 12-11）都**没有** Doormaker / Door 的怪物、遭遇、能力、动画、场景、音效、loc。**必须拿到删除前的旧构建**（最后含它的版本约为 v0.104.x / 0.105.0 beta，v0.107.1 正式移除；历史上它还被多次重做，设计里「旧的官方发布版本」需进一步锁定具体版本号）。
- 若拿到旧 PCK：预计要迁 2 个怪物（历史上 `Doormaker` 与 `Door`）+ Boss 遭遇（+ 力量/阶段逻辑、意图选择）+ 各资源（Spine/图集/VFX/音效/地图节点图标/loc）+ 适配 0.115 与 BaseLib API。**“不做任何机制修改”的忠实移植在无旧代码时无法开工。**
- 外部线索（不可直接信任、仅作资料寻找方向）：社区有 "Act3GuaranteeDoormaker" / "Old Ver. Doormaker" 等 mod，标注从 0.104.0 恢复、需要 RitsuLib 等；是否能用于 0.115 + BaseLib、以及授权未知。参考 [Slay the Spire 2 Wiki: Doormaker](https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Doormaker)（removed 状态/机制）。
- 若最终拿不到旧代码：可考虑以旧机制描述重新实现（工作量大且不能保证"零机制修改"）。

---

## 2. 前置事件 / 遗物【通行证】

### 2.1 事件如何"必定出现在 Act3 第一个事件房"

- 原版没有事件优先级/权重。`ActModel.GenerateRooms` 开局就把该幕 `AllEvents` + `ModelDb.AllSharedEvents` 洗成 `RoomSet.events` 序列；`ActModel.PullNextEvent` → `RoomSet.EnsureNextEventIsValid`（过滤 `IsAllowed==false`、已访问过的 Id）→ **`Hook.ModifyNextEvent(runState, currentEvent)`** → `AddVisitedEvent`。
- `WAR_HISTORIAN_REPY`（`WarHistorianRepy`）其实是 **`IsAllowed => false`、`IsShared => true`**，不在正常随机事件里；它由第二幕事件 `TheLanternKey` 给的**任务牌 `LanternKey`** 的 `ModifyNextEvent` 强制召出（Act3 时无条件返回 WarHistorianRepy；它所有选项都会移除钥匙）。所以设计的"优先级低于它"可落地为：**只让它在结果不是 WarHistorianRepy 时才替换**。
- **推荐实现**：Harmony postfix `Hook.ModifyNextEvent`（`Hook.cs:1907-1915`）：
  ```
  if (runState.CurrentActIndex == 2
      && runState.Players.Count == 1
      && !runState.VisitedEventIds.Contains(CustomEventId)
      && __result is not WarHistorianRepy)
      __result = ModelDb.Event<...自定义事件>();
  ```
  不推荐 postfix `ActModel.PullNextEvent`（它已把原结果记进 VisitedEventIds，换掉后还得自己补记）。不建议只靠 `IsAllowed`（不能保证"第一个"）。
- 若玩家带 LanternKey：第一间 → WarHistorian（不抢）→ 选完钥匙被移除 → 第二间 → 自定义事件 ✓；不带 → 第一间就是自定义事件。
- 注意：`RunManager.CreateRoom` 里 `MapPointType.Ancient` 走 `PullAncient()`，**不走 ModifyNextEvent**；这里指"第一个普通随机事件房"。若玩家整幕不走普通事件房，事件不会出现（原版也如此）。
- 事件只出现一次：`PullNextEvent` 会 `AddVisitedEvent`，跨幕保存 `VisitedEventIds`。事件本身可以照现有 `OceanUnknown`/`RulesHorror` 用 `CustomEventModel` 注册（`Acts` 为空 → 进所有幕池；靠 hook 强制出现，靠 `IsAllowed` 再兜底）。
- **多人**：必须 `IsAllowed(IRunState) => runState.Players.Count == 1` **且 hook 同样判断**（`ModifyNextEvent` 的返回值不会再走 `IsAllowed`）。`IsShared=false` 只是"多人时各人独立选同一事件"而非排除多人。现有 `OceanUnknown`/`RulesHorror` 的"多人合作：否"注释是错误的（它们会在多人出现）。

### 2.2 选项与锁定

- `EventOption.IsLocked` = `OnChosen == null`。BaseLib `CustomEventModel.LockedOption(locKey)` 生成 null 回调的选项；title/description 就是该页 options 的 title/description（锁定时 UI 标红变暗）。没有单独的"锁定文本"字段。
- 需要的 loc（events.json）：`{Id}.title`、`{Id}.pages.INITIAL.description`、`pages.INITIAL.options.<KEY>.title/.description`（含锁定用独立 key 如 `OPT1_LOCKED`）、各结果页 description。立绘用 `CustomInitialPortraitPath`（要补 `src/Wizard/images/events/...`，目前没有新事件美术）。
- 选项 1 锁定：`PileType.Deck.GetPile(Owner).Cards.Count(c => c.IsRemovable) > 5`（`IsRemovable = !Eternal`；普通诅咒也可移除；mod 梦魇 Eternal 不算）。随机移除：筛可移除 → 用事件 `Rng`（`StableShuffle`/`NextItem`）取 5 → `CardPileCmd.RemoveFromDeck`。可在 `GenerateInitialOptions` 时预先抽好 5 张并挂 HoverTip 预览（要存字段，别点击时重抽）。
- 选项 2 锁定 `Owner.Creature.MaxHp > 15`；`CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 15m, null)`；若当前血高于新上限，会以 Unblockable|Unpowered 追扣（`CreatureCmd.cs:1085-1102`）；上限最低 1。
- 选项 3 锁定：`Owner.GetRelic<DustyTome>() != null || Owner.GetRelic<TouchOfOrobas>() != null`（没有 `HasRelic<T>` 这个方法；`GetRelic<T>` 存在）。加牌：`await CardPileCmd.AddCurseToDeck<Wizard.Scripts.Cards.Nightmare>(Owner)`（与 `OceanUnknown` 同款）。**注意 `Nightmare`/`Amnesia` 名字同时存在原版与 mod 两个同名类，代码里用全名/别名。**
- 选项 4：永不锁定；`var relic = RelicFactory.PullNextRelicFromFront(Owner, Rng).ToMutable(); await RelicCmd.Obtain(relic, Owner);`（**v0.115 签名需要 Rng**；旧无参重载已删）。稀有度 50/33/17，从 `RelicGrabBag` 抽，**不会 roll Event 稀有度（所以不会出通行证/水蓝之心）**，包含 mod 普通遗物池。
- 任何正常选项完成后 `SetEventFinished(结果页 LocString)`（事件会自动给 PROCEED 按钮，不用手写"继续"）。离开选项必须永远可用否则三代价都锁时软锁。

### 2.3 遗物【通行证】

- 类名可按 `ThePass : ArcaneRelicModel`（`ArcaneRelicModel` 继承 `CustomRelicModel`），`[Pool(typeof(WizardRelicPool))]`（**必须**，BaseLib 对无 Pool 的模型直接抛），`Rarity => RelicRarity.Event`，不覆写任何效果钩子 = 无效果。
- `ArcaneRelicModel` 的图路径：大图 `res://Wizard/images/relics/the_pass.png`；缩略图 `res://Wizard/images/atlases/relic_atlas.sprites/the_pass.tres` / `the_pass_outline.tres`（还缺）。
- 现成素材：`src/Wizard/images/relics/the_pass.png` / `the_pass_outline.png`（256×256）。**缺**：atlas 里新的一格（当前 `relic_atlas.png` 850×85 是 10 格 85×85；要第 11 格并更新两张图集）、两个 `.tres`、`.import`、`ThePass.cs`、`relics.json` 的 `WIZARD-THE_PASS.title/.description/.flavor`。
- `RelicRarity.Event` 不进 `RelicGrabBag`，只能事件给；图鉴"事件"分类直接由 `ModelDb.AllRelics` 过滤，无需额外登记。
- 持有判定（后续）：`Owner.GetRelic<ThePass>() != null` 或 `Owner.Relics.Any(r => r is ThePass)`。

### 2.4 其它提醒

- 原版没有"持某遗物解锁额外幕"的先例；全流程都要自己接（见 §1）。
- 事件背景/立绘、标题/描述全是占位待你定稿；`ACT4_TEXT_DRAFT.md` 有草稿。
- `CustomEventModel` 的 `IsShared` 默认 false 只是非共享，不是多人排除（重复）。

---

## 3. 三只异变体

### 3.0 公共：注册、血量、意图

- 怪物：`CustomMonsterModel`（构造自动登记；`GenerateMoveStateMachine()`；`MinInitialHp/MaxInitialHp`）。本 mod 已有 `Monsters/VolcanicBeast.cs` 可照。
- 血量 A8 缩放：`AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 366, 333)`；A8 = `ToughEnemies`。死怪阈值也一样 `GetValueIfAscension(ToughEnemies, 606, 592)` / `(303, 296)`。注意原版 A10 `DeadlyEnemies` 是各怪自己写伤害缩放；本设计只说 A8 HP，可不缩放伤害。
- 遭遇：`CustomEncounterModel(RoomType.Elite/Boss)`，`IsValidForAct(ActModel)` 只在 Backroom 返回 true（BaseLib `AddActContent` 会把返回 true 的自定义遭遇加到该幕池，所以必须限定，否则普通幕随机池被污染）。`GenerateMonsters()` 返回 `ToMutable()` 实例。精英组两个怪需显式两 slot（`CustomScenePath`）或验证自动分配。
- 视觉：`CustomVisualPath` + `CreateCustomVisuals()` 都要；`src/Wizard/images/monsters/variant_{slaughter,oblivion,demise}.png` 已有。Boss 可设 `CustomBgm`。
- 初始能力：`AfterAddedToRoom()` 里 `PowerCmd.Apply`/`MonsterActions.ApplySelf<T>`（照 VolcanicBeast）。
- 意图：`MoveState` + `FollowUpState`；`MultiAttackIntent(damage, repeats)`、`SingleAttackIntent`、`DebuffIntent`、`BuffIntent`、`DefendIntent`、`HealIntent`、`StatusIntent`。随机分叉 `RandomBranchState`（给三个状态机各建一个独立 branch 节点，权 1:1）。动态数值：`SingleAttackIntent(Func<decimal>)`、`MultiAttackIntent(int damage, Func<int> repeatCalc)`。
- 当前回合 T：`CombatState.RoundNumber`（整轮从 1 起，敌方回合结束时 +1）。别用 `PlayerCombatState.TurnNumber`（额外回合会偏）。

### 3.1 异变体：杀戮

- HP 333/366；初始能力：**该敌人每被赋予一次负面效果 → 力量 +1**。
  - 挂在它身上的一个 Buff Power 覆写 `AfterPowerAmountChanged(ctx, power, amount, applier, cardSource)`：目标 `power.Owner == Owner`、`power != 自己/内部计数`、`power.GetTypeForAmount(amount) == PowerType.Debuff`。
  - **必须 After**（`PowerCmd.Apply` 的 `ModifyPowerAmountReceived` 会把 Artifact 抵消的 amount 改 0，After 只在 modifiedAmount≠0 时发；Before 会误加）。这是本 mod 已踩过的口径（`DebuffUtil.cs` / `OmniscientFormPower`）。
  - 按"一次有效 Apply/叠加事件" = +1（不是每层 +1）：`Apply(Weak, 2)` 的 After 只发一次。若想按层，用 `Math.Abs(amount)`。**要确认口径**。
  - 负力量/减敏捷这类用 signed 判断（`GetTypeForAmount`），别照 `OmniscientFormPower` 先 `amount > 0` 的过滤（会漏掉"给敌人 -3 力量"）。
  - mod 的 `BurnPower`：取高值不叠加，层数没变时 `AfterPowerAmountChanged` 不发但施加动作仍算 → 跳过 BurnPower，订阅 `WizardEvents.BurnApplied(target, applier, amount, landed)`，`landed==true` 时计一次。
  - 重入闩 `_resolving` / `if (power == this)` 必加（给力量也是 Power 变化，但 Buff 不命中，仍要防第三方来回）。
  - 是否包含"敌人自己给自己的负面"要定；建议至少排除自己的 TemporaryStrength 到期这种减力量事件。
- 意图循环：`1: 打5×4` → `2: 给玩家 2 易伤 2 虚弱 2 脆弱` → `3: 打28 + 获得2力量` → 回 1。`MultiAttackIntent(5,4)` + `DamageCmd.Attack(5).WithHitCount(4)`；`PowerCmd.Apply<VulnerablePower/WeakPower/FrailPower>(ctx, player, 2, Owner, null)`；`SingleAttackIntent(28)` + `PowerCmd.Apply<StrengthPower>(... 2 ...)`。
- 无特别风险，是三个里最好做的。

### 3.2 异变体：遗忘

- HP 333/366；初始能力：**玩家每打出 6 张牌 → 玩家手牌随机一张牌本回合被附「褪色」（打出后消耗）**。
  - 计数：`AfterCardPlayed(ctx, cardPlay)`（`cardPlay.Card.Owner` 是玩家；过滤 `cardPlay.IsAutoPlay` 与否需定）；此时牌还在 Play 堆（真正进弃牌/消耗在更后面的 `CardModel.cs:2193-2212`），读取/改手牌安全。
  - 每 6 张是**整场累计每 6 张**还是**每回合重新计**待确认；实现用一个计数 Power 的 Amount 或内部计数（整场需持久 → 放 Power Amount 或计数 Power）。
  - 选牌：`AfflictionModel.PickRandomTargets(player.RunState.Rng, handCards, 1)`（会过滤 `CanAfflict` 失败的、用 seeded Rng）；再 `CardCmd.AfflictAndPreview<Faded>(card, 1)`（或 `CardCmd.Afflict`）。手牌来源 `PileType.Hand.GetPile(player).Cards`。
  - 额外过滤建议：不可打出的牌、Power 牌、本来有 Exhaust 的牌、已有 Affliction 的牌（一牌只能一个 Affliction；`AfflictionModel.CanAfflict` 会拒已有）。
- **「褪色」= 自定义 Affliction**（原版 7 种 Affliction：Bound/Entangled/Galvanized/Hexed/Ringing/Smog/Tainted，**没有**"打出后消耗"）：
  - BaseLib 没有 `CustomAfflictionModel`，但引擎 `ModelDb.AllAbstractModelSubtypes` 会含 mod 程序集里 `AbstractModel` 的子类并 `Activator.CreateInstance` → 写一个 `Faded : AfflictionModel`（实现 BaseLib `ICustomModel` 空标记以拿 `WIZARD-` 前缀 Id）的**自动注册是引擎机制、需最小 POC 验证**。loc：`localization/zhs/afflictions.json` 的 `WIZARD-FADED.title/.description/.extraCardText`；overlay 可选（`scenes/cards/overlays/afflictions/...`）。
  - 效果：覆写 `OnPlay(PlayerChoiceContext, Creature? target)` → 此时牌的效果已结算完、牌还在 Play 堆；`await CardCmd.Exhaust(choiceContext, Card)`。⚠️ `resultLocation` 已在此之前固定为 Discard，`OnPlay` 里自行把牌送进 Exhaust 堆（牌不再在 Play）是**非标准路径**，要实测只触发一次消耗/`AfterCardExhausted`、不会重复添加；不行就兜底：Faded 只负责显示，在怪的 `AfterCardPlayed` 里看 `cardPlay.Card.Affliction is Faded` 再 `CardCmd.Exhaust`。
  - 清理：Affliction **不会**自动回合结束清（原版由施加它的 Power 自己清）。需要本回合结束（`AfterSideTurnEnd` 或玩家回合结束钩子）对当时被选的牌 `CardCmd.ClearAffliction(card)`（先判 `Affliction is Faded`）。牌已进消耗堆仍能清（模型上还在）。
  - 显示：`AfflictionChanged` 事件会刷新 NCard，affliction 有名称/牌面文字；`NetFullCombatState.CardState` 会序列化 affliction id/count（多人大厅快照能带上）。
  - **兜底方案 B**：`card.ExhaustOnNextPlay = true`（原版 Havoc/Cinder 用；`GetResultLocationForCardPlay` 会让本次进 Exhaust，之后自动清，`EndOfTurnCleanup` 清标记 → 天生"本回合"语义）。缺点：**没有任何显示**（除非另挂 UI）、与其它设置此 flag 的效果互相覆盖、`CreateClone()` 会清 false（复制品不继承褪色）、对 Power/Dupe 牌无意义、NetFullCombatState.CardState **不含**该字段（多人重连会丢）。若只要"本回合下一次打出耗"且不急显示，可用；推荐先做自定义 Affliction POC。
  - 方案 C（不推荐）：`CardCmd.ApplyKeyword(card, Exhaust)`，回合末 RemoveKeyword —— 对本来就有 Exhaust 的牌 Remove 会永久去掉它，还会误删别处给的 Exhaust。
- **「失忆」同名冲突**：
  - 原版 `CARD.AMNESIA` 是 `CardType.Status`，但在 `TokenCardPool`（知识恶魔选牌用，不在 13 状态池；效果：下回合 -1 能量、少抽 2，回合末移除）。
  - 本 mod `WIZARD-AMNESIA`：Status、1 费可打、Exhaust、打出后下回合少抽1；标注 `[Pool(typeof(StatusCardPool))]`。
  - 设计"将 3 张失忆加入玩家弃牌堆"按通常语义应指 **mod 的失忆**，但须确认。生成：`CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Discard, player, CardPilePosition.Bottom)`（先 `CombatState.CreateCard(canonical, player)`）或 `AddToCombatAndPreview<T>`。
  - 选哪种「失忆」也影响 X/生成计数（creator 传谁）。
- 意图：1 三张失忆→弃牌堆；2 打 24；3 获得 20 格挡 + 打 12。`DefendIntent` 的意图 UI 不显示 20 数字（只图标；数字写在牌/能力描述里）；`StatusIntent(3)` 表示塞状态牌。

### 3.3 异变体：死亡

HP 888/909（阈值 592/606、296/303）。设计含 4 组能力，**可行但最复杂**，需 2~3 个 Power + 现有 hooks。

#### 3.3.1 坚不可摧 / 不死（阈值封顶、同回合免伤）

- **必须用 `ModifyHpLostAfterOsty(Late)`**（护甲后、HP 结算前的截断），**不是 `ModifyDamageCap` 做阈值**（那是算护甲前的预览/格挡消耗，原版 `IntangiblePower` 的注释就明确它真正的 HP 1 落点是在 AfterOsty）。做法（照 `HardenedShellPower` 的"每回合上限"同构）：
  - 阶段 1：`CurrentHp > 592` 且本次 `amount > CurrentHp - 592` ⇒ 返回 `CurrentHp - 592`（本击最多落到 592；`UnblockedDamage`/`OverkillDamage` 按封顶后算，不会判击杀）。
  - 阶段 3 且 `X > 0`：`amount >= CurrentHp` 时返回 `CurrentHp - 1`（锁 1）；HP=1 时返 0。
  - 本回合已触发免伤：`ModifyHpLost...` 返 0，并在 `ModifyDamageCap` 也返 0（后续攻击连格挡也不掉；若只想不扣血、允许打掉格挡 → 不设 damage cap，须定）。
  - **modifier 必须纯函数**：预览（`DamagePreviewTiming` Immediate/Poison）会反复调用；不可在 modifier 里改状态/切阶段。
  - 状态置位放 `AfterCurrentHpChanged` / `AfterDamageReceived`：每次实际 HP 变化后读 `CurrentHp`，若刚好打到阈值 ⇒ 置 `_barrierThisTurn=true`、升阶段；`AfterDamageReceived` 在"被击杀且 IsDead"时会跳过（锁血成功就不会）。
  - **阈值边界待定**：HP 恰 592 / 296 属哪阶段（设计写 ">592"、"<592 且 >296"、"<296" 有空档）；一次超大伤害能否 888→100 连穿两道（建议：不能，硬停在第一道阈值，下回合才进入下一阶段）；治疗能否把阶段退回（建议阶段只进不退、latch）；保持无敌的那一回合是否跨回合重置（"本回合"）。
  - 若"不死"还需要防 Doom 这类**直接击杀**（`CreatureCmd.Kill`/`ShouldDie`），要另 override `ShouldDie` + `AfterPreventingDeath` + Heal(1)，会复杂和风险更高；若只要求"受到伤害不死"，HP 锁 1 就够。**须确认**。
- 如果触发发生在**敌方回合内**（例如玩家 `FrostWallPower` 反伤把死亡怪打进下一阶段/打进锁血）：换阶段要 `SetMoveImmediate(state, forceTransition:true)`，但下次玩家回合开始的 `PrepareForNextTurn → RollMove` 会从 current state 前进跳过你强制设的招（`MonsterMoveStateMachine.FindNextMoveState`）。需 pending 标记 + 在 Roll 之后重申（hook 或小 patch）。
- 阶段判定是否只按 HP 推导：死亡怪自己会回血（+33/+40）；若 `latch` 到阶段状态（建议）避免回血退回上一阶段。

#### 3.3.2 计数器 X【增生】/ Y【仇恨】/【模仿】

- **Power 存放**：0 初始的可见计数 Power 不能 `PowerCmd.Apply(...,0)`（Apply 0 直接 return）→ 用 `Amount = 值+1` + `override int DisplayAmount => Amount - 1`（上限 20 时 Amount≤21）。`PowerModel.DeepCloneFields` 会重置 `internal Data`，`NetFullCombatState.PowerState` 只有 id+amount ⇒ **持久量（X、累计余额、阶段、模仿累计）放 Amount/独立 Power，不要放 Data**。Type 用 Buff（避免被玩家净化/自己的"清负面"误清）。
- **X 增**：
  - 生成：`AfterCardGeneratedForCombat(card, creator)`（`Hook` 由 `CardPileCmd.AddGeneratedCardsToCombat` 及 `CardCmd.Transform` 调；普通 `CardPileCmd.Add` 不算）。⚠️ **自己塞 13 张状态、填手牌都会触发 X 上升**（阶段1 招1 塞13张→X+13；阶段2 填手牌最多+10）——是否本意必须确认；若只算玩家回合/creator!=null（现有 `GenerationTally` 口径），怪物塞的牌不计。Transform 算不算另定。
  - 负面新种类：`AfterPowerAmountChanged` 里对 `power.Owner==Owner`、实际落地的负面，用 `HashSet<ModelId>` 本回合已给种类去重，Add 成功才 X+1。同样要处理 Burn 特例（`WizardEvents.BurnApplied`）。何时清集合（玩家回合开始 vs 双方回合开始）要看设计。减力量 signed 判定同上。
  - 减：`AfterCardExhausted(ctx, card, causedByEthereal)` 里累计，每 2 张 X-1（Ethereal 算不算、余额跨回合、clamp 0）。上限 20 时溢出丢弃。
- **Y**：初始 0、无上限、每回合开始清零。每次玩家给其 1 层负面 → Y+1 并对其造成 Y 点可格挡伤害。**多层/逐层语义要确认**：`PowerCmd.Apply(Weak, 2)` 的 After 只有一次事件。字面"每给予其1层"更接近逐层 → +1 打 1、+1 打 2（总 3）？还是"一次 Apply(2层)= Y+2 打一次 Y"？还是每次 event 只 +1？三者差别很大。
  - 伤害：推荐 `CreatureCmd.Damage(choiceContext, player, y, ValueProp.Move | ValueProp.Unpowered, Owner, null, null)` → 可格挡、不吃力量/易伤、不触发 `IsPoweredAttack()` 的荆棘/冰墙（否则 "受伤→反击给死亡怪上负面→又触发 Y" 无限递归）；若要"视为攻击"改用 `DamageCmd.Attack`——要确认并接受级联。
  - 递归：用 `_resolving` 闩或队列（伤害→玩家受击效果可能再上负面）；跳过自己/其他内部计数 Power 的 AfterPowerAmountChanged。
- **模仿**：监听玩家 `StrengthPower` / `SpellPowerPower` 的正向 `AfterPowerAmountChanged`（**不要**同时监听 Temporary* 载体——原版 `TemporaryStrengthPower` 内部已 Apply StrengthPower，mod 的 TemporarySpellPowerPower 也一样，会双计）。`amount > 0` 累计，每累计 2 → `PowerCmd.Apply<StrengthPower>(..., Owner, 1, Owner, null)`。要确认：整场 or 每回合、力量与法术增益是否共用一个池、临时到期回来是否减已累计、是否只算玩家；"法术增益"= 本 mod `SpellPowerPower`（不是原版 `FocusPower` 集中；同句里另有集中）。
- 这些计数/触发都可用现有 Hook，不需 Harmony patch。性能：AfterPowerAmountChanged 全场高频，先 cheap filter（Owner / Id / 重入闩）。

#### 3.3.3 清负面 + 永久减属性

- 阶段1 招3：清自身所有负面状态，每清 1 **种类** +1 力量。做法：`Creature.Powers` 快照 → `DebuffUtil.IsDebuff(power)`（`GetTypeForAmount(Amount)==Debuff`，能识别负力量）过滤 → 按 `power.Id` 去重计种类 → 逐项 `PowerCmd.Remove`（先计数再删，Remove 不发 AfterPowerAmountChanged，不会触发 X/Y）→ `PowerCmd.Apply<StrengthPower>(count)`。自己的 X/Y/模仿计数 Power 必须 Buff 类型，别被算进去。
- 永久减玩家 3 力量、3 法术增益、3 敏捷、3 集中：
  - 原版 `StrengthPower` / `DexterityPower` / `FocusPower` 都是 `AllowNegative=true`，`PowerCmd.Apply(..., -3, ...)` 可到负。
  - ⚠️ **本 mod `SpellPowerPower` 没覆写 `AllowNegative`（默认 false）**：现有层数 `ModifyAmount` 到 ≤0 会整条被删（清光，不是 -1）；没有层数时新建 -3 却会保留。**必须先给 `SpellPowerPower` 加 `AllowNegative => true`**（会被 `GetTypeForAmount` 判 Debuff → 玩家净化/Artifact 可挡，要接受），或另做惩罚 Power。这是实现前必须的前置修正。
  - "永久"目前只可能是"本场战斗永久"（原版没有战斗外永久属性）；确认。
  - 这些是施加在玩家身上的负 Buff，不影响死亡怪自己的 X/Y（owner 不同）。

#### 3.3.4 招式杂项：状态牌、填手牌、意图、阶段

- **13 种状态牌各 1 张洗入玩家抽牌堆**：硬编码原版 `StatusCardPool` 13 类：`BECKON 呼唤 / BURN 灼伤 / DAZED 晕眩 / DEBRIS 碎屑 / FRANTIC_ESCAPE 狂乱逃离 / INFECTION 感染 / WITHER 凋萎 / SADNESS 悲伤 / SLIMED 黏液 / SOOT 煤灰 / TOXIC 毒素 / VOID 虚空 / WOUND 伤口`。**不要枚举运行时 `StatusCardPool.AllCards`**（本 mod 的 Amnesia 用 `[Pool(StatusCardPool)]`，会 14 张）。其中 `FRANTIC_ESCAPE`/`SADNESS`/`SOOT` 标了 `CanBeGeneratedInCombat=false`，但 `CombatState.CreateCard(canonical, player)` 可绕过；要确认是否仍算"13 种"。
  - `CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Draw, player, CardPilePosition.Random)`（随机插入位置，不是全洗）；可 `CardCmd.PreviewCardPileAdd` 播飞牌动画。
- **填满手牌**：`CardPile.MaxCardsInHand`（10）− 当前手牌数 → `CombatState.CreateCard` 生成随机状态牌 → `AddGeneratedCardsToCombat(..., PileType.Hand, player)`；先例原版 `CrashLanding`。若手牌已满 n=0 不要空调用。
- **99 易伤**：`PowerCmd.Apply<VulnerablePower>(ctx, player.Creature, 99, Owner, null)`。
- **回血/格挡**：`CreatureCmd.Heal` / `CreatureCmd.GainBlock`。
- **阶段状态机**：
  - P1（HP > 592）：先 P1_1 → P1_2 → P1_3 → P1_4 → P1_2 循环。
  - P2（<592 且 >296）：P2_2 → 随机(P2_1/P2_3) → 随机(P2_1/P2_3) → P2_2。用两个独立 `RandomBranchState`（1:1）。
  - P3（<296）：P3_1/P3_2 都 FollowUp → 一个 `RandomBranchState`（1:1，允许重复）→ 回 1/2。意图 3 是"反击后立即替换"的特殊招（不参与随机）。
  - 阶段切换/意图替换用 `SetMoveImmediate`；见 3.3.1 时序坑。
  - 动态数值：P2_2 `6×(2+X)` → `MultiAttackIntent(6, () => 2 + X)`；P2_1 `3×(6+X)` → `3 × (6+X)`；P3_1 `9×(T+X)` → `9 × (RoundNumber + X)`；X 变时 `PowerCmd.ModifyAmount` 会自动刷新意图数值（用 Amount 存量）。`HealIntent`/`DefendIntent` 不显示数值，数值靠描述。
  - P3 招3：`X-4，回复 40；若 X<4，回复 10X 并归零` —— 判断在减前/后需确认（自然读法是"X<4 时不能减 4"→ 回 10X 归零）；以及"X 未归零时本回合不再受伤 / 已替换的意图 3 之后保留"等的口径。
- **致命一击后把本次意图立刻换为 3**：在 HP 变化（`AfterCurrentHpChanged`）后若阶段 3 且 `X>0` 且刚被致命击（锁 1）：置 `_lastStandThisTurn=true`、`SetMoveImmediate(P3_3, true)`。玩家回合内触发通常可靠；敌方回合内触发同 §3.3.1 的 Roll 问题。
- **胜利**：见 §1.6。

---

## 4. 需要策划确认的口径（实现前请拍板）

1. **「回血（同第 2、3 层）」**：源码找不到入幕自动回血——是没有这个机制，还是要第 4 幕回复 X%（需要定数值/形式）？
2. **门扉缔造者**：要用哪一个旧构建（Doormaker 历史上有多个重做版本）？本地没有任何旧战斗代码/资源，需要你提供旧 PCK/dll 或指路；否则只能重写近似版（非"不做机制修改"）。
3. **第一场「领袖战斗」**：是真正的 Boss 房间（要 patch CreateRoom/图标/奖励）还是接受普通 Monster 房间带着 Boss 级怪？
4. **13 种状态牌**：固定原版 StatusCardPool 的 13 种（不含 mod 失忆）？`FRANTIC_ESCAPE/SADNESS/SOOT`（原版 CanBeGeneratedInCombat=false）是否也硬塞？阶段 1 塞 13 张、阶段 2 填手牌是否计 X（会滚雪球）？
5. **死亡阈值边界**：HP 恰 592/296 属哪阶段？一次伤害能否跨两道阈值（建议不能，硬停）。达到阈值当回合就置免伤？治疗可否回退阶段（建议只进不退）。免伤当回合后续攻击是否连格挡也不掉？
6. **不死范围**：只防伤害（HP 锁 1）还是也要防 Doom 等直杀（需 ShouldDie）？X 触发锁血后同回合 X 又归零时怎么算？
7. **Y 的多层口径**：一次给 2 层是 +2 后打一次新 Y，还是逐层 1+2，还是每次只 +1？Y 的伤害是固定 Y（推荐 `Move|Unpowered`：可格挡、不吃力量/易伤/不触发荆棘）还是当攻击吃力量易伤/触发反击？Y 的清零是玩家回合开始还是双方各自？
8. **X 的生成/消耗口径**：只算玩家生成（creator!=null 且玩家回合）还是任何生成（含怪物塞的牌）？Transform 算？Ethereal 消耗算吗？2 张余额是否跨回合？X=0 再消耗是否保持 0。
9. **杀戮**：「每被赋予一次负面」按 Apply 事件 +1（推荐）还是每层？减力量/减敏捷算负面？自己的 Temporary 到期减力量算不算？燃烧 landed 但层没变算吗？
10. **模仿**：整场累计还是每回合？力量与法术增益是否共用一个 2 点池？临时获得到期回收是否仍保留累计？"法术增益"确认是 `SpellPowerPower`（不是原版 Focus 集中）吗？
11. **永久减少**：是"本场战斗"吗？被 Artifact / 净化挡不挡？是否同意给 `SpellPowerPower` 加 `AllowNegative`（否则现有层数变负会整条消失）？
12. **遗忘**：每 6 张是整场累计还是每回合？随机手牌能否选不可打出/Power/已有 Exhaust/已有 Affliction 的牌？「失忆」用 mod 的 `WIZARD-AMNESIA`（下回合少抽 1）还是原版 `CARD.AMNESIA`（-1 能量少抽 2，知识恶魔 token）？褪色是否要牌面/图标可见（决定要不要自定义 Affliction）？
13. **「进入第 4 幕」的触发条件**：只有持通行证才进（没证走原版建筑师→胜利），还是所有人都有？通行证在过关后保留吗？
14. **多人**：本内容全部按单人 Standard 做吗？（事件已写多人合作：否；其它部分如需多人要额外口径）

---

## 5. 建议实现顺序（依赖/风险）

1. **前置修正**：`SpellPowerPower.AllowNegative`（死亡用）。
2. **【通行证】遗物**（代码+图集/loc）→ 小、无逻辑风险。
3. **前置事件 4 选项** → hook 注入（`Hook.ModifyNextEvent`）→ 实机验证无钥匙/持钥匙/读档/多人（不出现）。
4. **三只异变体**（先杀戮→遗忘（先做 Faded Affliction POC）→死亡）。
5. **Act IV 幕框架**：隐藏 `CustomActModel` + 自建 `ActMap` + `RoomSet`（遭遇）。
6. **流程 patch**：建筑师最终选项分流（延迟切幕）、append Backroom、最终 Boss `EnterNextAct`→WinRun、入幕回血。
7. **UI patch**：休息处文案、商店对话/价格/名称乱码。
8. **门扉缔造者**：等旧构建/资源再排期（最大未知数，可能重写）。

---

## 6. 关键源码索引（快速定位）

- 幕/流程：`MegaCrit.Sts2.Core.Runs/RunManager.cs` 808-832（GenerateRooms）、1034-1059（CreateRoom）、1395-1420（EnterNextAct）、1422-1429（WinRun）、1432-1461（EnterAct）；`MegaCrit.Sts2.Core.Models/ActModel.cs` 344-400（GenerateRooms）、468-474（PullNextEvent）、553-556（CreateMap）；`MegaCrit.Sts2.Core.Rooms/RoomSet.cs` 20-28、70-85、97-134、160-166。
- 建筑师：`MegaCrit.Sts2.Core.Models.Events/TheArchitect.cs:32-60,161-170,331-371`；`.../Monsters/Architect.cs`；`.../Encounters/TheArchitectEventEncounter.cs`。
- 结局/奖励：`.../Combat/CombatManager.cs` 1383-1449；`.../Nodes.Combat/NCombatUi.cs` 372-388；`.../Rewards/RewardsSet.cs` 85-101、154-196；`.../Nodes.Screens/NRewardsScreen.cs` 381-396、511-609；`.../Multiplayer.Game/ActChangeSynchronizer.cs` 38-94。
- 事件：`.../Models/ActModel.cs` 344-361、468-474；`.../Rooms/RoomSet.cs` 119-134；`.../Models.Events/WarHistorianRepy.cs`；`.../Models.Cards/LanternKey.cs`；`.../Models/EventModel.cs` 67-82；`.../Entities.Events/EventOption.cs` 55-87；`.../Models.Events/TheLanternKey.cs`；`.../Models.Events/SlipperyBridge.cs`（随机移除先例）；`.../Models.Events/DrowningBeacon.cs`（LoseMaxHp 先例）；`.../Models.Events/UnrestSite.cs`（随机遗物先例）；`.../Commands/CardPileCmd.cs` 42-88（RemoveFromDeck）、1269-1287（AddCurseToDeck）；`.../Commands/CreatureCmd.cs` 1085-1102（LoseMaxHp）；`.../Factories/RelicFactory.cs` 19-31、53-58。
- 商店：`.../Rooms/MerchantRoom.cs` 20-67；`.../Entities.Merchant/MerchantInventory.cs` 125-165；`.../Entities.Merchant/MerchantEntry.cs` 21-34；`.../Nodes.Screens.Shops/NMerchantDialogue.cs` 118-155；`NMerchantSlot.cs` 493-499；`NMerchantCard.cs` 153-159；`NMerchantRelic.cs` 156-178；`NMerchantPotion.cs` 134-156；`NMerchantCardRemoval.cs` 142；`NCard.cs` 1346-1375。
- 休息处：`.../Nodes.Rooms/NRestSiteRoom.cs` 312、325、610-615；`.../Nodes.RestSite/NRestSiteButton.cs` 328-340。
- 怪物/意图/数值：`.../Models/MonsterModel.cs` 56-58、412、425-437；`.../Helps/AscensionHelper.cs`；`.../MonsterMoves/...RandomBranchState.cs`；`.../Intents/*`；`.../Combat/CombatState.cs:109`（RoundNumber）、196（CloneCard）。
- 计数/钩子：`.../Models.AbstractModel.cs` 484（AfterCardGeneratedForCombat）、496（AfterCardExhausted）、526/537（AfterCardPlayed/Late）、627（AfterCurrentHpChanged）、1127（AfterPowerAmountChanged）、1814-1855（ModifyHpLostAfterOsty*）、2011-2019（ModifyNextEvent）；`.../Core.Hooks/Hook.cs` 1907-1915（ModifyNextEvent）、2678-2694（ModifyDamageInternal）。
- 伤害/门槛：`.../Commands/CreatureCmd.cs` 430-449、530-546、607-625；`.../Models.Powers/HardenedShellPower.cs` 13-86；`IntangiblePower.cs` 19-64。
- 状态牌：`.../Models.CardPools/StatusCardPool.cs` 18-36；`.../Models.Cards/Amnesia.cs`（原版）vs `src/Scripts/Cards/Amnesia.cs`（mod）；`.../Models.Afflictions/*`；`.../Models/AfflictionModel.cs` 190-247；`.../Commands/CardCmd.cs` 626-724；`.../Entities.Cards/CardModel.cs` 665-676（ExhaustOnNextPlay）、2292-2304（GetResultLocationForCardPlay）。
- BaseLib：`reference/decompiled/BaseLib/BaseLib.Abstracts/CustomActModel.cs`、`CustomEventModel.cs`、`CustomMonsterModel.cs`、`CustomEncounterModel.cs`、`CustomRelicModel.cs`、`CustomRestSiteOption.cs`；`Baselib.Patches.Content/AddActContent.cs`；`Baselib.Patches.Content/ModelDbCustomActsPatch.cs`；`Baselib.Patches.Content/CustomContentDictionary.cs`。
- 旧 Doormaker 线索：`.../Saves.Migrations.SerializableRuns/SerializableRunV15ToV16.cs:10`、`SharedMigrationHelper.cs:16`、`CombatState.cs:262`、`reference/archive/game-recovery/localization/eng/patch_notes/2026_06_18.md` / `2026_05_07.md`、`reference/archive/sts2-pck-files-2026-11-13.txt`（`doormaker_boss*.png`）。

---

## 7. 第二轮（2026-12-18）：口径回填 + Doormaker 快照调研

### 7.1 用户答复回填（取代 §4 的对应问题）

| 项 | 用户答复 | 落地含义 |
|---|---|---|
| Doormaker 来源 | 创意工坊 mod `3747565151` 有「门扉」快照 | 已反编译+解包+归档（§7.2）。 |
| 入幕回血 | 是原版设定：低进阶回复 **100% 已损失生命**，A2 `WearyTraveler` 回复已损失生命的 **80%** | 源码依据找到了：`AncientEventModel.BeforeEventStarted`（§7.3）。第 4 幕没有先古之民也要按同一公式回血。 |
| Doormaker 房间 | 货真价实的**领袖房间，有图标有 boss 奖励** | 走原版「双 Boss」机制 `SecondBossMapPoint` + `SecondBossEncounter`（§7.4）；但**最后幕的 Boss 奖励被原版抑制**，要给 Doormaker 奖励需补一处 patch（§7.4.3）。 |
| 锁血阈值 | 例：600 血时本回合最多只受 8 点 → 打到 **592 立刻停**（本回合不再掉血）；**下回合切阶段**；阶段**不可回流**（回血超过阈值也不回去） | 照 `HardenedShellPower`（SkulkingColony 的 20/回合上限就是这么做的）在 `ModifyHpLostBeforeOstyLate` 里把本次损失截到 `CurrentHp - 阈值`；同回合后续归 0；下一回合按锁存的阶段换招。**边界改为 `<=`**：HP 592 起算二阶段，296 起算三阶段。 |
| Y 计数 | 玩家每做一次「给予负面效果」动作，**抓取该动作的层数**：Y += 层数，**之后立刻结算一次 Y 点伤害**（如 Y=2，给 2 层 → Y=4 → 打 4）。伤害是**无来源固定值**：不吃玩家易伤/增伤，也不触发荆棘等反伤 | 一次 `PowerCmd.Apply(Weak,2)` 的事件：+2 → 打一次（新）Y；不是逐层 1+2、不是每次只 +1。伤害 = `ValueProp.Unpowered \\| ValueProp.Move` + `dealer:null`（可格挡；易伤/力量/荆棘都只认 `IsPoweredAttack()`，已验证原版这三种都检查它）。 |
| 「杀戮」口径 | **「玩家给予负面效果」事件结束后立刻触发**（+1 力量，不是按层） | 用户原文写「异变体：死亡」，应为笔误——死亡没有这条；按「异变体：杀戮」的初始能力理解（若有错请纠正）。 |
| X 口径 | **怪塞的不算**，只算**玩家自己生成**；**虚无（Ethereal）烧掉的也算消耗** | `creator` 必须是玩家（如 `creator != null && creator.Creature.Side == CombatSide.Player`），怪物塞的状态牌/填手牌不吃 X；`AfterCardExhausted` 的 `causedByEthereal == true` 要计入「每消耗 2 张 X-1」。 |
| 模仿 | **整场战斗累计**；力量与法术增益**共用一个池**；「法术增益」= 本 mod 的 `SpellPowerPower`（`SpellPowerPower`，不是原版 Focus 集中） | 正向有效增量累加，shared remainder；每 2 点 → 死亡怪 +1 力量、池减 2。 |
| 遗忘 | 每 6 张是**每回合**：计数器 0–5 循环，每回合开始**固定清零**；「失忆」= **本 mod 的 `WIZARD-AMNESIA`** | 计数器的「归零」在（玩家）回合开始；**所有 buff 都要占位图标**（§7.7）。 |
| 13 种状态牌 | `Beckon, Burn, Dazed, Debris, Infection, Sadness, Slimed, Soot, Toxic, Void, Wither, Wound` + **本 mod 的 `WIZARD-AMNESIA`**；后续「随机状态牌」也在这个池子里选 | 注意：**去掉了原版的 `FRANTIC_ESCAPE`**，加进了 mod 的 Amnesia；以后都按这个 13 张固定清单（不是原版 `StatusCardPool` 的 13 张）。 |
| 多人 / IsShared | 「多人合作：否」= **`IsShared = false`**，多人下每人可自由选选项（**不是**把事件排除出多人局） | **撤销 §0/§2 的「必须 Players.Count==1」结论**：事件要正常允许多人（保持默认 `IsShared=false` 即可）；不要加单人 `IsAllowed` 过滤。 |
| 第 4 幕门槛（多人） | **必须所有玩家都持有 `ThePass`** 才触发准入 | 入口判断 `runState.Players.All(p => p.GetRelic<ThePass>() != null)`（单人自然等同于自己持有）；否则走原版结局。 |

### 7.2 Doormaker 快照：来源、归档、内容

**来源**：`D:\SteamLibrary\steamapps\workshop\content\2868840\3747565151`

- 元数据 `DoorMakerMod.json`：id `DoormakerMod`，name「门扉Mod」，author「万恶的捣蛋猫」，version `1.0.0`，
  description「在第三层添加门扉（V0.103），从3选2改成4选2」。dependencies `[]`。
- 文件（已复制到 `reference/archive/doormaker-mod/source/`）：
  | 文件 | 大小 | MD5 |
  |---|---|---|
  | `DoormakerMod.dll` | 34,816 | `6AEBA175929577FBFD3FA90A76197804` |
  | `DoormakerMod.pck` | 12,503,500 | `99B5DBBCB6B284A881042CD1DED0551D` |
  | `DoorMakerMod.json` | 273 | `5129D8B4351099F49977C7E8CE1CA253` |
- 反编译：`reference/decompiled/DoormakerMod/`（ilspycmd，12 个 .cs）
- 解包 PCK：`reference/archive/doormaker-mod/`（`scenes/`、`images/`、`shaders/`、`DoormakerMod/localization/zhs|eng`、`.godot/imported` 等 54 文件）

**代码组成**（`DoormakerMod.Models.Monsters.Doormaker` + `Models.Encounters.DoormakerBoss` + 3 个 Power + 2 个 Affliction + `GloryDoormakerPatch` + `ModEntry`）：

- **`DoormakerBoss : EncounterModel`**：`RoomType.Boss`；`BossNodeSpineResource = null`（⇒ 0.115 用 `BossNodePath + ".png"` / `"_outline.png"` 的占位图标模式）；`BossNodePath = "res://images/map/placeholder/doormaker_boss_icon"`；`CustomBgm = "event:/music/act3_boss_queen"`；`HasCustomBackground = false`；`GetCameraScaling() = 0.9f`、`GetCameraOffset() = (0, 60)`；只有一个 `Doormaker`。
- **`Doormaker : MonsterModel`**：
  - HP `489`（A8 `ToughEnemies` → `512`）；伤害按 A9 `DeadlyEnemies`：Hunger 30/35、Scrutiny 24/26、Grasp 10/11（2 段）、Grasp 力量 +3/+4。
  - `AfterAddedToRoom`：记 `_originalHp = Creature.MaxHp`，然后 `CreatureCmd.SetMaxAndCurrentHp(creature, 999999999)` + `Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers`（初始是"门"，标题用 `DOOR.name`「门扉」）。
  - 状态机：`DRAMATIC_OPEN_MOVE`(SummonIntent) → `HUNGER_MOVE`(SingleAttack) → `SCRUTINY_MOVE`(SingleAttack) → `GRASP_MOVE`(MultiAttack 2 段 + BuffIntent) → `HUNGER…` 循环。
  - `DramaticOpenMove`：`_isPortalOpen=true`；`SetMaxAndCurrentHp(_originalHp)`；移除全部 Power；`HpDisplay=Normal`；`SwapPhasePower<HungerPower>`；换图 `placeholder_3`；台词「我饥饿……」；音乐参数 `queen_progress=1`。
  - `HungerMove`：攻击 → `ScrutinyPower` → 图 `placeholder_2`；`ScrutinyMove`：攻击 → `GraspPower` → 图 `placeholder_4`；`GraspMove`：2 段攻击 → 力量 → `HungerPower` → 图 `placeholder_3`。
  - `AfterDeath`：音乐参数 `queen_progress=5`（并加 `Creature` 以外的 `CardModel? source` 参数）。
- **Powers / Afflictions**：
  - `HungerPower`：施加时给**所有玩家的攻击/技能牌**（新进战斗的 Attack/Skill 牌也）附 `Devoured`；移除时清掉所有 `Devoured`，并把由它加上的 `Exhaust` 关键词移除（有 `AppliedExhaust` 标记）。
  - `Devoured : AfflictionModel`：`CanAfflictCardType` 只允许 Attack/Skill；效果"为这张牌加上消耗"。
  - `ScrutinyPower`：`ShouldDraw(player, fromHandDraw)` → `fromHandDraw ? true : false`（玩家回合内不能额外抽牌）。
  - `GraspPower`：施加时给所有玩家的所有牌附 `Weighted`；新进战斗的牌也附；移除清掉所有 `Weighted`。
  - `Weighted : AfflictionModel`：`HasExtraCardText => true`，`OnPlay` → `PlayerCmd.LoseEnergy(Amount, Owner)`。
  - 三个 Power 的 `Type` 都是 Buff（1）、`StackType` Counter（2）。
- **资源**（pck 里都有）：4 张怪物图 `images/monsters/beta/door_maker_placeholder_1..4.png`（0.8–2.2 MB）；3 个 Power 图标 + `doormaker_power_atlas.png` + 3 个 `.tres`；地图 Boss 图标 `images/map/placeholder/doormaker_boss_icon(_outline).png`；run_history 图标；2 个 Affliction overlay 场景（`scenes/cards/overlays/afflictions/devoured|weighted.tscn`）+ shader `shaders/afflictions/devoured.gdshader`；`scenes/creature_visuals/doormaker.tscn` / `door.tscn`；`scenes/encounters/doormaker_boss.tscn`（Marker2D doormaker / door）；zhs/eng 四份 loc。
- **移植注意**（第一手 API 对照）：
  - **`GloryDoormakerPatch` 不要抄**（是把它塞进 Act3 的 boss 池）；我们的 Doormaker 只在 Act4 出现。`ModEntry` 的 `Harmony.PatchAll` 也不需要——改用 BaseLib `CustomMonsterModel` / `CustomEncounterModel` 注册。
  - `AfterDeath` 在 0.115 的签名是 `(PlayerChoiceContext, Creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)`，旧快照是 4 参数 → 要补 `source`（已发现的唯一硬编译差异；其余用到的成员字符串都在 0.115 存在：`HpDisplay`、`SetMaxAndCurrentHp`、`CustomScaledWait`、`WithAttackerAnim`、`PowerCmd.Apply/Remove`、`CardCmd.Afflict/ApplyKeyword/RemoveKeyword/ClearAffliction`、`AfterCardEnteredCombat`、`ShouldDraw`、`AfflictionModel.CanAfflictCardType`、`EncounterModel.BossNode* / GetCameraScaling/Offset / ExtraAssetPaths`、`NRunMusicController.UpdateMusicParameter`、`NCombatRoom.GetCreatureNode`、`NCreature.Visuals.GetCurrentBody`）。旧把枚举 cast 的数值在 0.115 对得上（`PowerType.Buff=1`、`Counter=2`、`Exhaust=1`、`ToughEnemies=8`、`DeadlyEnemies=9`、`HpDisplay.InfiniteWithoutNumbers=2`）。
  - 包内路径要改到 `res://Wizard/...`（旧路径是 `res://images/...`、`res://scenes/...`），并重写命名空间 / ModelId（BaseLib `ICustomModel` → `WIZARD-...` 前缀），loc 全部重挂。
  - 旧视觉 scene 的 script 引用 `res://src/Core/Nodes/Combat/NCreatureVisuals.cs`（当前游戏是否仍是这个路径要先查/实机确认）；`UpdateVisual` 是直接拿 `NCombatRoom.Instance.GetCreatureNode(creature).Visuals.GetCurrentBody()` 当 `Sprite2D` 换 `Texture`（`PreloadManager.Cache.GetTexture2D(ImageHelper.GetImagePath(path))`）+ tween。Visual 用 BaseLib 的自定义怪物视觉注册（`CustomVisualPath` + `CreateCustomVisuals`，参考 VolcanicBeast）还是照旧 scene，需要在 POC 里定。
  - 旧 `Doormaker.Title` 在门未开时用 `DOOR.name`（「门扉」）、开后用 `DOORMAKER.name`。设计要求的「显示名 □□□□□（已删除）」要改哪几个 loc 名（怪/Boss/遭遇/开门前后）需确认；建议全改同一显示名。

### 7.3 入幕回血：源码依据

`MegaCrit.Sts2.Core.Models.Events.AncientEventModel.BeforeEventStarted(bool isPreFinished)`（约 :165-185）：

```csharp
if (!isPreFinished) {
    if (this is Neow) Owner.Creature.SetCurrentHpInternal(0m);
    int oldHp = Owner.Creature.CurrentHp;
    decimal amount = Owner.Creature.MaxHp - Owner.Creature.CurrentHp;
    if (RunManager.Instance.HasAscension(AscensionLevel.WearyTraveler)) amount *= 0.8m;
    await CreatureCmd.Heal(Owner.Creature, amount, playAnim: false);
    ...
    HealedAmount = Owner.Creature.CurrentHp - oldHp;
}
```

- A2 = `AscensionLevel.WearyTraveler`（枚举第 2 个）→ `HasAscension` 命中时 ×0.8；否则 100%。
- 回的是「**已损失生命值**」的 100%/80%，不是固定数值；`Neow` 另有血量清零的前置特殊处理（与我们无关）。
- 第 4 幕没有先古之民事件，**必须自己**在进入 Act IV 时对**每个玩家**照同一公式回一次血：
  `amount = MaxHp - CurrentHp; if (HasAscension(WearyTraveler)) amount *= 0.8m; CreatureCmd.Heal(playerCreature, amount, playAnim:false)`。
- 实机验证点：A0/A2 两种；满血（0 回复）；多人每个玩家各自算。

### 7.4 「真·领袖房间 + 图标 + Boss 奖励」：原版双 Boss 机制

**发现**：`ActMap.SecondBossMapPoint`（virtual，默认 null）与 `ActModel.SecondBossEncounter` / `HasSecondBoss` / `SetSecondBossEncounter()` 就是原版 Ascension 10「Double Boss」用的双 Boss 通道；配套逻辑全在 0.115 里：

- `RunManager.GenerateRooms` 在 `i == Acts.Count-1 && HasLevel(DoubleBoss)` 时 `act.SetSecondBossEncounter(NextItem(AllBossEncounters.Where(e => e.Id != act.BossEncounter.Id)))`（:826-830）；我们可手动 `SetBossEncounter(DoormakerEncounter)` + `SetSecondBossEncounter(DeathEncounter)`，不必走 GenerateRooms 的随机。
- `StandardActMap` 有 `hasSecondBoss` 构造参数：`SecondBossMapPoint = new MapPoint(col, row+2)`，`BossMapPoint.AddChildPoint(SecondBossMapPoint)`，并把两者 `PointType = MapPointType.Boss`（:100-102、230-232、307-309）。`BlitzActMap`/`SavedActMap` 同理保存/还原 `SecondBossPoint`。
- `NMapScreen.SetMap`：`_bossPointNode = NBossMapPoint.Create(map.BossMapPoint, …, act.BossEncounter)`；若 `map.SecondBossMapPoint != null` 再建 `_secondBossPointNode = NBossMapPoint.Create(map.SecondBossMapPoint, …, act.SecondBossEncounter)`（:774-787）。`NBossMapPoint.Create` 在 `BossNodeSpineResource == null` 时读 `BossNodePath + ".png"` / `_outline.png` 的占位图标（:195-196）——和旧 Doormaker 快照的字段吻合。`NTopBarBossIcon`、`NTopBarRoomIcon` 也都识别 SecondBoss。
- `NRewardsScreen.OnProceedButtonPressed`（:566-589）：
  - `flag = SecondBossMapPoint != null && CurrentMapPoint == BossMapPoint` → `RunManager.ProceedFromTerminalRewardsScreen()`（回地图，不去转幕）；
  - `flag2 = … CurrentMapPoint == (SecondBossMapPoint ?? BossMapPoint)` → `ActChangeSynchronizer.SetLocalPlayerReady()`（全部 ready → `EnterNextAct`）。
  即：**把死神 Boss 放 SecondBossMapPoint（最后）**，Doormaker 放 BossMapPoint（第一），就能白嫖原版"打完第一 Boss 继续回地图，再打完第二 Boss 才结局"的流程。
- `CombatManager.EndCombatInternal`（:1418-1423）最后幕 `WinTime` 仅在 `CurrentMapCoord == SecondBossMapPoint.coord` 时记录 → 再次要求**Death 是 SecondBossMapPoint**（`BossEncounter` 是 Doormaker）。`AchievementsHelper.AfterBossDefeated` 对任意 Boss room 都跑。
- `ActModel.AssetPaths` 会 preload `_rooms.Boss.MapNodeAssetPaths` 和 `_rooms.SecondBoss.MapNodeAssetPaths`（:110-121）。
- `SetBossEncounter` / `SetSecondBossEncounter` 要 `AssertMutable()` 且 encounter 必须 `RoomType.Boss`（:497-515）。

**⚠️ 两个要补的点**

1. **地图排版**：`NMapScreen.SetMap` 把两个 Boss 点写死在最顶（`Position = (-200, -1980 * spacingScale)` 和 `-2280 * spacingScale`），而 `LayOutPoints` 只排 `GetAllMapPoints()`（`Grid` 里的点，**不含** Boss/SecondBoss）。这沿用"双 Boss 紧挨着在最后"的 vanilla 布局。而本设计的顺序是
   `Doormaker → 休息处 → 商店 → 精英 → Death`（Boss 在中间）⇒ 直接用 native 布局，Doormaker 会被画在最高处，然后才是其余点，顺序不对。
   可行的做法：自定义 `ActMap` 里按需求连图（`StartingMapPoint → … → BossMapPoint(Doormaker) → Rest → Shop → Elite → SecondBossMapPoint(Death)`），然后在 `NMapScreen.SetMap` 的 postfix 里针对 Backroom 重排 `_bossPointNode` / `_secondBossPointNode` 的位置（以及 `DrawPaths` 的线、`LayOutPoints` 的高度/滚动范围）。这需要 POC 调坐标（中等工作量，非阻塞）。
2. **Boss 奖励被抑制**：`RewardsSet.WithRewardsFromRoom`（:93）的条件是
   `room.RoomType != RoomType.Boss || CurrentActIndex < Acts.Count - 1` ⇒ 在**最后一幕**，所有 Boss 房（包括第一只 Doormaker）都不生成默认奖励（原版双 Boss 在最后一幕同样如此）。`GenerateRewardsFor` 的 `case RoomType.Boss` 原本是 `GoldReward + 可能 PotionReward + 3 张 CardReward`（**没有** Boss 遗物；本作遗物来自先古之民），并会在 `Hook.ModifyRewards` 后呈现。
   → 若要"Doormaker 有 boss 奖励"：patch `RewardsSet.WithRewardsFromRoom`（或在 `Hook.TryReplaceDefaultRoomRewards` 里给）——仅对 `State.Act is Backroom && CurrentMapPoint == map.BossMapPoint && SecondBossMapPoint != null` 放开 Boss 奖励；最终 Death 仍保持抑制。
   需要你确认「boss 奖励」是指标准的**金币+药水判定+3 选 1 卡牌**；是否还要给 Boss 遗物（原版 Boss 房本身没有遗物奖励）。

**另外**：走双 Boss 后，Act3 结束进入 Act4 的入口需要避免 `GenerateRooms` 的 A10 DoubleBoss 逻辑（若玩家恰是 A10，它会在 `GenerateRooms` 给 Backroom 随第二个 Boss）；我们不调用 `GenerateRooms`，而是 `SetRooms` 手动构造。`RoomSet` 的 `normalEncounters` / `eliteEncounters` / `Boss` / `SecondBoss` 都要是我们自己的。

### 7.5 阈值锁血（按 SkulkingColony / HardenedShellPower 模板）

- SkulkingColony 的"每回合 20 点上限"就是 `AfterAddedToRoom` 里 `PowerCmd.Apply<HardenedShellPower>(..., 20m)`（`SkulkingColony.cs:53-57`）。
  `HardenedShellPower`（`...Powers/HardenedShellPower.cs`）：
  - `ModifyHpLostBeforeOstyLate(target, amount, props, dealer, cardSource, timing)`：`Math.Min(amount, Amount - damageReceivedThisTurn)`；`timing == Poison` 预览时用 `Math.Min(amount, Amount)`；
  - `AfterDamageReceived` 累加 `result.UnblockedDamage`，到上限后 `Owner.HpDisplay = InfiniteWithNumbers`；
  - `BeforeSideTurnStart`（**每个 side turn 都重置**，注释说明是设计如此）清 `damageReceivedThisTurn`、恢复 `HpDisplay.Normal`。
- 我们的「坚不可摧」= **动态阈值**版：`ModifyHpLostBeforeOstyLate` 里 `target==Owner` 时 return `Math.Min(amount, CurrentHp - 当前阶段阈值)`（P1 阈值 592/606；P2 阈值 296/303；P3 且 X>0 时阈值 1）。到达阈值后本回合后续伤害：由于 `Math.Min(amount, 0) = 0` 自然为 0（或显式 `_lockedThisTurn` 返 0）。`ModifyDamageCap` 也可在锁血那回合返 0（原版 `IntangiblePower` 为了格挡/预览也这么做），以避免后续伤害继续吃格挡（设计"本回合不会再受到伤害"——是否连格挡也不掉需要确认）。
- 触发/置位放在 `AfterDamageReceived` / `AfterCurrentHpChanged` 之后读 `CurrentHp`（modifier 必须纯函数，预览会反复调，别在里面改状态）；锁存 `phase`（**不可回流**）到 Power 的 Amount 或其他持久字段；上例阈值边界按用户口径用 `<=`：HP≤592 → 二阶段、HP≤296 → 三阶段；到阈值「本回合锁血 → 下回合切阶段」（换 `MoveState`/`SetMoveImmediate`）。同回合的后续伤害按 `Math.Min(amount, CurrentHp - 阈值)` 自然为 0。
- 注意 `HardenedShellPower` 的 `timing == Poison` 预览分支与 `DamagePreviewTiming`；以及 `ModifyHpLostAfterOsty` vs `BeforeOsty` 的区别（有 Osty 召唤物时的顺序）：SkulkingColony 模板用的是 `BeforeOstyLate`，我们就照它。`CurrentHp` 在 dry-run 预览时不改。
- 「不受增伤」的 Y 伤害验证：原版 `VulnerablePower.ModifyDamageMultiplicative`、`FlameBarrierPower.AfterDamageReceived`、`ThornsPower.AfterDamageReceived` 都有 `props.IsPoweredAttack()` / `dealer != null` 检查 ⇒ `ValueProp.Unpowered | ValueProp.Move`（+ `dealer: null`）不会被易伤放大，也不触发荆棘/火焰屏障（mod 的 FrostWall 也检查 IsPoweredAttack）。可格挡（`Unblocked` 才掉血）→ 符合"可格挡的固定值"。

### 7.6 其它修正/补充

- **前置事件不再排除多人**：撤销 §2 的 `Players.Count==1` 结论；保持 `IsShared=false` 默认（各人选各的）。`Hook.ModifyNextEvent` 注入也不要加单人判断。
- **13 状态固定清单**改成：Beckon、Burn、Dazed、Debris、Infection、Sadness、Slimed、Soot、Toxic、Void、Wither、Wound、`WIZARD-AMNESIA`（共 13；原版 `FRANTIC_ESCAPE` 不在内）。「随机状态牌填手牌」也从这 13 里抽。
- **X 计数**：只统计「玩家自己生成」的卡（`creator` 是玩家；怪塞的不算），所以死亡怪自己的阶段 1 塞 13 状态 / 阶段 2 填手牌**不会**涨 X（传 `creator:null` 或不给玩家 creator）。虚无(Ethereal) 自然消耗的 `AfterCardExhausted(..., causedByEthereal:true)` 也要计入「每消耗 2 张 X-1」。
- **Y / 杀戮**：都以「玩家给予负面效果」这次有效 `Apply` 动作的事件为口径，按实际落地层数（Y += 层数；杀戮 +1 力量）。Artifact 抵消 = 不落地，不应计（After 钩子不发）；mod 燃烧的特例（BurnPower 层数不变但 landed）也要照 `WizardEvents.BurnApplied` 计。伤害按用户口径：无来源（dealer null）+ 固定值（`Move|Unpowered`）→ 可格挡，不吃易伤/力量，不触发荆棘/火焰屏障/FrostWall。
- **模仿**：整场战斗累计、力量+SpellPower 共池、每 2 点 → 死亡怪 +1 力量（池减 2）。`SpellPowerPower` 是 mod 的；之前提的 `AllowNegative` 仍待补（永久减 3 法术增益要用）。建议按「正向有效增量（After 钩子 amount>0）」计入。
- **遗忘的每回合 6 张计数器**：0–5 循环、每回合开始清零；`AfterCardPlayed` 计数。所有 buff 需要占位图标（下一节）。
- **回血**：公式见 §7.3；第 4 幕进入时按每玩家算。
- **入场全持证**：`runState.Players.All(p => p.GetRelic<ThePass>() != null)`。

**多人同步的实现建议**（研究）：`TheArchitect` 是 `IsShared=false` 的逐玩家事件，它的最终选项回调 `WinRun` 里 `if (LocalContext.IsMe(Owner))` 才调 `RunManager.WinRun`。为了不在事件 pending task 里 await 切幕、又要多人同步，可在最后选项的路径（如 prefix `TheArchitect.WinRun`）判断：
- `allPlayersHavePass == false` → 原版 WinRun（各客户端本地，与 vanilla 一致）；
- `true` → 不让它调 WinRun；改为 `RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady()`（在 `TheArchitect` 的 `IsVictoryRoom` 里第一次 act-index 守卫会放行）→ 全体 ready → `MoveToNextAct` → `RunManager.EnterNextAct()`（所有人一起）→ 在那里识别「当前 room 是 TheArchitect 的 VictoryRoom + 全员持证 + Acts 里还没有 Backroom」→ append Backroom、`SetBossEncounter(Doormaker)`、`SetSecondBossEncounter(Death)`、装 RoomSet/自定义 ActMap、`EnterAct(3)`。
- Act IV 死亡 Boss 的战后继续 → 正常 `ActChangeSynchronizer → EnterNextAct`：此时 `State.Act is Backroom` → 改调 `RunManager.WinRun()`（不再进一次建筑师）。
- 单人走同一条路（SetLocalPlayerReady 在单人应同样生效；需实机验证）。
- `ActChangeSynchronizer.OnPlayerReady` 有 `_lastTransitioningActIndex` 同幕重复转换守卫，但当前房间 `.IsVictoryRoom` 时被豁免（:61-77），所以从 TheArchitect 再投一次票可行。**要实机双人验证**。

### 7.7 「所有 buff 占位图标」：待补素材清单（调研）

- 新可见 Power（建议各自：`CustomPackedIconPath` / `CustomBigIconPath`，以及 `powers.json` 的 `WIZARD-<ID>.title/.description/.smartDescription`）：
  - 杀戮：给负面→+1 力量 的计数 Power（`SlaughterPower`，可显示力量获得次数/占位）
  - 遗忘：每 6 张牌计数器 Power（`OblivionPower`，0–5 计数）
  - 死亡：阈值/阶段 + 不死 的 Power（`DeathWardPower` 类，或拆成"坚不可摧/不死"）、`DeathXPower`（增生，0–20）、`DeathYPower`（仇恨，0–∞）、`DeathMimicPower`（模仿，池 0/1）
  - （可选）`Faded` 是 Affliction：`AfflictionModel` 可配牌面文字/overlay（`scenes/cards/overlays/afflictions/...`），不是 Power 图标；但"占位图标"若包含它要另画 overlay。
- 已有：三个 variant 怪物立绘（`variant_slaughter/oblivion/demise.png`，untracked）、`the_pass.png`/`the_pass_outline.png`（256×256）；还缺 `relic_atlas` 第 11 格、`the_pass.tres` / `the_pass_outline.tres`、`.import`、`ThePass.cs`、relic loc。
- 旧 Doormaker 快照自带 3 个 Power 图标 + atlas + tres、地图 boss 图标、run_history 图标、2 个 Affliction overlay + shader、4 张怪物大图 + 2 个 creature scene + encounter scene + 中英 loc —— 移植时一并搬（改成 Wizard 路径/前缀）。

### 7.8 本轮仍需确认的小问题

1. 答复第 5 条写「异变体：死亡」的"每次给予负面效果获得1力量"——死亡没有此条，**按「杀戮」的初始能力理解**对吗？
2. 「本回合锁血」的"本回合"边界：是到**下个玩家回合开始**（期间荆棘/冰墙等敌对回合内的伤害也封 0），还是像 HardenedShellPower 一样**每个 side turn 重置**？有锁血的那一下允许正常耗掉格挡吗（还是连格挡也不掉）？
3. 死亡一阶段 1 招 1「13 种状态牌各 1 张洗入玩家抽牌堆」是否也在新 13 张池（含 WIZARD-AMNESIA、不含 FRANTIC_ESCAPE）？「随机状态牌填满手牌」同池对吧？
4. 模仿的"累计获得"是否只算**正向实际到账**的力量/SpellPower 增量？临时力量/法术增益到期扣回不减少累计，对吧？`SpellPowerPower AllowNegative` 加不加（永久 -3 法术增益需要）？
5. 「Boss 奖励」具体是标准 Boss 房奖励（金币 + 药水判定 + 3 选 1 卡牌；本作 Boss 房本来就没有 Boss 遗物）吗？——原版最后一幕会抑制 Boss 奖励，所以 Doormaker 的奖励需要我们单独 patch 出来。
6. Doormaker 的显示名：本来门未开时标题叫「门扉」、开门后「门扉缔造者」；设计只写"显示名 □□□□□（已删除）"——是**怪物名+遭遇名+开门前后全部**都改成这个吗？
7. Y / 杀戮的「玩家给予负面效果」：被 Artifact 抵消的不算（不落地）；玩家自己给自己上减益算不算？（我们倾向只算给"死亡/杀戮"本体且实际落地的负面。）
8. 杀戮是否也只算**玩家**给的负面（用户说"玩家给予负面效果"这个事件）？——按用户口径理解为是。
