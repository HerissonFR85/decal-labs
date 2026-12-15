import { readFile, mkdir, writeFile } from 'node:fs/promises';
const root=new URL('../',import.meta.url);
const read=s=>readFile(new URL(s,root),'utf8');
let html=await read('index.html');
const css=await read('src/studio.css');
html=html.replace('<link rel="stylesheet" href="src/studio.css">',()=>'<style>\n'+css+'</style>');
for(const name of ['catalog','engine','studio','workflow','i18n-static','i18n-dynamic','language']){
  const code=(await read('src/'+name+'.js')).replace(/<\/script/gi,'<\\/script');
  html=html.replace('<script src="src/'+name+'.js"></script>',()=>'<script>\n'+code+'</script>');
}
await mkdir(new URL('dist/',root),{recursive:true});
await writeFile(new URL('dist/Decal-Labs.html',root),html);
console.log('Built dist/Decal-Labs.html');
