using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CountdownWidget.Core;

namespace CountdownWidget.Services;

/// <summary>Saves countdowns to %APPDATA%\CountdownWidget\countdowns.json.</summary>
internal static class Store
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CountdownWidget");

    private static string FilePath => Path.Combine(Folder, "countdowns.json");

    /// <summary>Null on first run (no file yet).</summary>
    public static List<Countdown>? Load()
    {
        if (!File.Exists(FilePath)) return null;
        try
        {
            return JsonSerializer.Deserialize<List<Countdown>>(File.ReadAllText(FilePath), Options) ?? new();
        }
        catch (Exception)
        {
            // Keep the unreadable file for recovery instead of overwriting it.
            File.Copy(FilePath, FilePath + ".bad", overwrite: true);
            return new();
        }
    }

    public static void Save(IEnumerable<Countdown> countdowns)
    {
        Directory.CreateDirectory(Folder);
        string tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(countdowns, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
