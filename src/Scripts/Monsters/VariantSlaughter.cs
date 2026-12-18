using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Utils;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Wizard.Scripts.Powers;

namespace Wizard.Scripts.Monsters;

/// <summary>
/// 异变体：杀戮 / VariantSlaughter —— 第四幕精英之一（与「遗忘」同场）。
/// HP 333（A8+ 366）。
/// 初始能力：该敌人被玩家给予一次负面效果 → 力量 +1（VariantSlaughterPower）。
/// 意图循环：1 打5×4 → 2 给玩家 2易伤/2虚弱/2脆弱 → 3 打28 + 力量+2 → 1。
/// M2 实现；占位美术为 variant_slaughter.png。
/// </summary>
public class VariantSlaughter : CustomMonsterModel
{
    private const string VisualsScenePath = "res://Wizard/scenes/monsters/variant_slaughter.tscn";

    private const string MoveFlay = "FLAY_MOVE";
    private const string MoveCurse = "HEX_MOVE";
    private const string MoveSmash = "SMASH_MOVE";

    public override int MinInitialHp =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 366, 333);

    public override int MaxInitialHp => MinInitialHp;

    public override string? CustomVisualPath => VisualsScenePath;

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await MonsterActions.ApplySelf<VariantSlaughterPower>(this, 1m);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flay = new(MoveFlay, FlayMove, new MultiAttackIntent(5, 4));
        MoveState hex = new(MoveCurse, HexMove, new DebuffIntent());
        MoveState smash = new(MoveSmash, SmashMove, new SingleAttackIntent(28), new BuffIntent());

        flay.FollowUpState = hex;
        hex.FollowUpState = smash;
        smash.FollowUpState = flay;

        return new MonsterMoveStateMachine([flay, hex, smash], flay);
    }

    private async Task FlayMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(5)
            .WithHitCount(4)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(null);
    }

    private async Task HexMove(IReadOnlyList<Creature> targets)
    {
        foreach (Creature target in targets)
        {
            if (!target.IsAlive)
            {
                continue;
            }

            await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), target, 2, Creature, null);
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 2, Creature, null);
            await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, 2, Creature, null);
        }
    }

    private async Task SmashMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(28)
            .FromMonster(this)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);

        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null);
    }
}
