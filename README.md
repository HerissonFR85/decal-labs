# Décal Labs · Beta V1.1

**by hérisson** · Éditeur local de décalques pour Cities: Skylines II.  
[Français](#français) · [English](#english) · [Compiler depuis les sources / Build from source](docs/BUILD.md)

## Français

Décal Labs transforme des PNG en décalques prêts à essayer dans Cities: Skylines II. Le but : pouvoir démarrer avec une seule image sans connaître le format EAI, ou traiter tout un dossier en gardant la main sur les réglages. L’éditeur ne demande ni compte ni envoi de fichiers à un serveur.

### Essayer la version Windows

1. Dans la [release GitHub Beta V1.1](https://github.com/charlodu85/decal-labs/releases/tag/v1.1-beta), télécharge le **ZIP Windows x64** de la Beta V1.1, dans la section Assets.
2. Décompresse tout le ZIP, puis lance l’exécutable Décal Labs depuis le dossier extrait. Garde le guide HTML à côté si tu veux l’ouvrir depuis l’éditeur.
3. Choisis **Français** ou **English**. Ouvre **Nouveau projet** et pars d’un PNG, d’un dossier de PNG ou d’un cadre vierge.

C’est une version **portable et non signée**. Elle utilise **Microsoft Edge WebView2 Runtime** ; si ce composant manque, l’éditeur peut s’ouvrir dans le navigateur, où l’export natif en dossiers EAI n’est pas disponible. Vérifie la provenance du ZIP si Windows affiche un avertissement. Il n’est pas nécessaire de désactiver les protections.

### Ce que fait l’éditeur

- **Édition 2D :** importer et déplacer les calques, régler précisément l’échelle et l’opacité, conserver la transparence du PNG. Le cadre plein délimite l’export ; les pointillés sont un simple repère. Pas de détourage automatique.
- **Gabarits facultatifs :** rechercher par objet, famille ou zone de pose, ou créer ses propres cotes. Certaines références reprennent les dimensions relevées dans des fichiers fournis ; les autres sont indicatives. Aucun gabarit n’est annoncé comme validé en jeu, et les visuels de référence ne sont pas inclus.
- **Aperçu 3D :** faire tourner un support générique pour visualiser le décalque. Ce n’est ni le modèle du jeu ni une simulation de son rendu.
- **Lots :** parcourir les miniatures, sélectionner les PNG et garder leurs tailles individuelles ou appliquer des réglages communs. Pour EAI, **Normaliser** complète chaque dimension jusqu’au multiple de 4 suivant avec des pixels transparents. Le PNG source n’est ni recadré ni modifié.
- **Fonctions avancées :** familles de surfaces, profondeur de projection, rectangle de texture, ordre de superposition et priorité du menu. Les réglages peuvent être repris depuis `Material.json` et `Prefab.json`, ou depuis un ancien `decal.json` pour une migration. Les textures ne sont pas reprises.

**Compatibilité :** export exclusif vers le **nouvel importeur EAI (Decals)**. Chaque dossier contient la texture, `Material.json`, une icône et `Prefab.json` quand nécessaire. L’écriture est testée ; l’import en jeu reste à confirmer. Voir [le protocole de test](docs/EAI-IMPORT.md).

## Captures / Screenshots

| Éditeur 2D / 2D editor | Aperçu 3D / 3D preview | Gabarits / Templates |
| --- | --- | --- |
| [![Éditeur 2D](docs/screenshots/01-editeur.png)](docs/screenshots/01-editeur.png) | [![Aperçu 3D](docs/screenshots/02-apercu-3d.png)](docs/screenshots/02-apercu-3d.png) | [![Catalogue des gabarits](docs/screenshots/03-catalogue.png)](docs/screenshots/03-catalogue.png) |

## English

Décal Labs is a local decal editor for Cities: Skylines II. It lets beginners start with one PNG without learning the EAI file format first, while giving experienced creators control over folder-sized batches. No account or file upload is required.

### Try it on Windows

1. On the [Beta V1.1 release page](https://github.com/charlodu85/decal-labs/releases/tag/v1.1-beta), download the **Windows x64 ZIP** for Beta V1.1, from the Assets section.
2. Extract the entire ZIP and run the Décal Labs executable from the extracted folder. Keep the HTML guide next to the executable if you want to open it from the editor.
3. Choose your language, then select **New project** to start with a PNG, a folder of PNGs or a blank canvas.

This build is **portable and unsigned**. It uses **Microsoft Edge WebView2 Runtime**. If the runtime is missing, the editor can open in your browser, where native EAI folder export is unavailable. Verify the origin of the ZIP if Windows shows a warning. Do not disable your security protections.

### What you can do

- **2D editing:** import and move layers, enter exact scale and opacity values, and preserve PNG transparency. The solid frame marks the exported area; the dashed guide is not exported. There is no automatic background removal.
- **Optional templates:** search by object, family or placement area, or enter your own dimensions. Some reference sizes come from supplied files; others are estimates. No template is claimed to be validated in game, and the reference artwork is not included.
- **3D preview:** rotate a generic support to inspect placement. It does not show the actual game asset or reproduce the game’s renderer.
- **Batch processing:** browse thumbnails, select PNGs and keep individual sizes or apply shared settings. If EAI needs both dimensions to be multiples of four, **Normalize** adds transparent pixels without cropping or modifying the source.
- **Advanced settings:** set projection layers and depth, texture bounds, draw order and menu priority. Import settings from `Material.json` and `Prefab.json`, or migrate a legacy `decal.json`. Texture files are not included in the settings import.

**Compatibility:** exports only to the **new EAI importer (Decals)**. Each asset contains its texture, `Material.json`, an icon and `Prefab.json` when needed. File output is tested; in-game import still needs verification. See the [test guide](docs/EAI-IMPORT.md).

## Sources et dépendances / Source and dependencies

Le code est disponible pour inspection. Aucun choix de licence pour le code propre à Décal Labs n’est annoncé ici. Les avis de licence des dépendances sont dans [`desktop/windows/notices`](desktop/windows/notices).

The source is available for inspection. No license for Décal Labs’ own code is stated here. Third-party license notices are in [`desktop/windows/notices`](desktop/windows/notices).

### Repository layout

- [src/](src/): editor interface, texture and ZIP engine, template catalog, workflows and translations.
- [desktop/windows/](desktop/windows/): Windows launcher, native dialogs, high-DPI handling and the new EAI exporter.
- [tools/](tools/): build scripts and Windows icon tooling.
- [tests/](tests/): automated tests for the browser editor and export workflows.
- [docs/](docs/): build instructions, screenshots and EAI verification steps.

The standalone HTML and the Windows app’s embedded HTML are generated build outputs, not the underlying source. See [the changelog](CHANGELOG.md) for what changed.
