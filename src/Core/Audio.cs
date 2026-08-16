using Microsoft.Xna.Framework.Audio;

namespace Game1.Core;

/// <summary>
/// Plays one-shot sound effects and a single looping music track. Music WAVs are one loop
/// long and played on a looped <see cref="SoundEffectInstance"/>; switching tracks stops the
/// old one. Kept intentionally quiet.
/// </summary>
public sealed class AudioManager
{
    private readonly Assets _assets;
    private SoundEffectInstance? _music;
    private string? _musicKey;

    public AudioManager(Assets assets) => _assets = assets;

    /// <summary>Plays a one-shot sound at the given volume (0..1). Missing keys are ignored.</summary>
    public void Sfx(string key, float volume = 1f)
        => _assets.Sound(key)?.Play(System.Math.Clamp(volume, 0f, 1f), 0f, 0f);

    /// <summary>Loops a music track. No-op if that track is already playing.</summary>
    public void Music(string key, float volume = 0.35f)
    {
        if (_musicKey == key) return;
        var sound = _assets.Sound(key);
        StopMusic();
        if (sound == null) return;
        _music = sound.CreateInstance();
        _music.IsLooped = true;
        _music.Volume = System.Math.Clamp(volume, 0f, 1f);
        _music.Play();
        _musicKey = key;
    }

    public void StopMusic()
    {
        _music?.Stop();
        _music?.Dispose();
        _music = null;
        _musicKey = null;
    }
}

/// <summary>Static entry point so any code can trigger audio without threading an AudioManager
/// through every call. Bound once at startup; a no-op until then (e.g. in the headless
/// self-test and screenshot runners, which never bind it, so they stay silent).</summary>
public static class Audio
{
    private static AudioManager? _mgr;

    public static void Bind(AudioManager mgr) => _mgr = mgr;

    public static void Sfx(string key, float volume = 1f) => _mgr?.Sfx(key, volume);

    public static void Music(string key, float volume = 0.35f) => _mgr?.Music(key, volume);

    public static void StopMusic() => _mgr?.StopMusic();
}
