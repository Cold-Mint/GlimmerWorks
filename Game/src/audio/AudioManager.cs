using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using SDL3;

namespace GlimmerWorks.Game.Audio;

/// <summary>
/// <para>
/// Owns the SDL_mixer device, music track and positional sound playback. World sounds use
/// 2D left/right panning and distance attenuation, not full 3D audio.
/// </para>
/// <para>
/// 管理 SDL_mixer 设备、音乐轨道和世界音效。世界音效使用二维左右声像和距离衰减，而不是
/// 完整的 3D 音频定位。
/// </para>
/// </summary>
public sealed class AudioManager : IDisposable
{
    private readonly GameAppContext _appContext;
    private readonly ConcurrentQueue<AudioCommand> _commands = new();
    private readonly Dictionary<string, IntPtr> _audioCache = [];
    private readonly List<ActiveSound> _sounds = [];
    private readonly object _listenerSync = new();

    private IntPtr _mixer;
    private IntPtr _musicTrack;
    private string _musicKey = string.Empty;
    private Vector2 _listener;
    private float _masterVolume = 1.0F;
    private float _musicVolume = 0.8F;
    private float _soundVolume = 1.0F;
    private bool _initialized;
    private bool _disposed;

    public AudioManager(GameAppContext appContext)
    {
        _appContext = appContext;
    }

    /// <summary>
    /// <para>Initialize SDL_mixer and the default playback device.</para>
    /// <para>初始化 SDL_mixer 与默认播放设备。</para>
    /// </summary>
    public bool Initialize()
    {
        if (_initialized || _disposed)
        {
            return _initialized;
        }

        if (!Mixer.Init())
        {
            LogCat.Warn($"[Audio] mixer initialization failed: {SDL.GetError()}");
            return false;
        }

        _mixer = Mixer.CreateMixerDevice(SDL.AudioDeviceDefaultPlayback, IntPtr.Zero);
        if (_mixer == IntPtr.Zero)
        {
            LogCat.Warn($"[Audio] cannot create mixer device: {SDL.GetError()}");
            Mixer.Quit();
            return false;
        }

        _initialized = true;
        LogCat.Info("[Audio] SDL_mixer initialized.");
        return true;
    }

    /// <summary>
    /// <para>Queue a world sound. Playback resolves the resource on the main audio update.</para>
    /// <para>排队播放世界音效。实际资源解析在主线程音频更新时完成。</para>
    /// </summary>
    public void PlaySound(ResourceRef sound, Vector2 worldPosition)
    {
        if (!sound.IsValid)
        {
            return;
        }

        _commands.Enqueue(AudioCommand.PlaySound(sound, worldPosition));
    }

    /// <summary>
    /// <para>Queue a non-spatial sound effect.</para>
    /// <para>排队播放非空间音效。</para>
    /// </summary>
    public void PlaySound2D(ResourceRef sound)
    {
        if (!sound.IsValid)
        {
            return;
        }

        _commands.Enqueue(AudioCommand.PlaySound(sound, null));
    }

    /// <summary>
    /// <para>Queue background music.</para>
    /// <para>排队播放背景音乐。</para>
    /// </summary>
    public void PlayMusic(ResourceRef music)
    {
        if (!music.IsValid)
        {
            return;
        }

        _commands.Enqueue(AudioCommand.PlayMusic(music));
    }

    /// <summary>
    /// <para>Queue a music stop.</para>
    /// <para>排队停止音乐。</para>
    /// </summary>
    public void StopMusic()
    {
        _commands.Enqueue(AudioCommand.StopMusic());
    }

    /// <summary>
    /// <para>Update the listener position used for world sound panning.</para>
    /// <para>更新世界音效声像使用的听者位置。</para>
    /// </summary>
    public void SetListener(Vector2 worldPosition)
    {
        lock (_listenerSync)
        {
            _listener = worldPosition;
        }
    }

