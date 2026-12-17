# ACT IV 工程实现路线规划

> 2026-12-18。依据：`docs/ACT4_FEASIBILITY.md` §7（第二轮，含用户口径回填）、v0.115.0 反编译、
> BaseLib 3.4.9、Doormaker 快照（workshop 3747565151）。
> 原则：**先做能走通全流程的「最小核心竖切」，再往里填内容**；每一步都可单独编译/自检/回滚。

---

## 0. 命名冻结（来自已给美术素材 / art prompt）

`art/act4_prompts.md` 明确写了 `VariantDemiseBoss`（入口 `WIZARD-VARIANT_DEMISE_BOSS`）与
`wizard-variant_demise_boss_icon.png` / `wizard-variant_demise_boss.png` 的路径；本文件按此冻结命名：

| 对象 | C# 类名 | ModelId（BaseLib 前缀） | 中文名 | 美术（现有） |
|---|---|---|---|---|
| 第 4 幕 | `BackroomAct`（自定义 Act 类；`CustomActModel` 子类） | `WIZARD-BACKROOM` | 密室（Backroom） | 暂复用现有背景；后续补 |
| Boss 遭遇（最终） | **`VariantDemiseBoss`** | **`WIZARD-VARIANT_DEMISE_BOSS`** | 异变体：死亡 | 地图：`src/Wizard/images/map/placeholder/wizard-variant_demise_boss_icon.png`（352×300）；顶栏/历史：`src/Wizard/images/ui/run_history/wizard-variant_demise_boss.png`（88×88） |
| 怪物（最终） | `VariantDemise` | `WIZARD-VARIANT_DEMISE` | 异变体：死亡 | `src/Wizard/images/monsters/variant_demise.png` |
| 怪物（精英） | `VariantSlaughter` | `WIZARD-VARIANT_SLAUGHTER` | 异变体：杀戮 | `src/Wizard/images/monsters/variant_slaughter.png` |
| 怪物（精英） | `VariantOblivion` | `WIZARD-VARIANT_OBLIVION` | 异变体：遗忘 | `src/Wizard/images/monsters/variant_oblivion.png` |
| 精英遭遇 | `VariantEliteEncounter`（暂名） | `WIZARD-VARIANT_ELITE_ENCOUNTER` | 一组小型异变体（占位名） | — |
| 遗物 | **`ThePass`** | **`WIZARD-THE_PASS`** | 通行证 | `src/Wizard/images/relics/the_pass.png`、`the_pass_outline.png`（256×256；图集/`.tres` 待补） |
| 前置事件 | `TicketsMachine`（由艺术图 `tickets_machine.png` 定名） | `WIZARD-TICKETS_MACHINE` | 售票机（占位） | `src/Wizard/images/events/tickets_machine.png` |
| 「褪色」 | `Faded`（Affliction） | `WIZARD-FADED` | 褪色 | overlay/占位待补 |
| Doormaker | `Doormaker` / `DoormakerBoss` / `HungerPower` / `ScrutinyPower` / `GraspPower` / `Devoured` / `Weighted`（沿用快照类名） | `WIZARD-DOORMAKER` 等 | 显示名统一 `□□□□□（已删除）` | 快照自带的 4 张怪物图、3 Power 图标、地图 boss 图标、run_history（**不用**）、2 个 Affliction overlay/shader、scene、loc |

**已做的资产落位（2026-12-18）**：

- `art/wizard-variant_demise_boss_icon.png` → `src/Wizard/images/map/placeholder/wizard-variant_demise_boss_icon.png`
- `art/wizard-variant_demise_boss.png` → `src/Wizard/images/ui/run_history/wizard-variant_demise_boss.png`
- 后者是 88×88 的「顶栏/运行历史」小徽记，**只有 VariantDemiseBoss 用**（用户明确：Doormaker 不上顶栏小图标）。
- 原素材没有 `_outline`，用 alpha 剪影生成了占位：
  `…_icon_outline.png`（352×300）、`…_outline.png`（88×88）。后续可替换真图。
- ⚠️ `BossNodePath` 要显式覆写为 `res://Wizard/images/map/placeholder/wizard-variant_demise_boss_icon`
  （0.115 `NBossMapPoint.Create` 会读 `BossNodePath + ".png"` 和 `+ "_outline.png"`）；
  顶栏用 `ImageHelper.GetRoomIconPath(..., ModelId)` → resume `…/ui/run_history/<entry.lower>.png`（就是上面 88×88 的名字）。
