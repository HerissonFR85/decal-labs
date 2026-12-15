'use strict';
const $=q=>document.querySelector(q), $$=q=>[...document.querySelectorAll(q)];
const limit=(n,min,max)=>Math.max(min,Math.min(max,n));
const libre='Sans gabarit';
let custom=[], nextId=0;
const vprops=()=>({opacity:100,metal:0,gloss:45,relief:100,surfaces:1,channels:15,order:0,preset:'Peinture',depth:null,uv:null,uiPriority:null,recipe:null,recipeName:'',oldName:''});
function layer(s){return {source:s,visible:true,scale:100,x:0,y:0,angle:0,mode:'fit'}}
function cfg(obj,zone,val,demo=true){return {obj,zone,mw:val[0],mh:val[1],pw:val[2],ph:val[3],margin:val[4],demo}}
function freeFrame(w=1024,h=512){const k=Math.min(1,4096/Math.max(w,h)),pw=Math.max(1,Math.round(w*k)),ph=Math.max(1,Math.round(h*k));return cfg(libre,'Cadre libre',[limit(w/100,.01,100),limit(h/100,.01,100),pw,ph,0],false)}
function make(s){return {id:++nextId,name:s.name,cat:s.cat,source:s,frame:freeFrame(s.srcW,s.srcH),mat:vprops(),layers:[layer(s)],favorite:false,batch:true}}
function blankAsset(){return {id:++nextId,name:'Nouveau décalque',cat:'Importés',source:null,frame:freeFrame(),mat:vprops(),layers:[],favorite:false,batch:false}}
let assets=[], active=blankAsset(), layerIndex=0, page='editor', prev=[], next=[], zoom=100, safe=true, texture='color', bgIndex=0, favorite=false, drawVersion=0, pointer=null;
const current=()=>active.layers[layerIndex]||active.layers[0];
const selection=()=>[...assets.filter(a=>a.batch)];
const e=(tag,cls,txt)=>{const a=document.createElement(tag);if(cls)a.className=cls;if(txt!==undefined)a.textContent=txt;return a};
const button=(txt,fn,cls)=>{const b=e('button',cls,txt);b.type='button';b.onclick=fn;return b};
const status=t=>{$('#status').textContent=t};
const saveURL=(blob,name)=>{const href=URL.createObjectURL(blob), a=e('a');a.href=href;a.download=name;document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(href),30000)};
const slug=s=>(s.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replace(/[^a-z0-9]+/g,'-').replace(/^-|-$/g,'')||'decalque').slice(0,80);
const filename=a=>slug(a.name)+'-'+a.frame.pw+'x'+a.frame.ph+'.png';
// Source objects are immutable: imports create new ones, commands only edit placements.
function snapshotAsset(a){
 return {...a,frame:{...a.frame},mat:{...a.mat},layers:a.layers.map(l=>({...l}))};
}
function stamp(){prev.push({id:active.id,a:snapshotAsset(active)});if(prev.length>30)prev.shift();next=[]}
function history(a,b){if(!a.length)return;const x=a.pop(),i=assets.findIndex(y=>y.id===x.id),old=i<0?(active.id===x.id?active:null):assets[i];if(!old)return;b.push({id:old.id,a:snapshotAsset(old)});if(i>=0)assets[i]=x.a;active=x.a;layerIndex=0;update()}
function go(p){page=p;for(const b of $$('[data-nav]'))b.setAttribute('aria-current',String(b.dataset.nav===p));for(const s of $$('.view'))s.hidden=s.id!=='view-'+p;if(p==='editor')update();if(p==='library')paintGallery();if(p==='catalog')paintCatalog();if(p==='batch')paintBatch()}
function setActive(a,p='editor'){active=a;layerIndex=0;texture='color';go(p)}
function applyTemplate(obj,zone){if(!obj||!zone)return;stamp();const c=custom.find(g=>g.obj===obj&&g.zone===zone);
 active.frame=obj===libre?{...active.frame,obj:libre,zone:'Cadre libre',demo:false}:c?{...c}:cfg(obj,zone,built[obj][zone]); update();status(obj===libre?'Dimensions libres.':'Gabarit appliqué : '+obj+' · '+zone)}
