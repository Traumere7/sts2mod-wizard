using BaseLib.Audio;
using Godot;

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

    public static void Play(string path)
    {
        if (_currentPath == path && _current != null && GodotObject.IsInstanceValid(_current))
        {
            return;
        }

        _current = null;
        _currentPath = null;
        AudioStreamPlayer? player = ModAudio.PlaySoundInRun(
            new ModSound(path, ModAudio.SoundType.Music));
        if (player != null)
        {
            _current = player;
            _currentPath = path;
        }
    }

    public static void Stop()
    {
        AudioStreamPlayer? player = _current;
        _current = null;
        _currentPath = null;
        if (player != null && GodotObject.IsInstanceValid(player))
        {
            player.Stop();
            player.QueueFree();
        }
    }
}
