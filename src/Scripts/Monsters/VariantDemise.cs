using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Utils;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using Wizard.Scripts.Powers;
using Wizard.Scripts.Spells;
using Wizard.Scripts.Utils;

namespace Wizard.Scripts.Monsters;

/// <summary>
/// 异变体：死亡 / VariantDemise —— 第四幕最终 Boss（VariantDemiseBoss 遭遇）。
/// HP 888（A8+ 909）。四归一：Ward（坚不可摧/不死 + 阈值）、X（增生）、Y（仇恨）、Mimic（模仿）。
/// 三阶段状态机全部用 ConditionalBranchState 读 VariantDemiseWardPower.Phase 完成自动切阶段（只进不退）：
///   P1（HP > 2/3 MaxHp）：P1_1 → P1_2 → P1_3 → P1_4 → P1_2…（先 1）
///   P2（≤ 2/3 MaxHp 且 > 1/3 MaxHp）：P2_2 → R1(1或3) → R2(1或3) → P2_2…
///   P3（≤ 1/3 MaxHp）：P3Random(1或2)；致命被不死挡下 → SetMoveImmediate(P3_3) 改招。
/// </summary>
public class VariantDemise : CustomMonsterModel
{
    private const string VisualsScenePath = "res://Wizard/scenes/monsters/variant_demise.tscn";

