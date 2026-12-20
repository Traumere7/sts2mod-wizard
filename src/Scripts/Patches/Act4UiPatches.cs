using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Patches;

/// <summary>
/// Backroom 的起始点未指派类型（Unassigned）→ 点它会被原版判为 "Unexpected RoomType: Unassigned"。
/// 进入 Act4 后由 Act4Flow 自动走一次起始点（EnterMapCoord(starting)）；
/// 这里把 Backroom 的起始点 RoomType 映射成 MapRoom（无内容的空转），让这一步正常完成并
/// 把起点标为已访问、其子节点（第一个 Boss）变成可走。存档里 visited 含起点后再读档也是同一路径。
/// </summary>
[HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
internal static class Act4StartingRoomTypePatch
{
    [HarmonyPrefix]
    private static bool Prefix(RunManager __instance, MapPointType pointType, ref RoomType __result)
    {
        RunState? state = Act4Flow.GetState(__instance);
        if (state?.Act is Backroom && pointType == MapPointType.Unassigned)
        {
            __result = RoomType.Map;
            return false;
        }

        return true;
    }
}

/// <summary>
/// 原版双 Boss 的可走性在 NMapScreen.RecalculateTravelability 里是硬编码的：
///  · 第一 Boss 之后一定直接把 SecondBossMapPoint 变可走；
///  · Grid 最后一行之后一定把 BossMapPoint 变可走。
/// 本幕的流程是 Boss(Doormaker) → Rest → Shop → Elite → SecondBoss(Death)，所以对 BackroomMap
/// 覆盖为「按 Children 走」：所有点先 Untravelable；已访问 Traveled；当前点（最后一个 visited）的
/// Children → Travelable。没有 visited（刚进幕）时保持原版——起点 Travelable。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
internal static class Act4MapTravelabilityPatch
{
    [HarmonyPostfix]
    private static void Postfix(NMapScreen __instance) => Reapply(__instance);

    /// <summary>
    /// 也供 NMapScreen.Open 的 postfix 调：从火堆/商店返回地图时若 Open 早退（IsOpen）没再走到原版
    /// RecalculateTravelability，仍可强制把 Backroom 的节点按「最后已访问节点的 Children」刷新。
    /// 返回 true 表示这是 Backroom 图且已经重算。
    /// </summary>
    internal static bool Reapply(NMapScreen __instance)
    {
        Traverse tr = Traverse.Create(__instance);
        IRunState? state = tr.Field("_runState").GetValue<IRunState>();
        // ⚠️ 存档读回来后 State.Map 是 SavedActMap，不是 BackroomMap！用 Act 判定，别用 Map 的运行时类型。
        if (state?.Act is not Backroom)
        {
            return false;
        }

        ActMap map = state.Map;
        Dictionary<MapCoord, NMapPoint>? dict =
            tr.Field("_mapPointDictionary").GetValue<Dictionary<MapCoord, NMapPoint>>();
        if (dict == null || dict.Count == 0)
        {
            return false;
        }

        foreach (NMapPoint point in dict.Values)
        {
            point.State = MapPointState.Untravelable;
        }

        IReadOnlyList<MapCoord> visited = state.VisitedMapCoords;
        foreach (MapCoord coord in visited)
        {
            if (dict.TryGetValue(coord, out NMapPoint? node))
            {
                node.State = MapPointState.Traveled;
            }
        }

        if (visited.Count == 0)
        {
            if (dict.TryGetValue(map.StartingMapPoint.coord, out NMapPoint? start))
            {
                start.State = MapPointState.Travelable;
            }

            return true;
        }

        if (!dict.TryGetValue(visited[visited.Count - 1], out NMapPoint? current))
        {
            return true;
        }

        foreach (MapPoint child in current.Point.Children)
        {
            if (dict.TryGetValue(child.coord, out NMapPoint? next))
            {
                next.State = MapPointState.Travelable;
            }
        }

        return true;
    }
}

/// <summary>
/// 回到地图（火堆/商店之后）时 NMapScreen.Open 会早退（IsOpen）而不重算 travelability 的兜底：
/// 打开后的 postfix 强制按 VisitedMapCoords 再套一次 Backroom 的可走性并刷新视觉。
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
internal static class Act4MapOpenRefreshPatch
{
    [HarmonyPostfix]
    private static void Postfix(NMapScreen __instance)
    {
        if (Act4MapTravelabilityPatch.Reapply(__instance))
        {
            __instance.RefreshAllPointVisuals();
        }
    }
}

/// <summary>
/// BackroomMap 的纵向摆位（原版 LayOutPoints 的公式面向 13+ 行的标准地图；我们只有 4 个 grid 点，
/// 公式把它们拉得很开，且两个 Boss 点被写死在最顶，线会横跨整张图/超出地图）。
/// 在 SetMap 完成后按「从下到上 = 流程顺序」排成一条紧凑的竖线，并重建连线：
///   Starting(0,420) → Boss(0,245) → Rest(0,65) → Shop(0,-125) → Elite(0,-315) → SecondBoss(0,-500)
/// </summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class Act4MapLayoutPatch
{
    [HarmonyPostfix]
    private static void Postfix(NMapScreen __instance, ActMap map)
    {
        Traverse tr = Traverse.Create(__instance);
        IRunState? runState = tr.Field("_runState").GetValue<IRunState>();
        // ⚠️ S/L 后 map 是 SavedActMap（GetAllMapPoints/坐标/children 与 BackroomMap 一致），
        // 原来 `map is BackroomMap` 直接 return 会让布局、线重画、可走性全部回退原版。
        if (runState?.Act is not Backroom)
        {
            return;
        }

        Dictionary<MapCoord, NMapPoint>? dict =
            tr.Field("_mapPointDictionary").GetValue<Dictionary<MapCoord, NMapPoint>>();
        if (dict == null)
        {
            return;
        }

        // ⚠️ 坐标是 1920×1080 layout 空间：x=0 会在屏幕最左外（实测节点整个歪到地图外）。
        // 标准图第 3 列的中心 x = 460 + 3*150 = 910；用 ToCenterAnchoredPosition 适配实际容器。
        Control? points = tr.Field("_points").GetValue<Control>();
        MethodInfo? toCenterAnchored = typeof(NMapScreen).GetMethod(
            "ToCenterAnchoredPosition", BindingFlags.Static | BindingFlags.NonPublic);

        foreach (KeyValuePair<MapCoord, NMapPoint> kv in dict)
        {
            MapCoord coord = kv.Key;
            float y;
            if (coord == map.StartingMapPoint.coord)
            {
                y = 420f;
            }
            else if (coord == map.BossMapPoint.coord)
            {
                y = 245f;
            }
            else if (map.SecondBossMapPoint != null && coord == map.SecondBossMapPoint.coord)
            {
                y = -500f;
            }
            else
            {
                y = coord.row switch
                {
                    1 => 65f,   // RestSite
                    2 => -125f, // Shop
                    3 => -315f, // Elite
                    _ => -100f,
                };
            }

            Vector2 target = new Vector2(910f, y);
            if (points != null && toCenterAnchored != null)
            {
                target = (Vector2)toCenterAnchored.Invoke(null, new object[] { target, points.Size })!;
            }

            kv.Value.Position = target;
        }

        // 旧连线是按原来的远点画的 → 清掉重建。
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>? paths =
            tr.Field("_paths").GetValue<Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>>();
        Control? pathsContainer = tr.Field("_pathsContainer").GetValue<Control>();
        if (paths == null || pathsContainer == null)
        {
            return;
        }

        foreach (Node child in pathsContainer.GetChildren())
        {
            pathsContainer.RemoveChild(child);
            child.QueueFree();
        }

        paths.Clear();

        MethodInfo? drawPaths = AccessTools.Method(typeof(NMapScreen), "DrawPaths");
        if (drawPaths == null)
        {
            return;
        }

        foreach (NMapPoint node in dict.Values)
        {
            drawPaths.Invoke(__instance, new object[] { node, node.Point });
        }

        // 重置已走路径的高亮（SetMap 原先只给旧线条上色）。
        IRunState? state = runState;
        if (state == null)
        {
            return;
        }

        IReadOnlyList<MapCoord> visited = state.VisitedMapCoords;
        for (int i = 0; i < visited.Count - 1; i++)
        {
            if (paths.TryGetValue((visited[i], visited[i + 1]), out IReadOnlyList<TextureRect>? line))
            {
                foreach (TextureRect rect in line)
                {
                    rect.Modulate = state.Act.MapTraveledColor;
                    rect.Scale = Vector2.One * 1.2f;
                }
            }
        }
    }
}

/// <summary>
/// 顶栏 Boss 小图标：原版双 Boss 会在顶栏并排显示 Boss 与 SecondBoss 两个徽记。
/// 用户要求：Doormaker 只画地图节点，不上顶栏；顶栏小图标只有 VariantDemiseBoss（第二 Boss）。
/// 把 private ShouldOnlyShowSecondBossIcon 的 getter 在 Backroom 里恒定为 true ⇒
/// RefreshBossIcon 用 SecondBossEncounter（Death）的图标，且不创建第二小图标。
/// </summary>
[HarmonyPatch(typeof(NTopBarBossIcon), "get_ShouldOnlyShowSecondBossIcon")]
internal static class Act4TopBarBossIconPatch
{
    [HarmonyPostfix]
    private static void Postfix(NTopBarBossIcon __instance, ref bool __result)
    {
        IRunState? state = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
        if (state?.Act is Backroom)
        {
            __result = true;
        }
    }
}