function options(select,opts,value){select.replaceChildren();for(const n of opts){const o=e('option',null,n);o.value=n;select.append(o)}select.value=value}
function objectNames(){return [...new Set([libre,...Object.keys(measuredCatalog),...Object.keys(built),...custom.map(c=>c.obj)])]}
function zones(obj){if(obj===libre)return ['Cadre libre'];return [...new Set([...Object.keys(built[obj]||{}),...custom.filter(g=>g.obj===obj).map(c=>c.zone)])]}
function update(){
 const f=active.frame,ref=catalogReferenceForFrame(f),l=current()||{source:{alpha:'vide'},scale:100,x:0,y:0,angle:0,mode:'fit'},m=active.mat;
 if(layerIndex>=active.layers.length)layerIndex=0;
 $('#currentTitle').toggleAttribute('data-no-i18n',!!active.source||active.name!=='Nouveau décalque');$('#currentTitle').textContent=active.name;
 $('#assetCount').textContent=assets.length;
 options($('#obj'),objectNames(),f.obj);options($('#zone'),zones(f.obj),f.zone);
 for(const k of ['mw','mh','pw','ph','margin'])$('#'+k).value=f[k];
 for(const [id,key] of [['scale','scale'],['dx','x'],['dy','y']])$('#'+id).value=l[key];
 for(const k of ['opacity','metal','gloss','relief','order'])$('#'+k).value=m[k];
 $('#pixelLabel').textContent=f.pw+' × '+f.ph+' px';
 $('#frameLabel').textContent=f.obj+' · '+f.zone;
 $('#dimensions').textContent=f.mw+' × '+f.mh+' m · '+f.margin+' % de marge';
 $('#templateTag').textContent=ref?'RÉF. RELEVÉE':isBillboardReferenceFrame(f)?'RÉF. EAI':f.obj===libre?'LIBRE':f.demo?'INDICATIF':'MANUEL';
 $('#sourceNote').textContent=ref?'Dimensions de référence relevées dans un fichier fourni, non validées en jeu.'+(ref.observedMasks.length>1?' Masques relevés : '+ref.observedMasks.join(' / ')+' ; '+ref.mask+' par défaut.':''):isBillboardReferenceFrame(f)?'Cotes relevées dans le pack de référence, import du fichier généré non testé.':f.demo?'Cotes indicatives, modèle du jeu non mesuré.':'Cadre libre ou personnalisé. Les cotes en mètres sont modifiables.';
 for(const [id,value] of [['marginText',f.margin],['scaleText',l.scale],['opacityText',m.opacity],['orderText',m.order]])if(document.activeElement!==$('#'+id))$('#'+id).value=value;
 $('#alphaNote').textContent=l.source.alpha==='opaque'?'Aucune transparence détectée à l’échantillonnage. Détoure ton image en amont.':'Le fond du PNG est conservé tel quel ; aucun détourage automatique.';
 for(const b of $$('[data-pbr]'))b.setAttribute('aria-pressed',String(b.dataset.pbr===m.preset));
 $('#maskValue').textContent=m.maskExplicit?m.surfaces:ref?.mask??m.surfaces;
 $('#fit').setAttribute('aria-pressed',String(l.mode==='fit'));$('#cover').setAttribute('aria-pressed',String(l.mode==='cover'));
 $('#safe').hidden=!safe;$('#safe').style.inset=f.margin+'%';$('#plate').style.setProperty('--zoom',zoom/100);$('#zoomFit').textContent=zoom+' %';$('#safeToggle').setAttribute('aria-pressed',String(safe));
 $('#undo').disabled=!prev.length;$('#redo').disabled=!next.length;
 const v=validFrame(f);
 $('#exportOne').disabled=!v||!active.layers.some(x=>x.visible);
 $('#checks').textContent=(v?'Dimensions du PNG valides.':'Dimensions de texture requises : entiers, 4 à 4 096 px.')+' '+(f.pw%4===0&&f.ph%4===0?'Multiples de 4.':'Dimensions non alignées sur 4 px.');
 for(const b of $$('[data-tex]'))b.setAttribute('aria-pressed',String(b.dataset.tex===texture));
 paintQuick();paintLayers();paintFlags();render();
}
function paintQuick(){const q=$('#quickSearch').value.toLowerCase(), list=$('#quickList');list.replaceChildren();for(const a of assets.filter(x=>x.name.toLowerCase().includes(q)).slice(0,45)){
 const b=button('',()=>setActive(a));b.setAttribute('aria-current',String(a===active));
 const span=e('span');span.style.minWidth='0';const title=e('strong',null,a.name);title.setAttribute('data-no-i18n','');span.append(title,e('small',null,a.source.srcW+' × '+a.source.srcH+' px'));b.append(e('span','thumb',a.source.glyph),span);list.append(b)
 }if(!list.children.length)list.append(e('span','micro muted','Aucun résultat'))}
