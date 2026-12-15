'use strict';
// Localized presentation only. Values used by JSON, category IDs, and
// imported filenames retain their original bytes.
const localLanguage={
 code:'fr',
 chosen:false,
 text:new WeakMap(),
 attrs:new WeakMap(),
};
const langDialog=$('#languageDialog'),quickGuide=$('#quickGuide');
let guideHidden=false,guideLoaded=false;
const localAttrs=['title','aria-label','placeholder','alt'];
const dontLocalize='[data-no-i18n],script,style,svg,#tree';
const languageExact=s=>Object.hasOwn(i18nStatic,s)?i18nStatic[s]:s;
function languageEnglish(s){
 const key=s.trim();
 if(!key)return s;
 const exact=languageExact(key);
 const out=exact!==key?exact:i18nDynamic(key,languageExact);
 return out===key?s:s.replace(key,()=>out);
}
const languageText=s=>localLanguage.code==='en'?languageEnglish(s):s;
window.decalSpeak=languageText;
function syncText(n){
 if(!n.parentElement||n.parentElement.closest(dontLocalize))return;
 const prev=localLanguage.text.get(n),shown=n.nodeValue;
 const original=prev&&shown===prev.shown?prev.original:shown;
 const rendered=languageText(original);
 localLanguage.text.set(n,{original,shown:rendered});
 if(rendered!==shown)n.nodeValue=rendered;
}
function syncAttrs(node){
 if(node.closest(dontLocalize))return;
 let history=localLanguage.attrs.get(node);
 if(!history){history=Object.create(null);localLanguage.attrs.set(node,history)}
 for(const attr of localAttrs){
  const shown=node.getAttribute(attr);if(shown===null){delete history[attr];continue}
  const prev=history[attr],original=prev&&shown===prev.shown?prev.original:shown,rendered=languageText(original);
  history[attr]={original,shown:rendered};
  if(rendered!==shown)node.setAttribute(attr,rendered);
 }
}
function syncLocale(root){
 if(root.nodeType===Node.TEXT_NODE){syncText(root);return}
 if(root.nodeType!==Node.ELEMENT_NODE||root.closest(dontLocalize))return;
 syncAttrs(root);
 const walker=document.createTreeWalker(root,NodeFilter.SHOW_ELEMENT|NodeFilter.SHOW_TEXT,{
  acceptNode(n){return n.nodeType===Node.ELEMENT_NODE&&n.matches(dontLocalize)?NodeFilter.FILTER_REJECT:NodeFilter.FILTER_ACCEPT}
 });
 for(let n=walker.nextNode();n;n=walker.nextNode())if(n.nodeType===Node.TEXT_NODE)syncText(n);else if(localAttrs.some(k=>n.hasAttribute(k)))syncAttrs(n);
}
const languageObserver=new MutationObserver(records=>{
 if(localLanguage.code!=='en')return;
 for(const r of records){
  if(r.type==='characterData')syncText(r.target);
  else if(r.type==='attributes')syncAttrs(r.target);
  else for(const n of r.addedNodes)syncLocale(n);
 }
});
languageObserver.observe(document.body,{subtree:true,characterData:true,childList:true,attributes:true,attributeFilter:localAttrs});
function translateQuickGuide(){
 for(const n of quickGuide.querySelectorAll('[data-fr][data-en]'))n.textContent=n.dataset[localLanguage.code];
 quickGuide.lang=localLanguage.code;
 $('#guideMessage').textContent='';
}
async function readGuidePreference(){
 if(guideLoaded)return guideHidden;
 guideLoaded=true;
 try{
  guideHidden=typeof window.studioGuideHidden==='function'?await window.studioGuideHidden():localStorage.getItem('decal-labs-hide-guide')==='1';
 }catch{}
 return guideHidden;
}
async function showQuickGuide(force=false){
 if(await readGuidePreference()&&!force)return;
 translateQuickGuide();
 $('#hideGuide').checked=guideHidden;
 if(!quickGuide.open)quickGuide.showModal();
}
async function closeQuickGuide(){
 const newValue=$('#hideGuide').checked;
 if(newValue!==guideHidden){
  guideHidden=newValue;
  try{
   if(typeof window.studioHideGuide==='function')await window.studioHideGuide(newValue);
   else localStorage.setItem('decal-labs-hide-guide',newValue?'1':'0');
  }catch{}
 }
 quickGuide.close();
}
$('#helpGuide').onclick=()=>showQuickGuide(true);
$('#closeGuide').onclick=closeQuickGuide;
quickGuide.addEventListener('cancel',ev=>{ev.preventDefault();closeQuickGuide()});
$('#openFullGuide').onclick=async()=>{
 const failure=localLanguage.code==='en'?'Open Guide-Decal-Labs.html next to the executable.':'Ouvre Guide-Decal-Labs.html à côté de l’exécutable.';
 try{
  if(typeof window.studioOpenGuide==='function')await window.studioOpenGuide();
  else throw Error('local manual');
 }catch{ $('#guideMessage').textContent=failure; }
};
function chooseLocale(value){
 if(!['en','fr'].includes(value))return;
 const initial=!localLanguage.chosen;
 localLanguage.code=value;localLanguage.chosen=true;
 document.documentElement.lang=value;
 document.title=value==='en'?'Décal Labs · Decal editor':'Décal Labs · Éditeur de décalques';
 syncLocale(document.body);translateQuickGuide();
 if(typeof window.studioSetLanguage==='function')Promise.resolve(window.studioSetLanguage(value)).catch(()=>{});
 if(langDialog.open)langDialog.close();
 $('#changeLanguage').focus({preventScroll:true});
 if(initial)showQuickGuide();
}
for(const button of $$('[data-language]'))button.onclick=()=>chooseLocale(button.dataset.language);
$('#changeLanguage').onclick=()=>langDialog.showModal();
langDialog.addEventListener('cancel',ev=>{if(!localLanguage.chosen)ev.preventDefault()});
langDialog.showModal();
