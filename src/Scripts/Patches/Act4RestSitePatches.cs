using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Patches;

/// <summary>
/// 隐藏幕的休息处沿用了第三幕的 glory 休息处场景，但原版 NRestSiteCharacter._Ready 用
/// RunState.CurrentActIndex switch (0→overgrowth,1→hive,2→glory, _→throw) 选动画：
/// 第4幕的 CurrentActIndex=3 → 抛 InvalidOperationException: Unexpected act（实测进休息处报错）。
/// 这里在 Backroom 的 _Ready 期间临时把 CurrentActIndex 设为2，让它选 glory_loop；finally 还原。
/// 只影响原版唯一的 CurrentActIndex 读取（该文件里仅此一处）。
/// </summary>
[HarmonyPatch(typeof(NRestSiteCharacter), "_Ready")]
internal static class Act4RestSiteCharacterPatch
{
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
        state.CurrentActIndex = 2;
        _inside = true;
        try
        {
            __instance._Ready();
        }
        finally
        {
            _inside = false;
            state.CurrentActIndex = saved;
        }

        return false;
    }
}
