<p align="center">
  <img src="Assets/Branding/media-tagging-manager-icon.png" alt="Media Tagging Manager icon: retro television with a question mark" width="180" />
</p>

<h1 align="center">Media Tagging Manager Jellyfin Plugin</h1>

<p align="center">
  A Jellyfin metadata companion for organizing the media you already own with current streaming providers, television networks, provider and network logos, genres, keywords, collections, cast, crew, people photos, recommendations, similar titles, more like this, image links and posters, production companies, production countries, production-company logos, community ratings, vote counts, age ratings, country-specific classifications, adult-content flags, original language, spoken languages, and translations.
</p>

<p align="center">
  <img alt="Version: 1.0.0.6" src="Assets/Badges/version.svg" />
  <img alt="Status: Stable release" src="Assets/Badges/status.svg" />
  <img alt="Platform: Jellyfin 12.4" src="Assets/Badges/platform.svg" />
  <img alt="Interface: Jellyfin Dashboard" src="Assets/Badges/interface.svg" />
  <img alt="Metadata types: 25" src="Assets/Badges/tag-types.svg" />
  <img alt="Sources: TMDb and Watchmode" src="Assets/Badges/sources.svg" />
  <img alt="Refresh: Manual or scheduled" src="Assets/Badges/refresh.svg" />
</p>

## Why This Plugin Was Created

I created Media Tagging Manager after many years as a Jellyfin user, for fellow
Jellyfin users. I wanted better discovery and organization within my
libraries, and this plugin became the first step: give every supported media
item the fullest available information and represent its key details as
consistent, useful metadata.

Complete metadata creates the foundation for everything that follows. Once
media is thoroughly tagged, those tags can be used to organize titles into
collections and then display those collections on the Jellyfin home screen.
Used by itself, Media Tagging Manager is a powerful tagging and
organization tool covering the 25 metadata types listed in the **Metadata
types** section below.

This approach is especially valuable for archival-minded libraries. Consistent
metadata preserves important context around each item, makes large libraries
easier to search and audit, and keeps their organization understandable as they
grow and change over time.

Media Tagging Manager is the metadata backbone of my other Jellyfin plugins.
They use the tags created here to organize and display the content you request,
while this plugin remains fully useful as a standalone metadata tool.

## About Media Tagging Manager

Media Tagging Manager reads only the Jellyfin libraries you explicitly select.
For supported Movies and Series, it can enrich or organize metadata from TMDb
and, where appropriate, Watchmode. Episodes inherit their series context.