function paintLayers(){const list=$('#layers');list.replaceChildren();active.layers.forEach((l,i)=>{const row=e('div','layer'),v=button(l.visible?'●':'○',()=>{stamp();l.visible=!l.visible;update()},'eye');v.setAttribute('aria-label',(l.visible?'Masquer':'Afficher')+' le calque '+(i+1));v.setAttribute('aria-pressed',String(l.visible));const b=button(l.source.name,()=>{layerIndex=i;update()},'pick');b.setAttribute('aria-current',String(i===layerIndex));b.setAttribute('data-no-i18n','');const remove=button('×',()=>{stamp();active.layers.splice(i,1);layerIndex=Math.max(0,Math.min(layerIndex,active.layers.length-1));update()},'remove');remove.setAttribute('aria-label','Retirer le calque '+(i+1));row.append(v,b,remove);list.append(row)});if(!active.layers.length)list.append(e('span','micro muted','Aucun calque. Ajoute un PNG ci-dessous.'))}
function paintFlags(){
 const box=$('#surfaces');box.replaceChildren();['Terrain','Routes','Bâtiments','Véhicules¹','Créatures¹','Autres¹'].forEach((n,i)=>{const lab=e('label','surface'),ck=e('input');ck.type='checkbox';ck.checked=Boolean(((active.mat.maskExplicit?active.mat.surfaces:catalogReferenceForFrame(active.frame)?.mask)??active.mat.surfaces)&(1<<i));ck.onchange=()=>{stamp();active.mat.surfaces=((active.mat.maskExplicit?active.mat.surfaces:catalogReferenceForFrame(active.frame)?.mask)??active.mat.surfaces)^(1<<i);active.mat.maskExplicit=true;update()};lab.append(ck,document.createTextNode(n));box.append(lab)});
}
// Keep the CSS framing independent of the canvas backing pixels. Repaint on
// viewport, zoom, or display-density changes instead of magnifying a 900px bitmap.
let queuedPreview=0, densityQuery=null;
function previewPixels(cssW,cssH,dpr,zoomScale){
 const requestedW=Math.max(1,cssW*dpr*zoomScale),requestedH=Math.max(1,cssH*dpr*zoomScale);
 const cap=Math.min(1,3200/requestedW,3200/requestedH,Math.sqrt(6000000/(requestedW*requestedH)));
 return [Math.max(1,Math.ceil(requestedW*cap)),Math.max(1,Math.ceil(requestedH*cap))];
}
function render(){
 drawVersion++;
 if(!queuedPreview)queuedPreview=requestAnimationFrame(()=>{queuedPreview=0;void paintPreview(drawVersion)});
}
async function paintPreview(ticket){
 const a=active,f={...a.frame},stage=$('#stage'),plate=$('#plate'),can=$('#canvas'),placement=$('#placement'),look=texture;
 if(page!=='editor'||!stage.clientWidth||!stage.clientHeight)return;
 const aspect=f.pw/f.ph, displayW=Math.max(1,Math.min(1440,stage.clientWidth*.83,stage.clientHeight*.80*aspect));
 plate.style.width=displayW+'px';placement.style.aspectRatio=f.pw+' / '+f.ph;
 const [w,h]=previewPixels(displayW,displayW/aspect,window.devicePixelRatio||1,zoom/100);
 const shown=await compose(a,w,h,look);if(ticket!==drawVersion)return;
 if(can.width!==w)can.width=w;if(can.height!==h)can.height=h;
 const ctx=can.getContext('2d');ctx.clearRect(0,0,w,h);ctx.drawImage(shown,0,0);
 const hint=stage.classList.contains('mode3d')?'Support 3D simplifié · glisse pour tourner ou utilise les curseurs':look==='color'?'Glisse le calque dans le cadre · La grille ne sera pas exportée':look==='alpha'?'Alpha : blanc = contenu, damier = transparent':'Vue indicative, pas une carte PBR calculée';
 if($('#placementHint').textContent!==(window.decalSpeak?window.decalSpeak(hint):hint))$('#placementHint').textContent=hint;
}
function watchPixelDensity(){
 if(densityQuery)densityQuery.removeEventListener('change',watchPixelDensity);
 densityQuery=window.matchMedia('(resolution: '+window.devicePixelRatio+'dppx)');
 densityQuery.addEventListener('change',watchPixelDensity,{once:true});
 render();
}
new ResizeObserver(render).observe($('#stage'));
watchPixelDensity();
function paintGallery(){const q=$('#gallerySearch').value.toLowerCase(),c=$('#categoryFilter').value,grid=$('#gallery');grid.replaceChildren();for(const a of assets.filter(x=>(!favorite||x.favorite)&&(!c||x.cat===c)&&[x.name,x.cat].join(' ').toLowerCase().includes(q))){const card=e('article','tile'+(a===active?' selected':''));const pic=e('div','tilePic'),im=e('img');im.alt='';im.loading='lazy';im.decoding='async';im.src=srcURL(a.source);pic.append(im);
 const info=e('div','tileInfo'),nameNode=e('span',null,a.name);nameNode.setAttribute('data-no-i18n','');info.append(nameNode);info.append(e('small',null,a.cat+' · '+a.source.srcW+' × '+a.source.srcH+' px'));
 const b=button('',()=>setActive(a),'open');b.append(pic,info);const star=button(a.favorite?'★':'☆',()=>{a.favorite=!a.favorite;paintGallery()},'star');star.setAttribute('aria-label','Favori : '+a.name);star.setAttribute('aria-pressed',String(a.favorite));card.append(b,star);grid.append(card)
 }$('#galleryCount').textContent=grid.children.length+' ressource(s)';if(!grid.children.length)grid.append(e('p','muted micro','Aucune ressource ne correspond.'))}
