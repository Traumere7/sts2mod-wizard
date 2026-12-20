# ACT IV 配乐：原版规格考据 + 风格设计

> 范围：**原版配乐的结构/规格实测** + **给第 4 幕的 2 首新曲（普通战斗 / 最终 Boss）的风格设计**。
> 数据全部来自本地归档（`reference/archive/game-recovery/banks/desktop/*.bank`、`src/Core/Nodes/Audio/`、
> `src/gdscript/music_controller_proxy.gd`）+ 两段官方访谈（Clark Aboud）。
> 本文的"规格"部分是可查证的硬数据；"设计"部分是提案。

---

## 0. 一页摘要

| 维度 | 原版是什么 | 我们的建议 |
|---|---|---|
| 音频格式 | **FMOD Studio bank（RIFF → FSB5），Vorbis，48 000 Hz，2 声道** | 同 |
| 每幕配乐 | **每幕 2 个候选**，按 run seed 二选一（每局固定）；每个候选 = 一个 FMOD 事件 + 一个 bank | 第 4 幕做 **1 套**即可（或做 2 套：A/B） |
| "一首"是什么 | **不是一条循环**：是 **Combat / NonCombat / Unknown / Elite / Intro / Transit / Merchant / Boss…** 多段 + 转场拼出来的"事件" | 普通战斗曲 = Combat 段；Boss 曲 = 多段 |
| 幕曲长度 | 主循环 **3:52–4:43**；精英 **2:05–2:23**；商人 **1:52–1:57** | 主循环 2:00–2:40（可更短） |
| Boss 曲 | **每个 Boss 独立 `CustomBgm`**，多段/stems，**由 Boss 的招式驱动参数** | 做 `demise` 专属曲，3 阶段 |
| 参数 | 全局 `Progress` 0–9；Boss 自己的 `<boss>_progress`（1/2/3/5/10） | `Progress` 同款；`demise_progress` 1/2/5 |
| 官方设计原则 | Boss 曲 = **"更大声的幕主题"**：管弦乐部、和声、节奏、**重述幕主题**；音乐为玩法服务 | 两首共用 **一个 act 4 主 题动机** |

**推荐方向一句话**：
> **第 4 幕 = "一间太完美的候见厅"** —— 一支**准点得过头**的沙龙小乐队，优雅、空旷、少低频，
> 像旧磁带里放不完的电梯音乐；**偶尔少一拍、少一个音**（被删掉了）。
> **最终 Boss = 把这首圆舞曲拖进一场葬礼**：**凿击**当节拍、**管风琴**铺底、三阶段逐步失控。

---

## 1. 原版配乐规格（实测）

### 1.1 文件形态

| 项 | 值 |
|---|---|
| 容器 | FMOD Studio SoundBank `.bank`（RIFF 头） |
| 音频 | 内嵌 **FSB5** 样本库；**编码 = Vorbis**（mode 15） |
| 采样率 | **48 000 Hz** |
| 声道 | **2（立体声）** |
| 位置 | `res://banks/desktop/*.bank` |

```text
FSB5 头部实测（act3_a1.bank）：
  version=1  numSamples=87  mode=15(VORBIS)
  全部样本 frequency=48000  channels=2
```

### 1.2 bank 清单（实测）

| bank | 大小 | FSB5 样本数 | 总时长 | 属于 |
|---|---:|---:|---:|---|
| `act1_a1.bank` | 35.5 MB | 107 | 45.5 min | **Overgrowth** 曲目 A |
| `act1_a2.bank` | 34.9 MB | 103 | 44.5 min | **Overgrowth** 曲目 B |
| `act1_b1.bank` | 39.4 MB | 35 | 51.9 min | **Underdocks**（第 1 幕替代幕） |
| `act2_a1.bank` | 41.8 MB | 48 | 54.0 min | **Hive** 曲目 A |
| `act2_a2.bank` | 41.9 MB | 45 | 54.0 min | **Hive** 曲目 B |
| `act3_a1.bank` | 29.9 MB | 87 | 38.6 min | **Glory** 曲目 A |
| `act3_a2.bank` | 30.9 MB | 87 | 39.6 min | **Glory** 曲目 B |
| `ambience.bank` | 15.3 MB | 59 | — | 全部环境声层（树、风、水、虫鸣…） |
| `sfx.bank` | 42.5 MB | — | — | 全部音效（网页统计 1929 条，多为轮换变体） |
| `Master.bank` / `Master.strings.bank` / `temp_sfx.bank` | 2.1 MB / 31 KB / 1.8 MB | — | — | — |

