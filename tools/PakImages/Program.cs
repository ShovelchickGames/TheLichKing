using System.Text.Json;
using System.Text.Json.Serialization;
using PakImages;

// PakImages <settings file> <folder>: shrinks the images in the folder as the settings say, changing them in place.
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: PakImages <Pak.json> <staged AppData folder>");
    return 2;
}

try
{
    Shrinker.Run(args[0], args[1]);
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
{
    // The "file : error :" form is what makes the build report it as an error against that file.
    Console.Error.WriteLine($"{Path.GetFullPath(args[0])} : error : {error.Message}");
    return 1;
}

namespace PakImages
{
    /// <summary>AppData/Game/Pak.json</summary>
    /// <param name="Resize">The images to shrink as they are packed.</param>
    /// <param name="Exclude">Files left out of the pack, as patterns like those of <see cref="ResizeRule.Files"/>. Optional.</param>
    internal sealed record PakSettings(ResizeRule[] Resize, string[]? Exclude = null);

    /// <summary>One group of images and the size they are packed at.</summary>
    /// <param name="Files">A path inside AppData; "*" stands for any part of one folder or file name.</param>
    /// <param name="MaxPixels">The most pixels either side of a packed image may have.</param>
    internal sealed record ResizeRule(string Files, int MaxPixels);

    /// <summary>Applies the pack settings to a staged copy of AppData.</summary>
    internal static class Shrinker
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
        };

        /// <summary>Removes the files the settings exclude, then shrinks every image a rule names.</summary>
        /// <param name="settingsFile">The pack settings.</param>
        /// <param name="folder">The staged copy, which is changed.</param>
        /// <exception cref="InvalidDataException">A rule is wrong, matches nothing, or names an unreadable image.</exception>
        public static void Run(string settingsFile, string folder)
        {
            PakSettings settings = JsonSerializer.Deserialize<PakSettings>(File.ReadAllText(settingsFile), Options)
                ?? throw new InvalidDataException("The file is empty.");

            foreach (string pattern in settings.Exclude ?? [])
            {
                string[] left = Find(folder, pattern);
                if (left.Length == 0)
                    throw new InvalidDataException($"No files match {pattern}.");

                foreach (string file in left)
                    File.Delete(file);
                Console.WriteLine($"{pattern}: {left.Length} left out.");
            }

            foreach (ResizeRule rule in settings.Resize)
            {
                if (rule.MaxPixels <= 0)
                    throw new InvalidDataException($"\"maxPixels\" for {rule.Files} must be more than 0.");

                string[] files = Find(folder, rule.Files);
                if (files.Length == 0)
                    throw new InvalidDataException($"No files match {rule.Files}.");

                int resized = files.AsParallel().Count(file => Shrink(file, rule.MaxPixels));
                Console.WriteLine($"{rule.Files}: {resized} of {files.Length} resized to {rule.MaxPixels} pixels.");
            }
        }

        private static string[] Find(string folder, string pattern)
        {
            string[] parts = pattern.Split('/');
            IEnumerable<string> folders = [folder];
            foreach (string part in parts[..^1])
                folders = [.. folders.SelectMany(parent => Directory.GetDirectories(parent, part))];
            return [.. folders.SelectMany(parent => Directory.GetFiles(parent, parts[^1]))];
        }

        private static bool Shrink(string file, int maxPixels)
        {
            try
            {
                Image image = Png.Read(File.ReadAllBytes(file));
                Image smaller = Resize.ToFit(image, maxPixels);
                if (ReferenceEquals(image, smaller))
                    return false;

                File.WriteAllBytes(file, Png.Write(smaller));
                return true;
            }
            catch (Exception error) when (error is InvalidDataException or EndOfStreamException or ArgumentException)
            {
                throw new InvalidDataException($"{file}: {error.Message}", error);
            }
        }
    }
}
