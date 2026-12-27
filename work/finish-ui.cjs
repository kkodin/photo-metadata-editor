const fs=require('fs'),out='outputs/JPEGメタデータ編集.html';let h=fs.readFileSync(out,'utf8');
const preview='<details open><summary>選択中の写真</summary><img id="preview" alt="読み込んだ写真"></details>';
if(!h.includes(preview))throw Error('Preview block missing');
h=h.replace(preview,'');let at=h.indexOf('<div id="app" hidden>'),end=h.indexOf('</section>',at)+10;h=h.slice(0,end)+'<section>'+preview+'</section>'+h.slice(end);
h=h.replace('.savebar .actions{margin-bottom:8px}', '.savebar{position:sticky;top:12px;z-index:5;box-shadow:0 6px 20px #214b3714;padding:14px 20px}.savebar .actions{margin:0 0 6px}.savebar small{font-size:11px}.savebar .actions{margin-bottom:8px}');
fs.writeFileSync(out,h);console.log('Compact save toolbar added');
