using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Utils;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using Wizard.Scripts.Powers;
using WizardAmnesia = Wizard.Scripts.Cards.Amnesia;

namespace Wizard.Scripts.Monsters;

/// <summary>
/// 异变体：遗忘 / VariantOblivion —— 第四幕精英之一（与「杀戮」同场）。
/// HP 333（A8+ 366）。初始能力：玩家每打出6张牌（每回合0-5计数、回合开始清零）→
/// 随机一张手牌本回合被附着「褪色」（VariantOblivionPower / Faded）。
/// 意图循环：1 将3张失忆加入玩家弃牌堆 → 2 打24 → 3 获得20格挡并打12 → 1。
/// </summary>
public class VariantOblivion : CustomMonsterModel
{
    private const string VisualsScenePath = "res://Wizard/scenes/monsters/variant_oblivion.tscn";

    private const string MoveAmnesia = "AMNESIA_MOVE";
    private const string MoveStrike = "STRIKE_MOVE";
    private const string MoveGuard = "GUARD_MOVE";

    public override int MinInitialHp =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 366, 333);

    public override int MaxInitialHp => MinInitialHp;

    public override string? CustomVisualPath => VisualsScenePath;

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        // 【遗忘】每名玩家独立计数 → 每人一份 InstancedPerApplier 实例（Applier=该玩家）。
        // 不能 ApplySelf（那会把 Applier 设成怪物，四人共用一个计数）。
        PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
        foreach (Player player in CombatState.Players)
        {
            await PowerCmd.Apply<VariantOblivionPower>(ctx, Creature, 1m, player.Creature, null);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState amnesia = new(MoveAmnesia, AmnesiaMove, new StatusIntent(3));
        MoveState strike = new(MoveStrike, StrikeMove, new SingleAttackIntent(24));
        MoveState guard = new(MoveGuard, GuardMove, new DefendIntent(), new SingleAttackIntent(12));

        amnesia.FollowUpState = strike;
        strike.FollowUpState = guard;
        guard.FollowUpState = amnesia;

        return new MonsterMoveStateMachine([amnesia, strike, guard], amnesia);
    }

    private async Task AmnesiaMove(IReadOnlyList<Creature> targets)
    {
        // 3 张本 mod 的失忆（WIZARD-AMNESIA）进每个玩家的弃牌堆；加牌演出走官方的 AddToCombatAndPreview。
        await CardPileCmd.AddToCombatAndPreview<WizardAmnesia>(
            targets, PileType.Discard, 3, null, CardPilePosition.Bottom);
    }

    private async Task StrikeMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(24)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
    }

    private async Task GuardMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.GainBlock(Creature, 20m, ValueProp.Move, null);
        await DamageCmd.Attack(12)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
    }
}
