'use strict';
// Runtime messages: only translate known templates; keep paths, names and JSON keys verbatim.
const i18nRuntimeExact = new Map([
 ['Dimensions libres.','Custom dimensions.'],
 ['Dimensions du PNG valides.','PNG dimensions are valid.'],
 ['Dimensions de texture requises : entiers, 4 à 4 096 px.','Texture dimensions must be whole numbers from 4 to 4,096 px.'],
 ['Multiples de 4.','Multiples of 4.'],
 ['Dimensions non alignées sur 4 px.','Dimensions are not multiples of 4.'],
 ['Dimensions de référence relevées dans un fichier fourni, non validées en jeu.','Reference dimensions taken from a supplied file; not tested in game.'],
 ['Écrit sans écraser d’existant. Format EAI historique à vérifier dans le jeu.','Existing files are not overwritten. Test the legacy EAI export in game.'],
 ['Cotes invalides : vérifie les valeurs.','Invalid dimensions. Check the values.'],
 ['Ce nom d’objet et cette zone existent déjà. Choisis un autre nom.','This object and placement area already exist. Choose another name.'],
 ['Projet enregistré avec les PNG importés','Project saved with the imported PNGs'],
 ['Projet de plus de 150 Mo','Project exceeds 150 MiB'],
 ['Dimensions invalides','Invalid dimensions'],
 ['PNG impossible','Could not encode the PNG'],
 ['Le ZIP de test exige le gabarit panneau de référence inchangé.','The test ZIP requires the unmodified billboard reference template.'],
 ['Le PNG ne correspond pas au gabarit.','The PNG does not match the template.'],
 ['ZIP EAI de test créé. À vérifier en jeu.','Test EAI ZIP created. Check it in game.'],
 ['Source PNG absente','Missing PNG source'],
 ['Source non PNG','Source is not a PNG'],
 ['Cadre invalide','Invalid frame'],
 ['Projet incompatible','Incompatible project'],
 ['Calques invalides','Invalid layers'],
 ['Nouveau projet vierge.','New blank project.'],
 ['Ce fichier ne ressemble pas à un decal.json historique','This does not look like a legacy decal.json file'],
 ['Cotes en mètres invalides dans la recette','Invalid physical dimensions in the preset'],
 ['Zone de texture non valide dans la recette','Invalid texture area in the preset'],
 ['Masque de projection inconnu','Unknown projection layer mask'],
 ['Ordre de superposition hors limites','Draw order out of range'],
 ['Priorité du menu invalide','Invalid menu priority'],
 ['Anciens identifiants invalides','Invalid legacy asset identifiers'],
 ['Fichier JSON de plus de 256 Ko','JSON file exceeds 256 KiB'],
 ['Le décalque actif a changé','The active decal has changed'],
 ['Recette retirée. Les réglages visibles restent en place.','Preset removed. Visible settings are unchanged.'],
 ['Profondeur : choisis une valeur entre 0 et 100 m, strictement positive.','Depth must be greater than 0 and no more than 100 m.'],
 ['Priorité du menu : saisis un nombre entier.','Menu priority must be a whole number.'],
 ['Zone de texture : le début doit précéder la fin sur chaque axe.','Texture area: the start must come before the end on each axis.'],
 ['Trace un rectangle dans le grand cadre pour délimiter la zone de texture.','Draw a rectangle inside the main frame to define the texture area.'],
 ['Placement du calque rétabli.','Layer placement restored.'],
 ['PNG trop grand ou incomplet','PNG is too large or incomplete'],
 ['PNG invalide','Invalid PNG'],
 ['Résolution source trop grande','Source resolution is too high'],
 ['Choisis un gabarit, ou conserve les dimensions individuelles.','Choose a template or keep each image’s dimensions.'],
 ['Dimensions de sortie EAI normalisées, sans modifier les sources.','EAI output dimensions corrected. Source images are unchanged.'],
 ['Saisis une largeur et une hauteur entières de 1 à 4 096 px.','Enter a whole-number width and height from 1 to 4,096 px.'],
 ['Dimensions individuelles rétablies.','Individual dimensions restored.'],
 ['Importe d’abord un decal.json dans les fonctions avancées de l’éditeur.','Import a decal.json from the editor’s advanced settings first.'],
 ['Recette appliquée au lot. Les anciens noms de sauvegarde restent propres à chaque décalque.','Preset applied to the batch. Legacy save identifiers stay with their individual decals.'],
 ['Export annulé : aucun dossier sélectionné.','Export cancelled: no folder selected.'],
 ['Un nouveau dossier sera demandé au prochain export.','You will be asked for a new folder on the next export.'],
 ['Arrêt demandé : le fichier en cours sera terminé','Stop requested. The current file will finish.'],
 ['PNG source indisponible','Source PNG is unavailable'],
 ['Lot volumineux : recette enregistrée sans recopier les PNG.','Large batch: preset saved without copying the PNGs.'],
 ['Catégorie de recette invalide','Invalid preset category'],
 ['Gabarits de recette invalides','Invalid templates in the preset'],
 ['Recette chargée. Réimporte les PNG et vérifie la sélection.','Preset loaded. Import the PNGs again and check the selection.'],
 ['L’export dans un dossier et le lot EAI sont disponibles depuis le .exe Windows. Ici, le ZIP PNG reste disponible jusqu’à 30 éléments.','Folder exports and EAI batch exports require the Windows .exe. PNG ZIP exports are available here for up to 30 images.'],
 ['catégorie inconnue','Unknown category'],
 ['catégorie EAI inconnue','Unknown EAI category'],
 ['choisis un dossier local valide','Choose a valid local folder'],
 ['aucun dossier choisi','No folder selected'],
 ['lot limité à 1 000 fichiers','Batch limited to 1,000 files'],
 ['dossier introuvable','Folder not found'],
 ['choisis un dossier existant','Choose an existing folder'],
 ['choisis CustomDecals ou le dossier de la catégorie retenue','Choose CustomDecals or the selected category folder'],
 ['la catégorie redirige vers un autre dossier','The category points to another folder'],
 ['ce nom de catégorie est déjà utilisé par un fichier','A file already uses this category name'],
 ['trop de dossiers portent ce nom','Too many folders share this name'],
 ['trop de paramètres dans le decal.json','Too many settings in decal.json'],
 ['profondeur de projection invalide (0 < profondeur ≤ 100 m)','Invalid projection depth (0 < depth ≤ 100 m)'],
 ['zone de texture invalide : bornes croissantes entre 0 et 1 requises','Invalid texture area: boundaries must increase and be between 0 and 1'],
 ['priorité du menu invalide : entier requis','Invalid menu priority: a whole number is required'],
 ['trop d’identifiants de sauvegarde','Too many legacy save identifiers'],
 ['identifiant de sauvegarde invalide','Invalid legacy save identifier'],
 ['texture : dimensions multiples de 4 (4 à 4096) et cotes positives requises','Texture dimensions must be multiples of 4 (4 to 4,096) and physical dimensions must be positive'],
 ['paramètres de surface invalides','Invalid surface settings'],
 ['le profil EAI de référence ne correspond pas au gabarit','The EAI reference profile does not match the template'],
 ['PNG vide ou trop volumineux','PNG is empty or too large'],
 ['données PNG illisibles','PNG data is unreadable'],
 ['les dimensions du PNG ne correspondent pas au cadre','The PNG dimensions do not match the frame'],
]);
function i18nDynamic(input, t) {
 if(typeof input!=='string'||!input)return input;
 const known=i18nRuntimeExact.get(input);
 if(known!==undefined)return known;
 const map=typeof t==='function'?t:(s=>s);
 const full=s=>i18nRuntimeExact.get(s)??map(s)??s;
 const obj=s=>map(s)??s;
 let m;
 if(m=input.match(/^(Gabarit appliqué|Gabarit de lot prêt) : (.*?) · (.+)$/))
  return (m[1]==='Gabarit appliqué'?'Template applied: ':'Batch template ready: ')+obj(m[2])+' · '+obj(m[3]);
 if(m=input.match(/^(.*? × .*? m · )([\d.,]+) % de marge$/))return m[1]+m[2]+'% margin';
 if(m=input.match(/^(.*?non validées en jeu\.) Masques relevés : (.*?) ; (\d+) par défaut\.$/))
  return full(m[1])+' Recorded layer masks: '+m[2]+'; '+m[3]+' by default.';
 if(m=input.match(/^(Dimensions du PNG valides\.|Dimensions de texture requises : entiers, 4 à 4 096 px\.) (.+)$/))
  return full(m[1])+' '+full(m[2]);
 if(m=input.match(/^(\d+) ressource\(s\)$/))return m[1]+(m[1]==='1'?' asset':' assets');
 if(m=input.match(/^(\d+) support\(s\) · Page (\d+) sur (\d+)$/))return m[1]+(m[1]==='1'?' object':' objects')+' · Page '+m[2]+' of '+m[3];
 if(m=input.match(/^(.+?) · ([\d.,]+ × [\d.,]+ m)$/))return obj(m[1])+' · '+m[2];
 if(m=input.match(/^(.+?) · (\d+ × \d+ px)$/))return obj(m[1])+' · '+m[2];
 if(m=input.match(/^(\d+ × \d+ px) · à normaliser$/))return m[1]+' · needs correction';
 if(m=input.match(/^([^·]+) · ([^·]+)$/)){const a=obj(m[1]),b=obj(m[2]);if(a!==m[1]||b!==m[2])return a+' · '+b}
 if(m=input.match(/^(Masquer|Afficher|Retirer) le calque (\d+)$/))return ({Masquer:'Hide',Afficher:'Show',Retirer:'Remove'})[m[1]]+' layer '+m[2];
 if(m=input.match(/^Favori : (.+)$/))return 'Favorite: '+m[1];
 if(m=input.match(/^Inclure (.+)$/))return 'Include '+m[1];
 if(m=input.match(/^Projet local rouvert : (\d+) décalque\(s\)$/))return 'Local project reopened: '+m[1]+(m[1]==='1'?' decal':' decals');
 if(m=input.match(/^PNG transparent exporté : (.+)$/))return 'Transparent PNG exported: '+m[1];
 if(m=input.match(/^Génération : (.+)$/))return 'Generating: '+m[1];
 if(m=input.match(/^(\d+) PNG exportés dans le ZIP$/))return m[1]+' PNGs exported to ZIP';
 if(m=input.match(/^Bloc (Float|Vector) invalide$/))return 'Invalid '+m[1]+' section';
 if(m=input.match(/^(Valeur EAI invalide|PNG source illisible|propriété Float invalide|propriété Vector invalide|composante Vector invalide|PNG invalide) : (.+)$/)) {
  return ({'Valeur EAI invalide':'Invalid EAI value','PNG source illisible':'Unreadable source PNG','propriété Float invalide':'Invalid Float property','propriété Vector invalide':'Invalid Vector property','composante Vector invalide':'Invalid Vector component','PNG invalide':'Invalid PNG'})[m[1]]+': '+m[2];
 }
 if(m=input.match(/^(Impossible d’ouvrir ce projet|ZIP EAI non créé|Export interrompu|Recette non importée|Sauvegarde impossible) : ([\s\S]+)$/)) {
  return ({'Impossible d’ouvrir ce projet':'Could not open the project','ZIP EAI non créé':'EAI ZIP was not created','Export interrompu':'Export interrupted','Recette non importée':'Preset was not imported','Sauvegarde impossible':'Could not save'})[m[1]]+': '+(i18nDynamic(m[2],map)!==m[2]?i18nDynamic(m[2],map):full(m[2]));
 }
 if(m=input.match(/^Réglages importés : (.+)\. Le PNG est inchangé\.$/))return 'Settings imported: '+m[1]+'. The PNG is unchanged.';
 if(m=input.match(/^Recette : (.+)\. Options techniques conservées ; les fichiers de texture ne sont pas repris\.$/))return 'Preset: '+m[1]+'. Advanced settings were kept; texture files were not imported.';
 if(m=input.match(/^(\d+ × \d+ → \d+ × \d+ px) : ajout de pixels transparents\.$/))return m[1]+': added transparent pixels.';
 if(m=input.match(/^Attention : largeur et hauteur doivent être des multiples de 4 pour EAI\. (.+)$/))return 'EAI requires width and height to be multiples of 4. '+m[1];
 if(m=input.match(/^(Lecture|Export) : (\d+ *\/ *\d+)( PNG)?$/))return (m[1]==='Lecture'?'Reading: ':'Export: ')+m[2]+(m[3]?' PNGs':'');
 if(/^\d+ PNG importé\(s\)(?: · |$)/.test(input))return input.split(' · ').map(s=>s.replace(/^(\d+) PNG importé\(s\)$/,'$1 PNGs imported').replace(/^(\d+) illisible\(s\) ou hors limites$/,'$1 unreadable or out of range').replace(/^(\d+) au-delà de la limite$/,'$1 over the limit').replace(/^fichiers non PNG ignorés$/,'non-PNG files skipped')).join(' · ');
 if(m=input.match(/^(\d+) sélectionné\(s\) \/ (\d+)$/))return m[1]+' selected / '+m[2];
 if(m=input.match(/^(?:Gabarit commun : (.*?) · (.*?)\. |Taille commune : (\d+ × \d+ px)\. |Aucun gabarit commun\. )(?:(?:Recette du lot : (.+)\. ))?(\d+) PNG à traiter\.$/))
  return (m[1]?'Shared template: '+obj(m[1])+' · '+obj(m[2])+'. ':m[3]?'Shared size: '+m[3]+'. ':'No shared template. ')+(m[4]?'Batch preset: '+m[4]+'. ':'')+m[5]+(m[5]==='1'?' PNG to process.':' PNGs to process.');
 if(m=input.match(/^(\d+) sortie\(s\) hors multiples de 4\. Normaliser ajoute des pixels transparents sans rogner\.$/))return m[1]+(m[1]==='1'?' output is':' outputs are')+' not aligned to multiples of 4. Normalize adds transparent pixels without cropping.';
 if(m=input.match(/^Destination en cours : (.+)\. (Écrit sans écraser d’existant.*)$/))return 'Current destination: '+m[1]+'. '+full(m[2]);
 if(m=input.match(/^(\d+)(?: sur (\d+))? exporté\(s\) · (\d+) erreur\(s\)( · arrêté)?(?: · ([\s\S]+))?$/)){
  const tail=m[5]||'';
  return m[1]+(m[2]?' of '+m[2]:'')+' exported · '+m[3]+(m[3]==='1'?' error':' errors')+(m[4]?' · stopped':'')+(tail?' · '+(tail.startsWith('dossier : ')?'folder: '+tail.slice(10):i18nDynamic(tail,map)):'');
 }
 if(m=input.match(/^(\d+) décalque\(s\) sélectionné\(s\)\. Le ZIP contient un PNG par décalque et un fichier de paramètres local\.( Corrige d’abord les dimensions invalides\.)?$/))
  return m[1]+(m[1]==='1'?' decal selected.':' decals selected.')+' The ZIP contains one PNG per decal and a local settings file.'+(m[2]?' Correct the invalid dimensions first.':'');
 return input;
}
i18nRuntimeExact.set('seul le nouvel EAI est pris en charge','Only the new EAI importer is supported');
i18nRuntimeExact.set('choisis Decals ou le dossier de la catégorie retenue','Choose Decals or the matching category folder');
i18nRuntimeExact.set('CustomDecals est réservé à EAI historique','CustomDecals is reserved for the legacy importer');
i18nRuntimeExact.set('priorité du menu du nouvel EAI hors limites : entier 32 bits requis','Menu priority must be a signed 32-bit integer');