- `DoormakerBoss.BossNodePath` 要改到 `res://Wizard/images/map/placeholder/doormaker_boss_icon`（并配 `_outline.png`）。**不**拷它的 run_history 图标。

**其它内部命名（可改，但先占住不走回头路）**：

- 三只怪 buff：`VariantSlaughterPower`、`VariantOblivionPower`（6 张牌计数）、`VariantDemiseWardPower`（阈值/不死"),
  `VariantDemiseGrowthPower`（X 增生）、`VariantDemiseHatredPower`（Y 仇恨）、`VariantDemiseMimicPower`（模仿）。
- 「褪色」`Faded : AfflictionModel`；`VariantOblivionPower` 追加 status 牌时用真实卡 `Wizard.Scripts.Cards.Amnesia`。
- Act4 的 event/act 的 loc 用 `events.json` / `acts` 相应表；`WIZARD-...` 前缀。

---

## 1. 目标架构与文件落点

```
src/Scripts/
  Acts/BackroomAct.cs                    CustomActModel（Index=-1 隐藏幕；CustomCreateMap；AllAncients=空）
  Acts/BackroomMap.cs                    ActMap（5 节点线性图；BossMapPoint=Doormaker，SecondBossMapPoint=Demise）
  Relics/ThePass.cs                      ArcaneRelicModel，Event 稀有度，无效果
  Events/Act4PassEvent.cs                CustomEventModel（4 选项 + 锁定；随机移除 5 / LoseMaxHp / 加 Nightmare / 随机遗物）
  Monsters/VariantSlaughter.cs           + VariantSlaughterPower
  Monsters/VariantOblivion.cs            + VariantOblivionPower
  Monsters/VariantDemise.cs              + Ward/Growth/Hatred/Mimic 四 Power
  Monsters/Doormaker.cs                  （快照移植）
  Monsters/DoormakerBoss.cs              （Encounter，快照移植）
  Encounters/VariantEliteEncounter.cs    + VariantDemiseBoss.cs
  Afflictions/Faded.cs                   （褪色；引擎 ModelDb 自动注册；ICustomModel 前缀）
  Powers/…                               Doormaker 的 Hunger/Scrutiny/Grasp、三怪 Power
  Patches/Act4FlowPatches.cs             ModifyNextEvent 注入 / TheArchitect 分流 / EnterNextAct / 回血 / 胜利
  Patches/Act4UiPatches.cs               NRestSiteRoom 文案 / NMerchant* 乱码 / NTopBarBossIcon / NMapScreen 排版 / boss 奖励
  Utils/Act4StatusPool.cs                固定 13 张状态牌（含 WIZARD-AMNESIA，不含 FRANTIC_ESCAPE）
```

- 所有新模型走 BaseLib 自动注册入口（`CustomActModel` / `CustomEventModel` / `CustomMonsterModel` / `CustomEncounterModel` / `ArcaneRelicModel` + `[Pool(typeof(WizardRelicPool))]` / `CustomPowerModel` / `AfflictionModel`+`ICustomModel`）。
- 所有 Harmony 补丁集中在 `Patches/Act4*`，入口用现有 `Entry.Initialize` 的 Harmony 注册流程；每个补丁带明确 `if (is Backroom)` 守卫，**不能影响原版 1–3 幕**。
- 文案：zhs / eng 两套（`WIZARD-...`），zht/jpn 按团队边界不碰；占位先用中文/英文短文本，定稿后只改 loc。
- 美术：先用占位；`CustomPackedIconPath`/`CustomBigIconPath` 每 Power 必备（**所有 buff 都要占位图标**）。

---

## 2. 里程碑（先竖切，再填东西）

### M0 — 资产/命名/占位（本次已做一半）

- [x] 收下 `art/wizard-variant_demise_boss*.png` → 正确路径；生成 `_outline` 占位；命名冻结表（§0）。
- [ ] `ThePass` 进图集：`relic_atlas.png` 加第 11 格（当前 10 格 850×85 → 935×85）+ `relic_outline_atlas.png`；
  写 `relic_atlas.sprites/the_pass.tres` / `the_pass_outline.tres`；后续让 Godot import 生成 `.import`。
