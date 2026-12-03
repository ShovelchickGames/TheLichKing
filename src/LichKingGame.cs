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
    private bool _drawingLive;
    private bool _fullScreen;
    private SceneFlow? _flow;
    private ConfirmDialog? _dialog;
    private bool _resizeHooked;
    private bool _confirmWasDown;
    private bool _cancelWasDown;
    private Point _playWindowSize;
    private Point _largestWindow;
    private bool _fullScreenWasDown;
    private Point _windowedSize;
    private Exception? _resizeError;

    /// <summary>Reads the window and input settings.</summary>
    public LichKingGame()
    {
        // Found here rather than in the field, so that SDL is already running if an error box is needed.
        _data = new GameData(AppDataFolder.Locate());
        _settings = _data.Load<GameSettings>("Game/Game.json").Validate("Game/Game.json");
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
        IsMouseVisible = true;
        Window.Title = _settings.WindowTitle;
        Window.AllowUserResizing = false;
    }

    /// <summary>
    /// Gives the window to the player when play begins: its playing size, resizable down to a smallest size and up
    /// to the largest that fits the desktop, always in the board's shape, so the board fills it with no bars.
    /// Maximizing gives the largest such window, centred. The board is the last screen, so nothing goes back from
    /// there to the fixed window.
    /// </summary>
    private void OpenResizableWindow()
    {
        Window.AllowUserResizing = true;
        // The window never exceeds the desktop, and keeps its ratio, so its largest size is the biggest one of
        // that ratio that fits. A desktop smaller than the smallest size wins over it.
        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopClientSize(Window.Handle);
        _largestWindow = WindowShape.LargestFit(desktopWidth, desktopHeight, ratio);
        int width = Math.Min(_settings.WindowWidth, _largestWindow.X);
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = (int)Math.Round(width / ratio);
        _graphics.ApplyChanges();
        // After the resize, so the smallest size never applies to the narrower fixed window.
        int smallestWidth = Math.Min(_largestWindow.X, Math.Max(_settings.MinWindowWidth,
            (int)Math.Ceiling(_settings.MinWindowHeight * ratio)));
        WindowLimits.SetMinimumSize(Window.Handle, smallestWidth, (int)Math.Round(smallestWidth / ratio));
        WindowLimits.SetMaximumSize(Window.Handle, _largestWindow.X, _largestWindow.Y);
        _playWindowSize = Window.ClientBounds.Size;
        if (_resizeHooked)
            return;

        // Once, however many times the player comes back to the board.
        _resizeHooked = true;
        Window.ClientSizeChanged += KeepPlayWindowAspect;
        WindowLimits.LockAspect(Window.Handle, _settings.WindowWidth, _settings.WindowHeight);
        WindowLimits.WatchResize(DrawWhileResizing);
    }

    /// <summary>
    /// Gives the window back its fixed size, as for the title screen, when play is given up: it cannot be resized,
    /// full screen is left, and it goes to the middle of the desktop.
    /// </summary>
    private void OpenFixedWindow()
    {
        if (_fullScreen)
            ToggleFullScreen();

        Window.AllowUserResizing = false;
        _largestWindow = default;
        WindowLimits.SetMinimumSize(Window.Handle, 1, 1);
        WindowLimits.LiftMaximumSize(Window.Handle);
        _graphics.PreferredBackBufferWidth = _settings.StartWindowWidth;
        _graphics.PreferredBackBufferHeight = _settings.StartWindowHeight;
        _graphics.ApplyChanges();
        WindowLimits.Center(Window.Handle);
    }

    /// <summary>Gives up the match: the board goes, and the title screen comes back, in its own window.</summary>
    private void ReturnToTitle()
    {
        OpenFixedWindow();
        IScene title = _flow!.ReturnToTitle();
        _scene?.Dispose();
        _scene = title;
    }

    /// <summary>
    /// Makes the drawing area the size of the window, if it is not. A window can change size in ways the game
    /// does not hear of in time, such as the maximize button, and a drawing area of the old size would put the board
    /// in one corner of it.
    /// </summary>
    private void KeepDrawingAreaOnWindow()
    {
        (int width, int height) = WindowLimits.GetSize(Window.Handle);
        PresentationParameters area = GraphicsDevice.PresentationParameters;
        if (width <= 0 || height <= 0 || (area.BackBufferWidth == width && area.BackBufferHeight == height))
            return;

        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
        _graphics.ApplyChanges();
    }

    /// <summary>
    /// Answers the maximize button: the window is brought back to a normal one at the largest size of the
    /// board's shape that fits the desktop, in the middle of it, so there are no bars and the window can be moved
    /// without it changing size.
    /// </summary>
    private void FitMaximizedWindow()
    {
        WindowLimits.Restore(Window.Handle);
        WindowLimits.SetSize(Window.Handle, _largestWindow.X, _largestWindow.Y);
        WindowLimits.Center(Window.Handle);
        _playWindowSize = _largestWindow;
    }

    /// <summary>
    /// Redraws the game at the window's new size while the player is still dragging its edge. The system holds
    /// the game's own loop until the drag ends, so this runs from SDL's event watch instead. The board keeps its
    /// shape inside the window as it is drawn. An error is kept and thrown by the next <see cref="Update"/>.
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
        catch (Exception error)
        {
            // This runs inside SDL's native event loop, which an exception must not cross; Update throws it instead.
            _resizeError ??= error;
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
            WindowLimits.LiftMaximumSize(Window.Handle);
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
        if (!_fullScreen)
        {
            WindowLimits.SetMaximumSize(Window.Handle, _largestWindow.X, _largestWindow.Y);
            _playWindowSize = Window.ClientBounds.Size;
        }
    }

    /// <summary>Keeps the gameplay window at the board's width-to-height ratio while resizing.</summary>
    private void KeepPlayWindowAspect(object? sender, EventArgs args)
    {
        // Full screen takes the whole display; the board keeps its own ratio inside it. Before and after play the
        // window is fixed.
        if (_fullScreen || _largestWindow.X <= 0)
            return;

        Point size = Window.ClientBounds.Size;
        Point wanted = AspectSize(size);
        if (wanted != size)
            WindowLimits.SetSize(Window.Handle, wanted.X, wanted.Y);
    }

    /// <summary>
    /// The size nearest a window size that has the board's ratio, within the smallest and largest sizes; it follows
    /// whichever dimension the player changed more since the last size.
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
        int minimumWidth = Math.Min(_largestWindow.X,
            Math.Max(_settings.MinWindowWidth, (int)Math.Ceiling(_settings.MinWindowHeight * ratio)));
        int width = Math.Clamp(followWidth ? size.X : widthFromHeight, minimumWidth, _largestWindow.X);
        _playWindowSize = new Point(width, (int)Math.Round(width / ratio));
        return _playWindowSize;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        FlowSettings flow = _data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        _flow = new SceneFlow(GraphicsDevice, _data, flow);
        _dialog = new ConfirmDialog(GraphicsDevice, _data);
        _dialog.Require((IEnumerable<string>?)flow.Questions?.Values ?? [], "Game/Flow.json");
        WindowLimits.HoldCloseRequests();
        _scene = _flow.Start();
        if (_scene.ResizableWindow)
            OpenResizableWindow();
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _scene?.Dispose();
        _scene = null;
        _dialog?.Dispose();
        _data.Dispose();
        base.UnloadContent();
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        if (_resizeError is { } failed)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failed).Throw();

        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        bool clickDown = mouse.LeftButton == ButtonState.Pressed;
        bool rightDown = mouse.RightButton == ButtonState.Pressed;
        bool confirmDown = _input.Confirm.IsDown(keyboard, gamePad);
        bool cancelDown = _input.Cancel.IsDown(keyboard, gamePad);

        // A question open over the game gets the keys and the mouse, and the scene waits behind it.
        bool asking = _dialog is { IsOpen: true };
        if (_dialog is { IsOpen: true } question)
        {
            string name = question.Name!;
            DialogAnswer answer = question.Update(mouse.Position, IsActive && clickDown && !_clickWasDown,
                confirmDown && !_confirmWasDown, cancelDown && !_cancelWasDown);
            if (answer == DialogAnswer.Confirmed)
            {
                if (question.ActionOf(name) == DialogAction.ReturnToTitle)
                    ReturnToTitle();
                else
                    Exit();
            }
        }

        // The quit key first closes what a scene has open, such as an enlarged card. A press that finds nothing
        // open asks the scene's question, such as whether to give up the match, or if it has none ends the game; so
        // does the window's Close button.
        bool quitDown = _input.Quit.IsDown(keyboard, gamePad);
        bool quitPressed = quitDown && !_quitWasDown && !asking;
        bool closesFirst = quitPressed && _scene is { ClosesOnQuit: true };
        bool closeAsked = WindowLimits.TakeCloseRequest() && !asking;
        if ((quitPressed && !closesFirst) || closeAsked)
        {
            // The Close button asks only a question whose yes leaves the game; any other it answers by leaving.
            string? asked = _scene is null ? null : _flow!.QuestionFor(_scene);
            if (closeAsked && asked is not null && _dialog!.ActionOf(asked) != DialogAction.ExitGame)
                asked = null;
            if (asked is not null)
                _dialog!.Open(asked);
            else
                Exit();
        }

        _quitWasDown = quitDown;
        _confirmWasDown = confirmDown;
        _cancelWasDown = cancelDown;

        if (!_fullScreen && _largestWindow.X > 0 && WindowLimits.IsMaximized(Window.Handle))
            FitMaximizedWindow();

        bool fullScreenDown = _input.FullScreen.IsDown(keyboard, gamePad);
        if (fullScreenDown && !_fullScreenWasDown && IsActive && _scene is { ResizableWindow: true })
            ToggleFullScreen();
        _fullScreenWasDown = fullScreenDown;

        bool skipDown = _input.Skip.IsDown(keyboard, gamePad);

        // Scenes pause while the window is in the background, and while a question is open.
        if (_scene is { } scene && IsActive && _dialog is not { IsOpen: true } && !asking)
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
        if (!_fullScreen && _largestWindow.X > 0)
            KeepDrawingAreaOnWindow();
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
        _dialog?.Draw();
        base.Draw(gameTime);
    }
}
