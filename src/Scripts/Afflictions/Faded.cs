using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Wizard.Scripts.Afflictions;

/// <summary>
/// 褪色 / Faded —— 第四幕「异变体：遗忘」的专属 Affliction（BaseLib 无 CustomAfflictionModel，
/// 继承 AfflictionModel + ICustomModel，由 ModelDb 自动收集）。效果：**这张牌打出后消耗**。
/// 由 VariantOblivionPower 本回合临时附上，回合结束由它清除。
/// </summary>
public class Faded : AfflictionModel, ICustomModel
{
    public override bool HasExtraCardText => true;

    /// <summary>让 [gold]消耗[/gold] 引用原版消耗关键词的悬停解释。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    public override bool CanAfflictUnplayableCards => false;

    public override bool CanAfflictCardType(CardType cardType) =>
        cardType == CardType.Attack || cardType == CardType.Skill;

    public override bool CanAfflict(CardModel card) =>
        base.CanAfflict(card)
        && !card.Keywords.Contains(CardKeyword.Exhaust)
        && !card.ExhaustOnNextPlay;

    public override async Task OnPlay(PlayerChoiceContext choiceContext, Creature? target)
    {
        // 牌的效果/附魔已在前后结算完，此时牌还在 Play 堆；直接送进 Exhaust（causedByEthereal=false）。
        await CardCmd.Exhaust(choiceContext, Card);
    }
}