    /// <summary>
    /// <para>Process queued audio commands and update positional tracks. Call once per frame.</para>
    /// <para>处理音频命令并更新空间音效，每帧调用一次。</para>
    /// </summary>
    public void Update()
    {
        if (!_initialized || _disposed)
        {
            while (_commands.TryDequeue(out _))
            {
            }

            return;
        }

        while (_commands.TryDequeue(out var command))
        {
            switch (command.Kind)
            {
                case AudioCommandKind.PlaySound:
                    PlaySoundNow(command.Resource, command.Position);
                    break;
                case AudioCommandKind.PlayMusic:
                    PlayMusicNow(command.Resource);
                    break;
                case AudioCommandKind.StopMusic:
                    StopMusicNow();
                    break;
            }
        }

        UpdateActiveSounds();
    }

    private void PlaySoundNow(ResourceRef soundReference, Vector2? worldPosition)
    {
        var sound = _appContext.DataRepository.Get<SoundResource>(soundReference);
        if (sound == null)
        {
            return;
        }

        var audio = GetAudio(sound.Audio);
        if (audio == IntPtr.Zero)
        {
            return;
        }

        var track = Mixer.CreateTrack(_mixer);
        if (track == IntPtr.Zero)
        {
            LogCat.Warn($"[Audio] cannot create sound track: {SDL.GetError()}");
            return;
        }

        Mixer.SetTrackAudio(track, audio);
        Mixer.SetTrackLoops(track, sound.Loop ? -1 : 0);
        var baseGain = _masterVolume * _soundVolume * sound.Volume;
        var spatialized = sound.Spatialized && worldPosition.HasValue;
        if (spatialized)
        {
            Mixer.SetTrackGain(track, 1.0F);
            ApplyStereoGains(track, sound, worldPosition!.Value, baseGain);
        }
        else
        {
            Mixer.SetTrackGain(track, baseGain);
        }

        if (!Mixer.PlayTrack(track, 0))
        {
            LogCat.Warn($"[Audio] cannot play sound {soundReference.ResourceId}: {SDL.GetError()}");
            Mixer.DestroyTrack(track);
            return;
        }

        _sounds.Add(new ActiveSound
        {
            Track = track,
            Sound = sound,
            WorldPosition = worldPosition,
            BaseGain = baseGain,
            Spatialized = spatialized
        });
    }

    private void PlayMusicNow(ResourceRef musicReference)
    {
        var key = $"{musicReference.TargetPackId}:{musicReference.ResourceId}";
        if (_musicTrack != IntPtr.Zero && string.Equals(_musicKey, key, StringComparison.Ordinal) &&
            Mixer.TrackPlaying(_musicTrack))
        {
            return;
        }

        var music = _appContext.DataRepository.Get<MusicResource>(musicReference);
        if (music == null)
        {
            return;
        }

        var audio = GetAudio(music.Audio);
        if (audio == IntPtr.Zero)
        {
            return;
        }

        StopMusicNow();
        var track = Mixer.CreateTrack(_mixer);
        if (track == IntPtr.Zero)
        {
            LogCat.Warn($"[Audio] cannot create music track: {SDL.GetError()}");
            return;
        }

        Mixer.SetTrackAudio(track, audio);
        Mixer.SetTrackLoops(track, music.Loop ? -1 : 0);
        Mixer.SetTrackGain(track, _masterVolume * _musicVolume * music.Volume);
        if (!Mixer.PlayTrack(track, 0))
        {
            LogCat.Warn($"[Audio] cannot play music {musicReference.ResourceId}: {SDL.GetError()}");
            Mixer.DestroyTrack(track);
            return;
        }

        _musicTrack = track;
        _musicKey = key;
    }

    private void StopMusicNow()
    {
        if (_musicTrack == IntPtr.Zero)
        {
            return;
        }

        Mixer.StopTrack(_musicTrack, 0);
        Mixer.DestroyTrack(_musicTrack);
        _musicTrack = IntPtr.Zero;
        _musicKey = string.Empty;
    }

    private void UpdateActiveSounds()
    {
        Vector2 listener;
        lock (_listenerSync)
        {
            listener = _listener;
        }

        for (var index = _sounds.Count - 1; index >= 0; index--)
        {
            var active = _sounds[index];
            if (!Mixer.TrackPlaying(active.Track))
            {
                Mixer.DestroyTrack(active.Track);
                _sounds.RemoveAt(index);
                continue;
            }

            if (active.Spatialized && active.WorldPosition.HasValue)
            {
                ApplyStereoGains(active.Track, active.Sound, active.WorldPosition.Value, active.BaseGain);
            }
        }
    }

