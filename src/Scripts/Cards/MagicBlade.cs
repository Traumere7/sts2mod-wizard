using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Cards.Vars;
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
/// 倍率用 <c>IntVar</c>（<c>{EnchantMultiplier:diff()}</c>），普升 3 → 5；
/// 实际伤害 = <c>Damage.BaseValue × 倍率</c>，没有附魔时倍率按 1 算。
/// 卡面数字由 <see cref="EnchantedBladeDamageVar"/> 同步：有附魔时预览值也乘倍率。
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
        // 自定义 DamageVar：有附魔时卡面预览值也乘倍率（与实际结算一致）。
        new EnchantedBladeDamageVar(
            BaseDamage,
            ValueProp.Move | SpellProps.For(School),
            MultiplierKey),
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

        // 有附魔 ⇒ 伤害 × 倍率；没附魔 ⇒ ×1。
        bool enchanted = Enchantment != null;
        decimal damage = DynamicVars.Damage.BaseValue
                         * (enchanted ? DynamicVars[MultiplierKey].BaseValue : 1m);

        await DamageCmd.Attack(damage)
            .WithValueProp(ValueProp.Move | SpellProps.For(School))
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_starry_impact")
            .Execute(choiceContext);
    }

    /// <summary>升级：伤害 5 → 6；有附魔时的倍率 3 → 5。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars[MultiplierKey].UpgradeValueBy(EnchantMultiplierUpgrade);
    }
}
