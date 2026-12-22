using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 死亡【增生】计数器 X：初始 0（Amount=1 + DisplayAmount=Amount-1，Apply(0) 是 no-op）。
/// +1：玩家每生成 1 张牌（只由生成触发，不再由负面效果增加）。
/// −1：玩家每消耗 2 张牌（含 Ethereal 自然消耗，含任意消耗来源）。上限 20，下限 0。
/// </summary>
public class VariantDemiseXPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_x_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_x_power_big.png";

    public override int DisplayAmount => Value;

    /// <summary>显示/逻辑共用的 X 值（Amount 从 1 起偏移，避免 PowerCmd.Apply(0) 的 no-op）。</summary>
    public int Value => Math.Max(0, (int)Amount - 1);

    // 悬停文字里的 {Amount} 读的是 raw Amount（会显示 1 起跳，用户实测报错）。
    // 用独立动态变量 {Value} 显示真正的 0 起 X 值。
    private const string ValueKey = "Value";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ValueKey, 0m),
    ];

    private void SyncValue()
    {
        DynamicVars[ValueKey].BaseValue = Value;
        InvokeDisplayAmountChanged();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        SyncValue();
        return Task.CompletedTask;
    }

    public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        // 只算「玩家自己生成」的；怪塞的（creator null）不算。Transform 的 creator=owner 玩家 → 算。
        if (creator == null)
        {
            return;
        }

        await AddAsync(new ThrowingPlayerChoiceContext(), 1);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        // 玩家自己的牌消耗。Ethereal 自然烧掉的也算（用户口径）。
        if (card.Owner == null || card.Owner.Creature.Side != CombatSide.Player)
        {
            return;
        }

        _exhaustProgress = (_exhaustProgress + 1) % 2;
        if (_exhaustProgress == 0)
        {
            await AddAsync(choiceContext, -1);
        }
    }

    private int _exhaustProgress;

    /// <summary>当前值 + delta，clamp 0..20（20 上限）；返回新值。</summary>
    public async Task<int> AddAsync(PlayerChoiceContext choiceContext, int delta)
    {
        int targetValue = Math.Clamp(Value + delta, 0, 20);
        int diff = targetValue - Value;
        if (diff != 0)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, diff, Owner, null);
        }

        SyncValue();
        return targetValue;
    }
}
