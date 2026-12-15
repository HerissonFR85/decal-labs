'use strict';
// Demonstration dimensions; not measured against game assets.
const built={
 'Panneau publicitaire EAI':{'Face de référence':[13.08,6.14,1308,616,0]},
 'Remorque bâchée':{'Flanc gauche':[10.8,2.4,2048,456,6],'Flanc droit':[10.8,2.4,2048,456,6],'Portes arrière':[2.2,2.35,1024,1096,9]},
 'Camion-citerne':{'Bande latérale gauche':[7.2,1.35,2048,384,12],'Bande latérale droite':[7.2,1.35,2048,384,12],'Panneau arrière':[1.35,1.1,1024,836,12]},
 'Camion fourgon':{'Flanc gauche':[5.2,2.1,1536,620,6],'Flanc droit':[5.2,2.1,1536,620,6],'Porte arrière':[2,2,1024,1024,8]},
 'Façade':{'Bandeau d’enseigne':[5,1.1,1536,340,5],'Panneau mural':[2.4,1.6,1536,1024,5]},
 'Mobilier urbain':{'Panneau de rue':[1.2,0.8,768,512,7],'Armoire technique':[0.7,1.2,448,768,10]},
 'Sol et chaussée':{'Marquage au sol':[3,1.5,1024,512,4],'Pictogramme carré':[2,2,1024,1024,4]},
 'Camion frigorifique':{'Flanc gauche':[6.4,2.4,1536,576,7],'Flanc droit':[6.4,2.4,1536,576,7],'Portes arrière':[2.15,2.3,1024,1096,9]},
 'Bus urbain':{'Bandeau latéral':[5.2,.9,1536,268,8],'Face arrière':[1.8,1.3,1024,740,8]},
 'Conteneur 20 pieds':{'Flanc':[5.6,2.25,1536,616,8],'Portes':[2.05,2.2,1024,1100,9]},
 'Conteneur 40 pieds':{'Flanc':[11.6,2.35,2048,416,8],'Portes':[2.05,2.2,1024,1100,9]},
 'Fourgonnette':{'Flanc gauche':[2.15,1.25,1024,596,8],'Portes arrière':[1.28,1.28,768,768,12]},
 'Camion-benne':{'Bande latérale':[4.6,.8,1536,268,7],'Hayon arrière':[1.85,.95,1024,528,9]},
 'Barrière de chantier':{'Panneau central':[1.65,.72,1024,448,7]},
 'Abribus':{'Face vitrée':[1.05,1.65,720,1132,7]},
 'Borne publicitaire':{'Affiche verticale':[1.12,1.68,768,1152,5]},
 'Mur industriel':{'Bandeau':[6,.9,1536,232,4],'Panneau rectangulaire':[3,2,1536,1024,4]},
 'Route et parking':{'Marquage voie':[2.8,4,896,1280,5],'Place de parking':[2.4,4.8,768,1536,5]},
 'Libre':{'Cadre personnalisé':[3,1.5,1024,512,5]}
};
const palettes=[['#221910','#ffae65','#fff0d9','LA FABRIK','PIXELS'],['#222526','#ffca72','#fff3d4','ATELIER','07'],['#142f2b','#a5dabb','#e8f4ec','QUAI','➜'],['#291b1c','#ff7759','#fff1e0','ZONE','TECHNIQUE'],['#283036','#a7d2ef','#f3fbff','DÉPÔT','N° 03'],['#242020','#eac36e','#fff3c9','SORTIE','LIVRAISONS']];
function demoSVG(index){
 const [bg,primary,ink,line1,line2]=palettes[index]||palettes[0];
 return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 620 270"><defs><pattern id="d" width="12" height="12" patternUnits="userSpaceOnUse"><circle cx="2" cy="2" r="1" fill="${primary}" opacity=".28"/></pattern></defs><path d="M56 18H562L604 61V210L562 252H56L16 210V61Z" fill="${bg}" stroke="${ink}" stroke-width="4"/><path d="M57 30H560L592 62V207L558 240H60L28 209V62Z" fill="url(#d)" stroke="${primary}" stroke-width="2"/><path d="M53 88v-14l26-25h90m282 0h90l26 25v14M53 183v14l26 25h90m282 0h90l26-25v-14" fill="none" stroke="${primary}" stroke-width="5"/><path d="M46 135h57m413 0h57" stroke="${primary}" stroke-width="4"/><text x="310" y="107" fill="${ink}" text-anchor="middle" font-family="Arial,sans-serif" font-size="55" font-weight="800" letter-spacing="3">${line1}</text><text x="310" y="202" fill="${primary}" text-anchor="middle" font-family="Arial,sans-serif" font-size="${line2.length>8?58:86}" font-weight="900" letter-spacing="2">${line2}</text></svg>`;
}
const demoURL=n=>'data:image/svg+xml;charset=utf-8,'+encodeURIComponent(demoSVG(n));
const srcURL=s=>s.url||demoURL(s.kind);

// Suggested canvas ratios and placement areas. These dimensions are estimates, not game measurements.
const catalogGroups={
 'Façades et commerces':[
  ['Devanture de commerce',[['Bandeau au-dessus de la vitrine',4.5,.75],['Vitrine centrale',1.8,1.45],['Porte vitrée',.65,1.2]]],
  ['Grande surface',[['Enseigne de façade',10,2],['Entrée',3.2,.95],['Panneau d’horaires',.5,.7]]],
  ['Restaurant et café',[['Enseigne',3.2,.75],['Menu mural',.6,.9],['Bas de vitrine',1.8,.45]]],
  ['Immeuble résidentiel',[['Plaque d’adresse',.36,.24],['Mur de pignon',5,4],['Entrée et interphone',.5,.75]]],
  ['Équipement public',[['Entrée principale',4,1],['Panneau d’information',1.2,.85],['Totem d’accueil',.85,2.1]]],
  ['Entrepôt logistique',[['Au-dessus du quai',3.2,.7],['Numéro de porte',.8,.8],['Bandeau de façade',8,1.2]]],
  ['Garage et atelier',[['Rideau métallique',2.7,2.3],['Enseigne au-dessus des portes',4,.75],['Logo mural',1.5,1.5]]],
  ['Station-service',[['Bandeau d’auvent',6,.65],['Monolithe prix',.95,2.3],['Pompe',.36,.68]]],
  ['Chantier',[['Palissade modulaire',2.2,1.6],['Panneau de permis',.8,1.2],['Bâche de clôture',4,1.5]]],
  ['Tunnel et passage couvert',[['Bandeau de tête',3,1],['Panneau mural',1.4,.8]]]
 ],
 'Routes et sols':[
  ['Voie de circulation',[['Flèche directionnelle',1.1,3.8],['Texte BUS',1.7,2.3],['Marquage de limitation',1.65,2.8]]],
  ['Passage piéton',[['Traversée complète',3,7],['Bande individuelle',3,.5]]],
  ['Piste cyclable',[['Pictogramme vélo',.8,1.4],['Bandeau coloré',1.5,4]]],
  ['Parking et accès',[['Numéro de place',.7,.45],['Symbole PMR',1.15,1.15],['Zone zébrée',2.8,4.7]]],
  ['Zone de livraison',[['Cadre de dépose',3,7.5],['Marquage de quai',2.4,1.2]]],
  ['Pavement et trottoir',[['Dalle décorative',2,2],['Bande podotactile',1.2,.45],['Bordure dégradée',4,.4]]],
  ['Usure et salissures',[['Fissure longue',3,.75],['Tache d’huile',1.5,1.2],['Flaque irrégulière',2.2,1.35],['Trace de pneu',3.6,.8]]],
  ['Terrain et végétation',[['Bordure d’herbe',3,1.1],['Petit tapis de feuilles',1.5,1.5],['Transition terre / gravier',4,2]]]
 ],
 'Mobilier et signalétique':[
  ['Panneau directionnel',[['Flèche horizontale',1.1,.35],['Tableau de destinations',2.1,1.15]]],
  ['Plan de quartier',[['Plan vertical',.8,1.25],['Plan horizontal',1.25,.8]]],
  ['Kiosque',[['Fascia',2,.4],['Panneau de côté',.8,1.25]]],
  ['Banc public',[['Dossier',1.15,.22],['Plaque centrale',.3,.14]]],
  ['Bac de collecte',[['Face avant',.7,.58],['Étiquette de tri',.26,.3]]],
  ['Armoire électrique',[['Porte simple',.65,1.25],['Avertissement',.32,.42]]],
  ['Stationnement vélo',[['Totem signalétique',.38,1.4],['Panneau mural',.7,.55]]],
  ['Mur de soutènement',[['Panneau béton',3.8,2.2],['Graffiti panoramique',7,2.6],['Tag compact',1.6,.8]]],
  ['Poteau de borne',[['Bandeau haut',.25,.15],['Pictogramme',.18,.18]]]
 ],
 'Véhicules et logistique':[
  ['Semi-remorque caisse sèche',[['Flanc gauche',11.4,2.38],['Flanc droit',11.4,2.38],['Portes arrière',2.2,2.4]]],
  ['Remorque plateau',[['Rive gauche',10.5,.34],['Rive droite',10.5,.34],['Traverse arrière',2,.28]]],
  ['Remorque porte-voitures',[['Bande latérale',5.2,.32],['Panneau arrière',1.35,.4]]],
  ['Remorque benne',[['Panneau gauche',6.6,1.1],['Panneau droit',6.6,1.1],['Hayon',1.9,.8]]],
  ['Camion de secours',[['Portière gauche',.76,.58],['Portière droite',.76,.58],['Bande de caisse',2.8,.55],['Hayon arrière',1.5,1.25]]],
  ['Camion poubelle',[['Flanc de caisse',3.8,1.35],['Plaque arrière',1.5,.62]]],
  ['Tracteur routier',[['Portière',.7,.55],['Visière avant',1.55,.29],['Dos de cabine',1.45,1.15]]],
  ['Voiture de service',[['Portière gauche',.65,.45],['Portière droite',.65,.45],['Capot',.85,.75],['Hayon',.85,.33]]],
  ['Véhicule utilitaire léger',[['Porte coulissante',1.15,.95],['Panneau fixe',.95,.85],['Portes arrière',1.25,1.05]]],
  ['Autocar',[['Flanc gauche',6.8,1.08],['Flanc droit',6.8,1.08],['Lunette arrière',1.5,.75]]],
  ['Bus articulé',[['Module avant',4.2,.87],['Module arrière',3.4,.87]]],
  ['Caisse mobile',[['Flanc',6.6,2.15],['Portes',2.1,2.1]]],
  ['Chariot élévateur',[['Capot latéral',.75,.4],['Contrepoids arrière',.65,.38]]],
  ['Pelle mécanique',[['Capot latéral',1.35,.62],['Flèche',1.6,.28]]],
  ['Grue de chantier',[['Panneau de flèche',3.7,.68],['Base',1.2,.7]]]
 ],
 'Transports et équipements':[
  ['Station de tramway',[['Nom de l’arrêt',1.75,.35],['Plan du réseau',.8,1.2]]],
  ['Quai ferroviaire',[['Nom de gare',2.1,.48],['Repère de quai',.55,.55],['Limite de sécurité au sol',4,.3]]],
  ['Fret et terminal',[['Panneau de zone',1.7,.85],['Marque au sol',1.6,3]]],
  ['Aérogare',[['Numéro de porte',.7,.7],['Bandeau directionnel',2.8,.5],['Marquage aire de service',3.5,2.5]]],
  ['Port et écluse',[['Numéro de quai',.95,.65],['Plaque de bollard',.34,.27],['Zone hachurée',4,1.7]]],
  ['Terrain sportif',[['Logo central',3,3],['Panneau publicitaire de touche',3,.7],['Numéro de couloir',.75,1.25]]]
 ]
};
const catalogFamilies=new Map();
for(const [family,items] of Object.entries(catalogGroups)){
 for(const [object,zones] of items){
  catalogFamilies.set(object,family);
  built[object]=Object.fromEntries(zones.map(([zone,w,h])=>{
   const round4=n=>Math.max(4,Math.round(n/4)*4);
   const maxPixels=Math.max(w,h)>5?2048:Math.max(w,h)>2?1536:1024;
   const pixelsPerMeter=maxPixels/Math.max(w,h);
   return [zone,[w,h,round4(w*pixelsPerMeter),round4(h*pixelsPerMeter),6]];
  }));
 }
}
for(const [family,names] of Object.entries({
 'Façades et commerces':['Panneau publicitaire EAI','Façade','Mur industriel'],
 'Routes et sols':['Sol et chaussée','Route et parking'],
 'Mobilier et signalétique':['Mobilier urbain','Barrière de chantier','Abribus','Borne publicitaire'],
 'Véhicules et logistique':['Remorque bâchée','Camion-citerne','Camion fourgon','Camion frigorifique','Bus urbain','Conteneur 20 pieds','Conteneur 40 pieds','Fourgonnette','Camion-benne']
})){
 for(const name of names)catalogFamilies.set(name,family);
}
function catalogFamily(object){return catalogFamilies.get(object)||'Personnalisé'}


// Dimensions and numeric defaults transcribed from the supplied decals; not tested in game.
const measuredCatalog={"Billboard Huge 01":{"Format 1924 × 904":{"pixels":[1924,904],"MeshSize":{"x":13.08,"y":0.5,"z":6.133,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Billboard Huge 01","category":"Billboards","observedMasks":[44],"labelFr":"Panneau publicitaire géant 01"}},"Billboard Large 01":{"Format 1848 × 868":{"pixels":[1848,868],"MeshSize":{"x":9.226,"y":0.5,"z":4.326,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Billboard Large 01","category":"Billboards","observedMasks":[44],"labelFr":"Panneau publicitaire grand 01"}},"Billboard Medium 01":{"Format 1028 × 480":{"pixels":[1028,480],"MeshSize":{"x":5.134,"y":0.5,"z":2.408,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Billboard Medium 01","category":"Billboards","observedMasks":[44],"labelFr":"Panneau publicitaire moyen 01"}},"Billboard Round Large 01":{"Format 544 × 544":{"pixels":[544,544],"MeshSize":{"x":2.69,"y":0.5,"z":2.69,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Billboard Round Large 01","category":"Billboards","observedMasks":[44],"labelFr":"Panneau publicitaire rond grand 01"},"Format 540 × 540":{"pixels":[540,540],"MeshSize":{"x":2.69,"y":0.5,"z":2.69,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":36,"normalOpacity":2,"menuPriority":1980100,"alias":"Billboard Round Large 01","category":"Billboards","observedMasks":[36],"labelFr":"Panneau publicitaire rond grand 01"}},"Poster Huge 02":{"Format 1608 × 1224":{"pixels":[1608,1224],"MeshSize":{"x":8.042,"y":0.5,"z":6.112,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Poster Huge 02","category":"Billboards","observedMasks":[44],"labelFr":"Affiche géante 02"}},"Poster Medium 02":{"Format 764 × 344":{"pixels":[764,344],"MeshSize":{"x":2.82,"y":0.5,"z":2.134,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Poster Medium 02","category":"Billboards","observedMasks":[44],"labelFr":"Affiche moyenne 02"}},"Screen 01":{"Format 252 × 388":{"pixels":[252,388],"MeshSize":{"x":1.251,"y":0.608,"z":1.9359,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Screen 01","category":"Billboards","observedMasks":[44],"labelFr":"Écran publicitaire 01"},"Format 256 × 388":{"pixels":[256,388],"MeshSize":{"x":1.251,"y":0.608,"z":1.9359,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Screen 01","category":"Billboards","observedMasks":[44],"labelFr":"Écran publicitaire 01"}},"Sign Frontway Large 01":{"Format 1920 × 488":{"pixels":[1920,488],"MeshSize":{"x":9.6,"y":0.5,"z":2.427,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Sign Frontway Large 01","category":"Billboards","observedMasks":[44],"labelFr":"Enseigne de face grande 01"}},"Sign Frontway Medium 01":{"Format 988 × 252":{"pixels":[988,252],"MeshSize":{"x":4.944,"y":0.5,"z":1.249,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Sign Frontway Medium 01","category":"Billboards","observedMasks":[44,47],"labelFr":"Enseigne de face moyenne 01"}},"Sign Frontway Small 01":{"Format 540 × 140":{"pixels":[540,140],"MeshSize":{"x":2.692,"y":0.5,"z":0.689,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":47,"normalOpacity":2,"menuPriority":1980100,"alias":"Sign Frontway Small 01","category":"Billboards","observedMasks":[47],"labelFr":"Enseigne de face petite 01"}},"Sign Sideway Large 02":{"Format 244 × 1112":{"pixels":[244,1112],"MeshSize":{"x":1.211,"y":0.5,"z":5.552,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":2,"menuPriority":1980100,"alias":"Sign Sideway Large 02","category":"Billboards","observedMasks":[44],"labelFr":"Enseigne latérale grande 02"}},"Wall L":{"Format 1280 × 1920":{"pixels":[1280,1920],"MeshSize":{"x":4.8,"y":1,"z":6.7875,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":1,"menuPriority":1980100,"alias":"Wall L","category":"WallDecor","observedMasks":[44],"labelFr":"Mur L"}},"Wall XL":{"Format 1280 × 1848":{"pixels":[1280,1848],"MeshSize":{"x":9.6,"y":1,"z":13.575,"w":0},"TextureArea":{"x":0,"y":0,"z":1,"w":1},"mask":44,"normalOpacity":1,"menuPriority":1980100,"alias":"Wall XL","category":"WallDecor","observedMasks":[44,47],"labelFr":"Mur XL"}}};
for(const [obj,zones] of Object.entries(measuredCatalog)){
 catalogFamilies.set(obj,'Références relevées');
 built[obj]=Object.fromEntries(Object.entries(zones).map(([z,r])=>[z,[r.MeshSize.x,r.MeshSize.z,...r.pixels,0]]));
}
function catalogReference(obj,zone){return Object.hasOwn(measuredCatalog,obj)&&Object.hasOwn(measuredCatalog[obj],zone)?measuredCatalog[obj][zone]:null}
function catalogReferenceForFrame(f){return catalogReference(f.obj,f.zone)}