Media Tagging Manager is a complete standalone plugin for adding and managing
tags, enriching metadata, reviewing library information, and saving related
visual assets and records. It can also be used with two standalone companion
plugins: [Collection Manager Jellyfin Plugin](https://github.com/mp3li/Collection-Manager-Jellyfin-Plugin)
and [Home Screen Manager](https://github.com/mp3li/Home-Screen-Sections-Manager-Jellyfin-Plugin).
Each plugin can be used independently, or they can be used together as part of
a connected Jellyfin workflow.

When used together, [Collection Manager](https://github.com/mp3li/Collection-Manager-Jellyfin-Plugin)
can use all 25 metadata types created or maintained here, along with the
existing tags already attached to your media, to build and maintain collections
and create their artwork. [Home Screen Manager](https://github.com/mp3li/Home-Screen-Sections-Manager-Jellyfin-Plugin)
can then create home-screen sections from collections, tags, or entire
libraries, opening up nearly endless possibilities for organization and
discovery. Those sections can be ordered by title, release date, date added,
rating, or a custom manual order, with additional control over artwork size,
Jellyfin image type, poster, wide, square, or circle presentation shapes, and
whether the media name and year appear beneath the artwork. Together, the
three plugins can carry enriched metadata through organization and into a
deeply customized home-screen experience
without making that larger workflow mandatory.

On its own, Media Tagging Manager supports metadata enrichment, automated
tagging, visual assets, and detailed library review. A few examples of what the
resulting metadata can reveal are:

- “Where can I stream this title in my country right now?”
- “Which television network is this series associated with?”
- “Which titles in my library share a genre, keyword, collection, cast member,
  production company, language, or TMDb relationship?”

The plugin does not download media, rename files, alter video/audio streams,
or bypass any streaming service’s access controls.

## Metadata Types

Media Tagging Manager handles 25 distinct metadata types. Five are normal,
prefixed Jellyfin tags; the other types are native Jellyfin metadata,
people/image metadata, or plugin-owned relationship records and image cache
data for future compatible plugins.

| Metadata type | Example | Meaning |
| --- | --- | --- |
| Provider tag | `Provider: Netflix` | A current streaming provider, rental service, purchase service, or free viewing service where the title is available in one of your selected regions. |
| Network tag | `Network: BBC One` | A title-level television network or original distributor returned by TMDb or Watchmode. The plugin never invents this from a streaming-app name. |
| Provider logo | Netflix logo | One cached source or manually supplied logo for a Provider tag. |
| Network logo | BBC One logo | One cached source or manually supplied logo for a Network tag. |
| Genre tag | `Genre: Drama` | A broad TMDb category selected in Genres and Keywords Settings. |
| Keyword tag | `Keyword: Time Travel` | A specific TMDb descriptive term selected through the Keywords setting. |
| Collection tag | `Collection: The Hunger Games Collection` | A direct TMDb movie-collection membership that you reviewed and chose to add. |
| Cast member | `Tilda Swinton` | A missing TMDb cast person, added without replacing existing cast or character order. |
| Crew member | `Director: Greta Gerwig` | A missing TMDb crew credit from the jobs you selected. |
| Cast/crew photo | Person primary image | A missing people image saved as shared Jellyfin person metadata. |
| Recommendation | TMDb recommended title | A direct TMDb recommendation for a selected-library movie or series. |
| Similar title | TMDb similar title | A direct TMDb similar-title relationship for a selected-library movie or series. |
| more like this image link | TMDb poster URL | A lightweight stored poster link for a recommendation or similar title. |
| more like this poster | Cached TMDb poster | An optional bounded on-disk poster image for a recommendation or similar title. |
| Production company | `A24` | A TMDb production company added to supported native Jellyfin metadata. |
| Production-company logo | A24 logo | An optional cached TMDb logo for a production company. |
| Production country | `United Kingdom` | A TMDb production country added to supported native Jellyfin metadata. |
| Community rating | `8.2 / 10` | TMDb’s community-average rating, written to Jellyfin’s Community Rating field. |
| Vote count | `12,345 votes` | The number of TMDb users contributing to the community rating. |
| Age rating | `PG-13` | The selected primary country’s certification, written to Jellyfin’s Official Rating field. |
| Country classification | `US: PG-13` | A country-specific certification retained in plugin data for each selected country. |
| Adult-content flag | `Adult: false` | TMDb’s adult-content result; it does not alter Jellyfin parental controls. |
| Original language | `English` | The language in which TMDb reports the title was originally produced. |
| Spoken language | `English, French` | Every spoken language TMDb returns for the title. |
| Translation | `es-US: Spanish title/overview` | A TMDb localized title or overview with its language and region. |

## Current Release

The current catalog release is **1.0.0.6** for Jellyfin **12.4** and **.NET 10**. This compatibility
update preserves the existing dashboard, controls, settings, metadata behavior,
task keys, tag formats, and companion-plugin logo interfaces. The catalog also
retains **1.0.0.5** for Jellyfin **10.11.11**. Existing users keep the same repository
URL and update through Jellyfin's Dashboard.

Selected-library edits and cleanup resolve Jellyfin's virtual-library membership
instead of assuming a physical scan root has the same ID as the selected library.

Validation includes **46 compatibility checks** and an isolated Jellyfin Server
and Web **12.4.0** instance with **Collection Manager 0.1.0.83** and **Home Screen
Manager 0.1.0.70**. Real fixture-library checks covered tag edits, metadata
preservation, backups and restoration, NFO saving enabled and disabled, automatic
collection membership updates after the normal quiet period, shared logos, home
ordering, and restart persistence. **22 Chrome browser checks** passed across
Modern desktop/mobile and Legacy desktop, including all ten tagging Dashboard
tabs and all twelve Collection Manager tabs, without uncaught JavaScript errors.
These tests used synthetic media and separate server data. Live TMDb/Watchmode
lookups, production database migration, large-library performance, and other
client applications were not exercised by those integration checks. Detailed
results are recorded in [Documentation/goal-testing.txt](Documentation/goal-testing.txt).

The preceding **1.0.0.5** update added the following behavior, retained here.
The Genres and Keywords Library
Overview now shows native Jellyfin genres imported from NFO `<genre>` fields
together with prefixed `Genre:` tags, regardless of whether a genre appears in
TMDb's selectable catalog. Native genres are read-only in this plugin so an
overview edit cannot rewrite NFO-managed genre metadata. This release also
fixes administrator-uploaded PNG, JPEG, and SVG logos for mapped unknown
Provider and Network tags and reports the server's actual upload error when a
file is rejected. Earlier core provider/network, genre/keyword, collection,
cast/crew, people-photo, more like this, production, ratings, and language
workflows have been exercised on a real Jellyfin 10.11.11 server. The new native
genre display and unknown-logo upload changes have passed source and package
validation; their live server/browser checks and all recorded results live in
[Documentation/goal-testing.txt](Documentation/goal-testing.txt).

Create a tag backup before a broad scan and keep your usual server backups.

## Install

1. Open **Dashboard → Plugins → Repositories** in Jellyfin.
2. Add this repository manifest URL:

   ```text
   https://raw.githubusercontent.com/mp3li/Media-Tagging-Manager-Jellyfin-Plugin/main/manifest.json
   ```

3. Refresh the catalog, open **Media Tagging Manager Jellyfin Plugin**, and
   install the newest version.
4. Restart Jellyfin if it asks you to.
5. Open **Dashboard → Media Tagging Manager** from the Dashboard sidebar.

### Update an Existing Installation

For **1.0.0.6**, the server must be running **Jellyfin 12.4**. Keep the existing
repository URL; there is no need to remove the plugin or recreate its settings.

1. Open **Dashboard → Plugins** and refresh the plugin catalog if needed.
2. Select **Media Tagging Manager Jellyfin Plugin** and choose **Update** to
   install **1.0.0.6**. Depending on the Dashboard view, select that version from
   the Catalog and choose **Install**.
3. Restart Jellyfin when prompted, then reopen **Dashboard → Media Tagging Manager**.

Jellyfin 10.11.11 servers retain the compatible **1.0.0.5** catalog entry. Updating
the Jellyfin server itself is separate from updating this plugin; keep a full
server/configuration/plugin-data backup before a server upgrade. A plugin tag
backup does not replace a full server backup.

The manifest and release ZIP contain no API keys, server configuration,
backups, logs, cached source data, NFO files, or media.

## Sources and Credentials

| Source | Used for | Credential |
| --- | --- | --- |
| [TMDb](https://www.themoviedb.org/) | Regional availability, title-level TV networks, genres, keywords, direct TMDb collections, cast/crew, people photos, recommendations, similar titles, production data, ratings, certifications, languages, and translations | API **Read Access Token** |
| [Watchmode](https://www.watchmode.com/) | Quota-tracked fallback availability/network lookup when TMDb does not return the requested result | API key |

TMDb is checked first. Watchmode is not used as a second copy of every match;
it is the fallback path for the applicable missing result and respects the
configured 30-day request limit. Availability is region-dependent; choose up
to three availability countries.

More documented, authorized sources may be added in a future iteration after
their matching quality, terms, coverage, and limits are reviewed.

### Get Your Keys

<details>
<summary><strong>Get a TMDb API Read Access Token and Watchmode API Key — usually only takes a few minutes</strong></summary>

<br />

For TMDb, create an application from **Account settings → API**. If the form
asks for application details for a genuinely personal Jellyfin server, these
values are suitable:

| Field | Suggested value |
| --- | --- |
| Application name | `Media Tagging Manager Jellyfin Plugin` |
| Application URL | `https://github.com/mp3li/Media-Tagging-Manager-Jellyfin-Plugin` |
| Description | `A self-hosted Jellyfin plugin for my personal media library. It uses the TMDb API to organize metadata for titles already in my library. Each administrator supplies their own private TMDb API Read Access Token in their Jellyfin plugin settings.` |

Copy the **API Read Access Token**, not TMDb’s older API-key value. Paste it
only into **Dashboard → Media Tagging Manager → Main Settings → API Settings**.

For Watchmode, create an account and obtain a key from its account dashboard.
Enter its request allowance, **Quota Resets On** date, and, if necessary, the
current usage already shown in your Watchmode account. The plugin adds its
future tracked requests to that starting number.

</details>

Never place credentials in GitHub, screenshots, shared settings exports, or
release archives. See [API key setup and rotation](Documentation/API_KEYS.md)
for the full server-administrator guide.

## Data and Safety Model

### Jellyfin Tags

The plugin writes clearly prefixed normal Jellyfin tags:

```text
Provider: Netflix
Network: BBC One
Genre: Drama
Keyword: Time Travel
Collection: The Hunger Games Collection
```

Provider means current viewing availability. Network means actual title-level
television network/distributor metadata returned by a source; the plugin does
not invent a Network tag from an app name. Both may apply to the same title.

Existing Jellyfin tags are never treated as plugin-owned merely because they
use a supported prefix. The plugin records ownership only when it adds a tag
that was previously absent. The provider/network replacement option can remove
only those exact recorded additions; tags imported from NFO files, created by
other tools, or already present before a scan remain untouched even when TMDb
and Watchmode do not return them. Genre, keyword, collection, and unrelated
tags have their own controls and are not silently cleared by that setting.

### Native Jellyfin Metadata

Where Jellyfin has a supported field, the plugin uses Jellyfin’s normal
metadata-update path:

- Cast, crew, and shared people images
- Studios / production companies
- Production countries
- Community Rating
- One Official Rating, chosen through **Primary Jellyfin Classification Country**

If the library itself is configured in Jellyfin to save NFO metadata, Jellyfin
decides whether these ordinary metadata updates are written to NFO files. This
plugin does not write NFO files separately or write into media files.

### Plugin-Owned Supplemental Data

Some TMDb data has no equivalent multi-value Jellyfin field. The plugin keeps
these values in its own server-side data for its dashboard and future compatible
plugins:

- Recommendations and Similar Titles
- Vote counts, all selected-country classifications, and adult flags
- Original language, spoken languages, and available translations
- Latest-operation addition/removal overlays
- Source-logo and optional poster caches

Removing these records does not alter media files. Cleanup buttons say exactly
which category they remove.

### Backups, Undo, and Scoped Access

Backups capture the **complete current tag list** for every item in selected
libraries. Restore intentionally overwrites the current tags on the saved
items, including unrelated tags that existed when the backup was made. Use it
carefully.

Empty library selection means **no libraries**, never every library. All scans,
loads, manual edits, and cleanup actions are restricted to the saved selection.

## How to Use This Plugin

This plugin uses two rows of tabs. The first row is **Main Settings**,
**Network and Provider Settings**, **Genres and Keywords Settings**, and
**Collections Tags Settings**. The second row is **Cast and Crew Settings**,
**More like this Settings**, **Production Companies and Countries Settings**,
**Ratings Settings**, **Spoken Languages and Translations Settings**, and
**Scan**. Tab labels intentionally stay on one line.

### Main Settings Tab

- **Backup Settings** — create, restore, delete, and undo complete tag
  snapshots.
- **Select Libraries** — choose the only libraries the plugin can read or
  change.
- **API Settings** — TMDb/Watchmode credentials, Watchmode cycle limit/reset
  date/current usage, and safe credential saving.
- **Logo Settings** — enable or disable logo use, set a bounded cache limit,
  load all/selected logos, selectively delete logos, or clear the cache.
- **Newly Added Media Settings** — optionally check new supported media after
  ordinary Jellyfin library scans.
- **Scheduled Tasks** — enable a full refresh interval and optionally remove
  stale plugin-created Provider/Network tags.

### Network and Provider Settings Tab

- **Availability Region Settings** — choose up to three countries for current
  streaming availability.
- **Tag Settings** — enable Provider tags, Network tags, or both.
- **TV Network Streaming Apps Settings** — choose whether an API-returned
  network app result becomes the network, the provider, or both.
- **Select Providers / Select Networks** — independent searchable pickers with
  Select All/None, individual saves, logos, and sync actions. Network lists are
  loaded on demand and filtered by saved availability regions.
- **Library Overview** — filter, review, and manually edit Provider and Network
  tags. Its library groups are collapsible.
- **Unknown Providers and Networks** — review prefixed Provider/Network tags in
  selected libraries that the plugin did not create and its enabled sources do
  not recognize. You can inspect matching items, assign an official name, and
  upload one logo without rewriting the existing tags.

Use the sync actions only when you want to remove exact, ownership-recorded
Provider or Network tags outside the saved picker selection. They do not
contact sources and do not remove pre-existing or NFO-created tags.

### Genres and Keywords Settings Tab

- Choose the TMDb genres allowed during future scans.
- Enable or disable TMDb keyword tags.
- Save genre choices independently, sync existing genre tags to the selection,
  or remove keywords created by this plugin.
- Review every native Jellyfin genre imported from NFO files together with all
  prefixed Genre and Keyword tags in the dedicated collapsible **Genres and
  Keywords Library Overview**. Editing there changes only the prefixed tags;
  native Jellyfin genres remain read-only.

### Collections Tags Settings Tab

Scan selected libraries for direct TMDb movie collection membership, review the
matches grouped by library, select the ones you want, and add only those
`Collection:` tags. The plugin does not guess franchises or collections.

### Cast and Crew Settings Tab

Use this tab to preserve and fill people metadata rather than overwrite it.

- Add missing cast with an optional maximum total count.
- Add missing selected-job crew.
- Fill missing cast and crew photos.
- Run a dedicated photo-only scan for people already attached to selected
  media.
- Review current cast, crew, and people photos in a collapsible overview with
  latest-operation colors.
- Remove only cast, crew, or images that the plugin’s private ownership record
  says it created.

People photos are Jellyfin server metadata shared across titles, not one new
copy per title.

### More Like This Settings Tab

Enable TMDb **Recommendations** and/or **Similar Titles** for selected-library
Movies and Series. These are title-to-title TMDb relationships, not
personalized “Because You Watched” results.

Choose whether to store poster links, optional poster files in a bounded cache,
or both. Use **Load** for missing records and **Update** to recheck saved
records. The collapsed per-library review paginates source media items so large
libraries stay responsive.

### Production Companies and Countries Settings Tab

Add missing native Jellyfin Studio and production-country data returned by TMDb
without replacing existing values. Choose production countries independently of
availability regions, optionally cache company logos, use the dedicated load,
review collapsible additions/removals, edit an item’s production data, or remove
only values this plugin recorded as adding.

### Ratings Settings Tab

Enable any combination of:

- TMDb Community Rating
- TMDb Vote Count
- TMDb country-specific Age Ratings and Classifications
- TMDb adult-content flag

**Primary Jellyfin Classification Country** starts blank and lists every
available country. Choosing it sets the one country whose certification is
written to Jellyfin’s native Official Rating field and automatically retains
that country in the saved classification selection.

Use **Load Ratings and Classifications** for this category alone. **Sync with
Only Selected Age Ratings and Classifications** removes plugin-retained country
classifications outside the saved selection; it does not fetch TMDb or remove
unrelated Jellyfin metadata. The overview is collapsed by default, grouped by
library, and has configurable addition/removal colors.

### Spoken Languages and Translations Settings Tab

Save any combination of TMDb original language, spoken languages, and available
translations for selected-library Movies and Series. There is no language
filter: each enabled setting retains every value TMDb returns.

Use the dedicated load action or enable the options for full scans. The
collapsible overview shows original language, spoken languages, and translations
per selected library. Cleanup is deliberately separate: one button removes only
spoken languages and another removes only translations added by this plugin.

### Scan Tab

Create a backup, start a full selected-library scan, watch progress and ETA,
request a stop, or undo the last tag action. **Additions and Removals in the
Last Scan** is a collapsible, editable, per-library review that colors new
values and removals; both colors are configurable.

The **Scan** tab is the last tab on the second row. It repeats Backup Settings
and Scheduled Tasks Settings intentionally so they are available immediately
before a broad scan.

## Documentation

- [API keys and source setup](Documentation/API_KEYS.md)
- [Changelog](Documentation/CHANGELOG.md)
- [Jellyfin 10.11.11 compatibility audit](Documentation/JELLYFIN_10.11.11_COMPATIBILITY_AUDIT.md)
- [Project goals and acceptance tracker](Documentation/project-goals.txt)
- [Testing and validation tracker](Documentation/goal-testing.txt)

## License

This repository is currently distributed under the license in
[LICENSE](LICENSE). Read it before redistributing, modifying, or using the
project outside your own server.
