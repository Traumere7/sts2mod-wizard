using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Rooms;

namespace Wizard.Scripts.Audio;

/// <summary>
/// 第4幕的定制 BGM（用户提供 /art/ACT4_COMMON.wav、ACT4_FINAL_BOSS.wav）。
/// 神庭/原版音乐走 FMOD 事件；自定义 WAV 走 BaseLib 的 ModAudio（独立 AudioStreamPlayer，受音量设置约束）。
/// 用循环 import（edit/loop_mode=2 Forward）实现整曲无限循环。
/// </summary>
public static class Act4Music
{
    public const string CommonPath = "res://Wizard/audio/ACT4_COMMON.wav";
    public const string FinalBossPath = "res://Wizard/audio/ACT4_FINAL_BOSS.wav";

    private static AudioStreamPlayer? _current;
    private static string? _currentPath;

    public static bool IsOurTrack(string path) => path == CommonPath || path == FinalBossPath;

    public static bool IsActive =>
        _current != null && _currentPath != null && GodotObject.IsInstanceValid(_current);

    private static bool _combatEndedSubscribed;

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

        if (!_combatEndedSubscribed)
        {
            CombatManager.Instance.CombatEnded += OnCombatEnded;
            _combatEndedSubscribed = true;
        }
    }

    /// <summary>立刻停止并同步脱离树（让 ModAudio 的 _activeMusic 马上移除；下一场同曲可从头开始）。</summary>
    public static void Stop()
    {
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

    // CombatEnded 在胜利（EndCombatInternal）与失败（ProcessPendingLoss）两条路径都会 Invoke。
    private static void OnCombatEnded(CombatRoom room)
    {
        Stop();
    }
}
