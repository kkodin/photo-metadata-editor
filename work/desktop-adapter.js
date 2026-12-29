// Desktop integration: the existing local editor remains the UI; file operations use the app host.
document.title='写真メタデータ編集';
const desktopBanner=document.querySelector('.pill');
if(desktopBanner)desktopBanner.textContent='Windowsアプリ · 写真は外部送信しません';
const eyebrow=document.querySelector('.eyebrow');if(eyebrow)eyebrow.textContent='PHOTO METADATA DESKTOP';
document.querySelector('.hero').insertAdjacentHTML('beforeend','<button id="desktopAbout" class="about-link" type="button">このアプリについて</button>');
const nativeRequests=new Map();let nativeSeq=0,desktopSaveMark=null,desktopWinrtHeicFailed=false;
function nativeCall(action,extra={}){let id=String(++nativeSeq);return new Promise((resolve,reject)=>{nativeRequests.set(id,{resolve,reject});window.chrome.webview.postMessage({id,action,...extra});});}
window.chrome.webview.addEventListener('message',event=>{let m=event.data,p=nativeRequests.get(m.id);if(!p)return;nativeRequests.delete(m.id);m.ok?p.resolve(m):p.reject(Error(m.message||'操作に失敗しました。'));});
function desktopBytes64(bytes){let s='';for(let i=0;i<bytes.length;i+=32768)s+=String.fromCharCode(...bytes.subarray(i,i+32768));return btoa(s);}
function desktop64Bytes(b64){return Uint8Array.from(atob(b64),c=>c.charCodeAt(0));}
function desktopStableXmp(){return new XMLSerializer().serializeToString(parseXML(xml()));}
function desktopMarkSaved(){desktopSaveMark={original,xmp:desktopStableXmp(),exif:currentExif,icc:currentICC,rmeta:currentRMETA};}
window.hasUnsavedChanges=()=>!!(dirty||(undoStack.length&&!(desktopSaveMark&&desktopSaveMark.original===original&&desktopSaveMark.xmp===desktopStableXmp()&&desktopSaveMark.exif===currentExif&&desktopSaveMark.icc===currentICC&&desktopSaveMark.rmeta===currentRMETA)));
const saveActions=$('save').parentElement;
const syncLabel=document.createElement('label');syncLabel.className='save-sync-date';syncLabel.innerHTML='<input type="checkbox" id="desktopSyncDate"> 保存時にファイル更新日時をEXIF撮影日時に合わせる';
saveActions.after(syncLabel);
$('save').textContent='修正版JPEGを保存';
$('save').onclick=async()=>{if(!requireApplied())return;$('save').disabled=true;try{let bytes=new Uint8Array(await pack().arrayBuffer()),response=await nativeCall('save',{name:filename.replace(/\.jpe?g$/i,'')+'_metadata.jpg',data:desktopBytes64(bytes),syncDate:$('desktopSyncDate').checked});if(response.cancelled){$('status').textContent='保存をキャンセルしました。';return;}desktopMarkSaved();$('status').textContent=response.message;}catch(e){$('status').textContent=e.message;}finally{$('save').disabled=false;}};
$('timestampJump').textContent='保存済み写真の日時変更';
$('timestampJump').onclick=()=>selectFunctionTab('filedates');
async function desktopConvertBytes(bytes,opts={}){
  const heif=Boolean(opts.isHeif||(window.isHeifBytes&&window.isHeifBytes(bytes)));
  if(!heif){
    try{return {bytes:await window.decodeBrowserImageToJpeg(bytes),engine:'browser'};}catch{}
    let r=await nativeCall('convertImage',{data:desktopBytes64(bytes)});
    return {bytes:desktop64Bytes(r.data),engine:'winrt'};
  }
  if(!desktopWinrtHeicFailed){
    try{
      let r=await nativeCall('convertImage',{data:desktopBytes64(bytes)});
      let jpg=desktop64Bytes(r.data);
      if(window.extractHeifExifTiff&&window.injectExifTiffIntoJpeg){
        let tiff=window.extractHeifExifTiff(bytes);
        if(tiff){
          try{let sz=await getRawImageSize(jpg);jpg=window.injectExifTiffIntoJpeg(jpg,tiff,sz.w,sz.h);}catch{}
        }
      }
      return {bytes:jpg,engine:'winrt'};
    }catch(err){
      desktopWinrtHeicFailed=true;
    }
  }
  if($('status'))$('status').textContent='内蔵HEICデコーダーでJPEGへ変換しています...（初回は数秒かかります）';
  let jpg=await window.decodeHeifWithBuiltIn(bytes);
  return {bytes:jpg,engine:'builtin'};
}
window.convertImageToJpegBytes=desktopConvertBytes;
function appendBatchHeicRow(row){
  let tr=document.createElement('tr');
  for(let k of ['name','output','status']){let td=document.createElement('td');td.textContent=row[k]||'';tr.append(td);}
  $('desktopHeicRows').append(tr);
}
if($('heicPanel')){
  $('heicPanel').innerHTML=`<h2>iOS写真（HEIC / HEIF）をJPEGへ一括変換</h2><p>iPhoneなどで撮影したHEIC / HEIF写真を選び、別のフォルダーへJPEGとして一括保存します（EXIFと撮影日時も引き継ぎます。Windows拡張機能が未導入のPCでも内蔵デコーダーで変換できます）。</p><div class="actions"><button id="desktopBatchHeic" class="primary" type="button">iOS写真（HEIC）を選んで一括変換</button></div><div class="date-table-scroll"><table><thead><tr><th>元のファイル</th><th>変換後のJPEG</th><th>結果</th></tr></thead><tbody id="desktopHeicRows"></tbody></table></div><p id="desktopHeicStatus" class="notice">「写真取込」タブにHEICを1枚ずつドロップしてそのまま編集することもできます。</p>`;
  $('desktopBatchHeic').onclick=async()=>{
    let b=$('desktopBatchHeic');b.disabled=true;
    try{
      let pick=await nativeCall('pickBatchHeic');
      if(pick.cancelled)return;
      let files=pick.files||[],outDir=pick.outDir||'';
      $('desktopHeicRows').replaceChildren();
      let ok=0,failed=0;
      for(let i=0;i<files.length;i++){
        let f=files[i];
        $('desktopHeicStatus').textContent=`変換中 (${i+1} / ${files.length})：${f.name} ...`;
        try{
          let step=await nativeCall('batchConvertOne',{path:f.path,outDir,skipWinrt:desktopWinrtHeicFailed});
          if(step.done){
            appendBatchHeicRow({name:f.name,output:step.output,status:step.timestampSynced?'変換済み（日時同期）':'変換済み'});
            ok++;
            continue;
          }
          if(step.codecMissing)desktopWinrtHeicFailed=true;
          let raw=desktop64Bytes(step.data);
          let jpg=(window.isHeifBytes&&window.isHeifBytes(raw))||/\.hei[cf]$/i.test(f.name)
            ?await window.decodeHeifWithBuiltIn(raw)
            :await window.decodeBrowserImageToJpeg(raw);
          let saved=await nativeCall('batchSaveConverted',{outDir,sourceName:f.name,data:desktopBytes64(jpg)});
          appendBatchHeicRow({name:f.name,output:saved.output,status:saved.timestampSynced?'変換済み（内蔵・日時同期）':'変換済み（内蔵）'});
          ok++;
        }catch(ex){
          appendBatchHeicRow({name:f.name,output:'',status:'失敗：'+ex.message});
          failed++;
        }
      }
      $('desktopHeicStatus').textContent=`変換完了：${ok} 件 ／ 失敗：${failed} 件（保存先：${outDir}）`;
    }catch(e){$('desktopHeicStatus').textContent=e.message;}
    finally{b.disabled=false;}
  };
}
$('timestampPanel').innerHTML=`<div class="section-heading"><span class="number">✓</span><h2>保存済み写真の更新日時を合わせる</h2></div><p>写真を選び、EXIF撮影日時と変更後の時刻を確認して実行します。画像・EXIF・XMPは書き換えません。</p><div class="actions"><button id="desktopPickDates" class="primary">写真を選択</button><button id="desktopClearDates">一覧をクリア</button><button id="desktopApplyDates" disabled>選んだ写真の更新日時を合わせる</button></div><div class="date-table-scroll"><table><thead><tr><th>写真</th><th>現在の更新日時</th><th>変更後の日時</th><th>結果</th></tr></thead><tbody id="desktopDateRows"></tbody></table></div><p id="desktopDateStatus" class="notice">複数のJPEGをまとめて選択できます。EXIFの撮影日時がない写真は変更しません。</p><small>変更するのはWindowsのファイル更新日時です。写真の真正性や画像加工検知の合格を保証する機能ではありません。</small>`;
function renderDesktopDates(rows){$('desktopDateRows').replaceChildren();for(let row of rows){let tr=document.createElement('tr');for(let key of ['name','current','target','status']){let td=document.createElement('td');td.textContent=row[key]||'';if(key==='name')td.title=row.path||'';tr.append(td);}$('desktopDateRows').append(tr);}$('desktopApplyDates').disabled=!rows.some(r=>r.canApply);}
$('desktopPickDates').onclick=async()=>{try{let r=await nativeCall('pickDates');if(!r.cancelled){renderDesktopDates(r.rows);$('desktopDateStatus').textContent='変更後の日時を確認し、実行ボタンを押してください。';}}catch(e){$('desktopDateStatus').textContent=e.message;}};
$('desktopClearDates').onclick=async()=>{try{await nativeCall('clearDates');renderDesktopDates([]);$('desktopDateStatus').textContent='一覧をクリアしました。';}catch(e){$('desktopDateStatus').textContent=e.message;}};
$('desktopApplyDates').onclick=async()=>{let button=$('desktopApplyDates');button.disabled=true;try{let r=await nativeCall('applyDates');renderDesktopDates(r.rows);$('desktopDateStatus').textContent=r.message;}catch(e){$('desktopDateStatus').textContent=e.message;}finally{button.disabled=false;}};
$('desktopAbout').onclick=()=>nativeCall('about').catch(e=>alert(e.message));
const desktopStyle=document.createElement('style');desktopStyle.textContent='.save-sync-date{display:flex;gap:8px;align-items:center;flex-wrap:wrap;font-size:13px;margin:10px 0}.save-sync-date input{width:auto;accent-color:#146c59}.about-link{float:right;border:0;background:transparent;color:#647973;font-size:12px;padding:5px}.date-table-scroll{overflow:auto}.date-table-scroll td{font-size:13px;white-space:nowrap}.date-table-scroll td:first-child{max-width:280px;white-space:normal}';document.head.append(desktopStyle);
