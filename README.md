# Client Blacklist

A Jellyfin server plugin that keeps chosen client apps, such as the stock Jellyfin Android app, off the server.

## Use

Dashboard > Plugins > Client Blacklist lists every client app the server has seen, once per app whatever its version:
the apps of the signed-in devices and of the current sessions, and every app that has made an authenticated request
since the plugin was installed. Check the apps to block and save. The change applies to the next request; no restart.

An app missing from the list, for example one nobody has signed in with yet, can be added by name under "Another client
app". The name is the `Client` the app sends, the one Dashboard > Devices shows as its app, such as `Jellyfin Android`;
names match without regard to case.

To ban the stock Android app: check `Jellyfin Android` (or add it by name) and save. Android TV is a separate app,
`Android TV`, and stays allowed unless checked too.

## What a blocked app sees

Every request it makes gets `403 Forbidden`: the server's public info, sign-in, and, for devices already signed in, every
API call, stream, image and the web socket. Requests that carry only a token count as the app the token was issued to.
The device stays in Dashboard > Devices until it is deleted there; unchecking the app lets it back in with its old
session. The server log records each refused request at Information level, with the app, version, device and address.

Requests made with an API key are never blocked.

Blocking the app the settings page runs in, normally `Jellyfin Web`, locks that browser out too; the page marks that
app. To undo it without a client, stop Jellyfin and empty `<BlockedClients>` in
`plugins/configurations/Jellyfin.Plugin.ClientBlacklist.xml`.

The app name is what the client reports about itself. This stops the stock apps; a user who rebuilds an app with
another name, or edits its requests, gets through.

## How it works

The plugin adds middleware in front of Jellyfin's pipeline. For each request it asks the server's own authorization
context for the client app, which is the `Client` field of the `Authorization` (or `X-Emby-Authorization`) header, or
for a request with only a token, the app recorded for that token's device. A blocked app gets the 403 before any
endpoint runs.

The seen apps are kept in `plugins/configurations/Jellyfin.Plugin.ClientBlacklist.SeenClients.json`. Only authenticated
requests add to it, so anonymous requests cannot fill the list with made-up names.

## Install

1. In Jellyfin, open Dashboard > Plugins > Repositories (Catalog > Settings on some versions), and add this repository:

   ```
   https://raw.githubusercontent.com/alchemyyy/jellyfin-plugin-client-blacklist/main/manifest.json
   ```

2. Install Client Blacklist from the catalog, and restart Jellyfin.

Requires Jellyfin 12.1 or later (plugin ABI 12.1.0.0).

From a checkout, on a Debian package install reachable over key-based SSH, `./deploy.sh` (Git Bash on Windows) publishes
the plugin, packages it with a `meta.json` from `build.yaml`, replaces any installed version, restarts Jellyfin and
waits for it to report healthy. It deploys to the `media` SSH host by default; `./deploy.sh --help` lists the options.

## Uninstall

Uninstall the plugin from Dashboard > Plugins and restart Jellyfin. Every app is allowed again.

## Build

```sh
dotnet test Jellyfin.Plugin.ClientBlacklist.slnx
dotnet publish Jellyfin.Plugin.ClientBlacklist/Jellyfin.Plugin.ClientBlacklist.csproj -c Release
uv run .github/scripts/release.py package
```

Releases run through the Release workflow (Actions > Release > Run workflow on `main`), which builds, tests, publishes
the GitHub release, and records it in `manifest.json` on `main`.
