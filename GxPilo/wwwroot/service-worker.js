self.addEventListener('install', event => {
    self.skipWaiting();
});

self.addEventListener('activate', event => {
    event.waitUntil(self.clients.claim());
});

// In development, always fetch from the network and do not enable offline support.
//self.addEventListener('fetch', () => { });
self.addEventListener('fetch', event => {

    const request = event.request;
    const url = new URL(request.url);

    // Always fetch version.json from the network
    if (url.pathname.endsWith('/version.json')) {
        event.respondWith(
            fetch(request, { cache: 'no-store' })
        );
        return;
    }

// Your existing caching logic goes here

});
// In development, always fetch from the network and do not enable offline support.
// This is because caching would make development more difficult (changes would not
// be reflected on the first load after each change).
self.addEventListener('fetch', () => { })