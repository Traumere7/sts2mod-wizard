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

    public static bool CombatWonPending => _combatWonPending;

    // CombatEnded 在胜利（EndCombatInternal）与失败（ProcessPendingLoss）两条路径都会 Invoke。
    private static void OnCombatEnded(CombatRoom room)
    {
        bool won = _combatWonPending;
        _combatWonPending = false;
        GD.Print($"[Wizard/Music] CombatEnded won={won}");

        Stop();
        if (won)
        {
            ScheduleStingerStop();
        }
        // 失败：不重放，也不碰原版 game_over 音效（CreatureCmd 的 NAudioManager.PlayMusic，独立于我们的音乐）。
    }

    /// <summary>
    /// 关键：原版胜利音效依赖一个「整场战斗都在运行」的 FMOD act 音乐事件切 Progress=CombatEnd 的过渡。
    /// 我们战斗内用 WAV，所以另起一个原版 FMOD act track，但把它的 volume 设 0 全程静音跑着；
    /// 胜利的 UpdateTrack 之前再恢复 volume=1 并放行原版 UpdateTrack 把 Progress 从 6 切到 7 →
    /// 与 vanilla 完全同一条事件、同一时序的 CombatEnd 过场。之前「胜利后才新建事件 + 立即切 7」
    /// 只能抓到过渡尾音（FMOD 需要事件已经运行并接收参数变化）。
    /// 事件只有在 backroom 战斗开始时才启动，普通地图/火堆/商店没有 FMOD 音乐事件。
    /// </summary>
    public static void StartMutedVanillaMusicForCombat(NRunMusicController controller)
    {
        if (LoadActBankMethod == null)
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
            GD.Print("[Wizard/Music] muted vanilla track: LoadActBank failed");
            return;
        }

        Node? proxy = Traverse.Create(controller).Field("_proxy").GetValue<Node>();
        if (proxy == null)
        {
            return;
        }

        // 和原版 UpdateMusic 相同：update_music 先建事件并 start，再设 Progress=0（Init）。
        // 紧接着 StartCombatInternal line634 的 UpdateTrack 会设成 Enemy/Elite(6)。
        proxy.Call("update_music", selection.Value.Track);
        proxy.Call("update_global_parameter", "Progress", 0f);
        Traverse.Create(controller).Field("_currentTrack").SetValue(selection.Value.Track);
        SetFmodVolume(proxy, 0f);
        GD.Print($"[Wizard/Music] muted vanilla combat track started: {selection.Value.Track}");
    }

    public static void UnmuteCombatMusic(NRunMusicController controller)
    {
        Node? proxy = Traverse.Create(controller).Field("_proxy").GetValue<Node>();
        if (proxy == null)
        {
            return;
        }

        SetFmodVolume(proxy, 1f);
        GD.Print("[Wizard/Music] unmute vanilla combat track for victory");
    }

    private static void SetFmodVolume(Node proxy, float volume)
    {
        GodotObject? fmodEvent = proxy.Get("_musicEv").AsGodotObject();
        fmodEvent?.Call("set_volume", volume);
    }

    private static void ScheduleStingerStop()
    {
        int epoch = ++_stingerEpoch;
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            SceneTreeTimer timer = tree.CreateTimer(StingerMaxSeconds);
            timer.Timeout += () => StopStinger(epoch);
        }

        GD.Print("[Wizard/Music] victory stinger: vanilla FMOD event unmuted; Progress->CombatEnd; timer armed");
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