- [ ] 各新 Power 的占位图标（`src/Wizard/images/powers/*_power.png` + `_big.png`）与 `powers.json` 的 title/description。
- [ ] 事件立绘/背景（美术未提供，可先用现有图或占位）。
- [ ] Doormaker 资源从 `reference/archive/doormaker-mod/` 拷进 `res://Wizard/...`，路径/前缀/ID 重挂。

### M1 — 最小核心竖切（**第一个 sprint，先做这个**）

**目标**：从 Act3 拿到通行证开始，走完「事件 → 建筑师 → 进入密室 → 5 个节点 → 最终胜利」的**完整可玩链路**。
战斗内容全部先用「占位异变体」（低血、单招的哑巴怪）；UI 文案/乱码/美术之后填。**只求主链能通、能存档、无异常日志。**

实现顺序（3 个 PR-sized 小块）：

1. **M1-a 定义 + 事件 + 遗物**
   - `ThePass`：`ArcaneRelicModel`、`[Pool(typeof(WizardRelicPool))]`、`RelicRarity.Event`、无效果；loc + 先把头像指到 `the_pass.png`（图集补齐前可用临时覆盖）。
   - `TicketsMachine`：4 个选项 + 锁定（`EventOption.IsLocked == OnChosen==null`）：
     - 选项 1：可移除牌数 >5；`StableShuffle(Rng).Take(5)` → `CardPileCmd.RemoveFromDeck`；→ `RelicCmd.Obtain<ThePass>`；
     - 选项 2：`MaxHp > 15`；`CreatureCmd.LoseMaxHp(ctx, Owner.Creature, 15m, null)`；
     - 选项 3：`GetRelic<DustyTome>() != null || GetRelic<TouchOfOrobas>() != null`；`AddCurseToDeck<Wizard.Scripts.Cards.Nightmare>`；
     - 选项 4：**永不锁**；`RelicFactory.PullNextRelicFromFront(Owner, Rng).ToMutable()` → `RelicCmd.Obtain` → `SetEventFinished`。
     - 标题/描述/锁定文案 loc 键先放占位；注：**不**加单人 `IsAllowed`（多人也出现）；`IsShared` 保持默认 false。
   - 注入：Harmony postfix `Hook.ModifyNextEvent` → `CurrentActIndex==2 && !VisitedEventIds.Contains(Id) && __result is not WarHistorianRepy` 时返本事件。实机三例：无 LanternKey → 第一间；持 LanternKey → 第一间 WarHistorian，第二间本事件；读档后不重复。
   - **验收**：四选项锁定条件逐个验证（6 张里含 Eternal → 可移除 ≤5 要锁）；选项结束有「继续」；事件只出现一次；Act1/2 不出现；多人不报错。

