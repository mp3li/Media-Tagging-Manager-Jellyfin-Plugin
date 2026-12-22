# Testing

With a .NET 10 SDK, run the Jellyfin 12.4 compatibility checks:

```sh
dotnet run --project Tests/Compatibility/Compatibility.csproj -c Release
```

These checks use real plugin services and Jellyfin 12.4 assemblies with a fixture
library and temporary files. They cover settings persistence, library boundaries,
metadata ownership, failed and unchanged scans, backup restore, task registration,
and the shared tag/logo contracts without contacting metadata providers.

To also compile and exercise Collection Manager's current activity gate directly,
pass `-p:CollectionManagerSource="/path/to/Collection Manager Jellyfin Plugin/Collection Manager"`.
This reads the companion source without modifying or building its project.

`ServerIntegration/three-plugin-check.py` and `ServerIntegration/browser-three.mjs`
exercise real HTTP and Chrome workflows on a disposable loopback server with all
three updated plugins and Home Screen Manager's normal injection dependencies.
The Python script documents fixture setup and requires a source-snapshot marker
and matching disposable server ID. Run `nfo` before `configure`, then `mutate`,
`verify`, the browser check, a server restart, and `restart`. The automatic update
check preserves Collection Manager's opt-in setting and three-minute quiet period.
These tests use synthetic media, real NFO files, and a real Jellyfin Web build;
they do not use production libraries or metadata-provider credentials.

The historical Jellyfin 10.11.11 source-level compatibility review is documented
in `../Documentation/JELLYFIN_10.11.11_COMPATIBILITY_AUDIT.md`.

Manual and real-server verification is documented separately in
`../Documentation/goal-testing.txt`.
