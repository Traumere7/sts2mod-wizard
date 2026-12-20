using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
/// 异变体：死亡的【坚不可摧】（阶段1/2）。图标数字 = 当前阶段阈值（592 / 296；A8+ 606 / 303）。
///  · 阶段1（HP >592）：HP 最多被打到 592 本回合锁血；达到阈值 → 进入阶段2，图标数字改为 296。
///  · 阶段2（HP >296）：HP 最多被打到 296 本回合锁血；达到阈值 → 本能力被移除、
///    替换为【不死】（VariantDemiseUndyingPower），Phase 变 3（见 VariantDemise.Phase）。
/// 锁血参考 SkulkingColony 的 HardenedShellPower：ModifyHpLostBeforeOstyLate 截断、AfterCurrentHpChanged 推进阶段、
/// BeforeSideTurnStart（每个 side turn）重置「本回合已锁」。
/// 仍处于本 side turn 的锁血在替换成【不死】时由其 SuppressThisSideTurn 承接（本回合余下伤害仍为0），
/// 下一 side turn 起由【不死】按 X>0 的 floor=1 规则继续。
/// 阈值变为 3 时，状态机条件读取 VariantDemise.Phase（Undying 存在 → 3）。
/// </summary>
public class VariantDemiseWardPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    // Counter：图标上必须显示具体阈值数字（用户要求）；Amount 即阈值。
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_ward_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_ward_power_big.png";

    public const int Phase1Default = 592;
    public const int Phase1Tough = 606;
    public const int Phase2Default = 296;
    public const int Phase2Tough = 303;

    public static decimal ThresholdForPhase(int phase) => phase switch
    {
        1 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, Phase1Tough, Phase1Default),
        2 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, Phase2Tough, Phase2Default),
        _ => 0m,
    };

    /// <summary>
    /// 1 或 2（阶段3 由 VariantDemiseUndyingPower 代表）。由图标数字反推，避免中途读档后私有字段丢失：
    /// Amount==592/606 → 1；Amount==296/303 → 2。
    /// </summary>
    public int Phase => (int)Amount == (int)ThresholdForPhase(1) ? 1 : 2;

    private bool _lockedThisTurn;

    private decimal Threshold => ThresholdForPhase(Phase);

    public override decimal ModifyHpLostBeforeOstyLate(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        DamagePreviewTiming timing)
    {
        // 只截断「死亡自己」受到的伤害。其他目标（玩家/召唤物）原样放行——
        // 之前的 `target != Owner → return 0` 把所有对玩家的伤害都归零（格挡照扣但掉不了血）。
        if (target != Owner || amount <= 0m)
        {
            return amount;
        }

        if (_lockedThisTurn)
        {
            return 0m;
        }

        decimal allowed = Owner.CurrentHp - Threshold;
        if (allowed <= 0m)
        {
            return 0m;
        }

        return amount < allowed ? amount : allowed;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0m)
        {
            return;
        }

        PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();

        if (Phase == 1 && Owner.CurrentHp <= ThresholdForPhase(1))
        {
            _lockedThisTurn = true;
            await PowerCmd.ModifyAmount(ctx, this, ThresholdForPhase(2) - Amount, Owner, null);
            NotifyPhaseChanged(2);
            return;
        }

        if (Phase == 2 && Owner.CurrentHp <= ThresholdForPhase(2))
        {
            _lockedThisTurn = true;

            // 先把「不死」挂上（VariantDemise.Phase 立刻读到 3），再移除自己 → UI 上就是
            // 坚不可摧 替换成 不死（用户要求）；同一 side turn 余下伤害由 Undying 的抑制旗承接。
            VariantDemiseUndyingPower? undying =
                await PowerCmd.Apply<VariantDemiseUndyingPower>(ctx, Owner, 1m, Owner, null);
            GD.Print($"[Wizard/Demise] phase2→3 PowerCmd.Apply returned={(undying != null)}, " +
                     $"hasUndying={Owner.HasPower<VariantDemiseUndyingPower>()}, hp={Owner.CurrentHp}, " +
                     $"x={Owner.GetPower<VariantDemiseXPower>()?.Value}");

            // 防御性兜底：正常路径 PowerCmd.Apply 必须成功（进入三阶段必然有「不死」）。
            // 若某些 hook 把这次 Apply 的 amount 归零/静默跳过（日志会显示 returned=False），
            // 直接建实例 ApplyInternal，至少保证三阶段的 buff/行为不会缺失。
            if (!Owner.HasPower<VariantDemiseUndyingPower>() && Owner.IsAlive)
            {
                PowerModel fallback = ModelDb.Power<VariantDemiseUndyingPower>().ToMutable();
                fallback.ApplyInternal(Owner, 1m);
                GD.Print("[Wizard/Demise] phase2→3 fallback: direct ApplyInternal UndyingPower");
            }

            Owner.GetPower<VariantDemiseUndyingPower>()?.SuppressThisSideTurn();
            NotifyPhaseChanged(3);
            await PowerCmd.Remove(this);
            GD.Print($"[Wizard/Demise] phase3 after removing Ward: " +
                     $"hasUndying={Owner.HasPower<VariantDemiseUndyingPower>()}, " +
                     $"ward={Owner.HasPower<VariantDemiseWardPower>()}");

            if (!Owner.HasPower<VariantDemiseUndyingPower>() && Owner.IsAlive)
            {
                PowerModel fallback = ModelDb.Power<VariantDemiseUndyingPower>().ToMutable();
                fallback.ApplyInternal(Owner, 1m);
                GD.Print("[Wizard/Demise] phase3 fallback after Ward removal: direct ApplyInternal UndyingPower");
            }
        }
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
        // 用户口径：锁血状态每个 side turn 重置。
        _lockedThisTurn = false;
        return Task.CompletedTask;
    }
}
