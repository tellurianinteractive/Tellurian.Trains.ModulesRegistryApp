// Registers the service worker that shows our own page when the server can't be reached (service-worker.js, offline.html).
// Its address must stay /service-worker.js, without a fingerprint: browsers find a new version at the same address, and
// a service worker only handles pages under the folder it is served from.
(function () {
    if (!('serviceWorker' in navigator)) return;
    window.addEventListener('load', function () {
        navigator.serviceWorker.register('/service-worker.js').catch(function (error) {
            console.warn('The service worker could not be registered.', error);
        });
    });
})();