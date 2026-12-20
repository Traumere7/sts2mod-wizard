# 进度

## zht（繁體中文）

| 文件 | 状态 | 备注 |
|---|---|---|
| characters.json | ✅ 完成 | 15 条 |
| powers.json | ✅ 完成 | 150 条；50 个能力 |
| cards.json | ✅ 完成 | 205 条；98 张卡 + 临时附魔术语 |
| card_keywords.json | ✅ 完成 | 2 条；1 个关键词 |
| enchantments.json | ✅ 完成 | 4 条；2 个附魔 |
| card_selection.json | ✅ 完成 | 2 条 |
| static_hover_tips.json | ✅ 完成 | 2 条；嬗变机制 |
| relics.json | ✅ 完成 | 33 条；11 个遗物 |
| potions.json | ✅ 完成 | 7 条 |
| monsters.json | ✅ 完成 | 36 条；8 个怪物 |
| encounters.json | ✅ 完成 | 7 条 |
| events.json | ✅ 完成 | 74 条；5 个事件 |
| ancients.json | ✅ 完成 | 96 条；9 位先古 |
| settings_ui.json | ✅ 完成 | 2 条 |
| acts.json | ✅ 完成 | 2 条；1 幕 |
| afflictions.json | ✅ 完成 | 8 条；3 个苦难 |

## jpn（日本語）

| 文件 | 状态 | 备注 |
|---|---|---|
| characters.json | ✅ 完成 | 15 条 |
| powers.json | ✅ 完成 | 150 条；50 个能力 |
| cards.json | ✅ 完成 | 205 条；98 张卡 + 临时附魔术语 |
| card_keywords.json | ✅ 完成 | 2 条；1 个关键词 |
| enchantments.json | ✅ 完成 | 4 条；2 个附魔 |
| card_selection.json | ✅ 完成 | 2 条 |
| static_hover_tips.json | ✅ 完成 | 2 条；嬗变机制 |
| relics.json | ✅ 完成 | 33 条；11 个遗物 |
| potions.json | ✅ 完成 | 7 条 |
| monsters.json | ✅ 完成 | 36 条；8 个怪物 |
| encounters.json | ✅ 完成 | 7 条 |
| events.json | ✅ 完成 | 74 条；5 个事件 |
| ancients.json | ✅ 完成 | 96 条；9 位先古 |
| settings_ui.json | ✅ 完成 | 2 条 |
| acts.json | ✅ 完成 | 2 条；1 幕 |
| afflictions.json | ✅ 完成 | 8 条；3 个苦难 |

## 待办

- [x] zht key 数量、标签总数、术语与空格人工核对
- [x] jpn key 数量、标签总数、术语与空格人工核对
- [x] Aether 版本新增 8 卡 + 2 能力已补 zht/jpn
- [x] Cauda Pavonis 版本新增 4 卡 + 3 能力已补 zht/jpn
- [x] Eternal Echo / Mercury 版本新增 2 卡 + 1 能力已补 zht/jpn
- [x] Temperance / Magus Robe 版本新增 2 卡 + 2 能力已补 zht/jpn
- [x] Unknown Sea / Nightmare / Aqua Heart / Immortal 已补 zht/jpn（含 card_keywords、enchantments 新文件）
- [x] Transmute（嬗變 / 変成）机制及 Animism / Quickening / Transmogrify 已同步
- [x] Electric Arc / Flicker / Kindling / White Night / Wildfire 及 Kindling 能力已补；Skyfire Rampage 改为触发 2 次
- [x] Calcination / Fireworks / Light the Lamp / Spark / Undying 及 Undying 能力已补；Displacement 改为移除一半格挡
- [x] Magic Blade 与 Temporary Enchantment 术语已补；Bookmark / Mercury 描述已同步
- [x] Apathy / Imprison 及 Apathy 能力已补；Inspiration / Reprise 描述已更新
- [x] Maelstrom（狂瀾 / 大渦）已补
- [x] Railgun / Take It All 已补
- [x] Act 4（Doormaker / 异变体：死亡·遗忘·杀戮 / Checkpoint 等）全部新文案已补；新增 acts、afflictions 文件
- [ ] zht / jpn 全量自动 JSON 解析 / 标签逐 key diff（建议在 CI 或本地脚本跑）
- [ ] zht / jpn 术语一致性抽查
- [ ] 确认 `Burn` 能力改名「焚燒」后的文本一致性（zht）
- [ ] 复核 jpn 命名（尤其 `見張り火`、`着火`、`大寒波`、`ダブルリコシェ`）

