using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;
using Wizard.Scripts.Audio;

namespace Wizard.Scripts.Patches;

/// <summary>
/// 第4幕 BGM：NRunMusicController.PlayCustomMusic 遇到 WAV res:// 路径时改走 BaseLib.ModAudio。
/// 原版 FMOD 的 CustomBgm 是 event:/...；BaseLib 的 NAudioManager.PlayMusic patch 不覆盖
/// NRunMusicController 的 _proxy.update_music 路径，所以这里要自己拦。
/// </summary>
[HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.PlayCustomMusic))]
internal static class Act4MusicPlayPatch
{
    internal static void StopFmodMusic(NRunMusicController controller)
    {
        Node? proxy = Traverse.Create(controller).Field("_proxy").GetValue<Node>();
        proxy?.Call("stop_music");
    }

    [HarmonyPrefix]
    private static bool Prefix(NRunMusicController __instance, string customMusic)
    {
        if (Act4Music.IsOurTrack(customMusic))
        {
            StopFmodMusic(__instance); // 停掉进入战斗前正在播的 FMOD act/boss 音乐
            Act4Music.Play(customMusic);
            return false;
        }

        // 别的音轨（原版 FMOD）要播放时，先把我们的 WAV 停了。
        Act4Music.Stop();
        return true;
    }
}

/// <summary>
/// Backroom 默认音乐 = ACT4_COMMON（直到最终 Boss 换成 FINAL_BOSS）。
/// 原版 UpdateMusic 走 FMOD bank + ResolveMusic: 我们的 WAV 不走 FMOD，所以 Backroom 直接拦截。
/// （不然进幕/读档会退回 BaseLib 默认的第3幕音乐，火堆/商店也没法回到 common。）
/// 离开 Backroom 时停掉 WAV 并用原版 _currentTrack 恢复原版音乐。
/// </summary>
[HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateMusic))]
internal static class Act4MusicUpdatePatch
{
    [HarmonyPrefix]
    private static bool Prefix(NRunMusicController __instance)
    {
        IRunState? state = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
        if (state?.Act is Backroom)
        {
            // 用户口径（2026-12-20）：第4幕战斗外（地图/火堆/商店）不播任何常驻 BGM。
            // 战斗内音乐只由 CombatManager.StartCombatInternal → PlayCustomMusic 启动。
            Act4MusicPlayPatch.StopFmodMusic(__instance);
            Act4Music.Stop();
            return false;
        }

        if (Act4Music.IsActive)
        {
            Act4Music.Stop();
            string? previousTrack = Traverse.Create(__instance).Field("_currentTrack").GetValue<string>();
            if (!string.IsNullOrEmpty(previousTrack))
            {
                __instance.PlayCustomMusic(previousTrack);
                return false;
            }
        }

        return true;
    }
}

[HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.StopCustomMusic))]
internal static class Act4MusicStopPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        Act4Music.Stop();
    }
}
