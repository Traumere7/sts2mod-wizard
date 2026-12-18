using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Wizard.Scripts.Powers;

/// <summary>
/// 死亡【模仿】：玩家每累计获得 2 点力量或法术增益（本 mod 的 SpellPowerPower），死亡获得 1 点力量。
/// 口径：整场战斗累计、**力量+法术增益共用一个池**；只计正向增量（力量减少不扣池，临时力量到期也不回扣——
/// Temporary 载体本身不监听，只监听真正到账的 StrengthPower / SpellPowerPower 的 AfterPowerAmountChanged）。
/// </summary>
public class VariantDemiseMimicPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => "res://Wizard/images/powers/variant_demise_mimic_power.png";

    public override string? CustomBigIconPath => "res://Wizard/images/powers/variant_demise_mimic_power_big.png";

    public override int DisplayAmount => (int)_pool;

    private decimal _pool;
    private bool _resolving;

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (_resolving || amount <= 0m || !power.Owner.IsPlayer)
        {
            return;
        }

        if (power is not StrengthPower && power is not SpellPowerPower)
        {
            return;
        }

        _pool += amount;
        _resolving = true;
        try
        {
            while (_pool >= 2m)
            {
                _pool -= 2m;
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1m, Owner, null);
            }
        }
        finally
        {
            _resolving = false;
        }
    }
}
