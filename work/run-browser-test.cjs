const cp=require('child_process');
const r=cp.spawnSync('C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',['--headless','--disable-gpu','--no-first-run','--virtual-time-budget=5000','--user-data-dir=C:/Users/OWNER/Documents/Codex/2026-12-27/new-chat/work/edge-test3','--dump-dom','file:///C:/Users/OWNER/Documents/Codex/2026-12-27/new-chat/work/test-tool.html'],{encoding:'utf8',timeout:20000,maxBuffer:10000000,windowsHide:true});
require('fs').writeFileSync('work/browser-result.html',r.stdout||'');
console.log(JSON.stringify({status:r.status,error:r.error?.message,result:Array.from((r.stdout||'').matchAll(/<pre id="result">[\s\S]*?<\/pre>/g)).at(-1)?.[0]}));
