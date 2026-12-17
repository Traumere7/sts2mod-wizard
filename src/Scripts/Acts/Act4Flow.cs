using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Encounters;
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

        // 手动装 RoomSet（不走 GenerateRooms → 避开 A10 DoubleBoss 的随机第二 Boss）。
        RoomSet rooms = new();
        rooms.Boss = ModelDb.Encounter<Act4PlaceholderDoormakerEncounter>(); // M4 换成 DoormakerBoss
        rooms.SecondBoss = ModelDb.Encounter<VariantDemiseBoss>();             // 最终 Boss
        rooms.eliteEncounters.Add(ModelDb.Encounter<VariantEliteEncounter>());

        act.SetRooms(rooms);
        return act;
    }

    /// <summary>幂等：把 Backroom append 到 RunState.Acts；返回是否刚刚追加。</summary>
    public static bool AppendBackroom(RunState state)
    {
        if (HasBackroom(state))
        {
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

    public static async Task EnterBackroomAsync(RunManager manager, RunState state)
    {
        AppendBackroom(state);
        await HealOnBackroomEntryAsync(state);
        await manager.EnterAct(state.Acts.Count - 1);
    }
}
