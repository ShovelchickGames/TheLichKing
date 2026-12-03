// 261203_code
// 261203_documentation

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
    private const string Stamp = "AppData.version";
    private static string? _unpacked;

    /// <summary>The version of this game, which is stamped into the AppData folder it unpacks.</summary>
    private static string Version => typeof(AppDataFolder).Assembly.GetName().Version?.ToString() ?? "unknown";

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
        bool published = Path.GetFileNameWithoutExtension(Environment.ProcessPath) == typeof(AppDataFolder).Assembly.GetName().Name
            && !string.Equals(Path.GetFullPath(beside), Path.GetFullPath(built), StringComparison.OrdinalIgnoreCase);
        if (!published)
            return built;

        Unpack(Path.Combine(home, Pack), beside, Version);
        _unpacked = beside;
        return beside;
    }

    /// <summary>
    /// Says so when the unpacked AppData folder is from another version of the game, which is a likely reason for a
    /// file in it to be wrong, since the game never updates it once unpacked.
    /// </summary>
    /// <returns>A sentence for an error message, or an empty string if the folder matches this version or is not an unpacked one.</returns>
    public static string VersionNote()
    {
        if (_unpacked is null)
            return "";

        string path = Path.Combine(_unpacked, Stamp);
        string? found = File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        return found == Version
            ? ""
            : $"\n\nThis AppData folder was unpacked by {(found is null ? "an earlier version" : $"version {found}")} of the game; "
                + $"this is version {Version}. Delete the folder to unpack the files that belong to this version.";
    }

    /// <summary>Creates a folder from a pack, only if the folder does not exist yet.</summary>
    /// <param name="pack">The zip file holding the folder's contents.</param>
    /// <param name="destination">The folder to create.</param>
    /// <param name="version">The game's version, to write in the folder as <c>AppData.version</c>; none if null.</param>
    /// <exception cref="InvalidDataException">The pack is missing or damaged, or cannot be written out.</exception>
    public static void Unpack(string pack, string destination, string? version = null)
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
            if (version is not null)
                File.WriteAllText(Path.Combine(partial, Stamp), version);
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
