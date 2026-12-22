using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Spells;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 死亡【仇恨】计数器 Y：多人时每位玩家一份 InstancedPerApplier 实例（Applier=该玩家）。
/// 只响应 Applier 自己对这个敌人给予的负面：Y += 本次层数，然后立刻对 Applier 造成一次（新的）Y 点可格挡伤害。
/// 无来源固定值：ValueProp.Move|Unpowered、dealer=null
/// （可格挡；不吃力量/易伤，不触发荆棘/火焰屏障/FrostWall 的 IsPoweredAttack 反击）。
/// 无上限；每 side turn 开始清零（与旧共享版一致）。重入时直接放弃（防 Y→伤害→反击→负面→Y 的递归）。
/// </summary>
public class VariantDemiseYPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>多人：每个玩家独立的仇恨计数、触发与伤害结算。</summary>
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_y_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_y_power_big.png";

    /// <summary>各客户端只显示自己那份仇恨计数。</summary>
    protected override bool IsVisibleInternal => Applier == null || LocalContext.IsMe(Applier);

    public override int DisplayAmount => Math.Max(0, (int)Amount - 1);

    public int Value => Math.Max(0, (int)Amount - 1);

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

    private bool _subscribed;
    private bool _resolving;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        WizardEvents.BurnApplied -= OnBurnApplied;
        WizardEvents.BurnApplied += OnBurnApplied;
        _subscribed = true;
        SyncValue();
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        Unsubscribe();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        Unsubscribe();
        return Task.CompletedTask;
    }

    private void Unsubscribe()
    {
        if (!_subscribed)
        {
            return;
        }

        WizardEvents.BurnApplied -= OnBurnApplied;
        _subscribed = false;
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        int value = Value;
        if (value > 0)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -value, Owner, null);
        }

        SyncValue();
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (ReferenceEquals(power, this) || power.Owner != Owner || Applier == null || applier != Applier)
        {
            return;
        }

        if (power.GetTypeForAmount(amount) != PowerType.Debuff || power is BurnPower)
        {
            return;
        }

        await TriggerAsync(choiceContext, Math.Abs(amount), applier);
    }

    private async Task OnBurnApplied(Creature target, Creature? applier, decimal amount, bool landed)
    {
        if (target != Owner || !landed || Applier == null || applier != Applier)
        {
            return;
        }

        await TriggerAsync(new ThrowingPlayerChoiceContext(), Math.Abs(amount), applier);
    }

    private async Task TriggerAsync(PlayerChoiceContext choiceContext, decimal layers, Creature applier)
    {
        if (_resolving)
        {
            return;
        }

        _resolving = true;
        try
        {
            if (layers > 0m)
            {
                await PowerCmd.ModifyAmount(choiceContext, this, layers, Owner, null);
            }

            SyncValue();
            decimal y = Value;
            if (y > 0m && applier.IsAlive)
            {
                await CreatureCmd.Damage(
                    choiceContext,
                    applier,
                    y,
                    ValueProp.Move | ValueProp.Unpowered,
                    null,
                    null,
                    null);
            }
        }
        finally
        {
            _resolving = false;
        }
    }
}
