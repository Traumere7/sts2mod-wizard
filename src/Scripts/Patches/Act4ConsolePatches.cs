using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Patches;

/// <summary>
/// 开发/测试便利：让原版控制台 act 指令可以直接进隐藏幕。
///  · act 4：当 Acts 里还没有 Backroom（正常 3 幕、CurrentActIndex 0..2）→ 走 Act4Flow.EnterBackroomAsync：
///    追加 Backroom（装好 Doormaker/VariantDemise/精英 RoomSet）→ 回血 → EnterAct(3) → 自动走起点。
///    （原版 act 4 只看 RunState.Acts.Count，没追加时会报 "Select act indexes between: 1-3"。）
///  · act WIZARD-BACKROOM（或 act BACKROOM）：同上（无论如何都拦截，因为原版 SetActDebug+GenerateRooms 会
///    把我们手工装好的 RoomSet 覆盖掉，而且 Backroom 的 AllEncounters 为空 → GenerateRooms 崩）。
///  已追加 Backroom 后 act 4 走原版 EnterAct(3)；战斗中途不建议用，回地图后使用最稳。
/// </summary>
[HarmonyPatch(typeof(ActConsoleCmd), nameof(ActConsoleCmd.Process))]
internal static class Act4ConsoleActPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Player? issuingPlayer, string[]? args, ref CmdResult __result)
    {
        if (args == null || args.Length != 1 || issuingPlayer?.RunState is not RunState state)
        {
            return true;
        }

        string arg = args[0].Trim().ToUpperInvariant();
        bool named = arg is "WIZARD-BACKROOM" or "BACKROOM";
        bool needsRoomMigration = state.Acts.OfType<Backroom>().Any(a =>
            a.BossEncounter.Id.Entry == "WIZARD-ACT4_PLACEHOLDER_DOORMAKER_ENCOUNTER");
        bool numeric4 = arg == "4" && (state.Acts.Count == 3 || needsRoomMigration);
        // 未追加 Backroom 前，原版 act 4 会拒绝；旧开发存档里 Backroom 的 Boss 还是 M1 占位时，也走这里做迁移。
        if (!named && !numeric4)
        {
            return true;
        }

        Task task = Act4Flow.EnterBackroomAsync(RunManager.Instance, state);
        __result = new CmdResult(
            task,
            success: true,
            named
                ? "Jumped to act WIZARD-BACKROOM (debug)."
                : "Navigated to act '4' (hidden Backroom, debug).");
        return false;
    }
}
