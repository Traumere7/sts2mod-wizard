using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 无动于衷 / Apathy：**你的攻击牌耗能增加 1 费**，持续 n 回合（n = 层数）。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 费用增加走原版钩子（照抄「借来的时间」<c>BorrowedTimePower</c>）
/// ══════════════════════════════════════════════════════════════════
/// <code>
/// public override bool TryModifyEnergyCostInCombat(
///     CardModel card, decimal originalCost, out decimal modifiedCost)
/// </code>
/// 只对**拥有者自己的攻击牌**生效；费用在本场战斗内被 +1
/// （卡面色/可支付性会跟着变，见 <c>CardCostHelper.GetEnergyCostColor</c>）。
/// </para>
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 叠层与持续（用户 2026-12-04 明确）
/// ══════════════════════════════════════════════════════════════════
/// <list type="bullet">
///   <item>算**负面效果**（<see cref="PowerType.Debuff"/>）；</item>
///   <item>打一次「无动于衷」叠 1 层；描述为"你的攻击牌耗能增加1费，持续 n 回合"；</item>
///   <item>**自己回合结束时掉 1 层**（不掉层时不会一次性移除）。</item>
/// </list>
/// 掉层用 <c>PowerCmd.TickDownDuration</c>（= 减 1 层，归零自动移除），
/// 与「脆弱」<c>FrailPower</c> 的计时写法一致。
/// </para>
/// </summary>
public class ApathyPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/apathy_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/apathy_power_big.png";

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.ForEnergy(this),
    ];

    /// <summary>拥有者的攻击牌，战斗中耗能 +1。</summary>
    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal originalCost,
        out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card.Owner.Creature != Owner || card.Type != CardType.Attack)
        {
            return false;
        }

        modifiedCost = originalCost + 1m;
        return true;
    }

    /// <summary>拥有者的回合结束时掉 1 层（归零自动移除）。</summary>
    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner != null && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}
