using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Wizard.Scripts.Cards.Vars;

/// <summary>
/// 「魔刃」<c>MagicBlade</c> 专用伤害变量：**有附魔时把卡面预览值也乘上倍率**，
/// 让玩家在卡面上看到的就是实际结算的数字（用户 2026-11-29 要求）。
///
/// <para>
/// 原版 <see cref="DamageVar.UpdateCardPreview"/> 只做两件事：
/// ① 套附魔的加算/乘算（<c>EnchantDamageAdditive</c> / <c>EnchantDamageMultiplicative</c>）；
/// ② 跑 <c>Hook.ModifyDamage</c> 得到预览值。
/// 「魔刃」的 ×3(5) 是**本牌自己的**规则（不是附魔系统的乘算），原版预览不知道，
/// 所以这里在基类算完之后再乘一次。
/// </para>
///
/// <para>
/// ⚠️ 倍率从卡牌自己的动态变量里读（<c>EnchantMultiplier</c>），
/// 升级后 3 → 5 会自动跟着变，不需要额外同步。
/// </para>
/// </summary>
public class EnchantedBladeDamageVar : DamageVar
{
    private readonly string _multiplierKey;

    public EnchantedBladeDamageVar(decimal damage, ValueProp props, string multiplierKey)
        : base(damage, props)
    {
        _multiplierKey = multiplierKey;
    }

    public override void UpdateCardPreview(
        CardModel card,
        CardPreviewMode previewMode,
        Creature? target,
        bool runGlobalHooks)
    {
        base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);

        // 没有附魔 ⇒ 不乘（预览 = 基础/加成后的数值）。
        if (card.Enchantment == null)
        {
            return;
        }

        if (card.DynamicVars.TryGetValue(_multiplierKey, out DynamicVar? multiplierVar))
        {
            PreviewValue *= multiplierVar.BaseValue;
        }
    }
}
