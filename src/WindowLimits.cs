// 261130_code
// 261130_documentation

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
