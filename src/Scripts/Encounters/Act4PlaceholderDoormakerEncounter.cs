using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Encounters;

/// <summary>M1 临时占位：第四幕第一场 Boss 战。M4 用快照移植的 DoormakerBoss 取代。</summary>
public class Act4PlaceholderDoormakerEncounter : CustomEncounterModel
{
    public Act4PlaceholderDoormakerEncounter() : base(RoomType.Boss)
    {
    }

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
    [
        ModelDb.Monster<VolcanicBeast>(),
    ];

    // M1 占位图标：用快照里的 Doormaker Boss 图标（M4 真移植后同样使用）。
    public override string BossNodePath =>
        "res://Wizard/images/map/placeholder/doormaker_boss_icon";

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    public override string? CustomRunHistoryIconPath =>
        "res://Wizard/images/ui/run_history/doormaker_boss.png";

    public override string? CustomRunHistoryIconOutlinePath =>
        "res://Wizard/images/ui/run_history/doormaker_boss_outline.png";

    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<VolcanicBeast>().ToMutable(), null),
    ];
}
