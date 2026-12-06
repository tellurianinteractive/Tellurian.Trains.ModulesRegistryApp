// Shows our own page (offline.html, in the visitor's language) instead of Azure's pages when the server can't be reached:
// while the app restarts after a deploy, during an outage, or without a connection. An App Service on the B1 plan can't have
// its own error pages (that takes Premium), so the browser does it, for everyone who has visited the site before.
// Only page loads are handled; everything else goes to the network untouched, and nothing but offline.html is cached.
'use strict';

const cacheName = 'offline-v1';
const offlineUrl = '/offline.html';

self.addEventListener('install', event => {
    event.waitUntil(caches.open(cacheName).then(cache => cache.add(new Request(offlineUrl, { cache: 'reload' }))).then(() => self.skipWaiting()));
});

self.addEventListener('activate', event => {
    event.waitUntil(caches.keys()
        .then(names => Promise.all(names.filter(name => name !== cacheName).map(name => caches.delete(name))))
        .then(() => self.clients.claim()));
});

self.addEventListener('fetch', event => {
    const request = event.request;
    const isEnhanced = (request.headers.get('accept') || '').includes('blazor-enhanced-nav=on');
    if (request.mode !== 'navigate' && !isEnhanced) return;
    event.respondWith(pageOrOffline(request, isEnhanced));
});

/** The server's answer, unless the server didn't answer as the app. */
async function pageOrOffline(request, isEnhanced) {
    try {
        const response = await fetch(request);
        if (!isUnavailable(response)) return response;
    } catch {
        // No answer at all: the server or the connection is down.
    }
    return offlineResponse(request, isEnhanced);
}

/**
 * 502, 503 and 504 come from Azure's front end when the app doesn't answer. While the app starts, Linux App Service may
 * also answer 200 with its own welcome page: the app's own pages always have the security headers, Azure's don't.
 * Redirects (status 0 for a page load) and the app's other answers, also its error page, are passed on.
 */
function isUnavailable(response) {
    if (response.status >= 502 && response.status <= 504) return true;
    return response.status === 200
        && (response.headers.get('content-type') || '').startsWith('text/html')
        && !response.headers.has('cross-origin-embedder-policy');
}

/**
 * For a page load: offline.html at the address asked for. For Blazor's enhanced navigation (fetch, not a page load): a 200
 * without the header 'blazor-enhanced-nav: allow' makes Blazor load the page in full, which then gets offline.html with
 * its script; an enhanced form post can't be loaded again, so it gets offline.html as a 503 that Blazor shows as it is.
 */
async function offlineResponse(request, isEnhanced) {
    const cached = await caches.match(offlineUrl);
    const body = cached ? await cached.text() : '<!DOCTYPE html><title>Module Registry</title><p>The site is temporarily unavailable. Try again in a few minutes.</p>';
    const status = isEnhanced && request.method === 'GET' ? 200 : 503;
    return new Response(body, { status: status, headers: { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' } });
}