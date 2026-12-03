// 261203_code
// 261203_documentation

using System.Reflection;
using System.Runtime.InteropServices;

namespace TheLichKing;

/// <summary>
/// What MonoGame does not offer, done through the SDL library it runs on: window sizing and a message box.
/// </summary>
internal static class WindowLimits
{
    private const string Sdl = "SDL2";

    /// <summary>Arranges for SDL to be found under whichever name this system uses.</summary>
    static WindowLimits() => NativeLibrary.SetDllImportResolver(typeof(WindowLimits).Assembly, Resolve);

    /// <summary>Stops the player making the window smaller than a size.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The least width in pixels.</param>
    /// <param name="height">The least height in pixels.</param>
    public static void SetMinimumSize(IntPtr window, int width, int height) =>
        SDL_SetWindowMinimumSize(window, width, height);

    /// <summary>Stops the player making the window larger than a size.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The greatest width in pixels.</param>
    /// <param name="height">The greatest height in pixels.</param>
    public static void SetMaximumSize(IntPtr window, int width, int height) =>
        SDL_SetWindowMaximumSize(window, width, height);

    /// <summary>
    /// The size of the desktop the window is on, in the same units as the window's size, without the menu bar
    /// or task bar. Falls back to the whole display, and to no limit if SDL cannot say.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels.</returns>
    public static (int Width, int Height) DesktopSize(IntPtr window)
    {
        int display = Math.Max(0, SDL_GetWindowDisplayIndex(window));
        if (SDL_GetDisplayUsableBounds(display, out SdlRect area) == 0 && area.Width > 0 && area.Height > 0)
            return (area.Width, area.Height);
        if (SDL_GetDisplayBounds(display, out area) == 0 && area.Width > 0 && area.Height > 0)
            return (area.Width, area.Height);
        return (int.MaxValue, int.MaxValue);
    }

    private static SdlEventFilter? _watch;

    /// <summary>
    /// Calls a method with the new size each time the window's size changes, including while the player is
    /// still dragging its edge, when the game's own event loop is stopped by the system.
    /// </summary>
    /// <param name="resized">What to do, given the new width and height in pixels.</param>
    public static void WatchResize(Action<int, int> resized)
    {
        const int windowEvent = 0x200, sizeChanged = 6, resizedEvent = 5;
        _watch = (_, sdlEvent) =>
        {
            // SDL_WindowEvent: type, timestamp, window id, the event's kind in one byte, then two numbers.
            if (Marshal.ReadInt32(sdlEvent) == windowEvent)
            {
                byte kind = Marshal.ReadByte(sdlEvent, 12);
                if (kind is sizeChanged or resizedEvent)
                    resized(Marshal.ReadInt32(sdlEvent, 16), Marshal.ReadInt32(sdlEvent, 20));
            }

            return 0;
        };
        SDL_AddEventWatch(_watch, IntPtr.Zero);
    }

    /// <summary>Reads the client size of the window in pixels, as it is now.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels.</returns>
    public static (int Width, int Height) GetSize(IntPtr window)
    {
        SDL_GetWindowSize(window, out int width, out int height);
        return (width, height);
    }

    /// <summary>Sets the client size of the window in pixels.</summary>
    public static void SetSize(IntPtr window, int width, int height) => SDL_SetWindowSize(window, width, height);

    /// <summary>Shows a message in an error box of its own and waits for it to be closed.</summary>
    /// <param name="title">The box's title.</param>
    /// <param name="message">What went wrong.</param>
    public static void ShowError(string title, string message)
    {
        const uint errorIcon = 0x10;
        _ = SDL_ShowSimpleMessageBox(errorIcon, title, message, IntPtr.Zero);
    }

    /// <summary>Lets the window be as large as the system allows again, after <see cref="SetMaximumSize"/>.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void LiftMaximumSize(IntPtr window) => SDL_SetWindowMaximumSize(window, 100000, 100000);

