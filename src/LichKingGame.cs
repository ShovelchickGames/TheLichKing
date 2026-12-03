// 261203_code
// 261203_documentation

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
    /// Gives the window to the player when play begins: its playing size, resizable to any shape (and
    /// maximized) down to a smallest size. The board keeps its own ratio inside the window, centred, with black
    /// bars where the window is wider or taller than that. The board is the last screen, so nothing goes back
    /// from there to the fixed window.
    /// </summary>
    private void OpenResizableWindow()
    {
        Window.AllowUserResizing = true;
        // A desktop smaller than the smallest size wins over it.
        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopSize(Window.Handle);
        int width = (int)Math.Min(_settings.WindowWidth, Math.Min(desktopWidth, Math.Floor(Math.Min(desktopHeight, (double)int.MaxValue / 2) * ratio)));
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = (int)Math.Round(width / ratio);
        _graphics.ApplyChanges();
        // After the resize, so the smallest size never applies to the narrower fixed window.
        WindowLimits.SetMinimumSize(Window.Handle, Math.Min(_settings.MinWindowWidth, desktopWidth),
            Math.Min(_settings.MinWindowHeight, desktopHeight));
        WindowLimits.WatchResize(DrawWhileResizing);
    }

    /// <summary>
    /// Redraws the game at the window's new size while the player is still dragging its edge. The system holds
    /// the game's own loop until the drag ends, so this runs from SDL's event watch instead. The board keeps its
    /// shape inside the window as it is drawn.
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
    /// resolution. The window comes back at the size it had.
    /// </summary>
    private void ToggleFullScreen()
    {
        _fullScreen = !_fullScreen;
        if (_fullScreen)
        {
            _windowedSize = Window.ClientBounds.Size;
            DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.HardwareModeSwitch = false;
            _graphics.PreferredBackBufferWidth = display.Width;
            _graphics.PreferredBackBufferHeight = display.Height;
            _graphics.IsFullScreen = true;
        }
        else
        {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        }

        _graphics.ApplyChanges();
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
