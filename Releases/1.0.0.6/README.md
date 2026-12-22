# 1.0.0.6

Compatibility update for Jellyfin 12.4 and .NET 10. The existing dashboard,
controls, settings schema, metadata formats, task keys and companion logo
interfaces are preserved.

Selected-library edits and cleanup now use virtual-library membership instead
of physical scan-root IDs. This fixes rejected edits in selected libraries and
keeps cast/crew and production changes associated with the correct library.

Validation includes 46 compatibility checks and isolated Jellyfin Server/Web
12.4.0 testing with Collection Manager 0.1.0.83 and Home Screen Manager 0.1.0.70.
The final package also passed 22 Chrome checks across Modern desktop/mobile and
Legacy desktop. Fixtures covered tagging, metadata preservation, native NFO
policy, backups, automatic collections, shared logos, ordering and restart
persistence. Live provider lookups and production database migration were not
part of those isolated integration tests.

The ZIP contains only the plugin DLL and LICENSE. Developer checkout paths are
removed from the DLL's build metadata. The previous 1.0.0.5 package remains in
the catalog for Jellyfin 10.11.11.

Update using the existing repository in Jellyfin's Dashboard, then restart when
prompted. This version requires Jellyfin 12.4.
