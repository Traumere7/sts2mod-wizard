# eng 格式修正记录

> 规则：只修格式/标签/占位符错误，不擅自改英文措辞。
> 依据：`zhs` 为人工审核版本；`eng` 未经审核。发现冲突时先对照 `zhs` 与原版同类文本，再决定是否修 `eng`。

## 2026-11-04

### 1. `WIZARD-VOLCANO_SAGE.pages.INITIAL.options.DEBATE.description`

- 原：`Add [blue]1[/blue] [gold]Doubt[/gold] to your [gold]deck[/gold].`
- 改：`Add [blue]1[/blue] [red]Doubt[/red] to your [gold]deck[/gold].`
- 理由：塞诅咒语境用 `[red]`；`zhs` 已用 `[red]疑虑[/red]`；原版 `TRIAL` 事件塞诅咒同样用 `[red]`。

### 2. `WIZARD-VOLCANO_SAGE.pages.DEFY.description`

- 原：`... you [red]do not fear[/red] the fight.`
- 改：`... you [gold]do not fear[/gold] the fight.`
- 理由：`zhs` 用 `[gold]无惧[/gold]`；`[red]` 留给“何人/危险/代价”等负面语义，正面意志用 `[gold]`。

## 2026-11-08（Aether 新内容）

### 3. `WIZARD-SPEED_READ.description`

- 原：`Draw 1 card.\nIf you have a [gold]Retain[/gold] card, gain {energyPrefix:energyIcons(1)}.`
- 改：`Draw 1 card.\nIf you have a [gold]Retain[/gold] card in your [gold]Hand[/gold], gain {energyPrefix:energyIcons(1)}.`
- 理由：`zhs` 已高亮 `[gold]手牌[/gold]`，eng 缺一个标签；补上以保持三语标签订数一致（原句措辞不变）。

### 4. `WIZARD-THE_FOURTH_ELEMENT.description`

- 原：`At the start of your turn, add an Aether Arrow into your [gold]Hand[/gold].`
- 改：`At the start of your turn, add an [gold]Aether Arrow[/gold] into your [gold]Hand[/gold].`
- 理由：`zhs` 已高亮 `[gold]以太箭[/gold]`；eng 只高亮了 Hand，补上卡名标签。

### 5. `WIZARD-MANA_BURST.description`（新文案）

- 新文案：`Deal [blue]Aether damage[/blue] to ALL enemies equal to your [purple]Spell Power[/purple]...`
- 改：`[blue]Aether damage[/blue]` → `[gold]Aether damage[/gold]`
- 理由：沿用 2026-11-08 的 Aether 高亮规则；新文案重新引入了 `[blue]`，eng/zhs 一并改回 `[gold]`，zht/jpn 直接使用 `[gold]`。

### 6. `WIZARD-MAGUS_ROBE.description` / `WIZARD-MAGUS_ROBE_POWER`

- 原：`Whenever you apply a debuff to an enemy...`
- 改：`Whenever you apply a [gold]debuff[/gold] to an enemy...`
- 范围：卡面 description、能力 description、能力 smartDescription。
- 理由：`zhs` 用两处 `[gold]`（负面效果 + 格挡）；eng 只高亮了 Block，补上 debuff 标签以对齐。

### 7. `WIZARD-BOOKMARK.selectionScreenPrompt`

- 原：`Choose {Amount} ... to give [gold]Retain[/gold].`
- 改：`Choose {Amount} ... to give a [gold]Temporary Enchantment[/gold].`
- 理由：Bookmark 的效果已从「保留」改为「临时附魔：稳定」；eng/zhs 的提示同步更新。

## 待观察（暂不改）

- `WIZARD-AMNESIA.description`：`eng` 保留 `{AmnesiaPower:diff()}`，`zhs` 省略。两者语义都通；暂不改 `eng`，zht 保留变量。
- `WIZARD-EPIPHANY.description`：`eng` 的 `[gold]Hand[/gold]` 比 `zhs` 多一处。zht 对齐 `eng`；若后续确认 `zhs` 的“少一处高亮”是审核意图，可再统一。
