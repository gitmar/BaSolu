window.checkAppVersion = async function () {
    console.log("1. Starting version check");
    const AppVersionKey = "AppVersion";
    const dbVersionKey = "SchemaVersion";
/*
(async () => {
  const AppVersionKey = "AppVersion";
    const dbVersionKey = "SchemaVersion";
    */
    // Replace with your actual database names.
    const databaseNames = ["MyAppDb"];

    // Clear only app-owned data. Use a prefix that doesn't include version keys
    // or data you want to preserve.
    const appStoragePrefix = "gxpilo:data:";
    // Only include caches that are safe to delete. Don't include the PWA shell cache.
    const appCachePrefix = "gxpilo-runtime-";

    function deleteDatabase(name) {
    return new Promise((resolve, reject) => {
      const request = indexedDB.deleteDatabase(name);
      request.onsuccess = () => resolve();
      request.onerror = () => reject(request.error);
      request.onblocked = () =>
    reject(new Error(`Database "${name}" is open in another tab.`));
    });
  }

    async function clearAppData() {
    for (const storage of [localStorage, sessionStorage]) {
      const keys = [];
    for (let i = 0; i < storage.length; i++) {
        const key = storage.key(i);
    if (key?.startsWith(appStoragePrefix)) keys.push(key);
      }
      keys.forEach(key => storage.removeItem(key));
    }

    if ("caches" in window) {
      const names = await caches.keys();
    await Promise.all(
    names
          .filter(name => name.startsWith(appCachePrefix))
          .map(name => caches.delete(name))
    );
    }
    }
    function startBlazor() {
        console.log("5. Starting Blazor WebAssembly");
    const script = document.createElement("script");
    script.src = "_framework/blazor.webassembly.js";
    document.body.appendChild(script);
  }

    try {
        console.log("2. Fetching version.json");
    const url = new URL("version.json", document.baseURI);
    url.searchParams.set("_", Date.now()); // Extra protection against stale intermediaries

    const response = await fetch(url, {
        cache: "no-store",
    credentials: "same-origin"
    });
    if (!response.ok) throw new Error("Could not fetch version.json.");

        const versions = await response.json();


        console.log("Received version.json:", versions);
        console.log("AppVersion:", versions.AppVersion, typeof versions.AppVersion);
        console.log("SchemaVersion:", versions.SchemaVersion, typeof versions.SchemaVersion);

        if (typeof versions.AppVersion !== "string" ||
            typeof versions.SchemaVersion !== "number") {
            throw new Error("Invalid version.json format.");
        }

        if (localStorage.getItem(AppVersionKey) !== versions.AppVersion) {
            await clearAppData();
            localStorage.setItem(AppVersionKey, versions.AppVersion);
        }

        if (localStorage.getItem(dbVersionKey) !== String(versions.SchemaVersion)) {
            for (const name of databaseNames) {
                await deleteDatabase(name);
            }

            localStorage.setItem(dbVersionKey, String(versions.SchemaVersion));
        }

    startBlazor();
  } catch (error) {
        console.error("Version check or cleanup failed:", error);
        console.error("Error name:", error.name);
        console.error("Error message:", error.message);
    document.body.textContent =
    "The app couldn't check or update its data. Close other app tabs, then reload.";
  }
};