const normSearch=s=>String(s).normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase();
let catalogPage=1, catalogResize=0;
function catalogCapacity(){
 const height=window.innerHeight;
 return (window.innerWidth>=1650?2:1)*(height>=1450?5:height>=950?4:height>=740?3:2);
}
function paintCatalog(){
 const box=$('#catalog'),nav=$('#catalogPages'),names=objectNames().filter(x=>x!==libre),pick=$('#catalogFamily'),q=normSearch($('#catalogSearch').value.trim()).split(/\s+/).filter(Boolean);
 const family=obj=>typeof catalogFamily==='function'?catalogFamily(obj):'Autres';
 const fs=['Toutes les familles',...new Set(names.map(family))],old=pick.value;options(pick,fs,fs.includes(old)?old:fs[0]);box.replaceChildren();nav.replaceChildren();
 const filtered=names.filter(obj=>pick.value===fs[0]||pick.value===family(obj)).map(obj=>({obj,areas:zones(obj).filter(z=>q.every(t=>normSearch([obj,z,family(obj),catalogReference(obj,z)?.labelFr||'',...(window.decalSpeak?[obj,z,family(obj)].map(window.decalSpeak):[])].join(' ')).includes(t)))})).filter(x=>x.areas.length);
 const per=catalogCapacity(),pages=Math.max(1,Math.ceil(filtered.length/per));
 catalogPage=limit(catalogPage,1,pages);
 for(const {obj,areas} of filtered.slice((catalogPage-1)*per,catalogPage*per)){
  const group=e('section','catalogObject');group.append(e('h3',null,obj));group.append(e('span','micro muted',family(obj)));const row=e('div','presets');for(const z of areas){
   const c=custom.find(g=>g.obj===obj&&g.zone===z),d=c?[c.mw,c.mh]:built[obj][z];const b=button(z+' · '+d[0]+' × '+d[1]+' m',()=>{applyTemplate(obj,z);go('editor')});b.title=c?'Gabarit personnalisé':catalogReference(obj,z)?'Dimensions relevées, non validées en jeu':obj==='Panneau publicitaire EAI'?'Cotes relevées sur un décalque de référence':'Cotes indicatives, non vérifiées dans le jeu';row.append(b);
  }group.append(row);box.append(group);
 }
 if(!filtered.length){box.append(e('p','muted','Aucun gabarit ne correspond à la recherche.'));nav.hidden=true;return}
 nav.hidden=false;
 const meta=e('span','micro muted',filtered.length+' support(s) · Page '+catalogPage+' sur '+pages);meta.setAttribute('role','status');nav.append(meta);
 if(pages===1)return;
 const list=e('div','pageButtons');
 const change=(n)=>{catalogPage=limit(n,1,pages);paintCatalog();const target=nav.querySelector('[aria-current="page"]');if(target)target.focus({preventScroll:true});if(window.scrollY)document.querySelector('#view-catalog .catalogTools').scrollIntoView({block:'nearest'});};
 const prev=button('Précédente',()=>change(catalogPage-1));prev.disabled=catalogPage===1;list.append(prev);
 const low=limit(catalogPage-1,1,Math.max(1,pages-2)), high=Math.min(pages,low+2), nums=[...new Set([1,...Array.from({length:high-low+1},(_,i)=>low+i),pages])];
 nums.forEach((n,i)=>{if(i&&nums[i-1]<n-1)list.append(e('span','micro muted','…'));const b=button('Page '+n,()=>change(n));if(n===catalogPage)b.setAttribute('aria-current','page');list.append(b)});
 const next=button('Suivante',()=>change(catalogPage+1));next.disabled=catalogPage===pages;list.append(next);nav.append(list);
}
function filterCatalog(){catalogPage=1;paintCatalog()}
$('#catalogSearch').oninput=filterCatalog;$('#catalogFamily').onchange=filterCatalog;
window.addEventListener('resize',()=>{clearTimeout(catalogResize);catalogResize=setTimeout(()=>{if(page==='catalog')paintCatalog()},80)});
function paintBatch(){const box=$('#batchRows');box.replaceChildren();for(const a of assets){const tr=e('tr'), cell=e('td'),ck=e('input');ck.type='checkbox';ck.checked=a.batch;ck.setAttribute('aria-label','Inclure '+a.name);ck.onchange=()=>{a.batch=ck.checked;paintBatch()};cell.append(ck);tr.append(cell,e('td',null,a.name),e('td',null,a.frame.pw+' × '+a.frame.ph+' px'),e('td',null,a.frame.obj+' / '+a.frame.zone));box.append(tr)}
 const s=selection(), good=s.length&&s.every(a=>validFrame(a.frame));
 $('#batchInfo').textContent=s.length+' décalque(s) sélectionné(s). Le ZIP contient un PNG par décalque et un fichier de paramètres local.'+(s.length&&!good?' Corrige d’abord les dimensions invalides.':'');$('#exportBatch').disabled=!good;$('#selectAll').textContent=s.length===assets.length?'Tout désélectionner':'Tout sélectionner'}
