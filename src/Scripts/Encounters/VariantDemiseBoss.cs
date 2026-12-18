using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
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

    /// <summary>地图 Boss 节点：0.115 在 BossNodeSpineResource==null 时读 BossNodePath+".png"/"_outline.png"。</summary>
    public override string BossNodePath =>
        "res://Wizard/images/map/placeholder/wizard-variant_demise_boss_icon";

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    /// <summary>顶栏/运行历史的 88×88 小徽记（只有最终 Boss 用，Doormaker 不显示）。</summary>
    public override string? CustomRunHistoryIconPath =>
        "res://Wizard/images/ui/run_history/wizard-variant_demise_boss.png";

    public override string? CustomRunHistoryIconOutlinePath =>
        "res://Wizard/images/ui/run_history/wizard-variant_demise_boss_outline.png";

    public override bool IsValidForAct(ActModel act) => false;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<VolcanicBeast>().ToMutable(), null),
    ];
}
