using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// Refuses requests from blocked client apps with 403 Forbidden, and records the apps of authenticated requests in <see cref="SeenClients"/>.
/// </summary>
/// <remarks>
/// The client app is what the server itself reads: the <c>Client</c> field of the <c>Authorization</c> header, or, for requests that carry
/// only a token, such as streams, images and the web socket, the app the token was issued to. So a blocked app can neither sign in nor
/// keep using a session it already has. Requests made with an API key are never blocked.
/// </remarks>
/// <param name="next">The next middleware.</param>
/// <param name="getBlockedClients">Returns the blocked client app names.</param>
/// <param name="seenClients">The client apps seen so far.</param>
/// <param name="logger">The logger.</param>
public sealed class ClientBlacklistMiddleware(
    RequestDelegate next,
    Func<IReadOnlyList<string>> getBlockedClients,
    SeenClients seenClients,
    ILogger<ClientBlacklistMiddleware> logger)
{
    /// <summary>
    /// Answers a request from a blocked client app with 403, and passes any other request on.
    /// </summary>
    /// <param name="context">The request context.</param>
    /// <param name="authorizationContext">Reads the client app of the request.</param>
    /// <returns>A task that completes when the request is handled.</returns>
    public async Task InvokeAsync(HttpContext context, IAuthorizationContext authorizationContext)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(authorizationContext);

        // The HttpRequest overload leaves the server's own per-request cache to the server's pipeline
        AuthorizationInfo authorization = await authorizationContext.GetAuthorizationInfo(context.Request).ConfigureAwait(false);
        string? client = authorization.IsApiKey ? null : authorization.Client?.Trim();
        if (string.IsNullOrEmpty(client))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        // Only authenticated apps are recorded, so anonymous requests cannot fill the list with made-up names
        if (authorization.IsAuthenticated)
        {
            seenClients.Record(client);
        }

        if (!IsBlocked(client))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        logger.LogInformation(
            "Client Blacklist refused {Method} {Path} from {Client} {Version} on {Device} ({RemoteIp})",
            context.Request.Method,
            context.Request.Path.Value,
            client,
            authorization.Version,
            authorization.Device,
            context.Connection.RemoteIpAddress);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("This client app is blocked on this server.", context.RequestAborted).ConfigureAwait(false);
    }

    private bool IsBlocked(string client)
    {
        foreach (string blockedClient in getBlockedClients())
        {
            if (string.Equals(blockedClient?.Trim(), client, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
