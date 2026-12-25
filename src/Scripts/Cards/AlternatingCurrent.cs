using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Wizard.Scripts.Pools;
using Wizard.Scripts.Powers;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 交流电 - 1 费 - 能力 - 罕见
/// 电流外溢会额外结算 1（2）次：未升级打出 +1 层，升级后打出 +2 层。
/// 层数由 AlternatingCurrentPower.Amount 直接相加；额外结算逻辑在 CurrentOverflowPower。
/// </summary>
[Pool(typeof(WizardCardPool))]
public class AlternatingCurrent : WizardCardModel
{
    private const int Cost = 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<AlternatingCurrentPower>(1m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CurrentOverflowPower>(),
    ];

    public AlternatingCurrent()
        : base(Cost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<AlternatingCurrentPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[nameof(AlternatingCurrentPower)].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[nameof(AlternatingCurrentPower)].UpgradeValueBy(1m);
    }
}
