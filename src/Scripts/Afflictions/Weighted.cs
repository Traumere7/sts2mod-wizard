using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Wizard.Scripts.Afflictions;

/// <summary>
/// Doormaker 的「沉重 / Weighted」（快照 Affliction）：打出这张牌时失去 Amount 点能量。
/// 覆盖显示由 src/scenes/cards/overlays/afflictions/wizard-weighted.tscn 提供（WIZARD-WEIGHTED）。
/// </summary>
public class Weighted : AfflictionModel, ICustomModel
{
    public override bool HasExtraCardText => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.ForEnergy(Card)];

    public override async Task OnPlay(PlayerChoiceContext choiceContext, Creature? target)
    {
        await PlayerCmd.LoseEnergy(Amount, Card.Owner);
    }
}
