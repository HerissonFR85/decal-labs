const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),os=require('node:os');
const {chromium}=require('playwright'),{pathToFileURL}=require('node:url');
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROMIUM_PATH||undefined,headless:true});
 const dir=fs.mkdtempSync(path.join(os.tmpdir(),'studio-v5-'));
 try{
 const p=await b.newPage({viewport:{width:3840,height:2160}});p.setDefaultTimeout(20000);
 await p.addInitScript(()=>{
  window.testCalls=[];
  window.studioChooseExport=async (category,_reselect,format)=>({path:format+'/test/'+category});
  window.studioWriteEAI=async r=>{testCalls.push({name:r.name,width:r.width,height:r.height,metersX:r.metersX,metersY:r.metersY,textureArea:r.textureArea,uiPriority:r.uiPriority,recipe:r.recipe,mask:r.mask,png:r.png.slice(0,20)});if(r.name==='Fixture-017')throw Error('Échec simulé');return {name:r.name}};
  window.studioFinishEAI=async()=>{window.folderOpened=true};
 });
 const errors=[],network=[];p.on('pageerror',err=>errors.push(String(err)));p.on('request',req=>{if(/^https?:/.test(req.url()))network.push(req.url())});
 const u=pathToFileURL(path.resolve(process.env.STUDIO_ENTRY||'index.html')).href;
 await p.goto(u);await p.locator('[data-language=fr]').click();await p.locator('#closeGuide').click();assert.equal(await p.locator('#currentTitle').innerText(),'Nouveau décalque');
 await p.locator('[data-nav=library]').click();assert.equal(await p.locator('#gallery .tile').count(),0);
 await p.locator('[data-nav=catalog]').click();await p.locator('#catalogSearch').fill('citerne bande latérale');assert.ok(await p.locator('#catalog button').count()>0);assert.match(await p.locator('#catalog').innerText(),/citerne/i);
 await p.locator('[data-nav=editor]').click();
 await p.getByRole('button',{name:'Nouveau projet',exact:true}).click();
 assert.ok(await p.locator('#newDialog').isVisible());await p.locator('#newDialog').getByRole('button',{name:'Annuler',exact:true}).click();
 assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'overflow at 4K');
 await p.getByRole('button',{name:'Aperçu 3D'}).click();assert.match(await p.locator('#stage').getAttribute('class'),/mode3d/);
 assert.equal(await p.locator('#yaw3d').isVisible(),true);await p.getByRole('button',{name:'Aperçu 3D'}).click();
 const sample=await p.evaluate(()=>{
   const c=document.createElement('canvas');c.width=32;c.height=16;const x=c.getContext('2d');x.fillStyle='#ff3311';x.fillRect(2,2,28,12);return c.toDataURL().split(',')[1];
 });
 const bytes=Buffer.from(sample,'base64');
 assert.equal(await p.locator('#layers .layer').count(),0);
 assert.equal(await p.locator('#exportOne').isDisabled(),true);
 await p.locator('#files').setInputFiles({name:'Alpha-test.png',mimeType:'image/png',buffer:bytes});
 await p.getByText('1 PNG importé(s)',{exact:true}).waitFor();
 const alpha=await p.evaluate(async()=>{
  const canvas=await compose(active,32,16);
  const old=canvas.getContext('2d').getImageData(16,8,1,1).data[3];
  active.layers.push(layer(current().source));active.mat.opacity=50;update();
  const newCanvas=await compose(active,32,16);
  const now=newCanvas.getContext('2d').getImageData(16,8,1,1).data[3];
  return {old,now,bg:getComputedStyle(document.querySelector('#stage')).opacity};
 });
 assert.equal(alpha.old,255);assert.ok(alpha.now>=127&&alpha.now<=128);assert.equal(alpha.bg,'1');
 await p.getByRole('button',{name:/Retirer le calque 2/}).click();await p.getByRole('button',{name:/Retirer le calque 1/}).click();assert.equal(await p.locator('#layers .layer').count(),0);
 const odd=await p.evaluate(()=>{const c=document.createElement('canvas');c.width=472;c.height=839;const ctx=c.getContext('2d');ctx.fillStyle='#ff3311';ctx.fillRect(0,0,c.width,c.height);return c.toDataURL().split(',')[1]});
 await p.locator('#newImage').setInputFiles({name:'Portrait.png',mimeType:'image/png',buffer:Buffer.from(odd,'base64')});
 await p.getByText('1 PNG importé(s)',{exact:true}).waitFor();assert.equal(await p.locator('#obj').inputValue(),'Sans gabarit');assert.equal(await p.locator('#nativeOne').isDisabled(),true);
 assert.match(await p.locator('#sizeWarning').innerText(),/472 × 839.*472 × 840/);await p.locator('#normalize').click();assert.equal(await p.locator('#ph').inputValue(),'840');
 assert.deepEqual(await p.evaluate(async()=>{const c=await compose(active,472,840);const x=c.getContext('2d');return [x.getImageData(100,838,1,1).data[3],x.getImageData(100,839,1,1).data[3]]}),[255,0]);
 await p.locator('#scaleText').fill('107');await p.locator('#scaleText').press('Enter');assert.equal(await p.locator('#scale').inputValue(),'107');
 const rect=await p.locator('#placement').boundingBox();await p.mouse.move(rect.x+rect.width/2,rect.y+rect.height/2);await p.mouse.down();await p.mouse.move(rect.x+rect.width*.65,rect.y+rect.height*.55,{steps:5});await p.mouse.up();assert.ok(Number(await p.locator('#dx').inputValue())>8);
 await p.locator('[data-pane=material]').click();
 await p.locator('#recipeFile').setInputFiles({name:'decal.json',mimeType:'application/json',buffer:Buffer.from(JSON.stringify({Float:{colossal_DecalLayerMask:4,_DrawOrder:21,UiPriority:25},Vector:{colossal_MeshSize:{x:2,y:.02,z:4,w:0},colossal_TextureArea:{x:.1,y:0,z:1,w:1}}}))});
 await p.getByText(/Réglages importés : decal.json/).waitFor();assert.equal(await p.locator('#depth').inputValue(),'0.02');assert.equal(await p.locator('#uvX1').inputValue(),'10');
 await p.locator('#nativeOne').click();await p.getByText('1 sur 1 exporté(s) · 0 erreur(s)',{exact:true}).waitFor();
 const single=await p.evaluate(()=>testCalls.shift());assert.equal(single.mask,4);assert.equal(single.metersY,.02);assert.equal(single.uiPriority,25);assert.equal(single.textureArea.x,.1);
  for(let i=1;i<=300;i++)fs.writeFileSync(path.join(dir,'Fixture-'+String(i).padStart(3,'0')+'.png'),bytes);
 fs.writeFileSync(path.join(dir,'non-png.txt'),'ignore');
 await p.locator('#folderFiles').setInputFiles(dir);
 await p.getByText(/300 PNG importé\(s\).*fichiers non PNG ignorés/).waitFor();
 assert.equal(await p.locator('#batchRows tr').count(),300); // only this imported folder
 assert.match(await p.locator('#selectionCount').innerText(),/^300 /);assert.equal(await p.locator('#launchBatch').isDisabled(),false,'le lot ne doit pas nécessiter de gabarit');
 await p.locator('#lotObj').selectOption('Panneau publicitaire EAI');
 await p.locator('#applyLotTemplate').click();
 await p.getByRole('button',{name:'Lancer le lot EAI'}).click();
 await p.getByText('299 sur 300 exporté(s) · 1 erreur(s)',{exact:true}).waitFor({timeout:120000});
 const result=await p.evaluate(()=>({calls:testCalls,open:folderOpened,report:latestReport}));
 assert.equal(result.calls.length,300);
 assert.ok(result.calls.every(x=>x.width===1308&&x.height===616&&x.metersX===13.08&&x.png.startsWith('iVBOR')));
 assert.equal(result.open,true);assert.equal(result.report.errors[0].file,'Fixture-017');
 await p.setViewportSize({width:1024,height:768});assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'overflow at 1024');
 assert.deepEqual(errors,[]);assert.deepEqual(network,[]);
 console.log('PASS: 300 PNG indexés et traités en série, 1 échec isolé, calque vide/import, alpha du composite, 3D simplifiée, 4K/1024, aucune requête réseau, démarrage vierge, déplacement souris, saisie précise, PNG 472×839 normalisé et recette EAI reprise. Pont Windows simulé.');
 }finally{await b.close();fs.rmSync(dir,{recursive:true,force:true})}
})().catch(err=>{console.error(err);process.exit(1)});
