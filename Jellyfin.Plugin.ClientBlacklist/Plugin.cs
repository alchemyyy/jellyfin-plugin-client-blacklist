using System;
using System.Collections.Generic;
using Jellyfin.Plugin.ClientBlacklist.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// The Client Blacklist plugin: its settings name the client apps that <see cref="ClientBlacklistMiddleware"/> refuses.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    /// <param name="applicationPaths">The server's application paths.</param>
    /// <param name="xmlSerializer">The server's XML serializer.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    /// <summary>
    /// Gets the plugin the server created, or null before it does.
    /// </summary>
    public static Plugin? Instance { get; private set; }

    /// <inheritdoc />
    public override string Name => "Client Blacklist";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("f8a7a356-d12f-42ec-848c-c8140e99c28f");

    /// <inheritdoc />
    public override string Description => "Refuses every request from the client apps checked in its settings.";

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = "Jellyfin.Plugin.ClientBlacklist.Configuration.configPage.html",
            },
        ];
    }
}