> ⚠️ 本地归档里 **没有 `act1_b2.bank`** —— 但 `Underdocks.MusicBankPaths` 写了两项（`act1_b1` / `act1_b2`）。
> 可能是归档缺文件，或该 bank 未随版本发布。**不要照抄这个坑**。
>
> ⚠️ `AeonglassBoss.CustomBgm = event:/music/act3_boss_aeonglass`，但**在归档的任何一个 bank 里都找不到
> `aeon` 开头的样本** —— 它可能用了别的事件、或尚未实装。

### 1.3 事件与选择逻辑

**背景音乐**（`ActModel`）：

| 字段 | Overgrowth | Underdocks | Hive | Glory |
|---|---|---|---|---|
| `BgMusicOptions` | `act1_a1_v1` / `act1_a2_v2` | `act1_b1_v1` / `act1_b2_v1` | `act2_a1_v2` / `act2_a2_v2` | `act3_a1_v1` / `act3_a2_v1` |
| `MusicBankPaths` | `act1_a1.bank` / `act1_a2.bank` | `act1_b1.bank` / `act1_b2.bank` | `act2_a1.bank` / `act2_a2.bank` | `act3_a1.bank` / `act3_a2.bank` |
| `AmbientSfx` | `act1_ambience` | `act3_ambience` | `act2_ambience` | `act3_ambience` |
| `ChestOpenSfx` | `treasure_act1` | `treasure_act1` | `treasure_act2` | `treasure_act3` |

- **二选一**：`NRunMusicController.ResolveMusic` 用 `new Rng(seed, "bg_music").NextInt(0, 2)` 决定；
  **同一个 run seed 永远选同一首**；`UpdateMusic` 若选的跟当前相同则什么都不做（避免曲子从头重播）。
- **bank 一只一只装**：`load_act_bank(path, verifyEvent)` 先 `unload_act_banks()` 再装新的；`FmodServer.check_event_path` 验证。
- 事件路径统一 `event:/music/…`。

### 1.4 房间驱动的 `Progress` 参数（全局）

`NRunMusicController.GetTrack(roomType)` → 全局参数 **`Progress`**（整数 0–9）：

| 值 | 枚举 | 触发房间 |
|---:|---|---|
| 0 | Init | 幕开始 / 先古之民事件 / 默认 |
| 1 | Enemy | **普通战斗（Monster）** |
| 2 | Merchant | 商店 |
| 3 | Rest | 休息处 |
| 4 | Unknown | 事件（非先古） |
| 5 | Treasure | 宝箱 |
| 6 | Elite | 精英（**Boss 房间也走这里**，但有 `CustomBgm` 覆盖） |
| 7 | CombatEnd | 战斗房间但战斗结束 |
| 8 | Elite2 | 精英第二阶段（`TriggerEliteSecondPhase`） |
| 9 | MerchantEnd | 离开商店 / 地图可见时 |

> 实测 bank 里的样本名确实与此对应：`…_Combat_v2` / `…_NonCombat_v2` / `…_Unknown_v2` /
> `…_Elite_v2` / `…_Elite_Phase2_v2` / `…_Merchant_…` / `…_CombatEnd_v2` / `…_Intro_…` /
> `…_TransitElite_1…12` / `…_TransitIntro_…`。
> 另有 `…_Transit…` 转场段和 `…_Stinger`（胜利/败北约 11 s）。

### 1.5 一首"幕曲"到底包含什么（以 act1_a1 为例）

| 类别 | 样本名示例 | 长度 |
|---|---|---|
| **主循环 ×3 状态** | `STS2_Overgrowth_1-A_Combat_v2` / `_NonCombat_v2` / `_Unknown_v2` | **253.4 s**（各） |
| **开场** | `STS2_Overgrowth_1-A_Intro-A_v2` / `_Intro-B_v2` | 23.0 s（各） |
| **开场转场** | `…_TransitIntro-A_v2` / `…_TransitIntro-B_v2` | 8.9 / 7.7 s |
| **精英** | `…_Elite_v2` → `…_Elite_Phase2_v2` | 124.9 s / 66.1 s |
| **精英转场** | `STS2_Overgrowth_1-A_TransitElite_1…12_v1` | 3.8 s ×12 |
| **商人** | `STS2_Merchant_Act1_v2` + `STS2_Merchant_Map_v4` | 112.2 s / 113.8 s |
| **3 个 Boss 曲** | Vantom / CeremonialBeast / TheKin | 30–135 s 多段 |
| **Stinger** | `…Boss_Defeat_Stinger_v2` / `…CeremonialBeast_WinStinger_v2` | 11.1 / 11.6 s |

