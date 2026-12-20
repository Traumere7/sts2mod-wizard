using System.Collections.Generic;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Audio;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Encounters;

/// <summary>
/// Doormaker 的遭遇（M4 从 v0.103 快照 DoormakerBoss 移植）。原版 boss 房：BOSS 房、无背景覆盖、
/// 自定义音乐 act3_boss_queen、镜头 0.9 + 下移60；地图只画 Doormaker 的 boss 图标（不显示顶栏小图标，
/// 由 Act4TopBarBossIconPatch 保证 Backroom 只显示最终 Boss VariantDemise 的小图标）。
/// </summary>
public class DoormakerBoss : CustomEncounterModel
{
    public DoormakerBoss() : base(RoomType.Boss)
    {
    }

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    public override string BossNodePath =>
        "res://Wizard/images/map/placeholder/doormaker_boss_icon";

    public override string CustomBgm => Act4Music.CommonPath;

    protected override bool HasCustomBackground => false;

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
    [
        ModelDb.Monster<Doormaker>(),
    ];

    public override IEnumerable<string> ExtraAssetPaths => [];

    public override float GetCameraScaling() => 0.9f;

    public override Vector2 GetCameraOffset() => Vector2.Down * 60f;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<Doormaker>().ToMutable(), null),
    ];

    public override bool IsValidForAct(ActModel act) => false;

    // 原版顶栏/房间图标找 run_history；保留路径避免进入 Boss 房时缺图（真正顶栏 Boss 图标被 patch 隐藏）。
    public override string? CustomRunHistoryIconPath =>
        "res://Wizard/images/ui/run_history/doormaker_boss.png";

    public override string? CustomRunHistoryIconOutlinePath =>
        "res://Wizard/images/ui/run_history/doormaker_boss_outline.png";
}
