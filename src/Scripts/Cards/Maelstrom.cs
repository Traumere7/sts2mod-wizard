using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Pools;
using Wizard.Scripts.Spells;
using Wizard.Scripts.Utils;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 狂澜 / Maelstrom - 6 费 - 稀有 - 攻击
/// 依次造成 10(13) 点[orange]火焰伤害[/orange]、10(13) 点[purple]雷电伤害[/purple]、
/// 10(13) 点[blue]寒冰伤害[/blue]。
/// 所有敌人具有的[gold]负面效果[/gold]每有 1 种类，此牌的耗能减少 2{energyPrefix:energyIcons(1)}。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 三段伤害 = 三条独立 <c>DamageCmd</c>
/// ══════════════════════════════════════════════════════════════════
/// 每段带**自己的法术流派** <c>SpellProps.For(...)</c>：
/// 火焰段吃「寒冷」，雷电段吃「超导」，寒冰段吃冰系相关加成。
/// 照「弹射」<see cref="DoubleRicochet"/> 的写法：第一段正常演出，
/// 后续段 <c>WithNoAttackerAnim()</c>。
/// </para>
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 动态费用：<c>TryModifyEnergyCostInCombat</c>
/// ══════════════════════════════════════════════════════════════════
/// 卡牌自己覆写这个钩子（原版「抉择之肢」<c>ChoLimbs</c>、「终曲」<c>Coda</c> 同一写法），
/// 引擎在**支付与显示**费用时都会调用它（<c>CardCostHelper</c>），
/// 所以卡面费用会实时变成减完后的数字，且不会低于 0。
/// </para>
///
/// <para>
/// <b>口径</b>：统计**所有存活敌人**身上负面效果（<c>DebuffUtil.IsDebuff</c>，按带符号层数判定）的**种类数**
/// （按 <c>PowerModel.Id</c> 去重：同一能力挂在多个敌人身上只算 1 种）。
/// 每 1 种 ⇒ 费用 -2。
/// </para>
///
/// <para>
/// ⚠️ <b>活力</b>：与「弹射」同一处理 —— 原版活力在**第一段结束时就被扣光**，
/// 所以第二、三段手动补上同一份活力，保证"整张牌的伤害处理"都吃到。
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class Maelstrom : WizardSpellCard
{
    private const int Cost = 6;

    /// <summary>每段基础伤害（升级 +3 → 13）。</summary>
    private const decimal BaseDamage = 10m;

    private const decimal DamageUpgrade = 3m;

    /// <summary>每种负面效果减少的费用。</summary>
    private const decimal CostReductionPerDebuffKind = 2m;

    private const string LightningKey = "Lightning";

    private const string IceKey = "Ice";

    public override SpellSchool School => SpellSchool.Fire;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 三段各自的 DamageVar：预览时各自套自己流派的加成（寒冷只加火焰段等）。
        new DamageVar(BaseDamage, ValueProp.Move | SpellProps.For(SpellSchool.Fire)),
        new DamageVar(LightningKey, BaseDamage, ValueProp.Move | SpellProps.For(SpellSchool.Lightning)),
        new DamageVar(IceKey, BaseDamage, ValueProp.Move | SpellProps.For(SpellSchool.Ice)),
    ];

    /// <summary>文案提到「耗能减少」，挂能量图标解释。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.ForEnergy(this),
    ];

    public Maelstrom()
        : base(Cost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    /// <summary>
    /// 所有存活敌人身上的负面效果**种类数**（按能力 Id 去重）。
    /// </summary>
    private int DebuffKindsOnEnemies()
    {
        ICombatState? combatState = CombatState;
        if (combatState == null)
        {
            return 0;
        }

        return combatState
            .GetOpponentsOf(Owner.Creature)
            .Where(c => c.IsAlive)
            .SelectMany(c => c.Powers)
            .Where(DebuffUtil.IsDebuff)
            .Select(p => p.Id)
            .Distinct()
            .Count();
    }

    /// <summary>每有 1 种负面效果，费用 -2（最低 0）。</summary>
    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal originalCost,
        out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card != this)
        {
            return false;
        }

        int kinds = DebuffKindsOnEnemies();
        if (kinds <= 0)
        {
            return false;
        }

        modifiedCost = Math.Max(0m, originalCost - CostReductionPerDebuffKind * kinds);
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        // ⓪ 记下活力：第一段结束就会被引擎扣光，第二、三段要共享同一份（同「弹射」）。
        int vigor = Owner.Creature.GetPowerAmount<VigorPower>();

        // ① 火焰段（吃「寒冷」，也自然吃「活力」）。
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithValueProp(ValueProp.Move | SpellProps.For(SpellSchool.Fire))
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx(WizardVfx.MoltenFistFx, WizardVfx.FireHitSfx)
            .Execute(choiceContext);

        // ② 雷电段（吃「超导」；手动补同一份活力）。
        await DamageCmd.Attack(DynamicVars[LightningKey].BaseValue + vigor)
            .WithValueProp(ValueProp.Move | SpellProps.For(SpellSchool.Lightning))
            .FromCard(this, cardPlay)
            .WithNoAttackerAnim()
            .Targeting(cardPlay.Target)
            .WithHitFx(WizardVfx.StarryImpactFx)
            .Execute(choiceContext);

        // ③ 寒冰段（手动补同一份活力）。
        await DamageCmd.Attack(DynamicVars[IceKey].BaseValue + vigor)
            .WithValueProp(ValueProp.Move | SpellProps.For(SpellSchool.Ice))
            .FromCard(this, cardPlay)
            .WithNoAttackerAnim()
            .Targeting(cardPlay.Target)
            .WithHitFx(WizardVfx.StarryImpactFx)
            .Execute(choiceContext);
    }

    /// <summary>升级：三段伤害各 +3（10 → 13）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(DamageUpgrade);
        DynamicVars[LightningKey].UpgradeValueBy(DamageUpgrade);
        DynamicVars[IceKey].UpgradeValueBy(DamageUpgrade);
    }
}
