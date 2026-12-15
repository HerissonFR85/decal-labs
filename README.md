# Décal Labs · Beta V1.0

**by hérisson** · Éditeur local de décalques pour Cities: Skylines II.  
[Français](#français) · [English](#english) · [Compiler depuis les sources / Build from source](docs/BUILD.md)

## Français

Décal Labs transforme des PNG en décalques prêts à essayer dans Cities: Skylines II. Le but : pouvoir démarrer avec une seule image sans connaître le format EAI, ou traiter tout un dossier en gardant la main sur les réglages. L’éditeur ne demande ni compte ni envoi de fichiers à un serveur.

### Essayer la version Windows

1. Dans la [release GitHub Beta V1.0](https://github.com/charlodu85/decal-labs/releases/tag/v1.0-beta), télécharge le **ZIP Windows x64** de la Beta V1.0, pas l’archive automatique « Source code ».
2. Décompresse tout le ZIP, puis lance l’exécutable Décal Labs depuis le dossier extrait. Garde le guide HTML à côté si tu veux l’ouvrir depuis l’éditeur.
3. Choisis **Français** ou **English**. Ouvre **Nouveau projet** et pars d’un PNG, d’un dossier de PNG ou d’un cadre vierge.

C’est une version **portable et non signée**. Elle utilise **Microsoft Edge WebView2 Runtime** ; si ce composant manque, l’éditeur peut s’ouvrir dans le navigateur, où l’export natif en dossiers EAI n’est pas disponible. Vérifie la provenance du ZIP si Windows affiche un avertissement. Il n’est pas nécessaire de désactiver les protections.

### Ce que fait l’éditeur

- **Édition 2D :** importer et déplacer les calques, régler précisément l’échelle et l’opacité, conserver la transparence du PNG. Le cadre plein délimite l’export ; les pointillés sont un simple repère. Pas de détourage automatique.
- **Gabarits facultatifs :** rechercher par objet, famille ou zone de pose, ou créer ses propres cotes. Certaines références reprennent les dimensions relevées dans des fichiers fournis ; les autres sont indicatives. Aucun gabarit n’est annoncé comme validé en jeu, et les visuels de référence ne sont pas inclus.
- **Aperçu 3D :** faire tourner un support générique pour visualiser le décalque. Ce n’est ni le modèle du jeu ni une simulation de son rendu.
- **Lots :** parcourir les miniatures, sélectionner les PNG et garder leurs tailles individuelles ou appliquer des réglages communs. Pour EAI, **Normaliser** complète chaque dimension jusqu’au multiple de 4 suivant avec des pixels transparents. Le PNG source n’est ni recadré ni modifié.
- **Fonctions avancées :** familles de surfaces, profondeur de projection, rectangle de texture, ordre de superposition et priorité du menu. Un `decal.json` historique peut servir de préréglage ; ses fichiers de texture ne sont pas repris.

**Compatibilité :** l’export Windows suit la structure **CustomDecals de l’importeur historique ExtraAssetsImporter (EAI)**. Il crée un dossier par décalque contenant la texture, son `decal.json`, un masque neutre et une icône, sans écraser un dossier existant. Ce n’est pas un export pour le nouvel importeur EAI ni une publication Paradox Mods. L’écriture des fichiers a été testée, **l’import en jeu reste à confirmer**. Pour un premier essai, commence par un seul décalque dans un dossier de test.

## Captures / Screenshots

| Éditeur 2D / 2D editor | Aperçu 3D / 3D preview | Gabarits / Templates |
| --- | --- | --- |
| [![Éditeur 2D](docs/screenshots/01-editeur.png)](docs/screenshots/01-editeur.png) | [![Aperçu 3D](docs/screenshots/02-apercu-3d.png)](docs/screenshots/02-apercu-3d.png) | [![Catalogue des gabarits](docs/screenshots/03-catalogue.png)](docs/screenshots/03-catalogue.png) |

## English

Décal Labs is a local decal editor for Cities: Skylines II. It lets beginners start with one PNG without learning the EAI file format first, while giving experienced creators control over folder-sized batches. No account or file upload is required.

### Try it on Windows

1. On the [Beta V1.0 release page](https://github.com/charlodu85/decal-labs/releases/tag/v1.0-beta), download the **Windows x64 ZIP** for Beta V1.0, not GitHub’s automatically generated source archive.
2. Extract the entire ZIP and run the Décal Labs executable from the extracted folder. Keep the HTML guide next to the executable if you want to open it from the editor.
3. Choose your language, then select **New project** to start with a PNG, a folder of PNGs or a blank canvas.

This build is **portable and unsigned**. It uses **Microsoft Edge WebView2 Runtime**. If the runtime is missing, the editor can open in your browser, where native EAI folder export is unavailable. Verify the origin of the ZIP if Windows shows a warning. Do not disable your security protections.

### What you can do

- **2D editing:** import and move layers, enter exact scale and opacity values, and preserve PNG transparency. The solid frame marks the exported area; the dashed guide is not exported. There is no automatic background removal.
- **Optional templates:** search by object, family or placement area, or enter your own dimensions. Some reference sizes come from supplied files; others are estimates. No template is claimed to be validated in game, and the reference artwork is not included.
- **3D preview:** rotate a generic support to inspect placement. It does not show the actual game asset or reproduce the game’s renderer.
- **Batch processing:** browse thumbnails, select PNGs and keep individual sizes or apply shared settings. If EAI needs both dimensions to be multiples of four, **Normalize** adds transparent pixels without cropping or modifying the source.
- **Advanced settings:** set projection layers and depth, texture bounds, draw order and menu priority. Import a legacy `decal.json` as a preset, without importing its texture files.

**Compatibility:** the Windows export targets **ExtraAssetsImporter’s legacy CustomDecals format**. It writes one folder per decal with its texture, `decal.json`, a neutral mask and an icon, without replacing an existing folder. It does not target the new EAI importer or publish to Paradox Mods. File output has been tested; **in-game import is not yet verified**. Start with one decal in a test folder.

## Sources et dépendances / Source and dependencies

Le code est disponible pour inspection. Aucun choix de licence pour le code propre à Décal Labs n’est annoncé ici. Les avis de licence des dépendances sont dans [`desktop/windows/notices`](desktop/windows/notices).

The source is available for inspection. No license for Décal Labs’ own code is stated here. Third-party license notices are in [`desktop/windows/notices`](desktop/windows/notices).
