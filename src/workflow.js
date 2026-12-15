'use strict';
// Folder workflow: index PNG headers, decode images only on preview/export, and
// send one composited PNG at a time to the Windows writer.
const sourceFiles=new Map();
const modernCategories=['Alphabet','Beach','Flag','Graffiti','Ground','Industry','Leaf','Misc','Numbers','Parking','Puddles','RoadAssets','RoadMarkings','Stains','Trash','WallDecor'];
const canExport=()=>typeof window.studioChooseExport==='function'&&typeof window.studioWriteEAI==='function'&&typeof window.studioFinishEAI==='function';
function categoryForMode(category){
 if(modernCategories.includes(category))return category;
 if(category==='Billboards')return 'WallDecor';
 if(category==='Cracks')return 'Ground';
 return 'Misc';
}
function suggestedCategory(obj){
 const measured=Object.hasOwn(measuredCatalog,obj)?Object.values(measuredCatalog[obj])[0].category:null;
 return categoryForMode(measured??(/Panneau publicitaire|Borne publicitaire/.test(obj)?'WallDecor':/Façade|Mur|Abribus|Hangar|Bâtiment|Boutique/.test(obj)?'WallDecor':/Sol|Route|Parking|Trottoir|Chaussée/.test(obj)?'Ground':'Misc'));
}
let categoryStamp='';
const categoryMask={WallDecor:4,Ground:1,Stains:1,Graffiti:4,Misc:1,Parking:3,RoadAssets:2,RoadMarkings:2,Industry:4,Beach:1,Leaf:1,Puddles:1,Trash:1};
let importMode='default',importBusy=false,exportBusy=false,stopRequested=false,commonFrame=null, appliedPlacement='fit', changeRows=new Map(), latestReport=null, scene3D=false, importedLotOnly=false, folderIDs=new Set(), forceNextTarget=false, lastDestination='',commonSize=null,lotNormal=false,lotRecipe=null,folderMode='folder',scenePointer=null;
for(const a of assets)a.batch=false;
function bounded(v,min,max,base){return Number.isFinite(v)?limit(v,min,max):base}
optionInit();
function optionInit(){
 options($('#singleCategory'),modernCategories,suggestedCategory(active.frame.obj));
 options($('#lotCategory'),modernCategories,suggestedCategory(active.frame.obj));
 setLotFromActive();
}
function setLotFromActive(){
 const obj=active.frame.obj;
 options($('#lotObj'),objectNames(),obj);
 options($('#lotZone'),zones(obj),active.frame.zone);
 if(!$('#lotZone').value)options($('#lotZone'),zones(obj),zones(obj)[0]);
}
function currentLotFrame(){
 const obj=$('#lotObj').value,zone=$('#lotZone').value;
 const c=custom.find(x=>x.obj===obj&&x.zone===zone);
 return c?{...c}:built[obj]?.[zone]?cfg(obj,zone,built[obj][zone]):null;
}
function chooseFiles(mode){if(importBusy||exportBusy)return;importMode=mode;$('#files').click()}
function chooseFolder(mode='folder'){if(importBusy||exportBusy)return;folderMode=mode;$('#folderFiles').click()}
for(const id of ['footerFiles','batchFiles','import'])$('#'+id).onclick=()=>chooseFiles(id==='batchFiles'||page==='batch'?'batch':'default');
for(const id of ['footerFolder','batchFolder'])$('#'+id).onclick=()=>chooseFolder();
$('#addPngLayer').onclick=()=>chooseFiles('layer');
$('#files').onchange=ev=>{const f=[...ev.target.files], mode=importMode;ev.target.value='';importMode='default';importFiles(f,mode)};
$('#folderFiles').onchange=ev=>{const f=[...ev.target.files], mode=folderMode;ev.target.value='';folderMode='folder';importFiles(f,mode)};
$('#newProject').onclick=()=>{if(!importBusy&&!exportBusy)$('#newDialog').showModal()};
$('#startImage').onclick=()=>{$('#newDialog').close();$('#newImage').click()};
$('#startFolder').onclick=()=>{$('#newDialog').close();chooseFolder('newFolder')};
$('#startBlank').onclick=()=>{$('#newDialog').close();resetProject();go('editor');status('Nouveau projet vierge.')};
$('#newImage').onchange=ev=>{const f=[...ev.target.files];ev.target.value='';importFiles(f,'newImage')};
function releaseImports(){for(const url of sourceFiles.keys())URL.revokeObjectURL(url);sourceFiles.clear();imgCache.clear()}
function resetProject(){releaseImports();assets=[];prev=[];next=[];active=blankAsset();layerIndex=0;zoom=100;texture='color';folderIDs.clear();importedLotOnly=false;commonFrame=null;commonSize=null;lotNormal=false;lotRecipe=null;changeRows.clear();latestReport=null;appliedPlacement='fit';$('#lotPlacement').value='fit';$('#lotOpacity').value='100';$('#lotW').value='';$('#lotH').value='';$('#batchSearch').value='';$('#quickSearch').value='';$('#gallerySearch').value='';$('#lotCategory').value='Misc';setLotFromActive()}
const fileAligned=f=>f.pw%4===0&&f.ph%4===0;
function normalizeFrame(f){if(fileAligned(f))return {...f};return {...f,pw:4*Math.ceil(f.pw/4),ph:4*Math.ceil(f.ph/4),padding:{w:f.pw,h:f.ph}}}
function sizeText(f){return f.pw+' × '+f.ph}
const uvKeys=['x','y','z','w'], fullUV={x:0,y:0,z:1,w:1};
const uvGood=u=>u&&uvKeys.every(k=>Number.isFinite(u[k])&&u[k]>=0&&u[k]<=1)&&u.x<u.z&&u.y<u.w;
const dimensionOk=n=>Number.isFinite(n)&&n>0&&n<=100;
function recipeFields(d){
 const obj=x=>x&&typeof x==='object'&&!Array.isArray(x);
 if(!obj(d)||!['Float','Vector','UiPriority','prefabIdentifierInfos'].some(k=>Object.hasOwn(d,k)))throw Error('Aucun réglage EAI reconnu dans ce fichier');
 const result={};
 const validName=k=>k.length>0&&encoder.encode(k).length<=512&&k.trim()===k&&!/[\u0000-\u001f\u007f]/.test(k);
 for(const k of ['Float','Vector'])if(Object.hasOwn(d,k)){
  if(!obj(d[k])||Object.keys(d[k]).length>256)throw Error('Bloc '+k+' invalide');
  for(const [name,v] of Object.entries(d[k])){
   if(!validName(name)||(k==='Float'?!Number.isFinite(v):!obj(v)||!Object.keys(v).length||Object.keys(v).some(k=>!uvKeys.includes(k)||!Number.isFinite(v[k]))))throw Error('Valeur EAI invalide : '+name);
  }result[k]=d[k];
 }
 const ts=result.Vector?.colossal_MeshSize,bounds=result.Vector?.colossal_TextureArea,fl=result.Float||{},priority=d.UiPriority??fl.UiPriority;
 if(ts&&['x','y','z'].some(k=>ts[k]!==undefined&&!dimensionOk(ts[k])))throw Error('Cotes en mètres invalides dans la recette');
 if(bounds&&!uvGood(bounds))throw Error('Zone de texture non valide dans la recette');
 if(fl.colossal_DecalLayerMask!==undefined&&(!Number.isInteger(fl.colossal_DecalLayerMask)||fl.colossal_DecalLayerMask<0||fl.colossal_DecalLayerMask>63))throw Error('Masque de projection inconnu');
 if(fl._DrawOrder!==undefined&&(!Number.isInteger(fl._DrawOrder)||fl._DrawOrder< -170||fl._DrawOrder>200))throw Error('Ordre de superposition hors limites');
 if(priority!==undefined&&(!Number.isInteger(priority)||priority< -2147483648||priority>2147483647))throw Error('Priorité du menu invalide');
 if(Object.hasOwn(d,'UiPriority'))result.UiPriority=d.UiPriority;
 if(Object.hasOwn(d,'prefabIdentifierInfos')){
  const a=d.prefabIdentifierInfos;
  if(!Array.isArray(a)||a.length>128||a.some(x=>!obj(x)||!['m_Name','m_Type'].every(k=>typeof x[k]==='string'&&validName(x[k]))))throw Error('Anciens identifiants invalides');
  result.prefabIdentifierInfos=a.map(x=>({m_Name:x.m_Name,m_Type:x.m_Type}));
 }
 return result;
}
function cleanMaterial(raw){
 const m=vprops();
 for(const k of ['opacity','order','surfaces','channels'])if(Number.isFinite(raw?.[k]))m[k]=raw[k];
 m.opacity=limit(m.opacity,0,100);m.order=limit(Math.round(m.order),-170,200);m.surfaces=limit(Math.round(m.surfaces),0,63);
 m.maskExplicit=Boolean(raw?.maskExplicit);m.orderExplicit=Boolean(raw?.orderExplicit);
 if(dimensionOk(raw?.depth))m.depth=raw.depth;
 if(uvGood(raw?.uv))m.uv=Object.fromEntries(uvKeys.map(k=>[k,raw.uv[k]]));
 if(Number.isSafeInteger(raw?.uiPriority))m.uiPriority=raw.uiPriority;
 if(raw?.recipe){m.recipe=recipeFields(raw.recipe);m.recipeName=String(raw.recipeName||'decal.json').slice(0,150)}
 m.oldName=String(raw?.oldName||'').trim().slice(0,200);
 return m;
}
function applyRecipe(recipe,name){
 const m=active.mat,fl=recipe.Float||{},v=recipe.Vector||{},sz=v.colossal_MeshSize;
 stamp();m.recipe=recipe;m.recipeName=name;m.depth=sz?.y??null;m.uv=v.colossal_TextureArea??null;m.uiPriority=recipe.UiPriority??fl.UiPriority??null;
 if(sz?.x)active.frame.mw=sz.x;if(sz?.z)active.frame.mh=sz.z;
 if(sz?.x||sz?.z)active.frame={...active.frame,obj:libre,zone:'Cadre libre',demo:false};
 if(fl.colossal_DecalLayerMask!==undefined){m.surfaces=fl.colossal_DecalLayerMask;m.maskExplicit=true}
 if(fl._DrawOrder!==undefined){m.order=fl._DrawOrder;m.orderExplicit=true}
 update();status('Réglages importés : '+name+'. Le PNG est inchangé.');
}
$('#importRecipe').onclick=()=>$('#recipeFile').click();
function combineEAIRecipes(files){
 let material=null,prefab=null;
 for(const d of files){
  if(d?.Components&&typeof d.Components==='object'&&!Array.isArray(d.Components)){
   if(prefab)throw Error('Choisis un seul Prefab.json');
   prefab=d.Components;
  }else{
   if(material)throw Error('Choisis un seul Material.json');
   if(d?.MaterialName&&d.MaterialName!=='DefaultDecal')throw Error('Seul le matériau DefaultDecal est pris en charge');
   material=recipeFields(d);
  }
 }
 if(!material&&!prefab)throw Error('Aucun réglage EAI reconnu dans ce fichier');
 const merged={...(material||{})};
 if(prefab){
  const u=prefab['Game.Prefabs.UIObject'],o=prefab['Game.Prefabs.ObsoleteIdentifiers'];
  if(u?.m_Priority!==undefined)merged.UiPriority=u.m_Priority;
  if(o?.PrefabIdentifiers!==undefined)merged.prefabIdentifierInfos=o.PrefabIdentifiers;
 }
 return recipeFields(merged);
}
$('#recipeFile').onchange=async ev=>{
 const files=[...ev.target.files],target=active.id;ev.target.value='';if(!files.length)return;
 try{
  if(files.length>2)throw Error('Choisis un Material.json et, au besoin, un Prefab.json');
  if(files.some(f=>f.size>256*1024))throw Error('Fichier JSON de plus de 256 Ko');
  const d=combineEAIRecipes(await Promise.all(files.map(async f=>JSON.parse(await f.text()))));
  if(active.id!==target)throw Error('Le décalque actif a changé');
  applyRecipe(d,files.map(f=>f.name).join(' + '));
 }catch(err){status('Recette non importée : '+stringifyError(err))}
};
$('#clearRecipe').onclick=()=>{stamp();active.mat.recipe=null;active.mat.recipeName='';update();status('Recette retirée. Les réglages visibles restent en place.')};
$('#normalize').onclick=$('#fix').onclick=()=>{if(!validFrame(active.frame)||fileAligned(active.frame))return;stamp();const old=sizeText(active.frame);active.frame=normalizeFrame(active.frame);update();status(old+' → '+sizeText(active.frame)+' px : ajout de pixels transparents.')};
for(const [id,k,min,max,store] of [
 ['marginText','margin',0,20,()=>active.frame],['scaleText','scale',10,200,current],['opacityText','opacity',0,100,()=>active.mat],['orderText','order',-170,200,()=>active.mat]
]){
 const input=$('#'+id);input.onchange=()=>{const dest=store(),value=input.valueAsNumber;if(dest&&Number.isFinite(value)){stamp();dest[k]=limit(Math.round(value),min,max);if(k==='order')dest.orderExplicit=true}input.value=dest?.[k]??0;update()};
 input.onkeydown=ev=>{if(ev.key==='Enter'){ev.preventDefault();input.blur()}};
}
$('#order').addEventListener('input',()=>{active.mat.orderExplicit=true});
$('#depth').onchange=ev=>{const n=ev.target.valueAsNumber;if(!dimensionOk(n)){ev.target.value=active.mat.depth??0.0025;status('Profondeur : choisis une valeur entre 0 et 100 m, strictement positive.');return}stamp();active.mat.depth=n;update()};
$('#uiPriority').onchange=ev=>{const n=ev.target.valueAsNumber;if((!Number.isInteger(n)||n< -2147483648||n>2147483647)){ev.target.value=active.mat.uiPriority??0;status('Priorité du menu : saisis un nombre entier.');return}stamp();active.mat.uiPriority=n;update()};
$('#oldName').onchange=ev=>{stamp();active.mat.oldName=ev.target.value.trim();update()};
const uvInputs=['uvX1','uvY1','uvX2','uvY2'];
for(const id of uvInputs)$('#'+id).onchange=()=>{
 const uv=Object.fromEntries(uvKeys.map((k,i)=>[k,$('#'+uvInputs[i]).valueAsNumber/100]));
 if(!uvGood(uv)){status('Zone de texture : le début doit précéder la fin sur chaque axe.');update();return}
 stamp();active.mat.uv=uv;update();
};
$('#uvReset').onclick=()=>{stamp();active.mat.uv={...fullUV};update()};

