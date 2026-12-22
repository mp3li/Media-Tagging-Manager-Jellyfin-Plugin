"""Three-plugin checks on disposable fixtures only.

Seed a new loopback Jellyfin server using Collection Manager's
Tests/ServerIntegration/check-server.py initial with all three plugins installed.
Then run this script's configure, mutate, verify and restart phases in order.
The source-snapshot marker and matching temporary server identity are required.
No real metadata-provider credentials are read or used.
"""
import argparse
import hashlib
import json
import time
import shutil
import xml.etree.ElementTree as ET
from pathlib import Path
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('phase', choices=['configure', 'mutate', 'verify', 'restart', 'nfo', 'top-row'])
parser.add_argument('--runtime-root', type=Path, required=True)
parser.add_argument('--base-url', default='http://127.0.0.1:18986')
args = parser.parse_args()
ROOT = args.runtime_root.resolve()
BASE = args.base_url.rstrip('/')
assert BASE.startswith('http://127.0.0.1:')
assert (ROOT / 'source-snapshot.json').is_file(), 'Disposable source-snapshot marker required'
seed = json.loads((ROOT / 'http-state.json').read_text())
assert seed['finished'], 'Complete synthetic-library setup first'
STATE = ROOT / 'three-plugin-state.json'
AUTH = 'MediaBrowser Client="Three-plugin regression", Device="Disposable", DeviceId="three-plugin-check", Version="1.0", Token="' + seed['token'] + '"'
checks = 0

def check(condition, label):
    global checks
    assert condition, label
    checks += 1
    print('PASS:', label, flush=True)

def request(route, method='GET', body=None, headers=None):
    h = {'Authorization': AUTH, **(headers or {})}
    if isinstance(body, (dict, list)):
        body = json.dumps(body).encode()
        h['Content-Type'] = 'application/json'
    try:
        with urlopen(Request(BASE + route, data=body, method=method, headers=h), timeout=40) as r:
            return r.status, r.read()
    except HTTPError as e:
        return e.code, e.read()

def api(route, method='GET', body=None):
    status, raw = request(route, method, body)
    assert status in [200, 202, 204], (route, status, raw[:500])
    return json.loads(raw) if raw else None

def mtm(route, method='GET', body=None):
    return api('/MediaTaggingManager/' + route, method, body)

def cm(route, method='GET', body=None):
    return api('/CollectionManager/' + route, method, body)

def home(route, method='GET', body=None):
    return api('/HomeScreenSectionsManager/' + route, method, body)

def members(collection):
    return sorted(i['Id'] for i in cm('collection-overview/collection?' + urlencode({'collectionId': collection, 'pageSize': 50}))['Items'])

def item(item_id):
    return api('/Users/' + api('/Users/Me')['Id'] + '/Items/' + item_id)

def tag(item_id, providers=None, networks=None, genres=None, keywords=None, collections=None):
    mtm('items/' + item_id, 'PUT', {'Providers': providers or [], 'Networks': networks or [], 'Genres': genres or [], 'Keywords': keywords or [], 'Collections': collections or []})

def save_state(state):
    STATE.write_text(json.dumps(state, indent=2))
    STATE.chmod(0o600)

def configure_top_row(definition):
    top = home('top-row-settings')
    section = {**definition, 'Id': 'top-row', 'SourceIds': [], 'ArtShape': 'wide', 'DisplayLogosOnly': True, 'ShowText': False}
    top.update({'EnableTopRow': True, 'TopRowAlwaysShow': True, 'TopRowPageIds': ['home'], 'TopRowSection': section,
                'TopRows': [{'Id': 'main-top-row', 'Name': 'Main Top Row', 'IsMain': True, 'EnableTopRow': True, 'Section': section}]})
    home('top-row-settings', 'POST', top)
    check(home('client-settings')['TopRows'][0]['EnableTopRow'], 'normal per-row top navigation settings enable the collection logo row')

check(api('/System/Info/Public')['Id'] == seed['server_id'], 'matching disposable test server identity')
versions = {'c7b639bd55c54694aa8e32c816048da8': '1.0.0.6', '5e9d033a41dd4c93b53faa94f8e2f7e9': '0.1.0.83', '7948ef78238c4a8bbe2b3ab473e50a1b': '0.1.0.70'}
plugins = {p['Id'].replace('-', ''): p for p in api('/Plugins')}
check(all(plugins[k]['Version'] == v and plugins[k]['Status'] == 'Active' for k, v in versions.items()), 'all three updated plugins are Active together')
library = seed['library_id']
ids = seed['movie_ids']

