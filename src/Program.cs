// 261203_code
// 261203_documentation

using TheLichKing;
using TheLichKing.Data;

// A published game has no console, so without this a bad data file would close it without a word.
// The words are here rather than in AppData, which may be what is broken.
try
{
    using var game = new LichKingGame();
    game.Run();
    return 0;
}
catch (Exception error)
{
    bool data = error is InvalidDataException or IOException or UnauthorizedAccessException;
    string message = data
        ? $"{error.Message}\n\nIf a file in AppData is at fault, fix it, or delete the AppData folder to unpack the "
            + "original files again." + AppDataFolder.VersionNote()
        : $"The game stopped unexpectedly.\n{error.Message}\n\nIf you have edited the files in AppData, "
            + "check your changes, or delete the folder to get the original files back."
            + AppDataFolder.VersionNote();
    Console.Error.WriteLine(error);
    WindowLimits.ShowError(Title(), message);
    return 1;
}

// The game's name from AppData, or the program's own when AppData is what cannot be read.
static string Title()
{
    try
    {
        using var data = new GameData(AppDataFolder.Locate());
        return data.Load<GameSettings>("Game/Game.json").WindowTitle;
    }
    catch (Exception)
    {
        return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Game";
    }
}
