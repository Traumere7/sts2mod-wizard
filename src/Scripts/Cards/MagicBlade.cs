using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Pools;
using Wizard.Scripts.Spells;
using Wizard.Scripts.Utils;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 魔刃 / Magic Blade - 1 费 - 普通 - 攻击
/// 造成 5(6) 点寒冰伤害。**如果这张牌有附魔，造成的伤害变为 3(5) 倍**。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// "是否有附魔"的判据
/// ══════════════════════════════════════════════════════════════════
/// 照抄原版遗物「神秘打火机」<c>MysticLighter</c>：
/// <code>
/// if (cardSource?.Enchantment == null) return 0m;   // 没附魔就不加成
/// </code>
/// ⇒ 这里用 <c>Enchantment != null</c> 判断，**不区分**永久附魔与临时附魔
/// （「水银」「书签」「永恒回响」给的都算）。
/// </para>
///
/// <para>
/// 倍率用 <c>IntVar</c>（<c>{EnchantMultiplier:diff()}</c>），普升 3 → 5。
///
/// <para>
/// ⚠️ <b>倍率必须走"乘算钩子"，不能直接改攻击数值</b>（2026-11-29 用户实测修正）：
/// 早前实现是 <c>Attack(BaseValue × 倍率)</c>，于是"法术增益"等**加算**被算在倍率之后
/// ⇒ 卡面 (5+1)×3×2 = 36，实际 (5×3+1)×2 = 32，卡面与结算不一致。
/// 现在改为覆写 <see cref="ModifyDamageMultiplicative"/>：引擎的结算顺序是
/// <b>先加算、再乘算</b>（<c>Hook.ModifyDamageInternal</c>），所以
/// <c>(5 + 法术增益 + …) × 倍率 × 脆化…</c> 与卡面 <c>DamageVar</c> 预览走的同一条路径，
/// 天然一致；没有附魔时返回 1（不乘）。
/// </para>
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class MagicBlade : WizardSpellCard
{
    private const int Cost = 1;

    /// <summary>基础寒冰伤害（升级 +1 → 6）。</summary>
    private const decimal BaseDamage = 5m;

    /// <summary>有附魔时的伤害倍率（升级 +2 → 5）。</summary>
    private const decimal EnchantMultiplier = 3m;

    private const decimal EnchantMultiplierUpgrade = 2m;

    /// <summary>倍率变量名（升级 3 → 5；卡面 <c>{EnchantMultiplier:diff()}</c>）。</summary>
    public const string MultiplierKey = "EnchantMultiplier";

    public override SpellSchool School => SpellSchool.Ice;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move | SpellProps.For(School)),
        new IntVar(MultiplierKey, EnchantMultiplier),
    ];

    /// <summary>
    /// 文案里提到「附魔」——原版没有通用的"附魔"悬停（新手提示除外），
    /// 按用户 2026-11-29 的要求不自建；只挂本 mod 的「临时附魔」术语。
    /// </summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        WizardTips.TemporaryEnchantment,
    ];

    public MagicBlade()
        : base(Cost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        // 倍率由 ModifyDamageMultiplicative 负责（先加算、后乘算，与卡面一致）。
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithValueProp(ValueProp.Move | SpellProps.For(School))
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_starry_impact")
            .Execute(choiceContext);
    }

    /// <summary>
    /// 有附魔时把这张牌的伤害乘上倍率。
    ///
    /// <para>
    /// 走"乘算"而不是"加算/改基础值"，才能让「法术增益」「活力」这类**加算**先加、
    /// 倍率最后乘 —— 与卡面 <c>DamageVar</c> 预览（同样经过 <c>Hook.ModifyDamage</c>）一致。
    /// 没有附魔、或不是这张牌作为来源的伤害 ⇒ 返回 1（不缩放）。
    /// </para>
    /// </summary>
    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (cardSource != this || Enchantment == null || !props.IsPoweredAttack())
        {
            return 1m;
        }

        return DynamicVars[MultiplierKey].BaseValue;
    }

    /// <summary>升级：伤害 5 → 6；有附魔时的倍率 3 → 5。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars[MultiplierKey].UpgradeValueBy(EnchantMultiplierUpgrade);
    }
}
