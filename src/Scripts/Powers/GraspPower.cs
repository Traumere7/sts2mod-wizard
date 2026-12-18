using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Wizard.Scripts.Afflictions;

namespace Wizard.Scripts.Powers;

/// <summary>
/// Doormaker 【紧握 / Grasp】—— 照 v0.103 快照移植（GraspPower）。
/// 玩家所有牌获得「沉重」：Affliction，打出时失去 Amount 点能量。能力移除时清掉 Weighted。
/// </summary>
public class GraspPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/grasp_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/grasp_power_big.png";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.ForEnergy(this)];

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        foreach (Creature creature in Owner.CombatState.Allies.ToList())
        {
            if (!creature.IsPlayer || creature.Player is not { } player)
            {
                continue;
            }

            List<CardModel> cards = player.PlayerCombatState.AllCards.ToList();
            foreach (CardModel card in cards)
            {
                await Afflict(card);
            }
        }
    }

    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if (card.Affliction == null)
        {
            await Afflict(card);
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.CombatState == null)
        {
            return Task.CompletedTask;
        }

        foreach (Creature creature in oldOwner.CombatState.Allies.ToList())
        {
            if (!creature.IsPlayer || creature.Player is not { } player)
            {
                continue;
            }

            List<CardModel> cards = player.PlayerCombatState.AllCards
                .Where(c => c.Affliction is Weighted)
                .ToList();
            foreach (CardModel card in cards)
            {
                CardCmd.ClearAffliction(card);
            }
        }

        return Task.CompletedTask;
    }

    private async Task Afflict(CardModel card)
    {
        if (card.Affliction == null)
        {
            await CardCmd.Afflict<Weighted>(card, Amount);
        }
    }
}
