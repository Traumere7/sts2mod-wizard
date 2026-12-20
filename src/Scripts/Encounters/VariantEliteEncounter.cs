using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Wizard.Scripts.Audio;
using Wizard.Scripts.Monsters;

namespace Wizard.Scripts.Encounters;

/// <summary>第四幕精英战（M1 占位：借用 VolcanicBeast；M2 换成 杀戮+遗忘 两怪）。</summary>
public class VariantEliteEncounter : CustomEncounterModel
{
    public VariantEliteEncounter() : base(RoomType.Elite)
    {
    }

    /// <summary>两个小异变体（杀戮+遗忘）用 ACT4_COMMON。</summary>
    public override string CustomBgm => Act4Music.CommonPath;

    /// <summary>双怪精英战的站位（场景里 Marker2D first / second）。</summary>
    public override string? CustomScenePath =>
        "res://Wizard/scenes/encounters/variant_elite_encounter.tscn";

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
    [
        ModelDb.Monster<VariantSlaughter>(),
        ModelDb.Monster<VariantOblivion>(),
    ];

    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<VariantOblivion>().ToMutable(), "first"),
        (ModelDb.Monster<VariantSlaughter>().ToMutable(), "second"),
    ];
}
