# Changelog

## Beta V1.1

- Replaced legacy EAI export with the new ExtraAssetsImporter Decals format for both individual and batch exports.
- Exports write to `Decals/<category>/<asset>` with a Base Color PNG, `Material.json`, an icon and, when needed, `Prefab.json`. New billboard projects use `WallDecor`.
- The editor can import settings from the new JSON files. Legacy `decal.json` can still be read for migration, but the app no longer exports the legacy format.
- Included validation for unsupported export folders, duplicate asset names, texture dimensions and separate material/prefab settings.
- Automated checks cover package generation and the editor. Native Windows and in-game import still need verification.

## Beta V1.0

- First public Windows beta: French and English, illustrated guide, high-DPI canvas, 2D and simplified 3D previews, reference templates and batch export.
- This version used the legacy EAI export format.
