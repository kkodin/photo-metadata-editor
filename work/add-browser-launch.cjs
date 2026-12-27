const fs=require('fs'),out='outputs/JPEGメタデータ編集.html';let h=fs.readFileSync(out,'utf8');function rep(a,b){if(!h.includes(a))throw Error(a.slice(0,90));h=h.replace(a,()=>b);}
rep('<div class="actions"><button id="downloadTimestamp" class="primary">', '<div class="actions"><button id="launchTimestamp" class="primary">日時調整ツールを起動</button><button id="stopLocalTools">ローカル連携を終了</button><button id="downloadTimestamp">');
rep('Windows用 日時調整ツールをダウンロード</button></div>','Windows用 日時調整ツールをダウンロード</button></div><p id="launcherStatus" class="notice"></p>');
rep('ブラウザーにはWindowsの更新日時を変更する機能がないため、Windows用の補助ツールを使います。','「編集ツールを開く.cmd」から開いた場合は、下の起動ボタンで同じフォルダーのstart.cmdを実行できます。HTMLを直接開いた場合はWindows用の補助ツールを使います。');
rep('<li>下のボタンからWindows用ツールをダウンロードし、ZIPを「すべて展開」します。</li>', '<li>起動用ファイルから開いている場合は「日時調整ツールを起動」を押します。HTMLを直接開いた場合は、Windows用ツールをダウンロードしてZIPを「すべて展開」します。</li>');
rep("window.addEventListener('beforeunload'",`const localSession=window.localToolSession;
function refreshLocalLauncher(){let active=!!(localSession&&localSession.token);$('launchTimestamp').disabled=!active;$('stopLocalTools').hidden=!active;$('launcherStatus').textContent=active?'ローカル連携で開いています。同じフォルダーのstart.cmdを起動できます。':'ブラウザーから起動するには、ZIP一式を展開して「編集ツールを開く.cmd」を実行してください。HTMLを直接開いた状態では.cmdを起動できません。';}
async function localToolAction(path){let response=await fetch(path,{method:'POST',headers:{'X-Tool-Token':localSession.token}}),result=await response.json();$('launcherStatus').textContent=result.message;if(!response.ok||!result.ok)throw Error(result.message);return result;}
$('launchTimestamp').onclick=async()=>{if(!localSession)return;$('launchTimestamp').disabled=true;try{await localToolAction('/api/launch-timestamp');}catch(e){$('launcherStatus').textContent=e.message||'ローカル連携が停止しています。起動用ファイルから開き直してください。';}finally{$('launchTimestamp').disabled=false;}};
$('stopLocalTools').onclick=async()=>{try{await localToolAction('/api/stop');$('launchTimestamp').disabled=true;$('stopLocalTools').hidden=true;}catch(e){$('launcherStatus').textContent=e.message;}};
refreshLocalLauncher();
window.addEventListener('beforeunload'`);
fs.writeFileSync(out,h);new Function(h.match(/<script>([\s\S]*?)<\/script>/)[1]);
const match=h.match(/const timestampPS=(.*),timestampCMD=(.*);/);if(!match)throw Error('Timestamp payload missing');
fs.writeFileSync('outputs/photo-timestamp.ps1',JSON.parse(match[1]));fs.writeFileSync('outputs/start.cmd',JSON.parse(match[2]));
const server='outputs/editor-server.ps1';fs.writeFileSync(server,'\uFEFF'+fs.readFileSync(server,'utf8').replace(/^\uFEFF/,''));
console.log('Local launch controls added; companion scripts restored; syntax OK');
