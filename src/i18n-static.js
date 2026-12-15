'use strict';
// Stable French IDs stay in project data; these mappings are display-only.
const i18nStatic = Object.fromEntries(`
01 · GABARIT FACULTATIF|01 · OPTIONAL TEMPLATE
02 · CADRE ET TEXTURE|02 · FRAME AND TEXTURE
03 · AJUSTER LE CALQUE|03 · ADJUST LAYER
3D et import jeu séparés.|3D preview and game import are separate.
* Aperçus de démonstration ; aucune carte PBR n’est exportée.|* Illustrative previews; no PBR maps are exported.
Ajuster sans étirer|Fit without stretching
Ajuster|Fit
Ancien nom du décalque (facultatif)|Previous decal name (optional)
Annuler|Undo
Aperçu 3D|3D preview
Aperçu et nom|Preview and name
Aperçu du décalque|Decal preview
Appliquer la taille commune|Apply shared size
Appliquer le gabarit à la sélection|Apply template to selection
Arrêter après le fichier en cours|Stop after current file
Atelier / Supports|Workshop / Surfaces
Augmenter le zoom|Zoom in
Bibliothèque de décalques|Decal library
Bibliothèque|Library
Cadre vierge|Blank canvas
Calques du décalque|Decal layers
Catalogue de gabarits|Template catalog
Catégorie|Category
Catégorie EAI pour ce décalque|EAI category for this decal
Catégorie EAI|EAI category
Centrer|Center
Cette cote règle l’épaisseur du volume dans EAI, pas un écart indépendant par rapport au mur. Le masque choisit des familles, pas un modèle précis. ¹ Libellés EAI à confirmer en jeu.|This sets the projection volume thickness in EAI, not a separate offset from the wall. The mask selects surface groups, not individual models. ¹ Verify EAI labels in-game.
Changer le dossier de sortie|Change output folder
Choisir un dossier de PNG|Choose a folder of PNGs
Choisir une image PNG|Choose a PNG image
Couleur|Color
Créer et utiliser le gabarit|Create and use template
Dossiers prévus|Planned folders
Décal Labs · Éditeur de décalques|Décal Labs · Decal editor
Décalage X (%)|X offset (%)
Décalage Y (%)|Y offset (%)
Enregistrer|Save
Espace de travail|Workspace
Espaces|Workspaces
Famille|Family
Fermer|Close
Filtrer le lot|Filter batch
Filtrer par catégorie|Filter by category
Fonctions avancées|Advanced settings
Gabarits d’objets|Object templates
Garder les dimensions individuelles|Keep individual dimensions
Glisse le calque dans le cadre · Ajuste l’échelle à droite|Drag the layer inside the frame · Adjust scale on the right
Grille|Grid
Hauteur (m)|Height (m)
Hauteur (px)|Height (px)
Hauteur commune (px)|Shared height (px)
INTÉGRATION CS2|CS2 INTEGRATION
Importer les réglages EAI|Import EAI settings
Importés|Imported
Inclinaison|Tilt
Inclure|Include
Industrie|Industry
Joindre des PNG|Add PNG files
LES DEUX ORDRES|SORTING AND LAYERING
LIBRE|FREEFORM
La version Windows crée les dossiers EAI, avec le PNG, son JSON, le masque neutre et l’icône. La structure suit le format historique CustomDecals. L’import dans CS2 reste à confirmer.|The Windows version creates EAI folders containing the PNG, its JSON, a neutral mask and an icon. The layout follows the legacy CustomDecals format. CS2 import still needs in-game verification.
Largeur (m)|Width (m)
Largeur (px)|Width (px)
Largeur commune (px)|Shared width (px)
Le cadre et la grille ne sont pas inclus dans le PNG. Prépare le détourage en amont : l’éditeur ne supprime pas le fond d’un fichier.|The frame and grid are not included in the PNG. Remove backgrounds beforehand: the editor does not remove a file’s background.
Les cotes sont celles de la zone à habiller, pas de l’objet entier.|Dimensions refer to the target area, not the entire object.
Les noms des catégories sont ceux du format EAI.|Category names follow the EAI format.
Les références fournies reprennent les cotes et résolutions des fichiers d’origine. Les autres gabarits restent indicatifs.|Reference templates use the dimensions and resolutions from the supplied files. Other templates are estimates.
Liste avant export|Export preview list
Lots et export|Batch and export
Marge sûre ·|Safe margin ·
Marge sûre|Safe margin
Marge sûre en pourcentage|Safe margin as a percentage
Masque de projection|Projection mask
Masque*|Mask*
Mode local. Aucun fichier envoyé.|Local mode. No files are sent.
Monte le graphisme dans une zone de pose, puis génère le PNG transparent.|Position your artwork in the target area, then generate a transparent PNG.
Nom de l’objet|Object name
Nom du décalque|Decal name
Nom du décalque / projet|Decal / project name
Normale*|Normal*
Normaliser|Normalize
Nouveau décalque|New decal
Nouveau gabarit personnel|New custom template
Nouveau projet|New project
Objet|Object
Opacité du décalque ·|Decal opacity ·
Opacité du lot|Batch opacity
Opacité en pourcentage|Opacity as a percentage
Ordre de superposition exact|Exact render order
Ouvrir un projet|Open project
PNG TRANSPARENT|TRANSPARENT PNG
PNG du lot ·|Batch PNGs ·
PNG source|Source PNG
PROJECTION EAI HISTORIQUE|LEGACY EAI PROJECTION
Pages du catalogue|Catalog pages
Pas de compte ni d’envoi.|No account or uploads.
Placement|Placement
Plan de travail 2D|2D canvas
Pose|Placement
Pour préserver une sauvegarde après renommage. À tester sur une copie de la sauvegarde.|Preserves a save after a rename. Test on a copy of the save first.
Priorité dans l’onglet du jeu|Priority in the game menu tab
Projet local / Ressources|Local project / Assets
Projet local / Sorties|Local project / Outputs
Projet local / Éditeur|Local project / Editor
Propriétés|Properties
REPRENDRE UN DECAL.JSON|REUSE A DECAL.JSON
Recherche|Search
Rechercher dans la bibliothèque|Search the library
Rechercher un gabarit|Search templates
Résultats de gabarits|Template results
Rectangle de texture dans le JSON, de 0 à 100 %. Le PNG source ne change pas.|Texture rectangle in the JSON, from 0 to 100%. The source PNG stays unchanged.
Réduire le zoom|Zoom out
Regroupe tes décalques en PNG transparents, sans écrire sur les fichiers source.|Export decals as a batch of transparent PNGs without writing to source files.
Remplir (peut rogner)|Fill (may crop)
Remplir|Fill
Reprendre le decal.json de l’éditeur|Reuse the editor’s decal.json
Retirer la recette du lot|Remove batch settings
Retirer la recette|Remove imported settings
Retrouve les PNG, trie les visuels et ouvre-les dans l’éditeur.|Find your PNGs, sort your artwork and open it in the editor.
Rétablir|Redo
RÉFÉRENCES ET ESTIMATIONS|REFERENCES AND ESTIMATES
Réglages facultatifs du lot|Optional batch settings
Réinitialiser|Reset
Signalétique|Signage
Sortie|Output
Sources & calques|Sources & layers
Superposition en jeu|In-game render order
Supports et zones de pose|Surfaces and placement areas
Texture entière|Entire texture
Ton gabarit est conservé quand tu enregistres le projet.|Your template is saved with the project.
Tout sélectionner|Select all
Toutes|All
Tracer dans l’aperçu 2D|Draw in 2D preview
Traitement|Processing
Travail local|Local workspace
Télécharger le bilan|Download report
Un nouveau projet commence sans gabarit imposé. Enregistre le projet actuel pour le conserver.|New projects start without a required template. Save the current project to keep it.
V5.2 · ÉDITEUR LOCAL|V5.2 · LOCAL EDITOR
BÊTA V1.1 · ÉDITEUR LOCAL|BETA V1.1 · LOCAL EDITOR
Voir les noms de fichiers|Show file names
Vues des textures|Texture views
VÉRIFICATION|VALIDATION
Windows / EAI historique|Windows / legacy EAI
X début (%)|Start X (%)
X fin (%)|End X (%)
Y début (%)|Start Y (%)
Y fin (%)|End Y (%)
ZONE DE TEXTURE|TEXTURE AREA
Zone de pose|Placement area
Échelle ·|Scale ·
Échelle en pourcentage|Scale as a percentage
Éditeur|Editor
Épaisseur du volume de décalque (m)|Decal projection thickness (m)
↓ Exporter PNG|↓ Export PNG
↓ ZIP PNG|↓ PNG ZIP
↗ Exporter dossier EAI|↗ Export EAI folder
▶ Lancer le lot EAI|▶ Start EAI batch
☆ Favoris|☆ Favorites
＋ Dupliquer ce visuel|＋ Duplicate this artwork
＋ Importer PNG|＋ Import PNG
＋ Importer un dossier|＋ Import folder
＋ PNG dans ce décalque|＋ Add PNG to this decal
Ex. : camion plateau|e.g. flatbed truck
Ex. : portière droite|e.g. right door
Filtrer les fichiers…|Filter files…
Format d’origine|Original dimensions
Nom exact du prefab dans la sauvegarde|Exact prefab name in the save
Nom ou catégorie…|Name or category…
Objet, famille ou zone de pose…|Object, group or placement area…
Façades et commerces|Façades and storefronts
Routes et sols|Roads and ground
Mobilier et signalétique|Street furniture and signage
Véhicules et logistique|Vehicles and logistics
Transports et équipements|Transport and facilities
Références relevées|Reference measurements
Personnalisé|Custom
Toutes les familles|All groups
Cadre libre|Freeform frame
`.trim().split('\n').map(line=>line.split('|')));
Object.assign(i18nStatic,Object.fromEntries(`
Panneau publicitaire EAI=EAI billboard|Face de référence=Reference face|Remorque bâchée=Curtainside trailer|Flanc gauche=Left side|Flanc droit=Right side|Portes arrière=Rear doors|Camion-citerne=Tanker truck|Bande latérale gauche=Left side strip|Bande latérale droite=Right side strip|Panneau arrière=Rear panel|Camion fourgon=Box truck|Porte arrière=Rear door|Façade=Facade|Bandeau d’enseigne=Sign strip|Panneau mural=Wall panel|Mobilier urbain=Street furniture|Panneau de rue=Street sign|Armoire technique=Utility cabinet|Sol et chaussée=Ground and roadway|Marquage au sol=Ground marking|Pictogramme carré=Square symbol|Camion frigorifique=Refrigerated truck|Bus urbain=City bus|Bandeau latéral=Side strip|Face arrière=Rear face|Conteneur 20 pieds=20-foot container|Flanc=Side|Portes=Doors|Conteneur 40 pieds=40-foot container|Fourgonnette=Van|Camion-benne=Dump truck|Bande latérale=Side band|Hayon arrière=Tailgate|Barrière de chantier=Construction barrier|Panneau central=Center panel|Abribus=Bus shelter|Face vitrée=Glass panel|Borne publicitaire=Advertising kiosk|Affiche verticale=Vertical poster|Mur industriel=Industrial wall|Bandeau=Strip|Panneau rectangulaire=Rectangular panel|Route et parking=Road and parking|Marquage voie=Lane marking|Place de parking=Parking space|Libre=Freeform|Cadre personnalisé=Custom frame
Devanture de commerce=Storefront|Bandeau au-dessus de la vitrine=Strip above display window|Vitrine centrale=Center display window|Porte vitrée=Glass door|Grande surface=Superstore|Enseigne de façade=Facade sign|Entrée=Entrance|Panneau d’horaires=Opening hours sign|Restaurant et café=Restaurant and cafe|Enseigne=Sign|Menu mural=Wall menu|Bas de vitrine=Lower display window|Immeuble résidentiel=Apartment building|Plaque d’adresse=Address plaque|Mur de pignon=Gable wall|Entrée et interphone=Entrance and intercom|Équipement public=Public facility|Entrée principale=Main entrance|Panneau d’information=Information board|Totem d’accueil=Welcome pillar|Entrepôt logistique=Distribution warehouse|Au-dessus du quai=Above loading dock|Numéro de porte=Door number|Bandeau de façade=Facade strip|Garage et atelier=Garage and workshop|Rideau métallique=Roll-up shutter|Enseigne au-dessus des portes=Sign above doors|Logo mural=Wall logo|Station-service=Gas station|Bandeau d’auvent=Canopy strip|Monolithe prix=Fuel price sign|Pompe=Pump|Chantier=Construction site|Palissade modulaire=Modular hoarding|Panneau de permis=Permit sign|Bâche de clôture=Fence banner|Tunnel et passage couvert=Tunnel and covered passage|Bandeau de tête=Header strip
Voie de circulation=Traffic lane|Flèche directionnelle=Directional arrow|Texte BUS=BUS lettering|Marquage de limitation=Speed limit marking|Passage piéton=Pedestrian crossing|Traversée complète=Full crossing|Bande individuelle=Single stripe|Piste cyclable=Cycle lane|Pictogramme vélo=Bicycle symbol|Bandeau coloré=Colored strip|Parking et accès=Parking and access|Numéro de place=Space number|Symbole PMR=Accessibility symbol|Zone zébrée=Striped area|Zone de livraison=Loading zone|Cadre de dépose=Drop-off outline|Marquage de quai=Loading dock marking|Pavement et trottoir=Paving and sidewalk|Dalle décorative=Decorative slab|Bande podotactile=Tactile strip|Bordure dégradée=Weathered edge|Usure et salissures=Wear and stains|Fissure longue=Long crack|Tache d’huile=Oil stain|Flaque irrégulière=Irregular puddle|Trace de pneu=Tire mark|Terrain et végétation=Terrain and vegetation|Bordure d’herbe=Grass edge|Petit tapis de feuilles=Small leaf patch|Transition terre / gravier=Dirt-to-gravel transition
Panneau directionnel=Directional sign|Flèche horizontale=Horizontal arrow|Tableau de destinations=Destination board|Plan de quartier=Neighborhood map|Plan vertical=Vertical map|Plan horizontal=Horizontal map|Kiosque=Kiosk|Fascia=Fascia|Panneau de côté=Side panel|Banc public=Public bench|Dossier=Backrest|Plaque centrale=Center plaque|Bac de collecte=Waste collection bin|Face avant=Front face|Étiquette de tri=Recycling label|Armoire électrique=Electrical cabinet|Porte simple=Single door|Avertissement=Warning|Stationnement vélo=Bicycle parking|Totem signalétique=Sign pillar|Mur de soutènement=Retaining wall|Panneau béton=Concrete panel|Graffiti panoramique=Wide graffiti|Tag compact=Compact tag|Poteau de borne=Bollard|Bandeau haut=Top strip|Pictogramme=Symbol
Semi-remorque caisse sèche=Dry van semi-trailer|Remorque plateau=Flatbed trailer|Rive gauche=Left edge|Rive droite=Right edge|Traverse arrière=Rear crossmember|Remorque porte-voitures=Car carrier trailer|Remorque benne=Dump trailer|Panneau gauche=Left panel|Panneau droit=Right panel|Hayon=Tailgate|Camion de secours=Emergency truck|Portière gauche=Left door|Portière droite=Right door|Bande de caisse=Body strip|Camion poubelle=Garbage truck|Flanc de caisse=Body side|Plaque arrière=Rear plaque|Tracteur routier=Road tractor|Portière=Door|Visière avant=Front visor|Dos de cabine=Back of cab|Voiture de service=Service car|Capot=Hood|Véhicule utilitaire léger=Light commercial vehicle|Porte coulissante=Sliding door|Panneau fixe=Fixed panel|Autocar=Coach|Lunette arrière=Rear window|Bus articulé=Articulated bus|Module avant=Front section|Module arrière=Rear section|Caisse mobile=Swap body|Chariot élévateur=Forklift|Capot latéral=Side cover|Contrepoids arrière=Rear counterweight|Pelle mécanique=Excavator|Flèche=Boom|Grue de chantier=Construction crane|Panneau de flèche=Boom panel|Base=Base
Station de tramway=Tram stop|Nom de l’arrêt=Stop name|Plan du réseau=Network map|Quai ferroviaire=Rail platform|Nom de gare=Station name|Repère de quai=Platform marker|Limite de sécurité au sol=Platform safety line|Fret et terminal=Freight terminal|Panneau de zone=Area sign|Marque au sol=Ground marker|Aérogare=Airport terminal|Numéro de porte=Door number|Bandeau directionnel=Direction strip|Marquage aire de service=Service area marking|Port et écluse=Harbor and lock|Numéro de quai=Dock number|Plaque de bollard=Bollard plaque|Zone hachurée=Hatched area|Terrain sportif=Sports field|Logo central=Center logo|Panneau publicitaire de touche=Sideline billboard|Numéro de couloir=Lane number
`.trim().split(/[|\n]/).map(pair=>pair.split('='))));
for (const size of ['1924 × 904','1848 × 868','1028 × 480','544 × 544','540 × 540','1608 × 1224','764 × 344','252 × 388','256 × 388','1920 × 488','988 × 252','540 × 140','244 × 1112','1280 × 1920','1280 × 1848']) i18nStatic['Format '+size]='Size '+size;
Object.assign(i18nStatic,{
 'Ajoute une copie de la source sélectionnée en calque':'Add a copy of the selected source as a layer',
 'Changer de langue':'Change language',
 'Choisir la langue':'Choose a language',
 'Rotation':'Rotation',
 'Zone':'Area'
});

