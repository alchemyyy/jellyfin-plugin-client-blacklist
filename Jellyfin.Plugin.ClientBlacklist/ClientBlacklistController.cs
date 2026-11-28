using System.Collections.Generic;
using System.Linq;
using Jellyfin.Data.Queries;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Devices;
using MediaBrowser.Controller.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.ClientBlacklist;

/// <summary>
/// Lists the client apps the settings page offers to block.
/// </summary>
/// <param name="seenClients">The client apps seen so far.</param>
/// <param name="deviceManager">The server's signed-in devices.</param>
/// <param name="sessionManager">The server's sessions.</param>
[ApiController]
[Route("ClientBlacklist")]
[Authorize(Policy = Policies.RequiresElevation)]
public class ClientBlacklistController(
    SeenClients seenClients,
    IDeviceManager deviceManager,
    ISessionManager sessionManager) : ControllerBase
{
    /// <summary>
    /// Gets every client app name the server has seen, one per app whatever its version, sorted.
    /// </summary>
    /// <remarks>
    /// The apps of the signed-in devices and of the current sessions are added to the plugin's record first, so the list holds them even
    /// from before the plugin was installed.
    /// </remarks>
    /// <returns>The client app names.</returns>
    [HttpGet("Clients")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> GetClients()
    {
        seenClients.Record(deviceManager.GetDevices(new DeviceQuery()).Items.Select(device => device.AppName));
        seenClients.Record(sessionManager.Sessions.Select(session => session.Client));
        return Ok(seenClients.GetNames());
    }
}