    private void ApplyStereoGains(IntPtr track, SoundResource sound, Vector2 worldPosition, float baseGain)
    {
        Vector2 listener;
        lock (_listenerSync)
        {
            listener = _listener;
        }

        var dx = worldPosition.X - listener.X;
        var dy = worldPosition.Y - listener.Y;
        var distanceTiles = MathF.Sqrt(dx * dx + dy * dy) / EngineConstant.TilePixelSize;
        var maxDistance = MathF.Max(0.01F, sound.MaxDistance);
        var attenuation = Math.Clamp(1.0F - distanceTiles / maxDistance, 0.0F, 1.0F);
        var pan = Math.Clamp(dx / (maxDistance * EngineConstant.TilePixelSize), -1.0F, 1.0F);
        var volume = baseGain * attenuation;
        var left = volume * (pan > 0.0F ? 1.0F - pan : 1.0F);
        var right = volume * (pan < 0.0F ? 1.0F + pan : 1.0F);
        SetTrackStereo(track, left, right);
    }

    private IntPtr GetAudio(ResourceRef audioReference)
    {
        if (!audioReference.IsValid)
        {
            return IntPtr.Zero;
        }

        var key = $"{audioReference.TargetPackId}:{audioReference.ResourceId}";
        if (_audioCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var result = _appContext.AssetsPackManager.FindAsset<AudioAsset>(_appContext, audioReference);
        if (!result.Exist || result.Result == null || result.Result.Data.Length == 0)
        {
            LogCat.Warn($"[Audio] missing audio asset: {key}");
            _audioCache[key] = IntPtr.Zero;
            return IntPtr.Zero;
        }

        var data = result.Result.Data;
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            var stream = SDL.IOFromConstMem(handle.AddrOfPinnedObject(), (UIntPtr)data.Length);
            if (stream == IntPtr.Zero)
            {
                LogCat.Warn($"[Audio] cannot create IO stream for {key}: {SDL.GetError()}");
                _audioCache[key] = IntPtr.Zero;
                return IntPtr.Zero;
            }

            var audio = Mixer.LoadAudioIO(_mixer, stream, true, true);
            if (audio == IntPtr.Zero)
            {
                LogCat.Warn($"[Audio] cannot load audio {key}: {SDL.GetError()}");
            }

            _audioCache[key] = audio;
            return audio;
        }
        finally
        {
            handle.Free();
        }
    }

    private static void SetTrackStereo(IntPtr track, float left, float right)
    {
        var gains = new Mixer.StereoGains
        {
            Left = MathF.Max(0.0F, left),
            Right = MathF.Max(0.0F, right)
        };
        var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<Mixer.StereoGains>());
        try
        {
            Marshal.StructureToPtr(gains, pointer, false);
            Mixer.SetTrackStereo(track, pointer);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (!_initialized)
        {
            return;
        }

        StopMusicNow();
        foreach (var sound in _sounds)
        {
            Mixer.DestroyTrack(sound.Track);
        }

        _sounds.Clear();
        foreach (var audio in _audioCache.Values)
        {
            if (audio != IntPtr.Zero)
            {
                Mixer.DestroyAudio(audio);
            }
        }

        _audioCache.Clear();
        if (_mixer != IntPtr.Zero)
        {
            Mixer.DestroyMixer(_mixer);
            _mixer = IntPtr.Zero;
        }

        Mixer.Quit();
        _initialized = false;
    }

    private sealed class ActiveSound
    {
        public IntPtr Track { get; init; }

        public required SoundResource Sound { get; init; }

        public Vector2? WorldPosition { get; init; }

        public float BaseGain { get; init; }

        public bool Spatialized { get; init; }
    }

    private enum AudioCommandKind
    {
        PlaySound,
        PlayMusic,
        StopMusic
    }

    private readonly record struct AudioCommand(AudioCommandKind Kind, ResourceRef Resource, Vector2? Position)
    {
        public static AudioCommand PlaySound(ResourceRef resource, Vector2? position) =>
            new(AudioCommandKind.PlaySound, resource, position);

        public static AudioCommand PlayMusic(ResourceRef resource) =>
            new(AudioCommandKind.PlayMusic, resource, null);

        public static AudioCommand StopMusic() =>
            new(AudioCommandKind.StopMusic, new ResourceRef(), null);
    }
}