## 本轮关键决定

- Spell Power = 魔法威力（zht/jpn）。
- Burn 能力 zht = 焚燒（避让原版 INFLAME「燃燒」）；Burn 状态牌 zht = 灼傷。
- zht Rules Horror = 規則怪談；jpn = ルール・ホラー。
- zht 卡名整体重写，未照搬 zhs。
- jpn 命名修正：Myth → **迷妄**（不译「神話」）；Omniscient Form → **全知化**（原版 FORM 系均译「〜化」）；Clear World → **氷結世界**、Purify Sin → **祓罪**（避免两张都带「浄化」）。
- `eng` 已修 Doubt/DEFY 两处标签（见 `ENG_FIXES.md`）。
- Aether 版本新增 8 卡 + 2 能力：zht/jpn 已按 zhs 对齐；`Aether` zht = 乙太，jpn = エーテル。
- Aether 相关高亮统一为 `[gold]`（eng/zhs/zht/jpn）；不再用 `[blue]` 修饰 Aether / 以太 / 乙太 / エーテル。
- 新内容 eng 标签对齐：`SPEED_READ` 补 `[gold]Hand[/gold]`；`THE_FOURTH_ELEMENT` 补 `[gold]Aether Arrow[/gold]`（见 `ENG_FIXES.md`）。
- `MANA_BURST` 新文案已同步 zht/jpn（Aether 伤害改为按魔法威力结算，并加 `InCombat` 预览）；Aether 仍用 `[gold]`。
- Cauda Pavonis 版本新增：`Cauda Pavonis`、`Great Library`、`Quickening`、`Random debuff` 四卡，以及 `Cauda Pavonis` / `Cauda Pavonis+` / `Great Library` 三能力；zht/jpn 已补。
- Eternal Echo / Mercury 版本新增：`Eternal Echo`、`Mercury` 两卡，以及 `Mercury` 能力；zht/jpn 已补。Swift 采用原版附魔译名：zht **迅捷** / jpn **迅速**。
- `zhs` 的 `MERCURY_POWER.description` 补上 `[blue]{Swift}[/blue]` 标签，与 eng 的标签数对齐。
- Temperance / Magus Robe 版本新增：`Temperance`、`Magus Robe` 两卡，以及对应两个能力；zht/jpn 已补。`Magus Robe` zht = 偉大法袍，jpn = マグス・ローブ。
- `eng` 的 `MAGUS_ROBE` 卡面与 `MAGUS_ROBE_POWER` 描述/smart 补上 `[gold]debuff[/gold]`，与 zhs 的两处 gold 标签对齐。
- Unknown Sea：zht **未知海洋** / jpn **未知の海**；新增 8 条事件文本。
- Nightmare：zht **夢魘** / jpn **悪夢**；按用户指定保留，与原版 Silent 的 NIGHTMARE 同名（见 `GLOSSARY.md` 冲突表）。
- Aqua Heart：zht **水藍之心** / jpn **アクアハート**。
- 新文件：`card_keywords.json`（Obliterate zht 即毀 / jpn 抹消）、`enchantments.json`（Immortal 不朽；Reprise zht 復奏 / jpn リプリーズ）。
- Transmute：zht **嬗變** / jpn **変成**；新增 `card_selection.json`、`static_hover_tips.json`，并更新 `Animism`、`Quickening`、`Transmogrify`。
- `Quickening` 的 `selectionScreenPrompt` 在 eng/zhs 仍写 Transform，已改为 Transmute / 嬗变；zht/jpn 同步为嬗變 / 変成。
- `Magus Robe` 卡面改为 `{MagusRobePower:diff()}` 变量；zht/jpn 已补占位符。
- `Magnum Opus`（杰作）：当前 eng/zhs 效果文本与 zht/jpn 一致，未发现可见文本 diff；本次未改其文案。
- 新增 5 卡：Electric Arc（電弧）、Flicker（靈光 / 明滅）、Kindling（薪柴 / 焚き付け）、White Night（白夜）、Wildfire（流火 / 野火）；新增 `KINDLING_POWER`（薪柴 / 焚き付け）。
- `SKYFIRE_RAMPAGE`（天火浩蕩 / 天火暴走）：立刻触发 1 次 → **2 次**，zht/jpn 已同步。
- 新增 5 卡：Calcination（煅燒 / 煆焼）、Fireworks（煙花 / 花火）、Light the Lamp（點燈 / 点灯）、Spark（火花）、Undying（不滅）；新增 `UNDYING_POWER`（不滅）。
- `DISPLACEMENT`（置換）：移除所有格擋 → **移除一半格擋**，zht/jpn 已同步。
- 新增 `Magic Blade`（魔刃 / 魔刃）；新增术语 `Temporary Enchantment`（zht 臨時附魔 / jpn 一時エンチャント）。
- `BOOKMARK`（書籤）：改为给予「臨時附魔：穩定 / 一時エンチャント：安定性」，不再给予保留；eng/zhs 的选择提示也一并从 Retain 修正。
- `MERCURY`（水銀）：卡面改为「臨時附魔：迅捷 / 一時エンチャント：迅速」。
- 新增 `Apathy`（無動於衷 / 無関心）与 `Imprison`（禁錮 / 監禁）；新增 `APATHY_POWER`（無動於衷 / 無関心）。
- `INSPIRATION`（啟示 / ひらめき）：不再直接给能量，改为选中的牌在打出前耗能 -1。
- `REPRISE`（復奏 / リプリーズ）：追加「耗能增加 {CostPenalty}」。
- 新增 `Maelstrom`（狂瀾 / 大渦）：依序造成火焰、雷電、寒冰伤害；所有敌人的每种弱化效果使耗能 -2。
- 新增 `Railgun`（超電磁炮 / レールガン）与 `Take It All`（傾囊 / 全部持っていけ）；`Imprison` jpn 定为 **監禁**。
- jpn 用词回调：`Imprison` 禁錮 → **監禁**；`Railgun` 超電磁砲 → **レールガン**；`Take It All` 傾囊 → **全部持っていけ**，避免中文式硬译。
- `DETERMINATION`（決心 / 決意）：灼伤牌改为加入**弃牌堆**，zht/jpn 已同步。
- Act 4 新增：`acts.json`（Backroom 密室）、`afflictions.json`（Devoured 吞噬 / Faded 褪色 / Weighted 沉重）；jpn 取 **捕食 / 色褪せ / 重荷**。
- Act 4 角色/敌人：Doormaker → 門扉締造者 / **扉の造り手**；Variant: Demise / Oblivion / Slaughter → **異変体：終焉 / 忘却 / 殺戮**。
- Act 4 能力：Grasp / Hunger / Scrutiny → **把持 / 飢餓 / 精査**；Proliferation / Hatred / Unbreakable → **増殖 / 憎悪 / 不壊**；jpn `Undying`（变体能力）用 **不死**，与卡牌/能力「不滅」区分。
- Act 4 事件/遗物：`TICKETS_MACHINE` → **轉折點 / 転換点**；`THE_PASS` → **通行證 / 通行証**。
