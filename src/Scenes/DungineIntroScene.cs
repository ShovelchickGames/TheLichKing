using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;

namespace TheLichKing.Scenes;

/// <summary>Plays the Dungine splash inside the game window, then the next screen.</summary>
internal sealed class DungineIntroScene : IScene
{
    private const string SettingsFile = "Dungine/Dungine.json";
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly SpriteBatch _sprites;
    private readonly ZipArchive _archive;
    private readonly ZipArchiveEntry[] _frames;
    private readonly double _framesPerSecond;
    private readonly Color _barColor;
    private readonly SoundEffectInstance? _sound;
    private readonly MemoryStream _frameBytes = new();
    private Texture2D? _texture;
    private int _frame = -1;
    private bool _started;
    private double _time;

    /// <summary>Opens the frames and soundtrack the splash settings name.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The loader for AppData files.</param>
    /// <param name="next">Makes the screen that follows.</param>
    /// <exception cref="InvalidDataException">The frame rate is not positive, or there are no frames.</exception>
    private DungineIntroScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        DungineSettings settings = data.Load<DungineSettings>(SettingsFile);
        _framesPerSecond = settings.FramesPerSecond;
        _barColor = settings.BarColor;
        if (!double.IsFinite(_framesPerSecond) || _framesPerSecond <= 0)
            throw new InvalidDataException($"{data.AssetPath(SettingsFile)} needs a positive frame rate.");

        string path = data.AssetPath(settings.Frames);
        _archive = ZipFile.OpenRead(path);
        try
        {
            _frames = [.. _archive.Entries.Where(entry => Path.GetExtension(entry.Name) is ".jpg" or ".png")
                .OrderBy(entry => entry.FullName, StringComparer.Ordinal)];
            if (_frames.Length == 0)
                throw new InvalidDataException($"{path} does not contain any JPEG or PNG frames.");

            _sound = data.LoadSound(settings.Sound)?.CreateInstance();
            _sprites = new SpriteBatch(device);
        }
        catch
        {
            _sound?.Dispose();
            _archive.Dispose();
            throw;
        }
    }

    /// <summary>Starts the splash. Older data packs without splash settings proceed directly to the next screen.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The loader for AppData files.</param>
    /// <param name="next">Makes the screen that follows.</param>
    /// <returns>The splash, or the screen after it.</returns>
    internal static IScene Start(GraphicsDevice device, GameData data, Func<IScene> next) =>
        File.Exists(data.AssetPath(SettingsFile)) ? new DungineIntroScene(device, data, next) : next();

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        if (input.SkipPressed || input.Clicked || _time + elapsed.TotalSeconds >= _frames.Length / _framesPerSecond)
            return _next();

        if (!_started)
        {
            _sound?.Play();
            _started = true;
        }
        else if (_sound?.State == SoundState.Paused)
        {
            _sound.Resume();
        }

        _time += elapsed.TotalSeconds;
        return this;
    }

    /// <inheritdoc/>
    public void Pause()
    {
        if (_sound?.State == SoundState.Playing)
            _sound.Pause();
    }

    /// <inheritdoc/>
    public void Draw()
    {
        int frame = Math.Min((int)(_time * _framesPerSecond), _frames.Length - 1);
        if (frame != _frame)
        {
            using Stream source = _frames[frame].Open();
            _frameBytes.SetLength(0);
            source.CopyTo(_frameBytes);
            _frameBytes.Position = 0;
            Texture2D texture = Texture2D.FromStream(_device, _frameBytes);
            _texture?.Dispose();
            _texture = texture;
            _frame = frame;
        }

        Texture2D picture = _texture!;
        Viewport view = _device.Viewport;
        float scale = Math.Min((float)view.Width / picture.Width, (float)view.Height / picture.Height);
        int width = (int)(picture.Width * scale);
        int height = (int)(picture.Height * scale);
        var bounds = new Rectangle((view.Width - width) / 2, (view.Height - height) / 2, width, height);

        _device.Clear(_barColor);
        // Preserve the dither dots when the intro is scaled to the viewport.
        _sprites.Begin(samplerState: SamplerState.PointClamp);
        _sprites.Draw(picture, bounds, Color.White);
        _sprites.End();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _sound?.Dispose();
        _texture?.Dispose();
        _sprites.Dispose();
        _frameBytes.Dispose();
        _archive.Dispose();
    }
}
