const fs=require('fs');const out='outputs/JPEGメタデータ編集.html';
const old='outputs/撮影日時に合わせる.ps1',psPath='outputs/photo-timestamp.ps1';
if(fs.existsSync(old))fs.renameSync(old,psPath);
let ps=fs.readFileSync(psPath,'utf8').replace(/^\uFEFF/,'');fs.writeFileSync(psPath,'\uFEFF'+ps);
const cmd='@echo off\r\npowershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0photo-timestamp.ps1"\r\nif errorlevel 1 pause\r\n';
fs.writeFileSync('outputs/日時調整ツールを起動.cmd',cmd);
let h=fs.existsSync(out)?fs.readFileSync(out,'utf8'):fs.readFileSync('work/test-tool.html','utf8').split('window.confirm=()=>true;')[0]+'</script></html>';
if(h.includes('id="timestampPanel"'))h=fs.readFileSync('work/test-tool.html','utf8').split('window.confirm=()=>true;')[0]+'</script></html>';
function rep(a,b){if(!h.includes(a))throw Error('Missing '+a.slice(0,60));h=h.replace(a,()=>b);}
rep('<button id="save" class="primary">修正版をダウンロード</button>','<button id="save" class="primary">修正版をダウンロード</button><button id="timestampJump">ファイル更新日時を合わせる</button>');
rep('<section><details><summary>XMP全文を確認</summary>',`<section id="timestampPanel"><div class="section-heading"><span class="number">3</span><h2>保存後に、ファイル更新日時を合わせる</h2></div><p>保存したJPEGのEXIF撮影日時を読み取り、Windowsのファイル更新日時を同じ時刻に設定します。</p><div class="notice">ブラウザーにはWindowsの更新日時を変更する機能がないため、Windows用の補助ツールを使います。画像・EXIF・XMPは書き換えません。この操作は写真の真正性や画像加工検知の合格を保証しません。</div><ol><li>先に「修正版をダウンロード」でJPEGを保存します。</li><li>下のボタンからWindows用ツールをダウンロードし、ZIPを「すべて展開」します。</li><li>展開先の <b>start.cmd</b> をダブルクリックします。</li><li>保存した修正版JPEGをツールにドロップし、表示された日時を確認して実行します。</li></ol><div class="actions"><button id="downloadTimestamp" class="primary">Windows用 日時調整ツールをダウンロード</button></div><small>複数写真に対応。撮影日時のない写真は変更しません。作成日時は変更しません。Dropbox等の同期で日時が変わる場合があります。</small></section><section><details><summary>XMP全文を確認</summary>`);
const code=`
const timestampPS=${JSON.stringify('\uFEFF'+ps)},timestampCMD=${JSON.stringify(cmd)};
function crc32(b){let crc=0xffffffff;for(let v of b){crc^=v;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);}return(crc^0xffffffff)>>>0;}
function makeStoredZIP(files){let chunks=[],central=[],offset=0,encoder=new TextEncoder();for(let [name,text]of files){let n=encoder.encode(name),b=encoder.encode(text),crc=crc32(b),local=new Uint8Array(30+n.length),v=new DataView(local.buffer);v.setUint32(0,0x04034b50,true);v.setUint16(4,20,true);v.setUint16(6,0x800,true);v.setUint16(12,33,true);v.setUint32(14,crc,true);v.setUint32(18,b.length,true);v.setUint32(22,b.length,true);v.setUint16(26,n.length,true);local.set(n,30);chunks.push(local,b);let c=new Uint8Array(46+n.length),d=new DataView(c.buffer);d.setUint32(0,0x02014b50,true);d.setUint16(4,20,true);d.setUint16(6,20,true);d.setUint16(8,0x800,true);d.setUint16(14,33,true);d.setUint32(16,crc,true);d.setUint32(20,b.length,true);d.setUint32(24,b.length,true);d.setUint16(28,n.length,true);d.setUint32(42,offset,true);c.set(n,46);central.push(c);offset+=local.length+b.length;}let total=central.reduce((n,b)=>n+b.length,0),end=new Uint8Array(22),e=new DataView(end.buffer);e.setUint32(0,0x06054b50,true);e.setUint16(8,files.length,true);e.setUint16(10,files.length,true);e.setUint32(12,total,true);e.setUint32(16,offset,true);return new Blob([...chunks,...central,end],{type:'application/zip'});}
$('downloadTimestamp').onclick=()=>{let blob=makeStoredZIP([['photo-timestamp.ps1',timestampPS],['start.cmd',timestampCMD]]),href=URL.createObjectURL(blob),a=document.createElement('a');a.href=href;a.download='photo-timestamp-tool.zip';a.click();setTimeout(()=>URL.revokeObjectURL(href),30000);};
$('timestampJump').onclick=()=>$('timestampPanel').scrollIntoView({behavior:'smooth',block:'center'});
`;
rep("window.addEventListener('beforeunload'",code+"\nwindow.addEventListener('beforeunload'");
fs.writeFileSync(out,h);new Function(h.match(/<script>([\s\S]*?)<\/script>/)[1]);
// Downloadable standalone companion, matching the in-page ZIP.
const cp=require('child_process');
console.log('Timestamp controls added; UTF-8 BOM PowerShell script and ASCII launcher saved');
