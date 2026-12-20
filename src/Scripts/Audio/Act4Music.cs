using System;
using System.Reflection;
using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Audio;

/// <summary>
/// 第4幕的定制 BGM（用户提供 /art/ACT4_COMMON.wav、ACT4_FINAL_BOSS.wav）。
/// 只在战斗内播：CombatManager.StartCombatInternal 的 PlayCustomMusic 启动 WAV；
/// CombatEnded 立刻停 WAV。胜利时另外重放原版 FMOD 的 CombatEnd 过场（victory stinger），
/// 因为原版是靠当前音乐事件的 Progress=CombatEnd 参数来出胜利音效；我们把 FMOD 停了以后要重建。
/// </summary>
public static class Act4Music
{
    public const string CommonPath = "res://Wizard/audio/ACT4_COMMON.wav";
    public const string FinalBossPath = "res://Wizard/audio/ACT4_FINAL_BOSS.wav";

    // MusicProgressTrack.CombatEnd == 7 (NRunMusicController 私有 enum 的顺序)。
    private const float CombatEndProgress = 7f;
    private const double StingerMaxSeconds = 12.0;

    private static AudioStreamPlayer? _current;
    private static string? _currentPath;
    private static bool _combatEventsSubscribed;
    private static bool _combatWonPending;
    private static int _stingerEpoch;

    private static readonly MethodInfo? LoadActBankMethod =
        typeof(NRunMusicController).GetMethod("LoadActBank",
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(string), typeof(string) }, null);

    public static bool IsOurTrack(string path) => path == CommonPath || path == FinalBossPath;

    public static bool IsActive =>
        _current != null && _currentPath != null && GodotObject.IsInstanceValid(_current);

    /// <summary>进入战斗时从 0 秒重新播放（同一首即便还在播也先停再启动）。</summary>
    public static void Play(string path)
    {
        Stop();
        AudioStreamPlayer? player = ModAudio.PlaySoundInRun(
            new ModSound(path, ModAudio.SoundType.Music));
        if (player != null)
        {
            _current = player;
            _currentPath = path;
        }

        if (!_combatEventsSubscribed)
        {
            CombatManager.Instance.CombatEnded += OnCombatEnded;
            CombatManager.Instance.CombatWon += OnCombatWon;
            _combatEventsSubscribed = true;
        }
    }

    /// <summary>立刻停止 WAV 并同步脱离树（ModAudio 的 _activeMusic 马上移除；下一场同曲可从头开始）。
    /// 也会作废尚未触发的胜利 stinger 定时器。</summary>
    public static void Stop()
    {
        _stingerEpoch++;
        AudioStreamPlayer? player = _current;
        _current = null;
        _currentPath = null;
        if (player != null && GodotObject.IsInstanceValid(player))
        {
            player.Stop();
            Node? parent = player.GetParent();
            if (parent != null)
            {
                parent.RemoveChild(player); // TreeExited → ModAudio 的 activeMusic 移除 + 回对象池
            }
        }
    }

    /// <summary>连原版 FMOD 当前音乐（包括 victory stinger）一起停；用于战斗外的所有房间切换。</summary>
    public static void Silence()
    {
        Stop();
        if (NRunMusicController.Instance is { } controller)
        {
            StopFmodMusic(controller);
        }
    }

    public static void StopFmodMusic(NRunMusicController controller)
    {
        Node? proxy = Traverse.Create(controller).Field("_proxy").GetValue<Node>();
        proxy?.Call("stop_music");
    }

    private static void OnCombatWon(CombatRoom room)
    {
        _combatWonPending = true;
        GD.Print("[Wizard/Music] CombatWon");
    }

    // CombatEnded 在胜利（EndCombatInternal）与失败（ProcessPendingLoss）两条路径都会 Invoke。
    private static void OnCombatEnded(CombatRoom room)
    {
        bool won = _combatWonPending;
        _combatWonPending = false;
        GD.Print($"[Wizard/Music] CombatEnded won={won}");

        Stop();
        if (won)
        {
            PlayVictoryStinger();
        }
        // 失败：不重放，也不碰原版 game_over 音效（CreatureCmd 的 NAudioManager.PlayMusic，独立于我们的音乐）。
    }

    /// <summary>
    /// 原版胜利音效 = 当前 FMOD act 音乐事件对全局参数 Progress=CombatEnd 的响应（不是单独的 SfxCmd）。
    /// 我们已经停了 FMOD 的常驻音乐，所以在胜利后临时重建一个 act 音乐事件实例，
    /// 先设 Progress=CombatEnd 再启动 → 只出 CombatEnd 过场，不给战斗外留常驻 BGM。
    /// stinger 最迟 12 秒后强制停；正常进入下一个房间时 UpdateTrack 的 prefix 也会立即停。
    /// </summary>
    private static void PlayVictoryStinger()
    {
        if (NRunMusicController.Instance is not { } controller
            || LoadActBankMethod == null)
        {
            return;
        }

        IRunState? state = Traverse.Create(controller).Field("_runState").GetValue<IRunState>();
        if (state?.Act is not Backroom act)
        {
            return;
        }

        NRunMusicController.MusicSelection? selection =
            NRunMusicController.ResolveMusic(null, act.BgMusicOptions, act.MusicBankPaths, state.Rng.Seed);
        if (!selection.HasValue)
        {
            return;
        }

        bool loaded;
        try
        {
            loaded = (bool)LoadActBankMethod.Invoke(controller,
                new object[] { selection.Value.BankPath, selection.Value.Track })!;
        }
        catch (Exception)
        {
            return;
        }

        if (!loaded)
        {
            GD.Print("[Wizard/Music] victory stinger: LoadActBank failed");
            return;
        }

        Node? proxy = Traverse.Create(controller).Field("_proxy").GetValue<Node>();
        if (proxy == null)
        {
            return;
        }

        // 原版顺序很关键：先在 Progress=Elite(6) 状态下创建并启动 act 音乐事件，
        // 再把 Progress 切到 CombatEnd(7) → FMOD 才会触发「切到 CombatEnd」的过场（胜利 jingle）。
        // 若一开始就用 7 建事件，事件直接落在最终状态，可能什么都不响。
        // （此时全局 Progress 仍是本场战斗开始时 UpdateTrack 设的 6；第4幕 Boss/Elite 都映射 6。）
        proxy.Call("update_music", selection.Value.Track);
        proxy.Call("update_global_parameter", "Progress", CombatEndProgress);
        Traverse.Create(controller).Field("_currentTrack").SetValue(selection.Value.Track);
        GD.Print($"[Wizard/Music] victory stinger: {selection.Value.Track}");

        int epoch = ++_stingerEpoch;
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            SceneTreeTimer timer = tree.CreateTimer(StingerMaxSeconds);
            timer.Timeout += () => StopStinger(epoch);
        }
    }

    private static void StopStinger(int epoch)
    {
        if (epoch != _stingerEpoch || CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (NRunMusicController.Instance is { } controller)
        {
            StopFmodMusic(controller);
            GD.Print("[Wizard/Music] victory stinger: timer stop");
        }

        _stingerEpoch++;
    }
}
