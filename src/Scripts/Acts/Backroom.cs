using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Wizard.Scripts.Acts;

/// <summary>
/// 第四幕「密室 / Backroom」——隐藏幕（Index = -1）。
/// 不注册进普通幕池（CustomActModel(0) → Index=-1；ModelDb.ActsByIndex 跳过负 index），
/// 只在「建筑师 + 全员持 ThePass」时由 Act4FlowPatches 运行时追加到 RunState.Acts。
/// 节点顺序由 BackroomMap 固定：Boss(Doormaker) → 休息处 → 商店 → 精英 → Boss(VariantDemiseBoss)。
/// </summary>
public class Backroom : CustomActModel
{
    public Backroom() : base(0)
    {
    }

    public override IEnumerable<EncounterModel> GenerateAllEncounters() => [];

    public override IEnumerable<EventModel> AllEvents => [];

    public override IEnumerable<AncientEventModel> AllAncients => [];

    protected override int BaseNumberOfRooms => 5;

    // 地图底图 / 休息处背景暂复用第三幕（M5 再换 Backroom 专属素材）。
    protected override string CustomMapTopBgPath =>
        "res://images/packed/map/map_bgs/glory/map_top_glory.png";

    protected override string CustomMapMidBgPath =>
        "res://images/packed/map/map_bgs/glory/map_middle_glory.png";

    protected override string CustomMapBotBgPath =>
        "res://images/packed/map/map_bgs/glory/map_bottom_glory.png";

    protected override string CustomRestSiteBackgroundPath =>
        "res://scenes/rest_site/glory_rest_site.tscn";

    protected override ActMap? CustomCreateMap(RunState runState, bool replaceTreasureWithElites)
    {
        return new BackroomMap(runState);
    }

    /// <summary>
    /// 2026-12-18：换上用户提供的第 4 幕战斗背景图（art/backroom_background.png → images/backgrounds/backroom_background.png）。
    /// 通过 BaseLib 的 CustomBackgroundAssets 指定自定义 NCombatBackground 场景 + 唯一的 Layer_00 贴图层（2048×960 → 同 glory 的 2880×1350 画幅）。
    /// </summary>
    protected override BackgroundAssets CustomGenerateBackgroundAssets(Rng rng)
    {
        return new CustomBackgroundAssets(
            "res://Wizard/scenes/backgrounds/backroom/backroom_background.tscn",
            new List<string>
            {
                "res://Wizard/scenes/backgrounds/backroom/layers/backroom_bg_00_a.tscn",
            },
            null!);
    }
}
