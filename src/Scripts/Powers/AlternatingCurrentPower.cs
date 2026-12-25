using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 交流电：计数器 Amount = n 层（每次打出直接数值相加）。
/// 玩家造成的雷电伤害结算 CurrentOverflowPower 时，每层电流外溢原本结算 1 次，
/// 还会额外结算 n 次（见 CurrentOverflowPower.AfterDamageReceived）。
/// </summary>
public class AlternatingCurrentPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/alternating_current_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/alternating_current_power_big.png";

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CurrentOverflowPower>(),
    ];
}
