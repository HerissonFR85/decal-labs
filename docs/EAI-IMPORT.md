# Tester l’export vers le nouvel importeur EAI

Le nouvel importeur de décalques appartient au **mod ExtraAssetsImporter (EAI)** de Cities: Skylines II. Ce n’est pas le format d’export de l’éditeur officiel du jeu. La structure des fichiers peut être vérifiée hors jeu ; la compatibilité réelle doit être confirmée dans CS2.

## Où mettre les fichiers

Sous Windows, le dossier local du mod est normalement :

```text
%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\ModsData\ExtraAssetsImporter
```

Arborescence d’un test local, à partir de ce dossier :

```text
Decals/
├── WallDecor/DecalLabs-Test-Panneau/
│   ├── _BaseColorMap.png
│   ├── Material.json
│   └── Prefab.json
└── Graffiti/DecalLabs-Test-Graffiti/
    ├── _BaseColorMap.png
    ├── Material.json
    └── Prefab.json
```

Copier le dossier `Decals` généré dans cette racine, ou choisir directement la racine du mod comme destination si l’export y crée `Decals`. Éviter `Decals/Decals`. Les fichiers `icon.png`, `_MaskMap.png` ou `_NormalMap.png` peuvent accompagner une texture. Le format historique reste séparé : `CustomDecals/<catégorie>/<nom>/decal.json`. [Structure de l’importeur de décalques](https://github.com/AlphaGaming7780/ExtraAssetsImporter/wiki/%5BNEW%5D-Decals-Importer) · [Dossier de test local](https://github.com/AlphaGaming7780/ExtraAssetsImporter/wiki/%5BNEW%5D-Importers#where-eai-looks-for-your-assets)

## Vérifier en jeu sans toucher à une ville existante

1. Note les réglages EAI actuels. Utilise une ville neuve ou une copie sacrifiable, jamais une sauvegarde de production.
2. Prépare deux visuels avec des noms de test uniques : un panneau (catégorie `WallDecor`) et un graffiti sans normal map (`Graffiti`). Pour comparer, note le masque, les dimensions, le cadrage et la priorité de leurs équivalents historiques.
3. Dans **Options → Extra Assets Importer → Main**, active **Use new EAI importers**, désactive **Use old EAI importers**, puis relance le jeu. Ne laisse pas une version historique des mêmes assets masquer le résultat.
4. Retrouve les deux nouveaux noms dans leurs onglets, place les deux décalques, puis compare dimensions, transparence, débordement de projection et ordre de rendu. Quitte puis recharge **la ville de test** : les deux objets doivent rester présents. Si un asset manque, relève le chemin exact et le message du journal EAI avant de modifier des réglages.
5. Ne lance pas un lot complet tant que les deux essais ne sont pas concluants. Une fois le test terminé, ferme le jeu, retire uniquement les dossiers de test si nécessaire, rétablis tes réglages EAI, puis relance avant d’ouvrir ta ville habituelle.

Voir les [réglages et le cache EAI](https://github.com/AlphaGaming7780/ExtraAssetsImporter/wiki/Settings-and-Database). Il n’est pas nécessaire de purger le cache pour ce premier essai.

## Migration : attention aux noms de prefab

`Billboards` ne figure pas dans la liste des catégories du **nouvel** importeur documenté. Pour un nouveau panneau de test, choisis explicitement une catégorie documentée, par exemple `WallDecor`. **Ne renomme pas silencieusement une catégorie ou un asset déjà utilisé dans une sauvegarde.** Le nom du mod, la catégorie et le nom du dossier forment l’identifiant du prefab. Si la catégorie historique doit changer, conserve l’ancien nom de prefab exact comme alias dans `Game.Prefabs.ObsoleteIdentifiers` / `PrefabIdentifiers` de `Prefab.json`, puis vérifie la migration sur une copie de la ville.

Les propriétés du matériau restent dans les sections `Float` et `Vector` de `Material.json`. La priorité du menu et les anciens identifiants relèvent de `Prefab.json`, pas du matériau. [Guide officiel de migration EAI](https://github.com/AlphaGaming7780/ExtraAssetsImporter/wiki/Upgrade-from-the-old-importers)

**English summary:** This is the new ExtraAssetsImporter mod format, not a native CS2 editor export. Test one sign and one flat graffiti in a disposable city with the new importer enabled and the legacy importer disabled. Do not silently rename old prefab IDs when migrating. Validate in-game before processing a full batch.
