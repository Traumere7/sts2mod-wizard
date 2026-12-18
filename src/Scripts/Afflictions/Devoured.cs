using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Wizard.Scripts.Afflictions;

/// <summary>
/// Doormaker 的「吞噬 / Devoured」（快照 Affliction；只对 Attack/Skill 生效）。
/// HungerPower 会同时加 Exhaust 关键字并用 AppliedExhaust 记住这是它加的。
/// </summary>
public class Devoured : AfflictionModel, ICustomModel
{
    private bool _appliedExhaust;

    public bool AppliedExhaust
    {
        get => _appliedExhaust;
        set
        {
            AssertMutable();
            _appliedExhaust = value;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    public override bool CanAfflictCardType(CardType cardType) =>
        cardType is CardType.Attack or CardType.Skill;
}
