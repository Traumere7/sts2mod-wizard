using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace Wizard.Scripts.Powers;

/// <summary>
/// Doormaker 【细看 / Scrutiny】—— 照 v0.103 快照移植（ScrutinyPower）。
/// 玩家一回合内不能额外抽牌（fromHandDraw 的从手牌抽不受影响）。
/// </summary>
public class ScrutinyPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/scrutiny_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/scrutiny_power_big.png";

    public override bool ShouldDraw(Player player, bool fromHandDraw)
    {
        if (fromHandDraw)
        {
            return true;
        }

        Flash();
        return false;
    }
}
