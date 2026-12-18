using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 死亡【模仿】：玩家每累计获得 2 点力量或本 mod 法术增益（SpellPowerPower），死亡获得 1 点力量。
/// 口径：整场战斗累计、力量+法术增益共用一个池；只计正向增量（力量减少不扣池，临时力量到期也不回扣——
/// Temporary 载体不监听，只监听真正到账的 StrengthPower / SpellPowerPower 的 AfterPowerAmountChanged）。
/// 计数器 = 池中累计的余数，只有 0 / 1 两种值（显示在图标与悬停里）。
/// 一次获得量先合并计算：floor((余数+本次获得)/2) 一次性给力量，再把余数置为 (余数+本次获得)%2，
/// 不再循环每 2 点触发一次（用户 2026-12-18 纠正：9 力量 → 一次 +4 力量、计数置 1）。
/// </summary>
public class VariantDemiseMimicPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_mimic_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_mimic_power_big.png";

    private const string ValueKey = "Value";

    private int _remainder; // 0 或 1，表示池中尚未转化的累计

    public override int DisplayAmount => _remainder;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ValueKey, 0m),
    ];

    private void SyncValue()
    {
        DynamicVars[ValueKey].BaseValue = _remainder;
        InvokeDisplayAmountChanged();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SyncValue();
        return Task.CompletedTask;
    }

    private bool _resolving;

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (_resolving || amount <= 0m || !power.Owner.IsPlayer)
        {
            return;
        }

        if (power is not StrengthPower && power is not SpellPowerPower)
        {
            return;
        }

        decimal total = _remainder + amount;
        int gain = (int)Math.Floor(total / 2m);
        _remainder = (int)(total % 2m); // 0 或 1
        SyncValue();

        if (gain <= 0)
        {
            return;
        }

        _resolving = true;
        try
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, gain, Owner, null);
        }
        finally
        {
            _resolving = false;
        }
    }
}