function fillNumbers(){for(const [id,part,k,min,max,integral] of [
 ['mw','frame','mw',.05,100,false],['mh','frame','mh',.05,100,false],['pw','frame','pw',1,4096,true],['ph','frame','ph',1,4096,true],['margin','frame','margin',0,20,true],['scale','layer','scale',10,200,true],['dx','layer','x',-100,100,true],['dy','layer','y',-100,100,true],
 ...[['opacity',0,100],['metal',0,100],['gloss',0,100],['relief',0,200],['order',-170,200]].map(([k,a,b])=>[k,'mat',k,a,b,true])
 ]){const n=$('#'+id), read=()=>part==='layer'?current():active[part];if(n.type==='range'){n.onpointerdown=()=>stamp();n.onkeydown=ev=>{if(['ArrowLeft','ArrowRight','ArrowUp','ArrowDown','Home','End','PageUp','PageDown'].includes(ev.key))stamp()};n.oninput=()=>{if(!read())return;read()[k]=Number(n.value);update()}}else n.onchange=()=>{const v=n.valueAsNumber;if(Number.isFinite(v)&&read()){stamp();read()[k]=limit(integral?Math.round(v):v,min,max);if(part==='frame'&&['pw','ph'].includes(k))delete active.frame.padding}update()}}}