if args.phase == 'top-row':
    state = json.loads(STATE.read_text())
    configure_top_row(state['definitions'][0])

elif args.phase == 'nfo':
    location = ROOT / 'media/nfo-enabled'
    folder = location / 'Fixture D (2020)'
    folder.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(ROOT / 'media/Fixture A (2020).mkv', folder / 'Fixture D (2020).mkv')
    nfo = folder / 'movie.nfo'
    nfo.write_text('<movie><title>Fixture D</title><year>2020</year><genre>Preserved Native Genre</genre><tag>Provider: External</tag><director>Fixture Director</director></movie>')
    api('/Library/VirtualFolders?' + urlencode({'name': 'NFO enabled fixture', 'collectionType': 'movies', 'paths': str(location), 'refreshLibrary': 'false'}), 'POST', {'LibraryOptions': {'EnableRealtimeMonitor': False, 'EnableInternetProviders': False, 'MetadataSavers': ['Nfo'], 'TypeOptions': [{'Type': 'Movie', 'MetadataFetchers': [], 'ImageFetchers': []}]}})
    nfo_library = next(value['ItemId'] for value in api('/Library/VirtualFolders') if value['Name'] == 'NFO enabled fixture')
    api('/Library/Refresh', 'POST', b'')
    deadline = time.monotonic() + 60
    while True:
        movies = api('/Items?' + urlencode({'ParentId': nfo_library, 'Recursive': 'true', 'IncludeItemTypes': 'Movie', 'Fields': 'Tags,Genres'}))['Items']
        tasks = api('/ScheduledTasks')
        if movies and movies[0].get('Tags') and not any(t['State'] in ['Running', 'Cancelling'] and t['Key'] in ['RefreshLibrary', 'RefreshMediaLibrary'] for t in tasks):
            break
        assert time.monotonic() < deadline, 'NFO-enabled fixture scan did not finish'
        time.sleep(0.5)
    movie_id = movies[0]['Id']
    old = mtm('settings')['Configuration']
    try:
        mtm('settings/main', 'POST', {**old, 'LibraryIds': [nfo_library], 'UpdateApiSettings': False})
        tag(movie_id, ['Disney+'])
        document = ET.parse(nfo)
        check({'Provider: External', 'Provider: Disney+'}.issubset({value.text for value in document.findall('tag')}), 'enabled native NFO saver writes enriched tags and retains external tags')
        check(document.findtext('genre') == 'Preserved Native Genre' and document.findtext('director') == 'Fixture Director', 'native genre and director survive tag NFO save')
        mtm('production/items/' + movie_id, 'PUT', {'Companies': ['Fixture Studio'], 'Countries': ['United Kingdom']})
        document = ET.parse(nfo)
        check(document.findtext('studio') == 'Fixture Studio' and document.findtext('country') == 'United Kingdom', 'production metadata saves through native NFO policy')
        check(item(movie_id)['Genres'] == ['Preserved Native Genre'], 'production editing preserves native genre metadata')
        mtm('settings/main', 'POST', {**old, 'LibraryIds': [], 'UpdateApiSettings': False})
        check(mtm('items') == [], 'empty selected-library overview exposes no fixture media')
        saved_tags = item(movie_id)['Tags']
        saved_nfo = nfo.read_bytes()
        status, _ = request('/MediaTaggingManager/items/' + movie_id, 'PUT', {'Providers': ['Disallowed']})
        check(status >= 400 and item(movie_id)['Tags'] == saved_tags and nfo.read_bytes() == saved_nfo, 'unselected-library edit is rejected without database or NFO changes')
    finally:
        mtm('settings/main', 'POST', {**old, 'UpdateApiSettings': False})

