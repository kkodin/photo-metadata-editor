const fs=require('fs');
const base='C:/Users/OWNER/Dropbox (個人用)/Documents/01_現場別書類/01_横浜市/令和07年度/金沢線配水/30_写真/01_立坑工/';
const samples=['立坑埋戻工/上層路盤/2026-12-23 23.59.35.jpg','新しいフォルダー/2026-12-23 23.59.35.jpg'].map(p=>fs.readFileSync(base+p).toString('base64'));
let h=fs.readFileSync('outputs/JPEGメタデータ編集.html','utf8');
let test=`
(async()=>{try{const results=[];function assert(v,m){if(!v)throw Error(m);results.push(m);}function eq(a,b){return a.length===b.length&&a.every((v,i)=>v===b[i]);}function joined(parts){let size=parts.reduce((n,p)=>n+p.length,0),b=new Uint8Array(size),at=0;for(let p of parts){b.set(p,at);at+=p.length;}return b;}
for(const [i,sample]of ${JSON.stringify(samples)}.entries()){
 const b=Uint8Array.from(atob(sample),c=>c.charCodeAt(0));loadJPEG(b,'target.jpg');
 assert(eq(new Uint8Array(await pack().arrayBuffer()),b),'sample '+i+': unchanged save is byte exact');
 let old=segments.find(isExif),altered=currentExif.slice(),needle=new TextEncoder().encode('iPhone 15 Pro'),at=altered.findIndex((v,j)=>needle.every((c,k)=>altered[j+k]===c));assert(at>=0,'sample '+i+': donor camera found');altered[at]=106;
 let donor=joined([b.subarray(0,old.start),altered,b.subarray(old.end)]),xmpBefore=xml();
 await selectExif(new File([donor],'donor.jpg',{type:'image/jpeg'}));assert(!$('importExif').disabled,'sample '+i+': source inspection enabled import');$('importExif').click();assert(eq(currentExif,altered),'sample '+i+': imported EXIF byte exact');assert(xml()===xmpBefore,'sample '+i+': import preserves XMP document');
 let saved=new Uint8Array(await pack().arrayBuffer()),segs=parseJPEG(saved);assert(eq(extractExif(saved,segs),altered),'sample '+i+': saved EXIF matches donor');assert(eq(segments.find(isXMP).payload,segs.find(isXMP).payload),'sample '+i+': saved XMP byte exact');let a=segments.find(s=>s.marker===218),c=segs.find(s=>s.marker===218);assert(eq(b.subarray(a.start),saved.subarray(c.start)),'sample '+i+': compressed image byte exact');
 $('title').value='上層路盤工(2@100)\\n2層目/2層出来形';$('m0MeasuredValue').value='0.45';$('apply').click();assert(get(desc(),NS.photo,'Title').includes('上層路盤工'),'sample '+i+': XMP edit after import');$('undo').click();assert(xml()===xmpBefore&&eq(currentExif,altered),'sample '+i+': undo XMP keeps imported EXIF');$('undo').click();assert(eq(currentExif,initialExif),'sample '+i+': undo import restores original EXIF');assert(eq(new Uint8Array(await pack().arrayBuffer()),b),'sample '+i+': undo restores original file bytes');
 if(historyItems().length){let originalHistory=xml(),node=historyItems()[0].cloneNode(true);historyItems()[0].parentNode.append(node);let before=xml();$('remove').click();assert(historyItems().length===1,'only last history entry removed');$('undo').click();assert(xml()===before,'history undo retains both entries');doc=parseXML(originalHistory);render();}
 let noExif=joined([b.subarray(0,old.start),b.subarray(old.end)]);loadJPEG(noExif,'without-exif.jpg');assert(currentExif===null,'sample '+i+': target with no EXIF loads');await selectExif(new File([donor],'donor.jpg'));$('importExif').click();let added=new Uint8Array(await pack().arrayBuffer());assert(eq(extractExif(added,parseJPEG(added)),altered),'sample '+i+': EXIF inserted when absent');$('reset').click();assert(currentExif===null,'sample '+i+': reset restores absent EXIF');
 let noMetaParts=[],p=0;for(let s of parseJPEG(b).filter(s=>isExif(s)||isXMP(s))){noMetaParts.push(b.subarray(p,s.start));p=s.end;}noMetaParts.push(b.subarray(p));let noMeta=joined(noMetaParts);loadJPEG(noMeta,'plain.jpg');assert(eq(new Uint8Array(await pack().arrayBuffer()),noMeta),'sample '+i+': plain JPEG unchanged save');await selectExif(new File([donor],'donor.jpg'));$('importExif').click();let plainSaved=new Uint8Array(await pack().arrayBuffer());assert(eq(extractExif(plainSaved,parseJPEG(plainSaved)),altered),'sample '+i+': plain JPEG imports EXIF');assert(!parseJPEG(plainSaved).some(isXMP),'sample '+i+': EXIF-only import adds no XMP');
 try{await selectExif(new File([noMeta],'empty.jpg'));throw Error('missing EXIF was accepted');}catch(e){assert(!sourceExif&&$('importExif').disabled,'sample '+i+': missing EXIF source rejected');}
}
document.body.innerHTML='<pre id="result">PASS\\n'+results.join('\\n')+'</pre>';
}catch(e){document.body.innerHTML='<pre id="result">FAIL '+e.stack+'</pre>';}})();
`;
// Avoid interactive confirm in the test only.
test='window.confirm=()=>true;window.alert=m=>{throw Error(m);};window.testPromise='+test.replace('(async()=>','(async()=>');
h=h.replace('</script>',test+'</script>');fs.writeFileSync('work/test-tool.html',h);
