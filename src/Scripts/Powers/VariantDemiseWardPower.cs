using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 异变体：死亡的【坚不可摧】/【不死】：
///  · 阶段1：HP 最多被打到 592（A8+ 606）本回合锁血；达到阈值 → 记阶段2（只进不退）。
///  · 阶段2：HP 最多被打到 296（A8+ 303）本回合锁血；达到阈值 → 记阶段3。
///  · 阶段3：若 X>0，HP 最低锁 1（不死）；X 归零后不再锁。
/// 锁血参考 SkulkingColony 的 HardenedShellPower：ModifyHpLostBeforeOstyLate 截断、AfterCurrentHpChanged 设状态、
/// BeforeSideTurnStart（每个 side turn）重置「本回合已锁」。
/// 阈值判定的「下回合切阶段」由 VariantDemise 的 ConditionalBranchState 读取本 Power 的 Phase 完成。
/// </summary>
public class VariantDemiseWardPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_ward_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_ward_power_big.png";

    private int _phase = 1;

    /// <summary>1/2/3；只进不退（治疗也不能回到上个阶段）。</summary>
    public int Phase => _phase;

    private bool _lockedThisTurn;

    // ModifyHpLost 在结算中可能被预览/重复调用；只在真实结算（timing==None）里记这个，再由 AfterCurrentHpChanged 消费。
    private bool _lethalBlocked;

    private decimal Threshold1 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 606, 592);

    private decimal Threshold2 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 303, 296);

    private int XValue => Owner.GetPower<VariantDemiseXPower>()?.Value ?? 0;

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

        int x = XValue;

        // 阶段3 的锁1是「X>0 就维持」；X 归零时解除（只剩本 side turn 的锁血）。
        if (_phase == 3 && x <= 0)
        {
            _lockedThisTurn = false;
        }

        if (_lockedThisTurn)
        {
            return 0m;
        }

        decimal floor = _phase switch
        {
            1 => Threshold1,
            2 => Threshold2,
            _ => x > 0 ? 1m : 0m,
        };

        decimal allowed = Owner.CurrentHp - floor;
        if (allowed <= 0m)
        {
            return 0m;
        }

        if (timing == DamagePreviewTiming.None
            && _phase == 3
            && x > 0
            && amount >= Owner.CurrentHp)
        {
            _lethalBlocked = true; // 致命一击被「不死」挡下 → AfterCurrentHpChanged 里强制换招3
        }

        return amount < allowed ? amount : allowed;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0m)
        {
            return Task.CompletedTask;
        }

        if (_phase == 1 && Owner.CurrentHp <= Threshold1)
        {
            _phase = 2;
            _lockedThisTurn = true;
            NotifyPhaseChanged(2);
        }
        else if (_phase == 2 && Owner.CurrentHp <= Threshold2)
        {
            _phase = 3;
            _lockedThisTurn = true;
            NotifyPhaseChanged(3);
        }

        if (_phase == 3 && _lethalBlocked)
        {
            _lethalBlocked = false;
            _lockedThisTurn = true;
            if (Owner.Monster is VariantDemise demise)
            {
                demise.ForcePhase3DesperationMove();
            }
        }

        return Task.CompletedTask;
    }

    private void NotifyPhaseChanged(int phase)
    {
        if (Owner.Monster is VariantDemise demise)
        {
            demise.OnPhaseChanged(phase);
        }
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        // 用户口径：锁血状态每个 side turn 重置；「不死」的 X>0 锁1 不在此列（由 ModifyHpLost 动态看 X）。
        _lockedThisTurn = false;
        _lethalBlocked = false;
        return Task.CompletedTask;
    }
}
