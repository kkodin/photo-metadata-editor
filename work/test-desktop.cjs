const fs=require('fs'),cp=require('child_process'),path=require('path');
const root=path.resolve('work/desktop-test');fs.mkdirSync(root,{recursive:true});
const source='C:/Users/OWNER/Dropbox (個人用)/Documents/01_現場別書類/01_横浜市/令和07年度/金沢線配水/30_写真/01_立坑工/新しいフォルダー/2026-12-23 23.59.35.jpg';
for(const name of ['source.jpg','date-only.jpg'])fs.copyFileSync(source,path.join(root,name));
const result=path.join(root,'result.txt');if(fs.existsSync(result))fs.unlinkSync(result);
const r=cp.spawnSync(path.resolve('outputs/写真メタデータ編集.exe'),['--profile',path.resolve('work/desktop-test-profile'),'--self-test',root],{timeout:55000,encoding:'utf8',windowsHide:true});
if(r.error)console.log(r.error.message);console.log('Exit code: '+r.status);console.log(fs.existsSync(result)?fs.readFileSync(result,'utf8'):'FAIL: no result');
if(r.status!==0||!fs.existsSync(result)||!fs.readFileSync(result,'utf8').replace(/^\ufeff/,'').startsWith('PASS'))process.exitCode=1;
