// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TheLichKing.Data;
using TheLichKing.Scenes;

namespace TheLichKing;

/// <summary>
/// The main game class: finds the AppData folder, owns the graphics device manager and the current scene,
/// and drives the game loop.
/// </summary>
public class LichKingGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameData _data;
    private readonly GameSettings _settings;
    private readonly InputSettings _input;
    private IScene? _scene;
    private bool _skipWasDown;
    private bool _clickWasDown;
    private bool _rightWasDown;
    private bool _quitWasDown;
    private bool _quitUsed;
    private Point _playWindowSize;
    private int _maximumWidth = int.MaxValue;
    private bool _drawingLive;
    private bool _fullScreen;
    private bool _fullScreenWasDown;
    private Point _windowedSize;

    /// <summary>Reads the window and input settings.</summary>
    public LichKingGame()
    {
        // Found here rather than in the field, so that SDL is already running if an error box is needed.
        _data = new GameData(AppDataFolder.Locate());
        _settings = _data.Load<GameSettings>("Game/Game.json");
        _input = _data.Load<InputSettings>("Game/Input.json");
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _settings.StartWindowWidth,
            PreferredBackBufferHeight = _settings.StartWindowHeight,
        };
        // The board is drawn in pieces: a card that is turned is first drawn onto a picture of its own, which
        // must not wipe what is already on the screen.
        _graphics.PreparingDeviceSettings += (_, e) =>
            e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = _settings.WindowTitle;
        Window.AllowUserResizing = false;
    }

    /// <summary>
    /// Gives the window to the player when play begins: its playing size, resizable, down to a smallest size.
    /// The board is the last screen, so nothing goes back from there to the fixed window.
    /// </summary>
    private void OpenResizableWindow()
    {
        Window.AllowUserResizing = true;
        // The window never exceeds the desktop, and keeps its ratio, so its largest size is the biggest one of
        // that ratio that fits. A desktop smaller than the smallest size wins over it.
        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopSize(Window.Handle);
        _maximumWidth = (int)Math.Min(desktopWidth, Math.Floor(Math.Min(desktopHeight, (double)int.MaxValue / 2) * ratio));
        int maximumHeight = (int)Math.Round(_maximumWidth / ratio);
        int width = Math.Min(_settings.WindowWidth, _maximumWidth);
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = (int)Math.Round(width / ratio);
        _graphics.ApplyChanges();
        // After the resize, so the smallest size never applies to the narrower fixed window.
        WindowLimits.SetMinimumSize(Window.Handle, Math.Min(_settings.MinWindowWidth, _maximumWidth),
            Math.Min(_settings.MinWindowHeight, maximumHeight));
        if (_maximumWidth < int.MaxValue)
            WindowLimits.SetMaximumSize(Window.Handle, _maximumWidth, maximumHeight);
        _playWindowSize = Window.ClientBounds.Size;
        Window.ClientSizeChanged += KeepPlayWindowAspect;
        WindowLimits.WatchResize(DrawWhileResizing);
    }

    /// <summary>
    /// Redraws the game at the window's new size while the player is still dragging its edge. The system holds
    /// the game's own loop until the drag ends, so this runs from SDL's event watch instead. The board keeps its
    /// shape inside the window as it is drawn; the window itself is brought back to its ratio, as before, by
    /// <see cref="KeepPlayWindowAspect"/> when the game's loop gets the resize.
    /// </summary>
    /// <param name="width">The window's new width in pixels.</param>
    /// <param name="height">The window's new height in pixels.</param>
    private void DrawWhileResizing(int width, int height)
    {
        if (_drawingLive || width <= 0 || height <= 0 || GraphicsDevice is null)
            return;

        _drawingLive = true;
        try
        {
            // The game's own size bookkeeping catches up when the drag ends; until then the drawing area is
            // simply the window's new size.
            GraphicsDevice.Viewport = new Microsoft.Xna.Framework.Graphics.Viewport(0, 0, width, height);
            Tick();
        }
        finally
        {
            _drawingLive = false;
        }
    }

    /// <summary>
    /// Switches between the play window and full screen, which fills the display without changing its
    /// resolution. The window's size limits are lifted in full screen and come back with the window.
    /// </summary>
    private void ToggleFullScreen()
    {
        _fullScreen = !_fullScreen;
        if (_fullScreen)
        {
            _windowedSize = Window.ClientBounds.Size;
            DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            WindowLimits.SetMaximumSize(Window.Handle, 0, 0);
            _graphics.HardwareModeSwitch = false;
            _graphics.PreferredBackBufferWidth = display.Width;
            _graphics.PreferredBackBufferHeight = display.Height;
            _graphics.IsFullScreen = true;
            _graphics.ApplyChanges();
        }
        else
        {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
            _graphics.ApplyChanges();
            if (_maximumWidth < int.MaxValue)
            {
                double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
                WindowLimits.SetMaximumSize(Window.Handle, _maximumWidth, (int)Math.Round(_maximumWidth / ratio));
            }

            _playWindowSize = Window.ClientBounds.Size;
        }

        _scene?.SetFullScreen(_fullScreen);
    }

    /// <summary>Keeps the gameplay window at its configured width-to-height ratio while resizing.</summary>
    private void KeepPlayWindowAspect(object? sender, EventArgs args)
    {
        // Full screen takes the whole display; the board keeps its own ratio inside it.
        if (_fullScreen)
            return;

        Point size = Window.ClientBounds.Size;
        Point wanted = AspectSize(size);
        if (wanted != size)
            WindowLimits.SetSize(Window.Handle, wanted.X, wanted.Y);
    }

    /// <summary>
    /// The size nearest a window size that has the configured ratio, within the smallest and largest sizes; it
    /// follows whichever dimension the player changed more since the last size.
    /// </summary>
    /// <param name="size">The window's client size in pixels.</param>
    /// <returns>The size to give it, which is the same size if it needs no change.</returns>
    private Point AspectSize(Point size)
    {
        if (size == _playWindowSize || size.X <= 0 || size.Y <= 0)
            return size;

        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        int widthFromHeight = (int)Math.Round(size.Y * ratio);
        int heightFromWidth = (int)Math.Round(size.X / ratio);
        if (size.X == widthFromHeight || size.Y == heightFromWidth)
        {
            _playWindowSize = size;
            return size;
        }

        bool followWidth = Math.Abs(size.X - _playWindowSize.X) >= Math.Abs(size.Y - _playWindowSize.Y) * ratio;
        int minimumWidth = Math.Min(_maximumWidth,
            Math.Max(_settings.MinWindowWidth, (int)Math.Ceiling(_settings.MinWindowHeight * ratio)));
        int width = Math.Clamp(followWidth ? size.X : widthFromHeight, minimumWidth, _maximumWidth);
        _playWindowSize = new Point(width, (int)Math.Round(width / ratio));
        return _playWindowSize;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        FlowSettings flow = _data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        _scene = new SceneFlow(GraphicsDevice, _data, flow).Start();
        if (_scene.ResizableWindow)
            OpenResizableWindow();
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _scene?.Dispose();
        _scene = null;
        _data.Dispose();
        base.UnloadContent();
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        KeyboardState keyboard = Keyboard.GetState();
        // The quit key first closes what a scene has open, such as an enlarged card; only a press that finds
        // nothing open, and not the same press held on, closes the game.
        bool quitDown = _input.Quit.IsDown(keyboard, gamePad);
        bool quitPressed = quitDown && !_quitWasDown;
        bool closesFirst = quitPressed && _scene is { ClosesOnQuit: true };
        if (closesFirst)
            _quitUsed = true;
        if (!quitDown)
            _quitUsed = false;
        if (quitDown && !closesFirst && !_quitUsed)
        {
            Exit();
        }

        _quitWasDown = quitDown;

        bool fullScreenDown = _input.FullScreen.IsDown(keyboard, gamePad);
        if (fullScreenDown && !_fullScreenWasDown && IsActive && _scene is { ResizableWindow: true })
            ToggleFullScreen();
        _fullScreenWasDown = fullScreenDown;

        bool skipDown = _input.Skip.IsDown(keyboard, gamePad);

        MouseState mouse = Mouse.GetState();
        bool clickDown = mouse.LeftButton == ButtonState.Pressed;
        bool rightDown = mouse.RightButton == ButtonState.Pressed;

        // Scenes pause while the window is in the background.
        if (_scene is { } scene && IsActive)
        {
            IScene next = scene.Update(gameTime.ElapsedGameTime,
                new SceneInput(skipDown && !_skipWasDown, mouse.Position, clickDown && !_clickWasDown, clickDown,
                    rightDown && !_rightWasDown, closesFirst));
            if (next != scene)
            {
                if (next.ResizableWindow && !scene.ResizableWindow)
                    OpenResizableWindow();

                scene.Dispose();
                _scene = next;
                next.SetFullScreen(_fullScreen);
            }
        }

        _skipWasDown = skipDown;
        _clickWasDown = clickDown;
        _rightWasDown = rightDown;
        base.Update(gameTime);
    }

    /// <inheritdoc/>
    protected override void OnDeactivated(object sender, EventArgs args)
    {
        _scene?.Pause();
        base.OnDeactivated(sender, args);
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        _scene?.Draw();
        base.Draw(gameTime);
    }
}
