$ErrorActionPreference='Stop'
$sourcePhoto='C:\Users\OWNER\Dropbox (個人用)\Documents\01_現場別書類\01_横浜市\令和07年度\金沢線配水\30_写真\01_立坑工\新しいフォルダー\2026-12-23 23.59.35.jpg'
$testPhoto=Join-Path $PSScriptRoot 'timestamp-test.jpg'
Copy-Item -LiteralPath $sourcePhoto -Destination $testPhoto -Force
$beforeHash=(Get-FileHash -LiteralPath $testPhoto -Algorithm SHA256).Hash
$created=[IO.File]::GetCreationTime($testPhoto)
$target= & "$PSScriptRoot\..\outputs\photo-timestamp.ps1" -Path $testPhoto
if($target.Target.ToString('yyyy-MM-dd HH:mm:ss.fff') -ne '2026-12-23 23:59:34.722'){throw 'EXIF timestamp read failed'}
$changed= & "$PSScriptRoot\..\outputs\photo-timestamp.ps1" -Path $testPhoto -Apply
if([IO.File]::GetLastWriteTime($testPhoto) -ne $target.Target){throw 'Timestamp write mismatch'}
if((Get-FileHash -LiteralPath $testPhoto -Algorithm SHA256).Hash -ne $beforeHash){throw 'File content changed'}
if([IO.File]::GetCreationTime($testPhoto) -ne $created){throw 'Creation time changed'}
$again= & "$PSScriptRoot\..\outputs\photo-timestamp.ps1" -Path $testPhoto -Apply
if($again.After -ne $changed.After){throw 'Repeat operation mismatch'}
'PASS: EXIF datetime, offset, subsecond; file update time applied; file bytes and creation time unchanged; repeat operation stable.'
