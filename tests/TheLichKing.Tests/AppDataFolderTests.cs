using System.IO.Compression;
using TheLichKing.Data;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Checks how AppData is unpacked beside a published game.</summary>
public class AppDataFolderTests
{
    /// <summary>The first unpacking creates the folder; later ones leave it alone and need no pack.</summary>
    [Fact]
    public void ThePackIsUnpackedOnlyWhenThereIsNoFolderYet()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string source = Path.Combine(root, "source");
            string pack = Path.Combine(root, "AppData.pak");
            string destination = Path.Combine(root, "AppData");
            Directory.CreateDirectory(Path.Combine(source, "Set"));
            File.WriteAllText(Path.Combine(source, "Game.json"), "original");
            File.WriteAllText(Path.Combine(source, "Set", "One.json"), "cards");
            ZipFile.CreateFromDirectory(source, pack);

            AppDataFolder.Unpack(pack, destination);
            Assert.Equal("cards", File.ReadAllText(Path.Combine(destination, "Set", "One.json")));

            File.WriteAllText(Path.Combine(destination, "Game.json"), "edited");
            AppDataFolder.Unpack(pack, destination);

            // An existing folder is left exactly as it is, and then the pack is not needed.
            Assert.Equal("edited", File.ReadAllText(Path.Combine(destination, "Game.json")));
            File.Delete(pack);
            AppDataFolder.Unpack(pack, destination);
            Assert.False(Directory.Exists(destination + ".partial"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A pack that cannot be used is named in the message, and no folder is left behind.</summary>
    [Fact]
    public void AMissingOrDamagedPackIsReportedByName()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string pack = Path.Combine(root, "AppData.pak");
            string destination = Path.Combine(root, "AppData");

            Assert.Contains("AppData.pak is missing",
                Assert.Throws<InvalidDataException>(() => AppDataFolder.Unpack(pack, destination)).Message);
            File.WriteAllText(pack, "not a zip");
            Assert.Contains("could not be unpacked",
                Assert.Throws<InvalidDataException>(() => AppDataFolder.Unpack(pack, destination)).Message);
            Assert.False(Directory.Exists(destination));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}