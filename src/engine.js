'use strict';
// Local canvas compositing, PNG encoding and ZIP storage.
const imgCache=new Map();
function imageURL(url){if(!imgCache.has(url)){const im=new Image();im.src=url;imgCache.set(url,im.decode().then(()=>im).catch(()=>null));}const promise=imgCache.get(url);imgCache.delete(url);imgCache.set(url,promise);if(imgCache.size>12)imgCache.delete(imgCache.keys().next().value);return promise}
function validFrame(f){return ['pw','ph'].every(k=>Number.isInteger(f[k])&&f[k]>=1&&f[k]<=4096)&&['mw','mh'].every(k=>Number.isFinite(f[k])&&f[k]>0&&f[k]<=100)}
async function compose(a,w,h,look='color',strict=false){const c=document.createElement('canvas');c.width=w;c.height=h;const ctx=c.getContext('2d');const loaded=await Promise.all(a.layers.map(l=>imageURL(srcURL(l.source))));ctx.imageSmoothingQuality='high';
 for(let i=0;i<a.layers.length;i++){const l=a.layers[i], im=loaded[i];if(!l.visible)continue;if(!im){if(strict)throw Error('PNG source illisible : '+l.source.name);continue;}
 const flip=l.angle%180!==0, iw=im.naturalWidth,ih=im.naturalHeight,aw=w*(a.frame.padding?.w??a.frame.pw)/a.frame.pw,ah=h*(a.frame.padding?.h??a.frame.ph)/a.frame.ph;
 const inset=a.frame.legacyInset?1-a.frame.margin/50:1,fx=aw*inset/(flip?ih:iw),fy=ah*inset/(flip?iw:ih),fac=(l.mode==='cover'?Math.max(fx,fy):Math.min(fx,fy))*l.scale/100;
 ctx.save();ctx.translate(aw*(.5+l.x/100),ah*(.5+l.y/100));ctx.rotate(l.angle*Math.PI/180);
 if(look==='normal')ctx.filter='grayscale(1) sepia(1) hue-rotate(190deg) saturate(3)';
 if(look==='mask')ctx.filter='grayscale(1) contrast(2)';
 ctx.drawImage(im,-iw*fac/2,-ih*fac/2,iw*fac,ih*fac);ctx.restore();
 }
 if(a.mat.opacity<100){ctx.globalCompositeOperation='destination-in';ctx.fillStyle='rgba(0,0,0,'+(a.mat.opacity/100)+')';ctx.fillRect(0,0,w,h);ctx.globalCompositeOperation='source-over';}
 if(look==='alpha'){ctx.globalCompositeOperation='source-in';ctx.fillStyle='#eee';ctx.fillRect(0,0,w,h)}
 return c
}
async function png(a){if(!validFrame(a.frame))throw Error('Dimensions invalides');const c=await compose(a,a.frame.pw,a.frame.ph,'color',true);return await new Promise((ok,no)=>c.toBlob(blob=>blob?ok(blob):no(Error('PNG impossible')),'image/png'))}
const encoder=new TextEncoder(), crcTable=Uint32Array.from({length:256},(_,i)=>{let r=i;for(let j=0;j<8;j++)r=r&1?0xedb88320^(r>>>1):r>>>1;return r>>>0});
function crc(b){let c=0xffffffff;for(const byte of b)c=crcTable[(c^byte)&255]^(c>>>8);return (c^0xffffffff)>>>0}
function zip(stuff){const local=[],central=[];let off=0,n=0;for(const [name,data] of stuff){const nm=encoder.encode(name),chk=crc(data),h=new Uint8Array(30),v=new DataView(h.buffer);v.setUint32(0,0x04034b50,true);v.setUint16(4,20,true);v.setUint16(6,0x800,true);v.setUint16(12,33,true);v.setUint32(14,chk,true);v.setUint32(18,data.length,true);v.setUint32(22,data.length,true);v.setUint16(26,nm.length,true);local.push(h,nm,data);const x=new Uint8Array(46),d=new DataView(x.buffer);d.setUint32(0,0x02014b50,true);d.setUint16(4,20,true);d.setUint16(6,20,true);d.setUint16(8,0x800,true);d.setUint16(14,33,true);d.setUint32(16,chk,true);d.setUint32(20,data.length,true);d.setUint32(24,data.length,true);d.setUint16(28,nm.length,true);d.setUint32(42,off,true);central.push(x,nm);off+=30+nm.length+data.length;n+=46+nm.length;}
 const z=new Uint8Array(22),t=new DataView(z.buffer);t.setUint32(0,0x06054b50,true);t.setUint16(8,stuff.length,true);t.setUint16(10,stuff.length,true);t.setUint32(12,n,true);t.setUint32(16,off,true);return new Blob([...local,...central,z],{type:'application/zip'})}

// Narrow candidate based only on the supplied Billboard folder structure.
// Do not interpret or substitute material/layer/priority fields for other categories.
function isBillboardReferenceFrame(f){
 return f.obj==='Panneau publicitaire EAI'&&f.zone==='Face de référence'&&
  f.mw===13.08&&f.mh===6.14&&f.pw===1308&&f.ph===616;
}
