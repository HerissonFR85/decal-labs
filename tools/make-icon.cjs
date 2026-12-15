/* Run with Playwright and Chromium to render the approved vector for Windows. */
const {chromium}=require('playwright'),fs=require('node:fs');
(async()=>{const b=await chromium.launch({executablePath:process.env.CHROMIUM_PATH||undefined,headless:true});try{
 const page=await b.newPage({viewport:{width:256,height:256}});
 const svg=fs.readFileSync('desktop/windows/logo.svg','utf8');
 await page.setContent('<style>html,body{margin:0}svg{display:block;width:256px;height:256px}</style>'+svg);
 await page.locator('svg').screenshot({path:'desktop/windows/logo-256.png',omitBackground:true});
}finally{await b.close()}})().catch(e=>{console.error(e);process.exit(1)});
