const assert=require('node:assert/strict');
const path=require('node:path');
const {chromium}=require('playwright');
const {pathToFileURL}=require('node:url');
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROMIUM_PATH||undefined,headless:true});
 try {
 const p=await b.newPage({viewport:{width:1600,height:960}}),errors=[];
 p.on('pageerror',e=>errors.push(String(e)));
 await p.addInitScript(()=>{
  window.exportRecords=[];window.targetFormat='';
  window.studioChooseEAI=async(cat)=>{throw Error('Use the negotiated bridge')};
  window.studioChooseExport=async(category,reselect,format)=>{window.targetFormat=format;exportRecords.push({event:'choose',category,reselect,format});return {path:format+'/'+category}};
  window.studioWriteEAI=async(r)=>{exportRecords.push({event:'write',r:{...r,png:r.png.slice(0,20)}});return {name:r.name}};
  window.studioFinishEAI=async()=>exportRecords.push({event:'finish'});
 });
 await p.goto(pathToFileURL(path.resolve('desktop/windows/studio.html')).href);
 await p.locator('[data-language=fr]').click();await p.locator('#closeGuide').click();
 assert.equal(await p.locator('#singleFormat,#lotFormat').count(),0);
 const png=await p.evaluate(()=>{const c=document.createElement('canvas');c.width=64;c.height=64;const x=c.getContext('2d');x.fillStyle='#ff964d';x.fillRect(2,2,60,60);return c.toDataURL().split(',')[1]});
 await p.locator('#newImage').setInputFiles({name:'Test-panneau.png',mimeType:'image/png',buffer:Buffer.from(png,'base64')});
 await p.getByText('1 PNG importé(s)',{exact:true}).waitFor();
 await p.locator('#obj').selectOption('Billboard Large 01');
 assert.equal(await p.locator('#singleCategory').inputValue(),'WallDecor');
 assert.equal(await p.locator('#singleCategory option[value=Billboards]').count(),0);
 await p.locator('#nativeOne').click();await p.getByText('1 sur 1 exporté(s) · 0 erreur(s)',{exact:true}).waitFor();
 let r=await p.evaluate(()=>exportRecords.slice());
 assert.equal(r[0].format,'modern');assert.equal(r[0].category,'WallDecor');assert.equal(r[1].r.width,1848);assert.equal(r[1].r.mask,44);assert.equal(r[1].r.metersY,.5);
 await p.locator('[data-pane=material]').click();
 await p.locator('#recipeFile').setInputFiles([
  {name:'Material.json',mimeType:'application/json',buffer:Buffer.from(JSON.stringify({MaterialName:'DefaultDecal',Float:{colossal_DecalLayerMask:4},Vector:{colossal_MeshSize:{x:4,y:.3,z:2,w:0}}}))},
  {name:'Prefab.json',mimeType:'application/json',buffer:Buffer.from(JSON.stringify({Components:{'Game.Prefabs.UIObject':{m_Priority:25},'Game.Prefabs.ObsoleteIdentifiers':{PrefabIdentifiers:[{m_Name:'Old test',m_Type:'StaticObjectPrefab'}]}}}))}
 ]);
 await p.getByText(/Réglages importés : Material.json/).waitFor();
 assert.equal(await p.locator('#depth').inputValue(),'0.3');assert.equal(await p.locator('#uiPriority').inputValue(),'25');
 await p.locator('#nativeOne').click();await p.getByText('1 sur 1 exporté(s) · 0 erreur(s)',{exact:true}).waitFor();
 r=await p.evaluate(()=>exportRecords.slice());
 assert.equal(r[3].format,'modern');assert.equal(r[4].r.uiPriority,25);assert.equal(r[4].r.recipe.prefabIdentifierInfos[0].m_Name,'Old test');
 await p.locator('[data-nav=batch]').click();
 await p.locator('#lotObj').selectOption('Billboard Large 01');await p.locator('#applyLotTemplate').click();
 assert.equal(await p.locator('#lotCategory').inputValue(),'WallDecor');
 await p.locator('#showPlan').click();assert.match(await p.locator('#tree').innerText(),/Decals\/WallDecor.*\n.*Material.json/);await p.locator('#dialog').getByRole('button',{name:'Fermer'}).click();
 await p.locator('#launchBatch').click();await p.getByText('1 sur 1 exporté(s) · 0 erreur(s)',{exact:true}).waitFor();
 r=await p.evaluate(()=>exportRecords.slice());assert.equal(r.at(-3).format,'modern');assert.equal(r.at(-2).r.height,868);
 assert.deepEqual(errors,[]);
 console.log('PASS : nouvel importeur seul, cotes WallDecor, reprise Material/Prefab et export du lot dans le pont simulé.');
 }finally{await b.close()}
})().catch(err=>{console.error(err);process.exit(1)});