let uvDrawing=false,uvDrag=null;
function uvOutline(uv=active.mat.uv||fullUV){
 const box=$('#uvOverlay');box.hidden=!uvDrawing||scene3D;
 box.style.left=(uv.x*100)+'%';box.style.bottom=(uv.y*100)+'%';box.style.width=((uv.z-uv.x)*100)+'%';box.style.height=((uv.w-uv.y)*100)+'%';
 place.dataset.uv=String(uvDrawing&&!scene3D);
 $('#uvDraw').setAttribute('aria-pressed',String(uvDrawing&&!scene3D));
}
const uvPoint=ev=>{const b=place.getBoundingClientRect();return {x:limit((ev.clientX-b.left)/b.width,0,1),y:limit((b.bottom-ev.clientY)/b.height,0,1)}};
const uvArea=(a,b)=>({x:Math.min(a.x,b.x),y:Math.min(a.y,b.y),z:Math.max(a.x,b.x),w:Math.max(a.y,b.y)});
$('#uvDraw').onclick=()=>{if(scene3D)$('#view3D').click();uvDrawing=!uvDrawing;uvOutline();status(uvDrawing?'Trace un rectangle dans le grand cadre pour délimiter la zone de texture.':'Placement du calque rétabli.')};
place.addEventListener('pointerdown',ev=>{if(!uvDrawing||scene3D||ev.button!==0)return;ev.preventDefault();ev.stopImmediatePropagation();uvDrag={point:uvPoint(ev),id:ev.pointerId};place.setPointerCapture(ev.pointerId)},true);
place.addEventListener('pointermove',ev=>{if(uvDrag?.id===ev.pointerId)uvOutline(uvArea(uvDrag.point,uvPoint(ev)))},true);
place.addEventListener('pointerup',ev=>{if(uvDrag?.id!==ev.pointerId)return;const uv=uvArea(uvDrag.point,uvPoint(ev));uvDrag=null;if(uv.z-uv.x>.01&&uv.w-uv.y>.01){stamp();active.mat.uv=uv;update()}else uvOutline()},true);
for(const ev of ['pointercancel','lostpointercapture'])place.addEventListener(ev,()=>{uvDrag=null;uvOutline()});
const setSelected=setActive;
setActive=function(a,p='editor'){uvDrawing=false;setSelected(a,p)};
$('[data-pane="pose"]').addEventListener('click',()=>{uvDrawing=false;uvOutline()});
$('[data-pane="settings"]').addEventListener('click',()=>{uvDrawing=false;uvOutline()});
function sourceFromHeader(f,width,height){
 const url=URL.createObjectURL(f);sourceFiles.set(url,f);
 return {name:f.name.replace(/\.png$/i,''),cat:'Importés',glyph:'PNG',srcW:width,srcH:height,alpha:'démo',url,relativePath:f.webkitRelativePath||f.name};
}
importFiles=async function(files,mode='default'){
 if(importBusy||exportBusy)return;
 importBusy=true;const pngs=[...files].filter(f=>/\.png$/i.test(f.name));let good=0,bad=0;
 const isNew=mode==='newFolder'||mode==='newImage',isFolder=mode==='folder'||mode==='newFolder';
 const candidates=mode==='layer'?pngs.slice(0,Math.max(0,30-active.layers.length)):pngs.slice(0,1000);
 try{
  const verified=[];
  for(const f of candidates){try{
    if(f.size>40*1024*1024||f.size<33)throw Error('PNG trop grand ou incomplet');
    const head=new Uint8Array(await f.slice(0,33).arrayBuffer());
    if(![137,80,78,71,13,10,26,10].every((v,i)=>head[i]===v)||String.fromCharCode(...head.slice(12,16))!=='IHDR')throw Error('PNG invalide');
    const d=new DataView(head.buffer),w=d.getUint32(16),h=d.getUint32(20);
    if(!(w&&h)||w>8192||h>8192||w*h>32_000_000)throw Error('Résolution source trop grande');
    verified.push({f,w,h});
   }catch{bad++}
   if((verified.length+bad)%40===0){status('Lecture : '+(verified.length+bad)+' / '+candidates.length+' PNG');await new Promise(r=>setTimeout(r,0))}
  }
  if(verified.length&&isNew)resetProject();
  if(verified.length&&isFolder){importedLotOnly=true;folderIDs=new Set();for(const a of assets)a.batch=false;changeRows.clear();if(!commonFrame)setLotFromActive()}
  for(const {f,w,h} of verified){
   if(mode!=='layer'&&assets.length>=1000){bad++;continue}
   const source=sourceFromHeader(f,w,h);
   if(mode==='layer'||(mode==='default'&&candidates.length===1&&!active.source)){
     const blank=!active.source;
     if(!blank)stamp();
     active.layers.push(layer(source));layerIndex=active.layers.length-1;
     if(blank){active.source=source;active.name=source.name;active.cat=source.cat;active.batch=true;assets.push(active);if(active.frame.obj===libre&&active.frame.pw===1024&&active.frame.ph===512&&!prev.length)active.frame=freeFrame(w,h);if(importedLotOnly)folderIDs.add(active.id)}
   }else{
    const a=make(source);assets.push(a);if(importedLotOnly)folderIDs.add(a.id);if(mode!=='batch'&&!isFolder&&candidates.length===1){active=a;layerIndex=0}
   }good++;
  }
  if(good&&isFolder&&assets.every(a=>a!==active))active=assets.find(a=>folderIDs.has(a.id))||active;
  if(good&&(isFolder||mode==='batch'||(mode==='default'&&candidates.length>1)))go('batch');else if(good)go('editor');else update();
  status(good+' PNG importé(s)'+(bad?' · '+bad+' illisible(s) ou hors limites':'')+(pngs.length>candidates.length?' · '+(pngs.length-candidates.length)+' au-delà de la limite':'')+(files.length>pngs.length?' · fichiers non PNG ignorés':''));
 }finally{importBusy=false}
};
$('#renameAsset').onchange=ev=>{if(!ev.currentTarget.value.trim()){ev.currentTarget.value=active.name;return}stamp();active.name=ev.currentTarget.value.trim().slice(0,96);update()};
const priorUpdate=update;
update=function(){
 priorUpdate();const e=$('#renameAsset');if(document.activeElement!==e)e.value=active.name;
 const m=active.mat, f=active.frame;
 const write=(id,value)=>{const el=$('#'+id);if(document.activeElement!==el)el.value=value};
 const key=active.id+'|'+f.obj; if(key!==categoryStamp){categoryStamp=key;$('#singleCategory').value=suggestedCategory(f.obj)}
 const invalid=!fileAligned(f);
 $('#sizeAlert').hidden=!invalid;
 $('#sizeWarning').textContent=invalid?'Attention : largeur et hauteur doivent être des multiples de 4 pour EAI. '+sizeText(f)+' → '+sizeText(normalizeFrame(f))+' px.':'';
 $('#fix').hidden=!invalid;
 $('#nativeOne').hidden=!canExport();
 $('#nativeOne').disabled=exportBusy||invalid||!active.layers.some(x=>x.visible)||!validFrame(f);
 $('#addLayer').disabled=!current();for(const id of ['fit','cover','center','rotate','scale','scaleText','dx','dy'])$('#'+id).disabled=!current();
 place.dataset.draggable=String(Boolean(current()?.visible)&&!scene3D);
 const measured=catalogReferenceForFrame(f);
 write('depth',m.depth??measured?.MeshSize.y??0.0025);write('uiPriority',m.uiPriority??measured?.menuPriority??(isBillboardReferenceFrame(f)?99999999:0));write('oldName',m.oldName||'');
 const uv=m.uv||measured?.TextureArea||fullUV;uvKeys.forEach((k,i)=>write(uvInputs[i],Number((uv[k]*100).toFixed(6))));
 $('#recipeInfo').textContent=m.recipe?'Recette : '+m.recipeName+'. Options techniques conservées ; les fichiers de texture ne sont pas repris.':'Réutilise les réglages d’un décalque existant, sans changer l’image.';
 $('#clearRecipe').hidden=!m.recipe;uvOutline();
 if(scene3D)$('#placementHint').textContent='Support 3D simplifié · glisse pour tourner ou utilise les curseurs';
};
$('#view3D').onclick=()=>{scene3D=!scene3D;$('#view3D').setAttribute('aria-pressed',String(scene3D));$('#stage').classList.toggle('mode3d',scene3D);$('#stage3DControls').hidden=!scene3D;$('#stageTitle').textContent=scene3D?'Aperçu 3D · support simplifié':'Plan de travail 2D';update()};
const sync3D=()=>{$('#plate').style.setProperty('--yaw',$('#yaw3d').value+'deg');$('#plate').style.setProperty('--pitch',$('#pitch3d').value+'deg')};
$('#yaw3d').oninput=sync3D;$('#pitch3d').oninput=sync3D;
place.addEventListener('pointerdown',ev=>{if(!scene3D||ev.button!==0)return;ev.preventDefault();scenePointer={id:ev.pointerId,x:ev.clientX,y:ev.clientY,yaw:Number($('#yaw3d').value),pitch:Number($('#pitch3d').value)};place.setPointerCapture(ev.pointerId);place.classList.add('dragging')});
place.addEventListener('pointermove',ev=>{if(!scenePointer||scenePointer.id!==ev.pointerId)return;$('#yaw3d').value=limit(scenePointer.yaw+(ev.clientX-scenePointer.x)*.45,-75,75);$('#pitch3d').value=limit(scenePointer.pitch-(ev.clientY-scenePointer.y)*.45,-60,60);sync3D()});
for(const event of ['pointerup','pointercancel','lostpointercapture'])place.addEventListener(event,()=>{scenePointer=null;place.classList.remove('dragging')});
$('#reset3d').onclick=()=>{$('#yaw3d').value=-24;$('#pitch3d').value=15;sync3D()};
$('#lotObj').onchange=ev=>{const z=zones(ev.target.value);options($('#lotZone'),z,z[0]);$('#lotCategory').value=suggestedCategory(ev.target.value);};
const lotAssets=()=>importedLotOnly?assets.filter(a=>folderIDs.has(a.id)):assets;
function lotSelection(){return lotAssets().filter(a=>a.batch&&a.layers.some(l=>l.visible))}
function frameForLot(a){
 let f={...(commonFrame||a.frame)};
 if(commonSize){f={...f,...commonSize};delete f.padding;delete f.legacyInset}
 if(lotRecipe){f.mw=lotRecipe.mw;f.mh=lotRecipe.mh}
 return lotNormal?normalizeFrame(f):f;
}
function assetForLot(a){
 const out=snapshotAsset(a);out.frame=frameForLot(a);
 if(commonFrame||commonSize)out.layers=out.layers.map(l=>({...l,mode:appliedPlacement,scale:100,x:0,y:0,angle:0}));
 if(lotRecipe)out.mat={...out.mat,...lotRecipe.mat};
 out.mat.opacity=bounded(Number($('#lotOpacity').value),0,100,100);
 return out;
}
function updateBatchSummary(){
 const all=lotSelection(),c=commonFrame,bad=all.filter(a=>!fileAligned(frameForLot(a))).length;
 $('#selectionCount').textContent=all.length+' sélectionné(s) / '+lotAssets().length;
 $('#batchInfo').textContent=(c?'Gabarit commun : '+c.obj+' · '+c.zone+'. ':commonSize?'Taille commune : '+sizeText(commonSize)+' px. ':'Aucun gabarit commun. ')+(lotRecipe?'Recette du lot : '+lotRecipe.mat.recipeName+'. ':'')+all.length+' PNG à traiter.';
 $('#exportBatch').disabled=exportBusy||!all.length||all.length>30;
 $('#launchBatch').disabled=exportBusy||Boolean(bad)||!all.length||!canExport();
 $('#lotAlert').hidden=!bad;$('#lotWarning').textContent=bad+' sortie(s) hors multiples de 4. Normaliser ajoute des pixels transparents sans rogner.';
 $('#clearLotRecipe').hidden=!lotRecipe;
 $('#stopBatch').hidden=!exportBusy;
 $('#selectAll').textContent=lotAssets().length&&lotAssets().every(a=>a.batch)?'Tout désélectionner':'Tout sélectionner';
}
const initBatch=paintBatch;
paintBatch=function(){
 const body=$('#batchRows'),q=$('#batchSearch').value.toLowerCase();body.replaceChildren();
 const frag=document.createDocumentFragment();
 for(const a of lotAssets()){if(![a.name,a.source.relativePath||''].join(' ').toLowerCase().includes(q))continue;
  const tr=e('tr'),ck=e('input'),cell=e('td'),label=e('td','batchName'),img=e('img','batchThumb');
  ck.type='checkbox';ck.checked=a.batch;ck.disabled=exportBusy;ck.setAttribute('aria-label','Inclure '+a.name);ck.onchange=()=>{a.batch=ck.checked;updateBatchSummary()};cell.append(ck);
  img.alt='';img.loading='lazy';img.decoding='async';img.src=srcURL(a.source);label.title=a.source.relativePath||a.name;const name=e('span',null,a.name);name.setAttribute('data-no-i18n','');label.append(img,name);
  const result=changeRows.get(a.id);
  tr.append(cell,label,e('td',null,a.source.srcW+' × '+a.source.srcH),e('td','batchState '+(result?.type||''),result?.text||(sizeText(frameForLot(a))+' px'+(!fileAligned(frameForLot(a))?' · à normaliser':''))));
  tr.dataset.assetId=a.id;frag.append(tr);
 }
 body.append(frag);updateBatchSummary();
 $('#newDestination').hidden=!canExport();$('#newDestination').disabled=exportBusy;
 $('#nativeNotice').textContent=canExport()?(lastDestination&&!forceNextTarget?'Destination en cours : '+lastDestination+'. ':'')+'Format du nouvel importeur EAI. Rien n’est écrasé ; à essayer en jeu.':'L’export dans un dossier et le lot EAI sont disponibles depuis le .exe Windows. Ici, le ZIP PNG reste disponible jusqu’à 30 éléments.';
 $('#report').hidden=!latestReport;
};
const priorGo=go;
go=function(p){if(p==='batch'){const obj=$('#lotObj').value||active.frame.obj,z=$('#lotZone').value;options($('#lotObj'),objectNames(),obj);const zs=zones(obj);options($('#lotZone'),zs,zs.includes(z)?z:zs[0])}priorGo(p)};
$('#batchSearch').oninput=paintBatch;
$('#selectAll').onclick=()=>{if(exportBusy)return;const list=lotAssets(),v=!list.every(a=>a.batch);for(const a of list)a.batch=v;paintBatch()};
$('#applyLotTemplate').onclick=()=>{
 if(exportBusy)return;
 const f=currentLotFrame();if(!f||!validFrame(f)){status('Choisis un gabarit, ou conserve les dimensions individuelles.');return}
 commonSize=null;lotNormal=false;commonFrame={...f};appliedPlacement=$('#lotPlacement').value;changeRows.clear();paintBatch();
 status('Gabarit de lot prêt : '+f.obj+' · '+f.zone);
};
$('#lotPlacement').onchange=()=>{appliedPlacement=$('#lotPlacement').value;updateBatchSummary()};
$('#lotNormalize').onclick=()=>{lotNormal=true;changeRows.clear();paintBatch();status('Dimensions de sortie EAI normalisées, sans modifier les sources.')};
$('#lotSize').onclick=()=>{const pw=$('#lotW').valueAsNumber,ph=$('#lotH').valueAsNumber;if(!validFrame({pw,ph,mw:1,mh:1})){status('Saisis une largeur et une hauteur entières de 1 à 4 096 px.');return}commonSize={pw,ph};lotNormal=false;changeRows.clear();paintBatch()};
$('#keepSizes').onclick=()=>{commonFrame=null;commonSize=null;lotNormal=false;changeRows.clear();paintBatch();status('Dimensions individuelles rétablies.')};
$('#lotRecipe').onclick=()=>{if(!active.mat.recipe){status('Importe d’abord les réglages EAI dans les fonctions avancées de l’éditeur.');return}const a=snapshotAsset(active);lotRecipe={mw:a.frame.mw,mh:a.frame.mh,mat:{...a.mat,oldName:'',recipe:{...a.mat.recipe,prefabIdentifierInfos:[]}}};changeRows.clear();paintBatch();status('Recette appliquée au lot. Les anciens noms de sauvegarde restent propres à chaque décalque.')};
$('#clearLotRecipe').onclick=()=>{lotRecipe=null;changeRows.clear();paintBatch()};
function nativeRequest(a,bin,category,forLot){
 const f=a.frame,m=a.mat,example=isBillboardReferenceFrame(f);
 const measured=catalogReferenceForFrame(f),fallback=categoryMask[category]??1;
 const r={name:a.name,width:f.pw,height:f.ph,metersX:f.mw,metersZ:f.mh,mask:m.maskExplicit?m.surfaces:measured?.mask??(example?36:fallback),order:m.order,png:bin};
 if(m.recipe||measured||example)r.recipe={...m.recipe,Float:{...(measured||example?{_NormalOpacity:measured?.normalOpacity??2}:{}),...m.recipe?.Float}};
 const depth=m.depth??measured?.MeshSize.y,uv=m.uv??measured?.TextureArea,priority=m.uiPriority??measured?.menuPriority??(example?99999999:null);
 if(depth!=null)r.metersY=depth;if(uv)r.textureArea=uv;if(priority!=null)r.uiPriority=priority;
 if(m.oldName){
  const imported=m.recipe?.prefabIdentifierInfos??[];
  r.prefabIdentifierInfos=[...imported.filter(x=>x.m_Name!==m.oldName),{m_Name:m.oldName,m_Type:'StaticObjectPrefab'}];
 }
 return r;
}
async function encodeData(blob){const url=await readLocal(blob);return url.slice(url.indexOf(',')+1)}
function paintResult(a,type,msg){changeRows.set(a.id,{type,text:msg});const row=$('#batchRows').querySelector('[data-asset-id="'+a.id+'"] .batchState');if(row){row.className='batchState '+type;row.textContent=msg;row.title=msg}}
function stringifyError(x){return typeof x==='string'?x:x?.message||String(x)}
function setRunLock(busy,progressMax){
 exportBusy=busy;
 for(const id of ['lotObj','lotZone','lotCategory','lotPlacement','lotOpacity','applyLotTemplate','batchFolder','batchFiles','selectAll','nativeOne','openProject','saveProject','newProject','lotSize','keepSizes','lotNormalize','lotRecipe','clearLotRecipe','lotW','lotH','singleCategory'])$('#'+id).disabled=busy;
 $('#lotProgress').hidden=!busy;
 if(busy){$('#lotProgress').max=progressMax;$('#lotProgress').value=0}
 if(page==='batch')paintBatch();else update();
}
async function runNative(entries,category,lot){
 if(exportBusy||!entries.length||!canExport())return;
 const format='modern';
 stopRequested=false;
 let target=null,done=0,errors=[],opening='';
 setRunLock(true,entries.length);
 try{
  target=await window.studioChooseExport(category,forceNextTarget,format);if(target?.path){forceNextTarget=false;lastDestination=target.path}if(!target?.path){status('Export annulé : aucun dossier sélectionné.');return}
  for(const a of entries){if(stopRequested)break;
   try{const b64=await encodeData(await png(a));const r=await window.studioWriteEAI(nativeRequest(a,b64,category,lot));done++;paintResult(a,'done','✓ '+r.name)}
   catch(error){const message=stringifyError(error);errors.push({file:a.name,error:message});paintResult(a,'error',message)}
   $('#lotProgress').value=done+errors.length;
   status('Export : '+(done+errors.length)+' / '+entries.length);
   await new Promise(r=>setTimeout(r,0));
  }
 }catch(error){errors.push({file:'Destination',error:stringifyError(error)})}
 finally{
  if(target?.path){
    try{await window.studioFinishEAI()}catch(error){opening=stringifyError(error)}
    latestReport={format,category,target:target.path,requested:entries.length,exported:done,failed:errors.length,notRun:Math.max(0,entries.length-done-errors.length),stopped:stopRequested,errors,openError:opening};
  }
  setRunLock(false,0);
  if(target?.path||errors.length){
   const onlyError=errors.length===1&&done===0?' · '+errors[0].error:'';
   status(done+' sur '+entries.length+' exporté(s) · '+errors.length+' erreur(s)'+(stopRequested?' · arrêté':'')+(opening?' · dossier : '+target.path:onlyError));
  }
 }
}
$('#launchBatch').onclick=()=>{const a=lotSelection().map(assetForLot);if(a.some(x=>!fileAligned(x.frame)))return;runNative(a,$('#lotCategory').value,true)};
$('#nativeOne').onclick=()=>{const f=active.frame, cat=$('#singleCategory').value;runNative([snapshotAsset(active)],cat,false)};
$('#newDestination').onclick=()=>{forceNextTarget=true;lastDestination='';paintBatch();status('Un nouveau dossier sera demandé au prochain export.');};
$('#stopBatch').onclick=()=>{stopRequested=true;status('Arrêt demandé : le fichier en cours sera terminé')};
$('#report').onclick=()=>{if(latestReport)saveURL(new Blob([JSON.stringify(latestReport,null,2)],{type:'application/json'}),'Decal-Labs-bilan-export.json')};
$('#exportBatch').onclick=async()=>{
 if(exportBusy)return;
 const a=lotSelection().map(assetForLot);if(!a.length||a.length>30)return;
 setRunLock(true,a.length);stopRequested=false;const files=[],errs=[];
 try{for(const [x,n] of names(a)){if(stopRequested)break;try{files.push(['PNG/'+n,new Uint8Array(await (await png(x)).arrayBuffer())])}catch(e){errs.push({file:n,error:stringifyError(e)})}$('#lotProgress').value=files.length+errs.length}
 const done=files.length;if(done){files.push(['bilan.json',encoder.encode(JSON.stringify({done,errors:errs},null,2))]);saveURL(zip(files),'Decal-Labs-Lot-PNG.zip')}
 status(done+' exporté(s) · '+errs.length+' erreur(s)');
 }finally{setRunLock(false,0)}
};
$('#showPlan').onclick=()=>{
 const prefix='Decals';
 const docs='_BaseColorMap.png, Material.json, Prefab.json*, icon.png';
 $('#tree').textContent=names(lotSelection().map(assetForLot)).map(([a])=>prefix+'/'+$('#lotCategory').value+'/'+a.name+'/\n  '+docs).join('\n');
 $('#dialog').showModal();
};
$('#saveProject').onclick=async()=>{
 try{
  if(exportBusy||importBusy)return;
  const snapshots=assets.map(snapshotAsset),converted=new Map();
  let budget=0;for(const a of snapshots)for(const s of [a.source,...a.layers.map(l=>l.source)]){if(s?.url?.startsWith('blob:')){const f=sourceFiles.get(s.url);if(!f)throw Error('PNG source indisponible');budget+=f.size}}
  if(budget>95*1024*1024){saveURL(new Blob([JSON.stringify({format:'cs2-studio-lot-recipe',custom,frame:commonFrame,commonSize,lotNormal,lotRecipe,category:$('#lotCategory').value,placement:appliedPlacement,opacity:bounded(Number($('#lotOpacity').value),0,100,100)})],{type:'application/json'}),'Decal-Labs-recette-lot.json');status('Lot volumineux : recette enregistrée sans recopier les PNG.');return}
  async function pack(s){if(!s?.url?.startsWith('blob:'))return s;if(!converted.has(s.url))converted.set(s.url,await readLocal(sourceFiles.get(s.url)));return {...s,url:converted.get(s.url)}}
  const out=[];for(const a of snapshots){a.source=await pack(a.source);for(const l of a.layers)l.source=await pack(l.source);out.push(a)}
  saveURL(new Blob([JSON.stringify({...projectData(),assets:out})],{type:'application/json'}),'Decal-Labs.projet.json');status('Projet enregistré avec les PNG importés');
 }catch(e){status('Sauvegarde impossible : '+stringifyError(e))}
};
const priorLoadProject=loadProject;
loadProject=function(data){
 if(data?.format!=='cs2-studio-lot-recipe'){priorLoadProject(data);importedLotOnly=false;folderIDs.clear();commonFrame=null;commonSize=null;lotNormal=false;lotRecipe=null;changeRows.clear();setLotFromActive();return}
 const f=data.frame?cleanFrame(data.frame):null;
 if(typeof data.category!=='string')throw Error('Catégorie de recette invalide');
 if(!Array.isArray(data.custom)||data.custom.length>100)throw Error('Gabarits de recette invalides');
 custom=data.custom.map(cleanFrame);commonFrame=f;
 const dims=data.commonSize;commonSize=dims&&validFrame({...dims,mw:1,mh:1})?{pw:dims.pw,ph:dims.ph}:null;lotNormal=Boolean(data.lotNormal);
 const r=data.lotRecipe;lotRecipe=r&&dimensionOk(r.mw)&&dimensionOk(r.mh)&&r.mat?.recipe?{mw:r.mw,mh:r.mh,mat:cleanMaterial(r.mat)}:null;
 if(f){options($('#lotObj'),objectNames(),f.obj);options($('#lotZone'),zones(f.obj),f.zone)}
 $('#lotCategory').value=categoryForMode(data.category);
 appliedPlacement=data.placement==='cover'?'cover':'fit';$('#lotPlacement').value=appliedPlacement;
 $('#lotOpacity').value=bounded(Number(data.opacity),0,100,100);
 go('batch');status('Recette chargée. Réimporte les PNG et vérifie la sélection.');
};
update();
