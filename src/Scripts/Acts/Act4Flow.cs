using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Save;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using Wizard.Scripts.Encounters;
using Wizard.Scripts.Events;
using Wizard.Scripts.Relics;

namespace Wizard.Scripts.Acts;

/// <summary>
/// 第四幕流程 helper：入口判定 / 造幕 / 入幕回血。补丁在 Act4FlowPatches。
/// </summary>
internal static class Act4Flow
{
    private static readonly PropertyInfo StateProperty =
        typeof(RunManager).GetProperty("State", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;

    public static RunState? GetState(RunManager manager) => (RunState?)StateProperty.GetValue(manager);

    /// <summary>多人时也要**全员**持有 ThePass（单人即自己）。</summary>
    public static bool AllPlayersHavePass(RunState state) =>
        state.Players.All(p => p.Relics.Any(r => r is ThePass));

    public static bool HasBackroom(RunState state) => state.Acts.Any(a => a is Backroom);

    public static bool IsArchitectRoom(RunState state) =>
        state.CurrentRoom is EventRoom room && room.CanonicalEvent is TheArchitect;

    /// <summary>建筑师事件结束（持证）→ 可进第四幕。</summary>
    public static bool CanEnterAfterArchitect(RunState state) =>
        state.CurrentActIndex == 2
        && IsArchitectRoom(state)
        && !HasBackroom(state)
        && AllPlayersHavePass(state);

    private static Backroom CreateBackroomModel()
    {
        Backroom act = (Backroom)ModelDb.Act<Backroom>().ToMutable();
        act.SetRooms(CreateBackroomRooms());
        return act;
    }

    private static RoomSet CreateBackroomRooms()
    {
        // 手动装 RoomSet（不走 GenerateRooms → 避开 A10 DoubleBoss 的随机第二 Boss）。
        RoomSet rooms = new();
        rooms.Boss = ModelDb.Encounter<DoormakerBoss>();             // M4：真 Doormaker（旧版快照移植）
        rooms.SecondBoss = ModelDb.Encounter<VariantDemiseBoss>();   // 最终 Boss
        rooms.eliteEncounters.Add(ModelDb.Encounter<VariantEliteEncounter>());

        // ⚠️ events 与 normalEncounters 必须非空：
        // RoomSet.ToSave 里 Space 标记 SaveIfNotCollectionEmptyOrNull，空表会从 JSON 里省略，
        // 读档时 save.EventIds / NormalEncounterIds == null → RoomSet.FromSave 的 .Select 抛
        // ArgumentNullException（实测：读档进 Act4 时崩）。
        // 第四幕地图没有普通战/事件节点；这两个列表只用于让存档往返不爆。
        rooms.events.Add(ModelDb.Event<TicketsMachine>());
        rooms.normalEncounters.Add(ModelDb.Encounter<Act4PlaceholderNormalEncounter>());

        return rooms;
    }

    /// <summary>幂等：把 Backroom append 到 RunState.Acts；返回是否刚刚追加。</summary>
    public static bool AppendBackroom(RunState state)
    {
        Backroom? existing = state.Acts.OfType<Backroom>().FirstOrDefault();
        if (existing != null)
        {
            // 开发存档迁移：旧占位 Doormaker（M1 的 Act4PlaceholderDoormakerEncounter）换成 M4 真 Doormaker。
            if (existing.BossEncounter is Act4PlaceholderDoormakerEncounter)
            {
                existing.SetRooms(CreateBackroomRooms());
            }

            return false;
        }

        Backroom act = CreateBackroomModel();

        if (state.Acts is List<ActModel> list)
        {
            list.Add(act);
        }
        else
        {
            // 防御：某天 Acts 不是 List 时，走私有 setter 替换成新 list。
            PropertyInfo prop = typeof(RunState).GetProperty("Acts", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
            prop.SetValue(state, new List<ActModel>(state.Acts) { act });
        }

        return true;
    }

    /// <summary>
    /// 进入第四幕时回血：照原版 AncientEventModel.BeforeEventStarted 的公式
    /// （失血 100%；A2 WearyTraveler 以上 ×0.8），对每个玩家各算各的。
    /// </summary>
    public static async Task HealOnBackroomEntryAsync(RunState state)
    {
        foreach (Player player in state.Players)
        {
            decimal amount = player.Creature.MaxHp - player.Creature.CurrentHp;
            if (RunManager.Instance.HasAscension(AscensionLevel.WearyTraveler))
            {
                amount *= 0.8m;
            }

            if (amount > 0m)
            {
                await CreatureCmd.Heal(player.Creature, amount, playAnim: false);
            }
        }
    }

    private static int FindBackroomIndex(RunState state)
    {
        for (int i = 0; i < state.Acts.Count; i++)
        {
            if (state.Acts[i] is Backroom)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// 控制台反复 act 4 时必须把这一轮的进度清回「刚进幕」。只清已访问坐标是不够的：
    ///  · RoomSet.bossEncountersVisited 残留 → NextBossEncounter 返回 SecondBoss（Death）而不是 Boss（Doormaker）；
    ///  · elite/normal/events 的 visited 计数也可能残留；
    ///  · map_point_history 按行索引，上一轮条目残留会让历史/悬停错位。
    /// </summary>
    private static void ResetBackroomProgress(RunState state, int actIndex)
    {
        if (actIndex < 0 || actIndex >= state.Acts.Count || state.Acts[actIndex] is not Backroom act)
        {
            return;
        }

        RoomSet rooms = act.GetRoomsDebug();
        rooms.bossEncountersVisited = 0;
        rooms.eliteEncountersVisited = 0;
        rooms.normalEncountersVisited = 0;
        rooms.eventsVisited = 0;

        FieldInfo? historyField = typeof(RunState).GetField(
            "_mapPointHistory", BindingFlags.Instance | BindingFlags.NonPublic);
        if (historyField?.GetValue(state) is List<List<MapPointHistoryEntry>> histories
            && actIndex < histories.Count)
        {
            histories[actIndex].Clear();
        }
    }

    /// <summary>
    /// 终极胜利（Demise 后点“前进”）的无倒下动画版 WinRun：
    /// 原版 RunManager.WinRun 会 OnEnded(isVictory:true) → GuaranteeKillAllPlayers（玩家角色播死亡/倒下动画）→ ShowGameOverScreen。
    /// 用户口径（2026-12-21）：角色就站着，直接进入胜利结算。故只做 OnEnded + ShowGameOverScreen，跳过 kill。
    /// </summary>
    public static Task WinRunStandingAsync(RunManager manager)
    {
        if (GetState(manager) == null)
        {
            return Task.CompletedTask;
        }

        PostRunProgressUpdateResult result = manager.OnEnded(isVictory: true);
        NRun.Instance?.ShowGameOverScreen(result);
        return Task.CompletedTask;
    }

    public static async Task EnterBackroomAsync(RunManager manager, RunState state)
    {
        AppendBackroom(state);
        int backroomIndex = FindBackroomIndex(state);
        if (backroomIndex < 0)
        {
            return;
        }

        // 每次进入（正常进幕 or 控制台重进）都重置本幕一轮的进度 + 清空该幕地图历史。
        ResetBackroomProgress(state, backroomIndex);
        await HealOnBackroomEntryAsync(state);
        await manager.EnterAct(backroomIndex);

        // Backroom 的 StartingMapPoint 是 Unassigned（原版后面几幕的起点是 Ancient 事件）。
        // Act4StartingRoomTypePatch 把 Backroom 的 Unassigned → RoomType.Map：
        // 自动走一次起点（空 MapRoom），visited 记上起点，Boss 节点（第一个子节点）就变为可走。
        // EnterAct 内部 ClearVisitedMapCoordsDebug() 每次都会清空 visited，因此重进也会重新走这一步。
        if (state.Act is Backroom && state.CurrentActIndex == backroomIndex
            && state.VisitedMapCoords.Count == 0)
        {
            // 起点是 Unassigned（问号）：不能走多人地图投票（会要求所有人对问号投票而卡住），
            // 必须在 EnterAct 后静默直走掉——和原版 Act1 无 Neow 时的自动起点分支同款：
            // InitMarker → EnterMapCoord(start)（不走 MapSelectionSynchronizer）→ RefreshAllMapPointVotes。
            // EnterNextAct 在 ActChangeSynchronizer.MoveToNextAct 里每台机器都会调用，所以全员各跑一次同样的直走。
            if (NRun.Instance != null)
            {
                NMapScreen.Instance?.InitMarker(state.Map.StartingMapPoint.coord);
            }

            await manager.EnterMapCoord(state.Map.StartingMapPoint.coord);
            NMapScreen.Instance?.RefreshAllMapPointVotes();
        }
    }
}