    public override int MinInitialHp =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 909, 888);

    public override int MaxInitialHp => MinInitialHp;

    public override string? CustomVisualPath => VisualsScenePath;

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(VisualsScenePath);

    /// <summary>design 2026-12-20：击杀后不播放下倒/死亡消散动画，直接进入胜利结算（点“前进”）。</summary>
    public override bool ShouldFadeAfterDeath => false;

    private VariantDemiseWardPower? Ward => Creature?.GetPower<VariantDemiseWardPower>();

    private int Phase =>
        Creature?.HasPower<VariantDemiseUndyingPower>() == true ? 3 : (Ward?.Phase ?? 1);

    private int XValue => Creature?.GetPower<VariantDemiseXPower>()?.Value ?? 0;

    public override async Task AfterAddedToRoom()
    {
        // 阈值用缩放后的 MaxHp 计算（多人 HP 倍率由 CombatState.CreateCreature 在 AfterAddedToRoom 之前施加）：
        // 2/3 MaxHp → 阶段2；1/3 MaxHp → 阶段3（不死）。
        await MonsterActions.ApplySelf<VariantDemiseWardPower>(this, VariantDemiseWardPower.ThresholdForPhase(1, Creature.MaxHp));
        await MonsterActions.ApplySelf<VariantDemiseXPower>(this, 1m); // Amount=1 ⇒ 值 0
        // 仇恨 Y：多人时每名玩家各一份实例（Applier=该玩家）→ 每人独立计数、只对自己的负面触发、只对自己结算伤害。
        PlayerChoiceContext yContext = new ThrowingPlayerChoiceContext();
        foreach (Player player in CombatState.Players)
        {
            await PowerCmd.Apply<VariantDemiseYPower>(yContext, Creature, 1m, player.Creature, null);
        }
        await MonsterActions.ApplySelf<VariantDemiseMimicPower>(this, 1m);
    }

    public void OnPhaseChanged(int phase) => UpdateVisual(phase);

    /// <summary>由 WardPower 在「不死」挡下致命一击时调用：把当前意图立刻换成 P3_3。</summary>
    public void ForcePhase3DesperationMove()
    {
        if (MoveStateMachine?.States.TryGetValue("P3_3", out MonsterState? state) == true
            && state is MoveState move)
        {
            SetMoveImmediate(move, forceTransition: true);
        }
    }

    private void UpdateVisual(int phase)
    {
        try
        {
            NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
            if (node?.Visuals?.GetCurrentBody() is Sprite2D sprite)
            {
                sprite.Texture = PreloadManager.Cache.GetTexture2D(
                    $"res://Wizard/images/monsters/variant_demise_phase{phase}.png");
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"[Wizard/VariantDemise] phase texture update failed: {ex.Message}");
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        // ── P1：1 → 2 → 3 → 4 → 2 … ──
        // 2026-12-20 design 调换顺序：打36 → 99易伤 → 13 种状态洗入抽牌堆。
        MoveState p11 = new("P1_1", P1StatusBarrage,
            new SingleAttackIntent(36), new DebuffIntent(), new StatusIntent(13));
        MoveState p12 = new("P1_2", P1AttackWithX6,
            new MultiAttackIntent(3, () => 4 + XValue));
        MoveState p13 = new("P1_3", P1Purge,
            new BuffIntent(), new DebuffIntent());
        MoveState p14 = new("P1_4", P1Attack31, new SingleAttackIntent(31));

        // ── P2：2 → 随机(1或3) → 随机(1或3) → 2 …（同招的两段用 a/b 复制状态） ──
        // 意图显示：塞 7 张状态牌 + 力量 +1（design：将7张随机状态牌加入玩家的手牌；获得1点力量）。
        MoveState p22 = new("P2_2_FILL", P2FillHand,
            new StatusIntent(7), new BuffIntent());
        MoveState p21a = new("P2_1_A", P2AttackWithX3,
            new MultiAttackIntent(6, () => 3 + XValue));
        MoveState p23a = new("P2_3_A", P2HealAndAttack,
            new HealIntent(), new SingleAttackIntent(33));
        MoveState p21b = new("P2_1_B", P2AttackWithX3,
            new MultiAttackIntent(6, () => 3 + XValue));
        MoveState p23b = new("P2_3_B", P2HealAndAttack,
            new HealIntent(), new SingleAttackIntent(33));

        // ── P3：随机 1/2；3 是致命一击后的强制招 ──
        MoveState p31 = new("P3_1", P3AttackWithTurnAndX,
            new MultiAttackIntent(12, () => 3 + XValue));
        MoveState p32 = new("P3_2", P3Attack99,
            new SingleAttackIntent(() => 10m * (CombatState?.RoundNumber ?? 1)));
        MoveState p33 = new("P3_3", P3ConsumeXAndHeal, new HealIntent());

        RandomBranchState r1 = new("P2_R1");
        r1.AddBranch(p21a, MoveRepeatType.CanRepeatForever, 1f);
        r1.AddBranch(p23a, MoveRepeatType.CanRepeatForever, 1f);

        RandomBranchState r2 = new("P2_R2");
        r2.AddBranch(p21b, MoveRepeatType.CanRepeatForever, 1f);
        r2.AddBranch(p23b, MoveRepeatType.CanRepeatForever, 1f);

        RandomBranchState p3Random = new("P3_RANDOM");
        p3Random.AddBranch(p31, MoveRepeatType.CanRepeatForever, 1f);
        p3Random.AddBranch(p32, MoveRepeatType.CanRepeatForever, 1f);

        ConditionalBranchState A1 = Phase1Branch("AFTER_P1_1", p12, p22, p3Random);
        ConditionalBranchState A2 = Phase1Branch("AFTER_P1_2", p13, p22, p3Random);
        ConditionalBranchState A3 = Phase1Branch("AFTER_P1_3", p14, p22, p3Random);
        ConditionalBranchState A4 = Phase1Branch("AFTER_P1_4", p12, p22, p3Random);

        ConditionalBranchState B22 = new("AFTER_P2_2");
        B22.AddState(r1, () => Phase == 2);
        B22.AddState(p3Random, () => Phase >= 3);

        ConditionalBranchState BA = new("AFTER_P2_A");
        BA.AddState(r2, () => Phase == 2);
        BA.AddState(p3Random, () => Phase >= 3);

        ConditionalBranchState BB = new("AFTER_P2_B");
        BB.AddState(p22, () => Phase == 2);
        BB.AddState(p3Random, () => Phase >= 3);

        p11.FollowUpState = A1;
        p12.FollowUpState = A2;
        p13.FollowUpState = A3;
        p14.FollowUpState = A4;

        p22.FollowUpState = B22;
        p21a.FollowUpState = BA;
        p23a.FollowUpState = BA;
        p21b.FollowUpState = BB;
        p23b.FollowUpState = BB;

        p31.FollowUpState = p3Random;
        p32.FollowUpState = p3Random;
        p33.FollowUpState = p3Random;

        List<MonsterState> all =
        [
            p11, p12, p13, p14,
            A1, A2, A3, A4,
            p22, p21a, p23a, p21b, p23b,
            B22, BA, BB, r1, r2,
            p31, p32, p33, p3Random,
        ];

        return new MonsterMoveStateMachine(all, p11);
    }

    private ConditionalBranchState Phase1Branch(
        string id, MonsterState nextPhase1, MonsterState nextPhase2, MonsterState nextPhase3)
    {
        ConditionalBranchState branch = new(id);
        branch.AddState(nextPhase1, () => Phase == 1);
        branch.AddState(nextPhase2, () => Phase == 2);
        branch.AddState(nextPhase3, () => Phase >= 3);
        return branch;
    }

    // ══════════════════════════════════════════════════════════════════
    // P1 招式
    // ══════════════════════════════════════════════════════════════════
    private async Task P1StatusBarrage(IReadOnlyList<Creature> targets)
    {
        if (CombatState is not { } cs)
        {
            return;
        }

        PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();

        // 2026-12-20 design 调换顺序（P1_1）：先打 36，再给 99 易伤，最后才把 13 种状态洗入抽牌堆。
        await DamageCmd.Attack(36).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);

        foreach (Creature target in targets)
        {
            if (target.IsAlive)
            {
                await PowerCmd.Apply<VulnerablePower>(ctx, target, 99m, Creature, null);
            }
        }

        List<CardModel> canonical = Act4StatusPool.CreateCanonicalCards();
        foreach (Creature target in targets)
        {
            if (!target.IsAlive || target.Player is not { } player)
            {
                continue;
            }

            List<CardModel> cards = canonical.Select(card => cs.CreateCard(card, player)).ToList();
            // creator:null ⇒ 不算「玩家生成」，X 不涨（这些是怪塞的）。
            IReadOnlyList<CardPileAddResult> results =
                await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Draw, null, CardPilePosition.Random);

            // 往抽牌堆塞牌要播卡牌特写（用户要求）；只给本地玩家播。往手牌塞(P2_2)不播。
            if (LocalContext.IsMe(player))
            {
                CardPreviewStyle style = results.Count <= 5
                    ? CardPreviewStyle.HorizontalLayout
                    : CardPreviewStyle.MessyLayout;
                CardCmd.PreviewCardPileAdd(results, 1.2f, style);
                await Cmd.Wait(1f);
            }
        }
    }

    private async Task P1AttackWithX6(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(3)
            .WithHitCount(4 + XValue)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
    }

    private async Task P1Purge(IReadOnlyList<Creature> targets)
    {
        List<PowerModel> debuffs = Creature.Powers.Where(DebuffUtil.IsDebuff).ToList();
        int kinds = debuffs.Select(power => power.Id).Distinct().Count();
        foreach (PowerModel debuff in debuffs)
        {
            await PowerCmd.Remove(debuff);
        }

        PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
        if (kinds > 0)
        {
            await PowerCmd.Apply<StrengthPower>(ctx, Creature, kinds, Creature, null);
        }

        foreach (Creature target in targets)
        {
            if (!target.IsAlive)
            {
                continue;
            }

            await PowerCmd.Apply<StrengthPower>(ctx, target, -3m, Creature, null);
            await PowerCmd.Apply<DexterityPower>(ctx, target, -3m, Creature, null);
            await PowerCmd.Apply<FocusPower>(ctx, target, -3m, Creature, null);
            await PowerCmd.Apply<SpellPowerPower>(ctx, target, -3m, Creature, null);
        }
    }

    private async Task P1Attack31(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(31).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    // ══════════════════════════════════════════════════════════════════
    // P2 招式
    // ══════════════════════════════════════════════════════════════════
    private async Task P2FillHand(IReadOnlyList<Creature> targets)
    {
        if (CombatState is not { } cs)
        {
            return;
        }

        // 2026-12-20 design 修改：不再是「填满手牌」，而是固定将 7 张随机状态牌加入手牌；
        // 仍然是怪塞的（creator:null）→ 不涨 X；往手牌里塞不播特写（用户口径）。
        const int statusCardsToAdd = 7;
        List<CardModel> canonical = Act4StatusPool.CreateCanonicalCards();
        foreach (Creature target in targets)
        {
            if (!target.IsAlive || target.Player is not { } player)
            {
                continue;
            }

            List<CardModel> cards = [];
            for (int i = 0; i < statusCardsToAdd; i++)
            {
                CardModel pick = RunRng.CombatCardGeneration.NextItem(canonical);
                cards.Add(cs.CreateCard(pick, player));
            }

            await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, null, CardPilePosition.Bottom);
        }

        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task P2AttackWithX3(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(6)
            .WithHitCount(3 + XValue)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
    }

    private async Task P2HealAndAttack(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.Heal(Creature, 33m);
        await DamageCmd.Attack(33).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    // ══════════════════════════════════════════════════════════════════
    // P3 招式
    // ══════════════════════════════════════════════════════════════════
    private async Task P3AttackWithTurnAndX(IReadOnlyList<Creature> targets)
    {
        int hits = 3 + XValue;
        await DamageCmd.Attack(12)
            .WithHitCount(hits)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
    }

    private async Task P3Attack99(IReadOnlyList<Creature> targets)
    {
        // 2026-12-20 design 修改：单次重击 = 10 × 当前回合数 T（原 99 固定）。
        decimal damage = 10m * (CombatState?.RoundNumber ?? 1);
        await DamageCmd.Attack(damage).FromMonster(this).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    private async Task P3ConsumeXAndHeal(IReadOnlyList<Creature> targets)
    {
        if (Creature?.GetPower<VariantDemiseXPower>() is not { } xp)
        {
            return;
        }

        PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
        int x = xp.Value;
        if (x < 4)
        {
            if (x > 0)
            {
                await CreatureCmd.Heal(Creature, 10m * x);
                await xp.AddAsync(ctx, -x);
            }
        }
        else
        {
            await xp.AddAsync(ctx, -4);
            await CreatureCmd.Heal(Creature, 40m);
        }
    }
}
