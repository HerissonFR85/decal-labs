const assert=require('node:assert/strict');
const fs=require('node:fs');
const {test}=require('node:test');
const vm=require('node:vm');
const context=vm.createContext({ TextEncoder,Blob });
for(const name of ['catalog','engine'])vm.runInContext(fs.readFileSync(require.resolve('../src/'+name+'.js'),'utf8'),context);
const run=(code)=>vm.runInContext(code,context);
test('default trailer can choose different sides and rear dimensions',()=>{
  assert.equal(run("Object.keys(built['Remorque bâchée']).length"),3);
  assert.notEqual(run("built['Remorque bâchée']['Flanc gauche'][0]"),run("built['Remorque bâchée']['Portes arrière'][0]"));
});
test('dimensions reject fractional pixels, zero metres and excessive size',()=>{
  assert.equal(run('validFrame({pw:1024,ph:512,mw:2,mh:1})'),true);
  assert.equal(run('validFrame({pw:10.1,ph:512,mw:2,mh:1})'),false);
  assert.equal(run('validFrame({pw:1024,ph:512,mw:0,mh:1})'),false);
  assert.equal(run('validFrame({pw:99999,ph:512,mw:2,mh:1})'),false);
});
test('CRC32 known vector',()=>assert.equal(run("crc(encoder.encode('123456789'))"),0xcbf43926));
test('ZIP emits headers, declared entry count and correct CRC',async()=>{
  const data=Buffer.from(await run("zip([['PNG/one.png',encoder.encode('fixture')],['parametres-studio.json',encoder.encode('{}')]])").arrayBuffer());
  assert.equal(data.readUInt32LE(0),0x04034b50);
  assert.equal(data.readUInt32LE(14),run("crc(encoder.encode('fixture'))"));
  let eocd=data.length-22;
  assert.equal(data.readUInt32LE(eocd),0x06054b50);
  assert.equal(data.readUInt16LE(eocd+10),2);
  assert.equal(data.readUInt32LE(data.readUInt32LE(eocd+16)),0x02014b50);
});
