# Private next version draft
The existing 1.9.0 updater protocol and stable product identity are preserved.
The app and catalogue have separate version fields. This draft uses 1.9.1 and 2026.12.23.1 for private tests only.
The signed 1.9.0 baseline remains authoritative; this directory does not contain a signed next-version manifest.
Before production setup generation, the owner must explicitly approve the release number and sign the exact final payload as a new sequence; regenerate expiry and verify the resulting envelope using the existing release verification mechanism.
Do not upload an unsigned manifest or private QA setup. The changed catalogue reuses the unchanged 1.9.0 base bank.