Object.assign(i18nStatic,{"Aide":"Help","Afficher le guide":"Show the guide"});
Object.assign(i18nStatic,{
 'Sans gabarit':'No template','Cadre libre':'Free frame','Nouveau décalque':'New decal',
 'BÊTA V1.1 · WINDOWS':'BETA V1.1 · WINDOWS',
 'LIBRE':'FREE','MANUEL':'MANUAL','INDICATIF':'ESTIMATE','RÉF. RELEVÉE':'MEASURED REF.','RÉF. EAI':'EAI REF.',
 'Aucun résultat':'No results','Aucun calque. Ajoute un PNG ci-dessous.':'No layers. Add a PNG below.',
 'Vue indicative, pas une carte PBR calculée':'Illustrative preview, not a generated PBR map',
 'Alpha : blanc = contenu, damier = transparent':'Alpha: white = content, checkerboard = transparent',
 'Glisse le calque dans le cadre · La grille ne sera pas exportée':'Drag the layer inside the frame · The grid will not be exported',
 'Cotes relevées dans le pack de référence, import du fichier généré non testé.':'Dimensions from the reference pack. The generated file has not been tested in game.',
 'Cadre libre ou personnalisé. Les cotes en mètres sont modifiables.':'Free or custom frame. Dimensions in meters are editable.',
 'Cotes indicatives, modèle du jeu non mesuré.':'Approximate dimensions; the in-game model has not been measured.',
 'Aucune transparence détectée à l’échantillonnage. Détoure ton image en amont.':'No transparency was detected in the sample. Remove the image background before importing.',
 'Le fond du PNG est conservé tel quel ; aucun détourage automatique.':'The PNG background is preserved; no automatic removal.',
 'Aucune ressource ne correspond.':'No matching assets.',
 'Aucun gabarit ne correspond à la recherche.':'No matching templates.',
 'Dimensions relevées, non validées en jeu':'Measured dimensions, not tested in game',
 'Cotes relevées sur un décalque de référence':'Dimensions measured from a reference decal',
 'Cotes indicatives, non vérifiées dans le jeu':'Approximate dimensions, not tested in game',
 'Réutilise les réglages d’un décalque existant, sans changer l’image.':'Reuse settings from an existing decal without changing the image.',
 'Support 3D simplifié · glisse pour tourner ou utilise les curseurs':'Simplified 3D surface · drag to rotate or use the sliders'
});
Object.assign(i18nStatic,{
 'Terrain':'Terrain','Routes':'Roads','Bâtiments':'Buildings','Véhicules¹':'Vehicles¹',
 'Créatures¹':'Creatures¹','Autres¹':'Other¹','Précédente':'Previous','Suivante':'Next',
 'Tout sélectionner':'Select all','Tout désélectionner':'Deselect all'
});
Object.assign(i18nStatic,{
 'Format EAI':'EAI format',
 'Nouvel importeur':'New importer',
 'Importeur historique':'Legacy importer',
 'Windows / EAI (nouveau ou historique)':'Windows / EAI (new or legacy)',
 'Choisis le profil d’export dans la barre de l’éditeur. Pour un décalque inédit, utilise le nouvel importeur. Garde le profil historique pour les packs qui en dépendent. L’import dans CS2 reste à confirmer.':'Choose an export profile in the editor toolbar. Use the new importer for new decals. Keep the legacy profile for packs that rely on it. In-game CS2 import still needs testing.',
 'Nouvel importeur EAI sélectionné.':'New EAI importer selected.',
 'Importeur EAI historique sélectionné.':'Legacy EAI importer selected.',
 'Format du nouvel importeur EAI. Rien n’est écrasé ; à essayer en jeu.':'New EAI format. Existing files are not replaced; test in game.'
});
Object.assign(i18nStatic,{
 'Windows / Nouvel importeur EAI':'Windows / New EAI importer',
 'Les dossiers sont générés pour le nouvel importeur EAI (Decals). L’import dans CS2 reste à confirmer.':'Folders are generated for the new EAI importer (Decals). In-game CS2 import still needs testing.',
 'PROJECTION EAI':'EAI PROJECTION',
 'REPRENDRE DES RÉGLAGES EAI':'REUSE EAI SETTINGS',
 'Importer Material.json / Prefab.json':'Import Material.json / Prefab.json',
 'Reprendre les réglages EAI de l’éditeur':'Reuse the editor’s EAI settings',
 'Aucun réglage EAI reconnu dans ce fichier':'No supported EAI settings found in this file',
 'Choisis un seul Material.json':'Choose only one Material.json',
 'Choisis un seul Prefab.json':'Choose only one Prefab.json',
 'Choisis un Material.json et, au besoin, un Prefab.json':'Choose a Material.json and, if needed, a Prefab.json',
 'Seul le matériau DefaultDecal est pris en charge':'Only the DefaultDecal material is supported',
 'Importe d’abord les réglages EAI dans les fonctions avancées de l’éditeur.':'Import EAI settings from the editor’s advanced settings first.'
});
