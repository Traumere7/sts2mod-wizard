using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Wizard.Scripts.Pools;

namespace Wizard.Scripts.Cards;

/// <summary>
/// 倾囊 / Take It All - 1 费 - 罕见 - 技能（多人专属）
/// 将 2(3) 张随机牌添加到一位其他玩家的手牌中；那些牌在下次打出前耗能减少 1。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 生成口径（用户 2026-12-12 敲定）
/// ══════════════════════════════════════════════════════════════════
/// <list type="bullet">
///   <item>卡池 = **目标玩家自己角色的卡池**（目标是谁就生成那个角色的牌）；</item>
///   <item>"生成者"（creator）统一算**打出者**（本牌 Owner），
///         与 Largesse / GlimpseBeyond / Outrage 一致 ⇒ 打出者的「催化」「创世之柱」等响应，
///         接收者不响应；</item>
///   <item>卡牌归目标玩家所有（<c>GetDistinctForCombat(target, …)</c>），
///         所以 <c>AddGeneratedCardsToCombat</c> 会放进**目标的手牌**；</item>
///   <item>塞手牌**不播**特殊演出（用户明确：只有塞抽牌堆才播飞牌动画）。</item>
/// </list>
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class TakeItAll : WizardCardModel
{
    private const int Cost = 1;

    /// <summary>基础张数（升级 +1 → 3）。</summary>
    private const int CardsPerPlay = 2;

    /// <summary>每张牌在下次打出前的耗能减免。</summary>
    private const decimal CostReduction = 1m;

    /// <summary>多人专属卡（单人局不会出现在奖励/生成池里）。</summary>
    public override CardMultiplayerConstraint MultiplayerConstraint =>
        CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(CardsPerPlay),
    ];

    /// <summary>文案提到"耗能减少"，挂能量图标解释。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.ForEnergy(this),
    ];

    public TakeItAll()
        : base(Cost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        Player? target = cardPlay.Target?.Player;
        ICombatState? combatState = CombatState;
        if (target == null || combatState == null || target == Owner)
        {
            return;
        }

        // 目标玩家**自己角色**的卡池（原版 Largesse 的写法，只是把无色池换成目标角色的池）。
        IEnumerable<CardModel> poolCards = target.Character.CardPool.GetUnlockedCards(
            target.UnlockState,
            target.RunState.CardMultiplayerConstraint);

        List<CardModel> cards = CardFactory.GetDistinctForCombat(
            target,
            poolCards,
            DynamicVars.Cards.IntValue,
            Owner.RunState.Rng.CombatCardGeneration).ToList();

        if (cards.Count == 0)
        {
            return;
        }

        // 那些牌在下次打出前耗能 -1（同「启示」「流火」的 LocalCostModifierExpiration.UntilPlayed）。
        foreach (CardModel card in cards)
        {
            card.EnergyCost.AddUntilPlayed(-(int)CostReduction);
        }

        // ⚠️ 塞手牌不播特殊演出 ⇒ 刻意不调用 CardCmd.PreviewCardPileAdd。
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
    }

    /// <summary>升级：2 张 → 3 张。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}
