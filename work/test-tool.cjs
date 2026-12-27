const fs=require('fs');
const base='C:/Users/OWNER/Dropbox (個人用)/Documents/01_現場別書類/01_横浜市/令和07年度/金沢線配水/30_写真/01_立坑工/';
const samples=['立坑埋戻工/上層路盤/2026-12-23 23.59.35.jpg','新しいフォルダー/2026-12-23 23.59.35.jpg'].map(p=>fs.readFileSync(base+p).toString('base64'));
let html=fs.readFileSync('outputs/JPEGメタデータ編集.html','utf8');
let tests=`
(async()=>{try{
const results=[];function assert(v,m){if(!v)throw Error(m);results.push(m);}
for(const [index,sample] of ${JSON.stringify(samples)}.entries()){
original=Uint8Array.from(atob(sample),c=>c.charCodeAt(0)); segments=parseJPEG(original);doc=parseXML(new TextDecoder().decode(segments.find(isXMP).payload.subarray(PREFIX.length)));initial=xml();undoStack=[];operations=[];filename='test.jpg';render();
assert(get(desc(),NS.photo,'ConstructionName').includes('金沢線'),'sample '+index+': Japanese text read');
const before=xml();$('title').value='上層路盤工(2@100)\\n2層目/2層出来形\\n管理点+100';$('m0DesignedValue').value='0.45';$('m0MeasuredValue').value='0.45';$('apply').click();
assert(get(desc(),NS.photo,'Title').includes('上層路盤工'),'sample '+index+': title updated');assert(measureValue(measureItems()[0],'MeasuredValue')==='0.45','sample '+index+': measurement updated');
let edited=xml();$('undo').click();assert(xml()===before,'sample '+index+': undo exact XMP');doc=parseXML(edited);render();
if(historyItems().length){let beforeHistory=xml();$('remove').click();assert(historyItems().length===0,'history removed one record');$('undo').click();assert(xml()===beforeHistory,'history undo exact XMP');}
let packed=new Uint8Array(await pack().arrayBuffer()),newsegs=parseJPEG(packed),old=segments.find(isXMP),fresh=newsegs.find(isXMP);
assert(BufferLikeEqual(original.subarray(0,old.start),packed.subarray(0,fresh.start)),'sample '+index+': bytes before XMP unchanged');assert(BufferLikeEqual(original.subarray(old.end),packed.subarray(fresh.end)),'sample '+index+': bytes after XMP incl image unchanged');let reread=parseXML(new TextDecoder().decode(fresh.payload.subarray(PREFIX.length)));assert(get(reread.getElementsByTagNameNS(NS.rdf,'Description')[0],NS.photo,'Title').includes('上層路盤工'),'sample '+index+': saved XMP reloads');
}
document.body.innerHTML='<pre id="result">PASS\\n'+results.join('\\n')+'</pre>';
}catch(e){document.body.innerHTML='<pre id="result">FAIL '+e.stack+'</pre>';}})();
function BufferLikeEqual(a,b){return a.length===b.length&&a.every((v,i)=>v===b[i]);}
`;
// Browser-only test: source JPEGs remain read-only; test harness stays in work/.
tests=tests.replaceAll('BufferLikeEqual','byteEqual');
html=html.replace('</script>',tests+'</script>');
fs.writeFileSync('work/test-tool.html',html);
