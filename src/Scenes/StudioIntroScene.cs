// 261203_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ShovelchickGames.Startup;
using TheLichKing.Data;

namespace TheLichKing.Scenes;

/// <summary>Plays the studio intro and fades out before the next screen.</summary>
internal sealed class StudioIntroScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly StudioIntroSettings _settings;
    private readonly ShovelchickIntro _intro;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private TimeSpan _time;

    /// <summary>Loads the intro.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="next">Makes the screen that follows.</param>
    public StudioIntroScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<StudioIntroSettings>("Game/SGIntro/SGIntro.json");
        _intro = new ShovelchickIntro(device,
            data.LoadTexture(device, _settings.Ident.WordmarkImage), _settings.Ident);
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>When the fade begins.</summary>
    private TimeSpan FadeStart => _intro.AnimationDuration + TimeSpan.FromSeconds(_settings.HoldSeconds);

    /// <summary>How long the fade takes.</summary>
    private TimeSpan FadeDuration => TimeSpan.FromSeconds(_settings.FadeSeconds);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed;
        _intro.Advance(elapsed);

        return input.SkipPressed || input.Clicked || _time > FadeStart + FadeDuration
            ? _next()
            : this;
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _intro.Draw();

        if (_time > FadeStart)
        {
            float fade = MathHelper.Clamp((float)((_time - FadeStart) / FadeDuration), 0, 1);
            _sprites.Begin();
            _sprites.Draw(_pixel, _device.Viewport.Bounds, _settings.FadeColor * fade);
            _sprites.End();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _intro.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
    }
}
