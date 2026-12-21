using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Relics;
using WizardNightmare = Wizard.Scripts.Cards.Nightmare;

namespace Wizard.Scripts.Events;

/// <summary>
/// 第四幕前置事件 / TicketsMachine —— **占位名**（艺术图 `tickets_machine.png`）。
/// 不进原版随机事件池（IsAllowed 恒 false）；由 `Act4FlowPatches` 在 Act3
/// 第一个普通事件处经 `Hook.ModifyNextEvent` 强制替换进来。
///
/// 4 个选项（设计文档 §ACT IV 前置事件）：
///   1. 随机移除 5 张牌 → 获得通行证（需要可移除牌 > 5）
///   2. 失去 15 点最大生命 → 获得通行证（需要最大生命值 > 15）
///   3. 将 1 张梦魇加入牌组 → 获得通行证（需要持有遗物 尘封魔典/欧洛巴斯之触）
///   4. 离开 → 随机获得一件遗物
/// 多人时 IsShared=false（默认）→ 每人独立选择，不排除多人。
/// </summary>
public sealed class TicketsMachine : CustomEventModel
{
    private const string Key = "WIZARD-TICKETS_MACHINE";
    private const int RemoveCount = 5;
    private const int MaxHpCost = 15;

    /// <summary>事件图（用户放在 events/tickets_machine.png）。</summary>
    public override string? CustomInitialPortraitPath => "res://Wizard/images/events/tickets_machine.png";

    /// <summary>不在普通随机事件池里出现（靠 Hook.ModifyNextEvent 注入）。</summary>
    public override bool IsAllowed(IRunState runState) => false;

    // ── 选项构造 ──────────────────────────────────────────────────────────
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return
        [
            Option1(),
            Option2(),
            Option3(),
            Option4(),
        ];
    }

    private EventOption Option1()
    {
        bool unlocked = PileType.Deck.GetPile(Owner).Cards.Count(c => c.IsRemovable) > RemoveCount;
        return unlocked
            ? Option(ChooseOption1, T("OPT1"), D("OPT1"))
            : LockedOption("OPT1_LOCKED");
    }

    private EventOption Option2()
    {
        bool unlocked = Owner.Creature.MaxHp > MaxHpCost;
        return unlocked
            ? Option(ChooseOption2, T("OPT2"), D("OPT2"))
            : LockedOption("OPT2_LOCKED");
    }

    private EventOption Option3()
    {
        bool unlocked = Owner.Relics.Any(r => r is DustyTome or TouchOfOrobas);
        IHoverTip[] nightmareTips = HoverTipFactory.FromCardWithCardHoverTips<WizardNightmare>().ToArray();
        return unlocked
            ? Option(ChooseOption3, T("OPT3"), D("OPT3"), nightmareTips)
            : LockedOption("OPT3_LOCKED", "INITIAL", nightmareTips);
    }

    private EventOption Option4() => Option(ChooseOption4, T("OPT4"), D("OPT4"));

    // ── 选项效果 ──────────────────────────────────────────────────────────
    private async Task ChooseOption1()
    {
        List<CardModel> candidates = PileType.Deck.GetPile(Owner).Cards.Where(c => c.IsRemovable).ToList();
        List<CardModel> cards = PickWeightedRemovalCards(candidates, RemoveCount);
        if (cards.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(cards);
        }

        await RelicCmd.Obtain<ThePass>(Owner);
        SetEventFinished(Page("REMOVED"));
    }

    private async Task ChooseOption2()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, MaxHpCost, null);
        await RelicCmd.Obtain<ThePass>(Owner);
        SetEventFinished(Page("MAX_HP"));
    }

    private async Task ChooseOption3()
    {
        await CardPileCmd.AddCurseToDeck<WizardNightmare>(Owner);
        await RelicCmd.Obtain<ThePass>(Owner);
        SetEventFinished(Page("NIGHTMARE"));
    }

    /// <summary>
    /// design 2026-12-20/21：按稀有度分组加权抽取 5 张（稀有&amp;先古 3.5 / 罕见 3.5 / 普通 2 / 初始档 1）；
    /// 每个类别用「类别权重」不是逐张加权，某次类别空了就自动不进权重池。
    /// 其它特殊牌/诅咒/状态/任务等所有可移除稀有度与 Basic 一起归入 RemovalWeightClass 的同一个
    /// CardRarity.Basic 组 → GroupBy 后只有一个 1.0 的组（不是每种牌各 1.0）；总权重 3.5+3.5+2+1=10，
    /// 该组合计 / 权重池 = 1/10。5 次先在本地候选里依次抽，最后再一起从牌组删。
    /// </summary>
    private List<CardModel> PickWeightedRemovalCards(List<CardModel> candidates, int count)
    {
        List<CardModel> remaining = candidates.ToList();
        List<CardModel> picked = [];

        while (picked.Count < count && remaining.Count > 0)
        {
            var groups = remaining
                .GroupBy(c => RemovalWeightClass(c.Rarity))
                .Select(g => new { Weight = RemovalWeight(g.Key), Cards = g.ToList() })
                .Where(g => g.Weight > 0 && g.Cards.Count > 0)
                .ToList();
            double total = groups.Sum(g => g.Weight);
            if (total <= 0)
            {
                break;
            }

            double roll = Rng.NextDouble() * total;
            foreach (var group in groups)
            {
                roll -= group.Weight;
                if (roll < 0)
                {
                    CardModel pick = group.Cards[Rng.NextInt(group.Cards.Count)];
                    picked.Add(pick);
                    remaining.Remove(pick);
                    break;
                }
            }
        }

        return picked;
    }

    // Rare / Ancient 同组同权；其余按 design 的四档。
    private static CardRarity RemovalWeightClass(CardRarity rarity) => rarity switch
    {
        CardRarity.Rare or CardRarity.Ancient => CardRarity.Rare,
        CardRarity.Uncommon => CardRarity.Uncommon,
        CardRarity.Common => CardRarity.Common,
        _ => CardRarity.Basic,
    };

    private static double RemovalWeight(CardRarity weightClass) => weightClass switch
    {
        CardRarity.Rare => 3.5,
        CardRarity.Uncommon => 3.5,
        CardRarity.Common => 2.0,
        CardRarity.Basic => 1.0,
        _ => 1.0,
    };

    private async Task ChooseOption4()
    {
        // design 2026-12-20：遗物池 = 随机普通或罕见遗物（不给 Rare）；先随机挑一档 50/50，
        // 若该档可抽池已空（PullNextRelicFromFront 回退 Circlet）再试另一档。
        RelicRarity first = Rng.NextBool() ? RelicRarity.Common : RelicRarity.Uncommon;
        RelicRarity second = first == RelicRarity.Common ? RelicRarity.Uncommon : RelicRarity.Common;
        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, first);
        if (relic.Id == RelicFactory.FallbackRelic.Id)
        {
            relic = RelicFactory.PullNextRelicFromFront(Owner, second);
        }

        await RelicCmd.Obtain(relic.ToMutable(), Owner);
        SetEventFinished(Page("LEAVE"));
    }

    // ── LocString 助手 ────────────────────────────────────────────────────
    private static LocString T(string option) =>
        new("events", $"{Key}.pages.INITIAL.options.{option}.title");

    private static LocString D(string option) =>
        new("events", $"{Key}.pages.INITIAL.options.{option}.description");

    private static LocString Page(string page) =>
        new("events", $"{Key}.pages.{page}.description");
}
