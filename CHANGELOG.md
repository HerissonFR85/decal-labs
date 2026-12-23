# Changelog

## 1.9.0

- Visual installer revision: refined graphical startup screen, delivered through manual reinstallation of 1.9.0; catalogue unchanged.

- Installer hotfix: TLS 1.2 compatibility for official GitHub catalogue download (Windows .NET Framework).

- Separate Windows installer and catalogue with 7,911 references; lazy loading and custom installation location, shortcuts, uninstallation.
- Signed application and catalogue updates, independent payloads; enabled by default on a fresh install, check at startup and every 30 minutes while open, user can disable from Updates. No forced downloads or installation.
- Delete selected layers with Undo, refined template tooltips, image scaling and FR/EN guidance.
- Native branded startup screen restored; report a problem opens the public GitHub issue form, manually submitted by the user.
- Current reviewable sources: [source/v1.9.0](source/v1.9.0/). The older beta files are retained for history.



## Beta V1.1

- Replaced legacy EAI export with the new ExtraAssetsImporter Decals format for both individual and batch exports.
- Exports write to `Decals/<category>/<asset>` with a Base Color PNG, `Material.json`, an icon and, when needed, `Prefab.json`. New billboard projects use `WallDecor`.
- The editor can import settings from the new JSON files. Legacy `decal.json` can still be read for migration, but the app no longer exports the legacy format.
- Included validation for unsupported export folders, duplicate asset names, texture dimensions and separate material/prefab settings.
- Automated checks cover package generation and the editor. Native Windows and in-game import still need verification.

## Beta V1.0

- First public Windows beta: French and English, illustrated guide, high-DPI canvas, 2D and simplified 3D previews, reference templates and batch export.
- This version used the legacy EAI export format.
