using System.Collections.Generic;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;

namespace Wizard.Scripts.Acts;

/// <summary>
/// 密室：固定 5 节点单线图。
///   Starting → BossMapPoint（Doormaker） → 休息处 → 商店 → 精英 → SecondBossMapPoint（VariantDemiseBoss）
/// 两个 Boss 走原版双 Boss 通道（SecondBossMapPoint）；Grid 只放中间三个普通节点。
/// 读档走 SavedActMap（保留 SecondBossPoint），不重新走本构造。
/// </summary>
public class BackroomMap : ActMap
{
    private readonly MapPoint?[,] _grid = new MapPoint?[7, 4];

    public override MapPoint BossMapPoint { get; }

    public override MapPoint StartingMapPoint { get; }

    public override MapPoint? SecondBossMapPoint { get; }

    protected override MapPoint?[,] Grid => _grid;

    public BackroomMap(IRunState state)
    {
        StartingMapPoint = new MapPoint(3, 0);

        BossMapPoint = new MapPoint(3, 4) { PointType = MapPointType.Boss };
        SecondBossMapPoint = new MapPoint(3, 5) { PointType = MapPointType.Boss };

        var rest = new MapPoint(3, 1) { PointType = MapPointType.RestSite };
        var shop = new MapPoint(3, 2) { PointType = MapPointType.Shop };
        var elite = new MapPoint(3, 3) { PointType = MapPointType.Elite };

        _grid[3, 1] = rest;
        _grid[3, 2] = shop;
        _grid[3, 3] = elite;

        StartingMapPoint.AddChildPoint(BossMapPoint);
        BossMapPoint.AddChildPoint(rest);
        rest.AddChildPoint(shop);
        shop.AddChildPoint(elite);
        elite.AddChildPoint(SecondBossMapPoint);
    }
}
