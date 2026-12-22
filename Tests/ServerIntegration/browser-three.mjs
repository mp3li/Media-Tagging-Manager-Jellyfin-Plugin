// Uses a real Jellyfin Web build and real HTTP data. Only disposable fixture servers are accepted.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const root = path.resolve(process.argv[2] || '');
const base = process.argv[3] || 'http://127.0.0.1:18986';
assert(base.startsWith('http://127.0.0.1:'));
assert(fs.existsSync(path.join(root, 'source-snapshot.json')));
const seed = JSON.parse(fs.readFileSync(path.join(root, 'http-state.json')));
const state = JSON.parse(fs.readFileSync(path.join(root, 'three-plugin-state.json')));
const authorization = `MediaBrowser Client="Three plugin browser", Device="Disposable Chrome", DeviceId="three-plugin-browser", Version="1.0", Token="${seed.token}"`;
const api = async route => {
    const response = await fetch(base + route, { headers: { Authorization: authorization } });
    assert.equal(response.status, 200, route);
    return response.json();
};
assert.equal((await api('/System/Info/Public')).Id, seed.server_id);
const me = await api('/Users/Me');
const playwrightPath = process.env.PLAYWRIGHT_MODULE || path.join(root, 'browser/node_modules/playwright-core/index.mjs');
const { chromium } = await import(pathToFileURL(playwrightPath).href);
const browser = await chromium.launch({ executablePath: process.env.CHROME_EXECUTABLE || '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: true, args: ['--disable-background-networking'] });
const errors = [];
let checks = 0;
function check(condition, label) { assert(condition, label); checks++; console.log('PASS:', label); }
async function context(viewport, layout = 'modern') {
    const value = await browser.newContext({ viewport });
    await value.addInitScript(({ base, seed, me, layout }) => {
        localStorage.setItem('layout', layout);
        localStorage.setItem('jellyfin_credentials', JSON.stringify({ Servers: [{ Id: seed.server_id, Name: 'Disposable three-plugin Jellyfin', ManualAddress: base, LocalAddress: base, AccessToken: seed.token, UserId: me.Id, LastConnectionMode: 2, DateLastAccessed: Date.now() }] }));
    }, { base, seed, me, layout });
    return value;
}
async function homeChecks(page, label) {
    await page.goto(base + '/web/#/home', { waitUntil: 'domcontentloaded' });
    await page.reload({ waitUntil: 'domcontentloaded' });
    await page.waitForFunction(() => !!window.HomeScreenManagerClient, null, { timeout: 45000 });
    if (label !== 'legacy-desktop') {
        await page.locator('header.MuiAppBar-root').first().waitFor({ state: 'visible', timeout: 30000 });
        check(true, label + ': actual Modern AppBar layout is active');
    }
    for (const id of state.row_order) {
        const row = page.locator(`[data-hssm-section-id="${id}"]`).first();
        await row.waitFor({ state: 'visible', timeout: 45000 });
        await page.evaluate(id => document.querySelector(`[data-hssm-section-id="${id}"]`)?.scrollIntoView({ block: 'center' }), id);
        await row.locator('.hssm-client-card').first().waitFor({ state: 'visible', timeout: 30000 });
    }
    const rows = await page.locator('[data-hssm-section-id]').evaluateAll(nodes => nodes.filter(node => node.offsetWidth || node.offsetHeight).map(node => node.dataset.hssmSectionId));
    check(state.row_order.every((id, index) => rows.indexOf(id) >= 0 && (index === 0 || rows.indexOf(id) > rows.indexOf(state.row_order[index - 1]))), label + ': configured rows render in the saved order');
    const manual = await page.locator('[data-hssm-section-id="manager-e2e-manual"] .hssm-client-card').evaluateAll(nodes => nodes.map(node => node.dataset.id));
    check(JSON.stringify(manual) === JSON.stringify(state.definitions[2].ItemIds), label + ': manual movie order is unchanged');
    const collectionCards = await page.locator('[data-hssm-section-id="manager-e2e-collections"] .hssm-client-card').evaluateAll(nodes => nodes.map(node => node.dataset.id));
    check(collectionCards.includes(state.collection_id), label + ': Collection Manager collection appears as a home card');
    const contentCards = await page.locator('[data-hssm-section-id="manager-e2e-content"] .hssm-client-card').evaluateAll(nodes => nodes.map(node => node.dataset.id));
    check(contentCards.includes(state.expected_member), label + ': collection-content row displays the expected tagged movie');
    const logo = page.locator('.hssm-top-row-logo-image').first();
    await logo.waitFor({ state: 'visible', timeout: 30000 });
    await logo.evaluate(image => image.decode());
    check(await logo.evaluate(image => image.naturalWidth === 1000 && image.naturalHeight === 1500), label + ': source logo loads through all three plugins');
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: path.join(root, 'three-plugin-' + label + '.png'), fullPage: true });
}

