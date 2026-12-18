using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Encounters;

/// <summary>
/// M1 占位 normal 遭遇：第四幕地图里没有普通战斗节点，它**只是**为了 RoomSet.normalEncounters
/// 非空（空的 List 会被存档序列化省略→读档时 null → RoomSet.FromSave 崩）。
/// </summary>
public class Act4PlaceholderNormalEncounter : CustomEncounterModel
{
    public Act4PlaceholderNormalEncounter() : base(RoomType.Monster)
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