2. **M1-b 隐藏第 4 幕 + 线性地图 + 占位遭遇**
   - `BackroomAct : CustomActModel`（`Index=-1`；`AllAncients => []`；`CustomCreateMap`；`CustomMapTop/Mid/BotBgPath` + `CustomRestSiteBackgroundPath` 先复用／指向有效 `res://`；`BaseNumberOfRooms` 合适值）。**不要 `CustomActModel(4)`**。
   - `BackroomMap : ActMap`：`StartingMapPoint → BossMapPoint(Doormaker占位) → (col,2) RestSite → (col,3) Shop → (col,4) Elite → SecondBossMapPoint(VariantDemiseBoss占位)`，全单线 `AddChildPoint`；`GetPoint(coord)` 已处理 Boss/SecondBoss/Starting；**两 Boss 不在 Grid**。
   - 房间队列手动 `SetRooms(...)`（不要调 `GenerateRooms`，避免 A10 双 Boss 逻辑覆盖）：正常遭遇 = 空（本幕没有随机普通战）；精英 = `VariantEliteEncounter` 占位；Boss = Doormaker 占位遭遇；SecondBoss = `VariantDemiseBoss` 占位遭遇；全是 `RoomType` 对应的。`act.SetBossEncounter(...)` / `SetSecondBossEncounter(...)`（`RoomType.Boss` 才允许；`AssertMutable`）。
   - 遭遇类先放 `VariantDemiseBoss` 占位怪物（HP 1、`SingleAttackIntent(1)` 固定 `MoveState`）——**名字/ID 已冻结**，后面只填内容；Doormaker 占位可用临时 `Act4PlaceholderBoss`。
   - **M1-c 流程 patch**（`Act4FlowPatches`）：
     - 入口（持证）。`TheArchitect` 最后选项是每玩家本地 `WinRun()`（`IsShared=false` + `LocalContext.IsMe` 判断）。Harmony prefix 它：若 `AllPlayersHavePass(runState)` → **不** `await WinRun`，调 `RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady()` 并 `return false`；否则原版。投票全 ready → `MoveToNextAct` → `EnterNextAct()`（所有人同步）。
     - `EnterNextAct`（用 Harmony 替换返回 Task 的前缀）：若 `State.Act is Backroom` → `await RunManager.Instance.WinRun(); return;`（Act4 Death 之后不再进建筑师）。
       若在 TheArchitect（`State.CurrentRoom.IsVictoryRoom`）且全员持证且 `State.Acts` 里没有 Backroom：**append**（查找现有 Backroom 模型 `ModelDb.Act<BackroomAct>().ToMutable()`，加 `SetBossEncounter`/`SetSecondBossEncounter`/`SetRooms`，幂等）→ `State.CurrentActIndex`/`EnterAct(3)`（会 SetActInternal→GenerateMap→BeforeActEntered…）。
     - 入幕回血：在进入 Act4 时（`EnterAct(3)` 之前/之后、每个玩家）`amount = MaxHp - CurrentHp; if (RunManager.Instance.HasAscension(AscensionLevel.WearyTraveler)) amount *= 0.8m; await CreatureCmd.Heal(p.Creature, amount, playAnim:false);`（同 `AncientEventModel.BeforeEventStarted`）。
     - 多人：`AllPlayersHavePass = runState.Players.All(p => p.GetRelic<ThePass>() != null)`。单人自然等价。
   - **M1 验收（dev console 给 `WIZARD-THE_PASS` / 用事件拿）**：
     - Act3 第一个事件 → 选代价拿通行证；第三层 Boss → 建筑师对话 → 点最后「继续」→ 进第 4 幕（有回血）；5 节点按顺序；两场 Boss（placeholder）→ 战后继续→ 胜利结算；**没有**再进建筑师；
     - 不持证：原版建筑师 → 胜利（原样）；
     - 入幕回血 A0=100% 失血 / A2=80%；中途存档→继续（Act4 存读档）不丢；`SavedActMap` 恢复 SecondBossPoint；
     - 用 `godot.log` 自检：22/22 补丁、无异常。
   - **M1 暂时接受的表现问题**（M5 修）：地图上两 Boss 点原生固定在顶部（顺序不对）；顶栏会因原生 double boss 显示两个图标；商店/休息处还是原版文案；Boss 奖励被抑制（还没开）。
   - **不在 M1**：三只怪的真实招式、Doormaker 移植、所有 UI 文案/乱码、事件立绘。

3. **M1 之后的并行/顺序**：

