const fs=require('fs');
const out='outputs/JPEGメタデータ編集.html';
let h;
if(fs.existsSync(out))h=fs.readFileSync(out,'utf8');else {h=fs.readFileSync('work/test-tool.html','utf8');h=h.slice(0,h.indexOf('(async()=>{try{'))+'</script></html>';}
function rep(a,b){if(!h.includes(a))throw Error('Missing replacement: '+a.slice(0,100));h=h.replace(a,b);}
rep('<h1>JPEGメタデータ編集</h1>','<h1>JPEGメタデータ編集</h1><p class="muted">v2 · EXIFインポート対応</p>');
rep('<section><h2>工事情報</h2>',`<section><h2>EXIF情報のインポート</h2><p>別のJPEGからEXIF領域を丸ごと取り込みます。撮影日時、カメラ情報、GPS、方向、埋め込みサムネイルなど、取り込み元のEXIF全体が対象です。</p><label for="exifFile">EXIFの取り込み元JPEG</label><input type="file" id="exifFile" accept="image/jpeg,.jpg,.jpeg"><pre id="exifSource">取り込み元を選択してください。</pre><div class="actions"><button id="importExif" disabled>このEXIFを取り込む</button></div><p id="exifCurrent" class="muted"></p><small>XMPの工事情報・編集履歴・更新日時はこの操作では変更しません。画像サイズや方向なども元の値で取り込むため、向き・縦横サイズが異なる写真間では表示と情報が食い違うことがあります。F6Exifの.exfファイルは対象外です。</small></section><section><h2>工事情報</h2>`);
rep('画像の圧縮データとEXIFは保持し、XMPだけを更新した別ファイルを保存します。','画像の圧縮データを保持し、反映したXMPと取り込んだEXIFを別ファイルに保存します。EXIFを取り込まなければ元のEXIFを保持します。');
rep('let original,segments,doc,initial,filename,undoStack=[],operations=[],url,dirty=false;','let original,segments,doc,initial,filename,undoStack=[],operations=[],url,dirty=false;\nlet currentExif=null,initialExif=null,exifOrigin="読み込み元JPEG",sourceExif=null,sourceName="";');
rep('function isXMP(s)',`function isExif(s){return s.marker===225&&[69,120,105,102,0,0].every((v,i)=>s.payload[i]===v);}
function extractExif(bytes,segs){let a=segs.filter(isExif);if(a.length>1)throw Error('複数のEXIF領域があり、安全に取り込めません。');if(!a.length)return null;let s=a[0];validateExif(s.payload);return bytes.slice(s.start,s.end);}
function validateExif(payload){if(payload.length<14)throw Error('EXIFが短すぎます。');let p=payload.subarray(6),d=new DataView(p.buffer,p.byteOffset,p.byteLength),le=p[0]===73&&p[1]===73,be=p[0]===77&&p[1]===77;if((!le&&!be)||d.getUint16(2,le)!==42)throw Error('EXIFのTIFFヘッダーが不正です。');let off=d.getUint32(4,le);if(off<8||off+2>p.length)throw Error('EXIFの参照先が不正です。');let count=d.getUint16(off,le);if(off+2+count*12+4>p.length)throw Error('EXIFのタグ一覧が不正です。');}
function exifSummary(segment){if(!segment)return 'EXIF領域なし';let p=segment.subarray(10),d=new DataView(p.buffer,p.byteOffset,p.byteLength),le=p[0]===73;let off=d.getUint32(4,le),n=d.getUint16(off,le),lines=['EXIF領域：'+segment.length.toLocaleString()+' バイト'];let tags={271:'メーカー',272:'機種',274:'画像の方向',306:'EXIF更新日時'};for(let i=0;i<n;i++){let k=off+2+i*12,id=d.getUint16(k,le),type=d.getUint16(k+2,le),count=d.getUint32(k+4,le);if(!tags[id])continue;let value='';if(type===2){let pos=count<=4?k+8:d.getUint32(k+8,le);if(pos+count<=p.length)value=new TextDecoder().decode(p.subarray(pos,pos+count)).replace(/\\0/g,'');}else if(type===3&&count===1)value=d.getUint16(k+8,le);lines.push(tags[id]+'：'+value);}return lines.join('\\n');}
function isXMP(s)`);
rep('undoStack.push(xml());operations.push(label);','undoStack.push({xmp:xml(),exif:currentExif,origin:exifOrigin});operations.push(label);');
rep("function render(){let d=desc();", "function render(){$('exifCurrent').textContent='現在のEXIF：'+exifOrigin+' ／ '+(currentExif?currentExif.length.toLocaleString()+' バイト':'EXIFなし');let d=desc();");
let start=h.indexOf('function pack(){'),end=h.indexOf("$('file').onchange",start);
if(start<0||end<0)throw Error('pack boundary missing');
h=h.slice(0,start)+`function pack(){
 let xmpSegment=null;
 if(xml()!==initial){let x=new TextEncoder().encode(xml()),payload=new Uint8Array(PREFIX.length+x.length);payload.set(PREFIX);payload.set(x,PREFIX.length);if(payload.length+2>65535)throw Error('XMPがJPEGの1領域の上限を超えています。保存できません。');xmpSegment=new Uint8Array(payload.length+4);let len=payload.length+2;xmpSegment.set([255,225,len>>8,len&255]);xmpSegment.set(payload,4);}
 let oldExif=segments.find(isExif),oldXmp=segments.find(isXMP),edits=[];
 if(currentExif!==initialExif){if(oldExif)edits.push({start:oldExif.start,end:oldExif.end,data:currentExif||new Uint8Array()});else if(currentExif){let app0=segments.find(s=>s.marker===224);let pos=app0?app0.end:2;edits.push({start:pos,end:pos,data:currentExif});}}
 if(xmpSegment)edits.push({start:oldXmp?oldXmp.start:2,end:oldXmp?oldXmp.end:2,data:xmpSegment});
 edits.sort((a,b)=>a.start-b.start);let parts=[],p=0;for(let edit of edits){parts.push(original.subarray(p,edit.start),edit.data);p=edit.end;}parts.push(original.subarray(p));return new Blob(parts,{type:'image/jpeg'});
}
function emptyXMP(){return parseXML('<x:xmpmeta xmlns:x="adobe:ns:meta/"><rdf:RDF xmlns:rdf="'+NS.rdf+'"><rdf:Description rdf:about=""/></rdf:RDF></x:xmpmeta>');}
function loadJPEG(b,name){let s=parseJPEG(b),x=s.filter(isXMP);if(x.length>1)throw Error('複数の標準XMP領域には対応していません。');if(s.some(v=>v.marker===225&&new TextDecoder().decode(v.payload.subarray(0,35)).includes('xmp/extension')))throw Error('拡張XMPのあるJPEGには対応していません。');let parsed=x.length?parseXML(new TextDecoder('utf-8',{fatal:true}).decode(x[0].payload.subarray(PREFIX.length))):emptyXMP();if(!parsed.getElementsByTagNameNS(NS.rdf,'Description').length)throw Error('XMPのDescriptionがありません。');let exif=extractExif(b,s);original=b;segments=s;doc=parsed;filename=name;initial=xml();initialExif=exif;currentExif=exif;exifOrigin='読み込み元JPEG';sourceExif=null;sourceName='';$('exifFile').value='';$('exifSource').textContent='取り込み元を選択してください。';$('importExif').disabled=true;undoStack=[];operations=[];render();}
async function selectExif(f){sourceExif=null;sourceName='';$('importExif').disabled=true;if(!f)return;let b=new Uint8Array(await f.arrayBuffer()),s=parseJPEG(b),exif=extractExif(b,s);if(!exif)throw Error('選んだJPEGにはEXIFがありません。別のJPEGを選択してください。');sourceExif=exif;sourceName=f.name;$('exifSource').textContent=f.name+'\\n'+exifSummary(exif);$('importExif').disabled=false;}
$('exifFile').onchange=async()=>{try{await selectExif($('exifFile').files[0]);}catch(e){$('exifSource').textContent=e.message;}};
$('importExif').onclick=()=>{if(!requireApplied()||!sourceExif)return;checkpoint('EXIFを取り込み：'+sourceName);currentExif=sourceExif;exifOrigin=sourceName;render();$('status').textContent='EXIFを取り込みました。XMPは変更していません。保存前なら取り消せます。';};
`+h.slice(end);
start=h.indexOf("$('file').onchange");end=h.indexOf("$('app').addEventListener",start);
h=h.slice(0,start)+`$('file').onchange=async()=>{try{let f=$('file').files[0];if(!f)return;if((dirty||undoStack.length)&&!confirm('現在の編集を破棄して別ファイルを読み込みますか？'))return;loadJPEG(new Uint8Array(await f.arrayBuffer()),f.name);if(url)URL.revokeObjectURL(url);url=URL.createObjectURL(f);$('preview').src=url;$('app').hidden=false;$('status').textContent=f.name+' ／ '+f.size.toLocaleString()+' バイト\\n読み込みました。元ファイルは変更しません。';}catch(e){$('status').textContent=e.message;$('app').hidden=true;}};
`+h.slice(end);
rep('doc=parseXML(undoStack.pop());operations.pop();render();','let snapshot=undoStack.pop();doc=parseXML(snapshot.xmp);currentExif=snapshot.exif;exifOrigin=snapshot.origin;operations.pop();render();');
rep('doc=parseXML(initial);undoStack=[];operations=[];render();','doc=parseXML(initial);currentExif=initialExif;exifOrigin="読み込み元JPEG";undoStack=[];operations=[];render();');
fs.mkdirSync('outputs',{recursive:true});fs.writeFileSync(out,h);
new Function(h.match(/<script>([\s\S]*?)<\/script>/)[1]);console.log('Updated tool; JavaScript syntax OK');
