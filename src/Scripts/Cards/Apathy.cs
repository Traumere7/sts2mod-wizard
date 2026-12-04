using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Wizard.Scripts.Pools;
using Wizard.Scripts.Powers;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 无动于衷 / Apathy - 1 费 - 稀有 - 技能
/// 获得 1(2) 层[gold]缓冲[/gold]。本回合内你的[gold]攻击牌[/gold]耗能增加 1 费。
///
/// <para>
/// <b>缓冲</b>直接用原版 <see cref="BufferPower"/>（抵挡下一次失去生命）。
/// </para>
///
/// <para>
/// 代价部分由 <see cref="ApathyPower"/> 承载：它算**负面效果**（Debuff），
/// 每次打出一张「无动于衷」叠 1 层（= 持续 1 回合），自己在回合结束时掉 1 层；
/// 生效期间你的攻击牌在战斗中的耗能 +1（<c>TryModifyEnergyCostInCombat</c>）。
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class Apathy : WizardCardModel
{
    private const int Cost = 1;

    /// <summary>基础缓冲层数（升级 +1 → 2）。</summary>
    private const decimal BaseBuffer = 1m;

    /// <summary>每次打出叠 1 层「无动于衷」减益（= 持续 1 回合）。</summary>
    private const decimal DebuffLayers = 1m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<BufferPower>(BaseBuffer),
    ];

    /// <summary>
    /// ⚠️ 不挂 `FromPower&lt;ApathyPower&gt;()` —— 一张卡不解释与它**同名**的效果
    /// （用户规范，与「凝神」「回忆」「水银」同一口径）；同名效果本身看卡面文字即可。
    /// </summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<BufferPower>(),
        HoverTipFactory.ForEnergy(this),
    ];

    public Apathy()
        : base(Cost, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        // ① 原版缓冲。
        await PowerCmd.Apply<BufferPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[BufferKey].BaseValue,
            Owner.Creature,
            this);

        // ② 本回合攻击牌 +1 费的减益（1 层 = 1 回合）。
        await PowerCmd.Apply<ApathyPower>(
            choiceContext,
            Owner.Creature,
            DebuffLayers,
            Owner.Creature,
            this);
    }

    /// <summary>缓冲变量的键（<c>PowerVar&lt;BufferPower&gt;</c> 的默认名）。</summary>
    private const string BufferKey = nameof(BufferPower);

    /// <summary>升级：缓冲 1 → 2 层。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars[BufferKey].UpgradeValueBy(1m);
    }
}
