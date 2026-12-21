using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 异变体：死亡的阶段3能力【不死】（由 VariantDemiseWardPower 在到达 1/3 MaxHp 阈值时替换而来）。
/// 只要增生计数 X&gt;0：HP 最低为 1（不会死亡）；若一次致命伤害被挡下 → 立刻把当前意图替换成 P3_3。
/// X 归零后此能力失效（可以正常受伤/死亡）。
/// 「每个 side turn 重置」只重置「达阈值那回合不再受伤」的临时抑制；
/// X&gt;0 的锁1是只要 X 仍大于0就维持（用户 2026-12-18 口径）。
/// </summary>
public class VariantDemiseUndyingPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_undying_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_undying_power_big.png";

    private bool _suppressThisSideTurn;
    private bool _lethalBlocked;

    private int XValue => Owner.GetPower<VariantDemiseXPower>()?.Value ?? 0;

    /// <summary>由刚被替换下来的 WardPower 调用：本 side turn 余下时间仍不再受到伤害。</summary>
    public void SuppressThisSideTurn() => _suppressThisSideTurn = true;

    public override decimal ModifyHpLostBeforeOstyLate(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        DamagePreviewTiming timing)
    {
        if (target != Owner || amount <= 0m)
        {
            return amount;
        }

        if (_suppressThisSideTurn)
        {
            return 0m;
        }

        int x = XValue;
        if (x <= 0)
        {
            return amount;
        }

        decimal allowed = Owner.CurrentHp - 1m;
        if (allowed <= 0m)
        {
            return 0m;
        }

        if (timing == DamagePreviewTiming.None && amount >= Owner.CurrentHp)
        {
            _lethalBlocked = true;
        }

        return amount < allowed ? amount : allowed;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0m || !_lethalBlocked)
        {
            return Task.CompletedTask;
        }

        _lethalBlocked = false;
        if (Owner.CurrentHp <= 1m && Owner.Monster is VariantDemise demise)
        {
            demise.ForcePhase3DesperationMove();
        }

        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        _suppressThisSideTurn = false;
        _lethalBlocked = false;
        return Task.CompletedTask;
    }
}