> **→ 一次 act 的"一首曲子"，其实是一个 40–54 分钟的、由 35–107 个样本拼起来的自适应"事件"**。

### 1.6 Boss 曲怎么工作（实测）

**每个 Boss 有自己的 `CustomBgm`**（`EncounterModel` 字段，12 个 Boss 全覆盖）：

| 幕 | Boss 事件名 |
|---|---|
| Overgrowth | `act1_boss_ceremonial_beast` / `act1_boss_the_kin` / `act1_boss_vantom` |
| Underdocks | `act1_b_boss_lagavulin_matriarch` / `act1_b_boss_soul_fysh` / `act1_b_boss_waterfall_giant` |
| Hive | `act2_boss_kaiser_crab` / `act2_boss_knowledge_demon` / `act2_boss_the_insatiable` |
| Glory | `act3_boss_aeonglass` / `act3_boss_queen` / `act3_boss_test_subject` |
| 其它 | `event_wongos`、`menu_update`、`byrdlett_evolution_music` |

**Boss 曲不是一条 loop，而是一组可切换/可叠加的段**。实测形态：

| Boss | 样本形态（长度） |
|---|---|
| Vantom | A2/A3/A4（33.9 / 67.4 / 64.9 s）+ b1–b4（33.9–71.3 s）+ A_End 和弦（5.9 s）+ 数十个 **按小节命名的 3.9 s transit**（`…_Transit_A3-A4_Bar12_v5`…） |
| CeremonialBeast | A1 / B1 / C1（75 / 75 / 79.8 s）+ **Ringing 叠层**（同长）+ AtoB / BtoC1–3 转场（4.8 s） |
| The Kin | `…_Kin_v2` 134.8 s + `…_Kin_Drums_v2` 134.8 s（**鼓组叠层**） |
| KaiserCrab | `phase1/phase2` × `left/centre/right` 各 182.5 s + 方向参数 |
| KnowledgeDemon | `CombatLayer` / `SubLayer` 各 158.6 s + 8 个 6.8 s transit（Ab/CD/Eb/F…） |
| The Insatiable | Layer1–5 各 138.4 s + GongTransit |
| SoulFysh | `full` 183.9 / `intangible` 182.9 / `beckon` 175.2 s（**状态层**） |
| WaterfallGiant | Layer1–6 各 150.2 s + KO 层 |
| Queen | Intro 25.9 + A1 125.7 + B1 129.6 + 大量 7.3–8.6 s transit（按小节） |
| TestSubject | A1 79.2 / B1 97.1 / C1 86.9 + 多种 3.7–16.4 s transit/Hold |

**Boss 代码会调用 `UpdateMusicParameter` 推参数**（示例）：

| 参数 | 调用者 | 值 |
|---|---|---|
| `vantom_progress` | Vantom | 1 / 2 / 3 / 5 |
| `queen_progress` | Queen（及 Doormaker 复用） | 1 / 2 / 5 |
| `aeonglass_progress` | Aeonglass | 1 / 5 |
| `knowledge_demon_progress` | KnowledgeDemon | 1 / 2 / 5 |
| `kaiser_crab_progress` + `kaiser_crab_direction` | KaiserCrab 的 Crusher/Rocket | 1 / 2 / 5；左/右 |
| `soulfysh_progress` + `beckon` | SoulFysh | 1 / 2 / 5；0/1 |
| `test_subject_progress` | TestSubject | 1 / 2 / 5 |
| `waterfall_giant_progress` | WaterfallGiant | 1 / 2 / 5 |
| `lagavulin_progress` | LagavulinMatriarch / AsleepPower | 1 / 5 |
| `the_kin_progress` | KinPriest | 1 / 5 |
| `the_insatiable`（TrackName） | TheInsatiable / SandpitPower | 10 / … |

**Ambience**：`ActModel.AmbientSfx` 是单独的 **`event:/sfx/ambience/actN_ambience`**；
每个遇敌可覆盖（`HasAmbientSfx`）；休息处有一个 **`Campfire`** 参数（0/1）；
`ambience.bank` 里是 **59 条分层**（树、风、水、虫、滴水…）。

### 1.7 官方怎么说（Clark Aboud，2025-02《Neowsletter》）

- **"音乐为辅、为玩法服务"** —— 他按 Boss 与环境的"感觉"来写。
- **Boss 曲 vs 幕曲**："最宽泛地说就是**紧张感和尺度**有所不同……这种提升体现在**管弦乐部、和声、节奏**，
  以及**把幕音乐里的主题用新的方式重新强调**。"
