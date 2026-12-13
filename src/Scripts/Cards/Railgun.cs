using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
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
/// 超电磁炮 / Railgun - 0 费 - 稀有 - 攻击（多人专属）
/// 造成 8(10) 点雷电伤害。给予 1(2) 层随机负面效果。
/// 将这张牌的复制品加入**所有其他玩家**的抽牌堆（**排除打出者自己**）。消耗。
///
/// <para>
/// ══════════════════════════════════════════════════════════════════
/// 复制品 = 完整克隆（用户 2026-12-12 敲定）
/// ══════════════════════════════════════════════════════════════════
/// 用原版 <c>CardModel.CreateCloneForPlayer(队友)</c>：
/// 它走 <c>CreateClone()</c> 的深克隆（升级状态、附魔实例都原样保留），
/// 再把 owner 换成队友（与「群情激愤」Outrage 完全同一写法）。
/// </para>
///
/// <para>
/// <b>creator 一律算打出者</b>（本牌 Owner）：与 Largesse / GlimpseBeyond / Outrage 一致；
/// 打出者的「催化」「水银」「不灭」等按生成者计数的效果会响应，接收者不会。
/// </para>
///
/// <para>
/// 塞抽牌堆**要播飞牌动画**（用户明确）：每条加入结果调
/// <c>CardCmd.PreviewCardPileAdd(result, 2.2f)</c>（Outrage 同款）。
/// </para>
/// </summary>
[Pool(typeof(WizardCardPool))]
public class Railgun : WizardSpellCard
{
    private const int Cost = 0;

    /// <summary>基础雷电伤害（升级 +2 → 10）。</summary>
    private const decimal BaseDamage = 8m;

    private const decimal DamageUpgrade = 2m;

    /// <summary>基础随机负面效果层数（升级 +1 → 2）。</summary>
    private const decimal BaseDebuffStacks = 1m;

    private const string DebuffStacksKey = "DebuffStacks";

    public override SpellSchool School => SpellSchool.Lightning;

    /// <summary>多人专属卡（单人局不会出现在奖励/生成池里）。</summary>
    public override CardMultiplayerConstraint MultiplayerConstraint =>
        CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move | SpellProps.For(School)),
        new IntVar(DebuffStacksKey, BaseDebuffStacks),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        WizardTips.RandomDebuff,
    ];

    public Railgun()
        : base(Cost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

        // ① 雷电伤害。
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithValueProp(ValueProp.Move | SpellProps.For(School))
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx(WizardVfx.StarryImpactFx)
            .Execute(choiceContext);

        ICombatState? combatState = CombatState;
        if (combatState == null)
        {
            return;
        }

        // ② 随机负面效果（优先给目标没有的种类；与「孔雀之尾」同一套工具）。
        RandomDebuffKind kind = RandomDebuff.Pick(cardPlay.Target, Owner.RunState.Rng.Niche);
        await RandomDebuff.Apply(
            choiceContext,
            cardPlay.Target,
            kind,
            DynamicVars[DebuffStacksKey].BaseValue,
            Owner.Creature,
            this);

        // ③ 把这张牌的完整复制品塞进**其他**玩家的抽牌堆（排除打出者自己，播飞牌动画）。
        //
        // ⚠️ 2026-12-13 修：`CombatState.GetTeammatesOf(creature)` 的实现是
        // `GetCreaturesOnSide(creature.Side)` —— **包含自己**（原版 BladeSymphony /
        // GlimpseBeyond / Outrage 因此也会给自己）。本牌卡面写的是"其他所有玩家"，
        // 必须显式排除打出者。
        foreach (Creature teammate in combatState
                     .GetTeammatesOf(Owner.Creature)
                     .Where(c => c.IsAlive && c.IsPlayer && !ReferenceEquals(c, Owner.Creature)))
        {
            Player mate = teammate.Player!;
            CardModel copy = CreateCloneForPlayer(mate);

            CardPileAddResult result = await CardPileCmd.AddGeneratedCardToCombat(
                copy,
                PileType.Draw,
                Owner,
                CardPilePosition.Random);

            CardCmd.PreviewCardPileAdd(result, 2.2f);
        }
    }

    /// <summary>升级：伤害 8 → 10；随机负面效果 1 → 2 层。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(DamageUpgrade);
        DynamicVars[DebuffStacksKey].UpgradeValueBy(1m);
    }
}
