// Takes in the saves of a player who arrives from the game's former address.
//
// The browser edition used to be served from yell0wsuit.github.io/cuttherope-dx/. Saves live in
// localStorage, which belongs to one origin, so this one cannot read what a player built up
// there, and the two addresses count as different sites, so an embedded frame of the old origin
// would be handed a fresh partitioned storage rather than the real one. The page left at the old
// address is the one place that can still read those saves: it collects them and redirects here
// with them in the fragment, as #ctrdx-saves=<base64url of a JSON object of key to value>. The
// fragment never goes to a server.
//
// A classic script, loaded in <head> ahead of coi.js and the runtime, because the game reads
// its storage once at boot and an import has to be in place before that read.
//
// Anyone can link here with a fragment, so an import is only taken when
//   - the page that sent the player is the old origin (the old page asks for its origin to be
//     sent as the referrer, and no other site can send that one),
//   - this origin has no save of its own yet, so a player who has played here is never
//     overwritten - their old saves stay readable at the old address,
//   - every entry is a save the game writes and parses as one; otherwise nothing is written.
// The fragment is removed from the address bar whatever the outcome, so a reload, a bookmark or
// a shared link does not carry a player's saves along with it.
//
// Nothing here may throw into the page: a failed import costs the player their old saves on
// this origin, never the game.
(() => {
    const OLD_ORIGIN = "https://yell0wsuit.github.io";
    const FRAGMENT_PREFIX = "#ctrdx-saves=";

    // The names LocalStoragePreferenceStore writes: the global save, the box slots, and the
    // sock band seed.
    const SAVE_KEY =
        /^ctrdx:(?:ctr_preferences\.json|ctrsave_slot\d+\.json|hatseed\.txt)$/;

    const isValidEntry = (key, value) => {
        if (!SAVE_KEY.test(key) || typeof value !== "string") {
            return false;
        }

        if (key.endsWith(".json")) {
            try {
                JSON.parse(value);
                return true;
            } catch {
                return false;
            }
        }

        return /^\d+\s*$/.test(value);
    };

    const decode = (encoded) => {
        const base64 = encoded.replace(/-/g, "+").replace(/_/g, "/");
        const binary = globalThis.atob(base64);
        const bytes = Uint8Array.from(binary, (c) => c.charCodeAt(0));
        return JSON.parse(new TextDecoder().decode(bytes));
    };

    const run = () => {
        const { hash, pathname, search } = globalThis.location;
        if (!hash.startsWith(FRAGMENT_PREFIX)) {
            return;
        }

        globalThis.history.replaceState(
            globalThis.history.state,
            "",
            pathname + search,
        );

        let referrerOrigin = null;
        try {
            referrerOrigin = new URL(globalThis.document.referrer).origin;
        } catch {
            // An empty or opaque referrer is not the old origin.
        }

        if (referrerOrigin !== OLD_ORIGIN) {
            console.warn(
                "ctrdx: ignored saves that did not come from the former address",
            );
            return;
        }

        const storage = globalThis.localStorage;
        for (let i = 0; i < storage.length; i++) {
            if (SAVE_KEY.test(storage.key(i) ?? "")) {
                console.info(
                    "ctrdx: kept this address's saves; the former address's are untouched",
                );
                return;
            }
        }

        const saves = decode(hash.slice(FRAGMENT_PREFIX.length));
        const entries =
            saves !== null && typeof saves === "object" && !Array.isArray(saves)
                ? Object.entries(saves)
                : [];
        if (
            entries.length === 0 ||
            !entries.every(([key, value]) => isValidEntry(key, value))
        ) {
            console.warn(
                "ctrdx: ignored saves from the former address that were not valid",
            );
            return;
        }

        try {
            for (const [key, value] of entries) {
                storage.setItem(key, value);
            }
        } catch (error) {
            // A partial set would boot as a corrupt save. Leave this origin as it was.
            for (const [key] of entries) {
                storage.removeItem(key);
            }
            throw error;
        }

        console.info(
            `ctrdx: imported ${entries.length} save files from the former address`,
        );
    };

    try {
        run();
    } catch (error) {
        console.warn(
            "ctrdx: could not import saves from the former address",
            error,
        );
    }
})();