function readLocal(f){return new Promise((ok,no)=>{const r=new FileReader();r.onload=()=>ok(r.result);r.onerror=no;r.readAsDataURL(f)})}
let importFiles;
function projectData(){return {format:'cs2-decal-studio-local-v2',activeId:active.id,margeVisuelle:true,custom,assets,blank:assets.length?null:{name:active.name,frame:active.frame,mat:active.mat}}}
function sanitizedSource(s){if(!s||typeof s.name!=='string')throw Error('Source PNG absente');const url=s.url;if(url&&!/^data:image\/png;base64,[A-Za-z0-9+/=]+$/.test(url))throw Error('Source non PNG');return {name:s.name.slice(0,150),cat:String(s.cat||'Importés').slice(0,30),glyph:String(s.glyph||'PNG').slice(0,5),kind:limit(Number(s.kind)||0,0,5),srcW:Number(s.srcW)||1024,srcH:Number(s.srcH)||512,alpha:['opaque','transparente','démo'].includes(s.alpha)?s.alpha:'démo',url:url||null}}
function cleanFrame(f){if(!f||!validFrame(f)||typeof f.obj!=='string'||typeof f.zone!=='string')throw Error('Cadre invalide');return {obj:f.obj.slice(0,70),zone:f.zone.slice(0,70),mw:f.mw,mh:f.mh,pw:f.pw,ph:f.ph,margin:limit(Number(f.margin)||0,0,20),demo:Boolean(f.demo),...(f.legacyInset?{legacyInset:true}:{}),...(f.padding&&Number.isInteger(f.padding.w)&&Number.isInteger(f.padding.h)&&f.padding.w>=1&&f.padding.h>=1&&f.pw-f.padding.w>=0&&f.pw-f.padding.w<4&&f.ph-f.padding.h>=0&&f.ph-f.padding.h<4?{padding:{w:f.padding.w,h:f.padding.h}}:{})}}
function loadProject(d){
 if(d?.format!=='cs2-decal-studio-local-v2'||!Array.isArray(d.assets)||d.assets.length>1000||!Array.isArray(d.custom)||d.custom.length>100)throw Error('Projet incompatible');
 const draftCustom=d.custom.map(cleanFrame), draftAssets=d.assets.map((a,i)=>{
  if(!Array.isArray(a.layers)||a.layers.length>30)throw Error('Calques invalides');
  const raw=a.source?.url?a.source:a.layers.find(l=>l.source?.url)?.source;
  if(!raw)return null; // Les projets V4 contenaient des exemples intégrés.
  const s=sanitizedSource(raw),f=cleanFrame(a.frame),m=cleanMaterial(a.mat);if(!d.margeVisuelle)f.legacyInset=true;
  return {id:i+1,savedID:a.id,name:String(a.source?.url?(a.name||s.name):s.name).slice(0,150),cat:s.cat,source:s,frame:f,mat:m,favorite:Boolean(a.favorite),batch:Boolean(a.batch),layers:a.layers.filter(l=>l.source?.url).map(l=>({source:sanitizedSource(l.source),visible:Boolean(l.visible),scale:limit(Number(l.scale)||100,10,200),x:limit(Number(l.x)||0,-100,100),y:limit(Number(l.y)||0,-100,100),angle:[0,90,180,270].includes(l.angle)?l.angle:0,mode:l.mode==='cover'?'cover':'fit'}))};
 }).filter(Boolean);
 let blank=null;if(d.blank&&draftAssets.length===0){blank=blankAsset();blank.name=String(d.blank.name||blank.name).slice(0,150);blank.frame=cleanFrame(d.blank.frame);blank.mat=cleanMaterial(d.blank.mat)}
 releaseImports();prev=[];next=[];assets=draftAssets;custom=draftCustom;nextId=Math.max(0,...assets.map(a=>a.id),blank?.id||0);setActive(assets.find(a=>a.savedID===d.activeId)||assets[0]||blank||blankAsset());status('Projet local rouvert : '+assets.length+' décalque(s)');
}
function names(as){const taken=new Set();return as.map(a=>{let n=filename(a),i=2;while(taken.has(n)){n=filename(a).replace(/\.png$/,'-'+i+'.png');i++}taken.add(n);return [a,n]})}
$$('[data-nav]').forEach(x=>x.onclick=()=>go(x.dataset.nav));$$('[data-pane]').forEach(x=>x.onclick=()=>{for(const t of $$('[data-pane]'))t.setAttribute('aria-pressed',String(t===x));for(const p of $$('[data-panel]'))p.hidden=p.dataset.panel!==x.dataset.pane});
$$('[data-tex]').forEach(x=>x.onclick=()=>{texture=x.dataset.tex;update()});
$('#obj').onchange=ev=>applyTemplate(ev.target.value,zones(ev.target.value)[0]);$('#zone').onchange=ev=>applyTemplate(active.frame.obj,ev.target.value);
$('#fit').onclick=()=>{if(!current())return;stamp();current().mode='fit';update()};$('#cover').onclick=()=>{if(!current())return;stamp();current().mode='cover';update()};
$('#center').onclick=()=>{if(!current())return;stamp();current().x=0;current().y=0;update()};$('#rotate').onclick=()=>{if(!current())return;stamp();current().angle=(current().angle+90)%360;update()};
$('#addLayer').onclick=()=>{if(active.layers.length>=30||!current())return;stamp();active.layers.push(layer(current().source));layerIndex=active.layers.length-1;update()};
$('#quickSearch').oninput=paintQuick;$('#gallerySearch').oninput=paintGallery;$('#categoryFilter').onchange=paintGallery;
$('#favOnly').onclick=()=>{favorite=!favorite;$('#favOnly').setAttribute('aria-pressed',String(favorite));paintGallery()};
$('#undo').onclick=()=>history(prev,next);$('#redo').onclick=()=>history(next,prev);
$('#zoomIn').onclick=()=>{zoom=limit(zoom+25,25,200);update()};$('#zoomOut').onclick=()=>{zoom=limit(zoom-25,25,200);update()};$('#zoomFit').onclick=()=>{zoom=100;update()};
$('#safeToggle').onclick=()=>{safe=!safe;update()};$('#bgToggle').onclick=()=>{bgIndex=(bgIndex+1)%3;const v=['Grille','Noir','Clair'][bgIndex];$('#stage').dataset.background=v;$('#bgToggle').textContent=v};