    private static volatile bool _closeAsked;
    private static SdlEventFilter? _quitFilter;

    /// <summary>
    /// Keeps the window's Close button, and Alt+F4, from ending the game at once: the request is held, for the game
    /// to answer, such as with a question, and then see with <see cref="TakeCloseRequest"/>.
    /// </summary>
    public static void HoldCloseRequests()
    {
        const int quit = 0x100, windowEvent = 0x200, closeKind = 14;
        _quitFilter = (_, sdlEvent) =>
        {
            // The Close button is a close event for the window, and then a quit event once the last window is closed;
            // the game stops on either.
            int type = Marshal.ReadInt32(sdlEvent);
            if (type != quit && !(type == windowEvent && Marshal.ReadByte(sdlEvent, 12) == closeKind))
                return 1;

            _closeAsked = true;
            // Returning zero drops the event, so the game does not stop.
            return 0;
        };
        SDL_SetEventFilter(_quitFilter, IntPtr.Zero);
    }

    /// <summary>Tells whether the player has asked to close the window since the last time, and forgets it.</summary>
    /// <returns><see langword="true"/> if the Close button was pressed.</returns>
    public static bool TakeCloseRequest()
    {
        bool asked = _closeAsked;
        _closeAsked = false;
        return asked;
    }

    /// <summary>
    /// The size of the desktop the window is on, less the window's own title bar and borders, so that a window
    /// of that client size fits the desktop without the task bar or menu bar. Falls back to the whole desktop
    /// size if SDL cannot say how big the borders are.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels a window's client area can be at most.</returns>
    public static (int Width, int Height) DesktopClientSize(IntPtr window)
    {
        (int width, int height) = DesktopSize(window);
        if (SDL_GetWindowBordersSize(window, out int top, out int left, out int bottom, out int right) == 0
            && width != int.MaxValue)
        {
            return (width - left - right, height - top - bottom);
        }

        return (width, height);
    }

    /// <summary>Tells whether the player has maximized the window.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns><see langword="true"/> while the window is maximized.</returns>
    public static bool IsMaximized(IntPtr window)
    {
        const uint maximized = 0x80;
        return (SDL_GetWindowFlags(window) & maximized) != 0;
    }

    /// <summary>Brings a maximized window back to a normal one, which can then be given a size and a place.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void Restore(IntPtr window) => SDL_RestoreWindow(window);

    /// <summary>Puts a window in the middle of the desktop it is on.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void Center(IntPtr window)
    {
        const int centeredOnDisplay = 0x2FFF0000;
        int at = centeredOnDisplay | Math.Max(0, SDL_GetWindowDisplayIndex(window));
        SDL_SetWindowPosition(window, at, at);
    }

    private static SubclassProc? _aspectLock;

