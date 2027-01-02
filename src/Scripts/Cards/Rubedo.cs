using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 红化 / Rubedo - 1 费 - 稀有 - 攻击
/// 消耗你的手牌中所有临时加入战斗的牌。每消耗 1 张牌，就对随机敌人造成 7(10) 点以太伤害。
///
/// <para>
/// 「临时加入战斗的牌」= 本场战斗中生成出来的卡牌实例：查
/// <see cref="CardGeneratedEntry"/> 并按引用相等匹配当前手牌（与「煅烧」「永恒回响」
/// 同一套口径）。玩家自己生成的牌、嬗变/变化产生的替代牌、状态牌/衍生牌，以及
/// 怪物塞给玩家的状态牌，都会经过 <c>AddGeneratedCardsToCombat</c> / <c>CardCmd.Transform</c>
/// 写进这份历史。原卡组的牌（只是被移动回手）不在历史里，不会被消耗。
/// </para>
///
/// <para>
/// <b>结算顺序：</b>先把所有符合条件的牌<b>全部</b>消耗完（逐张 await 等钩子跑完），
/// 再用刚刚实际消耗成功的张数作为 <c>WithHitCount</c>，一次性走引擎的随机多段攻击。
/// 不穿插「消耗一张 → 打一段」。
/// </para>
///
/// <para>
/// 「以太伤害」使用 <see cref="SpellSchool.Aether"/>（火焰/雷电/寒冰三系并集），
/// 所以与「以太箭」一样吃法术增益、寒冷、超导并触发电流外溢。
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class Rubedo : WizardSpellCard
{
    private const int Cost = 1;

    public override SpellSchool School => SpellSchool.Aether;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7m, ValueProp.Move | SpellProps.For(School)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        WizardTips.Aether,
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    public Rubedo()
        : base(Cost, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ICombatState? combatState = CombatState;
        if (combatState == null)
        {
            return;
        }

        // 先拍下手牌快照，再拿战斗历史里「本场生成」的实例按引用比对。
        // 不能用 DeckVersion==null：某些生成路径仍带 DeckVersion（见 Calcine 的坑）。
        List<CardGeneratedEntry> generatedEntries = CombatManager.Instance.History.Entries
            .OfType<CardGeneratedEntry>()
            .ToList();
        List<CardModel> temporaryCards = PileType.Hand.GetPile(Owner).Cards
            .Where(c => generatedEntries.Any(e => ReferenceEquals(e.Card, c)))
            .ToList();

        if (temporaryCards.Count == 0)
        {
            return;
        }

        // ① 一口气先把所有临时牌消耗掉（不在这里穿插伤害）。
        int exhausted = 0;
        foreach (CardModel card in temporaryCards)
        {
            CardPileAddResult? result = await CardCmd.Exhaust(choiceContext, card);
            if (result is { success: true })
            {
                exhausted++;
            }
        }

        if (exhausted == 0)
        {
            return;
        }

        // ② 再一口气结算所有随机伤害：命中次数 = 实际消耗张数，每一下独立随机选敌人。
        if (!combatState.GetOpponentsOf(Owner.Creature).Any(c => c.IsAlive))
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithValueProp(ValueProp.Move | SpellProps.For(School))
            .WithHitCount(exhausted)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combatState)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}