$$('[data-pbr]').forEach(x=>x.onclick=()=>{stamp();const k=x.dataset.pbr,m=active.mat,v={Peinture:[0,45,100],Métal:[88,75,95],Asphalte:[0,12,120],Rouille:[24,18,135]}[k];[m.metal,m.gloss,m.relief]=v;m.preset=k;update()});
$('#templateForm').onsubmit=ev=>{ev.preventDefault();const obj=$('#customObject').value.trim(),zone=$('#customZone').value.trim();if(!obj||!zone)return;const f=cfg(obj,zone,['customW','customH','customPX','customPY'].map(x=>Number($('#'+x).value)).concat(6),false);if(!validFrame(f)){status('Cotes invalides : vérifie les valeurs.');return}if(zones(obj).includes(zone)){status('Ce nom d’objet et cette zone existent déjà. Choisis un autre nom.');return}custom.push(f);applyTemplate(obj,zone);go('editor')};
const place=$('#placement');place.onpointerdown=ev=>{if(ev.button!==0||!current()?.visible||$('#stage').classList.contains('mode3d'))return;const r=place.getBoundingClientRect();if(!r.width||!r.height)return;ev.preventDefault();pointer={id:ev.pointerId,startX:ev.clientX,startY:ev.clientY,x:current().x,y:current().y,w:r.width,h:r.height,moved:false};place.setPointerCapture(ev.pointerId);place.classList.add('dragging')};
place.onpointermove=ev=>{if(!pointer||pointer.id!==ev.pointerId||!current())return;if(!pointer.moved){if(Math.hypot(ev.clientX-pointer.startX,ev.clientY-pointer.startY)<2)return;stamp();pointer.moved=true}current().x=limit(Math.round(pointer.x+100*(ev.clientX-pointer.startX)/pointer.w),-100,100);current().y=limit(Math.round(pointer.y+100*(ev.clientY-pointer.startY)/pointer.h),-100,100);$('#dx').value=current().x;$('#dy').value=current().y;$('#undo').disabled=!prev.length;$('#redo').disabled=!next.length;render()};
place.onpointerup=place.onpointercancel=place.onlostpointercapture=()=>{pointer=null;place.classList.remove('dragging')};