elif args.phase == 'configure':
    assert not STATE.exists(), 'Use later phases after configuration'
    cm('settings/main', 'POST', {'LibraryIds': [library], 'AutomaticallyAddNewMediaToApplicableCollections': True})
    mtm('settings/main', 'POST', {'LibraryIds': [library], 'EnableLogoCaching': True, 'LogoCacheLimitMegabytes': 10, 'EnableNewMediaChecks': False, 'ReplaceManagedTags': True, 'EnableAutomaticRefresh': False, 'RefreshIntervalHours': 168, 'UpdateApiSettings': False})
    mtm('settings/genres-keywords', 'POST', {'TagGenres': True, 'TagKeywords': True, 'SelectedGenreNames': ['Fixture Genre'], 'UpdateGenreSelection': True})
    before = {key: item(value)['Tags'] for key, value in ids.items()}
    nfo_hashes = {str(p.relative_to(ROOT)): hashlib.sha256(p.read_bytes()).hexdigest() for p in (ROOT / 'media/library').rglob('*.nfo')}
    backup = mtm('backups', 'POST', {'Label': 'Three-plugin pre-edit fixture'})
    tag(ids['Fixture C'], ['Disney+'], ['Fixture Network'], ['Fixture Genre'], ['Fixture Keyword'], ['Fixture Collection'])
    edited = item(ids['Fixture C'])
    check(all(value in edited['Tags'] for value in ['Provider: Disney+', 'Network: Fixture Network', 'Genre: Fixture Genre', 'Keyword: Fixture Keyword', 'Collection: Fixture Collection']), 'manual enrichment writes all five shared tag formats to real Jellyfin metadata')
    check('Provider: Other' in edited['Tags'] and edited['Genres'] == ['Drama'], 'pre-existing provider tags and native NFO genres survive enrichment')
    mtm('backups/' + backup['Id'] + '/restore', 'POST', b'')
    check(all(item(value)['Tags'] == before[key] for key, value in ids.items()), 'tag backup restores all three original movie tag lists')
    check(all(hashlib.sha256((ROOT / name).read_bytes()).hexdigest() == value for name, value in nfo_hashes.items()), 'NFO saving disabled leaves original NFO files byte-identical')

    tag(ids['Fixture A'], ['Disney+'])
    previous_catalog = cm('metadata-catalog/last-available-scan').get('LastCompletedUtc')
    cm('metadata-catalog/scan', 'POST', b'')
    deadline = time.monotonic() + 60
    while cm('metadata-catalog/last-available-scan').get('LastCompletedUtc') == previous_catalog:
        assert time.monotonic() < deadline, 'Metadata catalog refresh did not finish'
        time.sleep(0.25)
    draft = {'SourceLibraryId': library, 'MetadataType': 'Providers', 'MetadataValue': 'Disney+', 'CollectionTitle': 'Three-plugin Disney collection'}
    check(cm('individual-collection-drafts/preview', 'POST', draft)['MatchingItems'] == 1, 'Collection Manager sees newly enriched provider metadata')
    collection = cm('individual-collection-drafts/create', 'POST', draft)['CollectionId']
    check(members(collection) == [ids['Fixture A']], 'metadata-driven collection contains the exact tagged movie')
    image = (ROOT / 'fixture.png').read_bytes()
    boundary = 'three-plugin-fixture-logo'
    body = ('--' + boundary + '\r\nContent-Disposition: form-data; name="logo"; filename="fixture.png"\r\nContent-Type: image/png\r\n\r\n').encode() + image + ('\r\n--' + boundary + '--\r\n').encode()
    status, _ = request('/MediaTaggingManager/unknown-tags/provider/Disney%20Plus/logo', 'POST', body, {'Content-Type': 'multipart/form-data; boundary=' + boundary})
    check(status == 204, 'tagger accepts the valid fixture logo')
    cm('art/logo-selections', 'POST', {'CollectionId': collection, 'LogoKind': 'Provider', 'LogoName': 'Disney+'})
    status, actual = request('/HomeScreenSectionsManager/top-row-logo/' + collection)
    check(status == 200 and actual == image, 'logo flows from tagger cache through Collection Manager selection into Home Screen Manager')

    definitions = [
        {'Id': 'manager-e2e-collections', 'Name': 'Three-plugin collections', 'Type': 'multiple-collections-in-a-row', 'ItemIds': [collection], 'SourceIds': ['collection|' + collection]},
        {'Id': 'manager-e2e-content', 'Name': 'Three-plugin movies', 'Type': 'individual-collection-content', 'ItemIds': [ids['Fixture A']], 'SourceIds': ['collection|' + collection]},
        {'Id': 'manager-e2e-manual', 'Name': 'Three-plugin manual order', 'Type': 'manual-content', 'ItemIds': [ids['Fixture C'], ids['Fixture B'], ids['Fixture A']], 'SourceIds': []},
    ]
    for definition in definitions:
        definition.update({'PageId': 'home', 'ContentOrder': 'manual', 'ArtSize': 'small', 'ArtType': 'primary', 'ArtShape': 'poster', 'ShowText': True, 'ShowSectionName': True, 'IsVisible': True})
    order = [d['Id'] for d in definitions]
    home('section-settings', 'POST', {'Sections': definitions, 'SectionOrder': order})
    for definition in definitions:
        home('sections/' + definition['Id'] + '/apply', 'POST', definition)
    settings = home('client-settings')
    check([s['Id'] for s in settings['Sections']] == order and settings['SectionOrder'] == order, 'three applied home sections retain exact configured row order')
    check(next(s for s in settings['Sections'] if s['Id'] == 'manager-e2e-manual')['ItemIds'] == definitions[2]['ItemIds'], 'manual item ordering survives save and apply')
    configure_top_row(definitions[0])
    check(collection in home('client-settings')['TopRowLogoCollectionIds'], 'home browser settings expose the Collection Manager logo selection')
    save_state({'collection_id': collection, 'backup_id': backup['Id'], 'row_order': order, 'definitions': definitions, 'nfo_hashes': nfo_hashes, 'expected_member': ids['Fixture A']})

