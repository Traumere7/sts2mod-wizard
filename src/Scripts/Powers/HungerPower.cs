using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Wizard.Scripts.Afflictions;

namespace Wizard.Scripts.Powers;

/// <summary>
/// Doormaker 【饥饿 / Hunger】—— 照 v0.103 快照移植（DoormakerMod.Models.Powers.HungerPower）。
/// 玩家所有 Attack/Skill 牌获得「吞噬」：Affliction + Exhaust 关键字（本来就有 Exhaust 的牌不标记 AppliedExhaust）。
/// 该能力被移除时清掉 Devoured 并还原 Exhaust 关键字。
/// </summary>
public class HungerPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/hunger_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/hunger_power_big.png";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromAffliction<Devoured>(Amount);

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        foreach (Creature creature in Owner.CombatState.Allies.ToList())
        {
            if (!creature.IsPlayer || creature.Player is not { } player)
            {
                continue;
            }

            List<CardModel> cards = player.PlayerCombatState.AllCards
                .Where(c => c.Type is CardType.Attack or CardType.Skill)
                .ToList();
            foreach (CardModel card in cards)
            {
                await Afflict(card);
            }
        }
    }

    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if (card.Affliction == null && card.Type is CardType.Attack or CardType.Skill)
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
                .Where(c => c.Affliction is Devoured)
                .ToList();
            foreach (CardModel card in cards)
            {
                if (card.Affliction is Devoured { AppliedExhaust: true })
                {
                    CardCmd.RemoveKeyword(card, CardKeyword.Exhaust);
                }

                CardCmd.ClearAffliction(card);
            }
        }

        return Task.CompletedTask;
    }

    private async Task Afflict(CardModel card)
    {
        if (card.Affliction != null)
        {
            return;
        }

        Devoured? devoured = await CardCmd.Afflict<Devoured>(card, Amount);
        if (devoured != null && !card.Keywords.Contains(CardKeyword.Exhaust))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Exhaust);
            devoured.AppliedExhaust = true;
        }
    }
}
