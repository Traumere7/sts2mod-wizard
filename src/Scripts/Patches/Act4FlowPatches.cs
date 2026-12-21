using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;
using Wizard.Scripts.Events;

namespace Wizard.Scripts.Patches;

/// <summary>
/// 前置事件注入：Act3 的第一个普通事件房 → TicketsMachine。
/// 若该事件房是 WarHistorianRepy（LanternKey 强制召出）则让位；下一个事件再触发本事件。
/// 不改原版随机池/优先级（原版没有优先级字段）；多人也生效（IsShared=false 各人独立选）。
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyNextEvent))]
internal static class Act4EventInjectionPatch
{
    [HarmonyPostfix]
    private static void Postfix(IRunState runState, ref EventModel __result)
    {
        if (runState is not RunState state)
        {
            return;
        }

        if (state.CurrentActIndex != 2)
        {
            return;
        }

        TicketsMachine ticketsMachine = ModelDb.Event<TicketsMachine>();
        if (state.VisitedEventIds.Contains(ticketsMachine.Id))
        {
            return;
        }

        // 让位给 LanternKey 的 WarHistorianRepy（它自己会清掉钥匙 → 下一次事件就是本事件）。
        if (__result is WarHistorianRepy)
        {
            return;
        }

        __result = ticketsMachine;
    }
}

/// <summary>
/// 持有通行证时，建筑师不再使用原版对话/攻击动作：
/// 用 design 新写的 4 句专属对话替掉 LoadDialogue 的结果；StartAttackers / EndAttackers 都是默认 None → 不播任何攻击动画。
/// 最后一行走原版 CreateProceedOption（“继续”）→ TheArchitect.WinRun → 我们的 RunManager.WinRun gate → 进 ACT IV。
/// </summary>
[HarmonyPatch(typeof(TheArchitect), "LoadDialogue")]
internal static class Act4ArchitectPassDialoguePatch
{
    [HarmonyPrefix]
    private static bool Prefix(TheArchitect __instance)
    {
        RunState? state = Act4Flow.GetState(RunManager.Instance);
        if (state == null || !Act4Flow.AllPlayersHavePass(state))
        {
            return true;
        }

        AncientDialogue dialogue = new("", "", "", "");
        for (int i = 0; i < dialogue.Lines.Count; i++)
        {
            AncientDialogueLine line = dialogue.Lines[i];
            line.LineText = new LocString("ancients", $"THE_ARCHITECT.talk.WIZARD-THE_PASS.0-{i}.ancient");
            line.Speaker = AncientDialogueSpeaker.Ancient;
            if (i < dialogue.Lines.Count - 1)
            {
                line.NextButtonText = new LocString("ancients", $"THE_ARCHITECT.talk.WIZARD-THE_PASS.0-{i}.next");
            }
        }

        Traverse.Create(__instance).Field("_dialogue").SetValue(dialogue);
        return false;
    }
}

/// <summary>
/// 建筑师最后「继续」：原来调 RunManager.WinRun() 直接胜利。
/// 若在 Act3 的 TheArchitect 事件里、且**全员**持 ThePass → 不 WinRun，改为投下一幕票
/// （ActChangeSynchronizer.SetLocalPlayerReady → 投票齐 → EnterNextAct，由下方的 patch 接住）。
/// 无证 → 原版 WinRun。这样多人也是全员一起走。
/// </summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.WinRun))]
internal static class Act4ArchitectGatePatch
{
    [HarmonyPrefix]
    private static bool Prefix(RunManager __instance, ref Task __result)
    {
        RunState? state = Act4Flow.GetState(__instance);
        if (state?.Act is Backroom)
        {
            // 最终 Boss（Demise）胜利结算：不走原版 WinRun 的 GuaranteeKillAllPlayers
            // （那会让玩家角色播倒下/死亡动画）。直接 OnEnded + ShowGameOverScreen。
            __result = Act4Flow.WinRunStandingAsync(__instance);
            return false;
        }

        if (state == null || !Act4Flow.CanEnterAfterArchitect(state))
        {
            return true;
        }

        __instance.ActChangeSynchronizer.SetLocalPlayerReady();

        // ⚠️ 原方法是 async Task：prefix return false 时必须给一个已完成的 Task，
        // 否则 await RunManager.Instance.WinRun() 会 await null → NRE。
        __result = Task.CompletedTask;
        return false;
    }
}

/// <summary>
/// EnterNextAct 的重定向：
///  (A) TheArchitect 事件里、全员持证、还没有 Backroom → 造并 append Backroom → 入幕回血 → EnterAct(3)。
///  (B) 当前幕后是 Backroom（最终 Boss 死亡后的 ActChange）→ RunManager.WinRun()（不再进建筑师）。
/// 其他情况原版。
/// </summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterNextAct))]
internal static class Act4EnterNextActPatch
{
    [HarmonyPrefix]
    private static bool Prefix(RunManager __instance, ref Task __result)
    {
        RunState? state = Act4Flow.GetState(__instance);
        if (state == null)
        {
            return true;
        }

        if (state.CurrentActIndex != state.Acts.Count - 1)
        {
            return true;
        }

        if (Act4Flow.CanEnterAfterArchitect(state))
        {
            __result = Act4Flow.EnterBackroomAsync(__instance, state);
            return false;
        }

        if (state.Act is Backroom)
        {
            __result = Act4Flow.WinRunStandingAsync(__instance);
            return false;
        }

        return true;
    }
}


/// <summary>
/// 多人原版战斗 HP / 格挡缩放只认 actIndex 0/1/2；进入自建第4幕（actIndex=3）时
/// MultiplayerScalingModel.GetMultiplayerScaling 会抛 ArgumentOutOfRangeException，
/// 导致进入 Doormaker 时 CombatRoom.StartCombat 中断 → 黑屏卡死。
/// 将第4幕按原版第三幕标准缩放：Boss 1.3x，其余 1.2x。
/// </summary>
[HarmonyPatch(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling))]
internal static class Act4MultiplayerScalingPatch
{
    [HarmonyPrefix]
    private static bool Prefix(EncounterModel? encounter, int actIndex, ref decimal __result)
    {
        if (actIndex != 3)
        {
            return true;
        }

        __result = encounter != null && encounter.RoomType == RoomType.Boss ? 1.3m : 1.2m;
        return false;
    }
}
