using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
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
    [HarmonyPrefix]
    private static bool Prefix(NRunMusicController __instance, string customMusic)
    {
        if (Act4Music.IsOurTrack(customMusic))
        {
            Act4Music.StopFmodMusic(__instance); // 停掉进入战斗前/上一条过场
            Act4Music.Play(customMusic);
            Act4Music.StartMutedVanillaMusicForCombat(__instance); // 原版 FMOD act track 静音跑完整场→胜利切换出完整过场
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
            Act4Music.Silence();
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

/// <summary>
/// 战斗外一律不放常驻音乐：UpdateTrack 原版只改 FMOD 的 Progress 参数（地图/火堆/商店会让
/// 已经结束的 FMOD 事件换段继续响）。Backroom 且当前不在战斗时，直接 silence（含 victory stinger）；
/// 战斗进行时返回 true，让原版设置 Enemy/Elite 等 Progress。
/// </summary>
[HarmonyPatch(typeof(NRunMusicController), "UpdateTrack", new Type[] { typeof(string), typeof(float) })]
internal static class Act4MusicUpdateTrackPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NRunMusicController __instance)
    {
        IRunState? state = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
        if (state?.Act is Backroom && !CombatManager.Instance.IsInProgress)
        {
            if (Act4Music.CombatWonPending)
            {
                // 胜利路径：给静音跑了一整场的 FMOD act 事件恢复音量，
                // 再让原版 UpdateTrack 把 Progress 从 6 切到 CombatEnd(7) → 完整胜利过场。
                Act4Music.UnmuteCombatMusic(__instance);
                return true;
            }

            GD.Print("[Wizard/Music] UpdateTrack silence (Backroom, outside combat)");
            Act4Music.Silence();
            return false;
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
