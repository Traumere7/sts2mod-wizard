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

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_oblivion_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_oblivion_power_big.png";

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
        if (side == CombatSide.Player)
        {
            _playedThisTurn = 0;
            SyncValue();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Player? owner = cardPlay.Card.Owner;
        if (owner == null || owner.Creature.Side != CombatSide.Player)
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
        if (side != CombatSide.Player || Owner.CombatState == null)
        {
            return Task.CompletedTask;
        }

        foreach (Player player in Owner.CombatState.Players)
        {
            foreach (CardModel card in player.PlayerCombatState.AllCards.ToList())
            {
                if (card.Affliction is Faded)
                {
                    CardCmd.ClearAffliction(card);
                }
            }
        }

        return Task.CompletedTask;
    }
}
