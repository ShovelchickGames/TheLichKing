// 261201_code
// 261201_documentation

using System.IO.Compression;

namespace TheLichKing.Data;

/// <summary>
/// Finds the AppData folder the game reads. A published game comes with AppData packed in AppData.pak,
/// and the first time it runs it unpacks that beside the executable, where the files can be edited.
/// </summary>
internal static class AppDataFolder
{
    private const string Name = "AppData";
    private const string Pack = "AppData.pak";

    /// <summary>
    /// The folder to read. For a published game this is AppData beside the executable, unpacked from
    /// AppData.pak if it is not there yet.
    /// </summary>
    /// <returns>The path of the AppData folder.</returns>
    /// <exception cref="InvalidDataException">The folder is missing and cannot be unpacked.</exception>
    public static string Locate()
    {
        string built = Path.Combine(AppContext.BaseDirectory, Name);
        if (Path.GetDirectoryName(Environment.ProcessPath) is not { } home)
            return built;

        // A build already has AppData beside it. A published game runs from where it was unpacked instead.
        string beside = Path.Combine(home, Name);
        bool published = Path.GetFileNameWithoutExtension(Environment.ProcessPath) == nameof(TheLichKing)
            && !string.Equals(Path.GetFullPath(beside), Path.GetFullPath(built), StringComparison.OrdinalIgnoreCase);
        if (!published)
            return built;

        Unpack(Path.Combine(home, Pack), beside);
        return beside;
    }

    /// <summary>Creates a folder from a pack, only if the folder does not exist yet.</summary>
    /// <param name="pack">The zip file holding the folder's contents.</param>
    /// <param name="destination">The folder to create.</param>
    /// <exception cref="InvalidDataException">The pack is missing or damaged, or cannot be written out.</exception>
    public static void Unpack(string pack, string destination)
    {
        if (Directory.Exists(destination))
            return;

        if (!File.Exists(pack))
            throw new InvalidDataException($"{pack} is missing. It belongs in the same folder as the game.");

        // Built under another name first, so an interrupted unpacking is not mistaken for the finished folder.
        string partial = destination + ".partial";
        try
        {
            if (Directory.Exists(partial))
                Directory.Delete(partial, recursive: true);
            ZipFile.ExtractToDirectory(pack, partial);
            Directory.Move(partial, destination);
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException(
                $"{pack} could not be unpacked to {destination}. The game needs a folder it can write to."
                + $"\n{error.Message}", error);
        }
    }
}