- **动态音乐**："《杀戮尖塔 1》的腐化之心，音乐一直有**符合 Boss 设计的心跳脉动**作为主题；
  在《2》里我打算更进一步——让音乐**随着局面变化而动态适应**。"

---

## 2. 风格设计：第 4 幕「密室」的两首曲子

### 2.1 第 4 幕的"声音人格"

> **不是恐怖片音效。是"优雅地不对劲"。**

| 关键词 | 把它翻译成音乐 |
|---|---|
| **秩序** | 节拍器般准；每一拍都齐；规整的 3/4、有礼的乐句 |
| **高级** | 小型室内乐团 / 沙龙乐队：**竖琴、弦乐四重奏、八音盒、钟琴、木管**；**克制、有礼貌** |
| **空** | **几乎不要低频**（对比第 2/3 幕的厚）——听上去"瘦"，像一间太大的空厅；**大混响** |
| **旧** | **磁带质感**：轻微 **wow & flutter**；旧唱片底噪；频谱偏窄 |
| **被删掉** | **少一拍 / 少一个音 / 提前切掉**；偶尔一段**空白**，只剩空间 |
| **诡异** | 弦乐**整体偏低下 ~15 音分**，而八音盒**音准完美**；底层一层**50 Hz 电流嗡鸣**（荧光灯） |
| **错误** | 偶尔一小段**静电噪点**（对应场景里那幅画的破口）——极短、极轻 |

### 2.2 普通战斗曲：**〈候见〉/ The Waiting Room**

| 项 | 设计 |
|---|---|
| 拍号 / 速度 | **3/4，♩ ≈ 96**（慢到"不像战斗"） |
| 调性 | **D 小调** |
| 时长 | **≈ 2:00–2:30**，可循环；如需 intro 再 +20 s |
| 配器 | **八音盒（主奏）**、钢琴、小提+中提+大提、竖琴、铃鼓、**极轻的底鼓** |
| **核心动机** | **4 小节圆舞曲主题**——圆滑、有礼、像"酒店大堂的音乐"（**这个动机就是第 4 幕的主题**）；**每一句的最后一个音提前收掉** |
| 诡异手法 | 每 8 小节**少一拍**；弦乐偏低 15 音分、八音盒绝对准；底层 50 Hz 嗡；偶尔一下静电噪点 |
| 力度 | 中低；**不要大爆**——"太体面了" |

**结构**（对齐原版 `Combat` 循环的写法）：

```
Intro 8 小节（弦乐铺底 → 八音盒点题）
A   16 小节（八音盒主题）
A'  16 小节（加弦乐 + 竖琴）
B   16 小节（低音下行 · 不安）
A'' 16 小节 → 回到 A 循环
```

> **可选**：按原版"每幕多状态"的习惯，再做两个更稀的变体——
> `NonCombat`（只有 Intro 的稀疏版）、`Unknown`（只留八音盒 + 电流声）。

**它跟战斗的关系**：这是一场**在候见厅里发生的战斗**——没有咆哮，只有太准时的舞曲。

### 2.3 最终 Boss 曲：**〈未完成〉/ Unfinished**

| 项 | 设计 |
|---|---|
| 调性 | **D 小调**（同幕曲）→ 结尾**不解决**（停在属和弦 / 缺最后一个和弦） |
| 速度 | **♩ 62 → 84 → 108**（三阶段） |
| 结构 | 3 段 + "回滚" 循环，对应 HP **888 → 592 → 296 → 0** |
| 配器 | 低音提琴 / 大提琴、**管风琴（或簧风琴）**、预制钢琴、**残破的八音盒**、定音鼓、大鼓、**石膏/石块凿击**采样、tremolo 弦乐、金属刮擦、**白噪/静电** |

**三阶段**

| 段 | HP | 音乐 |
|---|---|---|
| **一** | 888 → 592 | **极静**：低弦长音 + 管风琴 + **残破八音盒**把 act 4 的圆舞曲主题**放慢、走音**地弹出来；**节拍器/钟摆**滴答。像守灵。 |
| **二** | 592 → 296 | **凿击**进来当节拍（石膏被凿）；大提琴 ostinato；**铜管**（圆号/长号）重述主题；大鼓。速度 ↑。 |
| **三** | 296 → 0 | **失控**：弦乐 tremolo + 管风琴全开 + 定音鼓；主题被**一段段削掉**（每次少一个音）；底层噪点涨上来。 |