try {
    const desktop = await context({ width: 1440, height: 1100 });
    const page = await desktop.newPage();
    page.on('pageerror', error => errors.push(error.message));
    await page.goto(base + '/web/#/configurationpage?name=Media%20Tagging%20Manager', { waitUntil: 'domcontentloaded' });
    await page.locator('#mediaTaggingManagerPage').waitFor({ state: 'visible', timeout: 45000 });
    await page.waitForFunction(() => document.querySelector('#mediaTaggingManagerPage #libraryChoices')?.textContent?.includes('Collection fixture movies'));
    for (const tab of ['main', 'scan', 'providers-networks', 'genres', 'collections', 'cast-crew', 'more-like-this', 'production', 'ratings', 'languages']) {
        await page.locator(`#mediaTaggingManagerPage [data-tab="${tab}"]`).click();
        await page.locator(`#mediaTaggingManagerPage [data-panel="${tab}"]`).waitFor({ state: 'visible' });
    }
    check(true, 'all ten unchanged Media Tagging Manager dashboard tabs render');
    await page.screenshot({ path: path.join(root, 'tagging-dashboard.png'), fullPage: true });

    await page.goto(base + '/web/#/configurationpage?name=Collection%20Manager', { waitUntil: 'domcontentloaded' });
    await page.locator('#collectionManagerPage').waitFor({ state: 'visible', timeout: 45000 });
    await page.waitForFunction(() => document.querySelector('#collectionManagerPage #libraryChoices')?.textContent?.includes('Collection fixture movies'));
    for (const tab of ['manual', 'individual', 'combined', 'multi', 'folder', 'overview', 'default-art', 'text-art', 'poster-art', 'logo-art', 'gradient-art', 'main']) {
        await page.locator(`#collectionManagerPage [data-tab="${tab}"]`).first().click();
        await page.locator(`#collectionManagerPage [data-panel="${tab}"]`).waitFor({ state: 'visible' });
    }
    check(true, 'all twelve Collection Manager dashboard tabs render alongside tagging');

    await page.goto(base + '/web/#/configurationpage?name=Home%20Screen%20Manager', { waitUntil: 'domcontentloaded' });
    await page.locator('#homeScreenSectionsManagerPage').waitFor({ state: 'visible', timeout: 45000 });
    await page.waitForFunction(() => typeof window.HSSMEnsureJavaScriptInjectorLoader === 'function');
    await page.evaluate(() => window.HSSMEnsureJavaScriptInjectorLoader());
    check(true, 'Home Screen dashboard registers its normal JavaScript Injector loader');
    await homeChecks(page, 'desktop');

    // Open the collection using the real rendered home-card link and check native contents.
    const card = page.locator('[data-hssm-section-id="manager-e2e-collections"] .hssm-client-card').first();
    const href = await card.locator('a[href]').first().getAttribute('href');
    assert(href);
    await page.goto(new URL(href, base + '/web/').href, { waitUntil: 'domcontentloaded' });
    await page.waitForFunction(name => document.body.textContent.includes(name), 'Three-plugin Disney collection', { timeout: 30000 });
    await page.waitForFunction(name => document.body.textContent.includes(name), Object.keys(seed.movie_ids).find(name => seed.movie_ids[name] === state.expected_member), { timeout: 30000 });
    check(true, 'home collection link opens native Jellyfin collection with the tagged member');
    const mobile = await context({ width: 390, height: 844 });
    const mobilePage = await mobile.newPage();
    mobilePage.on('pageerror', error => errors.push(error.message));
    await homeChecks(mobilePage, 'mobile');
    const legacy = await context({ width: 1440, height: 1100 }, 'desktop-legacy');
    const legacyPage = await legacy.newPage();
    legacyPage.on('pageerror', error => errors.push(error.message));
    await homeChecks(legacyPage, 'legacy-desktop');
    check(errors.length === 0, 'no uncaught JavaScript errors in the three-plugin browser workflow');
    console.log(`${checks} real-browser integration checks passed.`);
} catch (error) {
    for (const [index, value] of browser.contexts().flatMap(c => c.pages()).entries()) {
        await value.screenshot({ path: path.join(root, 'three-plugin-failure-' + index + '.png'), fullPage: true }).catch(() => {});
    }
    console.error('Browser errors:', errors);
    throw error;
} finally {
    await browser.close();
}