document.addEventListener('dragover',ev=>{if(ev.dataTransfer?.types.includes('Files')){ev.preventDefault();$('.body').classList.add('drop')}});
document.addEventListener('dragleave',ev=>{if(!ev.relatedTarget)$('.body').classList.remove('drop')});
document.addEventListener('drop',ev=>{if(ev.dataTransfer?.files.length){ev.preventDefault();$('.body').classList.remove('drop');importFiles([...ev.dataTransfer.files])}});
$('#saveProject').onclick=()=>{saveURL(new Blob([JSON.stringify(projectData())],{type:'application/json'}),'Decal-Labs.projet.json');status('Projet enregistré avec les PNG importés')};
$('#openProject').onclick=()=>$('#projectFile').click();
$('#projectFile').onchange=async ev=>{const f=ev.target.files[0];ev.target.value='';if(!f)return;try{if(f.size>150*1024*1024)throw Error('Projet de plus de 150 Mo');loadProject(JSON.parse(await f.text()))}catch(err){status('Impossible d’ouvrir ce projet : '+err.message)}};
$('#exportOne').onclick=async()=>{const a=snapshotAsset(active);try{saveURL(await png(a),filename(a));status('PNG transparent exporté : '+a.name)}catch(err){status(err.message)}};
$('#selectAll').onclick=()=>{const v=selection().length!==assets.length;for(const a of assets)a.batch=v;paintBatch()};
$('#showPlan').onclick=()=>{$('#tree').textContent=names(selection()).map(([,n])=>'PNG/'+n).concat('parametres-studio.json').join('\n');$('#dialog').showModal()};
$('#exportBatch').onclick=async ev=>{const b=ev.currentTarget, files=[],meta=[];b.disabled=true;const entries=names(selection().map(snapshotAsset));try{for(const [a,n] of entries){status('Génération : '+a.name);files.push(['PNG/'+n,new Uint8Array(await (await png(a)).arrayBuffer())]);meta.push({file:n,nom:a.name,zone:a.frame,matiere:a.mat})}files.push(['parametres-studio.json',encoder.encode(JSON.stringify({format:'cs2-decal-studio-local-v2-parameter-list',importJeuValide:false,decals:meta},null,2))]);saveURL(zip(files),'Decal-Labs-PNG.zip');status(entries.length+' PNG exportés dans le ZIP');}catch(err){status('Export interrompu : '+err.message)}finally{paintBatch()}};
fillNumbers();
