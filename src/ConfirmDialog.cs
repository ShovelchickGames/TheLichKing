// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;

namespace TheLichKing;

/// <summary>How the player answered a question.</summary>
internal enum DialogAnswer
{
    /// <summary>The question is still open.</summary>
    None,
    /// <summary>Yes.</summary>
    Confirmed,
    /// <summary>No.</summary>
    Cancelled
}

/// <summary>
/// A question over the game, such as whether to leave it: the screen darkened, a box with the question and two
/// buttons. The words, sizes and colours are in AppData/Game/Dialog.json.
/// </summary>
internal sealed class ConfirmDialog : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly DialogSettings _settings;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private string? _open;
    private Point _pointer;

    /// <summary>Loads the questions.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    public ConfirmDialog(GraphicsDevice device, GameData data)
    {
        _device = device;
        _settings = data.Load<DialogSettings>("Game/Dialog.json").Validate("Game/Dialog.json");
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
    }

    /// <summary>True while a question is on the screen.</summary>
    public bool IsOpen => _open is not null;

    /// <summary>The name of the question on the screen, if there is one.</summary>
    public string? Name => _open;

    /// <summary>Checks that every question a file asks for is written in Game/Dialog.json.</summary>
    /// <param name="names">The questions' names.</param>
    /// <param name="file">The file that asks for them, named in the error.</param>
    /// <exception cref="InvalidDataException">A question is not written.</exception>
    public void Require(IEnumerable<string> names, string file)
    {
        string? missing = names.FirstOrDefault(name => !_settings.Dialogs.ContainsKey(name));
        if (missing is not null)
            throw new InvalidDataException($"{file} asks the question \"{missing}\", which Game/Dialog.json does not have.");
    }

    /// <summary>Says what the game does when a question is answered yes.</summary>
    /// <param name="name">The question's name in Game/Dialog.json.</param>
    /// <returns>The action.</returns>
    public DialogAction ActionOf(string name) => _settings.Dialogs[name].OnConfirm;

    /// <summary>Puts a question on the screen.</summary>
    /// <param name="name">The question's name in Game/Dialog.json, such as <c>exit</c>.</param>
    /// <exception cref="InvalidDataException">The file has no question of that name.</exception>
    public void Open(string name)
    {
        _open = _settings.Dialogs.ContainsKey(name)
            ? name
            : throw new InvalidDataException($"Game/Dialog.json has no dialog \"{name}\".");
    }

    /// <summary>Takes the question off the screen.</summary>
    public void Close() => _open = null;

    /// <summary>Reads what the player did, while a question is open.</summary>
    /// <param name="pointer">The mouse position in the window.</param>
    /// <param name="clicked">True on the update where the left button goes down.</param>
    /// <param name="confirm">True on the update where a yes key goes down.</param>
    /// <param name="cancel">True on the update where a no key goes down.</param>
    /// <returns>The answer, once there is one; the question is then closed.</returns>
    public DialogAnswer Update(Point pointer, bool clicked, bool confirm, bool cancel)
    {
        if (_open is null)
            return DialogAnswer.None;

        _pointer = pointer;
        (_, Rectangle yes, Rectangle no, _) = Arrange();
        DialogAnswer answer = confirm || (clicked && yes.Contains(pointer)) ? DialogAnswer.Confirmed
            : cancel || (clicked && no.Contains(pointer)) ? DialogAnswer.Cancelled
            : DialogAnswer.None;
        if (answer != DialogAnswer.None)
            _open = null;
        return answer;
    }

    /// <summary>Draws the question over whatever the game has drawn.</summary>
    public void Draw()
    {
        if (_open is null)
            return;

        DialogText words = _settings.Dialogs[_open];
        (Rectangle panel, Rectangle yes, Rectangle no, float scale) = Arrange();
        Viewport view = _device.Viewport;
        _rounded.SetTransform(Matrix.Identity);
        _font.SetTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _sprites.Draw(_pixel, new Rectangle(0, 0, view.Width, view.Height),
            _settings.DimColor * _settings.DimOpacityFraction);

        DialogPanel box = _settings.Panel;
        int radius = (int)MathF.Round(box.CornerRadius * scale);
        _rounded.Fill(_sprites, panel, radius, box.Color);
        _rounded.Outline(_sprites, panel, radius, Math.Max(1, (int)MathF.Round(box.BorderWidth * scale)), box.BorderColor);

        DialogMessage message = _settings.Message;
        float size = message.Size * scale;
        float lineHeight = size * _font.LineHeightFraction;
        List<string> lines = _font.Wrap(words.Message, size, message.MaxWidth * scale, message.MaxLines);
        for (int i = 0; i < lines.Count; i++)
        {
            _font.DrawCentred(_sprites, lines[i],
                new Vector2(panel.Center.X, panel.Top + message.Top * scale + lineHeight * (i + 0.5f)), size, message.Color);
        }

        DialogButton button = _settings.Button;
        DrawButton(yes, words.Confirm, yes.Contains(_pointer) ? button.ConfirmHoverColor : button.ConfirmColor,
            button.ConfirmTextColor, scale);
        DrawButton(no, words.Cancel, no.Contains(_pointer) ? button.CancelHoverColor : button.CancelColor,
            button.CancelTextColor, scale);
        _sprites.End();
    }

    // The box, the yes button and the no button in the current window, and the window's pixels per design pixel.
    private (Rectangle Panel, Rectangle Yes, Rectangle No, float Scale) Arrange()
    {
        Viewport view = _device.Viewport;
        float scale = Math.Min((float)view.Width / _settings.DesignWidth, (float)view.Height / _settings.DesignHeight);
        DialogPanel box = _settings.Panel;
        int width = (int)MathF.Round(box.Width * scale);
        int height = (int)MathF.Round(box.Height * scale);
        var panel = new Rectangle((view.Width - width) / 2, (view.Height - height) / 2, width, height);

        DialogButton button = _settings.Button;
        int buttonWidth = (int)MathF.Round(button.Width * scale);
        int buttonHeight = (int)MathF.Round(button.Height * scale);
        int gap = (int)MathF.Round(button.Gap * scale);
        int top = panel.Bottom - (int)MathF.Round(button.BottomMargin * scale) - buttonHeight;
        int left = panel.Center.X - (2 * buttonWidth + gap) / 2;
        return (panel, new Rectangle(left, top, buttonWidth, buttonHeight),
            new Rectangle(left + buttonWidth + gap, top, buttonWidth, buttonHeight), scale);
    }

    private void DrawButton(Rectangle area, string label, Color fill, Color text, float scale)
    {
        _rounded.Fill(_sprites, area, (int)MathF.Round(_settings.Button.CornerRadius * scale), fill);
        _font.DrawCentred(_sprites, label, area.Center.ToVector2(), _settings.Button.TextSize * scale, text,
            area.Width * 0.9f);
    }

    /// <summary>Frees what the question drew with.</summary>
    public void Dispose()
    {
        _font.Dispose();
        _rounded.Dispose();
        _pixel.Dispose();
        _sprites.Dispose();
    }
}
