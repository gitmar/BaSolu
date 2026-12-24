window.checkAndClearGxPiloCache = async function () {
    try {
        console.log("Checking GxPilo versions...");

        const appVersionKey = "appVersion";
        const schemaVersionKey = "schemaVersion";
        const databaseNames = ["MyAppDb"];            // PouchDB names, without the _pouch_ prefix
        const preserveKeyPrefixes = ["oidc."];        // auth tokens, kept unless forceLogout
        const wipeDatabasesOnAppChange = false;       // see warning below

        // ---------- helpers ----------
        const unregisterServiceWorkers = async () => {
            if (!("serviceWorker" in navigator)) return;
            const regs = await navigator.serviceWorker.getRegistrations();
            await Promise.all(regs.map(r => r.unregister()));
        };

        const deleteAllCaches = async () => {
            if (!("caches" in window)) return;
            const names = await caches.keys();
            await Promise.all(names.map(n => caches.delete(n)));
        };

        const wipeWebStorage = (keepPrefixes) => {
            for (const storage of [localStorage, sessionStorage]) {
                const keys = [];
                for (let i = 0; i < storage.length; i++) keys.push(storage.key(i));
                keys
                    .filter(k => k !== appVersionKey && k !== schemaVersionKey)
                    .filter(k => !keepPrefixes.some(p => k.startsWith(p)))
                    .forEach(k => storage.removeItem(k));
            }
        };

        const deleteDatabase = (name) => new Promise(resolve => {
            const timer = setTimeout(() => {
                console.warn(`Timed out deleting "${name}" (connection still open).`);
                resolve(false);
            }, 5000);
            const req = indexedDB.deleteDatabase(name);
            req.onsuccess = () => { clearTimeout(timer); resolve(true); };
            req.onerror = () => { clearTimeout(timer); console.error(req.error); resolve(false); };
            req.onblocked = () => console.warn(`Delete of "${name}" blocked, waiting for connections to close...`);
        });

        const deleteIndexedDbs = async () => {
            const targets = new Set();
            const all = indexedDB.databases ? await indexedDB.databases() : [];
            for (const n of databaseNames) {
                targets.add(n);
                targets.add(`_pouch_${n}`);
                all.forEach(db => {
                    if (db.name === n || db.name.startsWith(`_pouch_${n}`)) targets.add(db.name);
                });
            }
            const results = await Promise.all([...targets].map(deleteDatabase));
            if (results.includes(false)) throw new Error("Some IndexedDB databases could not be deleted.");
        };

        const clearViaServerHeader = async (wipeEverything) => {
            try {
                const file = wipeEverything ? "clear-all.txt" : "clear-cache.txt";
                const res = await fetch(new URL(file, document.baseURI), {
                    cache: "no-store",
                    credentials: "include"
                });
                return res.ok;
            } catch (e) {
                console.warn("Clear-Site-Data request failed:", e);
                return false;
            }
        };

        // ---------- 1. published versions ----------
        const url = new URL("version.json", document.baseURI);
        url.searchParams.set("_", Date.now());
        const response = await fetch(url, { cache: "no-store", credentials: "same-origin" });
        if (!response.ok) throw new Error("Unable to retrieve version.json.");

        const versions = await response.json();
        if (typeof versions.appVersion !== "string" ||
            !Number.isInteger(versions.schemaVersion)) {
            throw new Error("Invalid version.json format.");
        }

        const forceLogout = versions.forceLogout === true;
        const clearApplicationData = versions.clearApplicationData === true;
        const currentAppVersion = versions.appVersion;
        const currentSchemaVersion = String(versions.schemaVersion);

        // ---------- 2. compare ----------
        const appChanged = localStorage.getItem(appVersionKey) !== currentAppVersion;
        const schemaChanged = localStorage.getItem(schemaVersionKey) !== currentSchemaVersion;

        if (!appChanged && !schemaChanged && !clearApplicationData) {
            return {
                success: true, changed: false, appChanged: false, schemaChanged: false,
                forceLogout: false, clearApplicationData: false,
                appVersion: currentAppVersion, schemaVersion: currentSchemaVersion,
                message: "GxPilo is already up to date."
            };
        }

        // ---------- 3. clear ----------
        const wipeEverything = schemaChanged || clearApplicationData || forceLogout;

        // a) Browser-level wipe via the header (Chrome/Edge full, Firefox partial, Safari none)
        await clearViaServerHeader(wipeEverything);

        // b) JS sweep as fallback and for browsers that ignore the header
        await unregisterServiceWorkers();
        await deleteAllCaches();
        wipeWebStorage(forceLogout ? [] : preserveKeyPrefixes);

        if (schemaChanged || clearApplicationData || wipeDatabasesOnAppChange) {
            await deleteIndexedDbs();
        }

        // ---------- 4. save versions AFTER the header has run ----------
        localStorage.setItem(appVersionKey, currentAppVersion);
        localStorage.setItem(schemaVersionKey, currentSchemaVersion);
        if (localStorage.getItem(appVersionKey) !== currentAppVersion) {
            // storage was wiped after we wrote: write again to avoid a reload loop
            localStorage.setItem(appVersionKey, currentAppVersion);
            localStorage.setItem(schemaVersionKey, currentSchemaVersion);
        }

        return {
            success: true, changed: true, appChanged, schemaChanged,
            forceLogout, clearApplicationData,
            appVersion: currentAppVersion, schemaVersion: currentSchemaVersion,
            reloadRequired: true,
            message: "GxPilo data cleared. Reload required."
        };
    }
    catch (error) {
        console.error("GxPilo version verification failed:", error);
        return { success: false, changed: false, message: error.message };
    }
};