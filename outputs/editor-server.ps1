param([switch]$NoBrowser,[string]$ReadyFile)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$listener=New-Object Net.Sockets.TcpListener([Net.IPAddress]::Loopback,0)
$listener.Start()
$port=([Net.IPEndPoint]$listener.LocalEndpoint).Port
$baseUrl="http://127.0.0.1:$port"
$token=[Guid]::NewGuid().ToString('N')+[Guid]::NewGuid().ToString('N')
$htmlFile=Join-Path $root 'JPEGメタデータ編集.html'
$launcherFile=Join-Path $root 'start.cmd'
$script:running=$true
$lastActivity=[DateTime]::UtcNow
function Send-Response($Stream,[int]$Code,[string]$Type,[string]$Text){
    $bytes=[Text.Encoding]::UTF8.GetBytes($Text)
    $message=@{200='OK';400='Bad Request';403='Forbidden';404='Not Found';500='Internal Server Error'}[$Code]
    $header="HTTP/1.1 $Code $message`r`nContent-Type: $Type; charset=utf-8`r`nContent-Length: $($bytes.Length)`r`nConnection: close`r`nCache-Control: no-store`r`nX-Content-Type-Options: nosniff`r`nReferrer-Policy: no-referrer`r`n`r`n"
    $head=[Text.Encoding]::ASCII.GetBytes($header)
    $Stream.Write($head,0,$head.Length);$Stream.Write($bytes,0,$bytes.Length);$Stream.Flush()
}
try{
    if(-not(Test-Path -LiteralPath $htmlFile -PathType Leaf)){throw '同じフォルダーにJPEGメタデータ編集.htmlがありません。'}
    if($ReadyFile){[IO.File]::WriteAllText($ReadyFile,(@{url=$baseUrl;token=$token}|ConvertTo-Json -Compress),[Text.Encoding]::UTF8)}
    if(-not $NoBrowser){Start-Process "$baseUrl/"}
    while($script:running -and ([DateTime]::UtcNow-$lastActivity).TotalHours -lt 4){
        if(-not $listener.Pending()){Start-Sleep -Milliseconds 100;continue}
        $client=$listener.AcceptTcpClient();$client.ReceiveTimeout=3000;$client.SendTimeout=3000
        $stream=$client.GetStream()
        try{
            $reader=New-Object IO.StreamReader($stream,[Text.Encoding]::ASCII,$false,1024,$true)
            $line=$reader.ReadLine()
            if(-not $line -or $line.Length -gt 2048){continue}
            $parts=$line.Split(' ');if($parts.Length -ne 3){Send-Response $stream 400 'text/plain' 'Bad request';continue}
            $method=$parts[0];$requestPath=$parts[1];$headers=@{};$headerBytes=0
            while($true){$line=$reader.ReadLine();if([string]::IsNullOrEmpty($line)){break};$headerBytes+=$line.Length;if($headerBytes -gt 16384){throw 'Headers too large'};$colon=$line.IndexOf(':');if($colon -gt 0){$headers[$line.Substring(0,$colon).Trim()]=$line.Substring($colon+1).Trim()}}
            if($headers['Host'] -ne "127.0.0.1:$port"){Send-Response $stream 403 'text/plain' 'Host rejected';continue}
            $lastActivity=[DateTime]::UtcNow
            if($method -eq 'GET' -and $requestPath -eq '/'){
                $html=[IO.File]::ReadAllText($htmlFile,[Text.Encoding]::UTF8)
                $config=@{baseUrl=$baseUrl;token=$token}|ConvertTo-Json -Compress
                $bridge="<script>window.localToolSession=$config;</script>"
                $pos=$html.IndexOf('<script>');if($pos -lt 0){throw 'HTML script not found'}
                $html=$html.Insert($pos,$bridge)
                Send-Response $stream 200 'text/html' $html
            }elseif($method -eq 'POST' -and $requestPath -in @('/api/launch-timestamp','/api/stop')){
                if($headers['Origin'] -ne $baseUrl -or $headers['X-Tool-Token'] -ne $token){Send-Response $stream 403 'application/json' '{"ok":false,"message":"ローカル連携の認証に失敗しました。起動用ファイルから開き直してください。"}';continue}
                if($requestPath -eq '/api/stop'){
                    Send-Response $stream 200 'application/json' '{"ok":true,"message":"ローカル連携を終了しました。"}'
                    $script:running=$false
                }elseif(-not(Test-Path -LiteralPath $launcherFile -PathType Leaf)){
                    Send-Response $stream 404 'application/json' '{"ok":false,"message":"同じフォルダーにstart.cmdがありません。日時ツール一式を同じフォルダーへ展開してください。"}'
                }else{
                    $info=New-Object Diagnostics.ProcessStartInfo
                    $info.FileName=$launcherFile;$info.WorkingDirectory=$root;$info.UseShellExecute=$true
                    [void][Diagnostics.Process]::Start($info)
                    Send-Response $stream 200 'application/json' '{"ok":true,"message":"同じフォルダーのstart.cmdを起動しました。日時調整の窓で写真を選んでください。"}'
                }
            }else{Send-Response $stream 404 'text/plain' 'Not found'}
        }catch{try{Send-Response $stream 500 'application/json' '{"ok":false,"message":"起動に失敗しました。ツールの配置を確認してください。"}'}catch{}}
        finally{$stream.Dispose();$client.Close()}
    }
}finally{$listener.Stop()}