elif args.phase == 'mutate':
    state = json.loads(STATE.read_text())
    cm('settings/main', 'POST', {'LibraryIds': [library], 'AutomaticallyAddNewMediaToApplicableCollections': True})
    check(cm('settings/main')['Configuration']['AutomaticallyAddNewMediaToApplicableCollections'], 'normal opt-in automatic collection updating is enabled')
    # Establish a repeatable starting state using only plugin-owned tags.
    tag(ids['Fixture A'], ['Disney+'])
    tag(ids['Fixture B'])
    tag(ids['Fixture A'])
    tag(ids['Fixture B'], ['Disney+'])
    check('Provider: Disney+' not in item(ids['Fixture A'])['Tags'] and 'Provider: Disney+' in item(ids['Fixture B'])['Tags'], 'tagger removes only its owned tag and adds it to the second movie')
    check('Provider: Example' in item(ids['Fixture A'])['Tags'] and 'Provider: Example' in item(ids['Fixture B'])['Tags'], 'both external provider tags remain intact')
    state.update({'expected_member': ids['Fixture B'], 'mutated_at': time.time()})
    save_state(state)
    print('Automatic collection reconciliation is allowed its normal three-minute quiet period.', flush=True)

else:
    state = json.loads(STATE.read_text())
    expected = [state['expected_member']]
    deadline = time.monotonic() + (240 if args.phase == 'verify' else 10)
    report_at = 0
    while members(state['collection_id']) != expected:
        assert time.monotonic() < deadline, 'Automatic reconciliation failed to produce the expected membership'
        if time.monotonic() >= report_at:
            print('Waiting for the normal collection metadata quiet period...', flush=True)
            report_at = time.monotonic() + 25
        time.sleep(1)
    check(True, 'automatic collection reconciliation adds/removes the correct movies after tag changes')
    settings = home('client-settings')
    check(settings['SectionOrder'] == state['row_order'], 'home row order remains unchanged')
    check(next(s for s in settings['Sections'] if s['Id'] == 'manager-e2e-manual')['ItemIds'] == state['definitions'][2]['ItemIds'], 'saved manual item order remains unchanged')
    status, image = request('/HomeScreenSectionsManager/top-row-logo/' + state['collection_id'])
    check(status == 200 and image == (ROOT / 'fixture.png').read_bytes(), 'three-plugin logo bridge continues to return exact source bytes')
    check(all(hashlib.sha256((ROOT / name).read_bytes()).hexdigest() == value for name, value in state['nfo_hashes'].items()), 'cross-plugin updates preserve NFO files when saving is disabled')
    check(any(b['Id'] == state['backup_id'] for b in mtm('backups')), 'tag backup remains available')
    if args.phase == 'verify':
        # Apply refreshed content using the existing dashboard API; ordinary content sections persist a chosen item list.
        definition = state['definitions'][1]
        definition['ItemIds'] = expected
        home('sections/' + definition['Id'] + '/apply', 'POST', definition)
        state['definitions'][1] = definition
        save_state(state)
        check(next(s for s in home('client-settings')['Sections'] if s['Id'] == definition['Id'])['ItemIds'] == expected, 'normal section reapply displays the updated collection content')
    else:
        check(next(s for s in settings['Sections'] if s['Id'] == 'manager-e2e-content')['ItemIds'] == expected, 'applied collection-content row survives server restart')

print(f'{checks} three-plugin checks passed ({args.phase}).', flush=True)
