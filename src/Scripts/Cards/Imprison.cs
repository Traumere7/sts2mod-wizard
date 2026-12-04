using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Wizard.Scripts.Pools;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 禁锢 / Imprison - 0 费 - 稀有 - 技能
/// 目标敌人失去 2(3) 点[gold]力量[/gold]、2(3) 点[gold]敏捷[/gold]（**永久**，不是当回合）。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 给怪物"减力量/减敏捷"直接用原版能力
/// ══════════════════════════════════════════════════════════════════
/// <c>StrengthPower</c> / <c>DexterityPower</c> 都声明了 <c>AllowNegative => true</c>
/// （<c>PowerModel</c> 对它们允许负层数，并且 <c>GetTypeForAmount</c> 会把负数值显示成**减益**），
/// 所以 <c>PowerCmd.Apply&lt;StrengthPower&gt;(…, -2m, …)</c> 就是原版的"永久减力量"，
/// 不需要自己造能力，也没有"回合结束移除"的语义（那是 <c>DexterityDownPower</c> 之类）。
/// </para>
///
/// <para>
/// 格挡端：<c>DexterityPower.ModifyBlockAdditive</c> 对"该生物自己获得的、带 <c>Move</c>
/// 且非 <c>Unpowered</c> 的格挡"生效 —— 怪物防御意图正是这条路径，
/// 因此减敏捷会让敌人的格挡意图实际少拿格挡（<c>Hook.ModifyBlock</c> 末尾有
/// <c>Math.Max(0, …)</c>，最低到 0）。
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class Imprison : WizardCardModel
{
    private const int Cost = 0;

    /// <summary>基础削减值（升级 +1 → 3）。</summary>
    private const decimal BaseReduction = 2m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(BaseReduction),
        new PowerVar<DexterityPower>(BaseReduction),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    public Imprison()
        : base(Cost, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        // 负数值 = 永久降低（力量/敏捷都 AllowNegative）。
        await PowerCmd.Apply<StrengthPower>(
            choiceContext,
            cardPlay.Target,
            -DynamicVars[StrengthKey].BaseValue,
            Owner.Creature,
            this);

        await PowerCmd.Apply<DexterityPower>(
            choiceContext,
            cardPlay.Target,
            -DynamicVars[DexterityKey].BaseValue,
            Owner.Creature,
            this);
    }

    /// <summary>力量变量的键（<c>PowerVar&lt;StrengthPower&gt;</c> 的默认名）。</summary>
    private const string StrengthKey = nameof(StrengthPower);

    /// <summary>敏捷变量的键。</summary>
    private const string DexterityKey = nameof(DexterityPower);

    /// <summary>升级：力量 2 → 3、敏捷 2 → 3。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars[StrengthKey].UpgradeValueBy(1m);
        DynamicVars[DexterityKey].UpgradeValueBy(1m);
    }
}
