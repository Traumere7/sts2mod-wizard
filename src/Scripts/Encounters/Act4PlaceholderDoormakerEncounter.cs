using System.Collections.Generic;
using BaseLib.Abstracts;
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

    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<VolcanicBeast>().ToMutable(), null),
    ];
}
