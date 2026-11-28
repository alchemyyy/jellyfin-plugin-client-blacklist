using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// Installs <see cref="ClientBlacklistMiddleware"/> ahead of Jellyfin's pipeline, so blocked apps reach no endpoint.
/// </summary>
public sealed class ClientBlacklistStartupFilter : IStartupFilter
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return application =>
        {
            // Read on each request, so saved settings apply at once
            Func<IReadOnlyList<string>> getBlockedClients = () => Plugin.Instance?.Configuration.BlockedClients ?? [];
            application.UseMiddleware<ClientBlacklistMiddleware>(getBlockedClients);
            next(application);
        };
    }
}
