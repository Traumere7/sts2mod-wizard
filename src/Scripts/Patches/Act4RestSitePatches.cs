using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Patches;

/// <summary>
/// 隐藏幕的休息处沿用了第三幕的 glory 休息处场景，但原版 NRestSiteCharacter._Ready 用
/// RunState.CurrentActIndex switch (0→overgrowth,1→hive,2→glory, _→throw) 选动画：
/// 第4幕的 CurrentActIndex=3 → 抛 InvalidOperationException: Unexpected act（实测进休息处报错）。
/// ⚠️⚠️ 2026-12-18 第二次修正：**绝对不能走 `CurrentActIndex` setter**！
/// 它的 setter 会在值变化时 `_visitedMapCoords.Clear(); ActFloor = 0; NextRoomId = 0;`。
/// 之前这里 `state.CurrentActIndex = 2` → 进火堆时清空 visited（rest 也丢了）→ 回地图后只剩起点可点；
/// 再点 Doormaker 时 boss 计数仍为1 → 又拉 SecondBoss（Death）。这就是「火堆后只能回问号」的根因。
/// 现在直接改私有 backing field `_currentActIndex`（绕过 setter 的副作用）→ 选 glory_loop → 原值写回，
/// visited / ActFloor / NextRoomId 完全不变。只影响原版该文件里唯一的 CurrentActIndex 读取。
/// </summary>
[HarmonyPatch(typeof(NRestSiteCharacter), "_Ready")]
internal static class Act4RestSiteCharacterPatch
{
    private static readonly FieldInfo CurrentActIndexField =
        typeof(RunState).GetField("_currentActIndex", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static bool _inside;

    [HarmonyPrefix]
    private static bool Prefix(NRestSiteCharacter __instance)
    {
        if (_inside)
        {
            return true;
        }

        if (__instance.Player?.RunState is not RunState state
            || state.Act is not Backroom
            || state.CurrentActIndex == 2)
        {
            return true;
        }

        int saved = state.CurrentActIndex;
        CurrentActIndexField.SetValue(state, 2); // 不走 setter！不清 visited / ActFloor / NextRoomId
        _inside = true;
        try
        {
            __instance._Ready();
        }
        finally
        {
            _inside = false;
            CurrentActIndexField.SetValue(state, saved);
        }

        return false;
    }
}
