const assert=require('node:assert/strict');
const path=require('node:path');
const {chromium}=require('playwright');
const {pathToFileURL}=require('node:url');
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROMIUM_PATH||undefined,headless:true});
 try {
 for(const [viewport,scale] of [[{width:1920,height:1080},2],[{width:2560,height:1440},1.5],[{width:3840,height:2160},1]]){
  const p=await b.newPage({viewport,deviceScaleFactor:scale});const errors=[];
  p.on('pageerror',e=>errors.push(String(e)));
  await p.goto(pathToFileURL(path.resolve('desktop/windows/studio.html')).href);
  await p.locator('[data-language=fr]').click();await p.locator('#closeGuide').click();
  const png=await p.evaluate(()=>{const c=document.createElement('canvas');c.width=1924;c.height=904;const x=c.getContext('2d');x.fillStyle='#ffae77';x.fillRect(0,0,c.width,c.height);x.fillStyle='#171111';for(let i=0;i<1000;i+=4)x.fillRect(i,20,1,860);return c.toDataURL().split(',')[1]});
  await p.locator('#newImage').setInputFiles({name:'4K-sharpness.png',mimeType:'image/png',buffer:Buffer.from(png,'base64')});
  await p.getByText('1 PNG importé(s)',{exact:true}).waitFor();
  await p.waitForFunction(()=>{const a=document.querySelector('#canvas'),r=a.getBoundingClientRect();return a.width>=Math.floor(r.width*devicePixelRatio)-3&&a.width>900&&a.width/a.height>2.1});
  const m=await p.evaluate(()=>{const c=document.querySelector('#canvas');return [c.width,c.height,c.getBoundingClientRect().width,devicePixelRatio]});
  assert.ok(m[0]>900);assert.equal(m[3],scale);
  assert.ok(Math.abs((m[0]/m[1])-(1924/904))<.015);
  await p.locator('#zoomIn').click();
  await p.waitForFunction(prev=>document.querySelector('#canvas').width>prev,m[0]);
  const stored=await p.evaluate(async()=>{const buf=await (await window.eval('png(active)')).arrayBuffer(),d=new DataView(buf);return [d.getUint32(16),d.getUint32(20)]});
  assert.deepEqual(stored,[1924,904]);
  assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'no page overflow');
  assert.deepEqual(errors,[]);
  console.log(viewport.width+'×'+viewport.height+' @ '+scale+'× → '+m[0]+'×'+m[1]+' backing pixels, export 1924×904 unchanged');
  await p.close();
 }
 } finally {await b.close()}
})().catch(err=>{console.error(err);process.exit(1)});