| 里程碑 | 内容 | 依赖 | 验收要点 |
|---|---|---|---|
| **M2 精英战（杀戮 + 遗忘）** | `VariantSlaughter`、`VariantOblivion`、`VariantEliteEncounter`、Power、`Faded`（自定义 Affliction POC）、`Act4StatusPool`（13 张自定义清单） | M1-b | 杀戮：AfterPowerAmountChanged（signed Debuff）、Burn landed、按"次" +1 力量；遗忘：每回合 0–5 计数、抽手牌随机牌附 Faded、OnPlay Exhaust、回合末清理、6 张清零；13 池全 13 张可生成；无递归/异常 |
| **M3 最终 Boss（死亡）** | `VariantDemiseBoss` 内容补齐；Ward（阈值/不死/锁血）、X、Y、Mimic 四 Power；三阶段状态机；全部意图 | M1-b（可与 M2 并行，建议先 M2 铺好状态牌池 & Burn 事件） | 阈值 lock 到 592/296；`<=` 边界；下回合切阶段；latch；X/Y/模仿口径；阶段 3 锁 1 血 + 改招 3；永久 -4 属性（先补 `SpellPowerPower.AllowNegative`）；13 状态池 |
| **M4 门扉缔造者移植** | 快照 1 遭遇 + 1 怪 + 3 Power + 2 Affliction + 资源（4 图/3 power icon/地图 icon/scene/shader/loc）；`AfterDeath` 补 `CardModel? source`；改命名空间/路径/`WIZARD-` 前缀/显示名 □□□□□（已删除）；不要 Glory patch/ModEntry | M1-b（独立，可任何时间做） | 开门前无限血/门名；DRAMATIC_OPEN→HUNGER→SCRUTINY→GRASP 循环；Hunger/Scrutiny/Grasp 生效；死亡不崩；不进 Act3 Boss 池；**顶栏无 Doormaker 小图标**（UI 见 M5） |
| **M5 UI / 展示 / 奖励** | `NRestSiteRoom._Ready` 文案（仅 Backroom Header = 「太安静了。这里什么人都没有。」）；`NMerchantDialogue.ShowRandom`→「.......」+ 消音；各 `NMerchantSlot.UpdateVisual` postfix 乱码价格（不碰真实 `Cost`）；`NCard.UpdateTitleLabel` 仅商店卡改显示；遗物/药水 tooltip；`NTopBarBossIcon`：Backroom 里 `ShouldOnlyShowSecondBossIcon` 常真（只显示 Death 的 88×88 图标，Doormaker 无顶栏图标）；`NMapScreen.SetMap` Backroom 后重排两 Boss 点坐标 & 路径；`RewardsSet.WithRewardsFromRoom` 给 Backroom 第一 Boss 放行（标准 Boss 房：金币+药水判定+3 选 1 卡；无 Boss 遗物）；Boss 图标路径（见 §0） | M1、M4 | 逐项 golden path + 截图；商家交易数值/扣款与真实 `EnoughGold` 未变；地图顺序正确；顶栏小图标只有 Death；第一 Boss 有奖励、第二 Boss 抑制 |
| **M6 回归 / 发布** | 单机 A0/A2/A8/A10、双人（全员持证/非全员 → 原版结局）、存读档、事件 LanternKey 分支、占位文案定稿/本地化、README/CONTEXT、版本/工坊 | M1–M5 | 全流程无异常；旧 1–3 幕/既有卡牌无回归；发版流程同既有 |

**推荐实际开工顺序**：`M1（必须先）→ M2 → M3 → M4 → M5 → M6`。M4 可在 M2/M3 期间穿插（独立）。
（若想更早看到第 4 幕：M1 的占位战斗足够让全流程被点出来；之后的 M2–M5 全是"填东西"。）

---

## 3. 关键技术决定（一次性定死，后面别反复）

