import { readFile, writeFile } from 'node:fs/promises';
const root=new URL('../',import.meta.url);
const dist=new URL('dist/Decal-Labs.html',root);
let html=await readFile(dist,'utf8');
const csp='<meta http-equiv="Content-Security-Policy" content="default-src \'none\'; script-src \'unsafe-inline\'; style-src \'unsafe-inline\'; img-src data: blob:; connect-src \'none\'; object-src \'none\'; base-uri \'none\'; form-action \'none\'">';
html=html.replace('<head><meta charset="utf-8">','<head><meta charset="utf-8">'+csp)
  .replace('BÊTA V1.1 · ÉDITEUR LOCAL','BÊTA V1.1 · WINDOWS')
  .replace('Fenêtre de démonstration · Windows : application native non fournie','Édition Windows de test · Export EAI à confirmer en jeu');
await writeFile(new URL('desktop/windows/studio.html',root),html);
