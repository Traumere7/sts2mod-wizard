using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Spells;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 杀戮的初始能力：**玩家每给予该敌人一次负面效果** → 该敌人力量 +1。
/// 「一次」= 一次有效 Apply/修改事件（按事件，不按层数）；被人工制品抵消不落地的不算（After 钩子不发）；
/// 玩家给自身的不算（必须 target == Owner 即怪本身）。
/// 燃烧（BurnPower 取高值，层数没变时 AfterPowerAmountChanged 不发）走 WizardEvents.BurnApplied(landed)。
/// </summary>
public class VariantSlaughterPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_slaughter_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_slaughter_power_big.png";

    private bool _subscribed;
    private bool _resolving;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        WizardEvents.BurnApplied -= OnBurnApplied;
        WizardEvents.BurnApplied += OnBurnApplied;
        _subscribed = true;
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

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        // target 由 power.Owner 表示（此钩子无 target 参数）；只认怪自己被玩家上负面。
        if (power.Owner != Owner || applier == null || !applier.IsPlayer)
        {
            return;
        }

        // 只认负面效果：必须用带符号量（负力量/负敏捷静态 Type 是 Buff）。
        if (power.GetTypeForAmount(amount) != PowerType.Debuff)
        {
            return;
        }

        // 燃烧走 WizardEvents.BurnApplied，这里跳过避免重复。
        if (power is BurnPower)
        {
            return;
        }

        await GainStrengthAsync(choiceContext);
    }

    private async Task OnBurnApplied(Creature target, Creature? applier, decimal amount, bool landed)
    {
        if (target != Owner || !landed || applier == null || !applier.IsPlayer)
        {
            return;
        }

        await GainStrengthAsync(new ThrowingPlayerChoiceContext());
    }

    private async Task GainStrengthAsync(PlayerChoiceContext choiceContext)
    {
        if (_resolving)
        {
            return;
        }

        _resolving = true;
        try
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1m, Owner, null);
        }
        finally
        {
            _resolving = false;
        }
    }
}
