param([string[]]$Path, [switch]$Apply)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Get-PhotoTimestamp {
    param([Parameter(Mandatory)][string]$FilePath)
    $item = Get-Item -LiteralPath $FilePath
    if ($item.PSIsContainer -or $item.Extension -notin @('.jpg', '.jpeg')) { throw 'JPEGファイルを選択してください。' }
    $image = [Drawing.Image]::FromFile($item.FullName)
    try {
        if ($image.PropertyIdList -notcontains 0x9003) { throw 'EXIFの撮影日時（DateTimeOriginal）がありません。' }
        $dateText = [Text.Encoding]::ASCII.GetString($image.GetPropertyItem(0x9003).Value).Trim([char]0).Trim()
        $date = [DateTime]::ParseExact($dateText, 'yyyy:MM:dd HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
        $offsetText = ''
        if ($image.PropertyIdList -contains 0x9011) { $offsetText = [Text.Encoding]::ASCII.GetString($image.GetPropertyItem(0x9011).Value).Trim([char]0).Trim() }
        if ($offsetText) {
            if ($offsetText -notmatch '^[+-]\d{2}:\d{2}$') { throw 'EXIFの時差情報が不正です。' }
            $withOffset = [DateTimeOffset]::ParseExact($dateText + $offsetText, 'yyyy:MM:dd HH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
            $target = $withOffset.LocalDateTime
            $zone = $offsetText
        } else {
            $target = [DateTime]::SpecifyKind($date, [DateTimeKind]::Local)
            $zone = '時差情報なし：このPCの時刻として扱う'
        }
        if ($image.PropertyIdList -contains 0x9291) {
            $subsec = [Text.Encoding]::ASCII.GetString($image.GetPropertyItem(0x9291).Value).Trim([char]0).Trim()
            if ($subsec -match '^\d+$') { $ticksText = ($subsec + '0000000').Substring(0,7); $target = $target.AddTicks([long]$ticksText) }
        }
    } finally { $image.Dispose() }
    [pscustomobject]@{ FilePath=$item.FullName; Current=$item.LastWriteTime; Target=$target; Capture=$dateText; Offset=$zone }
}

function Set-PhotoTimestamp {
    param([Parameter(Mandatory)][string]$FilePath)
    # 保存後のファイル自身からEXIFを読み直す。別写真の日時は流用しない。
    $info = Get-PhotoTimestamp -FilePath $FilePath
    [IO.File]::SetLastWriteTime($info.FilePath, $info.Target)
    $actual = [IO.File]::GetLastWriteTime($info.FilePath)
    if ([Math]::Abs(($actual - $info.Target).TotalSeconds) -gt 1) { throw '更新日時の変更結果を確認できませんでした。' }
    [pscustomobject]@{ FilePath=$info.FilePath; Before=$info.Current; After=$actual; Capture=$info.Capture; Offset=$info.Offset }
}

if ($Path) {
    foreach ($photoPath in $Path) {
        if ($Apply) { Set-PhotoTimestamp -FilePath $photoPath } else { Get-PhotoTimestamp -FilePath $photoPath }
    }
    return
}

Add-Type -AssemblyName System.Windows.Forms
[Windows.Forms.Application]::EnableVisualStyles()
$form = New-Object Windows.Forms.Form
$form.Text = '写真の更新日時を撮影日時に合わせる'
$form.Size = New-Object Drawing.Size(1000,650)
$form.MinimumSize = New-Object Drawing.Size(820,560)
$form.StartPosition = 'CenterScreen'
$form.Font = New-Object Drawing.Font('Yu Gothic UI',10)
$form.AllowDrop = $true
$form.BackColor = [Drawing.Color]::FromArgb(245,248,245)

$header = New-Object Windows.Forms.Label
$header.Text = "1 写真を追加 → 2 日時を確認 → 3 更新日時を合わせる`r`n写真をここへドラッグ＆ドロップできます。保存後の修正版JPEGを選んでください。"
$header.Location = New-Object Drawing.Point(20,15)
$header.Size = New-Object Drawing.Size(940,60)
$header.Anchor = 'Top,Left,Right'
$form.Controls.Add($header)

$add = New-Object Windows.Forms.Button
$add.Text = '写真を追加'
$add.Location = New-Object Drawing.Point(20,82)
$add.Size = New-Object Drawing.Size(140,36)
$form.Controls.Add($add)
$clear = New-Object Windows.Forms.Button
$clear.Text = '一覧をクリア'
$clear.Location = New-Object Drawing.Point(170,82)
$clear.Size = New-Object Drawing.Size(140,36)
$form.Controls.Add($clear)

$grid = New-Object Windows.Forms.DataGridView
$grid.Location = New-Object Drawing.Point(20,130)
$grid.Size = New-Object Drawing.Size(940,305)
$grid.Anchor = 'Top,Bottom,Left,Right'
$grid.ReadOnly = $true
$grid.AllowUserToAddRows = $false
$grid.AllowUserToDeleteRows = $false
$grid.RowHeadersVisible = $false
$grid.AutoSizeColumnsMode = 'Fill'
$grid.BackgroundColor = [Drawing.Color]::White
$grid.AllowDrop = $true
foreach ($column in @(@('File','写真'),@('Current','現在の更新日時'),@('Target','変更後（このPCの時刻）'),@('Status','結果'))) { [void]$grid.Columns.Add($column[0],$column[1]) }
$grid.Columns[0].FillWeight = 140
$form.Controls.Add($grid)
$script:photoRows = New-Object 'System.Collections.Generic.List[object]'

$note = New-Object Windows.Forms.Label
$note.Text = "変更するのはWindowsのファイル更新日時です。画像・EXIF・XMPは書き換えません。`r`nこの操作は、写真の真正性や画像加工検知の合格を保証しません。`r`n撮影日時のない写真・不正な日時は変更しません。Dropbox等で再同期すると日時が変わる場合があります。"
$note.Location = New-Object Drawing.Point(20,447)
$note.Size = New-Object Drawing.Size(940,80)
$note.Anchor = 'Bottom,Left,Right'
$form.Controls.Add($note)
$run = New-Object Windows.Forms.Button
$run.Text = '確認した写真の更新日時を合わせる'
$run.Location = New-Object Drawing.Point(20,540)
$run.Size = New-Object Drawing.Size(340,42)
$run.Anchor = 'Bottom,Left'
$run.Enabled = $false
$run.BackColor = [Drawing.Color]::FromArgb(20,108,89)
$run.ForeColor = [Drawing.Color]::White
$form.Controls.Add($run)
$result = New-Object Windows.Forms.Label
$result.Location = New-Object Drawing.Point(380,550)
$result.Size = New-Object Drawing.Size(580,35)
$result.Anchor = 'Bottom,Left,Right'
$form.Controls.Add($result)

function Add-PhotosToList($Paths) {
    foreach ($photoPath in $Paths) {
        if ($script:photoRows.FilePath -contains $photoPath) { continue }
        try {
            $info = Get-PhotoTimestamp -FilePath $photoPath
            $index = $grid.Rows.Add([IO.Path]::GetFileName($info.FilePath),$info.Current.ToString('yyyy/MM/dd HH:mm:ss.fff'),$info.Target.ToString('yyyy/MM/dd HH:mm:ss.fff'),'未変更')
            $grid.Rows[$index].Cells[0].ToolTipText = $info.FilePath
            $grid.Rows[$index].Cells[2].ToolTipText = 'EXIF撮影日時：'+$info.Capture+' / '+$info.Offset
            $script:photoRows.Add([pscustomobject]@{FilePath=$info.FilePath; Index=$index})
        } catch {
            [void]$grid.Rows.Add([IO.Path]::GetFileName($photoPath),'','',('対象外：'+$_.Exception.Message))
        }
    }
    $run.Enabled = $script:photoRows.Count -gt 0
}
$add.Add_Click({
    $dialog = New-Object Windows.Forms.OpenFileDialog
    $dialog.Title = '保存後のJPEGを選択'
    $dialog.Filter = 'JPEG画像 (*.jpg;*.jpeg)|*.jpg;*.jpeg'
    $dialog.Multiselect = $true
    if ($dialog.ShowDialog() -eq 'OK') { Add-PhotosToList $dialog.FileNames }
    $dialog.Dispose()
})
$clear.Add_Click({ $grid.Rows.Clear(); $script:photoRows.Clear(); $run.Enabled=$false; $result.Text='' })
$dragEnter = { if ($_.Data.GetDataPresent([Windows.Forms.DataFormats]::FileDrop)) { $_.Effect = [Windows.Forms.DragDropEffects]::Copy } }
$drop = { Add-PhotosToList ($_.Data.GetData([Windows.Forms.DataFormats]::FileDrop)) }
$form.Add_DragEnter($dragEnter); $form.Add_DragDrop($drop)
$grid.Add_DragEnter($dragEnter); $grid.Add_DragDrop($drop)
$run.Add_Click({
    $ok=0; $failed=0
    foreach ($entry in $script:photoRows) {
        try {
            $updated=Set-PhotoTimestamp -FilePath $entry.FilePath
            $grid.Rows[$entry.Index].Cells[1].Value=$updated.After.ToString('yyyy/MM/dd HH:mm:ss.fff')
            $grid.Rows[$entry.Index].Cells[3].Value='変更済み'
            $ok++
        } catch { $grid.Rows[$entry.Index].Cells[3].Value='失敗：'+$_.Exception.Message; $failed++ }
    }
    $result.Text="完了：$ok 件 / 失敗：$failed 件"
})
[void]$form.ShowDialog()
$form.Dispose()
