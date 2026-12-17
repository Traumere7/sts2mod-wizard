using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Encounters;

/// <summary>
/// 第四幕最终 Boss「异变体：死亡」的遭遇（M1 占位内容：借用 VolcanicBeast 的木桩战）。
/// 名字 / Id 已按美术素材冻结：VariantDemiseBoss / WIZARD-VARIANT_DEMISE_BOSS。
/// 真正的 VariantDemise 怪物与机制在 M3 接入。
/// </summary>
public class VariantDemiseBoss : CustomEncounterModel
{
    public VariantDemiseBoss() : base(RoomType.Boss)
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
