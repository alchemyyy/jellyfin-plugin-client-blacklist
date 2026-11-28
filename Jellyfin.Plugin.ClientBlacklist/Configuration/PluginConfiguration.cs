using System.Diagnostics.CodeAnalysis;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.ClientBlacklist.Configuration;

/// <summary>
/// The plugin settings.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the client app names, such as <c>Jellyfin Android</c>, whose requests the server refuses.
    /// Names match without regard to case.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "The server's XML and JSON serializers both need a settable collection")]
    public string[] BlockedClients { get; set; } = [];
}
