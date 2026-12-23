# Décal Labs 1.9.1

**By hérisson · La Fabrik Pixels**  
Éditeur de décalques pour Cities: Skylines II / Decal editor for Cities: Skylines II.

[Français](#français) · [English](#english) · [Versions officielles / Official releases](https://github.com/HerissonFR85/decal-labs/releases) · [Discord de la Cité des Skyliners](https://discord.gg/jj594jnKqr)

**Sources 1.9.1 / 1.9.1 sources :** [source/v1.9.1](source/v1.9.1/) (code, notices et instructions de compilation / code, notices and build instructions). Les dossiers historiques à la racine restent ceux de la Beta 1.1 ; ils sont conservés sans modification. / The historical root source directories belong to Beta 1.1 and are retained unchanged.

![Décal Labs 1.9.1 — presentation](docs/Decal-Labs-1.9.1-Presentation-EN.png)

## Français

**[Bilan de mise à jour 1.9.1 (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Bilan-Mise-A-Jour-FR.pdf)**

Décal Labs sert à créer des enseignes, publicités, livrées, marquages et autres décalques pour Cities: Skylines II. Le logiciel fonctionne localement, sans compte. Le catalogue livré avec la 1.9.1 comprend **7 911 références**, séparées du programme.

### Installer sous Windows

**Prérequis :** Windows 10 ou 11 x64, .NET Framework 4.7 ou ultérieur et Microsoft Edge WebView2 Runtime 131.0.2903.40 ou ultérieur. Les prérequis ne sont pas installés automatiquement. Le moteur de mise à jour .NET 10 est fourni localement.

1. Dans la [release officielle](https://github.com/HerissonFR85/decal-labs/releases), récupère **Decal-Labs-1.9.1-Setup.exe** et **Decal-Labs-1.9.1-Catalogue.zip**. Ce sont les **deux seuls fichiers nécessaires** pour l'installation hors ligne.
2. Place-les côte à côte dans le même dossier. **Ne décompresse pas le catalogue.** Ouvre le setup.
3. **Choisir l’emplacement…** indique où installer l’application. Un dossier vide peut servir directement ; un dossier parent non vide reçoit un sous-dossier dédié. **Choisir le dossier du catalogue…** sert uniquement à retrouver le ZIP s’il n’est pas à côté du setup.
4. Si le setup propose GitHub au lieu d’installer, vérifie d’abord l’emplacement du ZIP. Tu peux conserver le dossier d’installation de ton choix.
5. Ouvre Décal Labs via son raccourci ou **Decal-Labs-Launcher.exe** dans le dossier installé.

**Avertissements Windows.** L’installateur 1.9.1 n’est pas signé Authenticode. Vérifie sa provenance et son empreinte SHA-256 dans les sommes officielles de la release. Si ton antivirus détecte une menace ou si les empreintes diffèrent, n’exécute pas le fichier. Ne désactive pas les protections de Windows.

### Créer et exporter

- **Raccourci Suppr :** retirer le calque sélectionné dans l'éditeur (image, texte ou forme), sans affecter le gabarit ni le fichier original. Annuler restaure le calque. La saisie dans les champs reste inchangée.
- Les infobulles de gabarits se placent à côté du panneau et les options de mise à jour réagissent immédiatement.

- Projet avec une image, un dossier ou un cadre vierge ; gabarits facultatifs, calques, texte, formes et aperçu 2D/3D.
- Gabarits et ressources pour panneaux et enseignes, bâtiments et équipements, véhicules, zoo, sports, surfaces et NetLanes. Un NetLane décoratif ne crée pas une route.
- Sorties **PNG**, **dossier Extra Assets Importer (EAI)**, **Write Everywhere** et **lots**. Valide un export dans le jeu avant de traiter tout un dossier. Les dimensions relevées ou indicatives ne remplacent pas un essai en jeu.
- [Guide utilisateur FR (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Guide-FR.pdf) · [Guide EN (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Guide-EN.pdf). Le guide bilingue intégré est aussi accessible via **Guides**.

### Mettre à jour, revenir en arrière ou désinstaller

Décal Labs reste utilisable hors ligne. La vérification automatique sur le GitHub officiel est **activée par défaut à la première installation**. Elle contrôle au démarrage puis toutes les 30 minutes tant que l'application est ouverte. Désactive-la dans Mises à jour pour rester hors ligne ; les préférences existantes sont conservées. Aucun téléchargement de mise à jour ni installation automatiques. Le programme et le catalogue peuvent être mis à jour indépendamment ; la signature du manifeste et l’intégrité des fichiers sont vérifiées. Enregistre ton projet avant un redémarrage. Si une version précédente existe, tu peux la sélectionner avec **Version précédente**.

Pour désinstaller, ferme l’application puis passe par **Paramètres Windows → Applications**, ou ouvre le désinstallateur depuis le dossier installé. Le programme, son cache et ses mises à jour gérées sont retirés ; garde tes projets et exports dans un dossier personnel distinct.

**Signaler un problème :** ouvre le formulaire GitHub depuis le menu gauche. Les versions du logiciel et du catalogue sont préremplies ; joins toi-même tes captures et soumets le ticket. Aucun fichier ou journal n'est envoyé automatiquement.

**Besoin d’aide ?** Contacte hérisson sur le [Discord de la Cité des Skyliners](https://discord.gg/jj594jnKqr). Indique ta version de Décal Labs, ton édition de Windows et le message exact. Les [sources de revue](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Source-Review-Complete.zip) sont distinctes du catalogue et de l’installateur.

## English

**[1.9.1 Update Report (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Update-Report-EN.pdf)**

Décal Labs is a local editor for custom signs, ads, liveries, markings and other Cities: Skylines II decals. No user account is required. Version 1.9.1 includes **7,911 catalogue references**, distributed separately from the app.

### Install on Windows

**Requirements:** Windows 10 or Windows 11 x64, .NET Framework 4.7 or later, and Microsoft Edge WebView2 Runtime 131.0.2903.40 or later. These prerequisites are not installed automatically. The updater includes a local .NET 10 runtime.

1. Get **Decal-Labs-1.9.1-Setup.exe** and **Decal-Labs-1.9.1-Catalogue.zip** from the [official release](https://github.com/HerissonFR85/decal-labs/releases). These are the **only two files needed** for offline installation.
2. Keep them together in the same folder. **Do not extract the catalogue.** Open Setup.
3. **Choose installation location…** sets where the app is installed. Setup uses an empty folder directly or makes a dedicated subfolder inside a non-empty parent folder. **Choose catalogue folder…** only locates the ZIP if it is not next to Setup.
4. If Setup offers a GitHub download instead of installing, check the ZIP location first. You can keep your selected installation destination.
5. Start Décal Labs from its shortcut or **Decal-Labs-Launcher.exe** in the installation folder.

**Windows warnings.** The 1.9.1 installer is not Authenticode-signed. Verify its source and SHA-256 against the official release checksums. If your antivirus reports a threat or a checksum differs, do not run the file. Do not disable your Windows protections.

### Create and export

- **Delete shortcut:** remove the selected editor layer (image, text or shape) without deleting its original file or changing the template. Undo restores the layer. Text input fields remain unaffected.
- Template tooltips sit beside their panels and update preferences respond immediately.

- Start from one image, a folder or a blank canvas. Use optional templates, layers, text, shapes and 2D/3D previews.
- Templates and resources cover billboards and signs, buildings and equipment, vehicles, zoo, sports, surfaces and NetLanes. Decorative NetLanes do not create a functional road.
- Export **PNG**, an **Extra Assets Importer (EAI) folder**, **Write Everywhere**, or **batches**. Test one asset in-game before processing a full folder. Measured or indicative template dimensions are not a substitute for in-game testing.
- [English user guide (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Guide-EN.pdf) · [Guide FR (PDF)](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Guide-FR.pdf). The built-in bilingual guide is available under **Guides**.

### Update, roll back or uninstall

Décal Labs works offline. Automatic checks against the official GitHub release are **enabled by default on first installation**. They run on startup and every 30 minutes while the app is open. Disable them in Updates to stay offline; existing preferences are preserved. Update payload downloads and installations are never automatic. The app and catalogue can update independently; the updater verifies the manifest signature and file integrity. Save your project before restarting. When an earlier version is available, choose **Previous version** to roll back.

Close the app, then uninstall it through **Windows Settings → Apps** or the uninstaller in the installation folder. The app, cache and managed updates are removed. Keep your projects and exports in a separate personal folder.

**Report a problem:** open the GitHub form from the left menu. The app/catalogue versions are prefilled; attach screenshots and submit the issue yourself. No files or logs are sent automatically.

**Need help?** Contact hérisson in the [Cité des Skyliners Discord](https://discord.gg/jj594jnKqr). Include your Décal Labs version, Windows edition and the exact message. The [source review archive](https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Source-Review-Complete.zip) is separate from the catalogue and Setup.