1. **隐藏幕**：`CustomActModel` 的子类用 `Index=-1`；**绝不能**让 `ModelDb.ActsByIndex` 里有第 4 组（否则每局 4 幕）。运行时才 append 到 `RunState.Acts`；追加幂等；`EnterAct(3)` 前先准备 RoomSet/Encounters；存档里靠 `Act Id` 恢复（`ActModel.FromSave`）。
2. **双 Boss 原生通道**：`BossMapPoint`=Doormaker（`BossEncounter`）；`SecondBossMapPoint`=VariantDemiseBoss（`SecondBossEncounter`）。不要自定义 second-boss 的 hero 流程；`CombatManager.WinTime`/`NRewardsScreen`/`NTopBarBossIcon` 都靠它。不要调 `GenerateRooms`（A10 会覆盖第二 Boss）。
3. **准入门**：`TheArchitect` 最后选项 → `ActChangeSynchronizer.SetLocalPlayerReady()`（不能 await 切幕，避免 `EventRoom.Exit → AwaitPendingOptionTasks` 自锁）；`EnterNextAct` 再分派（持证 → append Act4；Backroom → WinRun）。全员持证 (也包括单人)；无证 → 原版。
4. **回血**：照 `AncientEventModel.BeforeEventStarted` 的公式给每玩家：`max-cur`，A2 ×0.8。放在进入 Act4 那一刻（`EnterAct` 流程内，不是 `AfterActEntered` 里瞎找）。
5. **事件注入**：Harmony postfix `Hook.ModifyNextEvent`（不 postfix `PullNextEvent`，避免 VisitedEventIds 要重记）。条件 `CurrentActIndex==2 && 未访问 && __result is not WarHistorianRepy`。**不**加单人 filter；`IsShared=false`。
6. **锁血**：`HardenedShellPower` 同构造（`ModifyHpLostBeforeOstyLate`）；动态 `Math.Min(amount, CurrentHp - 阈值)`；`AfterDamageReceived`/`AfterCurrentHpChanged` 读血量后 latch 阶段/设锁；**modifier 纯函数**（预览会多次调）；`BeforeSideTurnStart` 重置"本回合锁"（用户：每个 side turn 重置）；**「不死」`X>0` 的 HP 锁 1 不随 side turn 重置**，只要 X>0 持续；阶段 latch 只进不退。
7. **计数 Power**：显示值放在 `Amount`（0 起点用 Amount=值+1 + `DisplayAmount => Amount-1`；Apply 0 是 no-op）；别依赖 `internal Data`（clone/快照重置）。X/Y 等有 display change 记得 `InvokeDisplayAmountChanged`。
8. **Y/杀戮口径**：`AfterPowerAmountChanged`（After，Artifact 不落地不发）里，只在 `power.Owner == 怪 && applier 是玩家` 时；按 signed `power.GetTypeForAmount(amount)==Debuff`（别漏减力量/负属性）；`BurnPower` 走 `WizardEvents.BurnApplied` landed。Y 一次 `Apply(n)` → Y += n → 造成一次新 Y 的 `Move|Unpowered`（dealer null）伤害。杀戮同事件 → 力量 +1。
9. **X 口径**：`AfterCardGeneratedForCombat(card, creator)` 且 `creator != null && creator.Creature.Side == CombatSide.Player`（怪塞的不算；`creator` 为怪/空均不计）；`AfterCardExhausted` 统计玩家牌（`causedByEthereal` 也算）累计每 2 → X-1；上限 20；X=0 停。`Transform` 的 creator 是 owner 玩家，应计。**自己招式生成的状态牌传 `creator:null`**。
10. **模仿**：`AfterPowerAmountChanged` 监听玩家 `StrengthPower` / `SpellPowerPower` 的正向增量（不监听 Temporary*，避免双计）；整场累计、共享一个池、≥2 → 怪 +1 力量，池 -2；只记正不记负、临时到期不扣回。若要 `SpellPowerPower.AllowNegative` 先补（永久 -3 法术增益需要）。
11. **13 状态池**：`Act4StatusPool` 固定 `BECKON, BURN, DAZED, DEBRIS, INFECTION, SADNESS, SLIMED, SOOT, TOXIC, VOID, WITHER, WOUND, WIZARD-AMNESIA`；不读运行时 `StatusCardPool.AllCards`（会多 FRANTIC_ESCAPE/其它）。随机状态牌填手牌也用此池；需要时用 `CombatState.CreateCard`（原始 `CanBeGeneratedInCombat=false` 也能造）。
12. **Faded**：`AfflictionModel` 子类 + `ICustomModel` 前缀 Id；`OnPlay` 尝试 `CardCmd.Exhaust`（POC 先验证 playing card 的 Exhaust；不行就回退 `AfterCardPlayed` 由 OblivionPower 检查 `cardPlay.Card.Affliction is Faded` 再耗尽）；`AfterSideTurnEnd`/玩家回合结束清除本回合的 Faded（`CardCmd.ClearAffliction`）；需 `CardModel.Affliction is Faded` 判；`CanAfflict` 过滤不可打/已有/Exhaust 牌；多段 POC 通过再接入。**所有新 buff 要占位 icon**。

---

## 4. M1（最小核心）具体任务清单（此刻就能开始做）

**M1-a（数据/事件/遗物）**
1. `src/Scripts/Relics/ThePass.cs`；loc zhs/eng `relics.json` 键 `WIZARD-THE_PASS.title/.description`（占位）；资源用 `the_pass.png`（图集暂后补可用 `CustomPackedIconPath` 兜底要查）。
2. `src/Scripts/Events/Act4PassEvent.cs`；loc `events.json`（`WIZARD-ACT4_PASS_EVENT...` 占位 title/desc、四选项标题/结果/三锁定文案）。
3. `src/Scripts/Patches/Act4FlowPatches.cs` 的 `ModifyNextEvent` postfix（可单独先做）。
4. 单测（dev console 或手动）：4 选项、锁定、重复不出。

