using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using Wizard.Scripts.Powers;

namespace Wizard.Scripts.Monsters;

/// <summary>
/// Doormaker（门扉缔造者）—— 从 v0.103 快照（DoormakerMod）逐机制移植到 0.115。不改机制：
/// HP 489（A8+ 512）；开场 DRAMATIC_OPEN 前 HP 显示无限（999999999/无限，HpDisplay.InfiniteWithoutNumbers）、
/// 名字不使用旧「门扉」名（两种形态都叫 □□□□□（已删除））。
/// 招式循环：DRAMATIC_OPEN → HUNGER → SCRUTINY → GRASP → HUNGER …（后三招循环）。
/// 阶段能力：Hunger（攻击/技能牌获得 Exhaust + 吞噬）→ Scrutiny（不能额外抽牌）→ Grasp（所有牌变为沉重：打出失1能量）。
/// 数值：Hunger 伤害 30/35、Scrutiny 24/26、Grasp 10×2/11×2 且力量+3/+4（A9+ 为 35/26/11/4）。
/// 图片：4 张旧占位图切换，音乐 queen_progress 参数同快照。
/// </summary>
public sealed class Doormaker : CustomMonsterModel
{
    private const string VisualsScenePath = "res://Wizard/scenes/monsters/doormaker.tscn";

    private const string Image1 = "res://Wizard/images/monsters/doormaker/door_maker_placeholder_1.png";
    private const string Image2 = "res://Wizard/images/monsters/doormaker/door_maker_placeholder_2.png";
    private const string Image3 = "res://Wizard/images/monsters/doormaker/door_maker_placeholder_3.png";
    private const string Image4 = "res://Wizard/images/monsters/doormaker/door_maker_placeholder_4.png";

    private int _originalHp;

    /// <summary>快照保留的状态位（旧版用于 Title 换名/门扉；当前两种显示名相同，仅保留语义）。</summary>
    private bool _isPortalOpen;

    public override int MinInitialHp =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 512, 489);

    public override int MaxInitialHp => MinInitialHp;

    private int HungerDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 35, 30);

    private int ScrutinyDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 26, 24);

    private int GraspDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 11, 10);

    private int GraspStrengthGain => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 4, 3);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    public override string? CustomVisualPath => VisualsScenePath;

    public override NCreatureVisuals? CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        _originalHp = Creature.MaxHp;
        await CreatureCmd.SetMaxAndCurrentHp(Creature, 999999999m);
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState dramaticOpen = new("DRAMATIC_OPEN_MOVE", DramaticOpenMove, new SummonIntent());
        MoveState hunger = new("HUNGER_MOVE", HungerMove, new SingleAttackIntent(HungerDamage));
        MoveState scrutiny = new("SCRUTINY_MOVE", ScrutinyMove, new SingleAttackIntent(ScrutinyDamage));
        MoveState grasp = new("GRASP_MOVE", GraspMove,
            new MultiAttackIntent(GraspDamage, 2), new BuffIntent());

        dramaticOpen.FollowUpState = hunger;
        hunger.FollowUpState = scrutiny;
        scrutiny.FollowUpState = grasp;
        grasp.FollowUpState = hunger;

        return new MonsterMoveStateMachine([dramaticOpen, hunger, scrutiny, grasp], dramaticOpen);
    }

    private async Task DramaticOpenMove(IReadOnlyList<Creature> targets)
    {
        _isPortalOpen = true;
        await CreatureCmd.SetMaxAndCurrentHp(Creature, _originalHp);
        foreach (PowerModel power in Creature.Powers.ToList())
        {
            await PowerCmd.Remove(power);
        }

        Creature.HpDisplay = HpDisplay.Normal;
        await SwapPhasePower<HungerPower>();
        UpdateVisual(Image3);
        await Cmd.CustomScaledWait(0.2f, 0.6f);
        TalkCmd.Play(
            new LocString("monsters", "WIZARD-DOORMAKER.moves.DRAMATIC_OPEN.speakLine"),
            Creature,
            VfxColor.Purple,
            VfxDuration.Forever);
        await Cmd.CustomScaledWait(0.2f, 0.6f);
        NRunMusicController.Instance?.UpdateMusicParameter("queen_progress", 1f);
    }

    private async Task HungerMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(HungerDamage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
        await SwapPhasePower<ScrutinyPower>();
        await Cmd.Wait(0.2f);
        UpdateVisual(Image2);
    }

    private async Task ScrutinyMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(ScrutinyDamage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_bite")
            .Execute(null);
        await SwapPhasePower<GraspPower>();
        await Cmd.Wait(0.2f);
        UpdateVisual(Image4);
    }

    private async Task GraspMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(GraspDamage)
            .WithHitCount(2)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.15f)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), Creature, GraspStrengthGain, Creature, null);
        await SwapPhasePower<HungerPower>();
        await Cmd.Wait(0.2f);
        UpdateVisual(Image3);
    }

    private async Task SwapPhasePower<T>() where T : PowerModel
    {
        if (Creature.HasPower<HungerPower>())
        {
            await PowerCmd.Remove<HungerPower>(Creature);
        }

        if (Creature.HasPower<ScrutinyPower>())
        {
            await PowerCmd.Remove<ScrutinyPower>(Creature);
        }

        if (Creature.HasPower<GraspPower>())
        {
            await PowerCmd.Remove<GraspPower>(Creature);
        }

        await PowerCmd.Apply<T>(
            new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private void UpdateVisual(string imagePath)
    {
        NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
        if (node == null)
        {
            return;
        }

        Node2D? currentBody = node.Visuals?.GetCurrentBody();
        if (currentBody is not Sprite2D sprite)
        {
            return;
        }

        sprite.Texture = PreloadManager.Cache.GetTexture2D(imagePath);
        Vector2 scale = currentBody.Scale;
        Tween tween = node.CreateTween();
        tween.TweenProperty(currentBody, "scale", scale, 1.2f)
            .From(scale * 0.5f)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Sine);
        tween.Parallel()
            .TweenProperty(currentBody, "modulate", Colors.White, 0.5f)
            .From(Colors.Black);
    }

    public override Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength)
    {
        if (creature == Creature)
        {
            NRunMusicController.Instance?.UpdateMusicParameter("queen_progress", 5f);
        }

        return Task.CompletedTask;
    }
}
