using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Wizard.Scripts.Afflictions;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 遗忘的初始能力：玩家每打出6张牌（每回合 0–5 循环计数；每回合开始清零）→
/// 从该玩家手牌随机挑一张可被「褪色」的牌，本回合附上 Faded（打出后消耗）。
/// 回合结束时清除尚未打出的 Faded。
/// </summary>
public class VariantOblivionPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>多人：每位玩家各有一个独立计数实例（官方 OblivionPower 同款 InstancedPerApplier）。</summary>
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_oblivion_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_oblivion_power_big.png";

    /// <summary>每个客户只显示自己贡献的那一份「遗忘」计数（实例按 Applier=玩家区分）。</summary>
    protected override bool IsVisibleInternal => Applier == null || LocalContext.IsMe(Applier);

    /// <summary>【遗忘】悬停里关联【褪色】的完整解释（包含褪色 → 消耗 的关键词解释）。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        HoverTipFactory.FromAffliction<Faded>(1);

    private int _playedThisTurn;

    public override int DisplayAmount => _playedThisTurn;

    /// <summary>悬停文案 {Value} 用的 0 起实时计数（与图标 DisplayAmount 一致）。</summary>
    public int Value => _playedThisTurn;

    private const string ValueKey = "Value";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ValueKey, 0m),
    ];

    private void SyncValue()
    {
        DynamicVars[ValueKey].BaseValue = _playedThisTurn;
        InvokeDisplayAmountChanged();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SyncValue();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Applier != null && participants.Contains(Applier))
        {
            _playedThisTurn = 0;
            SyncValue();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Player? owner = cardPlay.Card.Owner;
        // 每名玩家独立计数：只有 Applier 自己打出的牌才推进这一份实例。
        if (owner == null || Applier == null || owner.Creature != Applier)
        {
            return;
        }

        _playedThisTurn = (_playedThisTurn + 1) % 6;
        SyncValue(); // 之前漏了这里：只刷新图标 DisplayAmount，{Value} DynamicVar 停在初始 0
        if (_playedThisTurn != 0)
        {
            return;
        }

        IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(owner).Cards;
        if (hand.Count == 0)
        {
            return;
        }

        IReadOnlyList<CardModel> targets =
            ModelDb.Affliction<Faded>().PickRandomTargets(owner.RunState.Rng, hand, 1);
        CardModel? picked = targets.FirstOrDefault();
        if (picked != null)
        {
            await CardCmd.Afflict<Faded>(picked, 1m);
        }
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Applier == null ||
            !participants.Contains(Applier) || Applier.Player is not { } player)
        {
            return Task.CompletedTask;
        }

        // 每个实例只清本次结束回合的 Applier 自己的褪色（普通多人回合 participants=全员；
        // 额外回合只有 PlayersTakingExtraTurn → 不误清没在结束回合的其他玩家）。
        foreach (CardModel card in player.PlayerCombatState.AllCards.ToList())
        {
            if (card.Affliction is Faded)
            {
                CardCmd.ClearAffliction(card);
            }
        }

        return Task.CompletedTask;
    }
}
