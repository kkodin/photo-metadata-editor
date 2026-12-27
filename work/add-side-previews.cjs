const fs=require('fs'),p='outputs/JPEGメタデータ編集.html';let h=fs.readFileSync(p,'utf8');
function rep(a,b){if(!h.includes(a))throw Error('Missing '+a.slice(0,70));h=h.replace(a,()=>b);}
rep('</style>',`.upload-row{display:grid;grid-template-columns:minmax(0,1fr) 240px;gap:18px;align-items:stretch}.upload-preview{margin:0;min-height:190px;border:1px solid var(--line);border-radius:13px;background:#f5f8f5;display:flex;flex-direction:column;justify-content:center;align-items:center;overflow:hidden;padding:12px}.upload-preview img{width:100%;height:160px;object-fit:contain;display:block}.upload-preview img[hidden]{display:none}.upload-preview figcaption{font-size:12px;color:var(--muted);overflow-wrap:anywhere;max-width:100%;text-align:center;margin-top:8px}.preview-empty{font-size:13px;color:var(--muted);text-align:center;padding:12px}.dropzone strong{overflow-wrap:anywhere}.dropzone input{max-width:100%}@media(max-width:700px){.upload-row{grid-template-columns:1fr}.upload-preview{min-height:100px}.upload-preview img{height:200px}}
</style>`);
for(const [zone,label]of [['targetDrop','編集する写真'],['exifDrop','EXIF取り込み元'],['metaDrop','ICC・RMETA取り込み元']]){
 const start=h.indexOf('<div class="dropzone" id="'+zone+'"'),end=h.indexOf('</div>',h.indexOf('<input',start))+6;
 if(start<0||end<6)throw Error('Dropzone missing '+zone);
 const block=h.slice(start,end);h=h.slice(0,start)+`<div class="upload-row">${block}<figure class="upload-preview"><div class="preview-empty" id="${zone}Empty">${label}の<br>プレビュー</div><img id="${zone}Image" alt="${label}のプレビュー" hidden><figcaption id="${zone}Caption">ファイル未選択</figcaption></figure></div>`+h.slice(end);
}
rep("function bindDrop(zoneId,inputId){",`const uploadURLs={};
function updateUploadPreview(zoneId,file){if(uploadURLs[zoneId]){URL.revokeObjectURL(uploadURLs[zoneId]);delete uploadURLs[zoneId];}let img=$(zoneId+'Image'),empty=$(zoneId+'Empty'),caption=$(zoneId+'Caption');img.hidden=true;img.removeAttribute('src');empty.hidden=false;caption.textContent=file?file.name+' ／ '+file.size.toLocaleString()+' バイト':'ファイル未選択';if(!file){empty.textContent='プレビュー';return;}if(/\\.(icc|icm)$/i.test(file.name)){empty.textContent='ICC色プロファイル（画像なし）';return;}if(!(/\\.jpe?g$/i.test(file.name)||file.type==='image/jpeg')){empty.textContent='対応するJPEGを選択してください';return;}let href=URL.createObjectURL(file);uploadURLs[zoneId]=href;img.onload=()=>{if(uploadURLs[zoneId]!==href)return;img.hidden=false;empty.hidden=true;};img.onerror=()=>{if(uploadURLs[zoneId]!==href)return;img.hidden=true;empty.hidden=false;empty.textContent='画像を表示できません';};img.src=href;}
function bindDrop(zoneId,inputId){`);
rep("let zone=$(zoneId),input=$(inputId),depth=0;", "let zone=$(zoneId),input=$(inputId),depth=0;input.addEventListener('change',()=>updateUploadPreview(zoneId,input.files[0]));");
rep("$('metaFile').value='';", "$('metaFile').value='';updateUploadPreview('metaDrop',null);");
rep("$('exifFile').value='';", "$('exifFile').value='';updateUploadPreview('exifDrop',null);");
fs.writeFileSync(p,h);new Function(h.match(/<script>([\s\S]*?)<\/script>/)[1]);console.log('Three side previews added; syntax OK');
