using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// The client app names the server has seen, one per app whatever its version, kept in a JSON file so they outlive the devices that used them.
/// Names compare without regard to case; the first spelling seen is kept.
/// </summary>
public sealed class SeenClients
{
    private readonly ConcurrentDictionary<string, byte> names = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock saveLock = new();
    private readonly string filePath;
    private readonly ILogger<SeenClients> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SeenClients"/> class, loading the names saved in <paramref name="filePath"/>.
    /// </summary>
    /// <param name="filePath">The JSON file that holds the names.</param>
    /// <param name="logger">The logger.</param>
    public SeenClients(string filePath, ILogger<SeenClients> logger)
    {
        this.filePath = filePath;
        this.logger = logger;
        if (!File.Exists(filePath))
        {
            return;
        }

        try
        {
            foreach (string name in JsonSerializer.Deserialize<string[]>(File.ReadAllText(filePath)) ?? [])
            {
                AddName(name);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(exception, "Client Blacklist could not read the seen clients from {FilePath}", filePath);
        }
    }

    /// <summary>
    /// Gets the names, sorted.
    /// </summary>
    /// <returns>The names.</returns>
    public IReadOnlyList<string> GetNames()
    {
        return [.. names.Keys.Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// Adds the names not seen before and saves the file when there are any.
    /// Blank names are ignored and the rest are trimmed.
    /// </summary>
    /// <param name="clientNames">The client app names.</param>
    public void Record(IEnumerable<string?> clientNames)
    {
        ArgumentNullException.ThrowIfNull(clientNames);
        bool added = false;
        foreach (string? name in clientNames)
        {
            added |= AddName(name);
        }

        if (added)
        {
            Save();
        }
    }

    /// <summary>
    /// Adds a name not seen before and saves the file when it is new.
    /// </summary>
    /// <param name="clientName">The client app name; a blank one is ignored.</param>
    public void Record(string? clientName)
    {
        if (AddName(clientName))
        {
            Save();
        }
    }

    private bool AddName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name) && names.TryAdd(name.Trim(), 0);
    }

    private void Save()
    {
        // Each save writes every name, so the last of concurrent saves holds them all
        lock (saveLock)
        {
            string temporaryPath = filePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(GetNames()));
                File.Move(temporaryPath, filePath, overwrite: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Client Blacklist could not save the seen clients to {FilePath}", filePath);
            }
        }
    }
}
