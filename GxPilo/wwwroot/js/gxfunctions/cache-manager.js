window.checkAndClearGxPiloCache = async function () {

    try {

        console.log("Checking GxPilo versions...");

        // Configuration
        const appVersionKey = "appVersion";
        const schemaVersionKey = "schemaVersion";

        const databaseNames = ["MyAppDb"];
        const storagePrefix = "gxpilo:data:";
        const cachePrefix = "gxpilo-runtime-";


        // 1. Retrieve published application versions
        const url = new URL("version.json", document.baseURI);
        url.searchParams.set("_", Date.now());

        const response = await fetch(url, {
            cache: "no-store",
            credentials: "same-origin"
        });

        if (!response.ok) {
            throw new Error("Unable to retrieve version.json.");
        }

        const versions = await response.json();

        // 2. Validate published version information
        if (
            typeof versions.appVersion !== "string" ||
            typeof versions.schemaVersion !== "number" ||
            !Number.isInteger(versions.schemaVersion)
        ) {
            throw new Error("Invalid version.json format.");
        }

        // Optional update instructions
        const forceLogout = versions.forceLogout === true;
        const clearApplicationData = versions.clearApplicationData === true;

        const currentAppVersion = versions.appVersion;
        const currentSchemaVersion = String(versions.schemaVersion);
        
        console.log("Published versions:", versions);


        // 3. Read previously verified versions
        const previousAppVersion =
            localStorage.getItem(appVersionKey);

        const previousSchemaVersion =
            localStorage.getItem(schemaVersionKey);


        // 4. Compare versions
        const appChanged =
            previousAppVersion !== currentAppVersion;

        const schemaChanged =
            previousSchemaVersion !== currentSchemaVersion;

        console.log("Application version:", {
            previous: previousAppVersion,
            current: currentAppVersion,
            changed: appChanged
        });

        console.log("Database schema version:", {
            previous: previousSchemaVersion,
            current: currentSchemaVersion,
            changed: schemaChanged
        });


        // 5. Determine whether an update is required
        const updateDetected = appChanged || schemaChanged;

        if (!updateDetected) {

            return {
                success: true,
                changed: false,
                appChanged: false,
                schemaChanged: false,
                forceLogout: false,
                clearApplicationData: false,
                appVersion: currentAppVersion,
                schemaVersion: currentSchemaVersion,
                message: "GxPilo is already up to date."
            };
        }


        // 6. Clear application-specific storage and caches
        if (appChanged || clearApplicationData) {

            console.log("Clearing GxPilo application data...");

            // Clear application-specific localStorage/sessionStorage
            for (const storage of [localStorage, sessionStorage]) {

                const keys = [];

                for (let i = 0; i < storage.length; i++) {

                    const key = storage.key(i);

                    if (key?.startsWith(storagePrefix)) {
                        keys.push(key);
                    }
                }

                keys.forEach(key => storage.removeItem(key));
            }

            // Clear only GxPilo runtime caches
            if ("caches" in window) {

                const cacheNames = await caches.keys();

                await Promise.all(
                    cacheNames
                        .filter(name => name.startsWith(cachePrefix))
                        .map(name => caches.delete(name))
                );
            }
        }


        // 7. Delete IndexedDB if schema version changed
        if (schemaChanged) {

            console.log("Database schema changed. Deleting IndexedDB...");

            for (const name of databaseNames) {

                await new Promise((resolve, reject) => {

                    const request = indexedDB.deleteDatabase(name);

                    request.onsuccess = () => resolve();

                    request.onerror = () =>
                        reject(request.error);

                    request.onblocked = () =>
                        reject(new Error(
                            `Database "${name}" is still open in another tab.`
                        ));
                });
            }
        }


        // 8. Save verified versions
        localStorage.setItem(appVersionKey, currentAppVersion);

        localStorage.setItem(
            schemaVersionKey,
            currentSchemaVersion
        );

        console.log("Verified versions saved:", {
            appVersion: localStorage.getItem(appVersionKey),
            schemaVersion: localStorage.getItem(schemaVersionKey)
        });


        // 9. Return result to Blazor
        return {
            success: true,
            changed: true,
            appChanged: appChanged,
            schemaChanged: schemaChanged,
            forceLogout: forceLogout,
            clearApplicationData: clearApplicationData,
            appVersion: currentAppVersion,
            schemaVersion: currentSchemaVersion,
            message: "GxPilo data updated successfully. Reload required."
        };

    }
    catch (error) {

        console.error("GxPilo version verification failed:", error);

        return {
            success: false,
            changed: false,
            message: error.message
        };
    }
};