    /// <summary>
    /// On Windows, keeps a window's client area at a width-to-height ratio while the player drags its edges or
    /// corners, by correcting the rectangle Windows is about to give it. Elsewhere it does nothing, and the
    /// game puts the ratio right when the drag ends.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="ratioWidth">The width of the ratio.</param>
    /// <param name="ratioHeight">The height of the ratio.</param>
    public static void LockAspect(IntPtr window, int ratioWidth, int ratioHeight)
    {
        if (!OperatingSystem.IsWindows() || ratioWidth <= 0 || ratioHeight <= 0)
            return;

        // SDL's window handle is not the system's: ask SDL for the system's.
        var info = Marshal.AllocHGlobal(1024);
        try
        {
            for (int i = 0; i < 1024; i++)
                Marshal.WriteByte(info, i, 0);
            SDL_GetVersion(info);
            if (SDL_GetWindowWMInfo(window, info) == 0 || Marshal.ReadInt32(info, 4) != 1)
                return;

            IntPtr handle = Marshal.ReadIntPtr(info, 8);
            double ratio = (double)ratioWidth / ratioHeight;
            const uint sizing = 0x0214;
            _aspectLock = (hwnd, message, wParam, lParam, id, data) =>
            {
                if (message != sizing)
                    return DefSubclassProc(hwnd, message, wParam, lParam);

                // The edge being dragged: 1 left, 2 right, 3 top, 4 top left, 5 top right, 6 bottom, 7 bottom left, 8 bottom right.
                int edge = (int)wParam;
                var rect = Marshal.PtrToStructure<WinRect>(lParam);
                GetWindowRect(hwnd, out WinRect outer);
                GetClientRect(hwnd, out WinRect inner);
                int extraWidth = outer.Right - outer.Left - inner.Right;
                int extraHeight = outer.Bottom - outer.Top - inner.Bottom;
                int width = rect.Right - rect.Left - extraWidth;
                int height = rect.Bottom - rect.Top - extraHeight;
                if (edge is 3 or 6)
                {
                    // A top or bottom edge sets the height, and the width follows it to the right.
                    rect.Right = rect.Left + (int)Math.Round(height * ratio) + extraWidth;
                }
                else
                {
                    // The width leads, and the height follows, from the edge opposite the one being dragged.
                    int wanted = (int)Math.Round(width / ratio) + extraHeight;
                    if (edge is 4 or 5)
                        rect.Top = rect.Bottom - wanted;
                    else
                        rect.Bottom = rect.Top + wanted;
                }

                Marshal.StructureToPtr(rect, lParam, false);
                return (IntPtr)1;
            };
            SetWindowSubclass(handle, _aspectLock, UIntPtr.Zero, UIntPtr.Zero);
        }
        finally
        {
            Marshal.FreeHGlobal(info);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id, UIntPtr data);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out WinRect rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hwnd, out WinRect rect);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetVersion(IntPtr version);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowWMInfo(IntPtr window, IntPtr info);

    // MonoGame ships SDL under a different file name on each system.
    /// <summary>Loads SDL by its name on this system.</summary>
    /// <param name="name">The library asked for.</param>
    /// <param name="assembly">The assembly asking.</param>
    /// <param name="path">Where to search.</param>
    /// <returns>The library, or zero to leave the search to .NET.</returns>
    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Sdl)
            return IntPtr.Zero;

        string file = OperatingSystem.IsWindows() ? "SDL2.dll"
            : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib"
            : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, assembly, path, out IntPtr library) ? library : IntPtr.Zero;
    }

    /// <summary>SDL's smallest window size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="minWidth">The least width in pixels.</param>
    /// <param name="minHeight">The least height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMinimumSize(IntPtr window, int minWidth, int minHeight);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SdlEventFilter(IntPtr userdata, IntPtr sdlEvent);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_AddEventWatch(SdlEventFilter filter, IntPtr userdata);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetEventFilter(SdlEventFilter filter, IntPtr userdata);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMaximumSize(IntPtr window, int maxWidth, int maxHeight);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowDisplayIndex(IntPtr window);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayUsableBounds(int displayIndex, out SdlRect rect);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayBounds(int displayIndex, out SdlRect rect);

    /// <summary>SDL's rectangle.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct SdlRect(int X, int Y, int Width, int Height);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowSize(IntPtr window, int width, int height);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetWindowSize(IntPtr window, out int width, out int height);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowBordersSize(IntPtr window, out int top, out int left, out int bottom, out int right);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_GetWindowFlags(IntPtr window);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_RestoreWindow(IntPtr window);

    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowPosition(IntPtr window, int x, int y);

    /// <summary>SDL's message box with an OK button.</summary>
    /// <param name="flags">Which icon to show.</param>
    /// <param name="title">The box's title.</param>
    /// <param name="message">The words in the box.</param>
    /// <param name="window">The window that owns it, or zero for none.</param>
    /// <returns>Zero if the box was shown.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_ShowSimpleMessageBox(
        uint flags,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string title,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string message,
        IntPtr window);
}
