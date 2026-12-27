const fs=require('fs');
let s=fs.readFileSync('work/screenshot-ui.cjs','utf8');
s=s.replace('let shot=await',`await send('Runtime.evaluate',{expression:'document.getElementById("generateThumb").scrollIntoView({block:"center"})'});await sleep(100);let shot=await`);
fs.writeFileSync('work/screenshot-thumbnail.cjs',s);