**"回滚" / "不死"**：每次「致命一击但 X 未归零」触发时——
**音乐骤然静两小节，只留一声长音**（或一段磁带倒带声），然后第三阶段再起。
**"终结"**：真的死时——一个**不解决的终止式**，缺最后一个和弦 → 留白 → 结束。

**联动参数**（照原版 `{boss}_progress` 的惯例）：

| 参数 | 值 | 何时 |
|---|---:|---|
| `demise_progress` | 1 | 进入第二阶段 |
| | 2 | 进入第三阶段 |
| | 5 | 死亡（可选） |
| `demise_X`（可选） | 0–20 | 控制"增生"叠层——加一轨 ticking / 人声 |
| `demise_Y`（可选） | 0 | 不做也可 |

> 照原版：Boss 的 `UpdateMusicParameter("demise_progress", …)` 在阶段切换时调用即可。

### 2.4 可选附加（不是必须）

| 素材 | 内容 |
|---|---|
| **胜利 Stinger** | ~11 s：一声**石膏落地粉碎** + 一条下行弦乐。 |
| **环境音层** | 4–6 层：**50 Hz 荧光灯嗡鸣**（主）+ 远处通风/流水 + 偶尔一声门响/座椅弹簧。对应原版 `ambience` 的分层法。 |
| **休息处** | 复用原版环境音，`Campfire` 参数让它"有火、但听得见火"；**文案说了"太安静了"**，所以火声可以稍微大一点反而更空。 |
| **商店** | 原版 Merchant 主题是"商人曲"——第 4 幕商店**建议继续用原版商人曲**（乱码的商店里放一首熟悉的曲子，比换新曲更好）。 |

---

## 3. 与原版"规矩"对照

| 项 | 原版 | 第 4 幕提案 |
|---|---|---|
| 编码 | FMOD bank / FSB5 / Vorbis / 48 kHz / 立体声 | 同 |
| 每幕候选数 | 2 | 1（可选 2：A/B 两个变体） |
| 幕主循环长度 | 3:52–4:43 | 2:00–2:30 |
| 精英 | 独立 `Elite` 段（+ Elite2） | 若只做一首，**精英/普通共用** |
| Boss | 每 Boss `CustomBgm` + 参数驱动多段 | `demise` 专属 + `demise_progress` |
| 主题关系 | Boss 曲重述幕主题 | 两首共用 **act 4 圆舞曲动机** |
| 转场/Stinger | 3.8–8.6 s 转场 × 若干；11 s stinger | 可选：2–3 个 transit + 1 个 stinger |

> **省事版**：只做 **2 首独立 loop**（一首战斗、一首 boss）也能成立；
> 只是少了原版"每局听到不同曲"和"Boss 各阶段变化"的味道。
> 若想贴近原版，优先补的是 **Boss 的分段/参数**，其次才是第二首候选。

---

## 4. 待确认

| # | 问题 |
|---|---|
| **Q1** | 做 1 首还是 2 首（A/B 候选）？ |
| **Q2** | Boss 曲要不要做 **三阶段分段 + `demise_progress`**？还是单曲 loop 到底？ |
| **Q3** | 普通战斗曲是否也用作**精英战**（原版精英有专属曲）？ |
| **Q4** | 主题动机的调性：**D 小调**（本文提案）还是别的？ |
| **Q5** | 是否需要环境音（荧光灯嗡 / 空厅底噪）？ |
| **Q6** | 门扉缔造者继续用 `event:/music/act3_boss_queen`（可行性文档已定）——确认即可。 |
| **Q7** | 是否要"第二首候选"（原版每幕 2 首）——若做，第二首建议是**同一动机的另一种配器**（如钢琴独奏版 / 弦乐版）。 |

---

## 5. 参考

- 官方访谈（作曲 Clark Aboud）：Neowsletter 2025-02 —
  <https://megacrit.com/news/2025-2-12-neowsletter-issue-7/> ·
  <https://steamcommunity.com/games/2868840/announcements/detail/578252332331958409?l=schinese>
- 第三方数据整理（自适应音乐 / 59 条环境音 / 1929 条 SFX）：
  <https://teemo.dev/game-design/slay-the-spire-2/systems/presentation-and-unused-content/>
- 本地实测：`reference/archive/game-recovery/banks/desktop/*.bank`（FSB5 解析）
- 本地代码：`src/Core/Nodes/Audio/NRunMusicController.cs`、`src/gdscript/music_controller_proxy.gd`、
  `MegaCrit.Sts2.Core.Models.Acts/*.cs`、`MegaCrit.Sts2.Core.Models.Encounters/*Boss.cs`
