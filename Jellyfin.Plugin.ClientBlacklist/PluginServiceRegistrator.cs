using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// Registers the plugin's services with the server.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        // Kept next to the plugin's settings file
        serviceCollection.AddSingleton(services => new SeenClients(
            Path.Combine(services.GetRequiredService<IApplicationPaths>().PluginConfigurationsPath, "Jellyfin.Plugin.ClientBlacklist.SeenClients.json"),
            services.GetRequiredService<ILogger<SeenClients>>()));
        serviceCollection.AddTransient<IStartupFilter, ClientBlacklistStartupFilter>();
    }
}
