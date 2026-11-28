using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.ClientBlacklist.Tests;

public sealed class ClientBlacklistMiddlewareTests : IDisposable
{
    private const string InnerBody = "inner";

    private readonly string directory = Directory.CreateTempSubdirectory("client-blacklist-").FullName;

    private string SeenClientsFile => Path.Combine(directory, "seen.json");

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData("Jellyfin Android")]
    [InlineData("jellyfin android")]
    [InlineData(" Jellyfin Android ")]
    public async Task BlockedClient_IsRefusedWithoutReachingTheServer(string client)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        AuthorizationInfo authorization = new AuthorizationInfo { Client = client, IsAuthenticated = true };
        await using WebApplication application = await StartServerAsync(authorization, ["Jellyfin Android"], cancellationToken);

        using HttpResponseMessage response = await application.GetTestClient().GetAsync(new Uri("/Users/Me", UriKind.Relative), cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotEqual(InnerBody, await response.Content.ReadAsStringAsync(cancellationToken));
    }

    [Fact]
    public async Task UnauthenticatedBlockedClient_IsRefusedButNotRecorded()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        AuthorizationInfo authorization = new AuthorizationInfo { Client = "Jellyfin Android" };
        await using WebApplication application = await StartServerAsync(authorization, ["Jellyfin Android"], cancellationToken);

        using HttpResponseMessage response = await application.GetTestClient().GetAsync(new Uri("/System/Info/Public", UriKind.Relative), cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(new SeenClients(SeenClientsFile, NullLogger<SeenClients>.Instance).GetNames());
    }

    [Theory]
    [InlineData("Jellyfin Web", false)]
    [InlineData(null, false)]
    [InlineData("Jellyfin Android", true)]
    public async Task OtherClientsAndAPIKeys_PassThrough(string? client, bool isApiKey)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        AuthorizationInfo authorization = new AuthorizationInfo { Client = client, IsApiKey = isApiKey, IsAuthenticated = true };
        await using WebApplication application = await StartServerAsync(authorization, ["Jellyfin Android"], cancellationToken);

        using HttpResponseMessage response = await application.GetTestClient().GetAsync(new Uri("/Users/Me", UriKind.Relative), cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(InnerBody, await response.Content.ReadAsStringAsync(cancellationToken));
    }

    [Fact]
    public async Task AuthenticatedClients_AreRecordedOncePerNameAndKeptAcrossRestarts()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        foreach (string client in new[] { "Jellyfin Web", "JELLYFIN WEB", "Jellyfin Android" })
        {
            AuthorizationInfo authorization = new AuthorizationInfo { Client = client, IsAuthenticated = true };
            await using WebApplication application = await StartServerAsync(authorization, [], cancellationToken);
            using HttpResponseMessage response = await application.GetTestClient().GetAsync(new Uri("/Users/Me", UriKind.Relative), cancellationToken);
        }

        Assert.Equal(["Jellyfin Android", "Jellyfin Web"], new SeenClients(SeenClientsFile, NullLogger<SeenClients>.Instance).GetNames());
    }

    private async Task<WebApplication> StartServerAsync(AuthorizationInfo authorization, string[] blockedClients, CancellationToken cancellationToken)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IAuthorizationContext>(new FixedAuthorizationContext(authorization));
        builder.Services.AddSingleton(services => new SeenClients(SeenClientsFile, services.GetRequiredService<ILogger<SeenClients>>()));
        WebApplication application = builder.Build();
        application.UseMiddleware<ClientBlacklistMiddleware>((Func<IReadOnlyList<string>>)(() => blockedClients));
        application.Run(context => context.Response.WriteAsync(InnerBody, context.RequestAborted));
        await application.StartAsync(cancellationToken);
        return application;
    }

    private sealed class FixedAuthorizationContext(AuthorizationInfo authorization) : IAuthorizationContext
    {
        public Task<AuthorizationInfo> GetAuthorizationInfo(HttpContext requestContext) => Task.FromResult(authorization);

        public Task<AuthorizationInfo> GetAuthorizationInfo(HttpRequest requestContext) => Task.FromResult(authorization);
    }
}