**M1-b（Act4 幕/地图/遭遇）**
5. `BackroomAct`（Index -1、空 Ancients、自定义 map、3 个背景路径先复用）；`BackroomMap`（5 节点连线；Doormaker/Death 端点）。
6. 占位 `VariantDemiseBoss` encounter + 占位 `VariantDemise` 怪物；占位 Doormaker encounter（临时 `Act4PlaceholderBoss`）；`VariantEliteEncounter` 占位。
7. `SetRooms`/`SetBossEncounter`/`SetSecondBossEncounter`。
8. 添加 `WizardRelicPool` 能否容纳 ThePass（`[Pool]` 已有池即可）。

**M1-c（流程 patch）**
9. `TheArchitect.WinRun` prefix：全员持证 → setLocalPlayerReady + return false（不 await）。
10. `EnterNextAct` 前缀：Backroom → WinRun；VictoryRoom + 全员持证 + 无 Backroom → 组装 `BackroomAct`、append、`EnterAct(3)`（内部调 heal）。
11. Heal helper；设 `HasAscension(WearyTraveler)`；每玩家。
12. **验收脚本**（dev 命令/手工步骤）见 §2 M1。
13. `godot.log` 22/22、无 Exception；`dotnet build` 0 error。

---

## 5. 依赖/风险登记（开工前认领）

| 风险 | 影响 | 缓解 |
|---|---|---|
| Harmony patch 私有 async 方法（`TheArchitect.WinRun`、`RunManager.EnterNextAct`）签名随游戏更新 | 高 | 集中在 `Act4FlowPatches`；每版反编译 diff；启动自检；失败日志显式；核心流程用可回退的 prefix |
| `RunState.Acts` 追加 / 存档 / 读档 | 中 | append 幂等；自定义 Act 的 `Id` 永久稳定；读档恢复 `SecondBossPoint`（`SavedActMap` 已支持）；读档测试每个节点 |
| A10 原版 DoubleBoss 在 `GenerateRooms` 会再塞第二 Boss | 中 | 不调用该幕 `GenerateRooms`；手动 `SetRooms`/SetSecondBoss；全难度测试 |
| 地图/顶栏 UI 是 vanilla double boss 的布局（固定最顶 / 两个图标） | 中 | M5 补 UI patch（`NMapScreen.SetMap` postfix 重排；`NTopBarBossIcon.ShouldOnlyShowSecondBossIcon` 常 true）；M1 暂可接受 |
| 最后幕 Boss 奖励被 `RewardsSet` 抑制 | 中 | M5 对 Backroom 第一 Boss 放开；第二 Boss 继续抑制；金币/药水/卡生成和 `ModifyRewards` hook 保持 |
| 褪色卡在 `OnPlay` 里 Exhaust 与牌堆流转冲突 | 中 | POC 先试 `CardCmd.Exhaust`；不行 fallback 在 `AfterCardPlayed`/`AfterCardPlayedLate` 用 `cardPlay.Card.Affliction is Faded` 处理；再不行 `ExhaustOnNextPlay`（无显示）兜底 |
| 计数/加成的递归触发（Y→伤害→受击效果→给负面→Y…） | 中 | `_resolving` 闩/队列；固定伤害用 Unpowered 断掉荆棘链；跳过内部 Power |
| 多人同步（投票/全员持证/事件各人选） | 高 | 研究里给的 `SetLocalPlayerReady`→`EnterNextAct` 同步路径；没有双人环境就在最后做冒烟；所有判断基于共享 `RunState.Players` |
| Doormaker 快照是第三方 v0.103 还原，非官方原始代码 | 中 | 按用户给的快照为唯一来源；记录 hash；重命名/路径；先跑旧机制对文；只做机制移植不做增删 |
| 大量占位图标/新美术（buff 图标全要） | 低 | M0 占位清单；`CustomPackedIconPath`/`CustomBigIconPath`；缺的用纯色方块/复用现有图标先顶 |
| 存档里 Act4 的 `Id` 在卸载 mod 后无法解析 | 低 | 已知（所有 mod 内容同理）；不在本阶段处理 |

---

## 6. 下一步

- 本轮：**只**完成了 §0 的素材落位（+ outline 占位）与本规划；**未**开始写 M1 的代码。
- 只要你点头，就按 §4 的 **M1-a → M1-b → M1-c** 顺序开工；M1 的产物是可进入、可通、可读档的 Backroom 骨架（占位战斗），之后 M2/M3/M4/M5 往里填。
