# Changelog

## 1.9.1

# Décal Labs 1.9.1

A Christmas update with a revised catalogue, improved controls and new creation tools for Cities: Skylines II.

## What's new
- Catalogue: 7,911 references, 25 original replacement photographic designs, 774 references reclassified, 66 country/market labels and 45 titles corrected; new Drinks and Prevention/public safety categories. 72 recolourable vector signage pictograms.
- Sports: one Sports ground category combines five original templates and six real-size presets (IFAB soccer, FIBA and NBA basketball, rugby union, NFL and baseball). Existing templates keep their dimensions. Original templates can create a separate real-size field without overwriting existing artwork.
- Optional natural surfaces: light/dark hardwood, clean/lightly cracked concrete, grass for soccer/rugby/NFL and light/dark baseball clay. Transparent markings are the default. Independent marking, surface and crest opacity; crest size and sport-specific team filters. Texture variation slider 1–100 (42 = reference), repeatable output and visible grass wear. The same value reproduces the variation; older values are retained until the slider is moved.
- Scoreboards: centred crests, sport-specific teams, 0–100% crest opacity, corrected football/basketball alignment; consistent menus, accessible keyboard focus and neutral grey previews.
- Measured 2D shapes: predefined and custom shapes, PNG and measurement JSON export, direct transfer into the editor while preserving previous decals. 18 repeatable NetLane patterns for safety, industry, cycleways and other markings, with adjustable metric dimensions, colours and opacity.
- Open detected game folders, improved installer layout and scrolling, updated French/English guides and a bilingual release-notes window shown once after a software/catalogue change.

## Verification
The final test installer passed isolated installation and uninstall, catalogue integrity and 1,008 display/resize checks. Further checks covered 175 crest images, 2,800 placement geometries, 18 rendered scoreboard PNGs, 70 native texture renders and seven final EAI sports exports. Approved terrain textures were also tested in Cities: Skylines II. Final appearance depends on the game, its mods, lighting and hardware. Variation remains intentionally subtle.

The signed update download and verification mechanism is unchanged. The application remains usable offline; downloads and restarts are not forced.

Sorry for this little last-minute update! It fixes the reported issues and improves Décal Labs for everyone. Thank you for your feedback and patience. Wishing you all a very Merry Christmas and a wonderful holiday season! 🎄 — Hérisson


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
