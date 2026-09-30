const CACHE_NAME = 'hub-mes-cache-v1';

self.addEventListener('install', (event) => {
    self.skipWaiting();
});

self.addEventListener('activate', (event) => {
    event.waitUntil(clients.claim());
});

self.addEventListener('fetch', (event) => {
    // Passa tutto al network, è solo per abilitare l'installabilità PWA
    event.respondWith(fetch(event.request));
});
